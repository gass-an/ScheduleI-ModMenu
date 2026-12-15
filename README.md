# ScheduleI-ModMenu

[![CI](https://github.com/gass-an/ScheduleI-ModMenu/actions/workflows/ci.yml/badge.svg)](https://github.com/gass-an/ScheduleI-ModMenu/actions/workflows/ci.yml)

Un menu pour les machines à sous de **Schedule I**. Il s’ouvre dans une partie avec **F8** et démarre en mode Normal.

**[Télécharger la dernière version — GitHub Releases](https://github.com/gass-an/ScheduleI-ModMenu/releases/latest)**

## Fonctionnalités

- Menu sombre déplaçable, dont la position est conservée entre les sessions.
- Dans **Casino → Slots** : résultat **Normal**, **Gains** ou **Jackpot**, avec ciblage **Moi** ou **Tous** lorsque le mode le permet.
- Affichage du mode actif et des compteurs de corrections.

Les autres onglets sont informatifs pour le moment. Les modes Slots sont destinés à l’hôte ; en coopération, vérifiez les résultats sur chaque poste.

## Prérequis et installation

Compatibilité validée avec **Schedule I 0.4.7f12**, sur **Windows x64**, avec **MelonLoader 0.7.3**. Les autres versions du jeu ou du chargeur ne sont pas validées.

1. Installez [MelonLoader avec son installateur officiel](https://github.com/LavaGang/MelonLoader.Installer#melonloader-installation) : sélectionnez Schedule I, choisissez la version **0.7.3**, puis cliquez sur **Install**. Lancez ensuite le jeu une fois et fermez-le.
2. Ouvrez la dernière GitHub Release ci-dessus et téléchargez **`ScheduleI.ModMenu.dll`**.
3. Placez cette DLL dans le dossier **`Mods`** de Schedule I, puis lancez le jeu. Avec l’installation Steam par défaut, ce dossier est `C:\Program Files (x86)\Steam\steamapps\common\Schedule I\Mods`.

La DLL publiée suffit : **Git, Rider et le SDK .NET ne sont pas nécessaires** pour utiliser le mod.

## Utilisation et retrait

Dans une partie, appuyez sur **F8** pour ouvrir ou fermer le menu. Vous pouvez aussi le fermer avec le bouton **X** et le déplacer par sa barre de titre.

Pour mettre à jour le mod, fermez le jeu, téléchargez la DLL de la nouvelle release et remplacez l’ancienne dans `Mods`. Pour le désinstaller, fermez le jeu et supprimez `Mods\ScheduleI.ModMenu.dll`.

Utilisez le mod en solo ou en coopération privée avec l’accord des participants.

[Historique des versions](CHANGELOG.md) · [Documentation de développement et de publication](RELEASE.md)
