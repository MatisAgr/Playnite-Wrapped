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
    /// <summary>Top developers by time played, laid out like the top 5 games, with the studio's games beside each bar.</summary>
    public partial class StudiosSlide : SlideBase
    {
        private const int MaxCovers = 5;
        private readonly List<UIElement> rows = new List<UIElement>();
        private readonly List<FrameworkElement> bars = new List<FrameworkElement>();

        public StudiosSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Developers.Count > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Title.Text = Loc.Get("LOCWrapped_Studios_Title");
            Columns.Rows = 0;
            Columns.Columns = 1;
            var played = r.PlayedGames.Select(lib.Find).Where(g => g != null).ToList(); // most played first
            var max = r.Developers[0].Time.TotalSeconds;
            for (var i = 0; i < r.Developers.Count; i++)
            {
                var dev = r.Developers[i];
                var games = played.Where(g => g.Developers.Contains(dev.Name, StringComparer.OrdinalIgnoreCase)).ToList();
                Featured = Featured ?? games.FirstOrDefault();

                var row = new Grid { Margin = new Thickness(0, 0, 0, 22), Height = 112 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40 + 84 * MaxCovers + 60) }); // same width on every row, so bars compare

                var rank = Text((i + 1).ToString(), "Hero", 88);
                rank.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(rank);

                var mid = new Grid { VerticalAlignment = VerticalAlignment.Center };
                mid.ColumnDefinitions.Add(new ColumnDefinition());
                mid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                mid.RowDefinitions.Add(new RowDefinition());
                mid.RowDefinitions.Add(new RowDefinition());
                var name = Text(dev.Name, "Headline", 40);
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                name.TextWrapping = TextWrapping.NoWrap;
                mid.Children.Add(name);
                var hours = Text(Format.HoursShort(dev.Time), "Lead", 36);
                hours.Margin = new Thickness(30, 0, 0, 0);
                hours.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                Grid.SetColumn(hours, 1);
                mid.Children.Add(hours);
                var bar = new Border
                {
                    Height = 12, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new SolidColorBrush(i == 0 ? ArtCache.Mix(ArtCache.Accent(games.FirstOrDefault()), Colors.White, 0.35) : Color.FromArgb(0x66, 255, 255, 255)),
                    RenderTransform = new ScaleTransform(0, 1), RenderTransformOrigin = new Point(0, 0.5)
                };
                var fraction = max <= 0 ? 0 : dev.Time.TotalSeconds / max;
                mid.SizeChanged += (_, e) => bar.Width = Math.Max(12, e.NewSize.Width * fraction);
                Grid.SetRow(bar, 1);
                Grid.SetColumnSpan(bar, 2);
                mid.Children.Add(bar);
                bars.Add(bar);
                Grid.SetColumn(mid, 1);
                row.Children.Add(mid);

                // The studio's games you played, most played first.
                var covers = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(40, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                foreach (var g in games.Take(MaxCovers))
                {
                    var tile = CoverTile(g, 72, 8);
                    tile.Margin = new Thickness(0, 0, 12, 0);
                    covers.Children.Add(tile);
                }
                if (games.Count > MaxCovers)
                {
                    var more = Text("+" + (games.Count - MaxCovers), "Lead", 28);
                    more.VerticalAlignment = VerticalAlignment.Center;
                    covers.Children.Add(more);
                }
                Grid.SetColumn(covers, 2);
                row.Children.Add(covers);

                Columns.Children.Add(row);
                rows.Add(row);
            }
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            Anim.Stagger(rows, 110, 300);
            var i = 0;
            foreach (var b in bars) ((ScaleTransform)b.RenderTransform).Restart(ScaleTransform.ScaleXProperty, Anim.To(0, 1, 1000, 500 + 110 * i++));
        }
    }
}
