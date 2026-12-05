using System;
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
    }
}
