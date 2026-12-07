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

            // One game: its cover instead of the podium, and only what describes that game. Some games: the podium, but nothing that describes the player.
            var one = r.Focus.HasValue ? lib.Find(r.Focus.Value) : null;
            var head = new StackPanel();
            head.Children.Add(Text(r.Selection > 1 ? Loc.Format("LOCWrapped_Share_Selection", r.Selection) : "Playnite Wrapped", "Lead", wide ? 28 : 34));
            var big = wide ? 100 : 130;
            head.Children.Add(Text(Format.PeriodLabel(r.Period), "Hero", r.Period.Kind == PeriodKind.Week ? big * 0.77 : big, new Thickness(0, 8, 0, 0)));

            var k = wide ? 0.82 : 1; // podium scale: the #1 cover must fit its third of the left column
            var podium = r.Focus.HasValue ? Feature(one, wide) : Podium(r, lib, k);
            var stats = new UniformGrid { Columns = 3 };
            var statSize = r.Focus.HasValue ? (wide ? 84 : 96) : wide ? 60 : 76; // one game has fewer numbers: they get the room
            var labelSize = r.Focus.HasValue ? (wide ? 28 : 34) : wide ? 24 : 30;
            stats.Children.Add(Stat(Format.HoursShort(r.TotalTime), Loc.Get("LOCWrapped_Summary_Played"), statSize, labelSize));
            if (!r.Focus.HasValue)
                stats.Children.Add(Stat(r.DistinctGames.ToString("N0", Loc.Culture), Loc.Get(r.DistinctGames == 1 ? "LOCWrapped_Summary_Game_One" : "LOCWrapped_Summary_Game_Many"), statSize, labelSize));
            stats.Children.Add(Stat(r.SessionCount.ToString("N0", Loc.Culture), Loc.Get(r.SessionCount == 1 ? "LOCWrapped_Rhythm_Sessions_One" : "LOCWrapped_Rhythm_Sessions_Many"), statSize, labelSize));
            // "out of 1,607" reads as noise when the period is a game's whole history.
            stats.Children.Add(Stat(r.ActiveDays.ToString("N0", Loc.Culture), r.Period.Kind == PeriodKind.All ? Loc.Get("LOCWrapped_Share_Days") : Loc.Format("LOCWrapped_Rhythm_ActiveDays", r.Period.Days), statSize, labelSize));
            if (r.LongestStreakDays > 1) stats.Children.Add(Stat(r.LongestStreakDays.ToString("N0", Loc.Culture), Loc.Get("LOCWrapped_Streak_Day_Many"), statSize, labelSize));
            if (r.Focus.HasValue && r.LongestSession != null) stats.Children.Add(Stat(Format.HoursShort(r.LongestSession.Duration), Loc.Get("LOCWrapped_Share_Longest"), statSize, labelSize));
            if (r.UnlockCount > 0) stats.Children.Add(Stat(r.UnlockCount.ToString("N0", Loc.Culture), Loc.Get(r.UnlockCount == 1 ? "LOCWrapped_Ach_Unit_One" : "LOCWrapped_Ach_Unit_Many"), statSize, labelSize));

            var identity = new UniformGrid { Columns = 3 };
            var idSize = wide ? 38 : 48;
            if (r.Genres.Count > 0) identity.Children.Add(Stat(Format.ShareName(r.Genres[0].Name), Loc.Get(r.Focus.HasValue ? "LOCWrapped_Share_Genre" : "LOCWrapped_Summary_TopGenre"), idSize, labelSize));
            if (!r.Focus.HasValue && r.Selection == 0)
            {
                identity.Children.Add(Stat(Loc.Get("LOCWrapped_Profile_" + r.Profile), Loc.Get("LOCWrapped_Profile_Lead"), idSize, labelSize));
                if (r.HeartYear.HasValue) identity.Children.Add(Stat(r.HeartYear.Value.ToString(), Slides.GenerationSlide.EraName(r.HeartYear.Value), idSize, labelSize));
            }

            // Trophies compare games with each other: for one game most would be won by default.
            var trophies = r.Focus.HasValue ? null : Trophies(r, wide ? 6 : 4, wide ? 76 : 104, wide ? 34 : 44, wide ? 19 : 24);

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
                var right = new StackPanel { Margin = new Thickness(40, 90, 80, 60) };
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
                var stack = new StackPanel { Margin = new Thickness(80, 90, 80, 80) };
                stack.Children.Add(head);
                podium.Margin = new Thickness(0, 70, 0, 0);
                stack.Children.Add(podium);
                stats.Margin = new Thickness(0, 60, 0, 0);
                stack.Children.Add(stats);
                identity.Margin = new Thickness(0, 10, 0, 0);
                stack.Children.Add(identity);
                if (trophies != null) stack.Children.Add(trophies);
                root.Children.Add(stack);
            }

            // The logo: bottom left of the wide card, top right of the tall one.
            var logo = new ContentControl
            {
                Width = wide ? 64 : 96, Height = wide ? 64 : 96, Content = WrappedPlugin.CreateLogoIcon(),
                HorizontalAlignment = wide ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                VerticalAlignment = wide ? VerticalAlignment.Bottom : VerticalAlignment.Top,
                Margin = wide ? new Thickness(80, 0, 0, 56) : new Thickness(0, 90, 80, 0)
            };
            logo.SetResourceReference(Control.ForegroundProperty, "LogoGold");
            root.Children.Add(logo);
            return root;
        }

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
                steps.ColumnDefinitions.Add(new ColumnDefinition());
                var rank = order[col];
                if (rank >= podium.Count) continue;
                var p = podium[rank];
                var place = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10 * k, 0, 10 * k, 0) };
                place.Children.Add(new Border
                {
                    Width = cover[rank] * k, Height = cover[rank] * k * 4 / 3, CornerRadius = new CornerRadius(14 * k), Background = ArtCache.CoverBrush(p.Game),
                    Effect = new DropShadowEffect { BlurRadius = 40 * k, ShadowDepth = 10 * k, Direction = 270, Opacity = 0.5 }
                });
                var name = Text(p.Game?.Name ?? "", "Lead", 28 * k, new Thickness(0, 14 * k, 0, 0));
                name.TextAlignment = TextAlignment.Center;
                name.MaxHeight = 62 * k;
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                name.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                place.Children.Add(name);
                var hours = Text(Format.HoursShort(p.Stat.Time), "Headline", 36 * k, new Thickness(0, 2, 0, 10 * k));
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

        /// <summary>A game's own card: its cover, large, with its name beside it.</summary>
        private static FrameworkElement Feature(GameInfo game, bool wide)
        {
            var w = wide ? 420 : 640;
            if (!wide)
            {
                // The tall card has height to spare: cover centred and large, the name under it.
                var stack = new StackPanel();
                stack.Children.Add(new Border
                {
                    Width = w, Height = w * 4 / 3, CornerRadius = new CornerRadius(22), Background = ArtCache.CoverBrush(game),
                    Effect = new DropShadowEffect { BlurRadius = 60, ShadowDepth = 14, Direction = 270, Opacity = 0.55 }
                });
                var title = Text(game?.Name ?? "", "Headline", 76, new Thickness(0, 40, 0, 0));
                title.TextAlignment = TextAlignment.Center;
                title.MaxHeight = 76 * 1.08 * 2;
                title.TextTrimming = TextTrimming.WordEllipsis;
                stack.Children.Add(title);
                return stack;
            }
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.Children.Add(new Border
            {
                Width = w, Height = w * 4 / 3, CornerRadius = new CornerRadius(18), Background = ArtCache.CoverBrush(game),
                Effect = new DropShadowEffect { BlurRadius = 50, ShadowDepth = 12, Direction = 270, Opacity = 0.55 }
            });
            var name = Text(game?.Name ?? "", "Headline", wide ? 58 : 66, new Thickness(44, 0, 0, 0));
            name.VerticalAlignment = VerticalAlignment.Bottom;
            name.MaxHeight = (wide ? 58 : 66) * 1.08 * 4;
            name.TextTrimming = TextTrimming.WordEllipsis;
            Grid.SetColumn(name, 1);
            row.Children.Add(name);
            return row;
        }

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
                var label = Text(Loc.Get("LOCWrapped_Award_" + id), "Lead", labelSize, new Thickness(6, 10, 6, 0));
                label.TextAlignment = TextAlignment.Center;
                item.Children.Add(label);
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
