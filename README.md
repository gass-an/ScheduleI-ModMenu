# ScheduleI-ModMenu

[![CI](https://github.com/gass-an/ScheduleI-ModMenu/actions/workflows/ci.yml/badge.svg)](https://github.com/gass-an/ScheduleI-ModMenu/actions/workflows/ci.yml)

Un menu pour **Schedule I**. Il s’ouvre dans une partie avec **F8**. Les machines à sous démarrent en mode Normal.

**[Télécharger la dernière version — GitHub Releases](https://github.com/gass-an/ScheduleI-ModMenu/releases/latest)**

## Fonctionnalités

- Menu sombre déplaçable, dont la position est conservée entre les sessions.
- Dans **Casino → Slots** : résultat **Normal**, **Gains** ou **Jackpot**, avec ciblage **Moi** ou **Tous** lorsque le mode le permet.
- Affichage du mode actif et des compteurs de corrections.

Les modes Slots sont destinés à l’hôte. En coopération, vérifiez les résultats sur chaque poste.

### Joueur et Monde en développement

Ces réglages restent à valider en jeu. Utilisez une sauvegarde de test. Seul l’hôte peut les modifier. En coopération privée, l’hôte doit confirmer dans le menu que tous les participants sont d’accord. Un changement de groupe annule la confirmation. Les invités peuvent consulter l’heure.

- **Joueur** règle la vitesse au sol et la hauteur du saut de ×0,25 à ×5 par pas de ×0,25. Le saut utilise le multiplicateur d’impulsion du jeu. À gravité constante, viser une hauteur de ×4 demande une impulsion de ×2 au départ du sol. La hauteur réelle dépend aussi du mouvement initial et des obstacles. Le bouton **×1** rétablit chaque réglage séparément.
- **Vol** conserve les collisions et **Noclip** permet de traverser les obstacles. Les deux utilisent la vitesse de vol réglable de 1 à 30 m/s. Fermez le menu, utilisez vos commandes de déplacement habituelles, sautez pour monter et accroupissez-vous pour descendre.
- Pendant le **Noclip**, la capsule du joueur local ignore les volumes d’eau de la carte. Le retour automatique à terre lié à ces volumes reprend à la sortie du mode. Les autres dégâts, les véhicules et la limite de profondeur hors carte restent gérés par le jeu.
- Choisissez **Marche** près du sol et dans un espace libre. Si la sortie du noclip est bloquée, le mod vérifie le point de départ avant d’y revenir. Si les deux positions sont occupées, déplacez-vous en noclip puis réessayez. **Rétablir le déplacement d’origine** réinitialise le mode, les vitesses et la hauteur du saut.
- **Monde** affiche l’heure sur 24 heures. Ajustez la cible par pas de 1 h, 10 min ou 1 min, puis cliquez sur **Appliquer**. **Revenir à** rappelle l’heure précédente le même jour. Le changement d’heure peut être sauvegardé par le jeu. Revenir en arrière ne défait pas les événements déjà déclenchés.
- Le rythme de l’horloge va de ×0,25 à ×4. **Figer l’heure** laisse la partie jouable. La minute en cours peut se terminer avant l’arrêt. **Reprendre** utilise la vitesse sélectionnée et **Rétablir le rythme initial** restitue celle du jeu. Les règles de fin de nuit restent actives.

Le mode de déplacement, les deux vitesses et la hauteur de saut sont conservés pendant la partie. Les effets sont suspendus quand le jeu reprend la main, notamment pendant un dialogue, une arrestation ou une mort. Ils reprennent automatiquement dès que le personnage est prêt à se déplacer à pied. Même pendant la suspension, **Rétablir le déplacement d’origine** annule cette reprise.

Fermer le menu conserve les réglages. Une déconnexion, un changement de partie ou la perte d’autorisation réinitialise le déplacement. En coopération, comparez l’heure et les déplacements sur chaque poste.

### Raccourcis

Ouvrez **Raccourcis**, cliquez sur **Associer** ou sur la touche affichée, puis appuyez sur une touche ou un bouton de souris. Les boutons latéraux arrière et avant sont pris en charge. **Effacer** supprime une association. **F8** et **Échap** restent réservées au menu et le ferment aussi pendant la capture.

Aucun raccourci de jeu n’est attribué par défaut. Les associations sont enregistrées automatiquement dans `UserData\ScheduleI-ModMenu\shortcuts.txt`. Un doublon conserve les deux réglages précédents. Un avertissement signale les conflits détectés avec les commandes du jeu. Les commandes natives restent actives.

Menu fermé, les raccourcis permettent de basculer entre marche, vol et noclip, de régler les vitesses et le saut, de figer ou reprendre le temps et de rétablir les réglages du joueur ou le rythme initial du temps. Ils suivent les mêmes restrictions de session que les boutons du menu et sont suspendus pendant la saisie, dans les interfaces bloquantes et lorsque le jeu perd le focus.

## Prérequis et installation

Compatibilité validée avec **Schedule I 0.4.7f12**, sur **Windows x64**, avec **MelonLoader 0.7.3**. Les autres versions du jeu ou du chargeur ne sont pas validées.

1. Installez [MelonLoader avec son installateur officiel](https://github.com/LavaGang/MelonLoader.Installer#melonloader-installation) : sélectionnez Schedule I, choisissez la version **0.7.3**, puis cliquez sur **Install**. Lancez ensuite le jeu une fois et fermez-le.
2. Ouvrez la dernière GitHub Release ci-dessus et téléchargez **`ScheduleI.ModMenu.dll`**.
3. Placez cette DLL dans le dossier **`Mods`** de Schedule I, puis lancez le jeu. Avec l’installation Steam par défaut, ce dossier est `C:\Program Files (x86)\Steam\steamapps\common\Schedule I\Mods`.

La DLL publiée suffit : **Git, Rider et le SDK .NET ne sont pas nécessaires** pour utiliser le mod.

## Utilisation et retrait

Dans une partie, appuyez sur **F8** pour ouvrir ou fermer le menu. Vous pouvez aussi le fermer avec **Échap** ou le bouton **X** et le déplacer par sa barre de titre. Menu fermé, **Échap** garde sa fonction dans le jeu.

Pour mettre à jour le mod, fermez le jeu, téléchargez la DLL de la nouvelle release et remplacez l’ancienne dans `Mods`. Pour le désinstaller, fermez le jeu et supprimez `Mods\ScheduleI.ModMenu.dll`.

Utilisez le mod en solo ou en coopération privée avec l’accord des participants.

[Historique des versions](CHANGELOG.md) · [Documentation de développement et de publication](RELEASE.md)
