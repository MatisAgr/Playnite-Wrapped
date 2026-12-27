using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PlayniteWrapped.UI
{
    public static class ShareCardExporter
    {
        /// <summary>Lays the card out off-screen at the given size and renders it at <paramref name="scale"/> times that many pixels.</summary>
        public static BitmapSource Render(FrameworkElement card, int width = 1080, int height = 1920, double scale = 1)
        {
            card.Measure(new Size(width, height));
            card.Arrange(new Rect(0, 0, width, height));
            card.UpdateLayout();
            var rtb = new RenderTargetBitmap((int)Math.Round(width * scale), (int)Math.Round(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            rtb.Render(card);
            rtb.Freeze();
            return rtb;
        }

        /// <summary>Makes the image; when memory runs out, frees what Wrapped keeps and tries once more. Playnite is a 32-bit process, so a 40 MB bitmap may not fit whatever the PC's RAM.</summary>
        public static void RetryWithFreedMemory(Action make)
        {
            try { make(); return; }
            catch (OutOfMemoryException e)
            {
                Playnite.SDK.LogManager.GetLogger().Warn(e, "Wrapped: not enough memory for the image, freeing some and trying again");
            }
            ArtCache.Clear(); // covers load again from disk when needed
            // WPF bitmaps only give their memory back once finalized.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            make();
        }

        public static void SavePng(BitmapSource img, string path)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(img));
            using (var f = File.Create(path)) encoder.Save(f);
        }
    }
}
