# CasinoRngDebugger 0.3.5 — Schedule I 0.4.7f12 / MelonLoader 0.7.3

Prototype pour sauvegarde solo ou coop privee avec accord de tous. Demarre en mode Normal. Les 13 hooks de diagnostic sont conserves. Cette revision n'a pas ete compilee ni executee sous Windows.

## Modes

- F6 Normal : comportement original.
- F7 Moi : ne bloque plus E. Corrige les pertes lors des interactions locales synchrones du joueur hote, identifiees par le scope de HandleInteracted, la frame et le pointeur de la machine. Les requetes distantes/differees ne sont pas selectionnees. Requiert solo/hote.
- F9 Tous : selectionne les tirages serveur, y compris ceux des invites. Les deux modes laissent les trois appels RNG naturels s'executer, conservent les combinaisons gagnantes predites et remplacent les perdantes par Cherry/Lemon/Grape (MiniWin x2). Une verification de secours examine aussi le tableau de symboles dans les hooks StartSpin et RPC accessibles. Pas de modification directe de Random.state ou du solde, pas d'auto-spin. En cas de divergence RNG, retour en Normal pour les tirages suivants. Les gains naturels sont preserves si la prediction est exacte ; une divergence ou un hook inline peut affecter ce comportement.
- F10 Jackpot Moi : meme selection locale que F7, mais force Seven/Seven/Seven (gain brut attendu x100) pour chaque tirage selectionne. Les tirages des invites restent normaux.
- F11 Jackpot Tous : meme selection serveur que F9, mais force Seven/Seven/Seven pour chaque tirage selectionne, invites compris si le chemin serveur est intercepte.
- F8 : panneau. Compteurs distincts gains et jackpots corriges, pas une preuve de gain effectivement credite. Un jackpot naturel n'incremente pas le compteur de corrections.

Les modes jackpot remplacent les symboles, y compris les gains naturels inferieurs au jackpot. Ils ne modifient pas directement Random.state, la mise ou le solde. Le jeu conserve ses appels RNG et calcule lui-meme le gain. Aucun tirage automatique sans interaction E. Une divergence RNG est journalisee mais ne desactive pas a elle seule un mode jackpot, puisque sa cible ne depend pas de la prediction.

La correction vise les symboles envoyes/affiches, mais les RPC natifs peuvent etre inlines ou ignores selon le client. La desynchronisation deja observee impose un test avec chaque invite. Aucune garantie de zero perte avant validation.

## Installer

Fermer le jeu, extraire dans un dossier distinct, verifier le code et Build.ps1. Si Windows bloque le script telecharge, debloquer ce fichier seulement apres verification (`Unblock-File -LiteralPath .\Build.ps1`). Garder Defender actif. Puis :

`powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\Build.ps1 -Install`

SDK .NET 6.0.428 compatible. Le script remplace la DLL precedente. Verifier version 0.3.5 et les hooks au demarrage. Revenir a Normal avec F6 ou retirer Mods/CasinoRngDebugger.dll jeu ferme.

## Tests

Sauvegarde de test : F6 3 tirages, F7 10 tirages, F9 10 tirages. Puis F10 3 tirages et F11 3 tirages : attendre Seven/Seven/Seven et gain brut 100 fois la mise, soit un gain net de 99 fois la mise si le paiement normal fonctionne. F6 revient au comportement original. En coop privee avec accord, alterner hote/invite sur la meme machine. F7 : hote corrige, invite normal. F9 : les deux corriges si le chemin serveur est intercepte. F10 : seul hote jackpot ; F11 : hote et invites jackpot si le chemin serveur fonctionne. Comparer les trois symboles finaux sur chaque PC et le solde avant/apres. Une perte ou une difference de solde invalide la garantie. Quitter normalement et envoyer CSV et log MelonLoader. Les lignes SpinMode et GetRandomSymbol identifient le scope, la prediction et les symboles modifies.

CSV : Schedule I/UserData/CasinoRngDebugger/casino-*.csv. Les hooks peuvent perturber les timings ; l'interface et la correction en coop restent a valider. Aucun changement direct de sauvegarde, pas d'acces reseau propre au mod.


## Correctif 0.3.2 : diagnostic cartes reduit

La 0.3.1 boucle dans RpcLogic___SendCardFaceUp_310431262 pendant RTBGameController.ResetCards. Le correctif desactive par precaution tous les hooks RPC des jeux de cartes, les hooks CardController et PlayingCard, les hooks ResetCards et les coroutines, ainsi que les autres methodes non selectionnees. Les 27 hooks autorises couvrent les interfaces Blackjack/RTB et les fonctions de tirage, score, gain et validation selectionnees. Les 13 hooks machines a sous sont conserves. Les signatures d'origine restent dans le code mais seuls les hooks autorises sont installes. CardHooks.txt liste les hooks cartes actifs. Le correctif de compilation HarmonyLib.Harmony est inclus.

