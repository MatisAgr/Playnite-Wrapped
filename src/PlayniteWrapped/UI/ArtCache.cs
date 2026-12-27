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
        // By game and decoded width: an export asks for full covers while the screen shows lighter ones.
        private static readonly Dictionary<KeyValuePair<Guid, int>, BitmapSource> covers = new Dictionary<KeyValuePair<Guid, int>, BitmapSource>();
        private static readonly Dictionary<Guid, BitmapSource> backdrops = new Dictionary<Guid, BitmapSource>();
        private static readonly Dictionary<Guid, Color> accents = new Dictionary<Guid, Color>();

        public static void Clear() { covers.Clear(); backdrops.Clear(); accents.Clear(); }

        private const int CoverPx = 600, ThumbPx = 300;
        /// <summary>Tiles up to this wide use the small copy (a quarter of the memory), still sharp on a 4K screen.</summary>
        public const double ThumbWidth = ThumbPx / 2;

        public static BitmapSource Cover(GameInfo g) => Cover(g, Perf.Pixels(CoverPx));

        private static BitmapSource Cover(GameInfo g, int px)
        {
            if (g == null) return null;
            var key = new KeyValuePair<Guid, int>(g.Id, px);
            if (!covers.TryGetValue(key, out var cover)) covers[key] = cover = Images.Load(g.CoverPath, px);
            return cover;
        }

        /// <summary>Decodes covers on background threads, so the slides that show many do not stall the screen.</summary>
        public static async Task Prefetch(IEnumerable<GameInfo> games, bool small)
        {
            var px = Perf.Pixels(small ? ThumbPx : CoverPx);
            // Web covers stay for the UI thread: a downloading BitmapImage cannot be frozen and handed over.
            var todo = games.Where(g => g?.CoverPath != null && !g.CoverPath.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !covers.ContainsKey(new KeyValuePair<Guid, int>(g.Id, px)))
                .GroupBy(g => g.Id).Select(x => x.First()).ToList();
            var loaded = await Task.Run(() => todo.AsParallel().Select(g => new KeyValuePair<Guid, BitmapSource>(g.Id, Images.Load(g.CoverPath, px))).ToList());
            foreach (var kv in loaded) covers[new KeyValuePair<Guid, int>(kv.Key, px)] = kv.Value;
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
        /// <param name="width">How wide it is drawn, on the 1920 stage.</param>
        public static Brush CoverBrush(GameInfo g, double width)
        {
            var cover = g == null ? null : Cover(g, Perf.Pixels(width <= ThumbWidth ? ThumbPx : CoverPx));
            if (cover != null) return new ImageBrush(cover) { Stretch = Stretch.UniformToFill };
            var accent = Accent(g);
            return new LinearGradientBrush(accent, Color.FromRgb(0x0B, 0x0B, 0x12), 60);
        }

        public static Color Mix(Color a, Color b, double t, byte alpha = 255) => Color.FromArgb(alpha,
            (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
    }
}
