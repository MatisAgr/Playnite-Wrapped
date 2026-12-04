using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    /// <summary>The 1080×1920 share card. Built in code so the same card shows on screen and renders off-screen for export.</summary>
    public static class SummaryCard
    {
        private static readonly Uri ThemeUri = new Uri("pack://application:,,,/PlayniteWrapped;component/UI/Theme.xaml");

        public static FrameworkElement Build(WrappedReport r, LibraryView lib)
        {
            var top = r.TopGames.Select(t => lib.Find(t.GameId)).FirstOrDefault(g => g != null);
            var ink = Color.FromRgb(0x14, 0x0F, 0x2E);
            var accent = ArtCache.Accent(top);
            var root = new Grid { Width = 1080, Height = 1920, ClipToBounds = true };
            // Own copy of the theme: the card renders outside any window when exported.
            root.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = ThemeUri });
            root.Background = new LinearGradientBrush(ArtCache.Mix(ink, accent, 0.55), ink, 90);
            var backdrop = top == null ? null : ArtCache.Backdrop(top);
            if (backdrop != null)
                root.Children.Add(new Rectangle
                {
                    Fill = new ImageBrush(backdrop) { Stretch = Stretch.UniformToFill }, Height = 1100, VerticalAlignment = VerticalAlignment.Top, Opacity = 0.55,
                    OpacityMask = new LinearGradientBrush(Colors.Black, Colors.Transparent, 90)
                });

            var stack = new StackPanel { Margin = new Thickness(90, 100, 90, 90) };
            root.Children.Add(stack);
            stack.Children.Add(Text("Playnite Wrapped", "Lead", 34));
            stack.Children.Add(Text(Format.PeriodLabel(r.Period), "Hero", r.Period.Kind == PeriodKind.Week ? 104 : 140, new Thickness(0, 8, 0, 0)));

            var hero = new Grid { Margin = new Thickness(0, 70, 0, 0) };
            hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(400) });
            hero.ColumnDefinitions.Add(new ColumnDefinition());
            hero.Children.Add(new Border
            {
                Width = 400, Height = 533, CornerRadius = new CornerRadius(18), Background = ArtCache.CoverBrush(top),
                Effect = new DropShadowEffect { BlurRadius = 50, ShadowDepth = 14, Direction = 270, Opacity = 0.5 }
            });
            var topText = new StackPanel { Margin = new Thickness(50, 0, 0, 0), VerticalAlignment = VerticalAlignment.Bottom };
            topText.Children.Add(Text(Format.ByKind("LOCWrapped_TopGame_Lead", r.Period.Kind), "Lead", 32));
            topText.Children.Add(Text(top?.Name ?? "", "Headline", 64, new Thickness(0, 8, 0, 0)));
            Grid.SetColumn(topText, 1);
            hero.Children.Add(topText);
            stack.Children.Add(hero);

            var stats = new UniformGrid { Columns = 2, Margin = new Thickness(0, 80, 0, 0) };
            stats.Children.Add(Stat(Format.HoursShort(r.TotalTime), Loc.Get("LOCWrapped_Summary_Played")));
            stats.Children.Add(Stat(r.DistinctGames.ToString("N0"), Loc.Get(r.DistinctGames == 1 ? "LOCWrapped_Summary_Game_One" : "LOCWrapped_Summary_Game_Many")));
            if (r.Genres.Count > 0) stats.Children.Add(Stat(Format.ShareName(r.Genres[0].Name), Loc.Get("LOCWrapped_Summary_TopGenre"), 64));
            stats.Children.Add(Stat(Loc.Get("LOCWrapped_Profile_" + r.Profile), Loc.Get("LOCWrapped_Profile_Lead"), 64));
            if (r.UnlockCount > 0) stats.Children.Add(Stat(r.UnlockCount.ToString("N0"), Loc.Get(r.UnlockCount == 1 ? "LOCWrapped_Ach_Unit_One" : "LOCWrapped_Ach_Unit_Many")));
            stack.Children.Add(stats);

            if (r.Awards.Count > 0)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 40, 0, 0) };
                foreach (var id in r.Awards.Take(5))
                {
                    var medal = new Grid { Width = 120, Height = 120, Margin = new Thickness(0, 0, 26, 0), ToolTip = Loc.Get("LOCWrapped_Award_" + id) };
                    medal.Children.Add(new Ellipse { Fill = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)), Stroke = new SolidColorBrush(Color.FromArgb(0x60, 255, 255, 255)), StrokeThickness = 2 });
                    medal.Children.Add(new Path { Data = AwardIcons.Get(id), Stroke = Brushes.White, StrokeThickness = 1.7, Stretch = Stretch.Uniform, Margin = new Thickness(32), StrokeLineJoin = PenLineJoin.Round });
                    row.Children.Add(medal);
                }
                stack.Children.Add(row);
            }
            return root;
        }

        public const int LargeWidth = 1080, LargeHeight = 2400;

        /// <summary>The exported card, 1080×2400: podium, key numbers, genre, profile, generation and every trophy with its name.</summary>
        public static FrameworkElement BuildLarge(WrappedReport r, LibraryView lib)
        {
            var podium = r.TopGames.Take(3).Select(t => new { Stat = t, Game = lib.Find(t.GameId) }).ToList();
            var top = podium.Select(p => p.Game).FirstOrDefault(g => g != null);
            var ink = Color.FromRgb(0x14, 0x0F, 0x2E);
            var accent = ArtCache.Accent(top);
            var root = new Grid { Width = LargeWidth, Height = LargeHeight, ClipToBounds = true };
            root.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = ThemeUri });
            root.Background = new LinearGradientBrush(ArtCache.Mix(ink, accent, 0.6), ink, 90);
            var backdrop = top == null ? null : ArtCache.Backdrop(top);
            if (backdrop != null)
                root.Children.Add(new Rectangle
                {
                    Fill = new ImageBrush(backdrop) { Stretch = Stretch.UniformToFill }, Height = 1200, VerticalAlignment = VerticalAlignment.Top, Opacity = 0.45,
                    OpacityMask = new LinearGradientBrush(Colors.Black, Colors.Transparent, 90)
                });

            var stack = new StackPanel { Margin = new Thickness(80, 90, 80, 80) };
            root.Children.Add(stack);
            stack.Children.Add(Text("Playnite Wrapped", "Lead", 34));
            stack.Children.Add(Text(Format.PeriodLabel(r.Period), "Hero", r.Period.Kind == PeriodKind.Week ? 100 : 130, new Thickness(0, 8, 0, 0)));

            // Podium: #2, #1, #3 from left to right, the winner tallest.
            var steps = new Grid { Margin = new Thickness(0, 70, 0, 0) };
            int[] order = { 1, 0, 2 };
            double[] cover = { 300, 240, 240 }, step = { 200, 140, 105 };
            for (var col = 0; col < 3; col++)
            {
                steps.ColumnDefinitions.Add(new ColumnDefinition());
                var rank = order[col];
                if (rank >= podium.Count) continue;
                var p = podium[rank];
                var place = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 0, 10, 0) };
                place.Children.Add(new Border
                {
                    Width = cover[rank], Height = cover[rank] * 4 / 3, CornerRadius = new CornerRadius(14), Background = ArtCache.CoverBrush(p.Game),
                    Effect = new DropShadowEffect { BlurRadius = 40, ShadowDepth = 10, Direction = 270, Opacity = 0.5 }
                });
                var name = Text(p.Game?.Name ?? "", "Lead", 28, new Thickness(0, 14, 0, 0));
                name.TextAlignment = TextAlignment.Center;
                name.MaxHeight = 62;
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                name.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                place.Children.Add(name);
                var hours = Text(Format.HoursShort(p.Stat.Time), "Headline", 36, new Thickness(0, 2, 0, 10));
                hours.HorizontalAlignment = HorizontalAlignment.Center;
                place.Children.Add(hours);
                var block = new Border
                {
                    Height = step[rank], CornerRadius = new CornerRadius(14, 14, 0, 0),
                    Background = new SolidColorBrush(Color.FromArgb((byte)(rank == 0 ? 0x40 : 0x26), 255, 255, 255)),
                    Child = new TextBlock
                    {
                        Text = (rank + 1).ToString(), FontSize = rank == 0 ? 88 : 64, LineHeight = rank == 0 ? 88 : 64, LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                    }
                };
                ((TextBlock)block.Child).SetResourceReference(FrameworkElement.StyleProperty, "Hero");
                place.Children.Add(block);
                Grid.SetColumn(place, col);
                steps.Children.Add(place);
            }
            stack.Children.Add(steps);

            var stats = new UniformGrid { Columns = 3, Margin = new Thickness(0, 60, 0, 0) };
            stats.Children.Add(Stat(Format.HoursShort(r.TotalTime), Loc.Get("LOCWrapped_Summary_Played"), 76));
            stats.Children.Add(Stat(r.DistinctGames.ToString("N0"), Loc.Get(r.DistinctGames == 1 ? "LOCWrapped_Summary_Game_One" : "LOCWrapped_Summary_Game_Many"), 76));
            stats.Children.Add(Stat(r.SessionCount.ToString("N0"), Loc.Get(r.SessionCount == 1 ? "LOCWrapped_Rhythm_Sessions_One" : "LOCWrapped_Rhythm_Sessions_Many"), 76));
            stats.Children.Add(Stat(r.ActiveDays.ToString("N0"), Loc.Format("LOCWrapped_Rhythm_ActiveDays", r.Period.Days), 76));
            if (r.LongestStreakDays > 1) stats.Children.Add(Stat(r.LongestStreakDays.ToString("N0"), Loc.Get("LOCWrapped_Streak_Day_Many"), 76));
            if (r.UnlockCount > 0) stats.Children.Add(Stat(r.UnlockCount.ToString("N0"), Loc.Get(r.UnlockCount == 1 ? "LOCWrapped_Ach_Unit_One" : "LOCWrapped_Ach_Unit_Many"), 76));
            stack.Children.Add(stats);

            var identity = new UniformGrid { Columns = 3, Margin = new Thickness(0, 10, 0, 0) };
            if (r.Genres.Count > 0) identity.Children.Add(Stat(Format.ShareName(r.Genres[0].Name), Loc.Get("LOCWrapped_Summary_TopGenre"), 48));
            identity.Children.Add(Stat(Loc.Get("LOCWrapped_Profile_" + r.Profile), Loc.Get("LOCWrapped_Profile_Lead"), 48));
            if (r.HeartYear.HasValue) identity.Children.Add(Stat(r.HeartYear.Value.ToString(), Slides.GenerationSlide.EraName(r.HeartYear.Value), 48));
            stack.Children.Add(identity);

            if (r.Awards.Count > 0)
            {
                stack.Children.Add(Text(Loc.Get("LOCWrapped_Awards_Title"), "Headline", 44, new Thickness(0, 20, 0, 24)));
                var medals = new UniformGrid { Columns = 4 };
                foreach (var id in r.Awards)
                {
                    var item = new StackPanel { Margin = new Thickness(0, 0, 0, 26) };
                    var medal = new Grid { Width = 104, Height = 104 };
                    medal.Children.Add(new Ellipse { Fill = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)), Stroke = new SolidColorBrush(Color.FromArgb(0x60, 255, 255, 255)), StrokeThickness = 2 });
                    medal.Children.Add(new Path { Data = AwardIcons.Get(id), Stroke = Brushes.White, StrokeThickness = 1.7, Stretch = Stretch.Uniform, Margin = new Thickness(28), StrokeLineJoin = PenLineJoin.Round });
                    item.Children.Add(medal);
                    var label = Text(Loc.Get("LOCWrapped_Award_" + id), "Lead", 24, new Thickness(6, 10, 6, 0));
                    label.TextAlignment = TextAlignment.Center;
                    item.Children.Add(label);
                    medals.Children.Add(item);
                }
                stack.Children.Add(medals);
            }
            return root;
        }

        private static StackPanel Stat(string value, string label, double size = 110)
        {
            var p = new StackPanel { Margin = new Thickness(0, 0, 30, 46) };
            var v = Text(value, size >= 100 ? "Hero" : "Headline", size);
            v.TextTrimming = TextTrimming.CharacterEllipsis;
            v.TextWrapping = TextWrapping.NoWrap;
            p.Children.Add(v);
            p.Children.Add(Text(label, "Lead", 30, new Thickness(2, 6, 0, 0)));
            return p;
        }

        private static TextBlock Text(string text, string style, double size, Thickness margin = default(Thickness))
        {
            var t = new TextBlock { Text = text, FontSize = size, Margin = margin, TextWrapping = TextWrapping.Wrap };
            t.SetResourceReference(FrameworkElement.StyleProperty, style);
            t.LineHeight = size * (style == "Hero" ? 0.95 : 1.08);
            return t;
        }
    }
}
