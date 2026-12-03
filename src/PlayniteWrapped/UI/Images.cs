using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace PlayniteWrapped.UI
{
    public static class Images
    {
        /// <summary>Decoded at the size it is shown; null when missing or unreadable.</summary>
        public static BitmapSource Load(string path, int decodeWidth)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try
            {
                var isUrl = path.StartsWith("http", StringComparison.OrdinalIgnoreCase);
                if (!isUrl && !File.Exists(path)) return null;
                var img = new BitmapImage();
                img.BeginInit();
                img.UriSource = new Uri(path, UriKind.Absolute);
                img.DecodePixelWidth = decodeWidth;
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                img.EndInit();
                if (img.CanFreeze) img.Freeze();
                return img;
            }
            catch (Exception) { return null; }
        }

        /// <summary>Blurs once into a small bitmap, so no live BlurEffect runs while animating.</summary>
        public static BitmapSource Blur(BitmapSource src, int width = 160, double radius = 14)
        {
            if (src == null) return null;
            var height = (int)Math.Round(width * src.PixelHeight / (double)src.PixelWidth);
            var image = new Image { Source = src, Stretch = Stretch.UniformToFill, Width = width, Height = height, Effect = new BlurEffect { Radius = radius, KernelType = KernelType.Gaussian } };
            // Bleed past the edges so the blur does not darken the borders.
            var host = new Grid { Width = width, Height = height, ClipToBounds = true };
            image.Margin = new Thickness(-radius);
            image.Width = width + 2 * radius; image.Height = height + 2 * radius;
            host.Children.Add(image);
            host.Measure(new Size(width, height));
            host.Arrange(new Rect(0, 0, width, height));
            var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(host);
            rtb.Freeze();
            return rtb;
        }
    }
}
