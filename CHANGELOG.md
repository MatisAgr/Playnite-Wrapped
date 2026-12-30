# Changelog

All notable changes to Playnite Wrapped are listed here, newest version first.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
The store manifest in `manifests/installer.yaml` is the source for the Playnite store; keep both in step.

## [Unreleased]

### Added
- Extra Metadata Loader, used for the trailers, is listed in the help panel.

### Changed
- SQLNado, which reads the Playnite Achievements database, is built from its source code. The repository no longer holds any DLL.

## [1.4.0] - 2026-12-27

### Added
- Performance settings: High, Medium or Low graphics, and the frame rate (the screen's own, 120, 60 or 30). Medium keeps the background still and loads lighter covers; Low also drops shadows, sliding and trailers. Automatic, the default, starts at High and goes one level down when the home screen is jerky, or straight to Low when Playnite draws without the graphics card.
- Trailers in the game sheet: the one saved by Extra Metadata Loader, else Steam's when it exists as a video file. It starts muted; turn its sound on and Wrapped's music pauses, then resumes where it was. Click it for full screen.
- Click a picture in the game sheet to see it full size; Back returns to the sheet.
- Shared image quality setting: 720p, 1080p, 1440p or 2160p.

### Changed
- Wrapped's settings are split into four tabs: General, Sound, Performance and Sharing.
- Much lighter on the graphics card with the same look: shadows are drawn once instead of at every frame, and small covers take a quarter of the memory.
- Wrapped no longer reads your whole history each time Playnite starts.

### Fixed
- Exporting or copying the share image when Playnite is short of memory: Wrapped frees some and tries again, then offers to lower the quality.

## [1.3.0] - 2026-12-19

### Added
- New slide after Generation: how your time splits between new releases, recent games and classics, with the game you played most in each.
- New screenshots slide with ScreenshotsVisualizer: the period's screenshots scroll by month or day next to your most captured game; click one to see it full size with its game, date and source (Steam, Xbox Game Bar, NVIDIA...).
- 8 new trophies: Cutting edge, Keeper of the classics, Time traveller, Photographer, Globetrotter, Revenant, Collector and Sprinter.
- Click a trophy on the trophies slide to see what it rewards.
- ScreenshotsVisualizer is listed in the help panel.

### Changed
- The trophies list scrolls, the trophies slide goes compact past ten and the share card keeps only the medals when their names would not fit.

## [1.2.1] - 2026-12-11

### Fixed
- Video and GIF export work again: they failed on the play periods slide since 1.2.0.

### Added
- Spanish, German, Italian and Portuguese (Brazil) translate the texts added in 1.1.0 and 1.2.0: a game's own Wrapped, its tab and settings, and the game counts.

## [1.2.0] - 2026-12-07

### Changed
- The timeline shows up to 40 games for a week, 65 for a month and 200 for a year, and the play periods up to 40, 65 and 100, so games started late in the period are no longer left out.
- Both slides say how many games they show; the timeline fits the screen when it can, spreads out only where games start close together and separates the months of a year with a gap and a line.
- The play periods list scrolls only once its newest row nears the bottom of the screen, and both slides last longer when there are many games.

### Added
- Hovering a cover on the timeline grows its dot on the axis and turns it gold.

## [1.1.0] - 2026-12-07

### Added
- A game's own Wrapped: right-click a game, or use the Wrapped button and tab on its page (theme elements `Wrapped_PluginButton` and `Wrapped_PluginPanel`).
- The game's tab sums up your story with it; its story keeps the slides that suit one game and ends on its own share card.
- A setting picks the period a game's Wrapped covers: all time, this year, this month or this week.
- Themes can bind the selected game's values (time, sessions, days, first and last session, longest and average session, streak, achievements) and an OpenWrapped command.
- Wrapped of several picked games, from their right-click menu.

### Changed
- The year grid shows 12 years per page; the total time trend uses an arrow icon.

## [1.0.1] - 2026-12-06

### Fixed
- The "Skip to summary" button and the pause / close tooltips now follow a language picked while Wrapped is open.

## [1.0.0] - 2026-12-06

### Added
- First release.
