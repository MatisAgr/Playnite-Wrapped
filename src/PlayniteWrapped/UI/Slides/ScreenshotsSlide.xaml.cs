using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    /// <summary>
    /// The period's ScreenshotsVisualizer pictures: how many and the most captured game on the left, a vertical timeline
    /// of them in three columns scrolling on the right, one full size on click.
    /// </summary>
    public partial class ScreenshotsSlide : SlideBase
    {
        // shortcut: 48 pictures spread over the period; showing every one would need loading them as they scroll in.
        private const int MaxShots = 48;
        private const double TileW = 340, TileH = TileW * 9 / 16, Gap = 10, HeaderH = 74, Pad = 120, ViewH = 1080;
        private const double StartMs = 1200, PxPerMs = 0.24, MinScrollMs = 4000;
        private readonly TranslateTransform scroll = new TranslateTransform();
        private double shift, scrollMs;
        private double? targetY; // set once the reader takes over from the slow scroll
        private int count;
        private LibraryView lib;

        public ScreenshotsSlide() { InitializeComponent(); Strip.RenderTransform = scroll; }

        public override bool HasData(WrappedReport r) => r.Screenshots.Count > 0;
        public override bool ForOneGame => true;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            this.lib = lib;
            count = r.Screenshots.Count;
            var byGame = r.Screenshots.GroupBy(s => s.GameId).OrderByDescending(g => g.Count()).ToList();
            Featured = lib.Find(byGame[0].Key);
            Lead.Text = Loc.Get("LOCWrapped_Screenshots_Lead");
            Unit.Text = Loc.Get(count == 1 ? "LOCWrapped_Screenshots_Unit_One" : "LOCWrapped_Screenshots_Unit_Many");
            TopCover.Child = CoverTile(Featured, 150, 12);
            Top.Text = byGame.Count > 1 ? Loc.Format("LOCWrapped_Screenshots_Top", Featured?.Name) : Featured?.Name;
            Hint.Text = Loc.Get("LOCWrapped_Screenshots_Hint");

            // Decoded side by side but waited for: the video export binds then records at once.
            var picks = Picks(r.Screenshots);
            var images = picks.Select(s => Task.Run(() => Images.Load(s.Path, 480))).ToList();
            var shown = picks.Select((s, i) => new { s, img = images[i].GetAwaiter().GetResult() }).Where(x => x.img != null).ToList();

            // By month over a year or more, by day over a week or a month.
            var byMonth = r.Period.Kind == PeriodKind.Year || r.Period.Kind == PeriodKind.All;
            double height = Pad;
            foreach (var group in shown.GroupBy(x => byMonth ? new DateTime(x.s.TakenLocal.Year, x.s.TakenLocal.Month, 1) : x.s.TakenLocal.Date))
            {
                var label = byMonth ? group.Key.ToString("MMMM yyyy", Loc.Culture) : Format.Day(group.Key);
                var header = Text(char.ToUpper(label[0], Loc.Culture) + label.Substring(1), "Headline", 34);
                header.Height = HeaderH;
                header.Padding = new Thickness(Gap, 18, 0, 0);
                Strip.Children.Add(header);
                var grid = new WrapPanel { Width = 3 * (TileW + 2 * Gap) };
                foreach (var x in group) grid.Children.Add(Tile(x.s, x.img));
                Strip.Children.Add(grid);
                height += HeaderH + Math.Ceiling(group.Count() / 3.0) * (TileH + 2 * Gap);
            }
            Strip.Margin = new Thickness(0, Pad, 0, 0);
            shift = Math.Max(0, height + Pad - ViewH);
            scrollMs = Math.Max(MinScrollMs, shift / PxPerMs);
        }

        private Border Tile(Screenshot shot, ImageSource img)
        {
            var tile = new Border
            {
                Width = TileW, Height = TileH, Margin = new Thickness(Gap), CornerRadius = new CornerRadius(14), Cursor = Cursors.Hand,
                Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill }, ToolTip = lib.Find(shot.GameId)?.Name
            };
            tile.MouseLeftButtonDown += (_, e) => e.Handled = true;
            tile.MouseLeftButtonUp += (_, e) => { e.Handled = true; Hold(); OpenOverlay(close => Viewer(shot, close)); };
            return tile;
        }

        /// <summary>Pictures spread over the period, oldest first; a file gone from disk gives way to the next one.</summary>
        private static List<Screenshot> Picks(IReadOnlyList<Screenshot> all)
        {
            var picks = new List<Screenshot>();
            var n = Math.Min(MaxShots, all.Count);
            var next = 0;
            for (var k = 0; k < n; k++)
            {
                var i = Math.Max(next, n == 1 ? 0 : (int)((long)k * (all.Count - 1) / (n - 1)));
                while (i < all.Count && !File.Exists(all[i].Path)) i++;
                if (i >= all.Count) break;
                picks.Add(all[i]);
                next = i + 1;
            }
            return picks;
        }

        private FrameworkElement Viewer(Screenshot shot, Action close)
        {
            var img = Images.Load(shot.Path, 1920);
            var picture = new Border
            {
                Width = 1500, Height = 1500 * (img == null ? 9.0 / 16 : img.PixelHeight / (double)img.PixelWidth), MaxHeight = 840, CornerRadius = new CornerRadius(18),
                Background = img == null ? null : new ImageBrush(img) { Stretch = Stretch.Uniform }
            };
            var game = Text(lib.Find(shot.GameId)?.Name, "Headline", 44);
            var source = ScreenshotsVisualizerReader.SourceOf(shot.Path);
            var when = Text(Format.Date(shot.TakenLocal) + "  ·  " + shot.TakenLocal.ToString("HH:mm", Loc.Culture) + (source == null ? "" : "  ·  " + source), "Lead", 28);
            var card = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Children = { picture, game, when } };
            game.Margin = new Thickness(0, 26, 0, 0);
            var stage = new Grid { Width = 1920, Height = 1080, Background = new SolidColorBrush(Color.FromArgb(0xE0, 0, 0, 0)), Cursor = Cursors.Hand, Children = { card } };
            // Any click closes it: there is nothing to press on the picture.
            stage.MouseLeftButtonDown += (_, e) => e.Handled = true;
            stage.MouseLeftButtonUp += (_, e) => { e.Handled = true; close(); };
            Anim.Reveal(card, 0, 0.94, 350);
            return new Viewbox { Child = stage };
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Count, 150, 60, 1000);
            Anim.CountUp(Count, count, "{0:N0}", 1400, 150);
            Anim.FadeUp(Unit, 700);
            Anim.FadeUp(TopRow, 1000);
            Anim.FadeUp(Hint, 1600);
            Anim.FadeUp(Viewport, 200, 80, 900); // not the strip: FadeUp would replace its scroll transform
            targetY = null;
            scroll.Restart(TranslateTransform.YProperty, Anim.To(0, -shift, scrollMs, StartMs, Anim.Linear));
        }

        /// <summary>Stops the slow scroll where it is: the story's pause only stops its clock, not the slide's own motion.</summary>
        private void Hold()
        {
            if (targetY.HasValue) return;
            var y = scroll.Y;
            scroll.BeginAnimation(TranslateTransform.YProperty, null);
            scroll.Y = y;
            targetY = y;
        }

        /// <summary>The wheel takes over from the slow scroll; the window already pauses the story on it.</summary>
        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (shift <= 0) return;
            Hold();
            // Notches add up to a target, so a quick spin travels far instead of restarting from where the glide is.
            targetY = Math.Max(-shift, Math.Min(0, targetY.Value + e.Delta * 3));
            scroll.Restart(TranslateTransform.YProperty, Anim.To(scroll.Y, targetY.Value, 350));
            e.Handled = true;
        }

        public override TimeSpan Duration => TimeSpan.FromMilliseconds(Math.Max(9000, StartMs + scrollMs + 2500));
    }
}
