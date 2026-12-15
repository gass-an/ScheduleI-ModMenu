# Développement et publication

Ce document s’adresse aux personnes qui compilent ou publient ScheduleI-ModMenu. Les instructions d’installation de la DLL publiée sont dans le [README](README.md). Les hooks et les journaux sont décrits dans [DIAGNOSTICS.md](DIAGNOSTICS.md).

## Environnement de développement

- Windows x64, PowerShell 5.1 et SDK .NET 6 (6.0.428 testé).
- Schedule I compatible et MelonLoader 0.7.3 installés localement. Lancez le jeu une fois avec MelonLoader pour générer `MelonLoader/Il2CppAssemblies`.
- Le projet cible C# 10 et .NET 6. Le `csproj` référence les DLL de `MelonLoader/net6` et les assemblies IL2CPP générées du jeu. Ces fichiers propriétaires restent hors du dépôt.
- Pour publier : Git, GitHub CLI (`gh`) et une session ouverte avec `gh auth login`.

Le jeu est recherché par défaut dans `C:\Program Files (x86)\Steam\steamapps\common\Schedule I`. Adaptez `-GameDir` si nécessaire.

## Compiler, tester et installer localement

Depuis la racine du dépôt :

```powershell
.\Build.ps1
.\Build.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\Schedule I'
dotnet run --project Tests/Tests.csproj -c Release
```

`Build.ps1` vérifie les dépendances locales, compile en Release et affiche le chemin de `bin/Release/net6.0/ScheduleI.ModMenu.dll`. `dotnet build -c Release` est également possible avec le chemin de jeu par défaut. Les tests autonomes ne nécessitent ni Unity ni les DLL du jeu.

Pour copier la DLL compilée dans `Mods`, fermez le jeu, puis exécutez :

```powershell
.\Build.ps1 -Install
```

Le profil Rider **Build Release** compile sans installer ; **Build & Install** exécute le même script avec `-Install`. **Run Tests** lance les tests autonomes. **Publish Release** lance une publication réelle : ne l’utilisez que lorsque la release est prête.

Le hook pre-commit est facultatif. Il lance les mêmes tests et bloque le commit en cas d’échec :

```powershell
git config core.hooksPath .githooks
```

## Intégration continue

`.github/workflows/ci.yml` lance les tests autonomes sur les push, les pull requests et les tags `v*`. Pour un tag, il vérifie aussi que son numéro correspond à la propriété `Version` du `csproj`. La CI publique ne compile pas le mod : elle ne possède pas les DLL locales du jeu ni les assemblies IL2CPP générées.

## Préparer une release

1. Terminez la validation en jeu, notamment l’ouverture du menu, les modes Slots et les scénarios multijoueurs pertinents. Voir [DIAGNOSTICS.md](DIAGNOSTICS.md).
2. Définissez la version dans `ScheduleI.ModMenu.csproj` : c’est l’unique source de vérité. Ajoutez la section `## X.Y.Z` correspondante à `CHANGELOG.md` ; `Release.ps1` en reprend le texte pour les notes de release.
3. Faites relire puis fusionnez les changements dans `main`. Après le merge, assurez-vous que la branche locale `main` est propre et pointe exactement sur `origin/main`.
4. Vérifiez l’authentification GitHub CLI, puis lancez une simulation :

```powershell
gh auth status
.\Release.ps1 -DryRun
```

`-DryRun` exécute les contrôles, les tests et la compilation, vérifie la version de la DLL et écrit son fichier SHA-256. Il ne crée ni tag ni release et ne pousse rien. Le script accepte aussi `-GameDir 'D:\SteamLibrary\steamapps\common\Schedule I'`.

Une fois la simulation et la validation terminées, la publication réelle se lance avec :

```powershell
.\Release.ps1
```

`-Version X.Y.Z` peut être ajouté à l’une ou l’autre commande ; sa valeur doit être exactement celle du `csproj`. Sans cet argument, le script la lit dans le projet.

## Ce que fait Release.ps1

Le script exige `main` propre, identique à `origin/main`, une section du changelog pour la version et `gh` authentifié. Il teste, compile sans installer, contrôle la version de la DLL et calcule `ScheduleI.ModMenu.dll.sha256`. Il crée ensuite un tag annoté `vX.Y.Z`, le pousse, attend la réussite de la CI du tag, puis prépare une GitHub Release avec la DLL, le checksum et les notes du changelog.

Avant de publier la release, le script retélécharge ses deux fichiers et compare leur SHA-256 aux fichiers locaux. Vous pouvez aussi contrôler le hash local :

```powershell
(Get-FileHash -Algorithm SHA256 .\bin\Release\net6.0\ScheduleI.ModMenu.dll).Hash
Get-Content .\bin\Release\net6.0\ScheduleI.ModMenu.dll.sha256
```

Une exécution interrompue peut être relancée : un tag existant n’est accepté que s’il pointe vers le commit compilé ; une release brouillon est complétée puis publiée. Une release déjà publiée avec ses fichiers est conservée. Le script refuse un tag pointant ailleurs, des doublons ou une release publiée à laquelle il manque un fichier. Ne déplacez pas un tag existant et n’écrasez pas une release publiée.
