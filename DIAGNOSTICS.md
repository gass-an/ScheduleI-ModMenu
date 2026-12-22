# Fonctionnement des modes Slots et diagnostics

Ce document conserve les détails techniques utiles à l’analyse du mod. Pour installer la DLL publiée, voir le [README](README.md). Pour compiler et publier, voir [RELEASE.md](RELEASE.md).

## Modes des machines à sous

Le mod démarre en **Normal** et ne déclenche pas de tirage automatique. Dans **Casino → Slots**, **Gains** préserve les gains prédits et remplace les pertes admissibles par Cherry/Lemon/Grape (gain brut attendu ×2). **Jackpot** vise trois Seven (gain brut attendu ×100), y compris à la place de gains inférieurs. Le jeu conserve ses trois appels RNG et calcule lui-même le paiement ; le mod n’écrit directement ni dans le solde ni dans `Random.state`.

**Moi** cible l’interaction locale synchrone de l’hôte, sur la même machine et la même frame. Les requêtes différées ou distantes sont exclues. **Tous** nécessite l’autorité du serveur et vise les tirages interceptés côté serveur, invités compris. Une divergence de prédiction ramène **Gains** à Normal pour les tirages suivants ; une divergence seule ne désactive pas **Jackpot**. Une vérification supplémentaire examine les symboles dans les chemins `StartSpin` interceptés.

Les compteurs du menu mesurent les corrections de symboles : un jackpot naturel ne les incrémente pas. Les RPC natifs peuvent échapper aux hooks. Le résultat affiché chez l’hôte ne prouve ni la synchronisation ni le paiement chez un invité ; comparez les symboles et les soldes sur chaque poste.

## Journaux et groupes de hooks

Sans fichier de désactivation, le démarrage doit signaler **13 hooks Slots**, **18 hooks de cartes** (5 Blackjack, 13 Ride the Bus) et **1 hook financier**, soit **32**. Les [hooks de cartes](CardHooks.txt) et le suivi financier servent aux diagnostics en lecture seule. Les RPC de cartes, `ResetCards`, les coroutines, les hooks partagés `CardController` et `PlayingCard`, ainsi que `GetNetBetMultiplier`, restent exclus.

Jeu fermé, créez un fichier vide dans `Schedule I/UserData/ScheduleI-ModMenu/` pour désactiver un groupe au prochain lancement ; supprimez-le pour le réactiver :

| Fichier | Groupe désactivé |
| --- | --- |
| `disable-blackjack-trace.txt` | Traces Blackjack |
| `disable-rtb-trace.txt` | Traces Ride the Bus |
| `disable-money-trace.txt` | Trace `ChangeCashBalance`, y compris hors casino |

Les `casino-*.csv` sont écrits dans le même dossier. Ils contiennent notamment la frame et l’état RNG observé sur le thread principal. Les traces Blackjack sont vidées immédiatement, ce qui peut ajouter de la latence. Les événements de l’hôte et les identifiants de session ne suffisent pas à prouver un paiement chez un invité.

Pour analyser un CSV hors ligne :

```powershell
python .\Tools\Analyze.py "chemin\vers\casino-YYYYMMDD-HHMMSS-fff.csv"
```

L’outil rapproche les entrées et sorties par appel et estime l’avancement du RNG. Des interactions simultanées rendent ce regroupement approximatif.

## Validation en jeu

1. Chargez une sauvegarde de test en Normal, contrôlez le nombre de hooks, puis essayez une manche de chaque jeu de cartes.
2. Ouvrez et fermez le menu plusieurs fois avec F8 ; vérifiez les commandes du personnage, le curseur, la position persistante, les onglets et une faible résolution.
3. Testez les modes Slots en revenant à Normal entre les séries de tirages.
4. En coopération privée consentie, alternez hôte et invité sur une même machine. Comparez mise, symboles finaux et solde avant/après **sur chaque poste** ; rapprochez-les des événements `SpinMode` et `GetRandomSymbol` du CSV.
5. En cas de crash, fermez le jeu, retirez la DLL de `Mods` et conservez localement les journaux et CSV pour l’analyse.

### Vol, noclip et raccourcis après fermeture du menu

1. Associez le vol à une touche et le noclip à un bouton de souris. Rechargez la partie et essayez les deux raccourcis à pied, avant d’ouvrir le menu ou l’inventaire. Le jeu peut déjà avoir enregistré `FilterPanel` alors que son contenu est masqué.
2. Activez le vol depuis **Joueur**, fermez avec F8 et vérifiez les déplacements, la montée et la descente. Passez en noclip avec la souris, puis revenez à pied avec une seconde pression. Répétez après fermeture par Échap et par le bouton X.
3. Vérifiez que la pause, un dialogue et une zone de saisie bloquent les raccourcis. Après fermeture, contrôlez la reprise du déplacement, la caméra et les commandes natives. Vérifiez aussi un raccourci **Monde**.
4. Changez les vitesses et le saut puis quittez la partie en noclip. Relancez le jeu. Avant d’ouvrir le menu, vérifiez le retour en Marche, la vitesse au sol et le saut. Contrôlez ensuite la vitesse de vol. Rétablissez le déplacement d’origine et vérifiez les valeurs après une nouvelle connexion.
5. Associez une commande au menu et tentez de la réutiliser pour le casino. Vérifiez que le conflit conserve les deux associations précédentes. Pendant la capture, essayez F8 et Échap. Testez ensuite la fermeture et la réouverture avec la commande personnalisée.

### Météo et coopération privée

Dans la version 0.4.7f12, `EnvironmentManager.WeatherSequences` fournit les choix de la scène. `GetCurrentWeather` lit le profil actif, le profil voisin et leur mélange. Le serveur traite `SetWeatherSequence` et crée les volumes réseau. FishNet transmet l’initialisation de chaque `WeatherVolume` aux observateurs. `SetRandomWeatherSequence` correspond au choix quotidien effectué par le jeu au réveil.

1. Placez l’hôte et un invité au même endroit à l’extérieur. Comparez le ciel et les précipitations. Si l’invité utilise déjà le mod, vérifiez que la météo est en lecture seule.
2. Après confirmation de l’accord, passez du ciel dégagé à la forte pluie puis à une séquence évolutive. Comparez les effets sur chaque poste à la même heure. Testez **Cycle naturel**, le réveil et l’arrivée d’un invité en cours de partie.
3. Vérifiez que le changement de groupe bloque les nouvelles commandes météo et casino jusqu’à une nouvelle confirmation. Contrôlez les journaux Unity et FishNet pour détecter une erreur de création ou de retrait des volumes.
