# Historique des versions

## 0.5.0

### Joueur
- Ajout du vol et du noclip avec vitesse réglable.
- Réglage de la vitesse de déplacement et de la hauteur du saut.
- Protection contre les volumes d'eau en noclip.
- Conservation des paramètres après les interactions et les réapparitions.
- Sauvegarde automatique des préférences de déplacement entre les lancements du jeu.

### Monde
- Affichage et modification de l'heure.
- Réglage de la vitesse du temps, gel et reprise de l'horloge.
- Modification de la météo à partir des séquences natives du jeu.
- Rétablissement du cycle météorologique naturel.

### Raccourcis
- Raccourcis clavier et souris configurables pour les fonctionnalités Joueur, Monde et Casino.
- Personnalisation de la touche d'ouverture du menu, avec F8 en secours.
- Sauvegarde automatique des associations et détection des conflits.

### Interface
- Fermeture du menu avec Échap.
- Suppression des onglets Debug et Paramètres.
- Amélioration des dimensions et du défilement du menu.

### Corrections et améliorations
- Amélioration de la restauration des commandes et des collisions du joueur.
- Sécurisation de la sortie du noclip.
- Gestion des autorisations et des changements de participants en coopération.
- Amélioration de la stabilité générale et enrichissement des tests automatisés.

## 0.4.2 - UI

- Thème sombre et accents verts pour le menu IMGUI.
- Barre de titre avec version et fermeture, onglets colorés, sections Slots et compteurs plus lisibles.
- Barre d'état indiquant le mode actif et F8 ; retrait des traces temporaires du premier rendu.

## 0.4.1 — Automatisation de la publication

- Ajout de l'intégration continue avec GitHub Actions.
- Exécution automatique des tests sur les push, PR et tags.
- Ajout d'un hook pre-commit facultatif.
- Automatisation de la compilation et de la publication des releases.
- Distribution de la DLL prête à installer avec son checksum SHA-256.
- Ajout du profil Rider Publish Release.

Aucune modification du gameplay.

## 0.4.0 — Réorganisation du code

- Séparation du cycle de vie, des jeux, des diagnostics, de la configuration et du panneau.
- Conservation des 32 hooks actifs de la 0.3.5. Suppression des déclarations de cartes inactives.
- MelonLoader et le panneau affichent la version du mod définie dans le projet MSBuild.
- Tests autonomes du RNG, des combinaisons et du CSV. Analyse déplacée dans `Tools`.
- Ajout du profil Rider de compilation seule.

## 0.3.5 - isolation du crash Ride the Bus

Le minidump 23:02 identifie le wrapper IL2CPP vers managed GetNetBetMultiplier dans la pile fatale (ExecutionEngineException). Ce hook est exclu de la liste active; les autres hooks restent inchanges. Attendu : 13 slots, 5 Blackjack, 13 Ride the Bus, 1 financier, soit 32 hooks si aucun fichier disable-* ne les desactive. Supprimer disable-rtb-trace.txt jeu ferme pour reactiver les 13 hooks RTB restants. Le hook GetNetBetMultiplier reste exclu meme dans ce cas. Correctif cible, non compile ni teste sous Windows.

## 0.3.4 — isolation du crash Blackjack

Le journal 0.3.2 s'arrete sans exception et ne permet pas d'identifier le hook fautif. Cette version conserve seulement 5 hooks Blackjack (DrawCard, GetHandScore, HitClicked, StandClicked, LocalPlayerReadyForInput), et les 14 hooks Ride the Bus de 0.3.3. Les 13 hooks slots et le hook financier restent inchanges. Total attendu : 33 hooks. Les traces Blackjack sont videes vers le fichier a chaque entree/sortie sur le thread principal. Cela peut ajouter des latences de diagnostic et ne garantit pas la persistance en cas de crash natif. Les noms de methodes sont maintenant correctement echappes en CSV.

Pour isoler un jeu sans recompiler, creer un fichier vide `disable-blackjack-trace.txt` ou `disable-rtb-trace.txt` dans `UserData/ScheduleI-ModMenu/`, jeu ferme. Supprimer le fichier pour reactiver les hooks au prochain lancement. Le fichier `disable-money-trace.txt` reste supporte. Tester une sauvegarde locale avant une session multijoueur. Le build et le runtime Windows ne sont pas valides ici.

## 0.3.3 — diagnostic reseau et paiement

Conserve les modes existants et les 27 hooks cartes prudents de 0.3.2. Un seul nouveau hook : MoneyManager.ChangeCashBalance(float, bool, bool). Entree : delta demande, deux arguments booleens bruts, solde local avant. Sortie : solde local apres. Le hook trace aussi les operations hors casino : ne pas confondre une vente ou un achat avec un paiement de machine. Aucune ecriture de solde ni nouvelle interception de RPC.

Les hooks machines deja existants ajoutent machine (pointeur valable seulement dans la session), client (ID FishNet de session lorsque disponible), server et spinning. Les arguments du RPC lecteur identifient l'emetteur, et ceux de la logique/du RPC observateur identifient le joueur vise. Les identifiants ne constituent pas une preuve que le client a effectivement applique le paiement. Aucun nom, Steam ID ou adresse IP ajoute. Les donnees de diagnostic restent sur le PC hote.

Attendu au lancement : 13/13 machines, 27/27 cartes, Money diagnostics ready: 1/1 hook (read-only). Total 41. Tester d'abord le chargement d'une sauvegarde de test en Normal. En coop privee avec accord, une seule machine et un seul joueur a la fois : 3 tirages hote Normal, 3 invite Normal, 3 invite Tous, 3 invite Jackpot Tous. Noter la mise, le solde cash avant/apres et les symboles finaux vus sur chaque PC pour chaque tirage. Aucune installation chez les invites. Les logs hote ne peuvent pas reveler les appels executes exclusivement sur un PC invite. Ne pas utiliser les compteurs de correction comme preuve de paiement.

En cas de crash : fermer le jeu et desactiver la DLL. Pour isoler uniquement le nouveau hook de solde, creer UserData/ScheduleI-ModMenu/disable-money-trace.txt avant de relancer ; le supprimer pour reactiver ce hook au prochain demarrage. Les enrichissements des hooks machines restent actifs.

Le nouveau code de diagnostic n'a pas ete compile ni teste sous Windows. Signatures et noms de types compares aux assemblies IL2CPP fournis.

## 0.3.2 : diagnostic cartes reduit

La 0.3.1 boucle dans RpcLogic___SendCardFaceUp_310431262 pendant RTBGameController.ResetCards. Le correctif desactive par precaution tous les hooks RPC des jeux de cartes, les hooks CardController et PlayingCard, les hooks ResetCards et les coroutines, ainsi que les autres methodes non selectionnees. Les 27 hooks autorises couvrent les interfaces Blackjack/RTB et les fonctions de tirage, score, gain et validation selectionnees. Les 13 hooks machines a sous sont conserves. Les signatures d'origine restent dans le code mais seuls les hooks autorises sont installes. CardHooks.txt liste les hooks cartes actifs. Le correctif de compilation HarmonyLib.Harmony est inclus.

Attendu : 13/13 hooks machines et 27/27 hooks cartes, soit 40. Tester d'abord le chargement d'une sauvegarde de test en mode Normal, puis une manche de chaque jeu. Certains tirages inlines peuvent ne pas etre traces. Ce correctif est une mesure d'isolation, pas une validation du fonctionnement runtime. En cas de crash, fermer le jeu et retirer la DLL du dossier Mods ; conserver les CSV et logs. Compilation et tests runtime non effectues dans cet environnement.
