using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PlayniteWrapped.UI
{
    /// <summary>Receives a video's frames, all the same size, one after the other.</summary>
    public interface IFrameWriter : IDisposable
    {
        void Write(BitmapSource frame);
    }

    /// <summary>
    /// GIF that loops; a frame rate below 1 makes a slideshow. WPF's encoder writes one image per file without timing, so each frame is
    /// encoded alone (with its own 256-colour palette) and its image block copied here with a delay.
    /// </summary>
    public sealed class GifWriter : IFrameWriter
    {
        private static readonly byte[] Loop = { 0x21, 0xFF, 0x0B, (byte)'N', (byte)'E', (byte)'T', (byte)'S', (byte)'C', (byte)'A', (byte)'P', (byte)'E', (byte)'2', (byte)'.', (byte)'0', 3, 1, 0, 0, 0 };
        private readonly Stream file;
        private readonly double fps;
        private int count;

        public GifWriter(string path, double fps)
        {
            file = File.Create(path);
            this.fps = fps;
        }

        public void Write(BitmapSource frame)
        {
            var encoder = new GifBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(frame, PixelFormats.Indexed8, new BitmapPalette(frame, 256), 0)));
            byte[] g;
            using (var ms = new MemoryStream()) { encoder.Save(ms); g = ms.ToArray(); }

            var flags = g[10];
            var table = (flags & 0x80) != 0 ? 3 << ((flags & 7) + 1) : 0;
            if (count == 0)
            {
                Put((byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a');
                file.Write(g, 6, 4); // width and height
                Put(0, 0, 0);       // no global palette: each frame brings its own
                file.Write(Loop, 0, Loop.Length);
            }
            var pos = 13 + table;
            while (g[pos] == 0x21) { pos += 2; while (g[pos] != 0) pos += g[pos] + 1; pos++; } // WPF's own extensions

            // Delays are in hundredths: spread the rounding so 12 fps stays 12 fps on average.
            var delay = (int)Math.Round((count + 1) * 100.0 / fps) - (int)Math.Round(count * 100.0 / fps);
            Put(0x21, 0xF9, 4, 0, (byte)delay, (byte)(delay >> 8), 0, 0);

            var descriptor = new byte[10];
            Array.Copy(g, pos, descriptor, 0, 10);
            pos += 10;
            var local = (descriptor[9] & 0x80) != 0;
            if (!local) descriptor[9] = (byte)((descriptor[9] & 0x40) | 0x80 | (flags & 7));
            file.Write(descriptor, 0, 10);
            if (!local) file.Write(g, 13, table);
            file.Write(g, pos, g.Length - 1 - pos); // palette if any, then the image data, without the trailer
            count++;
        }

        private void Put(params byte[] b) => file.Write(b, 0, b.Length);

        public void Dispose()
        {
            file.WriteByte(0x3B);
            file.Dispose();
        }
    }
}
