using System;

namespace PlayniteWrapped.Stats
{
    /// <summary>"Your Wrapped is ready": one notification when a period closes, the largest kind first.</summary>
    public static class NotificationRule
    {
        private static readonly PeriodKind[] LargestFirst = { PeriodKind.Year, PeriodKind.Month, PeriodKind.Week };

        /// <summary>The largest kind whose just-finished period has data and was not announced yet.</summary>
        public static PeriodKind? Due(DateTime nowLocal, WrappedSettings s, Func<Period, bool> hasData, DayOfWeek firstDay)
        {
            foreach (var k in LargestFirst)
            {
                var finished = Period.Containing(k, nowLocal, firstDay).Previous();
                if (Last(s, k) != finished.Start && hasData(finished)) return k;
            }
            return null;
        }

        /// <summary>Marks every kind's finished period as announced, so a new year does not also ping for December and the last week.</summary>
        public static void Mark(DateTime nowLocal, WrappedSettings s, DayOfWeek firstDay)
        {
            s.LastNotifiedYear = Period.Containing(PeriodKind.Year, nowLocal, firstDay).Previous().Start;
            s.LastNotifiedMonth = Period.Containing(PeriodKind.Month, nowLocal, firstDay).Previous().Start;
            s.LastNotifiedWeek = Period.Containing(PeriodKind.Week, nowLocal, firstDay).Previous().Start;
        }

        private static DateTime? Last(WrappedSettings s, PeriodKind k) =>
            k == PeriodKind.Year ? s.LastNotifiedYear : k == PeriodKind.Month ? s.LastNotifiedMonth : s.LastNotifiedWeek;
    }
}
