# Playnite Wrapped Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Playnite GenericPlugin that shows an animated, story-style "Wrapped" recap of a chosen week, month or year, built from GameActivity sessions and PlayniteAchievements/SuccessStory unlocks.

**Architecture:** Three layers in one plugin assembly. `Data/` reads other extensions' files into plain models. `Stats/` turns models + a `Period` into a `WrappedReport` (pure C#, no WPF, no Playnite API, fully unit-tested). `UI/` is a full-screen WPF window that plays slides bound to the report, with Storyboard animations.

**Tech Stack:** C# / .NET Framework 4.6.2 / WPF, SDK-style csproj (`UseWPF`, `PlatformTarget x86`) built with `dotnet build` (.NET SDK 5.0.408, verified), NuGet `PlayniteSDK 6.19.0`, `Newtonsoft.Json 10.0.3` (same version Playnite ships), `SQLNado` + `sqlite3.x86.dll` (copied from the Playnite install into `lib/`), xUnit 2.4.2 x86 tests (verified working with SQLNado).

**Spec:** `docs/specs/2026-12-03-playnite-wrapped-design.md`

## Global Constraints

- Plugin type `GenericPlugin`, Id `0b7ea4b2-c613-48ea-bb16-097ab51a69ba`, display name "Playnite Wrapped" (provisional), assembly `PlayniteWrapped.dll`.
- Target `net462`, `PlatformTarget x86` (Playnite process is x86).
- Read other extensions' data **as files only, read-only**; never reference their DLLs, never write to their folders.
- GameActivity data: `%AppData%\Playnite\ExtensionsData\afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4\GameActivity\<GameId>.json`.
- PlayniteAchievements data: `…\ExtensionsData\e6aad2c9-6e06-4d8d-ac55-ac3b252b5f7b\achievement_cache.db` (SQLite, WAL), opened with `SQLITE_OPEN_READONLY`.
- SuccessStory data: `…\ExtensionsData\cebe6d32-8c46-4459-b993-5a5189d60788\SuccessStory\<GameId>.json`.
- Achievements: PlayniteAchievements wins per game; SuccessStory only for games PlayniteAchievements has no row for.
- All stored dates are UTC → convert with `ToLocalTime()` before any bucketing.
- Any read failure (missing folder, bad JSON, locked DB) is logged via `LogManager.GetLogger()` and skipped — never thrown to Playnite.
- Strings shown to users come from localization keys `LOCWrapped_*` in `Localization/en_US.xaml` and `Localization/fr_FR.xaml`; no hard-coded UI text.
- Animations: only `Opacity` / `RenderTransform` animated; no animated `BlurEffect`; easing always `CubicEase`/`QuinticEase` (`EaseOut`), never linear; must hold 60 fps at 2560×1440.
- Window opens (picker visible) in under ~1 s on a library of ~1,000 games.

## Review Focus

1. **User has GameActivity but no achievement plugin** → readers return empty, achievement slides (11) and achievement awards are skipped, no error. Pinned in Task 5 and Task 8.
2. **Period with no data** (e.g. current week on Monday morning) → picker does not offer it; `WrappedReport.IsEmpty` is true. Pinned in Task 6 and Task 9.
3. **Corrupted / half-written files and a locked DB** → file skipped, others still read. Pinned in Task 4 and Task 5.
4. **Deleted games and games without cover/background** → time counted in totals, excluded from tops/visuals; UI falls back to a generated gradient. Pinned in Task 6 (calc) and Task 10 (manual check).
5. **Midnight / timezone / week boundary** — a session at `2026-03-01T23:30:00Z` is Monday 00:30 in Paris (UTC+1) and belongs to that Monday's week. Pinned in Task 2 and Task 4.

---

## File Structure

```
PlayniteWrapped.sln
lib/                         SQLNado.dll, sqlite3.x86.dll (copied from %LOCALAPPDATA%\Playnite; MIT / public domain)
tools/deploy.ps1             build + copy output to %AppData%\Playnite\Extensions\PlayniteWrapped
src/PlayniteWrapped/
  PlayniteWrapped.csproj
  extension.yaml, icon.png
  WrappedPlugin.cs           entry points (sidebar, main menu, game menu), notifications
  WrappedSettings.cs         settings + view model
  WrappedSettingsView.xaml(.cs)
  Localization/en_US.xaml, fr_FR.xaml, Loc.cs (loader + Get(key))
  Data/Models.cs             Session, Unlock, AchievementData, GameInfo
  Data/GameActivityReader.cs
  Data/SuccessStoryReader.cs
  Data/PlayniteAchievementsReader.cs
  Data/AchievementSources.cs merge (PA priority)
  Data/LibrarySnapshot.cs    PlayniteApi → GameInfo dictionary + everything the calculator needs
  Stats/Period.cs
  Stats/WrappedReport.cs
  Stats/WrappedCalculator.cs
  Stats/Distributions.cs     heatmap, chronotype, streaks, genres/platforms/sources, profile
  Stats/Awards.cs
  UI/Theme.xaml              colors, fonts, text styles
  UI/Anim.cs                 animation helpers
  UI/ColorExtractor.cs       dominant color from an image
  UI/SlideDeck.cs            navigation state (pure logic)
  UI/WrappedWindow.xaml(.cs) shell: picker ↔ story, progress bars, input
  UI/PeriodPickerView.xaml(.cs)
  UI/Slides/*.xaml(.cs)      one UserControl per slide
  UI/ShareCardExporter.cs
tests/PlayniteWrapped.Tests/
  PlayniteWrapped.Tests.csproj
  Fixtures/…                 JSON files and builders
  *Tests.cs
```

