using System;
using System.Collections.Generic;

namespace PlayniteWrapped.Stats
{
    /// <summary>The tiles the picker shows around a period: every year, the 12 months of a year, or the weeks of a month.</summary>
    public static class PickerPages
    {
        /// <summary>The month a week belongs to: the one holding its fourth day, so each week sits on exactly one page.</summary>
        public static DateTime Month(Period week) => new DateTime(week.Start.AddDays(3).Year, week.Start.AddDays(3).Month, 1);

        public const int YearsPerPage = 12;

        public static IReadOnlyList<Period> Page(Period p, int oldestYear, DayOfWeek firstDay, int? lastYear = null)
        {
            var page = new List<Period>();
            switch (p.Kind)
            {
                case PeriodKind.Year:
                    // Pages of 12 years (two rows), counted back from the last year so the newest page is full.
                    var last = Math.Max(lastYear ?? p.Start.Year, p.Start.Year);
                    var end = last - (last - p.Start.Year) / YearsPerPage * YearsPerPage;
                    for (var y = Math.Max(end - YearsPerPage + 1, Math.Min(oldestYear, p.Start.Year)); y <= end; y++)
                        page.Add(Period.Containing(PeriodKind.Year, new DateTime(y, 1, 1), firstDay));
                    break;
                case PeriodKind.Month:
                    for (var m = 1; m <= 12; m++)
                        page.Add(Period.Containing(PeriodKind.Month, new DateTime(p.Start.Year, m, 1), firstDay));
                    break;
                default:
                    var month = Month(p);
                    for (var w = Period.Containing(PeriodKind.Week, month.AddDays(-6), firstDay); w.Start < month.AddMonths(1); w = w.Next())
                        if (Month(w) == month) page.Add(w);
                    break;
            }
            return page;
        }
    }
}
