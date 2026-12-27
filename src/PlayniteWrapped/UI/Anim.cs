using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PlayniteWrapped.UI
{
    /// <summary>Entrance helpers. Only Opacity and RenderTransform are animated (GPU friendly).</summary>
    public static class Anim
    {
        public static readonly IEasingFunction Out = Frozen(new QuinticEase { EasingMode = EasingMode.EaseOut });
        public static readonly IEasingFunction Linear = Frozen(new PowerEase { Power = 1, EasingMode = EasingMode.EaseIn });
        public static readonly IEasingFunction Soft = Frozen(new CubicEase { EasingMode = EasingMode.EaseOut });

        private static IEasingFunction Frozen(EasingFunctionBase e) { e.Freeze(); return e; }

        /// <summary>
        /// Starts an animation from scratch. A plain BeginAnimation keeps showing the previous animation's
        /// last value during the new one's delay, so a replayed slide would start fully visible.
        /// </summary>
        public static void Restart(this IAnimatable target, DependencyProperty property, AnimationTimeline animation) =>
            Play(target, property, animation, restart: true);

        /// <summary>Set while a video is rendered: animations are noted there instead of running on the clock.</summary>
        public static AnimRecorder Recorder;

        /// <summary>The one way animations start, so a video export can replay them frame by frame.</summary>
        public static void Play(IAnimatable target, DependencyProperty property, AnimationTimeline animation, bool restart)
        {
            if (Recorder != null) { target.BeginAnimation(property, null); Recorder.Add(target, property, animation); return; }
            Pace(animation);
            if (restart) target.BeginAnimation(property, null);
            target.BeginAnimation(property, animation);
        }

        /// <summary>Holds an animation to the frame rate picked in the settings.</summary>
        public static void Pace(Timeline t) { if (Perf.FrameRate > 0) Timeline.SetDesiredFrameRate(t, Perf.FrameRate); }

        public static DoubleAnimation To(double from, double to, double ms, double delayMs = 0, IEasingFunction ease = null) =>
            new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
            {
                BeginTime = TimeSpan.FromMilliseconds(delayMs),
                EasingFunction = ease ?? Out,
                FillBehavior = FillBehavior.HoldEnd
            };

        public static T Transform<T>(UIElement e) where T : Transform, new()
        {
            if (!(e.RenderTransform is TransformGroup group))
            {
                group = new TransformGroup();
                group.Children.Add(new ScaleTransform());
                group.Children.Add(new TranslateTransform());
                e.RenderTransform = group;
                e.RenderTransformOrigin = new Point(0.5, 0.5);
            }
            foreach (var t in group.Children) if (t is T found) return found;
            throw new InvalidOperationException();
        }

        public static void FadeUp(UIElement e, double delayMs, double distance = 40, double ms = 800)
        {
            e.Opacity = 0;
            e.Restart(UIElement.OpacityProperty, To(0, 1, ms * 0.8, delayMs, Soft));
            if (Perf.Motion) Transform<TranslateTransform>(e).Restart(TranslateTransform.YProperty, To(distance, 0, ms, delayMs));
        }

        public static void Reveal(UIElement e, double delayMs, double fromScale = 0.9, double ms = 1000)
        {
            e.Opacity = 0;
            e.Restart(UIElement.OpacityProperty, To(0, 1, ms * 0.6, delayMs, Soft));
            if (!Perf.Motion) return;
            var s = Transform<ScaleTransform>(e);
            s.Restart(ScaleTransform.ScaleXProperty, To(fromScale, 1, ms, delayMs));
            s.Restart(ScaleTransform.ScaleYProperty, To(fromScale, 1, ms, delayMs));
        }

        public static void Stagger(IEnumerable<UIElement> items, double stepMs, double delayMs = 0, double distance = 40)
        {
            var i = 0;
            foreach (var e in items) FadeUp(e, delayMs + stepMs * i++, distance);
        }

        public static void SlideOut(UIElement e, double ms, Action done)
        {
            var fade = To(e.Opacity, 0, ms, 0, Soft);
            fade.Completed += (_, __) => done();
            Play(e, UIElement.OpacityProperty, fade, restart: false);
            if (Perf.Motion) Transform<TranslateTransform>(e).Restart(TranslateTransform.XProperty, To(0, -60, ms, 0, Soft));
        }

        public static void KenBurns(FrameworkElement e, double seconds, double toScale = 1.12)
        {
            var s = Transform<ScaleTransform>(e);
            var a = To(1, toScale, seconds * 1000, 0, Soft);
            Play(s, ScaleTransform.ScaleXProperty, a, restart: false);
            Play(s, ScaleTransform.ScaleYProperty, a, restart: false);
        }

        public static void Drift(UIElement e, double fromY, double toY, double seconds)
        {
            if (!Perf.MovingBackground) { Transform<TranslateTransform>(e).Y = (fromY + toY) / 2; return; } // a still background
            Transform<TranslateTransform>(e).Restart(TranslateTransform.YProperty, To(fromY, toY, seconds * 1000, 0, Soft));
        }

        public static void CountUp(TextBlock t, double to, string format, double ms, double delayMs = 0)
        {
            if (!Perf.Motion) { t.Text = string.Format(format, Math.Round(to)); return; }
            var counter = new Counter { Target = t, Format = format };
            t.Tag = counter; // keeps the animated object alive
            t.Text = string.Format(format, 0);
            counter.Restart(Counter.ValueProperty, To(0, to, ms, delayMs));
        }

        private sealed class Counter : Animatable
        {
            public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
                nameof(Value), typeof(double), typeof(Counter),
                new PropertyMetadata(0.0, (d, e) => ((Counter)d).Update()));

            public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
            public TextBlock Target;
            public string Format;

            private void Update()
            {
                var text = string.Format(Format, Math.Round(Value));
                if (text != Target.Text) Audio.Play(Sfx.Tick);
                Target.Text = text;
            }
            protected override Freezable CreateInstanceCore() => new Counter();
        }
    }
}
