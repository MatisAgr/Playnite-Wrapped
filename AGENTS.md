# Playnite Wrapped

Playnite GenericPlugin: a "Wrapped"-style story (week / month / year) built from GameActivity sessions and achievement extensions.

## Layout

- `src/PlayniteWrapped/Data/` — read-only readers (GameActivity JSON, SuccessStory, PlayniteAchievements SQLite) into `LibrarySnapshot`. Never write to other extensions' data.
- `src/PlayniteWrapped/Stats/` — pure, tested logic: `WrappedCalculator` → `WrappedReport`, `Extras`, `Awards`, `Podium`, `Quiz`, `PickerPages`.
- `src/PlayniteWrapped/UI/` — WPF. `WrappedWindow` hosts the picker (`PeriodPickerView`) and the story (`Slides/*`, one `SlideBase` per slide, order in `WrappedWindow.StartStory`).
- `docs/specs/` — design docs (the lot 2 doc lists what is done and what is next). `docs/decisions.md` — rulings taken during implementation. Both are in French; each spec starts with an English summary. `docs/wiki/` is English. `docs/README.md` maps every folder to its language.

## Commands

- Tests: `dotnet test -nologo -v q` (xunit, net462). Redirect output to a file and read the tail.
- Deploy to the local Playnite (closes it, installs, restarts it): `powershell -NoProfile -File tools/redeploy.ps1`.
- Package: `tools/pack.ps1`.
- Add strings: `python tools/addloc.py strings.json` with `[{fr...}, {en...}]`, keys without the `LOCWrapped_` prefix. Existing keys are skipped.
- Translations (es, de, it, pt_BR, any new one): `python tools/checkloc.py [lang]` lists missing texts and errors; `addloc.py` only writes fr and en, others fall back to English. Contributor wiki: `docs/wiki/` (quiz questions, fun facts, languages).

## Constraints

- net462 / C# 7.3: no ValueTuple, no `ToHashSet`, no `FirstOrDefault(pred, default)`. No `InternalsVisibleTo`: what tests touch is public.
- Every slide is a 1920×1080 `Grid` inside a `Viewbox`. Styles come from `UI/Theme.xaml` via `{DynamicResource}` / `SetResourceReference` (Hero, Headline, Lead, Small, Paper, Ink, Muted, TextFont, DisplayFont, IconFont).
- Motion goes through `Anim` (Restart, To, FadeUp, Reveal, Stagger, Drift, CountUp, KenBurns). `Reveal`/`FadeUp` hold Opacity through an animation: change it later with `Restart`, not a plain value. `Anim.Transform` replaces a non-group RenderTransform: use LayoutTransform for static rotation.
- Text: `Loc.Get` / `Loc.Format`, never literals. XAML `sys:String` trims leading spaces and collapses double spaces: add them in code. `Loc.Get` returns the key itself in tests.
- `Bind` runs only for slides whose `HasData` is true.
- Mouse: the window root navigates (left third back, rest forward, hold to pause). A child that handles a click sets `e.Handled`. A slide that waits for an answer sets `Blocking` and calls `Unblock()`.
- Write C# with escapes (`\n`) through the Write/Edit tools, not shell heredocs.
