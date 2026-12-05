using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// Replaces WPF's real-time clock while a video is rendered: animations started through Anim are noted,
    /// and Seek sets every animated value as it is at that instant. Frames are then computed one after
    /// the other, however slow the PC.
    /// </summary>
    public sealed class AnimRecorder
    {
        private sealed class Track
        {
            public DependencyObject Target;
            public DependencyProperty Property;
            public AnimationTimeline Animation;
            public double Start;
            public object From;
        }

        private readonly List<Track> tracks = new List<Track>();

        /// <summary>Seconds since recording began; animations started now begin at this time.</summary>
        public double Now { get; private set; }

        internal void Add(IAnimatable target, DependencyProperty property, AnimationTimeline animation)
        {
            var d = (DependencyObject)target;
            tracks.RemoveAll(t => t.Target == d && t.Property == property);
            tracks.Add(new Track
            {
                Target = d, Property = property, Animation = animation, From = d.GetValue(property),
                Start = Now + (animation.BeginTime ?? TimeSpan.Zero).TotalSeconds
            });
        }

        public void Seek(double seconds)
        {
            Now = seconds;
            foreach (var t in tracks.ToArray())
            {
                if (seconds < t.Start) continue;
                t.Target.SetValue(t.Property, ValueAt(t, seconds - t.Start, out var ended));
                if (ended) tracks.Remove(t); // holds its last value: nothing left to compute
            }
        }

        private static object ValueAt(Track t, double local, out bool ended)
        {
            var a = t.Animation;
            var d = a.Duration.HasTimeSpan ? a.Duration.TimeSpan.TotalSeconds : 0;
            var forever = a.RepeatBehavior == RepeatBehavior.Forever;
            double p = 1;
            ended = !forever && d <= 0;
            if (d > 0)
            {
                var span = a.AutoReverse ? 2 * d : d;
                ended = !forever && local >= span;
                local = forever ? local % span : Math.Min(local, span);
                p = local <= d ? local / d : 2 - local / d;
            }
            switch (a)
            {
                case DoubleAnimation da:
                    var from = da.From ?? (double)t.From;
                    var to = da.To ?? from;
                    return from + (to - from) * Ease(da.EasingFunction, p);
                case ColorAnimation ca:
                    var c0 = ca.From ?? (Color)t.From;
                    var c1 = ca.To ?? c0;
                    var e = Ease(ca.EasingFunction, p);
                    byte Mix(byte x, byte y) => (byte)Math.Round(x + (y - x) * e);
                    return Color.FromArgb(Mix(c0.A, c1.A), Mix(c0.R, c1.R), Mix(c0.G, c1.G), Mix(c0.B, c1.B));
                case RectAnimation ra:
                    var r0 = ra.From ?? (Rect)t.From;
                    var r1 = ra.To ?? r0;
                    var k = Ease(ra.EasingFunction, p);
                    return new Rect(r0.X + (r1.X - r0.X) * k, r0.Y + (r1.Y - r0.Y) * k, r0.Width + (r1.Width - r0.Width) * k, r0.Height + (r1.Height - r0.Height) * k);
                default:
                    throw new NotSupportedException(a.GetType().Name + " cannot be recorded");
            }
        }

        private static double Ease(IEasingFunction f, double p) => f?.Ease(p) ?? p;
    }
}
