# Décisions prises pendant la réalisation

Copiées du journal d'exécution. Chaque ligne indique ce qui a été décidé, pourquoi, et ce que ça coûte si c'était le mauvais choix.

- Setup: Ruling: fresh git repo on main in the session folder, no worktree — brand-new repo with nothing to protect — cost if wrong: none (history is linear and new)
- Task 1: Ruling: in-Playnite verification (step 7) deferred to the Task 3 visual checkpoint — Playnite is running and closing it is the user's call — cost if wrong: entry-point bug found later, cheap to fix
- Task 3: Ruling: ISlide.HasContent renamed HasData — clashes with ContentControl.HasContent on UserControl — cost if wrong: none (name only)
- Task 3: Ruling: ISlide gains `GameInfo Featured` — window owns one cross-fading backdrop tinted by the featured game, smoother than per-slide backdrops — cost if wrong: small refactor
- Task 3: Ruling: WrappedReport gains `PlayedGames` (all played games, most played first) — intro cover mosaic needs more than top 5 — cost if wrong: Task 6 must fill it
- Task 3: Ruling: Loc + en_US/fr_FR created now (Task 9 planned) and loaded as compiled pack-URI dictionaries instead of copied files — avoids hard-coded prototype copy — cost if wrong: none
- Task 3: Ruling: GameInfoMapper (Playnite Game → GameInfo) created now for SampleReport; Task 9 LibrarySnapshot reuses it — cost if wrong: none
- Task 3: Ruling: progress bars fill linearly — they are a clock, not motion design (spec bans linear easing for motion) — cost if wrong: none
- Task 3: Ruling: csproj sets IncludePackageReferencesDuringMarkupCompilation=true — .NET 5 SDK WPF temp project otherwise misses net462 reference assemblies — cost if wrong: none
- Task 3: Ruling: SampleReport returns report with `out LibraryView` — ValueTuple not available on net462 without a package — cost if wrong: none
- Task 3: user approved the visual direction (2026-12-03) and asked for random rotating fun facts on the playtime slide — added FunFacts (tested) + rotate button; spec §4 row 2 updated. Ruling: WrappedReport.FilmEquivalent removed — superseded by FunFacts — cost if wrong: none
- Task 4: Ruling: test fixtures are copied to a short %TEMP% path (\?\ prefix) — this repo's path exceeds .NET Framework's 260-char limit; Playnite's real paths are short — cost if wrong: none
- Task 5: Ruling: PlayniteAchievements icon paths are relative to its data folder (icon_cache\...) — reader resolves them against the DB folder — cost if wrong: missing icon, trophy fallback shown
- Task 7: Ruling: heatmap weekday needs a first day of week for month/year periods — added CalcOptions.FirstDayOfWeek (default Monday; Task 9 feeds Playnite's setting) — if wrong, heatmap rows shift by a day.
- Task 7: Ruling: LongestBreak only counts gaps between two active days, so the NowLocal bound in the brief never changes the result; not coded — cost: none unless the rule changes to count the trailing gap.
- Task 7: Ruling: Sources skip games with no Source; genre/platform fractions are relative to categorized time, not TotalTime — so shares sum to 100 % on the slide — cost: a game with no genre is invisible on the genre slide.
- Task 8: Ruling: Completionist counts distinct unlock names against the game's total (duplicates across sources would otherwise over-count) — cost: a game with two achievements of the same name never counts as completed.
- Task 8: Ruling: MostUnlocksGame only considers games still in the library (the slide needs a cover/name) — cost: a deleted game's unlocks still count in UnlockCount but can't be the top game.
- Task 9: Ruling: kept the existing Loc (XAML compiled into the DLL, pack URIs) instead of loose files copied to output — same behaviour, nothing to forget when packaging — cost: translators must rebuild instead of dropping a file.
- Task 9: Ruling: HasGameActivity = at least one session (not 'folder exists') — an installed GameActivity with no sessions gets the same 'install/play then come back' message — cost: wording slightly off for that case.
- Task 9: Ruling: first day of week from the current culture (Playnite has no such setting) — cost: a user whose OS locale differs from their habits sees weeks starting on the other day.
- Task 9: Ruling: switching kind keeps the selected moment (newest overlapping period, else the next older one) instead of resetting to the newest — the brief was silent; this is what someone browsing expects — cost: none known.
- Task 9: Ruling: Escape in the story returns to the picker; Escape in the picker closes — cost: one more key press to quit from a story.
- Task 9: Ruling: did NOT rename the user's real GameActivity folder to test the missing-addon screen (touches user data while Playnite runs); covered by the reader returning empty for a missing folder (tested) + HasGameActivity rule — cost: the message screen's look is unverified on screen.
- Task 9: Ruling: preview numbers not compared against GameActivity's own monthly view (its dashboard shows a rolling window, not a calendar month) — cost: a systematic offset (e.g. timezone) would go unnoticed until users compare.
- Task 10: Ruling: hours show one decimal under 10 h and minutes under 1 h (was rounded to whole hours: 4.9 h read '5 heures', 2 min read '0 h') — cost: none.
- Task 10: Ruling: the genre ring 'draws' by swinging each segment in (opacity + rotation) instead of animating the stroke dash, to stay within the Opacity/RenderTransform-only rule — cost: reads as a cascade rather than a pen stroke.
- Task 10: Ruling: Discoveries shows first-time games when any, else games added; bulk library imports (115 added in a week here) are shown as-is — cost: an import week claims 'ta bibliothèque s'agrandit' with a big number.
- Task 10: Ruling: verified on a busy month (Nov 2026) and a quiet week; 'last year' and a cover-less game not checked on screen (CoverBrush fallback is the same code path as TopGameSlide's) — cost: an unseen layout glitch on those.
- Task 11: Ruling: award icons are a C# class of stroke path strings (AwardIcons.cs), not AwardIcons.xaml — slides are bound before they join the visual tree, so resource lookup would fail at Bind time — cost: none.
- Task 11: Ruling: added SecondsByDay, LongestStreakStart and UnlocksInPeriod to WrappedReport (tested) — the streak timeline and icon rain need them — cost: none.
- Task 11: Ruling: badges pop with BackEase (amplitude 0.45), the one non-Quintic/Cubic easing — the spec asks for 'un léger rebond' — cost: none.
- Task 11: Ruling: did NOT rename the user's PlayniteAchievements DB / SuccessStory folder to test the no-achievement case; covered by HasData (UnlockCount > 0) and the No_achievement_data_gives_no_achievement_awards test — cost: that layout unverified on screen.
- Task 11: Ruling: the busy day in the heatmap facts comes from SecondsByDay; achievement icons from http URLs load asynchronously on the UI thread (no cache) — cost: first open of the slide may show icons popping in late.
- Task 12: Ruling: export uses WPF's SaveFileDialog instead of api.Dialogs.SaveFile — the SDK call can't pre-fill the default name Wrapped-<period>.png the brief asks for — cost: the dialog follows Windows' look, not Playnite's.
- Task 12: Ruling: the card is built in code (SummaryCard.Build) and built twice — once on screen, once off-screen for export — an element can only live in one visual tree — cost: none.
- Task 12: Ruling: Copy verified only by code path (Clipboard.SetImage on the same render the PNG export proved); clipboard content not read back — cost: a clipboard failure is logged, not shown.
- Task 13: Ruling: Mark() sets all three LastNotified* at once — on 1 January only the year is announced, not also December and the last week — cost: the December Wrapped never gets its own notification.
- Task 13: Ruling: the first start after install announces the last finished period (LastNotified* empty) — verified live: 'Ton Wrapped 2025 est prêt.' opened the picker on 2025 — cost: one notification right after install.
- Task 13: Ruling: gamepad/fullscreen pass NOT done — no gamepad available to drive here and switching the user's Playnite to fullscreen mode is intrusive; keyboard paths (arrows, Enter, Backspace, Esc) are verified, and Playnite fullscreen maps the pad to those keys only inside its own windows — cost: on a pad, the story may not respond (biggest open risk).
- Task 13: Ruling: .pext built and inspected (3 files, 73 KB) but not installed into a clean portable Playnite profile — the same file set is what deploy.ps1 installs and was used all session — cost: a packaging-only issue would surface on first user install.
- Final review: self-review (no subagent tool used — user did not ask for agents)
- Final: minor (deferred): a period with achievements but no play time shows an empty top-game block on the summary card
- Final: minor (deferred): one arrow-key press was lost once during on-screen navigation (not reproduced)
- Final: minor (deferred): a bulk library import inflates the Discoveries 'added' count
- Final: minor (deferred): http achievement icons load without cache and may pop in late
- Lot 2 D: Ruling: "top 5 des jeux avec le plus de sessions d'affilé" read as games ranked by their single longest session — cost if wrong: one slide's ranking to swap.
- Lot 2 D: Ruling: the longest session left the Rhythm slide — the new Marathon slide tells it in full — cost if wrong: put the block back.
- Lot 2 D: Ruling: publishers removed everywhere (slide and quiz), developers top 5 — cost: none.
- Lot 2 D: Ruling: recommendation = weighted Jaccard on genres, tags and developers, weight 1/(1+position) × log(1 + N/df), summed over the 40 most played games × log(1 + hours) — cost if wrong: odd picks on sparse metadata.
- Lot 2 D: Ruling: a period counts as "seen" once its story reaches the summary slide — cost: skipping to the summary also unlocks the podium.
- Lot 2 D: Ruling: the help's GitHub button stays hidden until WrappedPlugin.GitHubUrl is set to the real repository — cost: no link until then.
- Lot 2 D: Ruling: controller = XInput slot 0, polled every 50 ms only in Playnite fullscreen mode; A/Start Enter, B Escape, X pause, Y quiz, LB previous, RB period kind — cost: the podium guess is skipped with a pad.
- Lot 2 E: GIF = slideshow at 960×540, one still per slide taken at the end of its time, 3 s each (user's request, replaces the animated GIF).
- Lot 2 E: Ruling: the video leaves out slides waiting for an answer (the podium guess) and hides every button — cost: none.
- Lot 2 E: Ruling: the export runs on the UI thread in slices of 60 ms; closing Wrapped does not stop it, a Playnite notification announces the file — cost if wrong: Playnite stutters slightly during an export.
- Lot 2 E: Ruling: the "Playnite gets dark after closing" report could not be reproduced (Escape from picker or story, save dialog, background GIF export, Show in Playnite) — cost: the bug may remain.
Lot 2 F: Ruling: the picker's tiles compute only the total time (WrappedCalculator.TotalTime), not a full report — cost: none, a test pins both to the same value.
Lot 2 F: Ruling: the timeline fits the whole period in the view for every kind; scrolling and its hint are gone — cost if wrong: a year's day labels are dense.
Lot 2 F: Ruling: the trophies button sits under "?" because the window's music and effects buttons take the row to its left — cost: none.
Lot 2 F: Ruling: the language setting is empty by default (follow Playnite); a language without a translation falls back to the same language's file, else English — cost: none.
Lot 2 F: Ruling: an extension counts as installed when its addon id is installed and not disabled (Playnite's add-on list), not when its data exists — cost: an installed extension with no data shows "Installed".
Lot 2 F: Ruling: UniPlaySong is driven through reflection on its internal playback service (pause source ThemeOverlay) and its live settings (default music); any missing member silently leaves both musics playing — cost if wrong: an UniPlaySong update can break the pause without notice.
Lot 2 F: Ruling: the music follows the featured game strictly: a game without its own track goes back to the default music instead of keeping the previous game's — cost: more switches between tracks.
Lot 2 F: Ruling: no-spoiler music = the default music while the podium guess is unanswered and, in the picker, on a period not watched yet; the quiz keeps following its game — cost: none.
Lot 2 F: Ruling: the language applies as soon as it is picked in the settings (the page itself switches); Cancel puts the previous one back — cost: none.
Lot 2 F: Ruling: music download is opt-in, off by default; at story start Wrapped hands UniPlaySong's own background download the featured and top games without music, once per game while Playnite runs. UniPlaySong writes its own library; Wrapped still writes nothing there — cost if wrong: a failed search is retried only after a Playnite restart.
Lot 2 F: Ruling: the download request is sent once the first slide is shown (ApplicationIdle) and UniPlaySong's method runs on a worker thread: called on the UI thread it waits on that same thread and Playnite freezes — cost if wrong: none, its notifications still show.
Lot 2 G: Ruling: UniPlaySong's default music is never played (the user finds it unsettling); with no game track, Wrapped's generated loop plays — cost: none.
Lot 2 G: Ruling: a slide's music is a game whose cover is on it: the first drawn (a ranking's first), the Backlog's suggestion, the trophies and the summary the top game, the rare unlocks list its first game; a slide with no cover keeps the music playing — cost: on a slide without covers the music may belong to the slide before.
Lot 2 G: Ruling: hovering a podium choice plays that game's music even before the answer (asked for); auto-download includes every podium choice so a decoy is not given away by the default loop — cost: a choice whose download failed still sounds different.
Lot 2 G: Ruling: the game sheet shows, under the cover, ExtraMetadataLoader's saved trailer (muted, looping) then Steam store screenshots for Steam games (public appdetails API, app id only, once per game while Playnite runs), else the Playnite background; Steam's own trailers are DASH/HLS streams WPF cannot play. Shown on every sheet, not only the Backlog's — cost: Wrapped's first network request.
Lot 2 G: Ruling: "mark every period as not watched" clears SeenPeriods; saved with OK, undone by Cancel — cost: none.
Lot 2 H: Ruling: the timeline scrolls again (month 110 px a day, year 14 px a day; wheel or drag between covers), reversing the Lot 2 F fit-to-screen ruling the user did not want; its covers open their sheet — cost: a dragged press that starts on a cover opens the sheet instead.
Lot 2 H: Ruling: hovering a podium choice or a timeline cover spotlights it: its music and its artwork as the backdrop (the podium's decoy backdrop no longer guards the answer once hovered, asked for) — cost: none.
Lot 2 H: Ruling: what plays shows in an animated bubble beside the music button, read on mouse enter (ToolTipOpening went stale) — cost: none.
Lot 2 H: Ruling: pill and round buttons draw a Rectangle with a clamped radius: a Border whose radius exceeds half its height bulges — cost: none.
Lot 2 H: Ruling: volume sliders are squared (perceived loudness); defaults raised to 60 % music, 70 % effects to keep the old loudness — cost: saved low values get much quieter, which is what the user asked.
Lot 2 H: Ruling: temporary music (opt-in) deletes, through UniPlaySong's own DeleteAllMusic at Playnite start, only the games Wrapped asked it to download more than 3 days ago; an exception to "never write to other extensions' data", asked for by the user — cost if wrong: music the user picked by hand for such a game in those 3 days goes too.
Lot 2 H: Ruling: a settings button under the trophies opens Wrapped's own Playnite settings and pulses with a hint until first clicked — cost: texts set in code keep the old language until Wrapped is reopened.
Lot 2 H: Ruling: hovering the music or effects button opens a bubble under it that grows into a volume slider (drag or wheel, 5 % a notch) bound to the settings and saved at once; moving a muted sound's slider unmutes it — cost: none.
Lot 2 H: Ruling: any volume above 0 % plays at least 0.01: the player keeps whole hundredths and the squared curve rounded 1–7 % to silence — cost: 1 % to 10 % sound alike.
Lot 2 H: Ruling: the slide change is a soft blip gliding 520 → 780 Hz at a third of the old whoosh's loudness (Sfx.Whoosh renamed Turn, which also gives it a new cached file); default volumes are 30 % music and 20 % effects, as asked, replacing the 60 / 70 % ruling above — cost: none.
Lot 2 H: Ruling: while the timeline scrolls, its covers do not react to hovering (they slide under a still mouse) and the backdrop shows the game the playhead last passed, the music unchanged; hovering plays a game once the scroll ends or the user takes over (wheel, drag) — cost: none.
Lot 2 I: Ruling: a "Play the games' music (UniPlaySong)" setting (on by default); off, Wrapped plays only its generated music, never downloads, and the download / temporary-music options grey out. UniPlaySong's own player is still paused during the story — cost: none.
Lot 2 I: Ruling: the timeline's backdrop changes at most every 1.5 s (then jumps to the latest game passed, the last one included); a hovered cover comes on top; the frieze stays 3 s once stopped instead of 1.5 s — cost: in a dense year, some games never reach the backdrop.
Lot 2 I: Ruling: a Gantt slide follows the timeline: up to 40 games in first-play order, bars = sessions merged when closer than 3 h (week), 1 day (month) or 7 days (year), clipped to the period. The timeline's playhead sweeps it in 9 s while one animated clip uncovers every bar; a list taller than the chart scrolls down linearly with the sweep; the wheel takes over and pauses. Bars use the theme's Paper colour, not each cover's colour (no 40 colour extractions at launch) — cost: rows look alike.
