using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.Stats
{
    public sealed class CalcOptions
    {
        public bool ExcludeHidden { get; set; } = true;
        public DateTime NowLocal { get; set; } = DateTime.Now;
        public DayOfWeek FirstDayOfWeek { get; set; } = DayOfWeek.Monday;
        /// <summary>Playnite tag of the games set aside from the recommendation; null when none.</summary>
        public string LaterTag { get; set; }
    }

    public static class WrappedCalculator
    {
        /// <summary>Sessions shorter than this add time but are not counted as sessions (launch crashes, quick checks).</summary>
        public const int MinSessionSeconds = 60;

        /// <summary>The report's TotalTime alone, for the picker's tiles: a full report per tile is far too slow.</summary>
        public static TimeSpan TotalTime(Period p, IReadOnlyList<Session> all, LibraryView lib, CalcOptions o)
        {
            long sec = 0;
            foreach (var s in all)
            {
                if (!p.Contains(s.StartLocal)) continue;
                var game = lib.Find(s.GameId);
                if (o.ExcludeHidden && game != null && game.Hidden) continue;
                sec += s.Seconds;
            }
            return TimeSpan.FromSeconds(sec);
        }

        public static WrappedReport Calculate(Period p, IReadOnlyList<Session> all, AchievementData ach, LibraryView lib, CalcOptions o, IReadOnlyList<Screenshot> shots = null)
        {
            var prev = p.Previous();
            long totalSec = 0, prevSec = 0, countedSec = 0;
            int sessionCount = 0, prevCount = 0;
            long prevCountedSec = 0;
            var prevDays = new HashSet<DateTime>();
            var days = new HashSet<DateTime>();
            var perGame = new Dictionary<Guid, GameStat>();
            var playedBefore = new HashSet<Guid>();
            Session longest = null;
            var bestByGame = new Dictionary<Guid, Session>();
            var inPeriod = new List<Session>();

            foreach (var s in all)
            {
                var game = lib.Find(s.GameId);
                if (o.ExcludeHidden && game != null && game.Hidden) continue;
                if (s.StartLocal < p.Start) playedBefore.Add(s.GameId);
                if (prev.Contains(s.StartLocal))
                {
                    prevSec += s.Seconds;
                    prevDays.Add(s.StartLocal.Date);
                    if (s.Seconds >= MinSessionSeconds) { prevCount++; prevCountedSec += s.Seconds; }
                    continue;
                }
                if (!p.Contains(s.StartLocal)) continue;

                totalSec += s.Seconds;
                inPeriod.Add(s);
                days.Add(s.StartLocal.Date);
                var counted = s.Seconds >= MinSessionSeconds;
                if (counted) { sessionCount++; countedSec += s.Seconds; }
                if (game == null) continue; // deleted game: counts in the total only

                if (!perGame.TryGetValue(s.GameId, out var gs)) perGame[s.GameId] = gs = new GameStat { GameId = s.GameId, FirstLocal = s.StartLocal, LastLocal = s.StartLocal };
                if (s.StartLocal < gs.FirstLocal) gs.FirstLocal = s.StartLocal;
                if (s.StartLocal > gs.LastLocal) gs.LastLocal = s.StartLocal;
                gs.Time += TimeSpan.FromSeconds(s.Seconds);
                if (s.Seconds > gs.Longest.TotalSeconds) gs.Longest = TimeSpan.FromSeconds(s.Seconds);
                if (counted) gs.Sessions++;
                if (longest == null || s.Seconds > longest.Seconds) longest = s;
                if (!bestByGame.TryGetValue(s.GameId, out var b) || s.Seconds > b.Seconds) bestByGame[s.GameId] = s;
            }

            var total = TimeSpan.FromSeconds(totalSec);
            var played = perGame.Values.OrderByDescending(g => g.Time).ToList();
            foreach (var g in played) g.Share = totalSec == 0 ? 0 : g.Time.TotalSeconds / totalSec;

            var report = new WrappedReport
            {
                Period = p,
                TotalTime = total,
                PreviousTotalTime = prevSec == 0 ? (TimeSpan?)null : TimeSpan.FromSeconds(prevSec),
                SessionCount = sessionCount,
                ActiveDays = days.Count,
                PreviousSessionCount = prevDays.Count == 0 ? (int?)null : prevCount,
                PreviousActiveDays = prevDays.Count == 0 ? (int?)null : prevDays.Count,
                PreviousAverageSession = prevCount == 0 ? (TimeSpan?)null : TimeSpan.FromSeconds(prevCountedSec / (double)prevCount),
                AverageSession = sessionCount == 0 ? TimeSpan.Zero : TimeSpan.FromSeconds(countedSec / (double)sessionCount),
                LongestSession = longest == null ? null : new SessionHighlight
                {
                    GameId = longest.GameId, StartLocal = longest.StartLocal, Duration = TimeSpan.FromSeconds(longest.Seconds)
                },
                Marathons = bestByGame.Values.OrderByDescending(x => x.Seconds).Take(5)
                    .Select(x => new SessionHighlight { GameId = x.GameId, StartLocal = x.StartLocal, Duration = TimeSpan.FromSeconds(x.Seconds) }).ToList(),
                TopGames = played.Take(5).ToList(),
                Games = played,
                PlayedGames = played.Select(g => g.GameId).ToList(),
                FirstTimeGames = played.Where(g => !playedBefore.Contains(g.GameId)).Select(g => g.GameId).ToList(),
                AddedGames = lib.Values.Where(g => g.AddedLocal.HasValue && p.Contains(g.AddedLocal.Value) && !(o.ExcludeHidden && g.Hidden))
                    .Select(g => g.Id).ToList(),
            };
            Distributions.Fill(report, inPeriod, lib, o);
            Stats.Awards.FillAchievements(report, ach ?? AchievementData.Empty, id => Visible(id, lib, o), lib);
            Extras.Fill(report, all, inPeriod, lib, id => Visible(id, lib, o), o.LaterTag);
            report.Screenshots = (shots ?? new Screenshot[0]).Where(x => p.Contains(x.TakenLocal) && lib.Find(x.GameId) != null && Visible(x.GameId, lib, o))
                .OrderBy(x => x.TakenLocal).ToList();
            report.Awards = Stats.Awards.Compute(report, inPeriod, lib); // last: some trophies read the extras and the screenshots
            return report;
        }

        private static bool Visible(Guid id, LibraryView lib, CalcOptions o)
        {
            var g = lib.Find(id);
            return !(o.ExcludeHidden && g != null && g.Hidden);
        }
    }
}
