using System.Windows.Media;
using System.Windows.Media.Imaging;
using PlayniteWrapped.UI;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class ColorExtractorTests
    {
        private static BitmapSource Fill(int coloredRows, Color c)
        {
            const int size = 64;
            var pixels = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var i = (y * size + x) * 4;
                    var px = y < coloredRows ? c : Color.FromRgb(128, 128, 128);
                    pixels[i] = px.B; pixels[i + 1] = px.G; pixels[i + 2] = px.R; pixels[i + 3] = 255;
                }
            return BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        }

        [Fact]
        public void Dominant_finds_the_saturated_color()
        {
            var c = ColorExtractor.Dominant(Fill(48, Color.FromRgb(0xE5, 0x39, 0x35)));
            Assert.True(c.R > 180 && c.G < 90, c.ToString());
        }

        [Fact]
        public void Gray_image_falls_back_to_default_accent()
        {
            Assert.Equal(ColorExtractor.Fallback, ColorExtractor.Dominant(Fill(0, Colors.Black)));
        }
    }
}
