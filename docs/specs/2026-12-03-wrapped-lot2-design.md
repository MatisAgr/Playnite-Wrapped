# Playnite Wrapped — Lot 2 : plus de stats, d'interaction et de partage

> **Summary (English):** The second batch of features after v0.1, in three blocks. Block A adds stats and slides (unplayed games, developer studios, play-time milestones, returning games, player generation, timeline, comparison with the previous period). Block B adds interaction (pause, mouse, grid period picker, podium game, quiz). Block C adds sharing and media (large share card, sounds, music, GIF and MP4 export). Blocks D to F record feedback rounds. The document lists what is done and what is next. It is written in French.

Suite du design initial (`2026-12-03-playnite-wrapped-design.md`), après tes retours du 3 décembre 2026.

## Pourquoi

La v0.1 marche et elle a le bon style. Le lot 2 la rend plus riche à lire, plus vivante à manipuler, et plus facile à partager. Le mode plein écran et la manette viendront plus tard.

## Ordre de réalisation

Trois blocs, dans cet ordre. Chacun est utilisable dès qu'il est fini.

1. **Bloc A, nouvelles stats et slides** : c'est la matière ; les blocs B et C la réutilisent.
2. **Bloc B, interaction** : pause, souris, sélecteur en grille, jeu du podium, quiz.
3. **Bloc C, partage et médias** : grande carte, sons, musique, export GIF et MP4.

## Bloc A — Nouvelles stats et slides

| Slide ou bloc | Contenu | Mes choix (à corriger si besoin) |
|---|---|---|
| **La pile de la honte** | Nombre de jeux possédés jamais lancés, avec leurs couvertures en fond flou. Puis **« Et si tu essayais… »** : un jeu de ta bibliothèque, jamais ou à peine lancé, qui colle à tes genres favoris. | « Jamais lancé » : aucune session GameActivity et un temps de jeu Playnite nul, jeux masqués exclus. Recommandation : score = somme des parts de tes genres présents dans le jeu, départagé par la note critique ou communauté. On affiche la raison : « 29 % de ton temps sur des Shooter ». |
| **Éditeurs et studios** | Top 3 des développeurs et des éditeurs par temps de jeu. | Le temps d'un jeu est réparti à parts égales entre ses studios, comme pour les genres. |
| **Les paliers** | « 3 jeux ont passé le cap des 100 h » pour les paliers 10, 50, 100, 200, 500 et 1000 h, avec les jeux concernés en fond, et la comparaison avec la période précédente. | Le cumul vient de toutes les sessions GameActivity jusqu'à la fin de la période. Un jeu compte pour le plus haut palier franchi pendant la période. |
| **Retours en grâce** | Les jeux relancés après une longue absence : « Revenu après 2 ans ». | Absence d'au moins 180 jours avant le début de la période (90 jours pour une semaine ou un mois). |
| **Jeux terminés à 100 %** | Leurs couvertures, dans la slide Succès. | Ajouté à la slide existante quand il y en a. |
| **Top 5 des succès les plus rares** | Comme le top 5 des jeux : icône, nom, **description**, jeu et % mondial. | La description est lue chez SuccessStory et PlayniteAchievements quand elle existe. |
| **Ta génération de joueur** | « Ton cœur de jeu bat en 2016 », l'époque correspondante (« Génération PS2 ») et un âge deviné pour rire : « On te donne environ 28 ans ». | Année = année de sortie médiane pondérée par le temps joué. L'âge part de l'époque de tes jeux les plus anciens (15 % les plus vieux), en supposant qu'on y jouait vers 12 ans. Présenté comme une devinette. |
| **La timeline** | Une frise qui défile doucement sur la période. Les jeux apparaissent au moment où tu les as lancés pour la première fois dans la période. | Par jour pour une semaine ou un mois, par semaine pour une année. |
| **Comparaison avec la période d'avant** | Petites pastilles ▲/▼ sur le rythme (sessions, jours de jeu, durée moyenne). | Comme la pastille du temps total. |

## Bloc B — Interaction

- **Pause et souris :**
  - Un bouton pause/lecture à côté des barres de progression, et la barre Espace met en pause. Pour avancer : → ou Entrée.
  - Au survol :
    - les icônes de succès affichent le nom, la description et le jeu ;
    - les cases de la carte de chaleur affichent par exemple « mardi, 21 h : 3 h 20 » ;
    - les jeux du top affichent leurs sessions.
  - Pendant un survol, la story se met en pause toute seule.
