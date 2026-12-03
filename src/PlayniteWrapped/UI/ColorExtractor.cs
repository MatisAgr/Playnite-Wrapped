using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PlayniteWrapped.UI
{
    public static class ColorExtractor
    {
        public static readonly Color Fallback = Color.FromRgb(0x7C, 0x4D, 0xFF);
        private const int Buckets = 24;

        /// <summary>Most weighted saturated hue of the image, averaged; <see cref="Fallback"/> if none.</summary>
        public static Color Dominant(BitmapSource img)
        {
            if (img == null) return Fallback;
            var scaled = new TransformedBitmap(img, new ScaleTransform(32.0 / img.PixelWidth, 32.0 / img.PixelHeight));
            var bgra = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
            int w = bgra.PixelWidth, h = bgra.PixelHeight;
            var px = new byte[w * h * 4];
            bgra.CopyPixels(px, w * 4, 0);

            var weight = new double[Buckets];
            var r = new double[Buckets]; var g = new double[Buckets]; var b = new double[Buckets];
            for (var i = 0; i < px.Length; i += 4)
            {
                double bb = px[i] / 255.0, gg = px[i + 1] / 255.0, rr = px[i + 2] / 255.0;
                double max = Math.Max(rr, Math.Max(gg, bb)), min = Math.Min(rr, Math.Min(gg, bb));
                double l = (max + min) / 2, d = max - min;
                if (d == 0 || l < 0.15 || l > 0.9) continue;
                double s = d / (1 - Math.Abs(2 * l - 1));
                if (s < 0.2) continue;
                double hue = max == rr ? ((gg - bb) / d + 6) % 6 : max == gg ? (bb - rr) / d + 2 : (rr - gg) / d + 4;
                var k = (int)(hue / 6 * Buckets) % Buckets;
                weight[k] += s; r[k] += rr * s; g[k] += gg * s; b[k] += bb * s;
            }

            var best = 0;
            for (var k = 1; k < Buckets; k++) if (weight[k] > weight[best]) best = k;
            if (weight[best] == 0) return Fallback;
            var wt = weight[best];
            return Color.FromRgb((byte)(r[best] / wt * 255), (byte)(g[best] / wt * 255), (byte)(b[best] / wt * 255));
        }
    }
}
