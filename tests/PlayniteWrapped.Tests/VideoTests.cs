using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using PlayniteWrapped.UI;
using Xunit;

namespace PlayniteWrapped.Tests
{
    [Collection("Anim.Recorder")] // shared: an export makes Perf report High
    public class VideoTests
    {
        private static void Recording(Action<AnimRecorder> a)
        {
            Exception error = null;
            var t = new Thread(() =>
            {
                var rec = new AnimRecorder();
                Anim.Recorder = rec;
                try { a(rec); } catch (Exception e) { error = e; } finally { Anim.Recorder = null; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw error;
        }

        [Fact]
        public void A_recorded_animation_follows_the_frame_clock_not_real_time()
        {
            Recording(rec =>
            {
                var move = new TranslateTransform();
                rec.Seek(1.0);
                move.Restart(TranslateTransform.YProperty, Anim.To(40, 0, 1000, 500, Anim.Linear));
                rec.Seek(1.4);
                Assert.Equal(0, move.Y); // still waiting for its delay
                rec.Seek(2.0);
                Assert.Equal(20, move.Y, 3);
                rec.Seek(9.0);
                Assert.Equal(0, move.Y, 3); // holds its end
            });
        }

        [Fact]
        public void A_frame_is_drawn_again_only_when_something_moved_since_the_last_one()
        {
            Recording(rec =>
            {
                var move = new TranslateTransform();
                move.Restart(TranslateTransform.YProperty, Anim.To(0, 100, 1000, 500, Anim.Linear));
                Assert.True(rec.Moved); // a new animation
                rec.Seek(0.1);
                rec.MarkDrawn();
                rec.Seek(0.4);
                Assert.False(rec.Moved); // still waiting for its delay
                rec.Seek(1.0);
                Assert.True(rec.Moved);
                rec.MarkDrawn();
                rec.Seek(1.0000001);
                Assert.False(rec.Moved); // below what a pixel shows
                rec.Seek(2.0);
                Assert.True(rec.Moved); // reaches its end
                rec.MarkDrawn();
                rec.Seek(3.0);
                Assert.False(rec.Moved); // holds it
            });
        }

        [Fact]
        public void Restarting_a_property_replaces_its_recorded_animation()
        {
            Recording(rec =>
            {
                var move = new TranslateTransform();
                move.Restart(TranslateTransform.XProperty, Anim.To(0, 100, 1000, 0, Anim.Linear));
                rec.Seek(0.5);
                move.Restart(TranslateTransform.XProperty, Anim.To(0, -10, 1000, 0, Anim.Linear));
                rec.Seek(1.5);
                Assert.Equal(-10, move.X, 3);
            });
        }

        [Fact]
        public void A_color_animation_without_start_value_starts_from_the_current_color()
        {
            Recording(rec =>
            {
                var stop = new GradientStop(Color.FromRgb(0, 0, 0), 0);
                stop.BeginAnimation(GradientStop.ColorProperty, null);
                Anim.Play(stop, GradientStop.ColorProperty, new ColorAnimation(Color.FromRgb(200, 100, 0), TimeSpan.FromSeconds(1)) { EasingFunction = Anim.Linear }, restart: false);
                rec.Seek(0.5);
                Assert.Equal(Color.FromRgb(100, 50, 0), stop.Color);
            });
        }

        [Fact]
        public void A_rect_animation_is_recorded()
        {
            // The Gantt slide uncovers its bars with one growing clip.
            Recording(rec =>
            {
                var clip = new RectangleGeometry(new System.Windows.Rect(0, 0, 100, 50));
                clip.Restart(RectangleGeometry.RectProperty, new RectAnimation(new System.Windows.Rect(0, 0, 300, 50), TimeSpan.FromSeconds(1)) { EasingFunction = Anim.Linear });
                rec.Seek(0.5);
                Assert.Equal(200, clip.Rect.Width, 3);
            });
        }

        [Fact]
        public void A_key_frame_animation_is_recorded()
        {
            // The play periods list scrolls with the reveal through linear key frames (issue #14).
            Recording(rec =>
            {
                var scroll = new TranslateTransform();
                var follow = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(3) };
                follow.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                follow.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1))));
                follow.KeyFrames.Add(new LinearDoubleKeyFrame(-100, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2))));
                scroll.Restart(TranslateTransform.YProperty, follow);
                rec.Seek(0.5);
                Assert.Equal(0, scroll.Y, 3);
                rec.Seek(1.5);
                Assert.Equal(-50, scroll.Y, 3);
                rec.Seek(2.5);
                Assert.Equal(-100, scroll.Y, 3); // holds the last key frame
            });
        }

        [Fact]
        public void A_looping_animation_keeps_looping()
        {
            Recording(rec =>
            {
                var move = new TranslateTransform();
                move.Restart(TranslateTransform.XProperty, new DoubleAnimation(0, 10, TimeSpan.FromSeconds(1)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                rec.Seek(2.5); // second loop, halfway up
                Assert.Equal(5, move.X, 3);
                rec.Seek(3.75); // second loop, on the way back
                Assert.Equal(2.5, move.X, 3);
            });
        }

        private static void Sta(Action a) => Recording(_ => a());

        private static BitmapSource Solid(Color c, int w = 32, int h = 18)
        {
            var px = new byte[w * h * 4];
            for (var i = 0; i < px.Length; i += 4) { px[i] = c.B; px[i + 1] = c.G; px[i + 2] = c.R; px[i + 3] = 255; }
            return BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
        }

        [Fact]
        public void A_gif_keeps_every_frame_and_loops()
        {
            Sta(() =>
            {
                var path = Path.GetTempFileName();
                using (var gif = new GifWriter(path, 12)) { gif.Write(Solid(Colors.Red)); gif.Write(Solid(Colors.Blue)); }
                var bytes = File.ReadAllBytes(path);
                File.Delete(path);
                Assert.Equal("GIF89a", Encoding.ASCII.GetString(bytes, 0, 6));
                Assert.Contains("NETSCAPE2.0", Encoding.ASCII.GetString(bytes));
                var frames = new GifBitmapDecoder(new MemoryStream(bytes), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
                Assert.Equal(2, frames.Count);
                var px = new byte[4];
                new FormatConvertedBitmap(frames[1], PixelFormats.Bgra32, null, 0).CopyPixels(new System.Windows.Int32Rect(5, 5, 1, 1), px, 4, 0);
                Assert.Equal(new byte[] { 255, 0, 0, 255 }, px); // BGRA blue
            });
        }

        [Fact]
        public void An_mp4_is_encoded_by_windows()
        {
            Sta(() =>
            {
                if (!Mp4Writer.Available) return; // Windows "N" without the media pack: the export offers GIF only
                var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".mp4");
                using (var mp4 = new Mp4Writer(path, 64, 64, 30))
                    for (var i = 0; i < 30; i++) mp4.Write(Solid(i < 15 ? Colors.Red : Colors.Blue, 64, 64));
                var bytes = File.ReadAllBytes(path);
                File.Delete(path);
                Assert.Equal("ftyp", Encoding.ASCII.GetString(bytes, 4, 4));
                Assert.True(bytes.Length > 1000);
            });
        }

        [Fact]
        public void An_mp4_carries_the_soundtrack()
        {
            Sta(() =>
            {
                if (!Mp4Writer.Available) return;
                var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".mp4");
                var mix = new AudioMix(1);
                mix.AddEffect(Synth.Effect(Sfx.Reveal), Synth.EffectRate, 0.1, 1);
                using (var mp4 = new Mp4Writer(path, 64, 64, 30, audio: true))
                    for (var i = 0; i < 30; i++)
                    {
                        mp4.Write(Solid(Colors.Red, 64, 64));
                        mp4.WriteAudio(mix.Pcm16(i / 30.0, (i + 1) / 30.0));
                    }
                var back = Mp4Writer.ReadAudio(path, 10, out var channels, out var rate);
                File.Delete(path);
                Assert.Equal(2, channels);
                Assert.Equal(AudioMix.Rate, rate);
                Assert.InRange(back.Length / 2.0 / rate, 0.9, 1.1);
                Assert.True(back.Max(Math.Abs) > 0.05f, "the reveal can be heard");
            });
        }

        [Fact]
        public void A_generated_wav_reads_back_at_its_own_rate()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".wav");
            File.WriteAllBytes(path, Synth.Wav(Synth.Effect(Sfx.Turn), Synth.EffectRate));
            var back = Mp4Writer.ReadAudio(path, 10, out var channels, out var rate);
            File.Delete(path);
            Assert.Equal(Synth.EffectRate, rate);
            Assert.Equal(Synth.Effect(Sfx.Turn).Length, back.Length / channels);
        }

        [Fact]
        public void An_effect_lands_at_its_time_and_volume()
        {
            var mix = new AudioMix(2);
            var fx = new[] { 1f, 0.5f };
            mix.AddEffect(fx, AudioMix.Rate, 1.0, 0.5);
            var pcm = mix.Samples;
            var at = AudioMix.Rate * 2; // stereo frame of 1.0 s
            Assert.Equal(0f, pcm[at - 2]);
            Assert.Equal(0.5, pcm[at], 3);
            Assert.Equal(0.5, pcm[at + 1], 3); // mono on both channels
            Assert.Equal(0.25, pcm[at + 2], 3);
        }

        [Fact]
        public void Music_loops_and_fades_out_after_its_end()
        {
            var mix = new AudioMix(4);
            var loop = Enumerable.Repeat(1f, AudioMix.Rate / 10).ToArray(); // 0.1 s of full level
            mix.AddMusic(loop, 1, AudioMix.Rate, 0, 2, 1, fadeIn: false);
            double At(double s) => mix.Samples[2 * (int)(s * AudioMix.Rate)];
            Assert.Equal(1, At(1.55), 2); // looped
            Assert.Equal(0.5, At(2 + AudioMix.FadeSeconds / 2), 2);
            Assert.Equal(0, At(3.5));
        }

        [Fact]
        public void Pcm16_clips_instead_of_wrapping()
        {
            var mix = new AudioMix(1);
            mix.AddEffect(new[] { 3f }, AudioMix.Rate, 0, 1);
            var pcm = mix.Pcm16(0, 0.001);
            Assert.Equal(short.MaxValue, BitConverter.ToInt16(pcm, 0));
        }
    }
}
