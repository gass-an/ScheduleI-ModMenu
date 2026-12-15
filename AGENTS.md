# AGENTS.md — ScheduleI-ModMenu

## 1. Présentation du projet

ScheduleI-ModMenu est un mod pour Schedule I, destiné au jeu solo et aux sessions multijoueurs privées avec l'accord des participants.

Le projet doit rester maintenable, modulaire, extensible et simple à compiler.

Dépôt : https://github.com/gass-an/ScheduleI-ModMenu

## 2. Environnement technique

- Langage : C# 10.
- Framework : .NET 6.
- Moteur : Unity IL2CPP.
- Mod loader : MelonLoader 0.7.3.
- Patching : Harmony.
- Interface graphique : Unity IMGUI.
- Réseau du jeu : FishNet.
- IDE principal : JetBrains Rider.
- Système de développement : Windows x64.
- Scripts : PowerShell 5.1 compatible.
- Intégration continue : GitHub Actions.
- Publication : GitHub CLI et GitHub Releases.

Installation par défaut du jeu :

`C:\Program Files (x86)\Steam\steamapps\common\Schedule I`

Ne pas mettre à jour les dépendances, le framework ou le langage sans demande explicite.

## 3. Architecture

Respecter l'organisation existante :

| Répertoire | Responsabilité |
|---|---|
| Core/ | Initialisation et cycle de vie du mod |
| Casino/ | Fonctionnalités et hooks des jeux de casino |
| Configuration/ | Paramètres et constantes |
| Diagnostics/ | Traces, RNG, CSV et diagnostics |
| UI/ | Interface graphique et interactions utilisateur |
| Tests/ | Tests autonomes sans dépendances Unity |
| Tools/ | Outils d'analyse |
| .run/ | Configurations Rider partagées |
| .github/workflows/ | Intégration continue |
| .githooks/ | Hooks Git locaux |

Créer de nouveaux modules lorsque les fonctionnalités le justifient, notamment Player/ et World/.

Ne pas créer de dossiers, classes, interfaces ou abstractions sans utilité concrète.

Les namespaces doivent correspondre à l'arborescence.

La classe principale MelonMod doit rester centrée sur le cycle de vie et l'orchestration des modules.

## 4. Conventions de développement

- Privilégier un code simple, lisible et maintenable.
- Respecter les conventions existantes avant d'en introduire de nouvelles.
- Séparer la logique métier, les hooks, l'interface et les diagnostics.
- Éviter la duplication et les valeurs magiques.
- Utiliser des noms de classes et de méthodes explicites.
- Utiliser l'anglais pour les identifiants du code.
- Utiliser le français pour les échanges, la documentation principale et les messages de commit.
- Commenter les comportements complexes, les contraintes techniques et les décisions non évidentes.
- Ne pas ajouter de commentaires qui répètent simplement le code.
- Ne pas ajouter de dépendance externe sans justification.
- Ne pas effectuer de refactoring hors du périmètre demandé.
- Préserver les fichiers en UTF-8 et respecter .gitattributes.

## 5. Contraintes Unity, Harmony et IL2CPP

Les hooks Harmony sur les méthodes IL2CPP constituent une partie sensible du projet.

Une compilation réussie ne garantit pas la stabilité à l'exécution.

Avant d'ajouter ou de modifier un hook :

- Examiner les signatures réelles dans les assemblies locales.
- Vérifier les surcharges et les types de paramètres.
- Identifier le rôle de la méthode dans le jeu.
- Identifier son contexte d'exécution : client, serveur ou local.
- Limiter les hooks aux méthodes nécessaires.
- Préserver les signatures et les conventions Harmony.

Ne jamais inventer une classe, une méthode, une signature ou un comportement du jeu.

Distinguer les faits observés dans le code ou les traces des hypothèses.

Ne pas réintroduire automatiquement des hooks précédemment désactivés pour cause de crash.

Historique important :

- Les hooks RPC des jeux de cartes ont provoqué des récursions et des stack overflows.
- Certaines instrumentations Blackjack ont entraîné des crashs natifs.
- RTBGameController.GetNetBetMultiplier a été identifié dans une pile fatale.
- Les hooks de coroutines et certaines méthodes de réinitialisation ont été désactivés par précaution.

Consulter CHANGELOG.md et CardHooks.txt avant toute modification des hooks de cartes.

Ne jamais activer massivement des hooks Harmony à des fins exploratoires.

## 6. Multijoueur

Le mod est destiné au solo et aux sessions privées consenties.

Ne pas supposer qu'une modification locale est automatiquement répliquée aux autres joueurs.

Distinguer systématiquement :

- L'état local du joueur.
- L'état autoritaire du serveur.
- La prédiction côté client.
- Les RPC.
- L'affichage des résultats.
- Les transactions financières en jeu.

Un résultat correct affiché chez l'hôte ne constitue pas une preuve que le client a appliqué ce résultat.

Ne pas annoncer une correction multijoueur comme fonctionnelle sans validation sur plusieurs clients.

Ne pas imposer l'installation du mod chez les autres participants sans en discuter préalablement.

## 7. Diagnostics

Préserver les diagnostics utiles au développement et à l'analyse des crashs.

- Conserver la compatibilité du format CSV sauf évolution explicitement demandée.
- Éviter les traces excessives dans les méthodes appelées à haute fréquence.
- Préserver les mécanismes de désactivation des diagnostics.
- Ne pas masquer silencieusement les erreurs importantes.
- Ne pas journaliser de données personnelles ou d'identifiants sensibles.

