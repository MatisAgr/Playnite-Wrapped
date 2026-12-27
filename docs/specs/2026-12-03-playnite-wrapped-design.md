# Playnite Wrapped — Document de conception

> **Summary (English):** The original design for Playnite Wrapped, a Playnite plugin that turns a week, month or year of play into an animated slide story. It reads GameActivity, PlayniteAchievements and SuccessStory data. The document covers goals and non-goals, the user experience, architecture, calculation rules, and who made each decision. The document itself is in French.

*3 décembre 2026 · nom provisoire : « Playnite Wrapped »*

## 1. Intention

Un plugin Playnite qui raconte ta période de jeu (semaine, mois ou année) sous forme d'une **histoire animée en diapos**, à la manière de Spotify Wrapped ou Steam Replay. Il réunit toutes les plateformes de la bibliothèque : stores PC, émulateurs, Switch, etc.

**Pourquoi :** l'existant est faible. Year In Review a un rendu visuel pauvre, peu de stats et ne propose que l'année. Game Replay et Astra ont disparu de GitHub. Le but est de devenir **le récap de référence pour les joueurs Playnite**, assez soigné pour passer pour une fonction officielle.

### Objectifs
- Choisir la période : **semaine, mois ou année**, avec navigation vers les périodes précédentes.
- Des stats **riches et utiles** : temps, jeux, rythme, séries, genres, plateformes, succès.
- Des **trophées Wrapped**, c'est-à-dire des badges gagnés selon ta façon de jouer.
- Un rendu **moderne, fluide et animé**, sans saccade, avec une ouverture quasi instantanée.
- Fonctionne en **mode bureau** et en **mode plein écran à la manette**.
- Une **carte récap exportable en image PNG** pour la partager.

### Non-objectifs (v1)
- Suivre les sessions nous-mêmes : GameActivity s'en charge.
- Proposer un service en ligne, des comptes, une comparaison entre amis ou un classement.
- Exporter le récap en page web. Ce sera peut-être l'option hybride, plus tard.
- Modifier les données des autres plugins. On les lit seulement.

