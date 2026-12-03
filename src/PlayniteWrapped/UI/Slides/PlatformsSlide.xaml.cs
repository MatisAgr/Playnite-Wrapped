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
    public partial class PlatformsSlide : SlideBase
    {
        private readonly List<FrameworkElement> bars = new List<FrameworkElement>();

        public PlatformsSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Platforms.Count >= 1;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            var top = r.Platforms[0];
            // Feature the most played game of the top platform.
            Featured = r.PlayedGames.Select(lib.Find).FirstOrDefault(g => g?.Platforms?.Contains(top.Name) == true);
            var accent = ArtCache.Mix(ArtCache.Accent(Featured), Colors.White, 0.35);
            Lead.Text = Loc.Get("LOCWrapped_Platforms_Lead");
            TopName.Text = Format.ShareName(top.Name);
            // Long names ("Sony PlayStation 2") must still wrap between words, never mid-word.
            var longest = TopName.Text.Split(' ').Max(w => w.Length);
            TopName.FontSize = longest > 12 || TopName.Text.Length > 24 ? 96 : longest > 7 ? 124 : 190;
            TopName.LineHeight = TopName.FontSize * 0.95;
            TopShare.Text = Loc.Format("LOCWrapped_Platforms_TopShare", Format.Percent(top.Fraction));

            foreach (var p in r.Platforms)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 24) };
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.RowDefinitions.Add(new RowDefinition());
                row.RowDefinitions.Add(new RowDefinition());
                var name = new TextBlock { Text = Format.ShareName(p.Name), FontSize = 34, TextTrimming = TextTrimming.CharacterEllipsis };
                name.SetResourceReference(StyleProperty, "Lead");
                name.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                row.Children.Add(name);
                var pct = new TextBlock { Text = Format.Percent(p.Fraction), FontSize = 34, Margin = new Thickness(24, 0, 0, 0) };
                pct.SetResourceReference(StyleProperty, "Lead");
                Grid.SetColumn(pct, 1);
                row.Children.Add(pct);
                var bar = new Border
                {
                    Height = 12, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Left,
                    Background = new SolidColorBrush(p == top ? accent : Color.FromArgb(0x66, 255, 255, 255)),
                    RenderTransform = new ScaleTransform(0, 1), RenderTransformOrigin = new Point(0, 0.5)
                };
                var fraction = p.Fraction / top.Fraction;
                row.SizeChanged += (_, e) => bar.Width = Math.Max(12, e.NewSize.Width * fraction);
                Grid.SetRow(bar, 1);
                Grid.SetColumnSpan(bar, 2);
                row.Children.Add(bar);
                bars.Add(bar);
                Rows.Children.Add(row);
            }

            SourcesLead.Text = Loc.Get("LOCWrapped_Platforms_Sources");
            SourcesLead.Visibility = r.Sources.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var s in r.Sources)
            {
                var text = new TextBlock { Text = Format.ShareName(s.Name) + "  " + Format.Percent(s.Fraction), FontSize = 26 };
                text.SetResourceReference(StyleProperty, "Lead");
                text.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                Sources.Children.Add(new Border
                {
                    Child = text, CornerRadius = new CornerRadius(30), Padding = new Thickness(24, 10, 24, 10), Margin = new Thickness(0, 0, 12, 12),
                    Background = new SolidColorBrush(Color.FromArgb(0x24, 255, 255, 255))
                });
            }
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(TopName, 150, 60, 1000);
            Anim.FadeUp(TopShare, 450);
            Anim.Stagger(Rows.Children.Cast<UIElement>(), 120, 400, 30);
            for (var i = 0; i < bars.Count; i++)
                ((ScaleTransform)bars[i].RenderTransform).BeginAnimation(ScaleTransform.ScaleXProperty, Anim.To(0, 1, 1000, 600 + 120 * i));
            Anim.FadeUp(SourcesLead, 1200);
            var j = 0;
            foreach (UIElement chip in Sources.Children) Anim.Reveal(chip, 1300 + 90 * j++, 0.7, 700);
        }
    }
}
