using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.Stats
{
    public enum AwardId
    {
        Marathon, NightOwl, EarlyBird, Loyal, Explorer, Regular, WeekendWarrior, Retro, RareHunter, Completionist, Versatile,
        NewReleases, Classics, WideSpan, Photographer, GlobeTrotter, Revenant, Collector, Sprinter
    }

    public static class Awards
    {
        public const int MarathonSeconds = 4 * 3600;
        public const double LoyalShare = 0.5;
        public const double WeekendShare = 0.6;
        public const double RarePercent = 5;
        public const int VersatilePlatforms = 3;
        public const double ReleaseAgeShare = 0.5;
        public const int WideSpanYears = 20, GlobeTrotterGames = 5, RevenantDays = 365, CollectorGames = 10;
        public static readonly TimeSpan MinTimeForShares = TimeSpan.FromHours(1);

        public static int ExplorerGames(PeriodKind k) => k == PeriodKind.Week ? 3 : k == PeriodKind.Month ? 5 : 10;
        public static int RegularStreak(PeriodKind k) => k == PeriodKind.Week ? 5 : 7;
        public static int PhotographerShots(PeriodKind k) => k == PeriodKind.Week ? 10 : k == PeriodKind.Month ? 25 : 50;

        public static IReadOnlyList<AwardId> Compute(WrappedReport r, IReadOnlyList<Session> inPeriod, LibraryView lib)
        {
            var list = new List<AwardId>();
            var shares = r.TotalTime >= MinTimeForShares;
            double total = r.TotalTime.TotalSeconds;

            if (inPeriod.Any(s => s.Seconds > MarathonSeconds)) list.Add(AwardId.Marathon);
            if (shares && r.Chronotype == Chronotype.NightOwl) list.Add(AwardId.NightOwl);
            if (shares && r.Chronotype == Chronotype.EarlyBird) list.Add(AwardId.EarlyBird);
            if (shares && r.TopGames.Count > 0 && r.TopGames[0].Share > LoyalShare) list.Add(AwardId.Loyal);
            if (r.DistinctGames >= ExplorerGames(r.Period.Kind)) list.Add(AwardId.Explorer);
            if (r.LongestStreakDays >= RegularStreak(r.Period.Kind)) list.Add(AwardId.Regular);
            var weekend = inPeriod.Where(s => s.StartLocal.DayOfWeek == DayOfWeek.Saturday || s.StartLocal.DayOfWeek == DayOfWeek.Sunday).Sum(s => (double)s.Seconds);
            if (shares && weekend / total > WeekendShare) list.Add(AwardId.WeekendWarrior);
            var games = inPeriod.Select(s => lib.Find(s.GameId)).Where(g => g != null).ToList();
            if (games.Any(g => g.IsEmulated)) list.Add(AwardId.Retro);
            if (r.RarestUnlock?.GlobalPercent < RarePercent) list.Add(AwardId.RareHunter);
            if (r.CompletedGames.Count > 0) list.Add(AwardId.Completionist);
            var platforms = games.SelectMany(g => g.Platforms ?? Enumerable.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            if (platforms >= VersatilePlatforms) list.Add(AwardId.Versatile);
            double Age(ReleaseAge age) => r.ReleaseAges.Where(x => x.Age == age).Sum(x => x.Fraction);
            if (shares && Age(ReleaseAge.New) >= ReleaseAgeShare) list.Add(AwardId.NewReleases);
            if (shares && Age(ReleaseAge.Classic) >= ReleaseAgeShare) list.Add(AwardId.Classics);
            var years = games.Where(g => g.ReleaseYear >= 1950).Select(g => g.ReleaseYear.Value).ToList();
            if (years.Count > 1 && years.Max() - years.Min() >= WideSpanYears) list.Add(AwardId.WideSpan);
            if (r.Screenshots.Count >= PhotographerShots(r.Period.Kind)) list.Add(AwardId.Photographer);
            if (r.Screenshots.Select(x => x.GameId).Distinct().Count() >= GlobeTrotterGames) list.Add(AwardId.GlobeTrotter);
            if (r.Comebacks.Any(c => c.DaysAway >= RevenantDays)) list.Add(AwardId.Revenant);
            if (r.AddedGames.Count >= CollectorGames) list.Add(AwardId.Collector);
            if (r.CompletedGames.Any(r.FirstTimeGames.Contains)) list.Add(AwardId.Sprinter);
            return list;
        }

        /// <summary>Unlock count, rarest unlock, most unlocks per game and games completed in the period.</summary>
        internal static void FillAchievements(WrappedReport r, AchievementData ach, Func<Guid, bool> visible, LibraryView lib)
        {
            var mine = ach.Unlocks.Where(u => visible(u.GameId)).ToList();
            var inPeriod = mine.Where(u => r.Period.Contains(u.UnlockLocal)).ToList();
            r.UnlockCount = inPeriod.Count;
            r.UnlocksInPeriod = inPeriod;
            r.RarestUnlocks = inPeriod.Where(u => u.GlobalPercent.HasValue)
                .OrderBy(u => u.GlobalPercent.Value).ThenBy(u => u.UnlockLocal).Take(5).ToList();
            r.RarestUnlock = r.RarestUnlocks.FirstOrDefault();
            var best = inPeriod.Where(u => lib.Find(u.GameId) != null).GroupBy(u => u.GameId)
                .OrderByDescending(g => g.Count()).FirstOrDefault();
            r.MostUnlocksGame = best?.Key;
            r.MostUnlocksCount = best?.Count() ?? 0;
            r.CompletedGames = mine.GroupBy(u => u.GameId)
                .Where(g => ach.TotalByGame.TryGetValue(g.Key, out var n) && n > 0
                    && g.Select(u => u.Name).Distinct().Count() >= n
                    && r.Period.Contains(g.Max(u => u.UnlockLocal)))
                .Select(g => g.Key).ToList();
        }
    }
}
