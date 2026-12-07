using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    /// <summary>A frieze of the period that scrolls slowly; each game pops in when the playhead reaches its first session. Hovering a cover plays its music over its artwork.</summary>
    public partial class TimelineSlide : SlideBase
    {
        private const double X0 = 150, View = 1620, Axis = 700, CoverW = 100, MonthGap = 48, StartMs = 600, BaseScrollMs = 9000;
        private double scrollMs = BaseScrollMs;
        private static readonly double[] Lanes = { Axis - 24 - CoverW * 4 / 3, Axis + 60, Axis - 174 - CoverW * 4 / 3, Axis + 210 };

        private readonly List<KeyValuePair<UIElement, double>> pops = new List<KeyValuePair<UIElement, double>>();
        private readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        private readonly TranslateTransform track = new TranslateTransform(), head = new TranslateTransform();
        private double width, shift, targetX, dragFromMouse, dragFromX;
        private bool exploring, dragging, dragged;
        private readonly List<KeyValuePair<double, GameInfo>> passes = new List<KeyValuePair<double, GameInfo>>(); // when the playhead reaches each game
        private readonly System.Windows.Threading.DispatcherTimer follow = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        private GameInfo passed;
        private double passedAt;
        private int front;
        /// <summary>The least time a backdrop stays: a library played everywhere would otherwise flash a new one every few frames.</summary>
        private const double BackdropMs = 1500;

        /// <summary>Hovering plays a game only once the frieze stops moving: while it scrolls, the covers slide under a still mouse.</summary>
        private bool HoverReady => exploring || clock.Elapsed.TotalMilliseconds >= StartMs + scrollMs;

        public TimelineSlide()
        {
            InitializeComponent();
            follow.Tick += (_, __) => FollowPlayhead();
        }

        public override bool HasData(WrappedReport r) => r.Timeline.Count >= 2;

        public override TimeSpan Duration => TimeSpan.FromMilliseconds(StartMs + scrollMs + 3000); // time to hover or drag once it stops

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            var p = r.Period;
            Hint.Text = Loc.Get("LOCWrapped_Timeline_Hint");
            Track.RenderTransform = track;
            Playhead.RenderTransform = head;
            Title.Text = Format.ByKind("LOCWrapped_Timeline_Title", p.Kind);
            var normal = p.Kind == PeriodKind.Week ? View : p.Kind == PeriodKind.Month ? p.Days * 110 : p.Days * 14;
            var keep = new HashSet<Guid>(r.PlayedGames.Take(MaxGames(p.Kind)));
            var entries = r.Timeline.Where(e => keep.Contains(e.GameId)).ToList();
            Lead.Text = Loc.Format("LOCWrapped_Timeline_LeadCount", GameCount(entries.Count, r.Timeline.Count));
            // Games started close together push each other apart: only those moments widen, and the frieze scrolls for longer at the same speed.
            Func<DateTime, double> frac = t => (t - p.Start).TotalSeconds / (p.End - p.Start).TotalSeconds;
            var fractions = entries.Select(e => frac(e.FirstLocal)).ToList();
            // A year is cut into months: a gap and a full-height line between the last cover of a month and the first of the next.
            var year = p.Kind == PeriodKind.Year;
            var months = new List<DateTime>();
            for (var d = p.Start; year && d < p.End; d = d.AddDays(1)) if (d.Day == 1 && d > p.Start) months.Add(d);
            var bounds = months.Select(frac).ToList();
            width = FitWidth(fractions, normal, out var baseWidth, bounds);
            var spread = Spread(fractions, baseWidth, bounds, out var marks);
            scrollMs = BaseScrollMs * Math.Max(1, width / normal);
            Func<DateTime, double> x = t => X0 + MapX(frac(t), fractions, spread, baseWidth);

            var line = new Rectangle { Width = width, Height = 2, Fill = Brushes.White, Opacity = 0.35 };
            Place(line, X0, Axis);
            var separators = new List<Rectangle>();
            for (var d = p.Start; d < p.End; d = d.AddDays(1))
            {
                if (year && d.Day != 1) continue;
                var label = p.Kind == PeriodKind.Week ? d.ToString("ddd d", Loc.Culture) : p.Kind == PeriodKind.Month ? d.Day.ToString() : d.ToString("MMM", Loc.Culture);
                var m = months.IndexOf(d);
                var at = m >= 0 ? X0 + marks[m] : x(d);
                if (year) { var sep = new Rectangle { Width = 2, Fill = Brushes.White, Opacity = 0.22 }; separators.Add(sep); Place(sep, at - 1, 0); }
                else Place(new Rectangle { Width = 2, Height = 14, Fill = Brushes.White, Opacity = 0.5 }, at, Axis - 6);
                var t = Text(label, "Lead", year ? 28 : 22);
                if (year) t.Foreground = Brushes.White;
                else t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
                Place(t, at + 8, Axis + 12);
            }

            Featured = lib.Find(entries[0].GameId);
            var lastRight = Lanes.Select(_ => double.MinValue).ToArray();
            for (var i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                var cx = X0 + spread[i];
                var left = cx - CoverW / 2;
                var lane = Enumerable.Range(0, Lanes.Length).Where(i => lastRight[i] + 8 <= left).DefaultIfEmpty(-1).First();
                if (lane < 0) lane = Array.IndexOf(lastRight, lastRight.Min());
                lastRight[lane] = left + CoverW;

                // A cover opens its sheet; the track is dragged from between the covers.
                var game = lib.Find(e.GameId);
                var cover = CoverTile(game, CoverW, 8);
                // Hovering a cover lifts its dot on the axis: it grows and turns gold.
                var grow = new ScaleTransform();
                var dot = new Ellipse { Width = 12, Height = 12, Fill = Brushes.White, RenderTransform = grow, RenderTransformOrigin = new Point(0.5, 0.5) };
                Place(dot, cx - 6, Axis - 5);
                Action<double> lift = to =>
                {
                    grow.Restart(ScaleTransform.ScaleXProperty, Anim.To(grow.ScaleX, to, 250, 0, Anim.Soft));
                    grow.Restart(ScaleTransform.ScaleYProperty, Anim.To(grow.ScaleY, to, 250, 0, Anim.Soft));
                    if (to > 1) { dot.SetResourceReference(Shape.FillProperty, "LogoGold"); Panel.SetZIndex(dot, ++front); }
                    else dot.Fill = Brushes.White;
                };
                cover.MouseLeave += (_, __) => lift(1);
                cover.MouseEnter += (_, __) =>
                {
                    Panel.SetZIndex(cover, ++front); // lanes can overlap: the hovered cover comes on top
                    lift(1.8);
                    if (HoverReady) { follow.Stop(); Spotlight(game); }
                };
                cover.ToolTip = $"{lib.Find(e.GameId)?.Name}\n{Format.Day(e.FirstLocal)}";
                Place(cover, left, Lanes[lane]);
                var at = StartMs + scrollMs * (cx - X0) / width;
                pops.Add(new KeyValuePair<UIElement, double>(cover, at));
                pops.Add(new KeyValuePair<UIElement, double>(dot, at));
                if (game != null) passes.Add(new KeyValuePair<double, GameInfo>(at, game));
            }
            // The separators span the lanes in use: a single row of covers either side gets half-height lines.
            var outer = lastRight[2] > double.MinValue || lastRight[3] > double.MinValue;
            var top = outer ? Lanes[2] : Lanes[0];
            foreach (var sep in separators)
            {
                Canvas.SetTop(sep, top);
                sep.Height = (outer ? Lanes[3] : Lanes[1]) + CoverW * 4 / 3 - top;
            }
        }

        /// <summary>The most games the frieze shows: the most played of the period.</summary>
        public static int MaxGames(PeriodKind k) => k == PeriodKind.Week ? 40 : k == PeriodKind.Month ? 65 : k == PeriodKind.Year ? 200 : 100;

        /// <summary>
        /// Where each game sits on the frieze, in order of first play: at its date, or a quarter cover after the previous one
        /// when they started close together. The push only grows, so everything after a crowd moves right with it and the
        /// months keep at least their usual spacing.
        /// </summary>
        public static double[] Spread(IReadOnlyList<double> fractions, double width) => Spread(fractions, width, new double[0], out _);

        /// <summary>
        /// The same, with separators at the sorted fractions <paramref name="bounds"/> (month starts): the covers on either
        /// side keep <see cref="MonthGap"/> between them and <paramref name="marks"/> gets each separator, in the middle.
        /// </summary>
        public static double[] Spread(IReadOnlyList<double> fractions, double width, IReadOnlyList<double> bounds, out double[] marks)
        {
            const double gap = (CoverW + 8) / 4; // four lanes: every fourth cover clears the one before
            const double clear = CoverW / 2 + MonthGap / 2; // from a cover's centre to the separator
            var x = new double[fractions.Count];
            marks = new double[bounds.Count];
            var push = 0.0;
            var b = 0;
            for (var i = 0; i <= x.Length; i++)
            {
                var crossed = false;
                for (; b < bounds.Count && (i == x.Length || bounds[b] <= fractions[i]); b++)
                {
                    if (i > 0) push = Math.Max(push, x[i - 1] + clear - bounds[b] * width);
                    marks[b] = bounds[b] * width + push;
                    crossed = true;
                }
                if (i == x.Length) break;
                if (i > 0) push = Math.Max(push, x[i - 1] + gap - fractions[i] * width);
                if (crossed) push = Math.Max(push, marks[b - 1] + clear - fractions[i] * width);
                x[i] = fractions[i] * width + push;
            }
            return x;
        }

        /// <summary>
        /// The frieze's width: the narrower of the screen-wide and the usual layout once games started close together are
        /// pushed apart, so a few games fit the screen and a crowded period widens only where it needs to.
        /// </summary>
        public static double FitWidth(IReadOnlyList<double> fractions, double normal, out double baseWidth, IReadOnlyList<double> bounds = null)
        {
            bounds = bounds ?? new double[0];
            Func<double, double> total = w =>
            {
                var x = Spread(fractions, w, bounds, out var marks);
                var end = x.Length == 0 ? 0 : x[x.Length - 1] - fractions[fractions.Count - 1] * w;
                if (marks.Length > 0) end = Math.Max(end, marks[marks.Length - 1] - bounds[bounds.Count - 1] * w);
                return w + Math.Max(0, end);
            };
            var screen = total(View);
            var usual = total(normal);
            baseWidth = screen <= usual ? View : normal;
            return Math.Min(screen, usual);
        }

        /// <summary>A date on the spread frieze: its place in time, moved right by the push of the games before it.</summary>
        public static double MapX(double fraction, IReadOnlyList<double> fractions, double[] spread, double width)
        {
            var push = 0.0;
            for (var i = 0; i < fractions.Count && fractions[i] <= fraction; i++) push = spread[i] - fractions[i] * width;
            return fraction * width + push;
        }

        /// <summary>"101 games", or "100 of 101 games" when the slide keeps only the most played.</summary>
        public static string GameCount(int shown, int total) =>
            shown >= total ? Format.Count("LOCWrapped_Games", shown) : Loc.Format("LOCWrapped_Games_OfTotal", shown, total);

        private void Place(UIElement e, double left, double top)
        {
            Canvas.SetLeft(e, left);
            Canvas.SetTop(e, top);
            Track.Children.Add(e);
        }

        public override void PlayIn()
        {
            exploring = dragging = false;
            clock.Restart();
            passed = null;
            follow.Start();
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Title, 100);
            shift = Math.Max(0, width - View);
            Cursor = shift > 0 ? Cursors.ScrollWE : null;
            track.Restart(TranslateTransform.XProperty, Anim.To(0, -shift, scrollMs, StartMs, Anim.Linear));
            head.Restart(TranslateTransform.XProperty, Anim.To(X0, X0 + Math.Min(width, View), scrollMs, StartMs, Anim.Linear));
            Playhead.Restart(OpacityProperty, Anim.To(0.85, 0.85, 1));
            foreach (var kv in pops) Anim.Reveal(kv.Key, kv.Value, 0.5, 600);
            Hint.Opacity = 0;
            if (shift > 0) Hint.Restart(OpacityProperty, Anim.To(0, 0.8, 800, StartMs + scrollMs, Anim.Soft));
        }

        /// <summary>While the frieze scrolls, the backdrop shows the game the playhead last passed; the music stays.</summary>
        private void FollowPlayhead()
        {
            var now = clock.Elapsed.TotalMilliseconds;
            if (exploring) { follow.Stop(); return; }
            var g = passes.Where(p => p.Key <= now).OrderBy(p => p.Key).LastOrDefault().Value;
            if (g == null || g == passed) { if (now > StartMs + scrollMs) follow.Stop(); return; }
            if (passed != null && now - passedAt < BackdropMs) return; // the last game still shows once the wait is over
            passed = g;
            passedAt = now;
            Spotlight(g, music: false);
        }

        /// <summary>First wheel or drag: the automatic scroll stops, every game shows, and the story pauses.</summary>
        private void Explore()
        {
            if (exploring) return;
            exploring = true;
            var x = track.X;
            track.BeginAnimation(TranslateTransform.XProperty, null);
            track.X = targetX = x;
            Playhead.Restart(OpacityProperty, Anim.To(Playhead.Opacity, 0, 400, 0, Anim.Soft));
            var now = clock.Elapsed.TotalMilliseconds;
            foreach (var kv in pops) if (kv.Value > now) Anim.Reveal(kv.Key, 0, 0.8, 400);
            Hint.Restart(OpacityProperty, Anim.To(Hint.Opacity, 0, 300, 0, Anim.Soft));
            RequestPause();
        }

        private double Clamp(double x) => Math.Max(-shift, Math.Min(0, x));

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (shift <= 0) return;
            Explore();
            targetX = Clamp(targetX + e.Delta * 2.5);
            track.Restart(TranslateTransform.XProperty, Anim.To(track.X, targetX, 350));
            e.Handled = true;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (shift <= 0 || e.Handled) return; // a cover took the press: it opens its sheet
            dragging = true;
            dragged = false;
            dragFromMouse = e.GetPosition(Stage).X;
            dragFromX = track.X;
            CaptureMouse();
            e.Handled = true; // no press-and-hold pause here; a plain click still navigates on release
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) DragTo(e.GetPosition(Stage).X);
        }

        private void DragTo(double mouseX)
        {
            var dx = mouseX - dragFromMouse;
            if (!dragged && Math.Abs(dx) < 6) return;
            if (!dragged) { Explore(); dragFromX = track.X; }
            dragged = true;
            track.BeginAnimation(TranslateTransform.XProperty, null);
            track.X = targetX = Clamp(dragFromX + dx);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (!dragging) return;
            DragTo(e.GetPosition(Stage).X); // a fast drag can arrive with no move event in between
            dragging = false;
            ReleaseMouseCapture();
            if (dragged) e.Handled = true;
        }
    }
}
