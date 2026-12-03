using System;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class NotificationRuleTests
    {
        private static readonly Func<Period, bool> Always = _ => true;

        [Fact]
        public void New_year_wins_over_month_and_week()
        {
            Assert.Equal(PeriodKind.Year, NotificationRule.Due(new DateTime(2027, 1, 1, 10, 0, 0), new WrappedSettings(), Always, DayOfWeek.Monday));
        }

        [Fact]
        public void First_of_month_gives_month()
        {
            Assert.Equal(PeriodKind.Month, NotificationRule.Due(new DateTime(2026, 12, 1, 10, 0, 0), new WrappedSettings { LastNotifiedYear = new DateTime(2025, 1, 1) }, Always, DayOfWeek.Monday));
        }

        [Fact]
        public void Nothing_twice_once_marked()
        {
            var now = new DateTime(2026, 12, 1, 10, 0, 0);
            var s = new WrappedSettings();
            NotificationRule.Mark(now, s, DayOfWeek.Monday);
            Assert.Equal(new DateTime(2026, 11, 1), s.LastNotifiedMonth);
            Assert.Null(NotificationRule.Due(now.AddHours(3), s, Always, DayOfWeek.Monday));
        }

        [Fact]
        public void Next_week_is_due_after_marking()
        {
            var s = new WrappedSettings();
            NotificationRule.Mark(new DateTime(2026, 12, 1), s, DayOfWeek.Monday);
            Assert.Equal(PeriodKind.Week, NotificationRule.Due(new DateTime(2026, 12, 7, 9, 0, 0), s, Always, DayOfWeek.Monday));
        }

        [Fact]
        public void No_data_no_notification()
        {
            Assert.Null(NotificationRule.Due(new DateTime(2027, 1, 1), new WrappedSettings(), _ => false, DayOfWeek.Monday));
        }
    }
}
