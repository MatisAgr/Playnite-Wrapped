using System;
using System.Collections.Generic;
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
    /// <summary>The share cards, built in code so the same card shows on the summary slide and renders off-screen for export.</summary>
    public static class SummaryCard
    {
        private static readonly Uri ThemeUri = new Uri("pack://application:,,,/PlayniteWrapped;component/UI/Theme.xaml");

        /// <summary>The exported card: tall (1080×2400) or wide (1920×1080), with the podium, key numbers, genre, profile, generation and every trophy with its name.</summary>
        public static FrameworkElement BuildShare(WrappedReport r, LibraryView lib, bool wide)
        {
            var size = ShareSize(wide);
            var top = r.TopGames.Select(t => lib.Find(t.GameId)).FirstOrDefault(g => g != null);
            var ink = Color.FromRgb(0x14, 0x0F, 0x2E);
            var accent = ArtCache.Accent(top);
            var root = new Grid { Width = size.Width, Height = size.Height, ClipToBounds = true };
            root.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = ThemeUri });
            root.Background = new LinearGradientBrush(ArtCache.Mix(ink, accent, 0.6), ink, wide ? 30 : 90);
            var backdrop = top == null ? null : ArtCache.Backdrop(top);
            if (backdrop != null)
                root.Children.Add(new Rectangle
                {
                    Fill = new ImageBrush(backdrop) { Stretch = Stretch.UniformToFill }, Opacity = 0.45,
                    Width = wide ? 1150 : double.NaN, Height = wide ? double.NaN : 1200,
                    // One side sized, the other stretched: a shape with no size and no stretch draws nothing.
                    HorizontalAlignment = wide ? HorizontalAlignment.Left : HorizontalAlignment.Stretch, VerticalAlignment = wide ? VerticalAlignment.Stretch : VerticalAlignment.Top,
                    OpacityMask = new LinearGradientBrush(Colors.Black, Colors.Transparent, wide ? 0 : 90)
                });

            var head = new StackPanel();
            head.Children.Add(Text(r.Selection > 1 ? Loc.Format("LOCWrapped_Share_Selection", r.Selection) : "Playnite Wrapped", "Lead", wide ? 28 : 34));
            var big = wide ? 100 : 130;
            head.Children.Add(Text(Format.PeriodLabel(r.Period), "Hero", r.Period.Kind == PeriodKind.Week ? big * 0.77 : big, new Thickness(0, 8, 0, 0)));

            if (r.Focus.HasValue)
            {
                root.Children.Add(GameLayout(r, lib.Find(r.Focus.Value), head, wide));
                root.Children.Add(Logo(wide, false));
                return root;
            }
            // Some games picked: the podium stays, but nothing that describes the player as a whole.

            var picked = r.Selection > 1;
            var k = picked ? (wide ? 0.92 : 1.08) : wide ? 0.82 : 1; // podium scale: the #1 cover must fit its third of the left column
            var podium = Podium(r, lib, k);
            var stats = new UniformGrid { Columns = picked ? 2 : 3 };
            var statSize = picked ? (wide ? 84 : 96) : wide ? 60 : 76; // a selection shows fewer numbers: they get the room
            var labelSize = picked ? (wide ? 28 : 32) : wide ? 24 : 30;
            stats.Children.Add(Stat(Format.HoursShort(r.TotalTime), Loc.Get("LOCWrapped_Summary_Played"), statSize, labelSize));
            if (!picked) // the header already says how many games
                stats.Children.Add(Stat(r.DistinctGames.ToString("N0", Loc.Culture), Loc.Get(r.DistinctGames == 1 ? "LOCWrapped_Summary_Game_One" : "LOCWrapped_Summary_Game_Many"), statSize, labelSize));
            stats.Children.Add(Stat(r.SessionCount.ToString("N0", Loc.Culture), Loc.Get(r.SessionCount == 1 ? "LOCWrapped_Rhythm_Sessions_One" : "LOCWrapped_Rhythm_Sessions_Many"), statSize, labelSize));
            stats.Children.Add(Stat(r.ActiveDays.ToString("N0", Loc.Culture), Loc.Format("LOCWrapped_Rhythm_ActiveDays", r.Period.Days), statSize, labelSize));
            if (r.LongestStreakDays > 1) stats.Children.Add(Stat(r.LongestStreakDays.ToString("N0", Loc.Culture), Loc.Get("LOCWrapped_Streak_Day_Many"), statSize, labelSize));
            if (r.UnlockCount > 0) stats.Children.Add(Stat(r.UnlockCount.ToString("N0", Loc.Culture), Loc.Get(r.UnlockCount == 1 ? "LOCWrapped_Ach_Unit_One" : "LOCWrapped_Ach_Unit_Many"), statSize, labelSize));

            var identity = new UniformGrid { Columns = 3 };
            var idSize = wide ? 38 : 48;
            if (r.Genres.Count > 0) identity.Children.Add(Stat(Format.ShareName(r.Genres[0].Name), Loc.Get("LOCWrapped_Summary_TopGenre"), idSize, labelSize));
            if (r.Selection == 0)
            {
                identity.Children.Add(Stat(Loc.Get("LOCWrapped_Profile_" + r.Profile), Loc.Get("LOCWrapped_Profile_Lead"), idSize, labelSize));
                if (r.HeartYear.HasValue) identity.Children.Add(Stat(r.HeartYear.Value.ToString(), Slides.GenerationSlide.EraName(r.HeartYear.Value), idSize, labelSize));
            }

            var trophies = Trophies(r, wide ? 6 : 4, wide ? 76 : 104, wide ? 34 : 44, wide ? 19 : 24);

            if (wide)
            {
                // Left: who and what you played most. Right: the numbers and the trophies.
                var layout = new Grid();
                layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(900) });
                layout.ColumnDefinitions.Add(new ColumnDefinition());
                var left = new StackPanel { Margin = new Thickness(80, 70, 20, 60) };
                left.Children.Add(head);
                podium.Margin = new Thickness(0, 50, 0, 0);
                left.Children.Add(podium);
                var right = new StackPanel { Margin = new Thickness(40, 90, 80, 60), VerticalAlignment = picked ? VerticalAlignment.Center : VerticalAlignment.Top }; // the library card can run long: keep it top-aligned
                Grid.SetColumn(right, 1);
                right.Children.Add(stats);
                right.Children.Add(identity);
                if (trophies != null) right.Children.Add(trophies);
                layout.Children.Add(left);
                layout.Children.Add(right);
                root.Children.Add(layout);
            }
            else
            {
                // Head and podium on top; the rest centred in the height left. A selection has fewer numbers and would leave the bottom empty.
                var layout = new Grid { Margin = new Thickness(80, 90, 80, 80) };
                layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                layout.RowDefinitions.Add(new RowDefinition());
                layout.Children.Add(head);
                podium.Margin = new Thickness(0, 70, 0, 0);
                Grid.SetRow(podium, 1);
                layout.Children.Add(podium);
                // The library card can run long: it stays top-aligned so an overflow loses only its bottom.
                var stack = new StackPanel { VerticalAlignment = picked ? VerticalAlignment.Center : VerticalAlignment.Top };
                Grid.SetRow(stack, 2);
                stats.Margin = new Thickness(0, 60, 0, 0);
                stack.Children.Add(stats);
                identity.Margin = new Thickness(0, 10, 0, 0);
                stack.Children.Add(identity);
                if (trophies != null) stack.Children.Add(trophies);
                layout.Children.Add(stack);
                root.Children.Add(layout);
            }

            // Too many trophies for the card: measured once laid out, the medals stay and their names go.
            if (trophies != null && Overflows(root, trophies, size))
            {
                var parent = (Panel)trophies.Parent;
                var at = parent.Children.IndexOf(trophies);
                parent.Children.RemoveAt(at);
                parent.Children.Insert(at, Trophies(r, wide ? 9 : 6, wide ? 76 : 104, wide ? 34 : 44, 0));
            }

            root.Children.Add(Logo(wide, true));
            return root;
        }

        /// <summary>The logo: bottom left of the wide card (top right when the left column runs to the bottom), top right of the tall one.</summary>
        private static ContentControl Logo(bool wide, bool bottomLeft)
        {
            var low = wide && bottomLeft;
            var logo = new ContentControl
            {
                Width = wide ? 64 : 96, Height = wide ? 64 : 96, Content = WrappedPlugin.CreateLogoIcon(),
                HorizontalAlignment = low ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                VerticalAlignment = low ? VerticalAlignment.Bottom : VerticalAlignment.Top,
                Margin = low ? new Thickness(80, 0, 0, 56) : new Thickness(0, wide ? 70 : 90, 80, 0)
            };
            logo.SetResourceReference(Control.ForegroundProperty, "LogoGold");
            return logo;
        }

        /// <summary>A game's own card: its cover large with the name under it, the hours as the headline, the other numbers spread over the rest.
        /// No games count, profile, generation or trophies: they compare games, and with one game they say nothing.</summary>
        private static FrameworkElement GameLayout(WrappedReport r, GameInfo game, FrameworkElement head, bool wide)
        {
            var items = new List<KeyValuePair<string, string>>
            {
                Pair(r.SessionCount.ToString("N0", Loc.Culture), Loc.Get(r.SessionCount == 1 ? "LOCWrapped_Rhythm_Sessions_One" : "LOCWrapped_Rhythm_Sessions_Many")),
                // "out of 1,607" reads as noise when the period is the game's whole history.
                Pair(r.ActiveDays.ToString("N0", Loc.Culture), r.Period.Kind == PeriodKind.All ? Loc.Get("LOCWrapped_Share_Days") : Loc.Format("LOCWrapped_Rhythm_ActiveDays", r.Period.Days))
            };
            if (r.LongestSession != null) items.Add(Pair(Format.HoursShort(r.LongestSession.Duration), Loc.Get("LOCWrapped_Share_Longest")));
            if (r.LongestStreakDays > 1) items.Add(Pair(r.LongestStreakDays.ToString("N0", Loc.Culture), Loc.Get("LOCWrapped_Streak_Day_Many")));
            if (r.UnlockCount > 0) items.Add(Pair(r.UnlockCount.ToString("N0", Loc.Culture), Loc.Get(r.UnlockCount == 1 ? "LOCWrapped_Ach_Unit_One" : "LOCWrapped_Ach_Unit_Many")));
            if (r.Genres.Count > 0) items.Add(Pair(Format.ShareName(r.Genres[0].Name), Loc.Get("LOCWrapped_Share_Genre")));

            var statSize = wide ? 86 : 100;
            var labelSize = wide ? 30 : 34;
            var grid = new UniformGrid { Columns = 2 };
            foreach (var i in items)
            {
                var s = Stat(i.Key, i.Value, statSize, labelSize);
                s.VerticalAlignment = VerticalAlignment.Center;
                s.Margin = new Thickness(0, 0, 30, 0); // the grid's rows already space them: a bottom margin made the last line spill out of its cell and lose its descenders
                grid.Children.Add(s);
            }
            var hours = new StackPanel();
            hours.Children.Add(Text(Format.HoursShort(r.TotalTime), "Hero", wide ? 210 : 230));
            hours.Children.Add(Text(Loc.Get("LOCWrapped_Summary_Played"), "Lead", wide ? 38 : 42, new Thickness(4, 0, 0, 0)));

            var coverW = wide ? 465 : 690;
            var cover = new Border
            {
                Width = coverW, Height = coverW * 4 / 3, CornerRadius = new CornerRadius(wide ? 18 : 24), Background = ArtCache.CoverBrush(game, coverW),
                HorizontalAlignment = HorizontalAlignment.Left,
                Effect = new DropShadowEffect { BlurRadius = 60, ShadowDepth = 14, Direction = 270, Opacity = 0.55 }
            };
            var name = Text(game?.Name ?? "", "Headline", wide ? 50 : 64, new Thickness(0, wide ? 22 : 30, 0, 0));
            name.TextTrimming = TextTrimming.WordEllipsis; // two lines at most, then "…"
            name.MaxHeight = name.LineHeight * 2 + 1;
            name.Width = coverW;
            name.HorizontalAlignment = HorizontalAlignment.Left; // under the cover, not centred on a column the title can make wider
            name.TextAlignment = TextAlignment.Center;

            var layout = new Grid();
            if (wide)
            {
                // Left: when, then the cover and its name down to the bottom. Right: the hours on top, the other numbers filling the height.
                layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                layout.ColumnDefinitions.Add(new ColumnDefinition());
                var left = new StackPanel { Margin = new Thickness(80, 70, 0, 60) };
                left.Children.Add(head);
                cover.Margin = new Thickness(0, 36, 0, 0);
                left.Children.Add(cover);
                left.Children.Add(name);
                var right = new Grid { Margin = new Thickness(110, 150, 80, 60) };
                right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                right.RowDefinitions.Add(new RowDefinition());
                Grid.SetColumn(right, 1);
                right.Children.Add(hours);
                grid.Margin = new Thickness(0, 40, 0, 0);
                Grid.SetRow(grid, 1);
                right.Children.Add(grid);
                layout.Children.Add(left);
                layout.Children.Add(right);
            }
            else
            {
                layout.Margin = new Thickness(80, 90, 80, 90);
                foreach (var h in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto })
                    layout.RowDefinitions.Add(new RowDefinition { Height = h });
                head.Margin = new Thickness(0, 0, 120, 0); // "Depuis juillet 2022" reaches the logo's corner otherwise
                cover.Margin = new Thickness(0, 60, 0, 0);
                cover.HorizontalAlignment = HorizontalAlignment.Center;
                name.HorizontalAlignment = HorizontalAlignment.Center;
                name.TextAlignment = TextAlignment.Center;
                hours.Margin = new Thickness(0, 50, 0, 0);
                grid.Margin = new Thickness(0, 30, 0, 0);
                foreach (UIElement s in grid.Children) ((FrameworkElement)s).Margin = new Thickness(0, 0, 30, 46); // natural rows here: they need their own gap
                // Cover and name shrink together when the title or the name takes two lines, so the numbers below keep their size.
                var art = new StackPanel();
                art.Children.Add(cover);
                art.Children.Add(name);
                var block = new Viewbox { Child = art, StretchDirection = StretchDirection.DownOnly, VerticalAlignment = VerticalAlignment.Top };
                var row = 0;
                foreach (var e in new FrameworkElement[] { head, block, hours, grid })
                {
                    Grid.SetRow(e, row++);
                    layout.Children.Add(e);
                }
            }
            return layout;
        }

        private static KeyValuePair<string, string> Pair(string value, string label) => new KeyValuePair<string, string>(value, label);

        public static Size ShareSize(bool wide) => wide ? new Size(1920, 1080) : new Size(1080, 2400);

        /// <summary>#2, #1, #3 from left to right on steps, the winner tallest.</summary>
        private static Grid Podium(WrappedReport r, LibraryView lib, double k)
        {
            var podium = r.TopGames.Take(3).Select(t => new { Stat = t, Game = lib.Find(t.GameId) }).ToList();
            var steps = new Grid();
            int[] order = { 1, 0, 2 };
            double[] cover = { 300, 240, 240 }, step = { 200, 140, 105 };
            for (var col = 0; col < 3; col++)
            {
                var rank = order[col];
                // Columns as wide as their cover: equal thirds were narrower than the #1 cover, which got cut.
                steps.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(cover[rank] + 20, GridUnitType.Star) });
                if (rank >= podium.Count) continue;
                var p = podium[rank];
                var place = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10 * k, 0, 10 * k, 0) };
                place.Children.Add(new Border
                {
                    Width = cover[rank] * k, Height = cover[rank] * k * 4 / 3, CornerRadius = new CornerRadius(14 * k), Background = ArtCache.CoverBrush(p.Game, cover[rank]),
                    Effect = new DropShadowEffect { BlurRadius = 40 * k, ShadowDepth = 10 * k, Direction = 270, Opacity = 0.5 }
                });
                // No name: the covers say which game it is, and long names crowded the steps.
                var hours = Text(Format.HoursShort(p.Stat.Time), "Headline", 36 * k, new Thickness(0, 14 * k, 0, 10 * k));
                hours.HorizontalAlignment = HorizontalAlignment.Center;
                place.Children.Add(hours);
                var digit = (rank == 0 ? 88 : 64) * k;
                var number = new TextBlock
                {
                    Text = (rank + 1).ToString(), FontSize = digit, LineHeight = digit, LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                };
                number.SetResourceReference(FrameworkElement.StyleProperty, "Hero");
                place.Children.Add(new Border
                {
                    Height = step[rank] * k, CornerRadius = new CornerRadius(14 * k, 14 * k, 0, 0),
                    Background = new SolidColorBrush(Color.FromArgb((byte)(rank == 0 ? 0x40 : 0x26), 255, 255, 255)),
                    Child = number
                });
                Grid.SetColumn(place, col);
                steps.Children.Add(place);
            }
            return steps;
        }

        /// <summary>Whether the element ends below the card's bottom margin once the card is laid out at its size.</summary>
        private static bool Overflows(FrameworkElement root, FrameworkElement element, Size size)
        {
            root.Measure(size);
            root.Arrange(new Rect(size));
            return element.TransformToAncestor(root).Transform(new Point(0, element.RenderSize.Height)).Y > size.Height - 40;
        }

        /// <param name="labelSize">0: medals only, without their names.</param>
        private static StackPanel Trophies(WrappedReport r, int columns, double medalSize, double titleSize, double labelSize)
        {
            if (r.Awards.Count == 0) return null;
            var panel = new StackPanel();
            panel.Children.Add(Text(Loc.Get("LOCWrapped_Awards_Title"), "Headline", titleSize, new Thickness(0, 20, 0, 24)));
            var medals = new UniformGrid { Columns = columns };
            foreach (var id in r.Awards)
            {
                var item = new StackPanel { Margin = new Thickness(0, 0, 0, 26) };
                var medal = new Grid { Width = medalSize, Height = medalSize };
                medal.Children.Add(new Ellipse { Fill = new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)), Stroke = new SolidColorBrush(Color.FromArgb(0x60, 255, 255, 255)), StrokeThickness = 2 });
                medal.Children.Add(new Path { Data = AwardIcons.Get(id), Stroke = Brushes.White, StrokeThickness = 1.7, Stretch = Stretch.Uniform, Margin = new Thickness(medalSize * 0.27), StrokeLineJoin = PenLineJoin.Round });
                item.Children.Add(medal);
                if (labelSize > 0)
                {
                    var label = Text(Loc.Get("LOCWrapped_Award_" + id), "Lead", labelSize, new Thickness(6, 10, 6, 0));
                    label.TextAlignment = TextAlignment.Center;
                    item.Children.Add(label);
                }
                medals.Children.Add(item);
            }
            panel.Children.Add(medals);
            return panel;
        }

        private static StackPanel Stat(string value, string label, double size = 110, double labelSize = 30)
        {
            var p = new StackPanel { Margin = new Thickness(0, 0, 30, labelSize * 1.5) };
            var v = Text(value, size >= 100 ? "Hero" : "Headline", size);
            v.TextTrimming = TextTrimming.CharacterEllipsis;
            v.TextWrapping = TextWrapping.NoWrap;
            p.Children.Add(v);
            p.Children.Add(Text(label, "Lead", labelSize, new Thickness(2, 6, 0, 0)));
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