---

### Task 1: Scaffold, dev loop, plugin visible in Playnite

**Files:**
- Create: `PlayniteWrapped.sln`, `src/PlayniteWrapped/PlayniteWrapped.csproj`, `extension.yaml`, `icon.png`, `WrappedPlugin.cs`, `UI/WrappedWindow.xaml(.cs)`, `tools/deploy.ps1`, `lib/SQLNado.dll`, `lib/sqlite3.x86.dll`, `tests/PlayniteWrapped.Tests/PlayniteWrapped.Tests.csproj`, `tests/PlayniteWrapped.Tests/SmokeTests.cs`, `.gitignore`

**Interfaces:**
- Produces: `class WrappedPlugin : GenericPlugin` with `public static WrappedPlugin Instance`, `public void OpenWrapped()`; `class WrappedWindow : Window` (empty dark window, Esc closes).

- [ ] **Step 1: `git init`, `.gitignore`** (bin/, obj/, *.user, .vs/)
- [ ] **Step 2: Plugin csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net462</TargetFramework>
    <UseWPF>true</UseWPF>
    <PlatformTarget>x86</PlatformTarget>
    <AssemblyName>PlayniteWrapped</AssemblyName>
    <RootNamespace>PlayniteWrapped</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="PlayniteSDK" Version="6.19.0" />
    <PackageReference Include="Newtonsoft.Json" Version="10.0.3" />
    <Reference Include="SQLNado"><HintPath>..\..\lib\SQLNado.dll</HintPath><Private>false</Private></Reference>
    <None Include="extension.yaml;icon.png" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

Test csproj: same TFM/platform, xunit 2.4.2, xunit.runner.visualstudio 2.4.5, Microsoft.NET.Test.Sdk 17.3.2, ProjectReference to the plugin, `Reference SQLNado` with `Private=true`, `None Include="..\..\lib\sqlite3.x86.dll" CopyToOutputDirectory="PreserveNewest"`.

- [ ] **Step 3: `extension.yaml`** — `Id: PlayniteWrapped_0b7ea4b2-c613-48ea-bb16-097ab51a69ba`, `Name: Playnite Wrapped`, `Version: 0.1.0`, `Module: PlayniteWrapped.dll`, `Type: GenericPlugin`, `Icon: icon.png`.
- [ ] **Step 4: `WrappedPlugin`** — `Id = Guid.Parse("0b7ea4b2-c613-48ea-bb16-097ab51a69ba")`; `GetSidebarItems()` returns one `SidebarItem { Type = SiderbarItemType.Button, Title = "Wrapped", Activated = OpenWrapped }`; `GetMainMenuItems()` returns `MainMenuItem { MenuSection = "@Wrapped", Description = "Wrapped", Action = _ => OpenWrapped() }`; `GetGameMenuItems()` returns one item "Wrapped" (fullscreen fallback). `OpenWrapped()` shows `WrappedWindow` with `Owner = PlayniteApi.Dialogs.GetCurrentAppWindow()`, `WindowState = Maximized`, `WindowStyle = None`.
- [ ] **Step 5: `tools/deploy.ps1`** — `dotnet build src/PlayniteWrapped -c Release`, then mirror `bin/Release/net462/*` (excluding `SQLNado.dll`, `Playnite.SDK.dll`, `Newtonsoft.Json.dll`) into `$env:APPDATA\Playnite\Extensions\PlayniteWrapped`. Refuse to run while `Playnite.DesktopApp` or `Playnite.FullscreenApp` is running (print a message, exit 1).
- [ ] **Step 6: Smoke test** `Plugin_id_matches_manifest`: read `extension.yaml` from output dir, assert it contains `0b7ea4b2-c613-48ea-bb16-097ab51a69ba`.
- [ ] **Step 7: Verify** `dotnet test` → 1 passed; close Playnite, run `tools/deploy.ps1`, start Playnite → sidebar button "Wrapped" opens a black maximized window, Esc closes it. Then switch to Fullscreen mode and record whether the main menu or the game menu shows "Wrapped" (note result in `README.md` under "Fullscreen entry").
- [ ] **Step 8: Commit** `feat: scaffold Playnite Wrapped plugin`

---

### Task 2: Period

**Files:**
- Create: `Stats/Period.cs`
- Test: `tests/PlayniteWrapped.Tests/PeriodTests.cs`

**Interfaces:**
- Produces:
  - `enum PeriodKind { Week, Month, Year }`
  - `readonly struct Period : IEquatable<Period> { PeriodKind Kind; DateTime Start; DateTime End /*exclusive, local*/; static Period Containing(PeriodKind k, DateTime local, DayOfWeek firstDay); Period Previous(); Period Next(); bool Contains(DateTime local); int Days; }`

- [ ] **Step 1: Failing tests**

