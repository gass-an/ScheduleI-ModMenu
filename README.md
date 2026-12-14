# ScheduleI-ModMenu

Mod de casino pour Schedule I 0.4.7f12 sous Windows x64, avec MelonLoader 0.7.3 et Unity IL2CPP. Utiliser une sauvegarde de test en solo ou en coopération privée avec l’accord de tous. Le mod démarre en mode Normal.

## Compiler

Installer le SDK .NET 6 (6.0.428 testé) et lancer une première fois le jeu avec MelonLoader pour disposer des assemblies IL2CPP locales. Le projet utilise C# 10 et référence les DLL dans `MelonLoader/net6` et `MelonLoader/Il2CppAssemblies`.

Depuis la racine, choisir une des commandes suivantes selon l’installation du jeu.

```powershell
dotnet build -c Release
.\Build.ps1
.\Build.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\Schedule I'
```

Dans Rider, **Build Release** lance le script sans installation. **Build & Install** utilise explicitement `-Install` et remplace la DLL du mod.

## Installer

Jeu fermé, exécuter cette commande depuis la racine du dépôt pour compiler et installer le mod en remplaçant la DLL précédente.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Build.ps1 -Install
```

Pour une installation manuelle, copier `bin/Release/net6.0/ScheduleI.ModMenu.dll` dans `Schedule I/Mods/`. Retirer cette DLL pour désinstaller. Au lancement, vérifier que la version du mod affichée dans MelonLoader et dans le panneau correspond à `Version` dans [le projet](ScheduleI.ModMenu.csproj).

## Commandes des machines à sous

| Touche | Mode | Effet |
| --- | --- | --- |
| F6 | Normal | Conserve les tirages du jeu |
| F7 | Moi | Corrige les pertes de l’hôte local |
| F8 | Panneau | Affiche ou masque les commandes et compteurs |
| F9 | Tous | Corrige les pertes des tirages serveur interceptés, invités compris |
| F10 | Jackpot Moi | Vise trois Seven pour l’hôte local |
| F11 | Jackpot Tous | Vise trois Seven pour tous les tirages serveur interceptés |

Les modes Moi exigent une interaction synchrone de l’hôte sur la même machine pendant la même frame. Les requêtes différées ou distantes sont exclues. Les modes Tous nécessitent aussi l’autorité serveur.

Le jeu conserve ses trois appels RNG et calcule le paiement. F7 et F9 préservent les gains prédits et remplacent les pertes par Cherry/Lemon/Grape (gain brut attendu ×2). Une divergence de prédiction ramène ces modes à Normal pour les tirages suivants. F10 et F11 remplacent aussi les gains inférieurs au jackpot (gain brut attendu ×100). Une divergence seule ne les désactive pas. Une vérification supplémentaire examine les symboles dans les chemins StartSpin interceptés.

Le mod ne déclenche aucun tirage automatique et n’écrit directement ni dans le solde ni dans Random.state. Les compteurs indiquent des corrections de symboles. Un jackpot naturel ne les incrémente pas. Les RPC natifs peuvent échapper aux hooks et une désynchronisation reste possible. Vérifier le paiement sur chaque poste.

## Diagnostics

Sans désactivation, le démarrage doit signaler 13 hooks de machines, 18 de cartes (5 Blackjack et 13 Ride the Bus) et 1 financier. Les [hooks de cartes](CardHooks.txt) et le suivi financier sont en lecture seule. Les RPC de cartes, ResetCards, les coroutines, les hooks partagés CardController et PlayingCard et GetNetBetMultiplier restent exclus.

Jeu fermé, créer un fichier vide dans `Schedule I/UserData/ScheduleI-ModMenu/` pour désactiver le groupe correspondant au prochain lancement. Supprimer le fichier pour le réactiver.

| Fichier | Groupe |
| --- | --- |
| `disable-blackjack-trace.txt` | Blackjack |
| `disable-rtb-trace.txt` | Ride the Bus |
| `disable-money-trace.txt` | ChangeCashBalance, y compris hors casino |

Les fichiers `casino-*.csv` se trouvent dans le même dossier. Le journal capture la frame et le RNG sur le thread principal. Les traces Blackjack y sont vidées immédiatement, ce qui peut ajouter de la latence. Les identifiants de session et les événements de l’hôte ne suffisent pas à confirmer un paiement chez un invité.

```powershell
python .\Tools\Analyze.py "chemin\vers\casino-YYYYMMDD-HHMMSS-fff.csv"
```

L’analyse hors ligne rapproche les entrées et sorties par appel et estime l’avancement du RNG. Les interactions simultanées rendent le regroupement approximatif.

## Validation

Exécuter `dotnet run --project Tests -c Release` pour vérifier les calculs et le format CSV sans Unity ni DLL du jeu.

1. Charger une sauvegarde de test en Normal, contrôler les hooks et essayer une manche de chaque jeu de cartes.
2. Tester 3 tirages en F6, 10 en F7, 10 en F9 puis 3 en F10 et 3 en F11. Revenir à F6.
3. En coopération, alterner hôte et invité sur la même machine. Comparer la mise, les symboles finaux et le solde avant et après sur chaque poste. Contrôler les événements SpinMode et GetRandomSymbol du CSV.
4. En cas de crash, fermer le jeu, retirer la DLL et conserver les diagnostics localement.

## Organisation

- `Core/` orchestre les modules et les callbacks MelonLoader.
- `Casino/` regroupe Slots, Blackjack, RideTheBus et l’installation commune des hooks de cartes.
- `Diagnostics/` gère le CSV, les captures RNG et le suivi financier.
- `Configuration/` centralise les touches, les chemins et les seuils de journalisation.
- `UI/` gère les entrées et le panneau Unity.
- `Tools/` et `Tests/` contiennent l’analyse Python et les tests .NET autonomes.

Voir [l’historique des versions](CHANGELOG.md). Garder les DLL, journaux, CSV et dumps mémoire hors du dépôt.
