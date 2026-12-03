using System;
using System.Globalization;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    public static class Format
    {
        private static CultureInfo C => CultureInfo.CurrentCulture;

        public static string ByKind(string keyPrefix, PeriodKind kind) => Loc.Get($"{keyPrefix}_{kind}");

        public static string PeriodLabel(Period p)
        {
            switch (p.Kind)
            {
                case PeriodKind.Year: return p.Start.Year.ToString(C);
                case PeriodKind.Month: return C.TextInfo.ToTitleCase(p.Start.ToString("MMMM yyyy", C));
                default: return $"{p.Start.ToString("d MMM", C)} – {p.End.AddDays(-1).ToString("d MMM", C)}";
            }
        }

        /// <summary>How the previous period is named in a sentence ("2025", "octobre", "la semaine dernière").</summary>
        public static string PreviousLabel(Period p)
        {
            var prev = p.Previous();
            return p.Kind == PeriodKind.Year ? prev.Start.Year.ToString(C)
                : p.Kind == PeriodKind.Month ? prev.Start.ToString("MMMM", C)
                : PeriodLabel(prev);
        }

        public static double Hours(TimeSpan t) => Math.Round(t.TotalHours);

        public static string HoursShort(TimeSpan t) => Loc.Format("LOCWrapped_Hours_Short",
            t.TotalHours < 10 ? Math.Round(t.TotalHours, 1).ToString("0.#", C) : Hours(t).ToString("N0", C));

        /// <summary>"1 session" / "12 sessions" from keys KEY_One and KEY_Many.</summary>
        public static string Count(string key, int n) => Loc.Format(n == 1 ? key + "_One" : key + "_Many", n.ToString("N0", C));

        public static string Percent(double fraction) => fraction.ToString("P0", C);
    }
}
