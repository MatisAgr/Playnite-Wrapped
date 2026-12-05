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
            // The soundtrack (MP4 only): the effects the slides play, caught at their time, over the music the story plays.
            // The louder of the two plays at 0.8 (headroom for an effect over the music), the other keeps the settings' balance: the live volumes are set
            // for speakers already turned up, and would leave a video near silent.
            var effectsGain = gif ? 0 : Audio.EffectsGain;
            var musicGain = gif ? 0 : Audio.MusicGain;
            var loudest = Math.Max(effectsGain, musicGain);
            if (loudest > 0) { effectsGain *= 0.8 / loudest; musicGain *= 0.8 / loudest; }
            var queued = new List<KeyValuePair<double, Sfx>>();
            var lastTick = double.MinValue;
            void Queue(Sfx kind, double delayMs)
            {
                var at = clock.Now + delayMs / 1000;
                if (kind == Sfx.Tick) { if (at - lastTick < 0.08) return; lastTick = at; } // as on screen: a count-up ticks, it does not buzz
                queued.Add(new KeyValuePair<double, Sfx>(at, kind));
            }
            // Recording is switched on only while export code runs: between frames Wrapped's own screens keep
            // animating and making sound, since the export runs in the background.
            void Recorded(Action a)
            {
                Anim.Recorder = clock;
                Audio.Silent = true;
                if (effectsGain > 0) Audio.Recording = Queue;
                try { a(); }
                finally { Anim.Recorder = null; Audio.Silent = false; Audio.Recording = null; }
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
            var mix = effectsGain > 0 || musicGain > 0 ? new AudioMix(total) : null;
            if (musicGain > 0) AddMusic(mix, slides, musicGain);
            var sounds = new Dictionary<Sfx, float[]>();
            double written = 0;

            var work = System.Diagnostics.Stopwatch.StartNew();
            var slice = System.Diagnostics.Stopwatch.StartNew();
            var frame = 0;
            var drawn = 0;
            var entered = true; // a slide was just added: its first frame is drawn whatever the clock says
            using (var writer = gif ? new GifWriter(path, rate) : (IFrameWriter)new Mp4Writer(path, bitmap.PixelWidth, bitmap.PixelHeight, fps, mix != null))
            {
                async Task Frame(double t, UIElement gone)
                {
                    cancel.ThrowIfCancellationRequested();
                    Recorded(() => clock.Seek(t));
                    if (gone != null) host.Children.Remove(gone);
                    // Drawing is most of the work: when nothing moved, the bitmap still holds this very frame.
                    if (entered || gone != null || clock.Moved)
                    {
                        stage.UpdateLayout();
                        bitmap.Render(stage); // the stage is opaque: no Clear needed
                        clock.MarkDrawn();
                        entered = false;
                        drawn++;
                    }
                    writer.Write(bitmap);
                    if (mix != null) WriteSound(t);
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

                // Effects due before t are final (a later one is never due earlier than the clock): mix them, write the sound up to t.
                void WriteSound(double t)
                {
                    foreach (var e in queued.Where(e => e.Key < t).ToList())
                    {
                        if (!sounds.ContainsKey(e.Value)) sounds[e.Value] = Synth.Effect(e.Value);
                        mix.AddEffect(sounds[e.Value], Synth.EffectRate, e.Key, effectsGain);
                        queued.Remove(e);
                    }
                    ((Mp4Writer)writer).WriteAudio(mix.Pcm16(written, t));
                    written = t;
                }

                double start = 0;
                UIElement leaving = null;
                foreach (var slide in slides)
                {
                    var el = (UIElement)slide;
                    var from = leaving;
                    queued.RemoveAll(e => e.Key >= start); // the slide left drops its late sounds, as Audio.CancelPending does
                    if (effectsGain > 0) queued.Add(new KeyValuePair<double, Sfx>(start, Sfx.Turn));
                    Recorded(() =>
                    {
                        clock.Seek(start);
                        if (from != null) Anim.SlideOut(from, TransitionSeconds * 1000, () => { });
                        HideButtons(el); // nothing to click in a video
                        host.Children.Add(el);
                        backdrop.Show(slide.Featured);
                        slide.PlayIn();
                    });
                    entered = true;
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
                if (mix != null) WriteSound(total);
            }
            Playnite.SDK.LogManager.GetLogger().Info($"Video export: {frame} frames ({drawn} drawn) in {work.ElapsedMilliseconds} ms of work");
        }

        /// <summary>The music each slide plays on screen, from its start for each change of track, cross-faded as live.</summary>
        private static void AddMusic(AudioMix mix, IList<ISlide> slides, double gain)
        {
            string current = null, lastGame = Audio.LastTrack;
            double from = 0, at = 0;
            void Add(double to)
            {
                if (current == null) return;
                float[] samples; int channels, rate;
                try { samples = Mp4Writer.ReadAudio(current, to - from + AudioMix.FadeSeconds, out channels, out rate); }
                catch (Exception e)
                {
                    Playnite.SDK.LogManager.GetLogger().Warn(e, "Video export: cannot read " + current);
                    return;
                }
                mix.AddMusic(samples, channels, rate, from, to, gain, true);
            }
            foreach (var slide in slides)
            {
                var track = Audio.VideoTrack(slide, current, ref lastGame);
                if (track != current) { Add(at); current = track; from = at; }
                at += slide.Duration.TotalSeconds;
            }
            Add(at);
        }

        private static void HideButtons(DependencyObject d)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>())
                if (child is ButtonBase b) b.Visibility = Visibility.Hidden; else HideButtons(child);
        }
    }
}
