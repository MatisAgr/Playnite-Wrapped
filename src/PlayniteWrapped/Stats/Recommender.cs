using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.Stats
{
    /// <summary>"Et si tu essayais…": the unplayed game most like the games you spend your hours on.</summary>
    public static class Recommender
    {
        public sealed class Pick
        {
            public GameInfo Game;
            public double Score;
            public IReadOnlyList<Guid> Because;
        }

        private const double TagWeight = 0.8, StudioWeight = 0.5;

        /// <summary>
        /// Each game becomes weighted features: genres, tags and developers, where an item's weight falls with its position
        /// (1, 1/2, 1/3…) since stores list the most relevant first, and with how common it is in the library
        /// ("Indie" says less than "Souls-like"). A candidate scores the sum, over played games,
        /// of similarity (weighted Jaccard) × log(1 + hours played).
        /// </summary>
        public static Pick Best(IEnumerable<GameInfo> candidates, IReadOnlyDictionary<GameInfo, double> playedSeconds, IReadOnlyCollection<GameInfo> library) =>
            Ranked(candidates, playedSeconds, library, 1).FirstOrDefault();

        /// <summary>The <paramref name="max"/> best picks, best first.</summary>
        public static IReadOnlyList<Pick> Ranked(IEnumerable<GameInfo> candidates, IReadOnlyDictionary<GameInfo, double> playedSeconds, IReadOnlyCollection<GameInfo> library, int max)
        {
            var df = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in library)
                foreach (var k in Features(g, null).Keys) { df.TryGetValue(k, out var n); df[k] = n + 1; }
            var rarity = df.ToDictionary(kv => kv.Key, kv => Math.Log(1 + library.Count / (double)kv.Value), StringComparer.OrdinalIgnoreCase);
            Func<GameInfo, Dictionary<string, double>> feat = g => Features(g, rarity);
            // The 40 most played games carry the taste; it keeps the picker fast on big libraries (one report per tile).
            var profile = playedSeconds.OrderByDescending(kv => kv.Value).Take(40).Select(kv => new { Game = kv.Key, Features = feat(kv.Key), Weight = Math.Log(1 + kv.Value / 3600) })
                .Where(x => x.Features.Count > 0).ToList();
            var picks = new List<Pick>();
            foreach (var c in candidates)
            {
                var f = feat(c);
                if (f.Count == 0) continue;
                var parts = profile.Select(p => new { p.Game, Value = Similarity(f, p.Features) * p.Weight }).Where(x => x.Value > 0)
                    .OrderByDescending(x => x.Value).ToList();
                if (parts.Count == 0) continue;
                picks.Add(new Pick { Game = c, Score = parts.Sum(x => x.Value), Because = parts.Take(2).Select(x => x.Game.Id).ToList() });
            }
            picks.Sort((a, b) => a == b ? 0 : Better(a, b) ? -1 : 1);
            return picks.Take(max).ToList();
        }

        private static bool Better(Pick a, Pick b)
        {
            if (Math.Abs(a.Score - b.Score) > 1e-9) return a.Score > b.Score;
            var sa = a.Game.Score ?? -1; var sb = b.Game.Score ?? -1;
            if (sa != sb) return sa > sb;
            return StringComparer.CurrentCultureIgnoreCase.Compare(a.Game.Name, b.Game.Name) < 0;
        }

        public static Dictionary<string, double> Features(GameInfo g, IReadOnlyDictionary<string, double> rarity)
        {
            var f = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            Add(f, "g:", g.Genres, 1);
            Add(f, "t:", g.Tags, TagWeight);
            Add(f, "d:", g.Developers, StudioWeight);
            if (rarity != null)
                foreach (var k in f.Keys.ToList()) f[k] *= rarity.TryGetValue(k, out var w) ? w : 1;
            return f;
        }

        private static void Add(Dictionary<string, double> f, string prefix, IReadOnlyList<string> items, double weight)
        {
            for (var i = 0; i < items.Count; i++)
                if (!string.IsNullOrWhiteSpace(items[i]) && !f.ContainsKey(prefix + items[i])) f[prefix + items[i]] = weight / (1 + i);
        }

        private static double Similarity(Dictionary<string, double> a, Dictionary<string, double> b)
        {
            double min = 0, max = 0;
            foreach (var kv in a) { b.TryGetValue(kv.Key, out var v); min += Math.Min(kv.Value, v); max += Math.Max(kv.Value, v); }
            foreach (var kv in b) if (!a.ContainsKey(kv.Key)) max += kv.Value;
            return max <= 0 ? 0 : min / max;
        }
    }
}
