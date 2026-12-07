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
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (shown != id) return; // the selection moved on meanwhile
                    Visibility = stats != null && stats.HasData ? Visibility.Visible : Visibility.Collapsed;
                    if (Visibility == Visibility.Visible) Show(stats);
                }));
            });
        }

        protected abstract void Show(GameStats g);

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

        protected override void Show(GameStats g) { }
    }

    /// <summary>Wrapped_PluginPanel: the game's whole history, laid out in the theme's own fonts and colours.</summary>
    public sealed class GamePanel : GameElement
    {
        private const int Columns = 3;

        protected override void Show(GameStats g)
        {
            var c = Loc.Culture;
            var root = new StackPanel();

            var tiles = new UniformGrid { Columns = Columns, Margin = new Thickness(0, 0, 0, 16) };
            void Tile(string labelKey, string value, string detail = null)
            {
                if (string.IsNullOrEmpty(value)) return;
                var box = new StackPanel { Margin = new Thickness(0, 0, 16, 14) };
                box.Children.Add(Text(Loc.Get(labelKey), "FontSizeSmall", "TextBrushDarker"));
                box.Children.Add(Text(value, "FontSizeLarge", "TextBrush", true));
                if (detail != null) box.Children.Add(Text(detail, "FontSizeSmall", "TextBrushDarker"));
                tiles.Children.Add(box);
            }

            if (g.Sessions > 0)
            {
                Tile("LOCWrapped_Game_Total", Format.HoursShort(g.Total));
                Tile("LOCWrapped_Game_Sessions", g.Sessions.ToString("N0", c));
                Tile("LOCWrapped_Game_Days", g.DaysPlayed.ToString("N0", c));
                Tile("LOCWrapped_Game_First", Format.Date(g.First));
                Tile("LOCWrapped_Game_Last", Format.Date(g.Last));
                Tile("LOCWrapped_Game_Longest", Format.Duration(g.LongestDuration), Format.Date(g.LongestStart));
                Tile("LOCWrapped_Game_Average", Format.Duration(g.Average));
                Tile("LOCWrapped_Game_Streak", Format.Count("LOCWrapped_Days", g.LongestStreak));
                Tile("LOCWrapped_Game_BestMonth", c.TextInfo.ToTitleCase(g.BestMonth.ToString("MMMM yyyy", c)), Format.HoursShort(g.BestMonthTime));
                Tile("LOCWrapped_Game_Day", c.TextInfo.ToTitleCase(c.DateTimeFormat.GetDayName(g.FavoriteDay)));
                Tile("LOCWrapped_Game_Hour", DateTime.Today.AddHours(g.PeakHour).ToString("t", c));
            }
            if (g.Unlocked > 0)
            {
                Tile("LOCWrapped_Game_Achievements", g.AchievementTotal.HasValue ? g.Unlocked + " / " + g.AchievementTotal.Value : g.Unlocked.ToString("N0", c));
                if (g.Rarest != null) Tile("LOCWrapped_Game_Rarest", g.Rarest.Name, Format.Percent(g.Rarest.GlobalPercent.Value / 100));
            }
            root.Children.Add(tiles);

            if (g.Months.Count > 1)
            {
                root.Children.Add(Text(Loc.Get("LOCWrapped_Game_Months"), "FontSizeSmall", "TextBrushDarker"));
                root.Children.Add(MonthBars(g));
            }

            var open = new Button { Content = Loc.Get("LOCWrapped_Game_Open"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 16, 0, 0) };
            open.Click += (_, __) => OpenStory();
            root.Children.Add(open);
            Content = root;
        }

        private static UIElement MonthBars(GameStats g)
        {
            const double height = 70;
            var max = g.Months.Max(m => m.Value.TotalHours);
            var bars = new UniformGrid { Rows = 1, Height = height, Margin = new Thickness(0, 6, 0, 0) };
            foreach (var m in g.Months)
            {
                var bar = new Rectangle
                {
                    Height = Math.Max(2, max > 0 ? height * m.Value.TotalHours / max : 0),
                    VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(1, 0, 1, 0), RadiusX = 2, RadiusY = 2,
                    Opacity = m.Value > TimeSpan.Zero ? 1 : 0.25,
                    ToolTip = Loc.Culture.TextInfo.ToTitleCase(m.Key.ToString("MMMM yyyy", Loc.Culture)) + " · " + Format.HoursShort(m.Value),
                };
                bar.SetResourceReference(Shape.FillProperty, "GlyphBrush");
                // An empty rectangle has no hit area for its tooltip: a transparent column catches the mouse.
                bars.Children.Add(new Grid { Background = Brushes.Transparent, Children = { bar } });
            }
            return bars;
        }
    }
}