```csharp
[Fact] public void Week_starts_on_monday_for_fr() {
  var p = Period.Containing(PeriodKind.Week, new DateTime(2026,12,3,15,0,0), DayOfWeek.Monday);
  Assert.Equal(new DateTime(2026,11,30), p.Start); Assert.Equal(new DateTime(2026,12,7), p.End); }
[Fact] public void Sunday_belongs_to_previous_monday_week() {
  Assert.Equal(new DateTime(2026,11,30), Period.Containing(PeriodKind.Week, new DateTime(2026,12,6,23,59,0), DayOfWeek.Monday).Start); }
[Fact] public void Month_and_year_bounds() {
  var m = Period.Containing(PeriodKind.Month, new DateTime(2026,2,14), DayOfWeek.Monday);
  Assert.Equal(new DateTime(2026,2,1), m.Start); Assert.Equal(new DateTime(2026,3,1), m.End);
  var y = Period.Containing(PeriodKind.Year, new DateTime(2026,7,1), DayOfWeek.Monday);
  Assert.Equal(new DateTime(2026,1,1), y.Start); Assert.Equal(new DateTime(2027,1,1), y.End); }
[Fact] public void Previous_month_of_march_is_february() {
  Assert.Equal(new DateTime(2026,2,1), Period.Containing(PeriodKind.Month, new DateTime(2026,3,10), DayOfWeek.Monday).Previous().Start); }
[Fact] public void End_is_exclusive() {
  var w = Period.Containing(PeriodKind.Week, new DateTime(2026,12,3), DayOfWeek.Monday);
  Assert.False(w.Contains(new DateTime(2026,12,7))); Assert.True(w.Contains(new DateTime(2026,12,6,23,59,59))); }
```

- [ ] **Step 2: Run** `dotnet test --filter Period` → FAIL.
- [ ] **Step 3: Implement** `Period`.
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat: period model`

---

### Task 3: Design system, story shell and visual prototype (USER CHECKPOINT)

The spec requires validating the look before building everything. This task ships the real shell with three slides on **sample data**.

**Files:**
- Create: `UI/Theme.xaml`, `UI/Anim.cs`, `UI/ColorExtractor.cs`, `UI/SlideDeck.cs`, `UI/ISlide.cs`, `UI/Slides/IntroSlide.xaml`, `UI/Slides/TotalTimeSlide.xaml`, `UI/Slides/TopGameSlide.xaml`, `Data/Models.cs` (only `GameInfo` and `LibraryView` as defined in Task 4), `Stats/WrappedReport.cs` (only `Period`, `TotalTime`, `PreviousTotalTime`, `FilmEquivalent`, `TopGames` + `GameStat`, as defined in Task 6), `UI/SampleReport.cs`
- Modify: `UI/WrappedWindow.xaml(.cs)`
- Test: `tests/PlayniteWrapped.Tests/SlideDeckTests.cs`, `ColorExtractorTests.cs`

**Interfaces:**
- Produces:
  - `interface ISlide { bool HasContent(WrappedReport r); void Bind(WrappedReport r, LibraryView lib); void PlayIn(); TimeSpan Duration { get; } }` — `LibraryView` = `IReadOnlyDictionary<Guid, GameInfo>` alias class from Task 4.
  - `class SlideDeck { SlideDeck(IReadOnlyList<bool> hasContent); int Current; int Count; bool Next(); bool Previous(); void JumpToLast(); }` — skips slides whose `hasContent` is false; `Next()` returns false at the end.
  - `static class Anim { void FadeUp(UIElement e, double delayMs, double distance = 40); void CountUp(TextBlock t, double to, string format, double durationMs); void Stagger(IEnumerable<UIElement> items, double stepMs); void KenBurns(FrameworkElement e, double seconds); }`
  - `static class ColorExtractor { Color Dominant(BitmapSource img); }` — downscale to 32×32, ignore pixels with saturation < 0.2 or luminance outside [0.15, 0.9], return the hue bucket (24 buckets) with most weight, averaged; fallback `#7C4DFF`.

- [ ] **Step 1: Failing tests** `SlideDeckTests`:

```csharp
[Fact] public void Next_skips_slides_without_content() {
  var d = new SlideDeck(new[] { true, false, true });
  Assert.True(d.Next()); Assert.Equal(2, d.Current); Assert.False(d.Next()); }
[Fact] public void Starts_on_first_slide_with_content() {
  Assert.Equal(1, new SlideDeck(new[] { false, true }).Current); }
[Fact] public void Previous_at_start_stays() {
  var d = new SlideDeck(new[] { true, true }); Assert.False(d.Previous()); Assert.Equal(0, d.Current); }
```

`ColorExtractorTests`: a 64×64 `WriteableBitmap` filled 75% pure red `#E53935` and 25% gray → `Dominant` has R > 180 and G < 90; an all-gray bitmap → `#7C4DFF`.

