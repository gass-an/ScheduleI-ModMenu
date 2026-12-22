[CmdletBinding()]
param(
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Schedule I',
    [switch]$Install
)
$ErrorActionPreference = 'Stop'
$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
$required = @('MelonLoader\net6\MelonLoader.dll','MelonLoader\net6\0Harmony.dll','MelonLoader\net6\Il2CppInterop.Runtime.dll','MelonLoader\net6\Il2CppInterop.Common.dll','MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll','MelonLoader\Il2CppAssemblies\UnityEngine.CoreModule.dll','MelonLoader\Il2CppAssemblies\UnityEngine.PhysicsModule.dll','MelonLoader\Il2CppAssemblies\UnityEngine.IMGUIModule.dll','MelonLoader\Il2CppAssemblies\UnityEngine.InputLegacyModule.dll','MelonLoader\Il2CppAssemblies\Il2Cppmscorlib.dll','MelonLoader\Il2CppAssemblies\Il2CppFishNet.Runtime.dll')
$required += 'MelonLoader\Il2CppAssemblies\Il2CppScheduleOne.Core.dll'
foreach ($relative in $required) {
    if (-not (Test-Path -LiteralPath (Join-Path $GameDir $relative) -PathType Leaf)) { throw "Missing dependency: $relative" }
}
$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) { throw 'Install a .NET SDK (not only the runtime), then reopen PowerShell.' }
$sdks = & dotnet --list-sdks
if ($LASTEXITCODE -ne 0 -or -not $sdks) { throw 'No .NET SDK installed. Install .NET SDK 6 or newer and reopen PowerShell.' }
$sdks | Write-Host
$project = Join-Path $PSScriptRoot 'ScheduleI.ModMenu.csproj'
& dotnet build $project -c Release "-p:GameDir=$GameDir" --nologo
if ($LASTEXITCODE -ne 0) { throw "Build failed (exit $LASTEXITCODE). Send the build output for diagnosis." }
$dll = Join-Path $PSScriptRoot 'bin\Release\net6.0\ScheduleI.ModMenu.dll'
if (-not (Test-Path -LiteralPath $dll)) { throw "Build output not found: $dll" }
Write-Host "DLL: $dll"
if ($Install) {
    if (Get-Process -Name 'Schedule I' -ErrorAction SilentlyContinue) { throw 'Close Schedule I before installing the mod.' }
    $mods = Join-Path $GameDir 'Mods'
    if (-not (Test-Path -LiteralPath $mods -PathType Container)) { throw "Mods folder not found: $mods" }
    Copy-Item -LiteralPath $dll -Destination (Join-Path $mods 'ScheduleI.ModMenu.dll') -Force
    Write-Host "Installed: $mods\ScheduleI.ModMenu.dll"
}
