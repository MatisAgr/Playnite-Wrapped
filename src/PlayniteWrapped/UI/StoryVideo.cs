using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// Plays the story off screen and renders it frame by frame: an MP4 at the chosen size and frame rate, or a GIF slideshow at
    /// 960×540 with one still per slide, taken once its animations have settled.
    /// </summary>
    public static class StoryVideo
    {
        private const double TransitionSeconds = 0.32, GifSlideSeconds = 3;

        public static async Task Export(IEnumerable<ISlide> story, WrappedReport report, LibraryView lib, string path,
            int height, int fps, IProgress<double> progress, CancellationToken cancel)
        {
            var gif = path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase);
            if (!new[] { 720, 1080, 1440, 2160 }.Contains(height)) height = 1080; // a hand-edited settings file
            if (!new[] { 24, 30, 60 }.Contains(fps)) fps = 30;
            var rate = gif ? 1 / GifSlideSeconds : fps;
            var scale = gif ? 0.5 : height / 1080.0;
            var clock = new AnimRecorder();
            // Recording is switched on only while export code runs: between frames Wrapped's own screens keep
            // animating and making sound, since the export runs in the background.
            void Recorded(Action a)
            {
                Anim.Recorder = clock;
                Audio.Silent = true;
                try { a(); }
                finally { Anim.Recorder = null; Audio.Silent = false; }
            }

            var slides = story.Where(s => s.HasData(report)).ToList();
            Recorded(() => { foreach (var s in slides) s.Bind(report, lib); });
            slides.RemoveAll(s => s.Blocking); // a slide waiting for an answer (the podium game) has no place in a video
            var total = slides.Sum(s => s.Duration.TotalSeconds);

            var stage = new Grid { Width = 1920, Height = 1080 };
            stage.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/PlayniteWrapped;component/UI/Theme.xaml") });
            stage.SetResourceReference(Panel.BackgroundProperty, "Ink");
            var backdrop = new Backdrop();
            var host = new Grid();
            stage.Children.Add(backdrop);
            stage.Children.Add(host);
            stage.Measure(new Size(1920, 1080));
            stage.Arrange(new Rect(0, 0, 1920, 1080));
            var bitmap = new RenderTargetBitmap((int)(1920 * scale), (int)(1080 * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);

            var work = System.Diagnostics.Stopwatch.StartNew();
            var slice = System.Diagnostics.Stopwatch.StartNew();
            var frame = 0;
            using (var writer = gif ? new GifWriter(path, rate) : (IFrameWriter)new Mp4Writer(path, bitmap.PixelWidth, bitmap.PixelHeight, fps))
            {
                async Task Frame(double t, UIElement gone)
                {
                    cancel.ThrowIfCancellationRequested();
                    Recorded(() => clock.Seek(t));
                    if (gone != null) host.Children.Remove(gone);
                    stage.UpdateLayout();
                    bitmap.Render(stage); // the stage is opaque: no Clear needed
                    writer.Write(bitmap);
                    progress?.Report(t / total);
                    frame++;
                    // Hand the thread back to Wrapped every few frames, not every frame: each hand-back waits for a screen refresh.
                    if (slice.ElapsedMilliseconds > 60)
                    {
                        work.Stop();
                        await Dispatcher.Yield(DispatcherPriority.Input);
                        work.Start();
                        slice.Restart();
                    }
                }

                double start = 0;
                UIElement leaving = null;
                foreach (var slide in slides)
                {
                    var el = (UIElement)slide;
                    var from = leaving;
                    Recorded(() =>
                    {
                        clock.Seek(start);
                        if (from != null) Anim.SlideOut(from, TransitionSeconds * 1000, () => { });
                        HideButtons(el); // nothing to click in a video
                        host.Children.Add(el);
                        backdrop.Show(slide.Featured);
                        slide.PlayIn();
                    });
                    var end = start + slide.Duration.TotalSeconds;
                    if (gif)
                    {
                        // The slide as it stands at the end of its time: every reveal and count-up has finished.
                        await Frame(end - 0.01, leaving);
                        leaving = null;
                    }
                    else
                        while (frame < Math.Round(end * rate))
                        {
                            var t = frame / rate;
                            var done = leaving != null && t >= start + TransitionSeconds;
                            await Frame(t, done ? leaving : null);
                            if (done) leaving = null;
                        }
                    if (leaving != null) host.Children.Remove(leaving);
                    leaving = el;
                    start = end;
                }
            }
            Playnite.SDK.LogManager.GetLogger().Info($"Video export: {frame} frames in {work.ElapsedMilliseconds} ms of work");
        }

        private static void HideButtons(DependencyObject d)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>())
                if (child is ButtonBase b) b.Visibility = Visibility.Hidden; else HideButtons(child);
        }
    }
}
