using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.Stats
{
    public static class PeriodAvailability
    {
        /// <summary>Periods with at least one session or unlock, newest first, never in the future.</summary>
        public static IReadOnlyList<Period> Available(PeriodKind k, IReadOnlyList<Session> s, AchievementData a, DayOfWeek firstDay, DateTime nowLocal) =>
            s.Select(x => x.StartLocal).Concat((a ?? AchievementData.Empty).Unlocks.Select(u => u.UnlockLocal))
                .Where(t => t <= nowLocal)
                .Select(t => Period.Containing(k, t, firstDay))
                .Distinct()
                .OrderByDescending(p => p.Start)
                .ToList();
    }
}