Les diagnostics sont distincts des fonctionnalités du mod et ne doivent pas modifier le comportement du jeu sans justification.

## 8. Interface graphique

Conserver Unity IMGUI tant qu'aucun changement de technologie n'est demandé.

L'interface doit être simple, cohérente et extensible.

- Séparer les composants graphiques de la logique métier.
- Préserver F8 comme raccourci principal d'ouverture et de fermeture.
- Éviter la multiplication des raccourcis clavier.
- Respecter la résolution de l'écran.
- Gérer correctement le curseur et les interactions avec le jeu.
- Ne pas afficher comme fonctionnelles des options non implémentées.

## 9. Compilation et tests

Commandes de référence :

Compilation Release :

`dotnet build -c Release`

Tests autonomes :

`dotnet run --project Tests/Tests.csproj -c Release`

Compilation via PowerShell :

`powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\Build.ps1`

Vérification Git :

`git diff --check`

`git diff --cached --check`

Après chaque modification significative :

1. Compiler le projet.
2. Exécuter les tests autonomes.
3. Vérifier le diff.
4. Ajouter ou adapter les tests si la modification concerne une logique testable indépendamment du jeu.

Les tests autonomes ne doivent pas dépendre de Unity, MelonLoader ou des DLL propriétaires du jeu.

Ne jamais prétendre avoir exécuté un test qui n'a pas réellement été lancé.

Les tests runtime et multijoueurs doivent être identifiés comme restant à effectuer lorsqu'ils n'ont pas été réalisés.

Ne pas installer automatiquement la DLL dans le jeu sans autorisation.

## 10. Git et conventions de commit

La branche principale est main.

Travailler sur des branches dédiées aux fonctionnalités, corrections et refactorings.

Exemples :

- feat/menu-ui
- feat/world-time
- feat/player-movement
- fix/multiplayer-sync
- refactor/casino
- ci/github-actions

Respecter Conventional Commits avec un scope et une description courte en français.

Exemples :

- feat(ui): ajout du menu déplaçable
- feat(world): ajout du changement d'heure
- fix(casino): correction de la synchronisation des résultats
- refactor(core): simplification du cycle de vie
- test(casino): ajout des tests de non-régression
- docs(readme): mise à jour des instructions
- ci(release): automatisation de la publication
- chore(release): préparation de la version

Ne jamais effectuer sans autorisation explicite :

- Un commit.
- Un push.
- Un merge ou un rebase.
- Une création de tag.
- Une publication GitHub.
- Une suppression de branche.
- Une opération Git destructive.

Ne pas écraser les modifications locales de l'utilisateur.

Ne pas utiliser git reset --hard, git clean -fd ou git push --force sans autorisation explicite.

## 11. Gestion des versions et publication

La version du mod est définie dans ScheduleI.ModMenu.csproj.

Cette propriété MSBuild est la source unique de vérité pour la version.

Ne pas ajouter de numéro de version codé en dur dans le code C# ou l'interface.

Ne pas modifier la version sans demande explicite.

Les évolutions doivent être documentées dans CHANGELOG.md lors de la préparation d'une release.

La publication repose sur :

- GitHub Actions pour les tests sur push, PR et tag.
- Release.ps1 pour la compilation et la publication locale automatisée.
- GitHub CLI pour les interactions avec GitHub.
- GitHub Releases pour la distribution des DLL.

Commandes de publication :

`.\Release.ps1 -DryRun`

`.\Release.ps1 -Version X.Y.Z`

Ne jamais exécuter une publication réelle sans autorisation explicite.

Ne jamais déplacer un tag existant ou écraser une release publiée.

Préserver la compatibilité PowerShell 5.1, notamment lors de la manipulation des tableaux JSON issus de GitHub CLI.

## 12. Sécurité et fichiers exclus

Le dépôt est public.

Ne jamais ajouter au dépôt :

- Les DLL propriétaires du jeu.
- Les assemblies IL2CPP générées.
- Les fichiers natifs du jeu.
- Les binaires de compilation.
- Les dossiers bin/ et obj/.
- Les logs et CSV de diagnostic.
- Les dumps mémoire.
- Les sauvegardes du jeu.
- Les tokens GitHub, identifiants ou secrets.
- Les configurations contenant des informations personnelles.

Seule la DLL compilée du mod et son checksum sont destinés à être publiés dans les GitHub Releases.

Ne pas contourner les exclusions Git existantes.

## 13. Méthode de travail

Pour chaque demande :

1. Examiner les fichiers concernés et l'état actuel du dépôt.
2. Comprendre le fonctionnement existant avant de le modifier.
3. Identifier les dépendances, les contraintes et les risques.
4. Pour une modification importante, présenter un plan avant l'implémentation.
5. Limiter les modifications au périmètre demandé.
6. Compiler et exécuter les tests appropriés.
7. Présenter un compte rendu des modifications.

Le compte rendu final doit préciser :

- Les fichiers modifiés.
- Les modifications fonctionnelles et techniques.
- Les tests réellement exécutés et leurs résultats.
- Les risques ou limitations identifiés.
- Les validations manuelles restantes.
- Un message de commit proposé en français.

En cas d'incertitude concernant une API du jeu, examiner les assemblies locales ou demander les informations nécessaires plutôt que d'inventer une solution.

L'objectif est de produire des modifications fiables, progressives et faciles à relire.