- **Sélecteur en grille, à la place des flèches :**
  - **Année** : une tuile par année.
  - **Mois** : les 12 mois de l'année choisie.
  - **Semaine** : les semaines du mois choisi.
  - Chaque tuile affiche les heures jouées et une teinte selon l'intensité. Les tuiles sans données sont grisées et ne sont pas cliquables. Les flèches du clavier se déplacent dans la grille.
- **Devine ton podium :** avant la révélation du jeu n°1, la story montre 6 couvertures : tes 3 premiers et 3 autres jeux joués. Tu cliques ton top 3 dans l'ordre, puis le vrai podium se révèle avec ton score. La story ne bouge pas tant que tu n'as pas répondu, et un bouton « Passer » existe.
- **Quiz :**
  - Un bouton « Quiz » dans le sélecteur lance un mode à part, 10 questions par partie, avec 4 choix et la bonne réponse expliquée.
  - Les questions sont tirées de plus de 30 modèles, chacun décliné sur tes données. Exemples :
    - « Sur quel jeu as-tu passé le plus de temps en mars ? »
    - « Combien d'heures sur X ? »
    - « Quel jour de la semaine joues-tu le plus ? »
    - « De quel jeu vient ton succès le plus rare ? »
    - « Quel jeu as-tu relancé après le plus longtemps ? »
  - Score à la fin.

## Bloc C — Partage et médias

- **Grande carte de partage :**
  - Format 1080 × 2400, exportée en ×2 (2160 × 4800) pour rester nette.
  - Elle contient :
    - un **podium** du top 3 ;
    - les chiffres clés ;
    - le genre et le profil ;
    - la génération ;
    - **tous les trophées gagnés**, avec leur nom.
  - La petite carte actuelle reste à l'écran, et l'export produit la grande.
- **Sons :** de petits sons générés par le plugin, sans aucun fichier sous droits : passage de slide, révélation, badge, tic du compteur. Ils se coupent dans les réglages, avec un réglage de volume.
- **Musique :** les musiques de tes jeux via l'extension **UniPlaySong** quand elle est installée (la musique suit le jeu à l'écran). Sinon, une musique générée par le plugin. Lecture en boucle, fondu à l'entrée et à la sortie, volume baissé pendant la pause. *(Retour du 4 décembre : remplace « ton propre fichier ».)*
- **Export vidéo :** deux boutons sur le résumé, « Vidéo » et « GIF ».
  - **MP4** : 1080p à 30 images/s, encodé avec **l'encodeur H.264 intégré à Windows** (Media Foundation). Rien n'est téléchargé.
  - **GIF** : un diaporama 960 × 540, une image fixe par slide (prise une fois ses animations finies), 3 secondes chacune.
  - Chaque image est calculée l'une après l'autre, pas filmée en direct. Le rendu est donc fluide même si le PC rame pendant l'export.
  - L'export tourne en arrière-plan : une pastille en bas à gauche montre la progression et permet d'annuler. On peut continuer la story, ou fermer Wrapped : une notification Playnite dit quand le fichier est prêt.
  - Les éditions Windows « N » sans le pack média : le plugin le détecte et ne propose alors que le GIF.

## Bloc D — Retours du 4 décembre 2026

À faire après le quiz, avant le bloc C (sauf la musique, qui reste dans le bloc C).

- **Pause automatique :** toute interaction dans une diapo (clic sur un élément, glisser, molette) met la story en pause.
- **Effet de survol :** tout élément qui réagit (info-bulle ou clic) grossit légèrement au survol.
- **Sélecteur allégé :** la grille de semaines, mois ou années est repliée. Un bouton « Choisir une autre période » l'affiche.
- **Pas de spoiler sur l'accueil :** tant que le Wrapped d'une période n'a pas été vu jusqu'au résumé, l'accueil montre des couvertures avec un « ? » au lieu du podium, et le fond est la couverture d'un jeu de la période tiré au hasard. Une fois vu, les vraies infos restent affichées.
- **Bouton « ? » :** dans le sélecteur, mis en avant au premier lancement. Il ouvre une fenêtre avec les extensions utiles (GameActivity, PlayniteAchievements ou SuccessStory, UniPlaySong) et à quoi chacune sert, l'auteur Tisma et le lien GitHub.
- **Studios :** seulement les développeurs, présentés comme le top des jeux : heures par studio et petites couvertures de ses jeux à côté. Les éditeurs disparaissent.
- **Pile de la honte :** recommandation plus fine. On compare chaque jeu jamais lancé aux jeux joués, genres et tags pondérés par leur position (les premiers comptent plus), et on l'explique par des exemples : « Car tu as joué à X et Y ».
- **Succès le plus rare :** sa description s'affiche.
- **Ton rythme :** « par rapport à 2025 » à côté du titre, dans le style des pastilles, et des icônes Windows (Segoe) à la place des actuelles.
- **Marathon :** une diapo pour la plus longue session d'une traite (le jeu et sa durée), puis une diapo top 5 des jeux classés par leur plus longue session.
- **Plus longue série :** des repères de temps sous le graphique (mois abrégés pour une année, jours pour un mois ou une semaine).
- **Manette :** contrôle à la manette quand une manette est branchée et que Playnite est en mode plein écran.
- **CLAUDE.md** pour le dépôt.

