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
    /// <summary>Games ranked by their longest session, laid out like the top 5.</summary>
    public partial class MarathonTop5Slide : SlideBase
    {
        private readonly List<FrameworkElement> bars = new List<FrameworkElement>();

        public MarathonTop5Slide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Marathons.Count >= 3;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Title.Text = Loc.Get("LOCWrapped_Marathons_Title");
            Featured = lib.Find(r.Marathons[1].GameId);
            var max = r.Marathons[0].Duration.TotalSeconds;
            for (var i = 0; i < r.Marathons.Count; i++)
            {
                var m = r.Marathons[i];
                var game = lib.Find(m.GameId);
                var row = new Grid { Margin = new Thickness(0, 0, 0, 22), Height = 128, Background = Brushes.Transparent, ToolTip = Format.Day(m.StartLocal) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
                row.ColumnDefinitions.Add(new ColumnDefinition());

                var rank = Text((i + 1).ToString(), "Hero", 96);
                rank.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(rank);
                var cover = CoverTile(game, 96, 8);
                cover.ToolTip = null; // the row explains itself
                Grid.SetColumn(cover, 1);
                row.Children.Add(cover);

                var right = new Grid { Margin = new Thickness(36, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                right.ColumnDefinitions.Add(new ColumnDefinition());
                right.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                right.RowDefinitions.Add(new RowDefinition());
                right.RowDefinitions.Add(new RowDefinition());
                var name = Text(game?.Name, "Headline", 40);
                name.TextWrapping = TextWrapping.NoWrap;
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                right.Children.Add(name);
                var length = Text(Format.Duration(m.Duration), "Lead", 40);
                length.Margin = new Thickness(30, 0, 0, 0);
                length.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                Grid.SetColumn(length, 1);
                right.Children.Add(length);
                var bar = new Border
                {
                    Height = 14, CornerRadius = new CornerRadius(7), Margin = new Thickness(0, 16, 0, 0), HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new SolidColorBrush(i == 0 ? ArtCache.Mix(ArtCache.Accent(game), Colors.White, 0.35) : Color.FromArgb(0x66, 255, 255, 255)),
                    RenderTransform = new ScaleTransform(0, 1), RenderTransformOrigin = new Point(0, 0.5)
                };
                var fraction = max <= 0 ? 0 : m.Duration.TotalSeconds / max;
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

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            Anim.Stagger(Rows.Children.Cast<UIElement>(), 120, 250);
            for (var i = 0; i < bars.Count; i++)
                ((ScaleTransform)bars[i].RenderTransform).Restart(ScaleTransform.ScaleXProperty, Anim.To(0, 1, 1100, 650 + 160 * i));
        }
    }
}
