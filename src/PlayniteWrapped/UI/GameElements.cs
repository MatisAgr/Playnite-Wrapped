using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using Playnite.SDK.Controls;
using Playnite.SDK.Models;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    /// <summary>What themes can bind to: {PluginSettings Plugin=Wrapped, Path=HasData}. Follows the selected game.</summary>
    public sealed class ThemeData : INotifyPropertyChanged
    {
        private bool hasData;
        private string totalTime = "", firstPlayed = "", lastPlayed = "", longestSession = "", averageSession = "";
        private int sessions, unlocked, daysPlayed, longestStreak, achievementTotal;
        private double totalHours;
        private Guid game;

        public ThemeData()
        {
            OpenWrapped = new Playnite.SDK.RelayCommand(() => WrappedPlugin.Instance?.OpenGameWrapped(new[] { game }), () => hasData && game != Guid.Empty);
        }

        public bool HasData { get => hasData; set => Set(ref hasData, value, nameof(HasData)); }
        public string TotalTime { get => totalTime; set => Set(ref totalTime, value, nameof(TotalTime)); }
        public double TotalHours { get => totalHours; set => Set(ref totalHours, value, nameof(TotalHours)); }
        public int Sessions { get => sessions; set => Set(ref sessions, value, nameof(Sessions)); }
        public int DaysPlayed { get => daysPlayed; set => Set(ref daysPlayed, value, nameof(DaysPlayed)); }
        public string FirstPlayed { get => firstPlayed; set => Set(ref firstPlayed, value, nameof(FirstPlayed)); }
        public string LastPlayed { get => lastPlayed; set => Set(ref lastPlayed, value, nameof(LastPlayed)); }
        public string LongestSession { get => longestSession; set => Set(ref longestSession, value, nameof(LongestSession)); }
        public string AverageSession { get => averageSession; set => Set(ref averageSession, value, nameof(AverageSession)); }
        public int LongestStreak { get => longestStreak; set => Set(ref longestStreak, value, nameof(LongestStreak)); }
        public int Unlocked { get => unlocked; set => Set(ref unlocked, value, nameof(Unlocked)); }
        /// <summary>The game's achievement count; 0 when no source knows it.</summary>
        public int AchievementTotal { get => achievementTotal; set => Set(ref achievementTotal, value, nameof(AchievementTotal)); }
        /// <summary>Opens the selected game's Wrapped, for a theme's own button.</summary>
        public System.Windows.Input.ICommand OpenWrapped { get; }

        public event PropertyChangedEventHandler PropertyChanged;

        private void Set<T>(ref T field, T value, string name)
        {
            if (Equals(field, value)) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public void Show(Guid id, GameStats g)
        {
            game = id;
            var played = g != null && g.Sessions > 0;
            HasData = g != null && g.HasData;
            TotalTime = played ? Format.HoursShort(g.Total) : "";
            TotalHours = played ? Math.Round(g.Total.TotalHours, 1) : 0;
            Sessions = g?.Sessions ?? 0;
            DaysPlayed = g?.DaysPlayed ?? 0;
            FirstPlayed = played ? Format.Date(g.First) : "";
            LastPlayed = played ? Format.Date(g.Last) : "";
            LongestSession = played ? Format.Duration(g.LongestDuration) : "";
            AverageSession = played ? Format.Duration(g.Average) : "";
            LongestStreak = g?.LongestStreak ?? 0;
            Unlocked = g?.Unlocked ?? 0;
            AchievementTotal = g?.AchievementTotal ?? 0;
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>Base of the theme elements: loads the selected game's stats off the UI thread, hides itself without data.</summary>
    public abstract class GameElement : PluginUserControl
    {
        private Guid shown;

        protected GameElement() { Visibility = Visibility.Collapsed; }

        public override void GameContextChanged(Game oldContext, Game newContext)
        {
            var id = newContext?.Id ?? Guid.Empty;
            shown = id;
            if (id == Guid.Empty || WrappedPlugin.Instance == null) { Visibility = Visibility.Collapsed; return; }
            WrappedPlugin.Instance.History().ContinueWith(t =>
            {
                var ok = t.Status == TaskStatus.RanToCompletion;
                // Shown when the game has any history; the stats themselves cover the period the settings pick.
                var any = ok && GameStats.For(id, t.Result.Sessions, t.Result.Achievements).HasData;
                var scope = ok ? GameStats.Scope(WrappedPlugin.Instance.Settings.GameScope, id, t.Result.Sessions, DateTime.Now, WrappedWindow.FirstDayOfWeek, t.Result.Achievements.Unlocks) : default(Period);
                var stats = any ? GameStats.For(id, t.Result.Sessions, t.Result.Achievements, scope) : null;
                var info = ok ? t.Result.Library.Find(id) : null;
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (shown != id) return; // the selection moved on meanwhile
                    Visibility = any ? Visibility.Visible : Visibility.Collapsed;
                    if (any) Show(stats, info, scope);
                }));
            });
        }

        protected abstract void Show(GameStats g, GameInfo game, Period scope);

        protected void OpenStory() { if (GameContext != null) WrappedPlugin.Instance.OpenGameWrapped(new[] { GameContext.Id }); }

        protected static TextBlock Text(string text, string sizeKey, string brushKey, bool bold = false)
        {
            var t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };
            t.SetResourceReference(StyleProperty, "BaseTextBlockStyle");
            t.SetResourceReference(TextBlock.FontSizeProperty, sizeKey);
            t.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
            return t;
        }
    }

    /// <summary>Wrapped_PluginButton: opens the game's own Wrapped. Takes the theme's button style.</summary>
    public sealed class GameButton : GameElement
    {
        public GameButton()
        {
            var icon = WrappedPlugin.CreateLogoIcon();
            icon.Width = icon.Height = 20;
            var button = new Button { Content = icon, ToolTip = Loc.Get("LOCWrapped_Game_ButtonTip") };
            button.Click += (_, __) => OpenStory();
            // Square, like the other plugins' buttons: the theme sets the height, the width follows.
            button.SetBinding(MinWidthProperty, new System.Windows.Data.Binding(nameof(ActualHeight)) { RelativeSource = System.Windows.Data.RelativeSource.Self });
            Content = button;
        }

        protected override void Show(GameStats g, GameInfo game, Period scope) { }
    }

    /// <summary>Wrapped_PluginPanel: the game's stats as a Wrapped card, in its own colours so it reads the same in every theme.</summary>
    public sealed class GamePanel : GameElement
    {
        private static readonly Color Ink = Color.FromRgb(0x14, 0x0F, 0x2E), Paper = Color.FromRgb(0xF7, 0xF4, 0xFF), Muted = Color.FromRgb(0xC2, 0xBB, 0xE4);
        private static readonly FontFamily Display = new FontFamily("Bahnschrift"), Body = new FontFamily("Segoe UI Variable Text, Segoe UI"), Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        private const double Gap = 10, Section = 26;

        protected override void Show(GameStats g, GameInfo game, Period scope)
        {
            var c = Loc.Culture;
            var accent = ArtCache.Accent(game);
            var soft = ArtCache.Mix(accent, Paper, 0.4);
            var root = new StackPanel();

            // Header: whose story, and over which period (the settings pick it).
            var head = new DockPanel { LastChildFill = true };
            var chip = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x24, 255, 255, 255)), CornerRadius = new CornerRadius(11), Padding = new Thickness(11, 4, 11, 5),
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0, 0, 0), Child = Label(Format.PeriodLabel(scope), 12, Paper),
            };
            DockPanel.SetDock(chip, Dock.Right);
            head.Children.Add(chip);
            var who = new StackPanel { Orientation = Orientation.Horizontal };
            var logo = Logo(soft, 16);
            logo.Margin = new Thickness(0, 1, 8, 0);
            who.Children.Add(logo);
            who.Children.Add(Label(game == null ? "" : Loc.Format("LOCWrapped_Game_Story", game.Name), 14, Muted));
            head.Children.Add(who);
            root.Children.Add(head);

            TextBlock hero = null;
            UniformGrid cards = null, dates = null;
            if (g.Sessions > 0)
            {
                // A giant number with its unit beside it, as on the story's total time slide.
                var hours = g.Total.TotalHours >= 1;
                var heroLine = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
                hero = Big(hours ? string.Format(c, Format.HoursFormat(g.Total), Format.Hours(g.Total)) : Format.Duration(g.Total), 96, FontWeights.Bold, FontStretches.Condensed);
                heroLine.Children.Add(hero);
                if (hours) heroLine.Children.Add(new TextBlock
                {
                    Text = Loc.Get("LOCWrapped_TotalTime_Unit"), FontFamily = Display, FontWeight = FontWeights.SemiBold, FontStretch = FontStretches.SemiCondensed,
                    FontSize = 30, Foreground = new SolidColorBrush(Paper), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 0, 14),
                });
                root.Children.Add(heroLine);
                var spread = Label(Loc.Format("LOCWrapped_Game_Spread", Format.Count("LOCWrapped_Sessions", g.Sessions), Format.Count("LOCWrapped_Days", g.DaysPlayed)), 15, Paper);
                spread.Margin = new Thickness(0, 6, 0, 0);
                root.Children.Add(spread);

                cards = new UniformGrid { Columns = 3, Margin = new Thickness(-Gap / 2, Section - Gap / 2, -Gap / 2, 0) };
                cards.Children.Add(Card("\uE823", "LOCWrapped_Game_Longest", Format.Duration(g.LongestDuration), Format.Date(g.LongestStart), soft));
                cards.Children.Add(Card("\uE787", "LOCWrapped_Game_BestMonth", c.TextInfo.ToTitleCase(g.BestMonth.ToString("MMM yyyy", c)), Format.HoursShort(g.BestMonthTime), soft));
                cards.Children.Add(Card("\uE945", "LOCWrapped_Game_Streak", Format.Count("LOCWrapped_Days", g.LongestStreak), null, soft));
                cards.Children.Add(Card("\uE916", "LOCWrapped_Game_Average", Format.Duration(g.Average), null, soft));
                cards.Children.Add(Card("\uE8BF", "LOCWrapped_Game_Day", c.TextInfo.ToTitleCase(c.DateTimeFormat.GetDayName(g.FavoriteDay)), null, soft));
                cards.Children.Add(Card("\uE708", "LOCWrapped_Game_Hour", DateTime.Today.AddHours(g.PeakHour).ToString("t", c), null, soft));
                root.Children.Add(cards);
                // First and last session: their own row of two, so the six cards above stay a full grid.
                dates = new UniformGrid { Columns = 2, Margin = new Thickness(-Gap / 2, 0, -Gap / 2, 0) };
                dates.Children.Add(Card("\uE768", "LOCWrapped_Game_First", Format.Date(g.First), null, soft, small: true));
                dates.Children.Add(Card("\uE81C", "LOCWrapped_Game_Last", Format.Date(g.Last), null, soft, small: true));
                root.Children.Add(dates);

                if (g.Months.Count > 1) root.Children.Add(MonthBars(g, soft));
            }
            else
            {
                var none = Label(Loc.Format("LOCWrapped_Game_Empty", Format.PeriodLabel(scope)), 16, Paper);
                none.Margin = new Thickness(0, 18, 0, 0);
                root.Children.Add(none);
            }

            if (g.Unlocked > 0) root.Children.Add(Achievements(g, soft));

            if (g.HasData)
            {
                var open = new Button
                {
                    Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { Logo(Ink, 18), new TextBlock { Text = Loc.Get("LOCWrapped_Game_Open"), FontFamily = Body, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center } } },
                    Foreground = new SolidColorBrush(Ink), Background = new SolidColorBrush(Paper), Cursor = System.Windows.Input.Cursors.Hand,
                    HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, Section, 0, 0), Template = PillTemplate(),
                };
                open.Click += (_, __) => OpenStory();
                root.Children.Add(open);
            }

            // A dark card tinted by the game's own colour, like the story's backdrops.
            var card = new Border
            {
                CornerRadius = new CornerRadius(18), Padding = new Thickness(26, 22, 26, 26), Child = root,
                Background = new LinearGradientBrush(ArtCache.Mix(accent, Ink, 0.55), Ink, 55),
            };
            // Responsive: the theme decides the width; the hero and the card columns follow it.
            card.SizeChanged += (_, e) =>
            {
                var w = e.NewSize.Width - 52;
                if (hero != null) hero.FontSize = Math.Max(60, Math.Min(112, w * 0.22));
                if (hero != null) hero.LineHeight = hero.FontSize * 0.92;
                if (cards != null) cards.Columns = w >= 480 ? 3 : w >= 300 ? 2 : 1;
                if (dates != null) dates.Columns = w >= 300 ? 2 : 1;
            };
            Content = card;
        }

        private static TextBlock Label(string text, double size, Color color) =>
            new TextBlock { Text = text, FontFamily = Body, FontSize = size, Foreground = new SolidColorBrush(color), TextWrapping = TextWrapping.Wrap };

        private static TextBlock Big(string text, double size, FontWeight weight, FontStretch stretch) => new TextBlock
        {
            Text = text, FontFamily = Display, FontSize = size, FontWeight = weight, FontStretch = stretch, Foreground = new SolidColorBrush(Paper),
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight, LineHeight = size * 0.92, TextTrimming = TextTrimming.CharacterEllipsis,
        };

        private static UIElement Card(string glyph, string labelKey, string value, string detail, Color soft, bool small = false)
        {
            var box = new StackPanel();
            var top = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            top.Children.Add(new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 14, Foreground = new SolidColorBrush(soft), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 7, 0) });
            top.Children.Add(new TextBlock { Text = Loc.Get(labelKey), FontFamily = Body, FontSize = 12, Foreground = new SolidColorBrush(Muted), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            box.Children.Add(top);
            box.Children.Add(small ? (UIElement)Label(value, 15, Paper) : Big(value, 26, FontWeights.SemiBold, FontStretches.SemiCondensed));
            if (detail != null) { var d = Label(detail, 12, Muted); d.Margin = new Thickness(0, 3, 0, 0); box.Children.Add(d); }
            return new Border { Background = new SolidColorBrush(Color.FromArgb(0x16, 255, 255, 255)), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 12, 14, 13), Margin = new Thickness(Gap / 2), Child = box };
        }

        private static UIElement MonthBars(GameStats g, Color soft)
        {
            const double height = 76;
            var c = Loc.Culture;
            var box = new StackPanel { Margin = new Thickness(0, Section, 0, 0) };
            box.Children.Add(Label(Loc.Get("LOCWrapped_Game_Months"), 12, Muted));
            var max = g.Months.Max(m => m.Value.TotalHours);
            var bars = new UniformGrid { Rows = 1, Height = height, Margin = new Thickness(0, 10, 0, 0) };
            foreach (var m in g.Months)
            {
                var bar = new Border
                {
                    Height = Math.Max(3, max > 0 ? height * m.Value.TotalHours / max : 0), VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(2, 0, 2, 0), CornerRadius = new CornerRadius(3, 3, 1, 1),
                    // The best month in full colour, the others dimmer, empty months a mere tick.
                    Background = new SolidColorBrush(m.Key == g.BestMonth ? soft : Color.FromArgb(m.Value > TimeSpan.Zero ? (byte)0x90 : (byte)0x30, soft.R, soft.G, soft.B)),
                };
                // A transparent column carries the tooltip, so a short bar is easy to point at.
                bars.Children.Add(new Grid { Background = Brushes.Transparent, Children = { bar }, ToolTip = c.TextInfo.ToTitleCase(m.Key.ToString("MMMM yyyy", c)) + " : " + Format.HoursShort(m.Value) });
            }
            box.Children.Add(bars);
            var ends = new Grid { Margin = new Thickness(2, 6, 2, 0) };
            ends.Children.Add(Label(c.TextInfo.ToTitleCase(g.Months[0].Key.ToString("MMM yyyy", c)), 11, Muted));
            var last = Label(c.TextInfo.ToTitleCase(g.Months[g.Months.Count - 1].Key.ToString("MMM yyyy", c)), 11, Muted);
            last.HorizontalAlignment = HorizontalAlignment.Right;
            ends.Children.Add(last);
            box.Children.Add(ends);
            return box;
        }

        private static UIElement Achievements(GameStats g, Color soft)
        {
            var box = new StackPanel();
            var top = new DockPanel();
            var label = new TextBlock { Text = Loc.Get("LOCWrapped_Game_Achievements"), FontFamily = Body, FontSize = 12, Foreground = new SolidColorBrush(Muted), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 6) };
            var count = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            count.Children.Add(Big(g.Unlocked.ToString("N0", Loc.Culture), 34, FontWeights.Bold, FontStretches.Condensed));
            if (g.AchievementTotal.HasValue)
                count.Children.Add(new TextBlock { Text = "/ " + g.AchievementTotal.Value.ToString("N0", Loc.Culture), FontFamily = Display, FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Muted), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(6, 0, 0, 5) });
            DockPanel.SetDock(count, Dock.Right);
            top.Children.Add(count);
            top.Children.Add(label);
            box.Children.Add(top);
            if (g.AchievementTotal.HasValue && g.AchievementTotal.Value > 0)
            {
                var share = Math.Min(1, (double)g.Unlocked / g.AchievementTotal.Value);
                var track = new Grid { Height = 8, Margin = new Thickness(0, 8, 0, 0) };
                track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(share, GridUnitType.Star) });
                track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - share, GridUnitType.Star) });
                var back = new Border { CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(Color.FromArgb(0x22, 255, 255, 255)) };
                Grid.SetColumnSpan(back, 2);
                track.Children.Add(back);
                track.Children.Add(new Border { CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(soft) });
                box.Children.Add(track);
            }
            if (g.Rarest != null)
            {
                var rare = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
                rare.Children.Add(new TextBlock { Text = "\uE734", FontFamily = Icons, FontSize = 14, Foreground = new SolidColorBrush(soft), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 8, 0) });
                rare.Children.Add(new StackPanel { Children = { Label(Loc.Get("LOCWrapped_Game_Rarest"), 12, Muted), Label(Loc.Format("LOCWrapped_Game_RarestShare", g.Rarest.Name, Format.Percent(g.Rarest.GlobalPercent.Value / 100)), 14, Paper) } });
                box.Children.Add(rare);
            }
            return new Border { Background = new SolidColorBrush(Color.FromArgb(0x16, 255, 255, 255)), CornerRadius = new CornerRadius(12), Padding = new Thickness(16, 12, 16, 16), Margin = new Thickness(0, Section, 0, 0), Child = box };
        }

        private static FrameworkElement Logo(Color color, double size) =>
            new Path { Data = Geometry.Parse(WrappedPlugin.LogoGeometry), Stretch = Stretch.Uniform, Width = size, Height = size, Fill = new SolidColorBrush(color), VerticalAlignment = VerticalAlignment.Center };

        /// <summary>A pill drawn from the button's own Background, whatever the theme's button template.</summary>
        private static ControlTemplate PillTemplate()
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(22));
            border.SetValue(Border.PaddingProperty, new Thickness(20, 10, 22, 10));
            border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding(nameof(Background)) { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
            return new ControlTemplate(typeof(Button)) { VisualTree = border };
        }
    }
}
