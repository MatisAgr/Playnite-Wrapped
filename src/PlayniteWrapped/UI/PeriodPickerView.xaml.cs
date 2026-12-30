using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    public partial class PeriodPickerView : UserControl
    {
        private static readonly PeriodKind[] Kinds = { PeriodKind.Week, PeriodKind.Month, PeriodKind.Year };

        // Back-left, back-right, then the period's top game in front.
        private static readonly double[] FanAngle = { -9, 8, -2 };
        private static readonly double[] FanX = { -175, 175, 0 };
        private static readonly double[] FanY = { 34, 20, 0 };

        public event Action<WrappedReport> Launch;
        public event Action QuizRequested;

        private readonly LibrarySnapshot snap;
        private readonly WrappedSettings settings;
        private readonly CalcOptions opts;
        private readonly DayOfWeek firstDay;
        private readonly Action<GameInfo, bool> setBackdrop; // the flag: may the music follow the game
        private readonly Dictionary<PeriodKind, IReadOnlyList<Period>> available = new Dictionary<PeriodKind, IReadOnlyList<Period>>();
        private readonly Dictionary<Period, WrappedReport> reports = new Dictionary<Period, WrappedReport>();
        private readonly Dictionary<PeriodKind, Button> tabs = new Dictionary<PeriodKind, Button>();
        private IReadOnlyList<Period> page = new Period[0];
        private PeriodKind kind = PeriodKind.Year;
        private int index; // 0 = newest period of the kind

        public PeriodPickerView(LibrarySnapshot snap, WrappedSettings settings, CalcOptions opts, DayOfWeek firstDay, Action<GameInfo, bool> setBackdrop, Period? initial = null)
        {
            InitializeComponent();
            this.snap = snap;
            this.settings = settings;
            this.opts = opts;
            this.firstDay = firstDay;
            this.setBackdrop = setBackdrop;
            foreach (var k in Kinds)
            {
                available[k] = PeriodAvailability.Available(k, snap.Sessions, snap.Achievements, firstDay, opts.NowLocal);
                var tab = new Button { Content = Loc.Get("LOCWrapped_Kind_" + k), Margin = new Thickness(0, 0, 12, 0) };
                tab.SetResourceReference(StyleProperty, "Pill");
                var captured = k;
                tab.Click += (_, __) => SelectKind(captured);
                tabs[k] = tab;
                Tabs.Children.Add(tab);
            }
            Logo.Content = WrappedPlugin.CreateLogoIcon();
            HelpLogo.Source = Images.Load(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(GetType().Assembly.Location), "icon.png"), 128);
            LaunchButton.Content = Loc.Get("LOCWrapped_Picker_Launch");
            QuizButton.Content = Loc.Get("LOCWrapped_Picker_Quiz");
            // Most questions pick among four games: a game's own Wrapped, or a history that short, gets no quiz.
            QuizButton.Visibility = available[PeriodKind.Year].Count > 0 && snap.Sessions.Select(x => x.GameId).Distinct().Skip(3).Any() ? Visibility.Visible : Visibility.Collapsed;
            MoreButton.Content = Loc.Get("LOCWrapped_Picker_More");
            HelpButton.ToolTip = Loc.Get("LOCWrapped_Help_Title");
            TrophiesButton.ToolTip = Loc.Get("LOCWrapped_Trophies_Title");
            TrophiesButton.Content = AwardIcons.Line(AwardIcons.Parse(AwardIcons.Trophy), 1.8, 17);
            if (!settings.HelpSeen)
            {
                // First launch: point at the help until it has been opened once.
                HelpHint.Text = Loc.Get("LOCWrapped_Help_Hint");
                HelpHint.Visibility = Visibility.Visible;
                Pulse(HelpButton);
            }
            SettingsButton.ToolTip = Loc.Get("LOCWrapped_Settings_Open");
            if (!settings.SettingsSeen)
            {
                // First launch too: Wrapped's settings are a click away, not only in Playnite's add-ons menu.
                SettingsHint.Text = Loc.Get("LOCWrapped_Settings_Hint");
                SettingsHint.Visibility = Visibility.Visible;
                Pulse(SettingsButton);
            }
            Keys.Text = Loc.Get("LOCWrapped_Picker_Keys");
            PadHints.Swap(Keys, PadHints.Build(34, PadHints.DPad, "LOCWrapped_Pad_Move", PadHints.A, "LOCWrapped_Pad_Select", PadHints.B, "LOCWrapped_Pad_Close"));
            Hint.Text = snap.HasAchievements ? "" : Loc.Get("LOCWrapped_AchievementsHint");
            Hint.Visibility = snap.HasAchievements ? Visibility.Collapsed : Visibility.Visible;
            if (initial.HasValue && available[initial.Value.Kind].Contains(initial.Value))
            {
                kind = initial.Value.Kind;
                index = available[kind].ToList().IndexOf(initial.Value);
            }
            Loaded += (_, __) => Refresh(true);
        }

        private Period? Selected => available[kind].Count == 0 ? (Period?)null : available[kind][index];

        private readonly Dictionary<Period, TimeSpan> totals = new Dictionary<Period, TimeSpan>();

        private TimeSpan Total(Period p)
        {
            if (!totals.TryGetValue(p, out var t)) totals[p] = t = WrappedCalculator.TotalTime(p, snap.Sessions, snap.Library, opts);
            return t;
        }

        private WrappedReport Report(Period p)
        {
            if (!reports.TryGetValue(p, out var r))
                reports[p] = r = WrappedCalculator.Calculate(p, snap.Sessions, snap.Achievements, snap.Library, opts, snap.Screenshots);
            return r;
        }

        public void SelectKind(PeriodKind k)
        {
            if (k == kind) return;
            // Keep the moment: March 2026 → 2026 → the newest week of March that has data.
            var prev = Selected;
            kind = k;
            var list = available[kind];
            index = 0;
            if (prev.HasValue)
            {
                var overlap = Enumerable.Range(0, list.Count).Where(i => list[i].Start < prev.Value.End && list[i].End > prev.Value.Start).DefaultIfEmpty(-1).First();
                var older = Enumerable.Range(0, list.Count).Where(i => list[i].Start < prev.Value.Start).DefaultIfEmpty(-1).First();
                index = overlap >= 0 ? overlap : older >= 0 ? older : 0;
            }
            Refresh(true);
        }

        private void Select(Period p)
        {
            var i = available[kind].ToList().IndexOf(p);
            if (i < 0 || i == index) return;
            index = i;
            Refresh(true);
        }

        /// <summary>Re-applies the backdrop when the story closes and the picker comes back.</summary>
        public void Refresh(bool animate)
        {
            foreach (var kv in tabs)
            {
                var on = kv.Key == kind;
                kv.Value.Background = on ? (Brush)FindResource("Paper") : new SolidColorBrush(Color.FromArgb(0x1F, 255, 255, 255));
                kv.Value.Foreground = on ? (Brush)FindResource("Ink") : (Brush)FindResource("Paper");
                kv.Value.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
            }

            var p = Selected;
            LaunchButton.Visibility = p.HasValue ? Visibility.Visible : Visibility.Collapsed;
            Fan.Children.Clear();
            BuildTiles(p);

            if (!p.HasValue)
            {
                KindLine.Text = Format.ByKind("LOCWrapped_Intro_Title", kind);
                PeriodText.Text = "";
                Preview.Text = Loc.Get("LOCWrapped_Picker_Empty");
                return;
            }

            var r = Report(p.Value);
            KindLine.Text = Format.ByKind("LOCWrapped_Intro_Title", kind);
            PeriodText.Text = Format.PeriodLabel(p.Value);
            var hours = Format.HoursShort(r.TotalTime);
            var games = Format.Count("LOCWrapped_Games", r.DistinctGames);
            Preview.Text = !Shows(p.Value, settings.SpoilStats) ? Loc.Get("LOCWrapped_Picker_PreviewHidden")
                : r.TotalTime == TimeSpan.Zero
                ? Loc.Format("LOCWrapped_Picker_PreviewUnlocksOnly", Format.Count("LOCWrapped_Unlocks", r.UnlockCount))
                : r.UnlockCount > 0
                ? Loc.Format("LOCWrapped_Picker_PreviewUnlocks", hours, games, Format.Count("LOCWrapped_Unlocks", r.UnlockCount))
                : Loc.Format("LOCWrapped_Picker_Preview", hours, games);

            var played = r.PlayedGames.Select(snap.Library.Find).Where(g => g != null).ToList();
            var covers = played.Where(g => ArtCache.Cover(g) != null).Take(3).ToList();
            var seen = Shows(p.Value, settings.SpoilCovers);
            if (seen) setBackdrop(covers.FirstOrDefault() ?? played.FirstOrDefault(), true);
            else
            {
                // Not watched yet: the podium stays hidden, the backdrop is any game of the period but the top 3, and the default music plays.
                var pool = played.Count > 3 ? played.Skip(3).ToList() : played;
                if (pool.Count > 0) setBackdrop(pool[new Random(p.Value.Start.GetHashCode()).Next(pool.Count)], false);
            }
            BuildFan(covers, hidden: !seen);

            if (!animate) return;
            Anim.FadeUp(PeriodBox, 0, 24, 520);
            var step = 0;
            foreach (UIElement card in Fan.Children) Anim.Reveal(card, 60 * step++, 0.92, 700);
        }

        private void BuildTiles(Period? selected)
        {
            Tiles.Children.Clear();
            var list = available[kind];
            if (!selected.HasValue) { page = new Period[0]; PagePrev.Visibility = PageNext.Visibility = Visibility.Hidden; PageLabel.Text = ""; return; }

            var oldest = list.Count == 0 ? selected.Value.Start.Year : list.Last().Start.Year;
            page = PickerPages.Page(selected.Value, oldest, firstDay, opts.NowLocal.Year);
            var c = Loc.Culture;
            // Years page only when the history spans more than one page of years.
            var paged = kind != PeriodKind.Year || list.Any(x => x.Start < page[0].Start || x.Start >= page[page.Count - 1].End);
            PageLabel.Text = kind == PeriodKind.Year
                ? (paged ? page[0].Start.Year.ToString(c) + " – " + page[page.Count - 1].Start.Year.ToString(c) : Loc.Get("LOCWrapped_Picker_Years"))
                : kind == PeriodKind.Month ? selected.Value.Start.Year.ToString(c)
                : c.TextInfo.ToTitleCase(PickerPages.Month(selected.Value).ToString("MMMM yyyy", c));
            PagePrev.Visibility = PageNext.Visibility = paged ? Visibility.Visible : Visibility.Collapsed;
            PagePrev.IsEnabled = list.Any(x => x.Start < page[0].Start);
            PageNext.IsEnabled = list.Any(x => x.Start >= page[page.Count - 1].End);

            var has = new HashSet<Period>(list);
            var max = page.Where(x => has.Contains(x) && Shows(x, settings.SpoilStats)).Select(x => Total(x).TotalHours).DefaultIfEmpty(0).Max();
            Tiles.Columns = Math.Min(6, Math.Max(1, page.Count));
            var paper = ((SolidColorBrush)FindResource("Paper")).Color;
            var ink = (Brush)FindResource("Ink");
            foreach (var t in page)
            {
                var data = has.Contains(t);
                var on = t.Equals(selected.Value);
                var label = kind == PeriodKind.Year ? t.Start.Year.ToString(c)
                    : kind == PeriodKind.Month ? c.TextInfo.ToTitleCase(t.Start.ToString("MMM", c))
                    : t.Start.ToString("d MMM", c);
                var shown = Shows(t, settings.SpoilStats);
                var hours = !data ? "–" : shown ? Format.HoursShort(Total(t)) : "?";
                // A hidden period gets a middle tint: its heat would give its hours away.
                var intensity = !data ? 0 : !shown ? 0.4 : max > 0 ? Total(t).TotalHours / max : 0;

                var head = new TextBlock { Text = label, FontSize = 24, FontWeight = FontWeights.SemiBold };
                var sub = new TextBlock { Text = hours, FontSize = 18, Opacity = 0.8, Margin = new Thickness(0, 2, 0, 0) };
                head.SetResourceReference(TextBlock.FontFamilyProperty, "TextFont");
                sub.SetResourceReference(TextBlock.FontFamilyProperty, "TextFont");
                var tile = new Button
                {
                    Content = new StackPanel { Children = { head, sub } },
                    Width = kind == PeriodKind.Week ? 156 : 150, Height = 84, Margin = new Thickness(6), Padding = new Thickness(18, 10, 18, 10),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    IsEnabled = data,
                    // Heat tint: brighter tiles are periods you played more.
                    Background = on ? (Brush)FindResource("Paper")
                        : new SolidColorBrush(data ? Color.FromArgb((byte)(0x18 + 0x70 * intensity), paper.R, paper.G, paper.B) : Color.FromArgb(0x0C, 255, 255, 255)),
                    Foreground = on ? ink : (Brush)FindResource("Paper"),
                    ToolTip = Format.PeriodLabel(t) + (data ? "" : "\n" + Loc.Get("LOCWrapped_Picker_NoData")),
                };
                tile.SetResourceReference(StyleProperty, "Tile");
                ToolTipService.SetShowOnDisabled(tile, true);
                var captured = t;
                tile.Click += (_, __) => Select(captured);
                Tiles.Children.Add(tile);
            }
        }

        private bool Shows(Period p, bool spoil) => spoil || settings.SeenPeriods.Contains(p.ToString());

        /// <summary>Fan slots drawn back to front: 0 and 1 are behind, 2 (the period's top game) is in front.</summary>
        public static int[] FanSlots(int covers) =>
            covers <= 0 ? new int[0] : covers == 1 ? new[] { 2 } : covers == 2 ? new[] { 1, 2 } : new[] { 0, 1, 2 };

        private void BuildFan(IReadOnlyList<GameInfo> covers, bool hidden)
        {
            var slots = FanSlots(covers.Count);
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                var game = covers[slots.Length - 1 - i];
                var front = slot == 2;
                var card = new Border
                {
                    Width = 380, Height = 532, CornerRadius = new CornerRadius(16),
                    Background = hidden ? new SolidColorBrush(Color.FromArgb(front ? (byte)0x40 : (byte)0x26, 255, 255, 255)) : (Brush)new ImageBrush(ArtCache.Cover(game)) { Stretch = Stretch.UniformToFill },
                    BorderBrush = hidden ? new SolidColorBrush(Color.FromArgb(0x55, 255, 255, 255)) : null,
                    BorderThickness = new Thickness(hidden ? 2 : 0),
                    Child = hidden ? Mystery() : null,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    Opacity = front ? 1 : 0.88,
                    Effect = front && Perf.Shadows ? new DropShadowEffect { BlurRadius = 60, ShadowDepth = 18, Opacity = 0.55, Direction = 270 } : null
                };
                var tg = new TransformGroup();
                tg.Children.Add(new RotateTransform(FanAngle[slot]));
                tg.Children.Add(new TranslateTransform(FanX[slot], FanY[slot]));
                // Wrapped in a panel: Anim.Reveal owns the element's RenderTransform, the fan pose stays on the card.
                card.RenderTransform = tg;
                var holder = Perf.Still(new Grid());
                holder.Children.Add(card);
                Fan.Children.Add(holder);
            }
        }

        private static TextBlock Mystery()
        {
            var t = new TextBlock { Text = "?", FontSize = 220, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0.85 };
            t.SetResourceReference(TextBlock.FontFamilyProperty, "DisplayFont");
            t.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
            return t;
        }

        private void More_Click(object sender, RoutedEventArgs e) => ToggleGrid(GridBox.Visibility != Visibility.Visible);

        private void ToggleGrid(bool open)
        {
            GridBox.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            MoreButton.Content = Loc.Get(open ? "LOCWrapped_Picker_Less" : "LOCWrapped_Picker_More");
            if (open) Anim.FadeUp(GridBox, 0, 20, 450);
        }

        public bool HelpOpen => HelpLayer.Visibility == Visibility.Visible;

        private void Help_Click(object sender, RoutedEventArgs e) => ShowHelp();

        private static void Pulse(Button b) => b.Restart(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(1, 0.5, TimeSpan.FromMilliseconds(800))
            { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, EasingFunction = Anim.Soft });

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            if (!settings.SettingsSeen)
            {
                settings.SettingsSeen = true;
                settings.Plugin?.SavePluginSettings(settings);
                SettingsHint.Visibility = Visibility.Collapsed;
                SettingsButton.Restart(OpacityProperty, Anim.To(SettingsButton.Opacity, 1, 200, 0, Anim.Soft));
            }
            WrappedPlugin.OpenSettings(); // returns once closed
            Perf.Apply(settings);
            Refresh(false);
        }

        private void ShowHelp()
        {
            if (!settings.HelpSeen)
            {
                settings.HelpSeen = true;
                settings.Plugin?.SavePluginSettings(settings);
                HelpHint.Visibility = Visibility.Collapsed;
                HelpButton.Restart(OpacityProperty, Anim.To(HelpButton.Opacity, 1, 200, 0, Anim.Soft));
            }
            HelpBody.Children.Clear();
            HelpBody.Children.Add(Line(Loc.Get("LOCWrapped_Help_Title"), "Headline", 54));
            var lead = Line(Loc.Get("LOCWrapped_Help_Lead"), "Lead", 26);
            lead.Margin = new Thickness(0, 12, 0, 20);
            HelpBody.Children.Add(lead);
            AddExtension("GameActivity", "LOCWrapped_Help_GameActivity", "playnite-gameactivity-plugin");
            AddExtension("PlayniteAchievements / SuccessStory", "LOCWrapped_Help_Achievements", "PlayniteAchievements", "playnite-successstory-plugin");
            AddExtension("ScreenshotsVisualizer", "LOCWrapped_Help_Screenshots", "playnite-screenshotsvisualizer-plugin");
            AddExtension("Extra Metadata Loader", "LOCWrapped_Help_Trailers", "ExtraMetadataLoader_705fdbca-e1fc-4004-b839-1d040b8b4429");
            AddExtension("UniPlaySong", "LOCWrapped_Help_UniPlaySong", Audio.UniPlaySongAddon);
            if (Audio.UniPlaySongCanDownload() == false) AddSetupNote();

            var foot = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 28, 0, 0) };
            var author = Line(Loc.Get("LOCWrapped_Help_Author"), "Lead", 26);
            author.VerticalAlignment = VerticalAlignment.Center;
            foot.Children.Add(author);
            var github = new Button { Content = "GitHub", Margin = new Thickness(24, 0, 0, 0), FontSize = 24, Padding = new Thickness(28, 12, 28, 12), ToolTip = WrappedPlugin.GitHubUrl };
            github.SetResourceReference(StyleProperty, "Pill");
            github.Click += (_, __) => System.Diagnostics.Process.Start(WrappedPlugin.GitHubUrl);
            if (!string.IsNullOrEmpty(WrappedPlugin.GitHubUrl)) foot.Children.Add(github);
            foot.Children.Add(CloseButton());
            HelpBody.Children.Add(foot);
            OpenLayer();
        }

        private Button CloseButton()
        {
            var close = new Button { Content = Loc.Get("LOCWrapped_Close"), Margin = new Thickness(16, 0, 0, 0), FontSize = 24, Padding = new Thickness(28, 12, 28, 12) };
            close.SetResourceReference(StyleProperty, "Pill");
            close.SetResourceReference(BackgroundProperty, "Paper");
            close.SetResourceReference(ForegroundProperty, "Ink");
            close.Click += (_, __) => CloseHelp();
            return close;
        }

        private void OpenLayer()
        {
            HelpLayer.Visibility = Visibility.Visible;
            HelpLayer.Restart(OpacityProperty, Anim.To(0, 1, 250, 0, Anim.Soft));
            Anim.FadeUp(HelpCard, 0, 24, 450);
        }

        private void Trophies_Click(object sender, RoutedEventArgs e) => ShowTrophies();

        /// <summary>Every trophy with its rule; those won in the selected period stand out.</summary>
        private void ShowTrophies()
        {
            var won = Selected.HasValue ? Report(Selected.Value).Awards : new AwardId[0];
            HelpBody.Children.Clear();
            HelpBody.Children.Add(Line(Loc.Get("LOCWrapped_Trophies_Title"), "Headline", 54));
            var lead = Line(Loc.Get("LOCWrapped_Trophies_Lead"), "Lead", 24);
            lead.Margin = new Thickness(0, 12, 0, 26);
            HelpBody.Children.Add(lead);
            var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
            var accent = Color.FromRgb(0x8B, 0x6C, 0xF2);
            foreach (AwardId id in Enum.GetValues(typeof(AwardId)))
            {
                var has = won.Contains(id);
                var text = new StackPanel { Margin = new Thickness(18, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                var name = Line(Loc.Get("LOCWrapped_Award_" + id) + (has ? "  ·  " + Loc.Get("LOCWrapped_Trophies_Won") : ""), "Lead", 24);
                name.FontWeight = FontWeights.SemiBold;
                name.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                text.Children.Add(name);
                text.Children.Add(Line(Rule(id), "Lead", 19));
                var row = new DockPanel { Margin = new Thickness(0, 0, 24, 18), Opacity = has || won.Count == 0 ? 1 : 0.55 };
                row.Children.Add(AwardIcons.Medal(id, 64, accent));
                row.Children.Add(text);
                grid.Children.Add(row);
            }
            // Past what the card can hold, the list scrolls; the title and the close button stay put.
            var list = new ScrollViewer { Content = grid, MaxHeight = 600, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, PanningMode = PanningMode.VerticalOnly };
            list.PreviewMouseWheel += (o, e) => { list.ScrollToVerticalOffset(list.VerticalOffset - e.Delta); e.Handled = true; }; // the default moves 48 px per event, whatever the wheel's speed
            HelpBody.Children.Add(list);
            var foot = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            var close = CloseButton();
            close.Margin = new Thickness(0);
            foot.Children.Add(close);
            HelpBody.Children.Add(foot);
            OpenLayer();
        }

        // Three rules depend on the period's length: the list spells them out in full.
        internal static string Rule(AwardId id) =>
            id == AwardId.Explorer ? Loc.Format("LOCWrapped_Trophies_Explorer", Awards.ExplorerGames(PeriodKind.Week), Awards.ExplorerGames(PeriodKind.Month), Awards.ExplorerGames(PeriodKind.Year))
            : id == AwardId.Regular ? Loc.Format("LOCWrapped_Trophies_Regular", Awards.RegularStreak(PeriodKind.Week), Awards.RegularStreak(PeriodKind.Month))
            : id == AwardId.Photographer ? Loc.Format("LOCWrapped_Trophies_Photographer", Awards.PhotographerShots(PeriodKind.Week), Awards.PhotographerShots(PeriodKind.Month), Awards.PhotographerShots(PeriodKind.Year))
            : Loc.Get("LOCWrapped_Award_" + id + "_Desc");

        /// <summary>One extension: installed or not, with a button that opens Playnite's own install page when missing.</summary>
        /// <param name="addonIds">The extension's addon ids; the first is the one offered for install.</param>
        private void AddExtension(string name, string roleKey, params string[] addonIds)
        {
            var addons = settings.Plugin?.PlayniteApi.Addons;
            bool? installed = addons == null ? (bool?)null : addonIds.Any(id => addons.Addons.Contains(id) && !addons.DisabledAddons.Contains(id));
            var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            var title = Line(name, "Lead", 30);
            title.FontWeight = FontWeights.SemiBold;
            title.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
            head.Children.Add(title);
            if (installed.HasValue)
            {
                var chip = new Border
                {
                    CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 4, 14, 4), Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                    Background = new SolidColorBrush(installed.Value ? Color.FromArgb(0x40, 0x7C, 0xF2, 0xB0) : Color.FromArgb(0x26, 255, 255, 255)),
                    Child = Line(Loc.Get(installed.Value ? "LOCWrapped_Help_Installed" : "LOCWrapped_Help_Missing"), "Small", 18),
                };
                head.Children.Add(chip);
                if (!installed.Value)
                {
                    var install = new Button { Content = Loc.Get("LOCWrapped_Help_Install"), Margin = new Thickness(14, 0, 0, 0), FontSize = 18, Padding = new Thickness(18, 6, 18, 6), VerticalAlignment = VerticalAlignment.Center };
                    install.SetResourceReference(StyleProperty, "Pill");
                    install.Click += (_, e) =>
                    {
                        e.Handled = true;
                        try { System.Diagnostics.Process.Start("playnite://playnite/installaddon/" + addonIds[0]); }
                        catch (Exception ex) { Playnite.SDK.LogManager.GetLogger().Warn(ex, "Wrapped: could not open the add-on page"); }
                    };
                    head.Children.Add(install);
                }
            }
            HelpBody.Children.Add(head);
            var role = Line(Loc.Get(roleKey), "Lead", 24);
            role.Margin = new Thickness(0, 2, 0, 0);
            HelpBody.Children.Add(role);
        }

        /// <summary>UniPlaySong without yt-dlp and FFmpeg cannot fetch any game's music: say so, with a way to its settings.</summary>
        private void AddSetupNote()
        {
            var row = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            var open = new Button { Content = Loc.Get("LOCWrapped_Help_UniPlaySongOpen"), FontSize = 18, Padding = new Thickness(18, 6, 18, 6), Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            open.SetResourceReference(StyleProperty, "Pill");
            open.Click += (_, e) => { e.Handled = true; CloseHelp(); Audio.OpenUniPlaySongSettings(); };
            DockPanel.SetDock(open, Dock.Right);
            row.Children.Add(open);
            var note = Line(Loc.Get("LOCWrapped_Help_UniPlaySongSetup"), "Lead", 22);
            note.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xC8, 0x6B));
            row.Children.Add(note);
            HelpBody.Children.Add(row);
        }

        private static TextBlock Line(string text, string style, double size)
        {
            var t = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap };
            t.SetResourceReference(StyleProperty, style);
            return t;
        }

        public void CloseHelp() => HelpLayer.Visibility = Visibility.Collapsed;

        private void HelpLayer_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == HelpLayer) CloseHelp(); // a click outside the card
        }

        private void JumpPage(int direction)
        {
            var list = available[kind];
            if (page.Count == 0) return;
            // Newest period of the previous page, or oldest of the next one (the list is newest first).
            var target = direction < 0
                ? list.Where(x => x.Start < page[0].Start).Cast<Period?>().FirstOrDefault()
                : list.Where(x => x.Start >= page[page.Count - 1].End).Cast<Period?>().LastOrDefault();
            if (target.HasValue) Select(target.Value);
        }

        public bool HandleKey(Key key)
        {
            if (HelpOpen) { if (key == Key.Enter || key == Key.Space) CloseHelp(); return true; }
            switch (key)
            {
                case Key.PageUp: JumpPage(-1); return true;
                case Key.PageDown: JumpPage(1); return true;
                case Key.Tab:
                    var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
                    SelectKind(Kinds[(Array.IndexOf(Kinds, kind) + (shift ? 2 : 1)) % 3]);
                    return true;
                case Key.Q: Quiz_Click(this, null); return true;
                case Key.G: ToggleGrid(GridBox.Visibility != Visibility.Visible); return true;
                case Key.H: ShowHelp(); return true;
                case Key.T: ShowTrophies(); return true;
                case Key.Enter: case Key.Space: Launch_Click(this, null); return true;
                default: return false;
            }
        }

        private void Launch_Click(object sender, RoutedEventArgs e)
        {
            var p = Selected;
            if (p.HasValue) Launch?.Invoke(Report(p.Value));
        }

        private void Quiz_Click(object sender, RoutedEventArgs e) { if (QuizButton.Visibility == Visibility.Visible) QuizRequested?.Invoke(); }
        private void PagePrev_Click(object sender, RoutedEventArgs e) => JumpPage(-1);
        private void PageNext_Click(object sender, RoutedEventArgs e) => JumpPage(1);
    }
}