- [ ] **Step 2: Run** `dotnet test --filter "SlideDeck|ColorExtractor"` → FAIL (types missing).
- [ ] **Step 3: Implement** `SlideDeck`, `ColorExtractor`, `Anim`.
- [ ] **Step 4: Run** same filter → PASS.
- [ ] **Step 5: Theme.xaml** — background `#0B0B12`; text `#F5F5F7`; secondary text `#A1A1B3`; accent default `#7C4DFF` (overridden per slide by `ColorExtractor`); font `Segoe UI Variable Display` with fallback `Segoe UI`; styles `HeroNumber` (160 px, Black), `Title` (56 px, Bold), `Body` (24 px), `Caption` (16 px, uppercase, letter-spaced via `Typography.Capitals`).
- [ ] **Step 6: Story shell in `WrappedWindow`** — top: one thin progress bar per slide that has content (filled = done, animating = current); center: `ContentControl` hosting the current slide; transitions = outgoing slide fades/slides left 60 px over 350 ms, incoming `PlayIn()`. Input: Right/Space/Enter/mouse-click-right-half/gamepad A (Playnite maps A to Enter) = next; Left/Backspace/click-left-half = previous; mouse down held > 250 ms = pause; Esc = close; `S` / "Passer au résumé" button = `JumpToLast()`. Auto-advance after `slide.Duration` (default 7 s) unless paused.
- [ ] **Step 7: Three prototype slides** bound to `SampleReport.Create()` (hard-coded numbers + games pulled from the real library by highest `Playtime` so covers are real): Intro (cover mosaic parallax + title word-by-word), TotalTime (CountUp hours + "= N films" + trend arrow), TopGame (Ken Burns background with pre-blurred downscaled image, cover reveal, accent from `ColorExtractor`).
- [ ] **Step 8: Verify** deploy, open Wrapped, step through: no stutter at 1440p (check with Task Manager GPU usage and visually), Esc works. Take screenshots of the 3 slides.
- [ ] **Step 9: Commit** `feat: story shell and prototype slides`
- [ ] **Step 10: CHECKPOINT** — show the screenshots to the user; apply their visual feedback before Task 10 builds the remaining slides. Record decisions in the spec's §4 "Identité visuelle".

---

### Task 4: Models and GameActivity reader

**Files:**
- Create: `Data/GameActivityReader.cs`
- Modify: `Data/Models.cs` (add `Session`; `GameInfo` and `LibraryView` already exist from Task 3 with the shapes below)
- Test: `tests/PlayniteWrapped.Tests/GameActivityReaderTests.cs`, `Fixtures/GameActivity/*.json`

**Interfaces:**
- Produces:
  - `sealed class Session { Guid GameId; DateTime StartLocal; int Seconds; }`
  - `sealed class GameInfo { Guid Id; string Name; string CoverPath; string BackgroundPath; IReadOnlyList<string> Genres; IReadOnlyList<string> Platforms; string Source; DateTime? AddedLocal; bool Hidden; bool IsEmulated; }`
  - `sealed class LibraryView : ReadOnlyDictionary<Guid, GameInfo>` (ctor takes `IDictionary<Guid, GameInfo>`)
  - `static class GameActivityReader { const string PluginDataFolder = "afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4"; IReadOnlyList<Session> Read(string gameActivityDir); }` — `GameId` from file name (skip files whose name is not a GUID, e.g. `.zip`, `.done`); each `Items[]` → `DateSession` (UTC) `.ToLocalTime()`, `ElapsedSeconds`; returns empty list when the folder is missing.

- [ ] **Step 1: Fixtures** — `11111111-1111-1111-1111-111111111111.json` with two items (`2026-03-01T23:30:00Z`, 3600 s) and (`2026-03-05T10:00:00Z`, 45 s); `22222222-2222-2222-2222-222222222222.json` containing `{"Items":[` (truncated); `notes.done` (empty).
- [ ] **Step 2: Failing tests**

```csharp
[Fact] public void Reads_sessions_and_converts_to_local() {
  var s = GameActivityReader.Read(Fixture("GameActivity"));
  Assert.Equal(2, s.Count);
  Assert.All(s, x => Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), x.GameId));
  Assert.Contains(s, x => x.StartLocal == new DateTime(2026,3,1,23,30,0, DateTimeKind.Utc).ToLocalTime() && x.Seconds == 3600); }
[Fact] public void Corrupted_file_is_skipped_not_thrown() { GameActivityReader.Read(Fixture("GameActivity")); }
[Fact] public void Missing_folder_returns_empty() { Assert.Empty(GameActivityReader.Read(@"C:\nope\nope")); }
```

- [ ] **Step 3: Run** → FAIL. **Step 4: Implement** with `JsonConvert.DeserializeObject` into a private DTO (`Items: List<{ DateTime DateSession; int ElapsedSeconds }>`, `DateTimeZoneHandling.Utc`). **Step 5: Run** → PASS.
- [ ] **Step 6: Commit** `feat: GameActivity reader`

---

### Task 5: Achievement readers and merge

**Files:**
- Create: `Data/SuccessStoryReader.cs`, `Data/PlayniteAchievementsReader.cs`, `Data/AchievementSources.cs`
- Modify: `Data/Models.cs`
- Test: `SuccessStoryReaderTests.cs`, `PlayniteAchievementsReaderTests.cs`, `AchievementSourcesTests.cs`, `Fixtures/SuccessStory/*.json`

