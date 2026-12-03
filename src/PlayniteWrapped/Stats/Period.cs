using System;

namespace PlayniteWrapped.Stats
{
    public enum PeriodKind { Week, Month, Year }

    /// <summary>A local-time calendar range [Start, End).</summary>
    public readonly struct Period : IEquatable<Period>
    {
        public PeriodKind Kind { get; }
        public DateTime Start { get; }
        public DateTime End { get; }

        private Period(PeriodKind kind, DateTime start)
        {
            Kind = kind;
            Start = start;
            End = kind == PeriodKind.Week ? start.AddDays(7)
                : kind == PeriodKind.Month ? start.AddMonths(1)
                : start.AddYears(1);
        }

        public static Period Containing(PeriodKind kind, DateTime local, DayOfWeek firstDay)
        {
            var day = local.Date;
            switch (kind)
            {
                case PeriodKind.Week:
                    return new Period(kind, day.AddDays(-(((int)day.DayOfWeek - (int)firstDay + 7) % 7)));
                case PeriodKind.Month:
                    return new Period(kind, new DateTime(day.Year, day.Month, 1));
                default:
                    return new Period(kind, new DateTime(day.Year, 1, 1));
            }
        }

        public Period Previous() => Kind == PeriodKind.Week ? new Period(Kind, Start.AddDays(-7))
            : Kind == PeriodKind.Month ? new Period(Kind, Start.AddMonths(-1))
            : new Period(Kind, Start.AddYears(-1));

        public Period Next() => new Period(Kind, End);

        public bool Contains(DateTime local) => local >= Start && local < End;

        public int Days => (int)(End - Start).TotalDays;

        public bool Equals(Period other) => Kind == other.Kind && Start == other.Start;
        public override bool Equals(object obj) => obj is Period p && Equals(p);
        public override int GetHashCode() => Start.GetHashCode() * 3 + (int)Kind;
        public override string ToString() => $"{Kind} {Start:yyyy-MM-dd}";
    }
}
