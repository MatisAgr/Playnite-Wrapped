using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.UI
{
    /// <summary>Per-game decoded artwork, computed once per window session.</summary>
    public static class ArtCache
    {
        private static readonly Dictionary<Guid, BitmapSource> covers = new Dictionary<Guid, BitmapSource>();
        private static readonly Dictionary<Guid, BitmapSource> backdrops = new Dictionary<Guid, BitmapSource>();
        private static readonly Dictionary<Guid, Color> accents = new Dictionary<Guid, Color>();

        public static void Clear() { covers.Clear(); backdrops.Clear(); accents.Clear(); }

        public static BitmapSource Cover(GameInfo g) => Memo(covers, g, () => Images.Load(g.CoverPath, 600));

        /// <summary>Decodes covers on background threads, so the slides that show many do not stall the screen.</summary>
        public static async Task Prefetch(IEnumerable<GameInfo> games)
        {
            // Web covers stay for the UI thread: a downloading BitmapImage cannot be frozen and handed over.
            var todo = games.Where(g => g?.CoverPath != null && !g.CoverPath.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !covers.ContainsKey(g.Id))
                .GroupBy(g => g.Id).Select(x => x.First()).ToList();
            var loaded = await Task.Run(() => todo.AsParallel().Select(g => new KeyValuePair<Guid, BitmapSource>(g.Id, Images.Load(g.CoverPath, 600))).ToList());
            foreach (var kv in loaded) covers[kv.Key] = kv.Value;
        }

        private static BitmapSource Art(GameInfo g) => Images.Load(g.BackgroundPath, 320) ?? Images.Load(g.CoverPath, 320);

        public static BitmapSource Backdrop(GameInfo g) => Memo(backdrops, g, () => Images.Blur(Art(g)));

        public static Color Accent(GameInfo g) => g == null ? ColorExtractor.Fallback : Memo(accents, g, () => ColorExtractor.Dominant(Art(g)));

        private static T Memo<T>(Dictionary<Guid, T> d, GameInfo g, Func<T> make)
        {
            if (g == null) return default(T);
            if (!d.TryGetValue(g.Id, out var v)) d[g.Id] = v = make();
            return v;
        }

        /// <summary>The cover, or a gradient from the game's colour to near-black when it has none (deleted or no art).</summary>
        public static Brush CoverBrush(GameInfo g)
        {
            var cover = g == null ? null : Cover(g);
            if (cover != null) return new ImageBrush(cover) { Stretch = Stretch.UniformToFill };
            var accent = Accent(g);
            return new LinearGradientBrush(accent, Color.FromRgb(0x0B, 0x0B, 0x12), 60);
        }

        public static Color Mix(Color a, Color b, double t, byte alpha = 255) => Color.FromArgb(alpha,
            (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
    }
}
