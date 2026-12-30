<div align="center">

# Playnite Wrapped

  <img src="docs/logo/logo-color.svg" width=160 alt="Playnite Wrapped logo"/>

  <p>
    <a href="https://github.com/MatisAgr/Playnite-Wrapped/releases/latest"><img alt="Release" src="https://img.shields.io/github/v/release/MatisAgr/Playnite-Wrapped?style=for-the-badge&logo=github&label=release&color=b5653a"></a>
    <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/github/license/MatisAgr/Playnite-Wrapped?style=for-the-badge&color=a3b1c2"></a>
    <a href="https://api.playnite.link/docs/"><img alt="Playnite SDK 6.19.0" src="https://img.shields.io/badge/Playnite%20SDK-6.19.0-d4a02c?style=for-the-badge"></a>
  </p>
  <p>
    <a href="https://github.com/MatisAgr/Playnite-Wrapped/releases"><img alt="Total downloads" src="https://img.shields.io/github/downloads/MatisAgr/Playnite-Wrapped/total?style=for-the-badge&label=total%20downloads&color=9c27b0"></a>
  </p>

</div>
</br>

> [!IMPORTANT]
> **Playnite Wrapped is now in Playnite's official add-on database!** Install it from Playnite:
> **Menu → Add-ons… → Browse → Generic**, then search for **Playnite Wrapped**
> ([add-on page](https://playnite.link/addons.html#PlayniteWrapped_0b7ea4b2-c613-48ea-bb16-097ab51a69ba)).

Your gaming recap, "Wrapped"-style, for a **week**, a **month** or a **year**, across every
platform in your Playnite library. It plays as a full-screen animated story, with colours
taken from your own game covers.

**100 % native WPF, no web.** No embedded browser, no HTML, no JavaScript: every slide is
drawn and animated by WPF itself, on the GPU, inside Playnite. It opens instantly, stays
smooth, and adds no browser engine to your memory.

![Intro](docs/screenshots/intro.jpg)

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
  and screenshots (click one to see it full screen), and a button to show it in Playnite.
- **Runs on modest PCs.** High, Medium or Low graphics, picked by themselves or by hand, and a
  frame rate setting.
- **A 62-question quiz** on your all-time data, with every choice's value shown once you answer.
- **6 languages**: English, French, Spanish, German, Italian, Brazilian Portuguese.

## The story

- **Total time**, compared to something unexpected (films, trips to the Moon…) and to the
  previous period.
- **Your rhythm**: sessions, days played and average session, compared to last year.
- **Guess the podium**, then your **#1 game** and your **top 5**.
- **Marathon**: your longest session in one go, then the top 5 games by longest session.
- Timeline, then your **play periods** (a Gantt chart of when each game kept you), milestones,
  discoveries and comebacks.
- Genres and player profile, game generations, **new releases, recent games and classics**
  (how your time splits between them), **studios** (developers, with hours and the
  games you played from each).
- Platforms and stores, when you play (hour × day heat map), and your **longest streak**
  with a time axis.
- **Achievements**, including your rarest one with its description.
- **Screenshots** taken in the period (with ScreenshotsVisualizer), scrolling by month; click one
  to see it full size with its game, date and source (Steam, Xbox Game Bar…).
- A **backlog pick** chosen by similarity to what you played ("because you played X and Y").
- Wrapped awards (19 trophies; click one to see what it rewards), then a 9:16 summary card to
  export as PNG or copy.

| | |
|---|---|
| ![Period picker](docs/screenshots/4-choix-periode.jpg) | ![Total time](docs/screenshots/2-temps-de-jeu.jpg) |
| ![Game of the year](docs/screenshots/top-game.jpg) | ![Top 5](docs/screenshots/6-top5.jpg) |
| ![Marathon](docs/screenshots/marathon.jpg) | ![Play periods](docs/screenshots/gantt.jpg) |
| ![Timeline](docs/screenshots/timeline.jpg) | ![Genres and player profile](docs/screenshots/genres-profile.jpg) |
| ![When you play](docs/screenshots/when-you-play.jpg) | ![Achievements](docs/screenshots/achievements.jpg) |
| ![New releases, recent games and classics](docs/screenshots/release-ages.jpg) | ![Screenshots](docs/screenshots/screenshots.jpg) |
| ![Wrapped trophies](docs/screenshots/trophies.jpg) | ![Summary](docs/screenshots/summary.jpg) |

<p align="center"><img src="docs/screenshots/card-portrait.jpg" width="300" alt="Summary card exported as PNG (portrait)"/></p>

The home screen does **not spoil your podium**: covers and hours stay hidden behind "?" until you have
watched that period's Wrapped to the end (two settings show them anyway). It also has a **quiz** on your all-time data; once you answer, every choice shows its value.

![Quiz](docs/screenshots/quiz.jpg)

## A game's own Wrapped

Every game gets its own Wrapped: right-click it and pick **Wrapped → Wrapped for this game**,
or use the Wrapped button and tab on its page in a theme that adds the
[theme elements](docs/wiki/Theme-integration.md). The tab sums up your story with the game,
and **Play its Wrapped** starts a story made for one game, ending on its own share card. The
settings choose the period it covers: all time (default), this year, this month or this week.

![Wrapped button and tab on a game's page](docs/screenshots/game-page-stardust.jpg)

*The Wrapped button and tab on Big Ambitions' page: a prototype for the Stardust theme. Theme
makers can add them with the [theme elements](docs/wiki/Theme-integration.md).*

| | |
|---|---|
| ![The story of one game](docs/screenshots/game-intro.jpg) | ![Longest session](docs/screenshots/game-marathon.jpg) |

![Share card of one game](docs/screenshots/game-card-landscape.jpg)

Select **several games** and right-click → **Wrapped for these N games** for a Wrapped of just
those games, with their own podium and card:

![Wrapped of picked games](docs/screenshots/game-range.gif)

## Requirements

| Extension | | Role |
|---|---|---|
| [GameActivity](https://github.com/Lacro59/playnite-gameactivity-plugin) ([add-on page](https://playnite.link/addons.html#playnite-gameactivity-plugin)) | **Required** | Records your play sessions; Wrapped tells their story. |
| [Playnite Achievements](https://github.com/justin-delano/PlayniteAchievements) ([add-on page](https://playnite.link/addons.html#PlayniteAchievements)) | Optional | Achievement slides, rarest achievements and awards. |
| [SuccessStory](https://github.com/Lacro59/playnite-successstory-plugin) ([add-on page](https://playnite.link/addons.html#playnite-successstory-plugin)) | Optional | Same as above, if you use it instead of (or with) Playnite Achievements. |
| [UniPlaySong](https://github.com/aHuddini/UniPlaySong) | Optional | Each game's own music during the story and the quiz. Downloading missing music needs [yt-dlp](https://github.com/yt-dlp/yt-dlp) and [FFmpeg](https://ffmpeg.org/), set in UniPlaySong's settings. |
| [ScreenshotsVisualizer](https://github.com/Lacro59/playnite-screenshotsvisualizer-plugin) ([add-on page](https://playnite.link/addons.html#playnite-screenshotsvisualizer-plugin)) | Optional | The screenshots slide: set the folders where your screenshots are saved (presets for Steam, Xbox Game Bar, GOG…). |
| [Extra Metadata Loader](https://github.com/darklinkpower/PlayniteExtensionsCollection) ([add-on page](https://playnite.link/addons.html#ExtraMetadataLoader_705fdbca-e1fc-4004-b839-1d040b8b4429)) | Optional | Game trailers in the game sheet. Without it, Steam's own trailer plays when it exists as a video file (mostly older games). |

Without any of the optional ones, Wrapped still works: it skips the slides that have no data.

## How it works

```mermaid
flowchart LR
    Library[Playnite library<br/>games, genres, tags, studios, covers] --> Wrapped
    GA[GameActivity<br/>required] -->|play sessions, JSON| Wrapped
    PA[PlayniteAchievements<br/>optional] -->|achievements, SQLite| Wrapped
    SS[SuccessStory<br/>optional] -->|achievements, JSON| Wrapped
    UPS[UniPlaySong<br/>optional] -.->|game music| Wrapped
    SV[ScreenshotsVisualizer<br/>optional] -->|screenshots, JSON| Wrapped
    EML[Extra Metadata Loader<br/>optional] -.->|trailers| Wrapped
    Wrapped[Playnite Wrapped] -->|stats per week / month / year| Story[Full-screen story]
    Wrapped --> Quiz[Quiz]
    Story --> Card[Summary card PNG]
```

Wrapped reads the other extensions' data folders when you open Wrapped, computes the
stats for the chosen period, then plays the slides that have data to show.

Wrapped only reads these extensions' data and never modifies it. The **?** button on the
home screen shows which of them are installed.

## Usage

- **Desktop mode:** the **Wrapped** logo in the sidebar, or Extensions → Wrapped.
- **Fullscreen mode:** game menu → **Wrapped**. A connected **controller** works there
  (see below).
- **Notification:** at the start of each week, month or year, Playnite tells you your
  Wrapped is ready (can be turned off in the settings).

### Keyboard and mouse

| Where | Action | Keyboard | Mouse |
|---|---|---|---|
| Everywhere | Move between buttons | Arrow keys | |
| | Use the highlighted button | Enter | Click |
| | Back / close | Esc | ✕ button (top right) |
| | Music on / off | M | ♫ button |
| | Sound effects on / off | E | 🔊 button |
| Home screen | Week / month / year | Tab / Shift+Tab | Tabs |
| | Show / hide the period grid | G | "Pick another period" |
| | Previous / next page of the grid | Page Up / Page Down | |
| | Play the selected Wrapped | Enter or Space | "Play my Wrapped" |
| | Quiz | Q | "Quiz" |
| | Wrapped trophies | T | 🏆 button |
| | Help | H | ? button |
| Story | Next slide | → , Enter or Page Down | Click the right two thirds |
| | Previous slide | ← , Backspace or Page Up | Click the left third |
| | Pause / resume | Space | Hold the click, or ⏸ button |
| | Jump to a slide | | Click a progress bar at the top |
| | Jump to the summary | S | "Skip to summary" |
| | Game sheet | Arrows to a cover, then Enter | Click a cover |
| Quiz | Answer | 1–4 or A–D | Click a choice |
| | Next question | Enter, → or Space | Click |
| Game sheet | Close | Esc, Backspace or Enter | Click outside |

### Controller

Works with any XInput controller (Xbox and most PC pads), in desktop and fullscreen mode.
While Wrapped is open, Playnite's launcher behind it ignores the controller.

| Button | Action |
|---|---|
| D-pad or left stick | Move the highlight over anything clickable (home, grid, quiz, podium, covers, progress bars, game sheet) |
| A | Use the highlighted button |
| B | Back / close (story → home, quiz → home, home → close Wrapped) |
| LB / RB | Previous / next slide in the story |

As soon as you touch the controller, the help bars show its buttons instead of the keys.

### Settings

Four tabs:

- **General**: language, hidden games, new-period notification, auto-advance, covers and
  hours of periods you have not watched yet, and the period a game's page covers.
- **Sound**: effects and music volume, and the games' own music through UniPlaySong (with
  automatic download and 3-day cleanup).
- **Performance**: graphics (Automatic, High, Medium, Low) and frame rate.
- **Sharing**: image quality, video resolution and frame rate.

![The same slides in High, Medium and Low graphics](docs/screenshots/graphics-modes.jpg)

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

Wrapped follows Playnite's language by default; you can pick another one in its settings.

| Language | Status |
|---|---|
| 🇫🇷 French | Original text |
| 🇬🇧 English | Complete, AI translation |
| 🇪🇸 Spanish | Complete, AI translation |
| 🇩🇪 German | Complete, AI translation |
| 🇮🇹 Italian | Complete, AI translation |
| 🇧🇷 Portuguese (Brazil) | Complete, AI translation |

AI translations have not all been checked by native speakers: corrections are very
welcome. To fix a language or add a new one, see [Adding a language](docs/wiki/Adding-a-language.md).

## Contributing

New quiz questions, fun facts and translations are welcome: the [contributor wiki](docs/wiki/Home.md)
explains each one step by step.

## License

[MIT](LICENSE)
