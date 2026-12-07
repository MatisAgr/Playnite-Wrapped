using System;
using System.Globalization;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    public static class Format
    {
        private static CultureInfo C => Loc.Culture;

        public static string ByKind(string keyPrefix, PeriodKind kind) => Loc.Get($"{keyPrefix}_{kind}");

        public static string PeriodLabel(Period p)
        {
            switch (p.Kind)
            {
                case PeriodKind.Year: return p.Start.Year.ToString(C);
                case PeriodKind.Month: return C.TextInfo.ToTitleCase(p.Start.ToString("MMMM yyyy", C));
                case PeriodKind.All: return Loc.Format("LOCWrapped_Period_All", p.Start.ToString("MMMM yyyy", C));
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

        public static double Hours(TimeSpan t) => t.TotalHours < 10 ? Math.Round(t.TotalHours, 1) : Math.Round(t.TotalHours);

        /// <summary>Count-up format matching <see cref="Hours"/>: one decimal under 10 h.</summary>
        public static string HoursFormat(TimeSpan t) => t.TotalHours < 10 ? "{0:0.#}" : "{0:N0}";

        /// <summary>"3 h 05" or "42 min".</summary>
        public static string Duration(TimeSpan t) => t.TotalMinutes < 60
            ? Loc.Format("LOCWrapped_Duration_M", t > TimeSpan.Zero ? Math.Max(1, (int)Math.Round(t.TotalMinutes)) : 0)
            : Loc.Format("LOCWrapped_Duration_HM", (int)t.TotalHours, t.Minutes.ToString("00", Loc.Culture));

        public static string Day(DateTime d) => d.ToString("dddd d MMMM", C);
        public static string Date(DateTime d) => d.ToString("d MMMM yyyy", C);

        /// <summary>Share-item names are either real names or a localization key (the "Other" bucket).</summary>
        public static string ShareName(string name) => name.StartsWith("LOCWrapped_") ? Loc.Get(name) : name;

        public static string HoursShort(TimeSpan t) => t.TotalHours < 1 ? Duration(t) : Loc.Format("LOCWrapped_Hours_Short", string.Format(C, HoursFormat(t), Hours(t)));

        /// <summary>"1 session" / "12 sessions" from keys KEY_One and KEY_Many.</summary>
        public static string Count(string key, int n) => Loc.Format(n == 1 ? key + "_One" : key + "_Many", n.ToString("N0", C));

        /// <summary>"2 ans", "8 mois", "95 jours".</summary>
        public static string Away(int days) =>
            days >= 365 ? Count("LOCWrapped_Unit_Years", days / 365)
            : days >= 60 ? Count("LOCWrapped_Unit_Months", days / 30)
            : Count("LOCWrapped_Unit_Days", days);

        /// <summary>"▲ 12 %" against a previous value, or null when there is nothing to compare.</summary>
        public static string Delta(double current, double? previous)
        {
            if (!(previous > 0)) return null;
            var d = (current - previous.Value) / previous.Value;
            // A percentage like "+14 129 %" reads as noise; a ratio stays readable.
            if (d >= 3) return "▲ ×" + (current / previous.Value).ToString("N0", C);
            return (d >= 0 ? "▲ " : "▼ ") + Percent(Math.Abs(d));
        }

        public static string Percent(double fraction) => fraction.ToString("P0", C);
    }
}
