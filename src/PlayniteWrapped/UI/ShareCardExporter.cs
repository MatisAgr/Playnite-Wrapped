using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PlayniteWrapped.UI
{
    public static class ShareCardExporter
    {
        /// <summary>Lays the card out off-screen at the given size and renders it at 96 DPI.</summary>
        public static BitmapSource Render(FrameworkElement card, int width = 1080, int height = 1920)
        {
            card.Measure(new Size(width, height));
            card.Arrange(new Rect(0, 0, width, height));
            card.UpdateLayout();
            var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(card);
            rtb.Freeze();
            return rtb;
        }

        public static void SavePng(BitmapSource img, string path)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(img));
            using (var f = File.Create(path)) encoder.Save(f);
        }
    }
}
