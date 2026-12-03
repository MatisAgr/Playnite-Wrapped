using System;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class PeriodTests
    {
        [Fact]
        public void Week_starts_on_monday_for_fr()
        {
            var p = Period.Containing(PeriodKind.Week, new DateTime(2026, 12, 3, 15, 0, 0), DayOfWeek.Monday);
            Assert.Equal(new DateTime(2026, 11, 30), p.Start);
            Assert.Equal(new DateTime(2026, 12, 7), p.End);
        }

        [Fact]
        public void Sunday_belongs_to_previous_monday_week()
        {
            Assert.Equal(new DateTime(2026, 11, 30), Period.Containing(PeriodKind.Week, new DateTime(2026, 12, 6, 23, 59, 0), DayOfWeek.Monday).Start);
        }

        [Fact]
        public void Week_can_start_on_sunday()
        {
            Assert.Equal(new DateTime(2026, 11, 29), Period.Containing(PeriodKind.Week, new DateTime(2026, 12, 3), DayOfWeek.Sunday).Start);
        }

        [Fact]
        public void Month_and_year_bounds()
        {
            var m = Period.Containing(PeriodKind.Month, new DateTime(2026, 2, 14), DayOfWeek.Monday);
            Assert.Equal(new DateTime(2026, 2, 1), m.Start);
            Assert.Equal(new DateTime(2026, 3, 1), m.End);
            var y = Period.Containing(PeriodKind.Year, new DateTime(2026, 7, 1), DayOfWeek.Monday);
            Assert.Equal(new DateTime(2026, 1, 1), y.Start);
            Assert.Equal(new DateTime(2027, 1, 1), y.End);
        }

        [Fact]
        public void Previous_month_of_march_is_february()
        {
            Assert.Equal(new DateTime(2026, 2, 1), Period.Containing(PeriodKind.Month, new DateTime(2026, 3, 10), DayOfWeek.Monday).Previous().Start);
        }

        [Fact]
        public void Next_week_and_days()
        {
            var w = Period.Containing(PeriodKind.Week, new DateTime(2026, 12, 3), DayOfWeek.Monday);
            Assert.Equal(new DateTime(2026, 12, 7), w.Next().Start);
            Assert.Equal(7, w.Days);
            Assert.Equal(365, Period.Containing(PeriodKind.Year, new DateTime(2026, 1, 1), DayOfWeek.Monday).Days);
        }

        [Fact]
        public void End_is_exclusive()
        {
            var w = Period.Containing(PeriodKind.Week, new DateTime(2026, 12, 3), DayOfWeek.Monday);
            Assert.False(w.Contains(new DateTime(2026, 12, 7)));
            Assert.True(w.Contains(new DateTime(2026, 12, 6, 23, 59, 59)));
        }
    }
}