## Bloc E — Retours du 4 décembre 2026 (soir)

Déjà fait dans la journée :

- **Survol :** les info-bulles qui répétaient un texte déjà affiché sont retirées.
- **Sons et musique** du bloc C, réglables dans les paramètres.
- **Carte de partage :** au choix horizontale (1920 × 1080, affichée en grand sur la dernière slide) ou verticale (1080 × 2400), exportée en ×2. Coins arrondis jusque dans l'ombre.

À faire, dans cet ordre :

- **Son et musique séparés :** deux boutons en haut à droite, un pour les effets sonores, un pour la musique. Chacun est retenu d'une ouverture à l'autre. Ils remplacent le bouton muet unique.
- **Jeu recommandé :**
  - un bouton « Autre idée » propose le jeu suivant du classement, avec sa raison ;
  - un bouton « Mettre de côté » ajoute au jeu, dans Playnite, le tag « Wrapped : pour plus tard ». Les jeux mis de côté ne sont plus proposés.
- **Couvertures cliquables :** un clic sur une couverture ouvre une fiche du jeu par-dessus la slide : temps et sessions sur la période, première et dernière session, et un bouton « Voir dans Playnite ». La story se met en pause pendant ce temps.
- **Quiz :** plus de modèles de questions (au moins 45).
- **Fun facts :** plus de comparaisons (au moins 20).
- **Multilingue :** en plus du français et de l'anglais : espagnol, allemand, italien et portugais du Brésil. La langue suit celle de Playnite, avec l'anglais en secours.
- **Export vidéo** du bloc C (MP4 et GIF).

Tout le bloc E est fait. En plus : un guide pour contribuer aux traductions (`docs/TRANSLATING.md`) et un vérificateur (`tools/checkloc.py`).

Pas de release pour l'instant : on continue les fonctionnalités.

## Bloc F — Retours du 4 décembre 2026 (nuit)

Fait :

- **Plus rapide :** les fichiers des extensions sont lus en parallèle, les couvertures sont décodées en arrière-plan avant la story, et la grille des périodes ne calcule plus que le temps de jeu de chaque tuile. Sur ta bibliothèque : chargement 600 → 210 ms, ouverture de la story 1,1 s → 0,4 s.
- **Timeline :** le mois et l'année tiennent entiers à l'écran, sans défilement.
- **Trophées :** un bouton sous « ? » (ou la touche T) liste tous les trophées avec leur règle ; ceux gagnés sur la période sélectionnée sont mis en avant.
- **Vidéo :** qualité (720p à 2160p) et images par seconde (24, 30, 60) dans les paramètres.
- **Langue :** suit Playnite par défaut (fr_CA → français, pt_PT → portugais du Brésil), ou se choisit dans les paramètres. Les dates et nombres suivent la langue choisie.
- **Extensions manquantes :** l'aide affiche un bouton « Installer » qui ouvre la page de l'extension dans Playnite.
- **UniPlaySong :** la musique suit le jeu mis en avant sur la slide (sa musique UniPlaySong), sinon la musique par défaut d'UniPlaySong, sinon la musique générée. Le lecteur d'UniPlaySong se met en pause le temps du Wrapped.

## Hors lot

Rien pour l'instant.

## Risques

- **Le rendu image par image** demande que toutes les animations passent par un même « chef d'orchestre » qu'on peut avancer à la main. C'est un gros changement interne dans `Anim`, invisible pour toi mais délicat. Je le fais en premier dans le bloc C et je le vérifie sur une slide avant de tout brancher.
- **L'encodage MP4** passe par des appels bas niveau à Windows. C'est la partie la plus technique du lot.
- **Les descriptions de succès** dépendent de ce que les deux extensions stockent vraiment. Je vérifierai sur tes données.