### Anti-objectifs (ce qui serait un échec même si ça « marche »)
- Un aspect bon marché ou générique de tableau de bord.
- Des animations qui saccadent, ou une ouverture lente (plus d'une seconde environ).
- **Des chiffres faux.** La confiance dans les stats passe avant tout.
- Faire planter Playnite si une extension change son format. Toute lecture échoue proprement, sans erreur visible.

## 2. Contraintes

- Playnite 10 avec SDK 6.19 (installé : `Playnite.SDK 6.19`). Plugin de type `GenericPlugin` en C#, .NET Framework 4.6.2, WPF. Processus Playnite en **x86**.
- Playnite ne stocke pas l'historique des sessions. **GameActivity est obligatoire** pour toutes les stats de temps.
- Les dépendances sont lues **sous forme de fichiers**, sans référencer leurs DLL. Les formats ont été vérifiés sur la machine de développement :

| Source | Emplacement (`%AppData%\Playnite\ExtensionsData\…`) | Données utiles |
|---|---|---|
| GameActivity | `afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4\GameActivity\<GameId>.json` | `Items[]` : `DateSession` (UTC), `ElapsedSeconds`, `PlatformIDs`, `SourceID` |
| PlayniteAchievements | `e6aad2c9-6e06-4d8d-ac55-ac3b252b5f7b\achievement_cache.db` (SQLite, WAL) | `Games.PlayniteGameId` → `UserGameProgress` → `UserAchievements.UnlockTimeUtc` + `PlatformDefinitions` (`DisplayName`, `GlobalPercentUnlocked`, `Rarity`, `TrophyType`, `UnlockedIconPath`) ; `Users.IsCurrentUser = 1` |
| SuccessStory | `cebe6d32-8c46-4459-b993-5a5189d60788\SuccessStory\<GameId>.json` | `Items[]` : `Name`, `DateUnlocked`, `Percent`, `UrlUnlocked` |
| Playnite | API du SDK | nom, couverture, fond, genres, plateformes, source, date d'ajout, statut de complétion, temps total |

- Les succès viennent de PlayniteAchievements en priorité, jeu par jeu. SuccessStory sert si PlayniteAchievements n'a rien pour ce jeu.
- La base SQLite est ouverte **en lecture seule**. PlayniteAchievements peut l'utiliser en même temps.

## 3. Approches envisagées

| | Approche | Compromis | Décision |
|---|---|---|---|
| **A** | **Interface native WPF**, animations Storyboard | Animations fluides calculées par la carte graphique, ouverture instantanée, cohérente avec Playnite, compatible manette, export PNG natif. Les gros effets de flou et de particules doivent rester mesurés. | **Choisie** |
| B | Page HTML/CSS dans le navigateur intégré à Playnite (CefSharp) | Grande liberté de design, mais saccades dues au rendu hors écran de CefSharp, temps de chargement, pilotage manette difficile, aspect « site web ». | Rejetée pour la v1. Une **option hybride** reste possible si WPF se révèle trop limité. |
| C | Récap exporté en page web, consulté hors de Playnite | Facile à partager, mais l'expérience sort de Playnite. | Rejetée comme base, idée bonus. |

## 4. Expérience utilisateur

### Points d'entrée
- **Mode bureau** : un bouton dans la barre latérale et une entrée dans le menu principal « Extensions → Wrapped ».
- **Mode plein écran** : l'entrée que permet le SDK 6.19, à vérifier pendant le développement (voir §8).
- **Notification** au début d'une nouvelle période, par exemple « Ton Wrapped de novembre est prêt ». Désactivable.

### Écran d'accueil : choix de la période
Trois onglets, **Semaine / Mois / Année**, et des flèches pour revenir aux périodes précédentes. Seules les périodes qui ont des données sont proposées. Un aperçu indique le temps total et le nombre de jeux, puis un gros bouton « Lancer ». La semaine commence le lundi, selon la langue du système. Les dates sont converties de l'UTC vers l'heure locale.

### Les diapos
Le format est celui des « stories » : barres de progression en haut, avance automatique, clic ou flèche droite ou bouton A pour avancer, gauche ou B pour reculer, maintien pour mettre en pause, Échap pour quitter, et un bouton « Passer au résumé ». Une diapo sans données est **sautée automatiquement**.

| # | Diapo | Contenu | Animation prévue |
|---|---|---|---|
| 1 | Ouverture | « Ta semaine / ton mois de novembre / ton année 2026 en jeu » et une mosaïque des couvertures | Les couvertures défilent en parallaxe, le titre apparaît mot par mot |
| 2 | Temps de jeu | Total en heures, **fun fact tirée au hasard** (films, voyages vers la Lune, vols Paris – New York, part de l'année, tour de la Terre à pied…) avec un bouton « Autre comparaison », évolution par rapport à la période précédente | Compteur qui monte, fondu à chaque nouvelle comparaison, pastille de tendance |
| 3 | Rythme | Sessions, jours actifs, durée moyenne, **plus longue session** (jeu et date) | Cartes qui entrent l'une après l'autre |
| 4 | Ton jeu n°1 | Fond plein écran du jeu, heures, part du temps total, sessions | Zoom lent sur le fond, révélation de la couverture |
| 5 | Ton top 5 | Classement avec barres proportionnelles | Barres qui se remplissent en cascade |
| 6 | Découvertes | Jeux lancés **pour la première fois** pendant la période, jeux ajoutés à la bibliothèque | Grille de couvertures |
| 7 | Genres et profil | Genres principaux et **profil de joueur** (ex. « L'Aventurier », « Le Stratège ») | Anneau qui se dessine, puis révélation du profil |
| 8 | Plateformes | Répartition PC, consoles, émulation et stores | Barres ou pastilles animées |
| 9 | Quand tu joues | Carte de chaleur heure × jour, « oiseau de nuit » ou « lève-tôt », jour et mois les plus actifs | Cases qui s'allument progressivement |
| 10 | Séries | Plus longue série de jours consécutifs, plus longue pause | Ligne de temps qui se trace |
| 11 | Succès | Nombre débloqués, **succès le plus rare** (% mondial), jeu le plus riche en succès, jeux terminés à 100 % | Icônes qui tombent, révélation du succès rare |
| 12 | Trophées Wrapped | Badges gagnés sur la période (voir ci-dessous) | Badges qui apparaissent avec un léger rebond |
| 13 | Résumé | Carte récap (top jeu, heures, top genre, profil, badges) avec un bouton **Exporter en PNG** et copier | Assemblage final de la carte |

### Trophées Wrapped (badges)
Ce sont des badges calculés, avec des seuils réglables dans le code. Exemples :
- **Marathonien** : une session de plus de 4 h
- **Oiseau de nuit** : plus de 30 % du temps joué entre minuit et 5 h
- **Lève-tôt** : plus de 20 % du temps joué avant 9 h
- **Fidèle** : un seul jeu représente plus de 50 % du temps
- **Explorateur** : au moins 10 jeux différents (seuil proportionnel à la durée de la période)
- **Régulier** : une série d'au moins 7 jours
- **Guerrier du week-end** : plus de 60 % du temps joué le week-end
- **Rétro** : du temps passé sur une plateforme émulée
- **Chasseur de raretés** : un succès débloqué par moins de 5 % des joueurs
- **Complétionniste** : un jeu terminé à 100 % pendant la période
- **Touche-à-tout** : au moins 3 plateformes différentes

### Identité visuelle (proposition)
- Une **identité propre**, indépendante du thème Playnite, comme Spotify Wrapped. Fond sombre, typographie très grande et grasse pour les chiffres, beaucoup d'espace.
- Des **couleurs dynamiques** tirées de la couverture ou du fond du jeu mis en avant sur chaque diapo.
- Des transitions entre diapos en glissement et fondu, avec des courbes d'accélération soignées (`CubicEase`/`QuinticEase`, rien de linéaire).
- Une **première étape de réalisation** : une maquette cliquable de 2 ou 3 diapos pour valider le rendu avant d'écrire tout le reste.

## 5. Architecture (aperçu)

```
WrappedPlugin (GenericPlugin)
 ├─ Data/
 │   ├─ GameActivityReader     → sessions [GameId, StartLocal, Duration, PlatformId]
 │   ├─ AchievementsReader     → déblocages [GameId, Name, UnlockLocal, Percent, Icon]
 │   │     (PlayniteAchievements via SQLite → sinon SuccessStory JSON)
 │   └─ Period                 → semaine / mois / année, début et fin, période précédente
 ├─ Stats/
 │   ├─ WrappedCalculator      → un WrappedReport par période (logique pure, testable)
 │   └─ Awards                 → règles des trophées
 └─ UI/
     ├─ WrappedWindow          → plein écran, navigation, barre de progression
     ├─ Slides/*.xaml          → une vue par diapo
     └─ ShareCardExporter      → RenderTargetBitmap → PNG
```

- Le calcul se fait **en tâche de fond** à l'ouverture, avec un chargement visuel court. Il n'y a pas de cache persistant en v1 : ~1 000 petits fichiers JSON et une requête SQLite se lisent en moins d'une seconde.
- `WrappedCalculator` ne dépend ni de WPF ni de l'API Playnite : il reçoit des listes simples. Il est **couvert par des tests unitaires**, car les chiffres doivent être justes.
- Les images sont décodées à la taille d'affichage (`DecodePixelWidth`) et les brosses sont gelées (`Freeze`). Le flou des fonds est appliqué une fois, sur une image réduite, pour éviter un `BlurEffect` animé.

## 6. Règles de calcul

- Une session est **attribuée à sa date de début**, en heure locale. Le temps n'est pas découpé à minuit.
- Les sessions de moins de 60 s comptent dans le temps total mais **pas dans le nombre de sessions**.
- Un jeu supprimé de la bibliothèque compte dans le temps total, mais n'apparaît ni dans les tops ni dans les visuels.
- Les jeux masqués (Hidden) sont exclus, avec un réglage pour changer ce comportement.
- « Première fois » signifie que la première session de ce jeu dans GameActivity tombe dans la période.
- Les comparaisons se font avec la période précédente de même type.

## 7. Réglages

- Exclure les jeux masqués (activé par défaut).
- Notifications de nouvelle période (activées par défaut).
- Avance automatique des diapos (activée par défaut).
- Langue : celle de Playnite. **Français et anglais** en v1, via les fichiers de localisation de Playnite.

## 8. Décisions laissées au développeur

- Le point d'entrée exact en mode plein écran, selon ce que permet le SDK 6.19. S'il n'y a rien de propre, on documente le manque plutôt que de bricoler.
- La bibliothèque de lecture SQLite : réutiliser `SQLNado`/`sqlite3.x86.dll` déjà livrés avec Playnite si c'est fiable, sinon embarquer `System.Data.SQLite` (x86).
- Les seuils exacts des trophées.
- Les durées et les courbes précises des animations, à condition de tenir 60 i/s.
- L'algorithme d'extraction de la couleur dominante.

## 9. Ce qui a été décidé, et par qui

| Décision | Source |
|---|---|
| Périodes semaine / mois / année | Utilisateur |
| Dépendance à GameActivity, PlayniteAchievements et SuccessStory plutôt que notre propre suivi | Utilisateur |
| Niveau « limite officiel », référence de la communauté | Utilisateur |
| Approche A (WPF natif), hybride possible plus tard | Utilisateur |
| Lecture des fichiers plutôt que des DLL, priorité à PlayniteAchievements | Proposition de Claude |
| Liste des diapos, trophées et identité visuelle | Proposition de Claude |
| Prise en charge du mode plein écran et de la manette | Proposition de Claude |
| Export PNG, notifications, FR + EN | Proposition de Claude |
| Maquette cliquable avant le reste | Proposition de Claude |
