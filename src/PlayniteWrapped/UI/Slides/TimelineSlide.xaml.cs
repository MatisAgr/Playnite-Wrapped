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
        private const double X0 = 150, View = 1620, Axis = 700, CoverW = 100, StartMs = 600, BaseScrollMs = 9000;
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
            Lead.Text = Loc.Get("LOCWrapped_Timeline_Lead");
            Hint.Text = Loc.Get("LOCWrapped_Timeline_Hint");
            Track.RenderTransform = track;
            Playhead.RenderTransform = head;
            Title.Text = Format.ByKind("LOCWrapped_Timeline_Title", p.Kind);
            var baseWidth = p.Kind == PeriodKind.Week ? View : p.Kind == PeriodKind.Month ? p.Days * 110 : p.Days * 14;
            var keep = new HashSet<Guid>(r.PlayedGames.Take(MaxGames(p.Kind)));
            var entries = r.Timeline.Where(e => keep.Contains(e.GameId)).ToList();
            // Games started close together widen the frieze, and it scrolls for longer at the same speed.
            width = FitWidth(entries.Select(e => (e.FirstLocal - p.Start).TotalSeconds / (p.End - p.Start).TotalSeconds).ToList(), baseWidth);
            scrollMs = BaseScrollMs * width / baseWidth;
            Func<DateTime, double> x = t => X0 + (t - p.Start).TotalSeconds / (p.End - p.Start).TotalSeconds * width;

            var line = new Rectangle { Width = width, Height = 2, Fill = Brushes.White, Opacity = 0.35 };
            Place(line, X0, Axis);
            for (var d = p.Start; d < p.End; d = d.AddDays(1))
            {
                if (p.Kind == PeriodKind.Year && d.Day != 1) continue;
                var label = p.Kind == PeriodKind.Week ? d.ToString("ddd d", Loc.Culture) : p.Kind == PeriodKind.Month ? d.Day.ToString() : d.ToString("MMM", Loc.Culture);
                Place(new Rectangle { Width = 2, Height = 14, Fill = Brushes.White, Opacity = 0.5 }, x(d), Axis - 6);
                var t = Text(label, "Lead", 22);
                t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
                Place(t, x(d) + 6, Axis + 12);
            }

            Featured = lib.Find(entries[0].GameId);
            var lastRight = Lanes.Select(_ => double.MinValue).ToArray();
            foreach (var e in entries)
            {
                var cx = x(e.FirstLocal);
                var left = cx - CoverW / 2;
                var lane = Enumerable.Range(0, Lanes.Length).Where(i => lastRight[i] + 8 <= left).DefaultIfEmpty(-1).First();
                if (lane < 0) lane = Array.IndexOf(lastRight, lastRight.Min());
                lastRight[lane] = left + CoverW;

                // A cover opens its sheet; the track is dragged from between the covers.
                var game = lib.Find(e.GameId);
                var cover = CoverTile(game, CoverW, 8);
                cover.MouseEnter += (_, __) =>
                {
                    Panel.SetZIndex(cover, ++front); // lanes can overlap: the hovered cover comes on top
                    if (HoverReady) { follow.Stop(); Spotlight(game); }
                };
                cover.ToolTip = $"{lib.Find(e.GameId)?.Name}\n{Format.Day(e.FirstLocal)}";
                Place(cover, left, Lanes[lane]);
                var dot = new Ellipse { Width = 12, Height = 12, Fill = Brushes.White };
                Place(dot, cx - 6, Axis - 5);
                var at = StartMs + scrollMs * (cx - X0) / width;
                pops.Add(new KeyValuePair<UIElement, double>(cover, at));
                pops.Add(new KeyValuePair<UIElement, double>(dot, at));
                if (game != null) passes.Add(new KeyValuePair<double, GameInfo>(at, game));
            }
        }

        /// <summary>The most games the frieze and the play periods show: the most played of the period.</summary>
        public static int MaxGames(PeriodKind k) => k == PeriodKind.Week ? 40 : k == PeriodKind.Month ? 65 : 100;

        /// <summary>The frieze's width once every cover finds a lane: grows from <paramref name="width"/> until none overlaps, at most twice.</summary>
        public static double FitWidth(IReadOnlyList<double> fractions, double width)
        {
            var w = width;
            while (!Fits(fractions, w) && w < width * 2) w = Math.Min(width * 2, w * 1.15);
            return w;
        }

        private static bool Fits(IReadOnlyList<double> fractions, double width)
        {
            var lastRight = Lanes.Select(_ => double.MinValue).ToArray();
            foreach (var f in fractions)
            {
                var left = f * width - CoverW / 2;
                var lane = Array.FindIndex(lastRight, r => r + 8 <= left);
                if (lane < 0) return false;
                lastRight[lane] = left + CoverW;
            }
            return true;
        }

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