Attendu : 13/13 hooks machines et 27/27 hooks cartes, soit 40. Tester d'abord le chargement d'une sauvegarde de test en mode Normal, puis une manche de chaque jeu. Certains tirages inlines peuvent ne pas etre traces. Ce correctif est une mesure d'isolation, pas une validation du fonctionnement runtime. En cas de crash, fermer le jeu et retirer la DLL du dossier Mods ; conserver les CSV et logs. Compilation et tests runtime non effectues dans cet environnement.

## 0.3.3 — diagnostic reseau et paiement

Conserve les modes existants et les 27 hooks cartes prudents de 0.3.2. Un seul nouveau hook : MoneyManager.ChangeCashBalance(float, bool, bool). Entree : delta demande, deux arguments booleens bruts, solde local avant. Sortie : solde local apres. Le hook trace aussi les operations hors casino : ne pas confondre une vente ou un achat avec un paiement de machine. Aucune ecriture de solde ni nouvelle interception de RPC.

Les hooks machines deja existants ajoutent machine (pointeur valable seulement dans la session), client (ID FishNet de session lorsque disponible), server et spinning. Les arguments du RPC lecteur identifient l'emetteur, et ceux de la logique/du RPC observateur identifient le joueur vise. Les identifiants ne constituent pas une preuve que le client a effectivement applique le paiement. Aucun nom, Steam ID ou adresse IP ajoute. Les donnees de diagnostic restent sur le PC hote.

Attendu au lancement : 13/13 machines, 27/27 cartes, Money diagnostics ready: 1/1 hook (read-only). Total 41. Tester d'abord le chargement d'une sauvegarde de test en Normal. En coop privee avec accord, une seule machine et un seul joueur a la fois : 3 tirages hote Normal, 3 invite Normal, 3 invite Tous, 3 invite Jackpot Tous. Noter la mise, le solde cash avant/apres et les symboles finaux vus sur chaque PC pour chaque tirage. Aucune installation chez les invites. Les logs hote ne peuvent pas reveler les appels executes exclusivement sur un PC invite. Ne pas utiliser les compteurs de correction comme preuve de paiement.

En cas de crash : fermer le jeu et desactiver la DLL. Pour isoler uniquement le nouveau hook de solde, creer UserData/CasinoRngDebugger/disable-money-trace.txt avant de relancer ; le supprimer pour reactiver ce hook au prochain demarrage. Les enrichissements des hooks machines restent actifs.

Le nouveau code de diagnostic n'a pas ete compile ni teste sous Windows. Signatures et noms de types compares aux assemblies IL2CPP fournis.

## 0.3.4 — isolation du crash Blackjack

Le journal 0.3.2 s'arrete sans exception et ne permet pas d'identifier le hook fautif. Cette version conserve seulement 5 hooks Blackjack (DrawCard, GetHandScore, HitClicked, StandClicked, LocalPlayerReadyForInput), et les 14 hooks Ride the Bus de 0.3.3. Les 13 hooks slots et le hook financier restent inchanges. Total attendu : 33 hooks. Les traces Blackjack sont videes vers le fichier a chaque entree/sortie sur le thread principal. Cela peut ajouter des latences de diagnostic et ne garantit pas la persistance en cas de crash natif. Les noms de methodes sont maintenant correctement echappes en CSV.

Pour isoler un jeu sans recompiler, creer un fichier vide `disable-blackjack-trace.txt` ou `disable-rtb-trace.txt` dans `UserData/CasinoRngDebugger/`, jeu ferme. Supprimer le fichier pour reactiver les hooks au prochain lancement. Le fichier `disable-money-trace.txt` reste supporte. Tester une sauvegarde locale avant une session multijoueur. Le build et le runtime Windows ne sont pas valides ici.

## 0.3.5 - isolation du crash Ride the Bus

Le minidump 23:02 identifie le wrapper IL2CPP vers managed GetNetBetMultiplier dans la pile fatale (ExecutionEngineException). Ce hook est exclu de la liste active; les autres hooks restent inchanges. Attendu : 13 slots, 5 Blackjack, 13 Ride the Bus, 1 financier, soit 32 hooks si aucun fichier disable-* ne les desactive. Supprimer disable-rtb-trace.txt jeu ferme pour reactiver les 13 hooks RTB restants. Le hook GetNetBetMultiplier reste exclu meme dans ce cas. Correctif cible, non compile ni teste sous Windows.
