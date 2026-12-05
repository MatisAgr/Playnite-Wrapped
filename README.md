<div align="center">

# Playnite Wrapped — Playnite extension

  <img src="icon.png" width=160/>

</div>
</br>

Your gaming recap, "Wrapped"-style, for a **week**, a **month** or a **year**, across every
platform in your Playnite library. It plays as a full-screen animated story, with colours
taken from your own game covers.

**100 % native WPF, no web.** No embedded browser, no HTML, no JavaScript: every slide is
drawn and animated by WPF itself, on the GPU, inside Playnite. It opens instantly, stays
smooth, and adds no browser engine to your memory.

![Period picker](docs/screenshots/4-choix-periode.jpg)

## Highlights

- **Your games' own music.** With [UniPlaySong](https://github.com/aHuddini/UniPlaySong), each
  slide plays the music of the game on screen; it can fetch missing tracks for you, and only
  keep them for 3 days if you like.
- **No spoilers.** Covers and hours of a period stay hidden until you watch it; the podium
  is a guessing game, and the quiz only reveals a game's artwork and music once you answer.
- **Controller-ready in fullscreen mode.** Move freely across every button with the D-pad or
  stick, see the controller's buttons on screen, A to pick, B to go back, LB/RB to turn the
  story's pages; Playnite's launcher behind Wrapped stays still.
- **Share it.** Export the story as an MP4 (up to 4K, 60 fps) or a GIF, rendered in the
  background with progress and Cancel, or a summary card as PNG (landscape or portrait).
- **Click any cover** for its game sheet: your time on it, sessions, achievements, trailer
  and screenshots, and a button to show it in Playnite.
- **A 48-question quiz** on your all-time data, with every choice's value shown once you answer.
- **6 languages**: English, French, Spanish, German, Italian, Brazilian Portuguese.

## The story

- **Total time**, compared to something unexpected (films, trips to the Moon…) and to the
  previous period.
- **Your rhythm**: sessions, days played and average session, compared to last year.
- **Guess the podium**, then your **#1 game** and your **top 5**.
- **Marathon**: your longest session in one go, then the top 5 games by longest session.
- Timeline, then your **play periods** (a Gantt chart of when each game kept you), milestones,
  discoveries and comebacks.
- Genres and player profile, game generations, **studios** (developers, with hours and the
  games you played from each).
- Platforms and stores, when you play (hour × day heat map), and your **longest streak**
  with a time axis.
- **Achievements**, including your rarest one with its description.
- A **backlog pick** chosen by similarity to what you played ("because you played X and Y").
- Wrapped awards, then a 9:16 summary card to export as PNG or copy.

| | |
|---|---|
| ![Total time](docs/screenshots/2-temps-de-jeu.jpg) | ![Top 5](docs/screenshots/6-top5.jpg) |
| ![Marathon](docs/screenshots/marathon.jpg) | ![Play periods](docs/screenshots/gantt.jpg) |
| ![Timeline](docs/screenshots/timeline.jpg) | ![Summary card](docs/screenshots/summary.jpg) |

The home screen does **not spoil your podium**: covers and hours stay hidden behind "?" until you have
watched that period's Wrapped to the end (two settings show them anyway). It also has a **quiz** on your all-time data; once you answer, every choice shows its value.

![Quiz](docs/screenshots/quiz.jpg)

## Requirements

| Extension | Role |
|---|---|
| [GameActivity](https://playnite.link/addons.html#playnite-gameactivity-plugin) | **Required.** Records your play sessions; Wrapped tells their story. |
| PlayniteAchievements or SuccessStory | Optional. Adds the achievement slides and awards. |
| UniPlaySong | Optional. Each game's own music during the story. |

## How it works

```mermaid
flowchart LR
    Library[Playnite library<br/>games, genres, tags, studios, covers] --> Wrapped
    GA[GameActivity<br/>required] -->|play sessions, JSON| Wrapped
    PA[PlayniteAchievements<br/>optional] -->|achievements, SQLite| Wrapped
    SS[SuccessStory<br/>optional] -->|achievements, JSON| Wrapped
    UPS[UniPlaySong<br/>optional] -.->|game music| Wrapped
    Wrapped[Playnite Wrapped] -->|stats per week / month / year| Story[Full-screen story]
    Wrapped --> Quiz[Quiz]
    Story --> Card[Summary card PNG]
```

Wrapped reads the other extensions' data folders when you open Wrapped, computes the
stats for the chosen period, then plays the slides that have data to show.

Wrapped only reads these extensions' data and never modifies it. The **?** button on the
home screen shows which of them are installed.

## Usage

- **Desktop mode:** the **W** icon in the sidebar, or Extensions → Wrapped.
- **Fullscreen mode:** game menu → **Wrapped**. A connected **controller** works there
  (D-pad to move, A to confirm, B to go back, X to pause, Y for the quiz, LB for the
  previous slide).
- **Notification:** at the start of each week, month or year, Playnite tells you your
  Wrapped is ready (can be turned off in the settings).

| Action | Keyboard / mouse |
|---|---|
| Next slide | → or Enter, or click the right of the screen |
| Previous slide | ← or Backspace, or click the left third |
| Pause | Space, or hold the click |
| Jump to summary | S |
| Back to the period picker | Esc |
| Show / hide the period grid | G |
| Help | H |

The progress bars at the top are clickable to jump to a slide.

**Settings:** ignore hidden games, the new-period notification, and auto-advance.

## Build (development)

C#, .NET Framework 4.6.2, WPF, PlayniteSDK 6.19. Needs a .NET SDK with `dotnet` and Playnite
installed (it provides `Toolbox.exe`).

```powershell
dotnet test                  # tests
.\tools\redeploy.ps1         # closes Playnite, installs the build, restarts it
.\tools\pack.ps1             # builds Release and produces dist\*.pext
```

Double-click the `.pext` in `dist\` to install it in Playnite.

## Translations

Wrapped follows Playnite's language: English, French, Spanish, German, Italian and Brazilian
Portuguese so far. To add or fix a language, see [docs/TRANSLATING.md](docs/TRANSLATING.md).
