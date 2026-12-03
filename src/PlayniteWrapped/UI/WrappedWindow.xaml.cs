using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;
using PlayniteWrapped.UI.Slides;

namespace PlayniteWrapped.UI
{
    public partial class WrappedWindow : Window
    {
        private static readonly TimeSpan HoldToPause = TimeSpan.FromMilliseconds(250);

        private readonly IReadOnlyList<ISlide> slides;
        private readonly SlideDeck deck;
        private readonly Dictionary<int, Rectangle> progressFills = new Dictionary<int, Rectangle>();
        private readonly DispatcherTimer holdTimer;
        private readonly bool autoAdvance;
        private UIElement current;
        private Storyboard progress;
        private Rectangle progressTarget;
        private bool heldPaused;
        private Guid? backdropGame;
        private bool artAOnTop;

        public WrappedWindow(WrappedReport report, LibraryView lib, bool autoAdvance = true)
        {
            InitializeComponent();
            this.autoAdvance = autoAdvance;
            SkipButton.Content = Loc.Get("LOCWrapped_SkipToSummary");
            slides = new ISlide[] { new IntroSlide(), new TotalTimeSlide(), new TopGameSlide() };
            foreach (var s in slides) s.Bind(report, lib);
            deck = new SlideDeck(slides.Select(s => s.HasData(report)).ToList());
            BuildProgress();

            holdTimer = new DispatcherTimer { Interval = HoldToPause };
            holdTimer.Tick += (_, __) => { holdTimer.Stop(); heldPaused = true; progress?.Pause(progressTarget); };
            Loaded += (_, __) => Show(deck.Current);
            Closed += (_, __) => ArtCache.Clear();
        }

        private void BuildProgress()
        {
            for (var i = 0; i < slides.Count; i++)
            {
                if (!deck.IsVisible(i)) continue;
                var fill = new Rectangle { Fill = (Brush)FindResource("Paper"), RadiusX = 2, RadiusY = 2, RenderTransform = new ScaleTransform(0, 1), RenderTransformOrigin = new Point(0, 0.5) };
                var track = new Grid { Margin = new Thickness(3, 0, 3, 0) };
                track.Children.Add(new Rectangle { Fill = new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255)), RadiusX = 2, RadiusY = 2 });
                track.Children.Add(fill);
                Progress.Children.Add(track);
                progressFills[i] = fill;
            }
        }

        private void Show(int index)
        {
            if (current != null)
            {
                var old = current;
                old.IsHitTestVisible = false;
                Anim.SlideOut(old, 320, () => { if (old != current) SlideHost.Children.Remove(old); });
            }

            var slide = slides[index];
            var el = (UIElement)slide;
            el.BeginAnimation(OpacityProperty, null);
            el.Opacity = 1;
            el.RenderTransform = null;
            el.IsHitTestVisible = true;
            if (!SlideHost.Children.Contains(el)) SlideHost.Children.Add(el);
            current = el;

            if (slide.Featured != null) SetBackdrop(slide.Featured);
            slide.PlayIn();
            StartProgress(index, slide.Duration);
        }

        private void StartProgress(int index, TimeSpan duration)
        {
            progress?.Stop(progressTarget);
            foreach (var kv in progressFills)
                ((ScaleTransform)kv.Value.RenderTransform).ScaleX = kv.Key < index ? 1 : 0;

            progressTarget = progressFills[index];
            // shortcut-free: a progress bar is a clock, so it fills linearly on purpose.
            var fill = new DoubleAnimation(0, 1, duration);
            Storyboard.SetTarget(fill, progressTarget);
            Storyboard.SetTargetProperty(fill, new PropertyPath("RenderTransform.ScaleX"));
            progress = new Storyboard();
            progress.Children.Add(fill);
            if (autoAdvance) progress.Completed += (_, __) => { if (progressTarget == progressFills[index]) Next(); };
            progress.Begin(progressTarget, true);
            if (!autoAdvance) progress.Pause(progressTarget);
        }

        private void SetBackdrop(GameInfo game)
        {
            if (backdropGame == game.Id) return;
            backdropGame = game.Id;
            var incoming = artAOnTop ? ArtB : ArtA;
            var outgoing = artAOnTop ? ArtA : ArtB;
            artAOnTop = !artAOnTop;

            var art = ArtCache.Backdrop(game);
            incoming.Source = art;
            Panel.SetZIndex(incoming, 1); Panel.SetZIndex(outgoing, 0);
            incoming.BeginAnimation(OpacityProperty, Anim.To(outgoing.Opacity * 0, art == null ? 0 : 1, 900, 0, Anim.Soft));
            outgoing.BeginAnimation(OpacityProperty, Anim.To(outgoing.Opacity, 0, 900, 0, Anim.Soft));
            if (art != null) Anim.KenBurns(incoming, 14);

            var ink = (Color)FindResource("InkColor");
            var tint = ArtCache.Mix(ink, ArtCache.Accent(game), 0.32);
            Tint(Shade0, Color.FromArgb(0xF2, tint.R, tint.G, tint.B));
            Tint(Shade1, Color.FromArgb(0xC4, tint.R, tint.G, tint.B));
            Tint(Shade2, Color.FromArgb(0x66, tint.R, tint.G, tint.B));
        }

        private static void Tint(GradientStop stop, Color to) =>
            stop.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(to, TimeSpan.FromMilliseconds(900)) { EasingFunction = Anim.Soft });

        private void Next() { if (deck.Next()) Show(deck.Current); }
        private void Previous() { if (deck.Previous()) Show(deck.Current); }

        private void Skip_Click(object sender, RoutedEventArgs e)
        {
            var before = deck.Current;
            deck.JumpToLast();
            if (deck.Current != before) Show(deck.Current);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Escape: Close(); break;
                case Key.Right: case Key.Space: case Key.Enter: Next(); break;
                case Key.Left: case Key.Back: Previous(); break;
                case Key.S: Skip_Click(this, null); break;
                default: base.OnPreviewKeyDown(e); return;
            }
            e.Handled = true;
        }

        private void Root_MouseDown(object sender, MouseButtonEventArgs e)
        {
            heldPaused = false;
            holdTimer.Start();
        }

        private void Root_MouseUp(object sender, MouseButtonEventArgs e)
        {
            holdTimer.Stop();
            if (heldPaused)
            {
                heldPaused = false;
                if (autoAdvance) progress?.Resume(progressTarget);
                return;
            }
            if (e.GetPosition(Root).X < Root.ActualWidth / 3) Previous(); else Next();
        }
    }
}
