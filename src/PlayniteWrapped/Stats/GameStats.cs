using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.Stats
{
    /// <summary>One game's whole history: what the game page panel shows.</summary>
    public sealed class GameStats
    {
        public const int MonthBars = 24;

        public bool HasData => Sessions > 0 || Unlocked > 0;
        public TimeSpan Total { get; private set; }
        public int Sessions { get; private set; }
        public int DaysPlayed { get; private set; }
        public DateTime First { get; private set; }
        public DateTime Last { get; private set; }
        public DateTime LongestStart { get; private set; }
        public TimeSpan LongestDuration { get; private set; }
        public TimeSpan Average { get; private set; }
        public int LongestStreak { get; private set; }
        public DayOfWeek FavoriteDay { get; private set; }
        public int PeakHour { get; private set; }
        public DateTime BestMonth { get; private set; }
        public TimeSpan BestMonthTime { get; private set; }
        /// <summary>Play time per month, from the first month played to the last, the last <see cref="MonthBars"/> at most.</summary>
        public IReadOnlyList<KeyValuePair<DateTime, TimeSpan>> Months { get; private set; } = new KeyValuePair<DateTime, TimeSpan>[0];
        public int Unlocked { get; private set; }
        public int? AchievementTotal { get; private set; }
        public Unlock Rarest { get; private set; }

        /// <summary>The period the stats and the game's story cover: the current week, month or year, or (All) the whole history.</summary>
        public static Period Scope(PeriodKind kind, Guid game, IEnumerable<Session> sessions, DateTime now, DayOfWeek firstDay, IEnumerable<Unlock> unlocks = null)
        {
            if (kind != PeriodKind.All) return Period.Containing(kind, now, firstDay);
            // Unlocks too: achievements often predate GameActivity.
            var s = sessions.Where(x => x.GameId == game).Select(x => x.StartLocal)
                .Concat((unlocks ?? Enumerable.Empty<Unlock>()).Where(u => u.GameId == game).Select(u => u.UnlockLocal)).ToList();
            return s.Count == 0 ? Period.AllTime(now, now) : Period.AllTime(s.Min(), s.Max());
        }

        public static GameStats For(Guid game, IEnumerable<Session> sessions, AchievementData achievements, Period? scope = null)
        {
            var g = new GameStats();
            bool In(DateTime t) => !scope.HasValue || scope.Value.Contains(t);
            var s = sessions.Where(x => x.GameId == game && In(x.StartLocal)).OrderBy(x => x.StartLocal).ToList();
            var unlocks = achievements.Unlocks.Where(u => u.GameId == game && In(u.UnlockLocal)).ToList();
            g.Unlocked = unlocks.Count;
            g.AchievementTotal = achievements.TotalByGame.TryGetValue(game, out var total) ? total : (int?)null;
            g.Rarest = unlocks.Where(u => u.GlobalPercent.HasValue).OrderBy(u => u.GlobalPercent.Value).FirstOrDefault();
            if (s.Count == 0) return g;

            g.Sessions = s.Count;
            g.Total = TimeSpan.FromSeconds(s.Sum(x => (double)x.Seconds));
            g.Average = TimeSpan.FromSeconds(g.Total.TotalSeconds / s.Count);
            g.First = s[0].StartLocal;
            g.Last = s[s.Count - 1].StartLocal;
            var longest = s.OrderByDescending(x => x.Seconds).First();
            g.LongestStart = longest.StartLocal;
            g.LongestDuration = TimeSpan.FromSeconds(longest.Seconds);

            var days = s.Select(x => x.StartLocal.Date).Distinct().OrderBy(d => d).ToList();
            g.DaysPlayed = days.Count;
            int streak = 1, best = 1;
            for (var i = 1; i < days.Count; i++) { streak = days[i] == days[i - 1].AddDays(1) ? streak + 1 : 1; best = Math.Max(best, streak); }
            g.LongestStreak = best;

            // Weighted by time played, not by session count: one long evening beats three quick launches.
            g.FavoriteDay = s.GroupBy(x => x.StartLocal.DayOfWeek).OrderByDescending(x => x.Sum(y => (double)y.Seconds)).First().Key;
            g.PeakHour = s.GroupBy(x => x.StartLocal.Hour).OrderByDescending(x => x.Sum(y => (double)y.Seconds)).First().Key;

            var byMonth = s.GroupBy(x => new DateTime(x.StartLocal.Year, x.StartLocal.Month, 1))
                .ToDictionary(x => x.Key, x => TimeSpan.FromSeconds(x.Sum(y => (double)y.Seconds)));
            var best1 = byMonth.OrderByDescending(x => x.Value).First();
            g.BestMonth = best1.Key;
            g.BestMonthTime = best1.Value;
            var lastMonth = new DateTime(g.Last.Year, g.Last.Month, 1);
            var firstMonth = new DateTime(g.First.Year, g.First.Month, 1);
            if (firstMonth < lastMonth.AddMonths(1 - MonthBars)) firstMonth = lastMonth.AddMonths(1 - MonthBars);
            var months = new List<KeyValuePair<DateTime, TimeSpan>>();
            for (var m = firstMonth; m <= lastMonth; m = m.AddMonths(1))
                months.Add(new KeyValuePair<DateTime, TimeSpan>(m, byMonth.TryGetValue(m, out var t) ? t : TimeSpan.Zero));
            g.Months = months;
            return g;
        }
    }
}
