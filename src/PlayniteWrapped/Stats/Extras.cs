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

        private const int Ideas = 10;

        public static void Fill(WrappedReport r, IReadOnlyList<Session> all, List<Session> inPeriod, LibraryView lib, Func<Guid, bool> visible, string laterTag = null)
        {
            var mine = all.Where(s => visible(s.GameId)).ToList();
            var everSec = new Dictionary<Guid, double>();
            foreach (var s in mine) { everSec.TryGetValue(s.GameId, out var v); everSec[s.GameId] = v + s.Seconds; }

            BacklogAndRecommendation(r, lib, visible, everSec, laterTag);
            Studios(r, inPeriod, lib);
            var crossed = CrossedIn(r.Period, mine, lib);
            r.Milestones = crossed.GroupBy(kv => kv.Value).OrderByDescending(g => g.Key)
                .Select(g => new Milestone { Hours = g.Key, Games = g.Select(kv => kv.Key).ToList() }).ToList();
            r.PreviousMilestoneCount = CrossedIn(r.Period.Previous(), mine, lib).Count;
            Comebacks(r, mine, lib);
            Generation(r, inPeriod, lib);
            r.Timeline = inPeriod.Where(s => lib.Find(s.GameId) != null).GroupBy(s => s.GameId)
                .Select(g => new TimelineEntry { GameId = g.Key, FirstLocal = g.Min(s => s.StartLocal), Spans = Spans(g, r.Period) })
                .OrderBy(t => t.FirstLocal).ToList();
        }

        /// <summary>
        /// A game's sessions as bars: sessions closer than a gap that grows with the period merge, so a year shows
        /// "played through March" rather than forty slivers. Clipped to the period's end.
        /// </summary>
        private static List<PlaySpan> Spans(IEnumerable<Session> sessions, Period p)
        {
            var gap = p.Kind == PeriodKind.Week ? TimeSpan.FromHours(3) : p.Kind == PeriodKind.Month ? TimeSpan.FromDays(1) : TimeSpan.FromDays(7);
            var spans = new List<PlaySpan>();
            foreach (var s in sessions.OrderBy(s => s.StartLocal))
            {
                var end = s.StartLocal.AddSeconds(s.Seconds);
                if (end > p.End) end = p.End;
                var last = spans.LastOrDefault();
                if (last != null && s.StartLocal - last.End < gap) { if (end > last.End) last.End = end; }
                else spans.Add(new PlaySpan { Start = s.StartLocal, End = end });
            }
            return spans;
        }

        private static void BacklogAndRecommendation(WrappedReport r, LibraryView lib, Func<Guid, bool> visible, Dictionary<Guid, double> everSec, string laterTag)
        {
            var owned = lib.Values.Where(g => visible(g.Id) && !(g.AddedLocal.HasValue && g.AddedLocal.Value >= r.Period.End)).ToList();
            r.Backlog = owned.Where(g => !everSec.ContainsKey(g.Id) && g.Playtime == TimeSpan.Zero)
                .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).Select(g => g.Id).ToList();

            var played = new HashSet<Guid>(r.PlayedGames);
            var candidates = owned.Where(g => !played.Contains(g.Id))
                .Where(g => laterTag == null || !g.Tags.Contains(laterTag, StringComparer.OrdinalIgnoreCase))
                .Where(g => TimeSpan.FromSeconds(everSec.TryGetValue(g.Id, out var s) ? s : 0) < RecommendMax && g.Playtime < RecommendMax);
            // The taste profile: every game played for real, weighted by its hours.
            var liked = everSec.Where(kv => kv.Value >= RecommendMax.TotalSeconds / 4).Select(kv => lib.Find(kv.Key)).Where(g => g != null)
                .ToDictionary(g => g, g => everSec[g.Id]);
            var picks = Recommender.Ranked(candidates, liked, owned, Ideas);
            r.Recommendations = picks.Select(p => new RecommendationItem { GameId = p.Game.Id, Because = p.Because }).ToList();
            r.Recommendation = picks.FirstOrDefault()?.Game.Id;
            r.RecommendationBecause = picks.FirstOrDefault()?.Because ?? (IReadOnlyList<Guid>)Array.Empty<Guid>();
        }

        private static void Studios(WrappedReport r, List<Session> inPeriod, LibraryView lib)
        {
            var devs = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in inPeriod)
            {
                var g = lib.Find(s.GameId);
                if (g == null) continue;
                Distributions.Split(devs, g.Developers, s.Seconds);
            }
            r.Developers = Top(devs, 5);
        }

        private static IReadOnlyList<ShareItem> Top(Dictionary<string, double> map, int count)
        {
            var sum = map.Values.Sum();
            return sum <= 0 ? Array.Empty<ShareItem>()
                : (IReadOnlyList<ShareItem>)map.OrderByDescending(kv => kv.Value).Take(count)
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
            var byGame = new Dictionary<Guid, double>();
            foreach (var s in inPeriod)
            {
                var y = lib.Find(s.GameId)?.ReleaseYear;
                if (y == null || y < 1950) continue;
                byYear.TryGetValue(y.Value, out var v); byYear[y.Value] = v + s.Seconds;
                byGame.TryGetValue(s.GameId, out var g); byGame[s.GameId] = g + s.Seconds;
            }
            var total = byYear.Values.Sum();
            if (total <= 0) return;
            // The period's last day sets "this year", so the all-time story counts the latest year's releases as new.
            var now = r.Period.End.AddDays(-1).Year;
            r.ReleaseAges = byGame.GroupBy(kv => AgeOf(now - lib.Find(kv.Key).ReleaseYear.Value)).OrderBy(g => g.Key)
                .Select(g => new ReleaseAgeShare { Age = g.Key, Fraction = g.Sum(kv => kv.Value) / total, TopGame = g.OrderByDescending(kv => kv.Value).First().Key })
                .ToList();
            r.HeartYear = Quantile(byYear, total, 0.5);
            r.OldYear = Quantile(byYear, total, 0.15);
            r.GuessedAge = r.Period.Start.Year - r.OldYear + AgeWhenPlayingOldest;
        }

        private static ReleaseAge AgeOf(int years) => years <= 0 ? ReleaseAge.New : years < 8 ? ReleaseAge.Recent : ReleaseAge.Classic;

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
