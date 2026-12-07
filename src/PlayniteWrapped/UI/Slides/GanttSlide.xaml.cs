using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    /// <summary>
    /// After the timeline, when each game was played: one row per game, bars for its play periods. The playhead of the
    /// timeline sweeps the period again and uncovers the bars; a list longer than the chart scrolls down with it.
    /// </summary>
    public partial class GanttSlide : SlideBase
    {
        private const double X0 = 560, X1 = 1770, ChartTop = 330, ViewH = 690, RowH = 60, BarH = 22, MinBar = 10, StartMs = 600, BaseScrollMs = 9000;
        private double scrollMs = BaseScrollMs;

        private readonly List<KeyValuePair<UIElement, double>> pops = new List<KeyValuePair<UIElement, double>>();
        private readonly List<double> rowAt = new List<double>(); // when each row appears
        private readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        private readonly TranslateTransform scroll = new TranslateTransform(), head = new TranslateTransform();
        private readonly RectangleGeometry uncovered = new RectangleGeometry();
        private double shift, targetY, contentH, dragFromMouse, dragFromY;
        private bool exploring, dragging, dragged;

        private bool HoverReady => exploring || clock.Elapsed.TotalMilliseconds >= StartMs + scrollMs;

        public override bool ForOneGame => true;
        public GanttSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Timeline.Count >= 2;

        public override TimeSpan Duration => TimeSpan.FromMilliseconds(StartMs + scrollMs + 3000);

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            var p = r.Period;
            Title.Text = Format.ByKind("LOCWrapped_Gantt_Title", p.Kind);
            Hint.Text = Loc.Get("LOCWrapped_Gantt_Hint");
            Rows.RenderTransform = scroll;
            Playhead.RenderTransform = head;
            Func<DateTime, double> x = t => X0 + (t - p.Start).TotalSeconds / (p.End - p.Start).TotalSeconds * (X1 - X0);

            for (var d = p.Start; d < p.End; d = d.AddDays(1))
            {
                var label = p.Kind == PeriodKind.Week ? d.ToString("ddd d", Loc.Culture)
                    : p.Kind == PeriodKind.Month ? (d.Day == 1 || d.Day % 5 == 0 ? d.Day.ToString() : null)
                    : d.Day == 1 ? d.ToString("MMM", Loc.Culture) : null;
                if (label == null) continue;
                var line = new Rectangle { Width = 1, Height = ViewH, Fill = Brushes.White, Opacity = 0.12 };
                Canvas.SetLeft(line, x(d));
                Canvas.SetTop(line, ChartTop);
                Axis.Children.Add(line);
                var t = Text(label, "Lead", 20);
                t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
                Canvas.SetLeft(t, x(d) + 6);
                Canvas.SetTop(t, ChartTop - 34);
                Axis.Children.Add(t);
            }

            var keep = new HashSet<Guid>(r.PlayedGames.Take(MaxGames(p.Kind)));
            var entries = r.Timeline.Where(e => keep.Contains(e.GameId)).ToList();
            scrollMs = ScrollMsFor(entries.Count);
            Lead.Text = Loc.Format("LOCWrapped_Gantt_LeadCount", TimelineSlide.GameCount(entries.Count, r.Timeline.Count));
            Featured = Music = lib.Find(r.PlayedGames[0]);
            var bars = new GeometryGroup();
            for (var i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                var top = i * RowH;
                if (i % 2 == 0)
                {
                    var band = new Rectangle { Width = X1 - 150 + 20, Height = RowH, Fill = Brushes.White, Opacity = 0.04, RadiusX = 8, RadiusY = 8 };
                    Canvas.SetLeft(band, 140);
                    Canvas.SetTop(band, top);
                    Rows.Children.Insert(0, band);
                }
                var game = lib.Find(e.GameId);
                var cover = CoverTile(game, 39, 6);
                cover.MouseEnter += (_, __) => { if (HoverReady) Spotlight(game); };
                Canvas.SetLeft(cover, 150);
                Canvas.SetTop(cover, top + 4);
                var name = Text(game?.Name ?? "", "Lead", 24);
                name.Width = X0 - 230;
                name.TextWrapping = TextWrapping.NoWrap; // the Lead style wraps; a row holds one line
                name.ToolTip = game?.Name;
                Canvas.SetLeft(name, 205);
                Canvas.SetTop(name, top + (RowH - 30) / 2);
                Rows.Children.Add(cover);
                Rows.Children.Add(name);
                var at = StartMs + scrollMs * (x(e.FirstLocal) - X0) / (X1 - X0);
                pops.Add(new KeyValuePair<UIElement, double>(cover, at));
                pops.Add(new KeyValuePair<UIElement, double>(name, at));
                rowAt.Add(at);
                foreach (var s in e.Spans)
                {
                    var w = Math.Max(MinBar, x(s.End) - x(s.Start));
                    bars.Children.Add(new RectangleGeometry(new Rect(x(s.Start), top + (RowH - BarH) / 2, w, BarH), Math.Min(w, BarH) / 2, Math.Min(w, BarH) / 2));
                }
            }
            bars.Freeze();
            var path = new Path { Data = bars, Opacity = 0.9 };
            path.SetResourceReference(Shape.FillProperty, "Paper");
            Bars.Children.Add(path);
            // One clip grows behind the playhead: a single animation uncovers every bar, however many there are.
            contentH = entries.Count * RowH;
            uncovered.Rect = new Rect(0, 0, X0, contentH); // an Empty rect cannot be animated from
            Bars.Clip = uncovered;
            shift = Math.Max(0, contentH - ViewH);
        }

        /// <summary>The frieze's games, at most 100: a longer list would scroll by too fast to read.</summary>
        public static int MaxGames(PeriodKind k) => Math.Min(100, TimelineSlide.MaxGames(k));

        /// <summary>A list longer than 40 rows scrolls for longer so it stays readable, up to two and a half times.</summary>
        public static double ScrollMsFor(int rows) => BaseScrollMs * Math.Max(1, Math.Min(2.5, rows / 40.0));

        /// <summary>How far the list has scrolled when row <paramref name="row"/> appears: enough to keep it a row above the chart's bottom.</summary>
        public static double ScrollFor(int row, int rows) =>
            Math.Max(0, Math.Min(Math.Max(0, rows * RowH - ViewH), (row + 1) * RowH - (ViewH - RowH)));

        public override void PlayIn()
        {
            exploring = dragging = false;
            Cursor = shift > 0 ? Cursors.ScrollNS : null;
            clock.Restart();
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Title, 100);
            Playhead.Restart(OpacityProperty, Anim.To(0, 0.85, 300, StartMs - 300));
            head.Restart(TranslateTransform.XProperty, Anim.To(X0, X1, scrollMs, StartMs, Anim.Linear));
            uncovered.Restart(RectangleGeometry.RectProperty, new RectAnimation(new Rect(0, 0, X0, contentH), new Rect(0, 0, X1 + MinBar, contentH),
                TimeSpan.FromMilliseconds(scrollMs)) { BeginTime = TimeSpan.FromMilliseconds(StartMs), EasingFunction = Anim.Linear });
            // The list follows the reveal: it moves only once the newest row nears the bottom of the chart.
            var follow = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(StartMs + scrollMs) };
            follow.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            for (var i = 0; i < rowAt.Count; i++)
                follow.KeyFrames.Add(new LinearDoubleKeyFrame(-ScrollFor(i, rowAt.Count), KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(rowAt[i]))));
            scroll.Restart(TranslateTransform.YProperty, follow);
            targetY = -shift;
            foreach (var kv in pops) Anim.Reveal(kv.Key, kv.Value, 0.5, 600);
            Hint.Opacity = 0;
            if (shift > 0) Hint.Restart(OpacityProperty, Anim.To(0, 0.8, 800, StartMs + scrollMs, Anim.Soft));
        }

        /// <summary>First wheel: the list stops scrolling on its own, every bar shows, and the story pauses.</summary>
        private void Explore()
        {
            if (exploring) return;
            exploring = true;
            var y = scroll.Y;
            scroll.BeginAnimation(TranslateTransform.YProperty, null);
            scroll.Y = targetY = y;
            uncovered.Restart(RectangleGeometry.RectProperty, new RectAnimation(uncovered.Rect, new Rect(0, 0, X1 + MinBar, contentH), TimeSpan.FromMilliseconds(400)));
            Playhead.Restart(OpacityProperty, Anim.To(Playhead.Opacity, 0, 400, 0, Anim.Soft));
            var now = clock.Elapsed.TotalMilliseconds;
            foreach (var kv in pops) if (kv.Value > now) Anim.Reveal(kv.Key, 0, 0.8, 400);
            Hint.Restart(OpacityProperty, Anim.To(Hint.Opacity, 0, 300, 0, Anim.Soft));
            RequestPause();
        }

        private double Clamp(double y) => Math.Max(-shift, Math.Min(0, y));

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (shift <= 0) return;
            Explore();
            targetY = Clamp(targetY + e.Delta * 1.5);
            scroll.Restart(TranslateTransform.YProperty, Anim.To(scroll.Y, targetY, 300));
            e.Handled = true;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (shift <= 0 || e.Handled) return; // a cover took the press: it opens its sheet
            dragging = true;
            dragged = false;
            dragFromMouse = e.GetPosition(Stage).Y;
            dragFromY = scroll.Y;
            CaptureMouse();
            e.Handled = true; // no press-and-hold pause here; a plain click still navigates on release
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) DragTo(e.GetPosition(Stage).Y);
        }

        private void DragTo(double mouseY)
        {
            var dy = mouseY - dragFromMouse;
            if (!dragged && Math.Abs(dy) < 6) return;
            if (!dragged) { Explore(); dragFromY = scroll.Y; }
            dragged = true;
            scroll.BeginAnimation(TranslateTransform.YProperty, null);
            scroll.Y = targetY = Clamp(dragFromY + dy);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!dragging) return;
            DragTo(e.GetPosition(Stage).Y); // a fast drag can arrive with no move event in between
            dragging = false;
            ReleaseMouseCapture();
            if (dragged) e.Handled = true;
        }
    }
}
