[CmdletBinding()]
param(
    [string]$Version,
    [switch]$DryRun,
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Schedule I'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Invoke-Checked {
    param([string]$Command, [string[]]$Arguments)
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Command failed with exit code $LASTEXITCODE" }
}

function Get-CheckedOutput {
    param([string]$Command, [string[]]$Arguments)
    $output = & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Command failed with exit code $LASTEXITCODE" }
    return ($output -join "`n").Trim()
}

foreach ($command in @('git', 'dotnet', 'gh')) {
    if (-not (Get-Command $command -ErrorAction SilentlyContinue)) { throw "Missing prerequisite: $command" }
}
$sdks = Get-CheckedOutput dotnet @('--list-sdks')
if ($sdks -notmatch '(?m)^6\.0\.') { throw 'The .NET 6 SDK is required.' }

Push-Location $PSScriptRoot
try {
    Invoke-Checked gh @('auth', 'status')
    $origin = Get-CheckedOutput git @('remote', 'get-url', 'origin')
    if ($origin -match '^(?:https?|ssh)://') {
        $originUri = [uri]$origin
        $githubHost = $originUri.Host
        $repoPath = $originUri.AbsolutePath.Trim('/')
    }
    elseif ($origin -match '^(?:[^@]+@)?(?<host>[^:]+):(?<path>.+)$') {
        $githubHost = $Matches['host']
        $repoPath = $Matches['path'].Trim('/')
    }
    else { throw "Unsupported origin URL: $origin" }
    $repoPath = $repoPath -replace '\.git$', ''
    if ($repoPath -notmatch '^[^/]+/[^/]+$') { throw "Invalid GitHub repository in origin: $origin" }
    $repo = if ($githubHost -ceq 'github.com') { $repoPath } else { "$githubHost/$repoPath" }
    $branch = Get-CheckedOutput git @('branch', '--show-current')
    if ($branch -cne 'main') { throw 'Release requires the main branch.' }
    $changes = Get-CheckedOutput git @('status', '--porcelain')
    if ($changes) { throw 'The working tree and index must be clean.' }
    $commit = Get-CheckedOutput git @('rev-parse', 'HEAD')
    $remoteMain = Get-CheckedOutput git @('ls-remote', 'origin', 'refs/heads/main')
    if (-not $remoteMain) { throw 'origin/main is unavailable.' }
    if (($remoteMain -split '\s+')[0] -cne $commit) { throw 'main differs from origin/main.' }

    [xml]$project = Get-Content (Join-Path $PSScriptRoot 'ScheduleI.ModMenu.csproj')
    $projectVersion = [string]$project.Project.PropertyGroup.Version
    if ($projectVersion -cnotmatch '^[0-9]+\.[0-9]+\.[0-9]+$') { throw "Invalid project version: $projectVersion" }
    if (-not $PSBoundParameters.ContainsKey('Version')) { $Version = $projectVersion }
    if ($Version -cne $projectVersion) {
        throw "Requested version $Version differs from project version $projectVersion."
    }
    $tag = 'v' + $Version
    $heading = [regex]::Match((Get-Content CHANGELOG.md -Raw -Encoding UTF8),
        "(?ms)^## $([regex]::Escape($Version))(?:\s|$).*?(?=^## \d|\z)")
    if (-not $heading.Success) { throw "CHANGELOG.md has no section for $Version." }

    $localTag = Get-CheckedOutput git @('tag', '--list', $tag)
    if ($localTag) {
        $tagCommit = Get-CheckedOutput git @('rev-parse', "$tag^{}")
        if ($tagCommit -cne $commit) { throw "Local tag $tag points to another commit." }
    }
    $remoteTags = Get-CheckedOutput git @('ls-remote', '--tags', 'origin', "refs/tags/$tag", "refs/tags/$tag^{}")
    if ($remoteTags) {
        $tagLines = $remoteTags -split "`n"
        $peeled = $tagLines | Where-Object { $_ -like "*refs/tags/$tag^{}" } | Select-Object -First 1
        if ($peeled) { $remoteTagCommit = ($peeled -split '\s+')[0] }
        else { $remoteTagCommit = (($tagLines | Select-Object -First 1) -split '\s+')[0] }
        if ($remoteTagCommit -cne $commit) { throw "Remote tag $tag points to another commit." }
    }
    Invoke-Checked dotnet @('run', '--project', 'Tests/Tests.csproj', '-c', 'Release')
    Invoke-Checked powershell.exe @('-NoProfile', '-ExecutionPolicy', 'RemoteSigned', '-File',
        (Join-Path $PSScriptRoot 'Build.ps1'), '-GameDir', $GameDir)
    if ((Get-CheckedOutput git @('rev-parse', 'HEAD')) -cne $commit) {
        throw 'HEAD changed during tests or build.'
    }
    if (Get-CheckedOutput git @('status', '--porcelain')) {
        throw 'The working tree or index changed during tests or build.'
    }
    $dll = Join-Path $PSScriptRoot 'bin\Release\net6.0\ScheduleI.ModMenu.dll'
    if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw "Missing build output: $dll" }
    $dllVersion = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($dll)
    if ($dllVersion.FileMajorPart -ne [int]($Version -split '\.')[0] -or
        $dllVersion.FileMinorPart -ne [int]($Version -split '\.')[1] -or
        $dllVersion.FileBuildPart -ne [int]($Version -split '\.')[2]) {
        throw "DLL version $($dllVersion.FileVersion) differs from $Version."
    }
    $checksum = Join-Path $PSScriptRoot 'bin\Release\net6.0\ScheduleI.ModMenu.dll.sha256'
    $hash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash.ToLowerInvariant()
    [System.IO.File]::WriteAllText($checksum, "$hash  ScheduleI.ModMenu.dll`n",
        [System.Text.Encoding]::ASCII)
    Write-Host "Ready: $tag at $commit, SHA-256 $hash"
    if ($DryRun) { Write-Host 'DryRun complete. No tag, push, or release created.'; return }

    if (-not $localTag -and -not $remoteTags) {
        Invoke-Checked git @('tag', '-a', $tag, '-m', "Release $tag", $commit)
    }
    if (-not $remoteTags) { Invoke-Checked git @('push', 'origin', "refs/tags/$tag") }

    $deadline = (Get-Date).AddMinutes(20)
    $runId = $null
    do {
        $runsJson = Get-CheckedOutput gh @('run', 'list', '--repo', $repo, '--workflow', 'ci.yml', '--event', 'push',
            '--commit', $commit, '--json', 'databaseId,headSha,headBranch,status,conclusion', '--limit', '100')
        $run = @(($runsJson | ConvertFrom-Json) | Where-Object {
            $_.headSha -ceq $commit -and $_.headBranch -ceq $tag
        } | Select-Object -First 1)
        if ($run.Count -gt 0) {
            $runId = $run[0].databaseId
            if ($run[0].status -ceq 'completed') {
                if ($run[0].conclusion -cne 'success') { throw "Tag CI failed: run $runId ($($run[0].conclusion))." }
                break
            }
        }
        if ((Get-Date) -ge $deadline) { throw "Timed out waiting for tag CI for $tag at $commit." }
        Start-Sleep -Seconds 10
    } while ($true)
    Write-Host "Tag CI succeeded: run $runId"

    # A previous attempt may have stopped after creating a draft or uploading one asset.
    $releaseList = Get-CheckedOutput gh @('release', 'list', '--repo', $repo, '--limit', '1000', '--json', 'tagName')
    $existingRelease = @(($releaseList | ConvertFrom-Json) | Where-Object { $_.tagName -ceq $tag } |
        Select-Object -First 1)
    if ($existingRelease.Count -eq 0) {
        $notes = Join-Path ([System.IO.Path]::GetTempPath()) ("ScheduleI-ModMenu-$tag-$PID-notes.md")
        try {
            [System.IO.File]::WriteAllText($notes, $heading.Value.Trim() + "`n",
                (New-Object System.Text.UTF8Encoding($false)))
            Invoke-Checked gh @('release', 'create', $tag, '--repo', $repo,
                '--title', $tag, '--notes-file', $notes, '--verify-tag', '--draft')
        }
        finally { if (Test-Path -LiteralPath $notes) { Remove-Item -LiteralPath $notes } }
    }

    $release = Get-CheckedOutput gh @('release', 'view', $tag, '--repo', $repo,
        '--json', 'url,isDraft,assets') | ConvertFrom-Json
    $expectedAssets = @($dll, $checksum)
    foreach ($assetPath in $expectedAssets) {
        $assetName = [System.IO.Path]::GetFileName($assetPath)
        $asset = @($release.assets | Where-Object { $_.name -ceq $assetName })
        if ($asset.Count -gt 1) { throw "Release $tag has duplicate asset $assetName." }
        if ($asset.Count -eq 0) {
            if (-not $release.isDraft) { throw "Published release $tag is missing $assetName." }
            Invoke-Checked gh @('release', 'upload', $tag, $assetPath, '--repo', $repo)
        }
    }

    $release = Get-CheckedOutput gh @('release', 'view', $tag, '--repo', $repo,
        '--json', 'url,isDraft,assets') | ConvertFrom-Json
    $verificationDir = Join-Path ([System.IO.Path]::GetTempPath()) ("ScheduleI-ModMenu-$tag-$PID-$([guid]::NewGuid())")
    New-Item -ItemType Directory -Path $verificationDir | Out-Null
    try {
        foreach ($assetPath in $expectedAssets) {
            $assetName = [System.IO.Path]::GetFileName($assetPath)
            if (@($release.assets | Where-Object { $_.name -ceq $assetName }).Count -ne 1) {
                throw "Release $tag does not contain exactly one $assetName asset."
            }
            Invoke-Checked gh @('release', 'download', $tag, '--repo', $repo,
                '--pattern', $assetName, '--dir', $verificationDir)
            $downloaded = Join-Path $verificationDir $assetName
            if (-not (Test-Path -LiteralPath $downloaded -PathType Leaf) -or
                (Get-FileHash -LiteralPath $downloaded -Algorithm SHA256).Hash -cne
                (Get-FileHash -LiteralPath $assetPath -Algorithm SHA256).Hash) {
                throw "Release $tag asset $assetName differs from the local build."
            }
        }
    }
    finally { Remove-Item -LiteralPath $verificationDir -Recurse -Force }

    if ($release.isDraft) {
        Invoke-Checked gh @('release', 'edit', $tag, '--repo', $repo, '--draft=false')
        $release = Get-CheckedOutput gh @('release', 'view', $tag, '--repo', $repo,
            '--json', 'url,isDraft') | ConvertFrom-Json
        if ($release.isDraft) { throw "Release $tag is still a draft." }
    }
    Write-Host "Release ready: $($release.url)"
}
finally { Pop-Location }