**Interfaces:**
- Produces:
  - `sealed class Unlock { Guid GameId; string Name; DateTime UnlockLocal; double? GlobalPercent; string IconPath; }`
  - `sealed class AchievementData { IReadOnlyList<Unlock> Unlocks; IReadOnlyDictionary<Guid,int> TotalByGame; static AchievementData Empty; }`
  - `static class SuccessStoryReader { const string PluginDataFolder = "cebe6d32-8c46-4459-b993-5a5189d60788"; AchievementData Read(string successStoryDir); }` — file name = GameId; total = `Items.Count`; unlocked when `DateUnlocked` is non-null and year > 1; `GlobalPercent = Percent`; icon `UrlUnlocked`.
  - `static class PlayniteAchievementsReader { const string PluginDataFolder = "e6aad2c9-6e06-4d8d-ac55-ac3b252b5f7b"; AchievementData Read(string dbPath); }` — opens with `SQLiteOpenOptions.SQLITE_OPEN_READONLY`, uses `LoadRows`. Queries:

```sql
-- unlocks
SELECT g.PlayniteGameId, COALESCE(m.DisplayName, d.DisplayName) AS Name, ua.UnlockTimeUtc,
       COALESCE(m.GlobalPercentUnlocked, d.GlobalPercentUnlocked) AS Pct, d.UnlockedIconPath
FROM UserAchievements ua
JOIN UserGameProgress p ON p.Id = ua.UserGameProgressId
JOIN Users u ON u.Id = p.UserId AND u.IsCurrentUser = 1
JOIN Games g ON g.Id = p.GameId
JOIN PlatformDefinitions d ON d.Id = ua.AchievementDefinitionId
LEFT JOIN AchievementMetadataLayer m ON m.AchievementDefinitionId = d.Id AND m.Cleared = 0
WHERE ua.Unlocked = 1 AND ua.UnlockTimeUtc IS NOT NULL AND g.PlayniteGameId IS NOT NULL;
-- totals
SELECT g.PlayniteGameId, p.TotalAchievements FROM UserGameProgress p
JOIN Users u ON u.Id = p.UserId AND u.IsCurrentUser = 1
JOIN Games g ON g.Id = p.GameId
WHERE p.HasAchievements = 1 AND g.PlayniteGameId IS NOT NULL;
```

  - `static class AchievementSources { AchievementData Merge(AchievementData pa, AchievementData ss); }` — for each game present in `pa.TotalByGame`, use only PA unlocks/total; otherwise SS.

- [ ] **Step 1: Failing tests**
  - SuccessStory fixture with 3 items (one `DateUnlocked: "2025-01-26T08:29:00Z"`, `Percent: 3.2`; one `DateUnlocked: "0001-01-01T00:00:00"`; one without `DateUnlocked`) → 1 unlock, total 3, `GlobalPercent == 3.2`.
  - PA test builds a temp DB file with SQLNado (`CREATE TABLE` the 6 tables above with only the used columns), inserts one current user + one non-current user, each with one unlocked row → `Read` returns exactly the current user's unlock, total from `TotalAchievements`.
  - `Read` on a missing path → `AchievementData.Empty`; on a file containing garbage bytes → `Empty`, no throw.
  - Merge: game A in both (PA 2 unlocks, SS 5) → 2; game B only SS → SS unlocks kept.
- [ ] **Step 2: Run** `dotnet test --filter "SuccessStory|PlayniteAchievements|AchievementSources"` → FAIL.
- [ ] **Step 3: Implement.** **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat: achievement readers`

---

### Task 6: Calculator — core numbers

**Files:**
- Create: `Stats/WrappedCalculator.cs`
- Modify: `Stats/WrappedReport.cs` (fill all fields)
- Test: `WrappedCalculatorTests.cs`, `Fixtures/Builders.cs` (helpers `Game(name, …)`, `S(gameId, "2026-03-02 21:00", minutes)`)

**Interfaces:**
- Consumes: `Period`, `Session`, `Unlock`, `AchievementData`, `GameInfo`, `LibraryView`.
- Produces:
  - `sealed class CalcOptions { bool ExcludeHidden = true; DateTime NowLocal; }`
  - `static class WrappedCalculator { WrappedReport Calculate(Period p, IReadOnlyList<Session> all, AchievementData ach, LibraryView lib, CalcOptions o); }`
  - `WrappedReport` fields: `Period Period; TimeSpan TotalTime; TimeSpan? PreviousTotalTime; int SessionCount; int ActiveDays; TimeSpan AverageSession; SessionHighlight LongestSession (Guid GameId, DateTime StartLocal, TimeSpan Duration); IReadOnlyList<GameStat> TopGames (Guid GameId, TimeSpan Time, int Sessions, double Share); IReadOnlyList<Guid> FirstTimeGames; IReadOnlyList<Guid> AddedGames; double FilmEquivalent; int DistinctGames;` + fields from Tasks 7–8; `bool IsEmpty => TotalTime == TimeSpan.Zero && UnlockCount == 0`.

Rules (spec §6): session belongs to its start date; sessions < 60 s add time but not `SessionCount`/`AverageSession`/`LongestSession`; games missing from `lib` count in `TotalTime` but never in `TopGames`/`FirstTimeGames`/`LongestSession`; hidden games are removed entirely when `ExcludeHidden`; `FirstTimeGames` = known games whose earliest session in `all` is inside the period, ordered by time played desc; `AddedGames` = `AddedLocal` in period; `TopGames` = top 5 by time; `FilmEquivalent = TotalTime.TotalHours / 2`; `PreviousTotalTime` = total of `p.Previous()` (null if that total is zero).

- [ ] **Step 1: Failing tests** (one `[Fact]` each):
  - `Total_includes_deleted_games_but_top_does_not` — known A 60 min, unknown game 30 min → `TotalTime == 90 min`, `TopGames` = [A].
  - `Short_sessions_count_time_not_sessions` — 30 s + 10 min → `SessionCount == 1`, `TotalTime == 10.5 min`.
  - `Hidden_games_excluded_by_default` — hidden 60 min → `TotalTime == 0`, `IsEmpty`.
  - `Session_counts_on_start_day` — 23:30 Sunday → active day is Sunday, not in next week.
  - `First_time_game_requires_no_earlier_session` — A played in Feb and March, B only March, period = March → `FirstTimeGames == [B]`.
  - `Top_is_five_ordered_by_time_with_share` — 6 games → 5 items, descending, `Share` sums ≤ 1, top share = time/total.
  - `Previous_total_null_when_previous_empty`.
  - `Empty_period_is_empty` — no sessions, no unlocks → `IsEmpty`.
  - `Fifty_thousand_sessions_under_200ms` — synthetic 50,000 sessions over 2,000 games; `Stopwatch` < 200 ms (Review Focus perf).
- [ ] **Step 2: Run** `dotnet test --filter WrappedCalculator` → FAIL. **Step 3: Implement** (single pass grouping, `Dictionary<Guid,…>`, no LINQ inside per-session loops). **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat: core wrapped stats`

