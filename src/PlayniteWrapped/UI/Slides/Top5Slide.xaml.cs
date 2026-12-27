using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class Top5Slide : SlideBase
    {
        private readonly List<FrameworkElement> bars = new List<FrameworkElement>();

        public Top5Slide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.TopGames.Count >= 2;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Title.Text = Format.ByKind("LOCWrapped_Top5_Title", r.Period.Kind);
            Featured = lib.Find(r.TopGames[Math.Min(2, r.TopGames.Count - 1)].GameId);
            var max = r.TopGames[0].Time.TotalSeconds;
            var accent = ArtCache.Accent(lib.Find(r.TopGames[0].GameId));
            for (var i = 0; i < r.TopGames.Count; i++)
            {
                var stat = r.TopGames[i];
                var game = lib.Find(stat.GameId);
                var row = new Grid { Margin = new Thickness(0, 0, 0, 22), Height = 128, Background = Brushes.Transparent };
                row.ToolTip = GameTip(game?.Name, stat);
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
                row.ColumnDefinitions.Add(new ColumnDefinition());

                var rank = new TextBlock { Text = (i + 1).ToString(), FontSize = 96, LineHeight = 96, VerticalAlignment = VerticalAlignment.Center };
                rank.SetResourceReference(StyleProperty, "Hero");
                row.Children.Add(rank);

                var cover = Opens(new Border { Width = 96, Height = 128, CornerRadius = new CornerRadius(8), Background = ArtCache.CoverBrush(game, 96) }, game);
                Grid.SetColumn(cover, 1);
                row.Children.Add(cover);

                var right = new Grid { Margin = new Thickness(36, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                right.ColumnDefinitions.Add(new ColumnDefinition());
                right.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                right.RowDefinitions.Add(new RowDefinition());
                right.RowDefinitions.Add(new RowDefinition());
                var name = new TextBlock { Text = game?.Name, FontSize = 40, LineHeight = 46, TextTrimming = TextTrimming.CharacterEllipsis };
                name.SetResourceReference(StyleProperty, "Headline");
                right.Children.Add(name);
                var hours = new TextBlock { Text = Format.HoursShort(stat.Time), FontSize = 40, Margin = new Thickness(30, 0, 0, 0) };
                hours.SetResourceReference(StyleProperty, "Lead");
                hours.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                Grid.SetColumn(hours, 1);
                right.Children.Add(hours);

                var bar = new Border
                {
                    Height = 14, CornerRadius = new CornerRadius(7), Margin = new Thickness(0, 16, 0, 0), HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new SolidColorBrush(i == 0 ? ArtCache.Mix(accent, Colors.White, 0.35) : Color.FromArgb(0x66, 255, 255, 255)),
                    RenderTransform = new ScaleTransform(0, 1), RenderTransformOrigin = new Point(0, 0.5)
                };
                // Width is a share of the row: bind after layout so the longest bar spans the full row.
                var fraction = max <= 0 ? 0 : stat.Time.TotalSeconds / max;
                right.SizeChanged += (_, e) => bar.Width = Math.Max(14, e.NewSize.Width * fraction);
                Grid.SetRow(bar, 1);
                Grid.SetColumnSpan(bar, 2);
                right.Children.Add(bar);
                bars.Add(bar);

                Grid.SetColumn(right, 2);
                row.Children.Add(right);
                Rows.Children.Add(row);
            }
        }

        internal static string GameTip(string name, GameStat stat)
        {
            var avg = stat.Sessions == 0 ? TimeSpan.Zero : TimeSpan.FromSeconds(stat.Time.TotalSeconds / stat.Sessions);
            return name + "\n" + Format.Count("LOCWrapped_SessionsCount", stat.Sessions)
                + (stat.Sessions == 0 ? "" : " · " + Loc.Format("LOCWrapped_Tip_Average", Format.Duration(avg)))
                + " · " + Format.Percent(stat.Share);
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            Anim.Stagger(Rows.Children.Cast<UIElement>(), 140, 250, 50);
            for (var i = 0; i < bars.Count; i++)
                ((ScaleTransform)bars[i].RenderTransform).Restart(ScaleTransform.ScaleXProperty, Anim.To(0, 1, 1100, 650 + 160 * i));
        }
    }
}
