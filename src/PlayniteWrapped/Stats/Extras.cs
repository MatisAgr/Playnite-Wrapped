using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.Stats
{
    /// <summary>Lot 2 stats: backlog, recommendation, studios, milestones, comebacks, generation, timeline.</summary>
    internal static class Extras
    {
        public static readonly int[] MilestoneHours = { 10, 50, 100, 200, 500, 1000 };
        private static readonly TimeSpan RecommendMax = TimeSpan.FromHours(1);
        private const int ComebackDaysYear = 180, ComebackDaysShort = 90;
        private const int AgeWhenPlayingOldest = 12;

        public static void Fill(WrappedReport r, IReadOnlyList<Session> all, List<Session> inPeriod, LibraryView lib, Func<Guid, bool> visible)
        {
            var mine = all.Where(s => visible(s.GameId)).ToList();
            var everSec = new Dictionary<Guid, double>();
            foreach (var s in mine) { everSec.TryGetValue(s.GameId, out var v); everSec[s.GameId] = v + s.Seconds; }

            BacklogAndRecommendation(r, lib, visible, everSec);
            Studios(r, inPeriod, lib);
            var crossed = CrossedIn(r.Period, mine, lib);
            r.Milestones = crossed.GroupBy(kv => kv.Value).OrderByDescending(g => g.Key)
                .Select(g => new Milestone { Hours = g.Key, Games = g.Select(kv => kv.Key).ToList() }).ToList();
            r.PreviousMilestoneCount = CrossedIn(r.Period.Previous(), mine, lib).Count;
            Comebacks(r, mine, lib);
            Generation(r, inPeriod, lib);
            r.Timeline = inPeriod.Where(s => lib.Find(s.GameId) != null).GroupBy(s => s.GameId)
                .Select(g => new TimelineEntry { GameId = g.Key, FirstLocal = g.Min(s => s.StartLocal) })
                .OrderBy(t => t.FirstLocal).ToList();
        }

        private static void BacklogAndRecommendation(WrappedReport r, LibraryView lib, Func<Guid, bool> visible, Dictionary<Guid, double> everSec)
        {
            var owned = lib.Values.Where(g => visible(g.Id) && !(g.AddedLocal.HasValue && g.AddedLocal.Value >= r.Period.End)).ToList();
            r.Backlog = owned.Where(g => !everSec.ContainsKey(g.Id) && g.Playtime == TimeSpan.Zero)
                .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).Select(g => g.Id).ToList();

            var shares = r.Genres.Where(x => x.Name != ShareItem.OtherKey).ToList();
            var played = new HashSet<Guid>(r.PlayedGames);
            var best = owned
                .Where(g => !played.Contains(g.Id))
                .Where(g => TimeSpan.FromSeconds(everSec.TryGetValue(g.Id, out var s) ? s : 0) < RecommendMax && g.Playtime < RecommendMax)
                .Select(g => new { Game = g, Match = shares.Where(x => g.Genres.Contains(x.Name, StringComparer.OrdinalIgnoreCase)).ToList() })
                .Where(x => x.Match.Count > 0)
                .OrderByDescending(x => x.Match.Sum(m => m.Fraction))
                .ThenByDescending(x => x.Game.Score ?? -1)
                .ThenBy(x => x.Game.Name, StringComparer.CurrentCultureIgnoreCase)
                .FirstOrDefault();
            r.Recommendation = best?.Game.Id;
            r.RecommendationGenre = best?.Match.OrderByDescending(m => m.Fraction).First();
        }

        private static void Studios(WrappedReport r, List<Session> inPeriod, LibraryView lib)
        {
            var devs = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            var pubs = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in inPeriod)
            {
                var g = lib.Find(s.GameId);
                if (g == null) continue;
                Distributions.Split(devs, g.Developers, s.Seconds);
                Distributions.Split(pubs, g.Publishers, s.Seconds);
            }
            r.Developers = Top3(devs);
            r.Publishers = Top3(pubs);
        }

        private static IReadOnlyList<ShareItem> Top3(Dictionary<string, double> map)
        {
            var sum = map.Values.Sum();
            return sum <= 0 ? Array.Empty<ShareItem>()
                : (IReadOnlyList<ShareItem>)map.OrderByDescending(kv => kv.Value).Take(3)
                    .Select(kv => new ShareItem(kv.Key, TimeSpan.FromSeconds(kv.Value), kv.Value / sum)).ToList();
        }

        /// <summary>Game → highest milestone (hours) its cumulative time crossed during p.</summary>
        private static Dictionary<Guid, int> CrossedIn(Period p, List<Session> mine, LibraryView lib)
        {
            var before = new Dictionary<Guid, double>();
            var after = new Dictionary<Guid, double>();
            foreach (var s in mine)
            {
                if (s.StartLocal >= p.End) continue;
                after.TryGetValue(s.GameId, out var a); after[s.GameId] = a + s.Seconds;
                if (s.StartLocal < p.Start) { before.TryGetValue(s.GameId, out var b); before[s.GameId] = b + s.Seconds; }
            }
            var result = new Dictionary<Guid, int>();
            foreach (var kv in after.OrderByDescending(kv => kv.Value))
            {
                if (lib.Find(kv.Key) == null) continue;
                before.TryGetValue(kv.Key, out var b);
                var hours = MilestoneHours.Where(h => b < h * 3600.0 && kv.Value >= h * 3600.0).DefaultIfEmpty(0).Max();
                if (hours > 0) result[kv.Key] = hours;
            }
            return result;
        }

        private static void Comebacks(WrappedReport r, List<Session> mine, LibraryView lib)
        {
            var p = r.Period;
            var minDays = p.Kind == PeriodKind.Year ? ComebackDaysYear : ComebackDaysShort;
            var lastBefore = new Dictionary<Guid, DateTime>();
            var firstIn = new Dictionary<Guid, DateTime>();
            foreach (var s in mine)
            {
                if (s.StartLocal < p.Start)
                {
                    if (!lastBefore.TryGetValue(s.GameId, out var l) || s.StartLocal > l) lastBefore[s.GameId] = s.StartLocal;
                }
                else if (p.Contains(s.StartLocal) && (!firstIn.TryGetValue(s.GameId, out var f) || s.StartLocal < f))
                    firstIn[s.GameId] = s.StartLocal;
            }
            r.Comebacks = firstIn
                .Where(kv => lib.Find(kv.Key) != null && lastBefore.ContainsKey(kv.Key))
                .Select(kv => new Comeback { GameId = kv.Key, DaysAway = (int)(kv.Value.Date - lastBefore[kv.Key].Date).TotalDays })
                .Where(c => c.DaysAway >= minDays)
                .OrderByDescending(c => c.DaysAway).ToList();
        }

        private static void Generation(WrappedReport r, List<Session> inPeriod, LibraryView lib)
        {
            var byYear = new SortedDictionary<int, double>();
            foreach (var s in inPeriod)
            {
                var y = lib.Find(s.GameId)?.ReleaseYear;
                if (y == null || y < 1950) continue;
                byYear.TryGetValue(y.Value, out var v); byYear[y.Value] = v + s.Seconds;
            }
            var total = byYear.Values.Sum();
            if (total <= 0) return;
            r.HeartYear = Quantile(byYear, total, 0.5);
            r.OldYear = Quantile(byYear, total, 0.15);
            r.GuessedAge = r.Period.Start.Year - r.OldYear + AgeWhenPlayingOldest;
        }

        private static int Quantile(SortedDictionary<int, double> byYear, double total, double q)
        {
            double cum = 0;
            foreach (var kv in byYear)
            {
                cum += kv.Value;
                if (cum >= q * total) return kv.Key;
            }
            return byYear.Keys.Last();
        }
    }
}