---

### Task 7: Calculator — distributions, rhythm, streaks, profile

**Files:**
- Create: `Stats/Distributions.cs`
- Modify: `Stats/WrappedCalculator.cs`, `Stats/WrappedReport.cs`
- Test: `DistributionsTests.cs`

**Interfaces:**
- Produces (added to `WrappedReport`):
  - `IReadOnlyList<ShareItem> Genres, Platforms, Sources` — `ShareItem(string Name, TimeSpan Time, double Fraction)`, desc, top 6 + "Other" bucket (key `LOCWrapped_Other`) when more. A game with N genres splits its time equally across them.
  - `double[] Heatmap` — length 168, index = `dayIndex * 24 + hour`, `dayIndex` 0 = period first day of week; value = seconds by **start hour** (shortcut: not spread across hours; upgrade if users report it).
  - `Chronotype Chronotype` — `enum { NightOwl, EarlyBird, Balanced }`: NightOwl if share of time starting 00:00–04:59 > 0.30, else EarlyBird if 05:00–08:59 > 0.20, else Balanced.
  - `DateTime? BusiestDay; int? BusiestMonth` (month only for Year periods).
  - `int LongestStreakDays` (consecutive active days in period); `int LongestBreakDays` (consecutive inactive days within `[Start, min(End, NowLocal.Date+1))`, only counted between two active days).
  - `PlayerProfile Profile` — `enum { Adventurer, Strategist, Competitor, Builder, Retro, Eclectic }`: Retro if emulated share > 0.5; else top genre matched case-insensitively — Adventurer: `rpg|role|adventure|action`; Strategist: `strateg|tactic|puzzle|turn`; Competitor: `shoot|fight|sport|racing|moba|battle`; Builder: `simul|sandbox|build|manage|craft`; Eclectic if top genre share < 0.25 or no match.

