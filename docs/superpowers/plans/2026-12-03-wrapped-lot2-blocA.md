# Wrapped lot 2, bloc A — plan

**Spec:** `docs/specs/2026-12-03-wrapped-lot2-design.md` (bloc A).

## Task 1 — Données
- `Unlock.Description` : SuccessStory `Items[].Description`, PlayniteAchievements `COALESCE(m.Description, d.Description)` (6e colonne).
- `GameInfo` : `Playtime` (TimeSpan, temps Playnite), `ReleaseYear` (int?), `Developers`, `Publishers` (listes), `Score` (int?, critique sinon communauté).
- Tests : les deux lecteurs lisent la description.

## Task 2 — Stats (`Stats/Extras.cs`, appelé par `WrappedCalculator`)
Champs ajoutés à `WrappedReport` :
- `Backlog` (jeux visibles, ajoutés avant la fin de période, sans session ni temps Playnite), `Recommendation` (Guid?), `RecommendationGenre` (ShareItem).
  Candidats : moins d'1 h au total ; score = somme des parts de genres ; départage note puis nom.
- `Developers`, `Publishers` : top 3, temps réparti à parts égales.
- `Milestones` (liste `{Hours, Games}`, paliers 10/50/100/200/500/1000, cumul de toutes les sessions visibles), `PreviousMilestoneCount`.
- `Comebacks` (`{GameId, DaysAway}`, absence ≥ 180 j pour une année, 90 j sinon), du plus long au plus court.
- `HeartYear`, `OldYear` (médiane et 15e centile des années de sortie, pondérés par le temps), `GuessedAge` = année de fin − OldYear + 12.
- `Timeline` (`{GameId, FirstLocal}` par ordre de première session dans la période).
- `RarestUnlocks` (top 5 par % mondial).
- `PreviousSessionCount`, `PreviousActiveDays`, `PreviousAverageSession` (null si rien avant).

## Task 3 — Slides
Backlog, Studios, Milestones, Comebacks, RareTop5, Generation, Timeline ; couvertures 100 % dans Achievements ; pastilles ▲/▼ dans Rhythm. Clés FR/EN. Chaque slide a `HasData` faux quand sa stat est vide.

## Task 4 — Vérif
`dotnet test`, redeploy, parcours visuel sur une année chargée et une semaine creuse, commit.
