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
        private string totalTime = "";
        private int sessions, unlocked;

        public bool HasData { get => hasData; set => Set(ref hasData, value, nameof(HasData)); }
        public string TotalTime { get => totalTime; set => Set(ref totalTime, value, nameof(TotalTime)); }
        public int Sessions { get => sessions; set => Set(ref sessions, value, nameof(Sessions)); }
        public int Unlocked { get => unlocked; set => Set(ref unlocked, value, nameof(Unlocked)); }

        public event PropertyChangedEventHandler PropertyChanged;

        private void Set<T>(ref T field, T value, string name)
        {
            if (Equals(field, value)) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public void Show(GameStats g)
        {
            HasData = g != null && g.HasData;
            TotalTime = g == null || g.Sessions == 0 ? "" : Format.HoursShort(g.Total);
            Sessions = g?.Sessions ?? 0;
            Unlocked = g?.Unlocked ?? 0;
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
                var stats = t.Status == TaskStatus.RanToCompletion ? GameStats.For(id, t.Result.Sessions, t.Result.Achievements) : null;
                var info = t.Status == TaskStatus.RanToCompletion ? t.Result.Library.Find(id) : null;
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (shown != id) return; // the selection moved on meanwhile
                    Visibility = stats != null && stats.HasData ? Visibility.Visible : Visibility.Collapsed;
                    if (Visibility == Visibility.Visible) Show(stats, info);
                }));
            });
        }

        protected abstract void Show(GameStats g, GameInfo game);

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

        protected override void Show(GameStats g, GameInfo game) { }
    }

    /// <summary>Wrapped_PluginPanel: the game's whole history as a Wrapped card (its own colours, so it reads the same in every theme).</summary>
    public sealed class GamePanel : GameElement
    {
        private static readonly Color Ink = Color.FromRgb(0x14, 0x0F, 0x2E), Paper = Color.FromRgb(0xF7, 0xF4, 0xFF), Muted = Color.FromRgb(0xC2, 0xBB, 0xE4);
        private static readonly FontFamily Display = new FontFamily("Bahnschrift"), Body = new FontFamily("Segoe UI Variable Text, Segoe UI"), Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        protected override void Show(GameStats g, GameInfo game)
        {
            var c = Loc.Culture;
            var accent = ArtCache.Accent(game);
            var root = new StackPanel();

            root.Children.Add(Label(game == null ? "" : Loc.Format("LOCWrapped_Game_Story", game.Name), 15, Muted));

            if (g.Sessions > 0)
            {
                // The hero line, as on the story's total time slide: a giant number, its unit beside it.
                var hours = g.Total.TotalHours >= 1;
                var hero = new WrapPanel { Margin = new Thickness(0, 2, 0, 0) };
                hero.Children.Add(Big(hours ? string.Format(c, Format.HoursFormat(g.Total), Format.Hours(g.Total)) : Format.Duration(g.Total), 96, FontWeights.Bold, FontStretches.Condensed));
                if (hours) hero.Children.Add(new TextBlock
                {
                    Text = Loc.Get("LOCWrapped_TotalTime_Unit"), FontFamily = Display, FontWeight = FontWeights.SemiBold, FontStretch = FontStretches.SemiCondensed,
                    FontSize = 32, Foreground = new SolidColorBrush(Paper), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 0, 16)
                });
                root.Children.Add(hero);
                root.Children.Add(Label(Loc.Format("LOCWrapped_Game_Spread", Format.Count("LOCWrapped_Sessions", g.Sessions), Format.Count("LOCWrapped_Days", g.DaysPlayed)), 16, Paper));

                var cards = new UniformGrid { Columns = 3, Margin = new Thickness(-5, 18, -5, 0) };
                cards.Children.Add(Card("", "LOCWrapped_Game_Longest", Format.Duration(g.LongestDuration), Format.Date(g.LongestStart), accent));
                cards.Children.Add(Card("", "LOCWrapped_Game_BestMonth", c.TextInfo.ToTitleCase(g.BestMonth.ToString("MMM yyyy", c)), Format.HoursShort(g.BestMonthTime), accent));
                cards.Children.Add(Card("", "LOCWrapped_Game_Streak", Format.Count("LOCWrapped_Days", g.LongestStreak), null, accent));
                cards.Children.Add(Card("", "LOCWrapped_Game_Average", Format.Duration(g.Average), null, accent));
                cards.Children.Add(Card("", "LOCWrapped_Game_Day", c.TextInfo.ToTitleCase(c.DateTimeFormat.GetDayName(g.FavoriteDay)), null, accent));
                cards.Children.Add(Card("", "LOCWrapped_Game_Hour", DateTime.Today.AddHours(g.PeakHour).ToString("t", c), null, accent));
                root.Children.Add(cards);

                var dates = new UniformGrid { Columns = 2, Margin = new Thickness(0, 14, 0, 0) };
                dates.Children.Add(Pair("LOCWrapped_Game_First", Format.Date(g.First)));
                dates.Children.Add(Pair("LOCWrapped_Game_Last", Format.Date(g.Last)));
                root.Children.Add(dates);

                if (g.Months.Count > 1) root.Children.Add(MonthBars(g, accent));
            }

            if (g.Unlocked > 0) root.Children.Add(Achievements(g, accent));

            var open = new Button
            {
                Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { LogoIcon(Ink), new TextBlock { Text = Loc.Get("LOCWrapped_Game_Open"), FontFamily = Body, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center } } },
                Foreground = new SolidColorBrush(Ink), Background = new SolidColorBrush(Paper), Cursor = System.Windows.Input.Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 22, 0, 0), Template = PillTemplate(),
            };
            open.Click += (_, __) => OpenStory();
            root.Children.Add(open);

            // A dark card tinted by the game's own colour, like the story's backdrops.
            Content = new Border
            {
                CornerRadius = new CornerRadius(18), Padding = new Thickness(26, 22, 26, 24), Child = root,
                Background = new LinearGradientBrush(ArtCache.Mix(accent, Ink, 0.55), Ink, 55),
            };
        }

        private static TextBlock Label(string text, double size, Color color) =>
            new TextBlock { Text = text, FontFamily = Body, FontSize = size, Foreground = new SolidColorBrush(color), TextWrapping = TextWrapping.Wrap };

        private static TextBlock Big(string text, double size, FontWeight weight, FontStretch stretch) => new TextBlock
        {
            Text = text, FontFamily = Display, FontSize = size, FontWeight = weight, FontStretch = stretch, Foreground = new SolidColorBrush(Paper),
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight, LineHeight = size * 0.92, TextTrimming = TextTrimming.CharacterEllipsis,
        };

        private static UIElement Card(string glyph, string labelKey, string value, string detail, Color accent)
        {
            var box = new StackPanel();
            box.Children.Add(new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 18, Foreground = new SolidColorBrush(ArtCache.Mix(accent, Paper, 0.45)), Margin = new Thickness(0, 0, 0, 8) });
            box.Children.Add(Label(Loc.Get(labelKey), 12, Muted));
            box.Children.Add(Big(value, 28, FontWeights.SemiBold, FontStretches.SemiCondensed));
            if (detail != null) box.Children.Add(Label(detail, 12, Muted));
            return new Border { Background = new SolidColorBrush(Color.FromArgb(0x16, 255, 255, 255)), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 12, 14, 12), Margin = new Thickness(5), Child = box };
        }

        private static UIElement Pair(string labelKey, string value)
        {
            var box = new StackPanel();
            box.Children.Add(Label(Loc.Get(labelKey), 12, Muted));
            box.Children.Add(Label(value, 15, Paper));
            return box;
        }

        private static UIElement MonthBars(GameStats g, Color accent)
        {
            const double height = 80;
            var c = Loc.Culture;
            var box = new StackPanel { Margin = new Thickness(0, 20, 0, 0) };
            box.Children.Add(Label(Loc.Get("LOCWrapped_Game_Months"), 12, Muted));
            var max = g.Months.Max(m => m.Value.TotalHours);
            var bars = new UniformGrid { Rows = 1, Height = height, Margin = new Thickness(0, 8, 0, 0) };
            var bright = ArtCache.Mix(accent, Paper, 0.35);
            foreach (var m in g.Months)
            {
                var bar = new Border
                {
                    Height = Math.Max(3, max > 0 ? height * m.Value.TotalHours / max : 0), VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(2, 0, 2, 0), CornerRadius = new CornerRadius(3, 3, 1, 1),
                    // The best month in full colour, the others dimmer, empty months a mere tick.
                    Background = new SolidColorBrush(m.Key == g.BestMonth ? bright : Color.FromArgb(m.Value > TimeSpan.Zero ? (byte)0x90 : (byte)0x30, bright.R, bright.G, bright.B)),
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

        private static UIElement Achievements(GameStats g, Color accent)
        {
            var box = new StackPanel { Margin = new Thickness(0, 22, 0, 0) };
            box.Children.Add(Label(Loc.Get("LOCWrapped_Game_Achievements"), 12, Muted));
            var line = new WrapPanel();
            line.Children.Add(Big(g.Unlocked.ToString("N0", Loc.Culture), 44, FontWeights.Bold, FontStretches.Condensed));
            if (g.AchievementTotal.HasValue)
                line.Children.Add(new TextBlock { Text = "/ " + g.AchievementTotal.Value.ToString("N0", Loc.Culture), FontFamily = Display, FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Muted), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(8, 0, 0, 8) });
            box.Children.Add(line);
            if (g.AchievementTotal.HasValue && g.AchievementTotal.Value > 0)
            {
                var share = Math.Min(1, (double)g.Unlocked / g.AchievementTotal.Value);
                var track = new Grid { Height = 8, Margin = new Thickness(0, 6, 0, 0) };
                track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(share, GridUnitType.Star) });
                track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - share, GridUnitType.Star) });
                var back = new Border { CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(Color.FromArgb(0x22, 255, 255, 255)) };
                Grid.SetColumnSpan(back, 2);
                track.Children.Add(back);
                track.Children.Add(new Border { CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(ArtCache.Mix(accent, Paper, 0.35)) });
                box.Children.Add(track);
            }
            if (g.Rarest != null)
            {
                var rarest = Label(Loc.Get("LOCWrapped_Game_Rarest"), 12, Muted);
                rarest.Margin = new Thickness(0, 12, 0, 0);
                box.Children.Add(rarest);
                box.Children.Add(Label(Loc.Format("LOCWrapped_Game_RarestShare", g.Rarest.Name, Format.Percent(g.Rarest.GlobalPercent.Value / 100)), 15, Paper));
            }
            return box;
        }

        private static FrameworkElement LogoIcon(Color color)
        {
            return new Path { Data = Geometry.Parse(WrappedPlugin.LogoGeometry), Stretch = Stretch.Uniform, Width = 18, Height = 18, Fill = new SolidColorBrush(color) };
        }

        /// <summary>A pill drawn from the button's own Background, whatever the theme's button template.</summary>
        private static ControlTemplate PillTemplate()
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(22));
            border.SetValue(Border.PaddingProperty, new Thickness(22, 11, 24, 11));
            border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding(nameof(Background)) { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
            return new ControlTemplate(typeof(Button)) { VisualTree = border };
        }
    }
}
