# Playnite Wrapped

Ton récap de jeu façon « Wrapped », pour la semaine, le mois ou l'année, avec toutes les plateformes de ta bibliothèque Playnite.

![Choix de la période](docs/screenshots/4-choix-periode.jpg)

## Ce que tu obtiens

Une story plein écran de 13 diapos, avec des animations et des couleurs tirées de tes jeux :

1. Ouverture, avec une mosaïque de tes couvertures.
2. Temps de jeu total, avec une comparaison au hasard (films, voyages vers la Lune, tour de la Terre à pied…) et l'évolution par rapport à la période précédente.
3. Ton rythme : sessions, jours de jeu, durée moyenne et plus longue session.
4. Ton jeu n°1.
5. Ton top 5.
6. Tes découvertes : jeux lancés pour la première fois et jeux ajoutés.
7. Tes genres et ton profil de joueur.
8. Tes plateformes et tes boutiques.
9. Quand tu joues : la carte heure × jour, et si tu es plutôt oiseau de nuit ou lève-tôt.
10. Ta plus longue série de jours.
11. Tes succès, dont le plus rare.
12. Tes trophées Wrapped, 11 badges en tout.
13. Une carte résumé au format 9:16, à exporter en PNG ou à copier.

![Trophées](docs/screenshots/8-trophees.jpg)

## Ce qu'il faut installer

| Extension | Rôle |
|---|---|
| [GameActivity](https://playnite.link/addons.html#playnite-gameactivity-plugin) | **Obligatoire.** Elle enregistre tes sessions de jeu, et Wrapped les raconte. |
| PlayniteAchievements ou SuccessStory | Facultatif. Ajoute la diapo Succès et les trophées liés aux succès. |

Wrapped lit les données de ces extensions sans jamais les modifier.

## Utilisation

- **Mode bureau :** l'icône **W** dans la barre latérale, ou le menu Extensions → Wrapped.
- **Mode plein écran :** clic droit (ou menu) sur un jeu, puis « Wrapped ».
- **Notification :** au début de chaque semaine, mois ou année, Playnite te prévient que ton Wrapped est prêt. Tu peux la désactiver dans les réglages.

**Commandes dans la story :**

| Action | Clavier / souris |
|---|---|
| Diapo suivante | → ou Espace ou Entrée, ou clic sur la droite de l'écran |
| Diapo précédente | ← ou Retour arrière, ou clic sur la gauche |
| Pause | Maintenir le clic |
| Aller au résumé | S |
| Revenir au choix de la période | Échap |

**Réglages :** ignorer les jeux masqués, recevoir la notification, et passer automatiquement d'une diapo à l'autre.

## Développement

Le projet est en C#, .NET Framework 4.6.2 et WPF, avec PlayniteSDK 6.19.

```powershell
dotnet test                  # tests
.\tools\redeploy.ps1         # ferme Playnite, installe, relance
.\tools\pack.ps1             # crée dist\*.pext
```