- [ ] **Step 1: Failing tests** — heatmap index for a Wednesday 22:10 session in a Monday-first week = `2*24+22`; NightOwl at 31 % 01:00 time; streak: active Mon,Tue,Wed,Fri → streak 3, break 1; genre split: game with 2 genres 2 h → each 1 h; Retro profile when emulated 3 h of 5 h; 8 genres → 6 + Other.
- [ ] **Step 2: Run** `dotnet test --filter Distributions` → FAIL. **Step 3: Implement.** **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat: rhythm, streaks and profile`

---

### Task 8: Achievements stats and Wrapped awards

**Files:**
- Create: `Stats/Awards.cs`
- Modify: `Stats/WrappedCalculator.cs`, `Stats/WrappedReport.cs`
- Test: `AwardsTests.cs`

**Interfaces:**
- Produces (added to `WrappedReport`): `int UnlockCount; Unlock RarestUnlock (lowest GlobalPercent, ties → earliest); Guid? MostUnlocksGame; int MostUnlocksCount; IReadOnlyList<Guid> CompletedGames (all achievements unlocked and last unlock in period); IReadOnlyList<AwardId> Awards`.
- `enum AwardId { Marathon, NightOwl, EarlyBird, Loyal, Explorer, Regular, WeekendWarrior, Retro, RareHunter, Completionist, Versatile }`
- `static class Awards { IReadOnlyList<AwardId> Compute(WrappedReport r, IReadOnlyList<Session> inPeriod, LibraryView lib); }` — thresholds as named `const`s:
  - Marathon: a session > 4 h. NightOwl / EarlyBird: same thresholds as `Chronotype`. Loyal: top game share > 0.5. Explorer: `DistinctGames` ≥ 3 (week) / 5 (month) / 10 (year). Regular: `LongestStreakDays` ≥ 7 (≥ 5 for Week). WeekendWarrior: Sat+Sun share > 0.6. Retro: any emulated time. RareHunter: an unlock with `GlobalPercent < 5`. Completionist: `CompletedGames` non-empty. Versatile: ≥ 3 distinct platforms with time.
  - Time-share awards (NightOwl, EarlyBird, Loyal, WeekendWarrior) require `TotalTime ≥ 1 h`.

- [ ] **Step 1: Failing tests** — one positive and one negative case per award; plus `No_achievement_data_gives_no_achievement_awards` (`AchievementData.Empty` → no RareHunter/Completionist, `UnlockCount == 0`); `Loyal_needs_one_hour` (one game 30 min total → no Loyal).
- [ ] **Step 2: Run** `dotnet test --filter Awards` → FAIL. **Step 3: Implement.** **Step 4: Run** → PASS.
- [ ] **Step 5: Commit** `feat: achievements stats and awards`

---

### Task 9: Wiring — library snapshot, loading, period picker, settings, localization

**Files:**
- Create: `Data/LibrarySnapshot.cs`, `UI/PeriodPickerView.xaml(.cs)`, `WrappedSettings.cs`, `WrappedSettingsView.xaml(.cs)`, `Localization/en_US.xaml`, `Localization/fr_FR.xaml`, `Localization/Loc.cs`
- Modify: `WrappedPlugin.cs`, `UI/WrappedWindow.xaml(.cs)`, `src/PlayniteWrapped/PlayniteWrapped.csproj` (copy `Localization/*.xaml` to output)
- Test: `PeriodAvailabilityTests.cs`

**Interfaces:**
- Produces:
  - `sealed class LibrarySnapshot { LibraryView Library; IReadOnlyList<Session> Sessions; AchievementData Achievements; bool HasGameActivity; bool HasAchievements; static LibrarySnapshot Load(IPlayniteAPI api); }` — `GameInfo` from `api.Database.Games` (`CoverImage`/`BackgroundImage` via `api.Database.GetFullFilePath`, `Genres`/`Platforms` names, `Source?.Name`, `Added`, `Hidden`, `IsEmulated = GameActions any Type == GameActionType.Emulator`). Data dirs from `api.Paths.ExtensionsDataPath` + the `PluginDataFolder` constants.
  - `static class PeriodAvailability { IReadOnlyList<Period> Available(PeriodKind k, IReadOnlyList<Session> s, AchievementData a, DayOfWeek firstDay, DateTime nowLocal); }` — periods with ≥ 1 session or unlock, newest first, never in the future.
  - `WrappedSettings : ObservableObject, ISettings` with `bool ExcludeHidden = true; bool NotifyNewPeriod = true; bool AutoAdvance = true; DateTime? LastNotifiedWeek, LastNotifiedMonth, LastNotifiedYear`.
  - `static class Loc { void Load(string pluginDir, string playniteLanguage); string Get(string key); }` — merges `en_US.xaml` then `<lang>.xaml` (if present) into `Application.Current.Resources`.
- [ ] **Step 1: Failing tests** `PeriodAvailability`: sessions in Jan and March 2026 → Month list = [March, January]; a session dated tomorrow → not offered; achievements-only month is offered.
- [ ] **Step 2: Run** → FAIL. **Step 3: Implement** `PeriodAvailability`. **Step 4: Run** → PASS.
- [ ] **Step 5: Loading flow** — `OpenWrapped()` shows the window immediately with a short loader, runs `LibrarySnapshot.Load` on `Task.Run`, then shows the picker. If `!HasGameActivity`: show a full-screen message (`LOCWrapped_NeedGameActivity`) with a button opening `https://playnite.link/addons.html#playnite-gameactivity-plugin` via `Process.Start`. If `!HasAchievements`: picker shows a small hint (`LOCWrapped_AchievementsHint`).
- [ ] **Step 6: Picker** — tabs Semaine/Mois/Année, left/right arrows across `Available(...)`, preview line "Xh · N jeux" computed via `WrappedCalculator.Calculate` for the selected period (cached per period), big "Lancer" button → story with the computed report. Keyboard/gamepad: Left/Right = period, Up/Down = kind, Enter = launch.
- [ ] **Step 7: Settings view** — three checkboxes bound to the settings; `WrappedWindow` reads `AutoAdvance` (off = manual navigation only) and `CalcOptions.ExcludeHidden` comes from `ExcludeHidden`.
- [ ] **Step 8: Verify** deploy; open Wrapped; switch kinds and periods; numbers in preview for the current month match GameActivity's own monthly view for the same month (± rounding). Uninstall-test: temporarily rename the GameActivity data folder → message appears, no crash; rename back.
- [ ] **Step 9: Commit** `feat: data loading, period picker, settings, localization`

---

### Task 10: Slides 1–7 on real data

**Files:**
- Create: `UI/Slides/RhythmSlide.xaml`, `Top5Slide.xaml`, `DiscoveriesSlide.xaml`, `GenresProfileSlide.xaml`
- Modify: `IntroSlide`, `TotalTimeSlide`, `TopGameSlide` (bind to real report), `UI/WrappedWindow.xaml.cs` (slide list)

**Interfaces:** each implements `ISlide` (Task 3). `HasContent` rules: Intro/TotalTime always when `!IsEmpty`; Rhythm when `SessionCount > 0`; TopGame/Top5 when `TopGames.Count ≥ 1` / `≥ 2`; Discoveries when `FirstTimeGames` or `AddedGames` non-empty; GenresProfile when `Genres` non-empty.

- [ ] **Step 1: Build each slide** following spec §4 table rows 1–7 (content + animation column). Missing cover/background → gradient from accent color to `#0B0B12`. Text for profile/chronotype via `LOCWrapped_Profile_<enum>` keys with a one-line description each.
- [ ] **Step 2: Verify** with real data on three periods (a busy month, a quiet week, last year): no empty-looking slide, numbers match the picker preview, a deleted/cover-less game shows the gradient fallback, 60 fps visually at 1440p.
- [ ] **Step 3: Commit** `feat: slides 1-7`

---

### Task 11: Slides 8–12

**Files:**
- Create: `UI/Slides/PlatformsSlide.xaml`, `HeatmapSlide.xaml`, `StreaksSlide.xaml`, `AchievementsSlide.xaml`, `AwardsSlide.xaml`, `UI/AwardIcons.xaml` (one vector `Geometry` per `AwardId`)

**Interfaces:** `ISlide` (Task 3). `HasContent`: Platforms when `Platforms.Count ≥ 1`; Heatmap when `SessionCount ≥ 3`; Streaks when `ActiveDays ≥ 2`; Achievements when `UnlockCount > 0`; Awards when `Awards.Count > 0`.

- [ ] **Step 1: Build slides** per spec §4 rows 8–12. Heatmap: 7×24 `Rectangle`s in a `UniformGrid`, opacity = value / max, revealed column by column with `Anim.Stagger` (20 ms). Achievements: rarest unlock icon (local path or http URL; `BitmapImage` with `DecodePixelWidth = 256`, fallback trophy geometry). Award names/descriptions via `LOCWrapped_Award_<enum>` and `LOCWrapped_Award_<enum>_Desc`.
- [ ] **Step 2: Verify** on a period with achievements and one without (rename PA DB + SS folder temporarily): achievement slide and achievement awards absent, rest intact.
- [ ] **Step 3: Commit** `feat: slides 8-12`

---

### Task 12: Summary card and PNG export

**Files:**
- Create: `UI/Slides/SummarySlide.xaml`, `UI/ShareCardExporter.cs`
- Test: `ShareCardExporterTests.cs`

**Interfaces:**
- Produces: `static class ShareCardExporter { BitmapSource Render(FrameworkElement card, int width = 1080, int height = 1920); void SavePng(BitmapSource img, string path); }` — renders the card off-screen with `Measure`/`Arrange`/`RenderTargetBitmap` at 96 DPI.

- [ ] **Step 1: Failing test** (STA thread): render a 200×300 `Border` with red background → bitmap 1080×1920, center pixel red; `SavePng` writes a file starting with PNG signature `89 50 4E 47`.
- [ ] **Step 2: Run** `dotnet test --filter ShareCard` → FAIL. **Step 3: Implement.** **Step 4: Run** → PASS.
- [ ] **Step 5: Summary slide** — 9:16 card: period label, top game cover, hours, top genre, profile, up to 4 award icons, "Playnite Wrapped" wordmark. Buttons: "Exporter en PNG" (`api.Dialogs.SaveFile("PNG|*.png")`, default name `Wrapped-<period>.png`) and "Copier" (`Clipboard.SetImage`).
- [ ] **Step 6: Verify** export a PNG, open it: crisp text, correct numbers.
- [ ] **Step 7: Commit** `feat: summary card and PNG export`

---

### Task 13: Notifications, fullscreen pass, packaging

**Files:**
- Modify: `WrappedPlugin.cs`, `README.md`
- Test: `NotificationRuleTests.cs`

**Interfaces:**
- Produces: `static class NotificationRule { PeriodKind? Due(DateTime nowLocal, WrappedSettings s, Func<Period, bool> hasData, DayOfWeek firstDay); }` — returns the largest kind (Year > Month > Week) whose previous period ended since its `LastNotified*`, has data, and was not yet notified.

- [ ] **Step 1: Failing tests** — on 2027-01-01 with data → Year; on 2026-12-01 → Month; same day twice (after updating `LastNotifiedMonth`) → null; no data → null.
- [ ] **Step 2: Run** → FAIL. **Step 3: Implement**; in `OnApplicationStarted` (if `NotifyNewPeriod`) call it and `api.Notifications.Add(new NotificationMessage("wrapped-ready", text, NotificationType.Info, () => OpenWrapped()))`, then save the `LastNotified*` date. **Step 4: Run** → PASS.
- [ ] **Step 5: Fullscreen pass** — in Fullscreen mode, open Wrapped through the entry recorded in Task 1, play a full story with a gamepad only (A next, B back via Backspace mapping, Start/Esc close). Fix any focus issue (`FocusManager.FocusedElement` on the window after each slide change).
- [ ] **Step 6: Package** — `& "$env:LOCALAPPDATA\Playnite\Toolbox.exe" pack src\PlayniteWrapped\bin\Release\net462 dist` → `dist\PlayniteWrapped_0b7ea4b2-….pext`; install it on a clean Playnite profile (portable copy) and open Wrapped.
- [ ] **Step 7: README** — what it does, required extensions (GameActivity required; PlayniteAchievements or SuccessStory optional), screenshots, fullscreen entry.
- [ ] **Step 8: Commit** `feat: notifications and packaging`
