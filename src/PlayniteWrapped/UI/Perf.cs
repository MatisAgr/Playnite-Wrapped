using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace PlayniteWrapped.UI
{
    /// <summary>Auto: Low when Playnite draws without the graphics card, else High, one level less each time the home screen turns out jerky.</summary>
    public enum GraphicsMode { Auto, High, Medium, Low }

    /// <summary>How much Wrapped asks of the PC, from the settings. A video or image export always gets High.</summary>
    public static class Perf
    {
        public const double SlowFrameMs = 45; // under 22 frames a second: a TV at 24 Hz is not a slow PC
        private static GraphicsMode level = GraphicsMode.High;
        private static GraphicsMode measured = GraphicsMode.High; // what this PC holds, kept while Playnite runs
        private static bool exporting;

        /// <summary>High, Medium or Low: never Auto.</summary>
        public static GraphicsMode Level => exporting || Anim.Recorder != null ? GraphicsMode.High : level;

        /// <summary>The background drifts and zooms slowly: the whole screen is drawn again at every frame.</summary>
        public static bool MovingBackground => Level == GraphicsMode.High;
        /// <summary>Walls of covers fade out at their edges.</summary>
        public static bool Fades => Level == GraphicsMode.High;
        /// <summary>Trailers go full quality on the whole screen (up to 120 MB to download instead of 15 to 25).</summary>
        public static bool FullTrailers => Level == GraphicsMode.High;
        public static bool Shadows => Level != GraphicsMode.Low;
        /// <summary>Elements slide and grow into place, numbers count up; otherwise they only fade in.</summary>
        public static bool Motion => Level != GraphicsMode.Low;
        public static bool Trailers => Level != GraphicsMode.Low;

        /// <summary>The width a cover or a picture is decoded at: all of it, three quarters or half.</summary>
        public static int Pixels(int full) => full * (Level == GraphicsMode.High ? 4 : Level == GraphicsMode.Medium ? 3 : 2) / 4;

        /// <summary>Frames a second the animations are limited to; 0 follows the screen.</summary>
        public static int FrameRate { get; private set; }

        public static void Apply(WrappedSettings s)
        {
            FrameRate = Math.Max(0, s.FrameRate);
            level = Pick(s.Graphics, NoGraphicsCard, measured);
        }

        public static GraphicsMode Pick(GraphicsMode mode, bool noGraphicsCard, GraphicsMode measured) =>
            mode != GraphicsMode.Auto ? mode : noGraphicsCard ? GraphicsMode.Low : measured;

        /// <summary>Builds something to export with the full graphics, whatever the level on screen.</summary>
        public static T Export<T>(Func<T> make)
        {
            exporting = true;
            try { return make(); }
            finally { exporting = false; }
        }

        /// <summary>The processor draws everything: no usable card, or hardware acceleration turned off in Playnite.</summary>
        private static bool NoGraphicsCard => RenderCapability.Tier >> 16 < 2 || RenderOptions.ProcessRenderMode == RenderMode.SoftwareOnly;

        /// <summary>The typical frame (the median: a few hiccups while images load do not count) is too long.</summary>
        public static bool IsSlow(IReadOnlyCollection<double> frameMs) =>
            frameMs.Count > 0 && frameMs.OrderBy(x => x).ElementAt(frameMs.Count / 2) > SlowFrameMs;

        /// <summary>In Auto, times the screen for a second and a half; when it is jerky, goes one level down and times it again.</summary>
        public static void Watch(WrappedSettings s, Action lowered)
        {
            if (s.Graphics != GraphicsMode.Auto || level == GraphicsMode.Low) return;
            var frames = new List<double>();
            var clock = Stopwatch.StartNew();
            double last = 0;
            var shown = TimeSpan.MinValue;
            EventHandler tick = null;
            tick = (_, e) =>
            {
                var at = ((RenderingEventArgs)e).RenderingTime;
                if (at == shown) return; // raised twice for one frame
                shown = at;
                var now = clock.Elapsed.TotalMilliseconds;
                frames.Add(now - last);
                last = now;
                if (now < 1500) return;
                CompositionTarget.Rendering -= tick;
                if (s.Graphics != GraphicsMode.Auto || !IsSlow(frames)) return;
                measured = level == GraphicsMode.High ? GraphicsMode.Medium : GraphicsMode.Low;
                Playnite.SDK.LogManager.GetLogger().Info($"Wrapped: {frames.Count * 1000 / now:0} frames a second on the home screen, {measured} graphics from now on");
                Apply(s);
                lowered();
                Watch(s, lowered);
            };
            CompositionTarget.Rendering += tick;
        }

        /// <summary>
        /// Draws an element that does not change (a cover and its soft shadow) once, at its size on screen, then moves that picture:
        /// a live shadow is computed again at every frame. Off screen (exports) it is drawn directly.
        /// </summary>
        public static T Still<T>(T e) where T : FrameworkElement
        {
            e.Loaded += (_, __) =>
            {
                var window = Window.GetWindow(e);
                if (window == null) return;
                e.CacheMode = new BitmapCache(Math.Min(window.ActualWidth / 1920, window.ActualHeight / 1080) * VisualTreeHelper.GetDpi(e).DpiScaleX);
            };
            return e;
        }
    }
}
