using System;
using System.IO;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PlayniteWrapped.UI;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class ShareCardExporterTests
    {
        private static void Sta(Action a)
        {
            Exception error = null;
            var t = new Thread(() => { try { a(); } catch (Exception e) { error = e; } });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw error;
        }

        [Fact]
        public void Renders_card_at_story_size()
        {
            Sta(() =>
            {
                var img = ShareCardExporter.Render(new Border { Width = 200, Height = 300, Background = Brushes.Red });
                Assert.Equal(1080, img.PixelWidth);
                Assert.Equal(1920, img.PixelHeight);
                var px = new byte[4];
                new CroppedBitmap(img, new System.Windows.Int32Rect(540, 960, 1, 1)).CopyPixels(px, 4, 0);
                Assert.Equal(new byte[] { 0, 0, 255, 255 }, px); // BGRA red
            });
        }

        [Fact]
        public void Renders_at_twice_the_layout_size_for_a_sharp_export()
        {
            Sta(() =>
            {
                var img = ShareCardExporter.Render(new Border { Background = Brushes.Red }, 1080, 2400, 2);
                Assert.Equal(2160, img.PixelWidth);
                Assert.Equal(4800, img.PixelHeight);
                var px = new byte[4];
                new CroppedBitmap(img, new System.Windows.Int32Rect(2150, 4790, 1, 1)).CopyPixels(px, 4, 0);
                Assert.Equal(new byte[] { 0, 0, 255, 255 }, px); // the layout fills the whole bitmap
            });
        }

        [Fact]
        public void Renders_the_720p_setting_without_losing_a_pixel()
        {
            Sta(() =>
            {
                var img = ShareCardExporter.Render(new Border { Background = Brushes.Red }, 1080, 2400, 720 / 1080.0);
                Assert.Equal(720, img.PixelWidth);
                Assert.Equal(1600, img.PixelHeight);
            });
        }

        [Fact]
        public void Tries_once_more_when_memory_runs_out_then_gives_up()
        {
            var calls = 0;
            ShareCardExporter.RetryWithFreedMemory(() => { if (++calls == 1) throw new OutOfMemoryException(); });
            Assert.Equal(2, calls);

            calls = 0;
            Assert.Throws<OutOfMemoryException>(() => ShareCardExporter.RetryWithFreedMemory(() => { calls++; throw new OutOfMemoryException(); }));
            Assert.Equal(2, calls);
        }

        [Fact]
        public void Saves_a_png_file()
        {
            Sta(() =>
            {
                var path = Path.Combine(Path.GetTempPath(), "pw-card-" + Guid.NewGuid().ToString("N") + ".png");
                try
                {
                    ShareCardExporter.SavePng(ShareCardExporter.Render(new Border { Background = Brushes.Red }, 10, 10), path);
                    var head = new byte[4];
                    using (var f = File.OpenRead(path)) f.Read(head, 0, 4);
                    Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, head);
                }
                finally { File.Delete(path); }
            });
        }
    }
}
