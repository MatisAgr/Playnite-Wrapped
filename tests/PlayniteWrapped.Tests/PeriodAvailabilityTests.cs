using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class PeriodAvailabilityTests
    {
        private static readonly DateTime Now = new DateTime(2026, 3, 20, 12, 0, 0);

        [Fact]
        public void Months_with_sessions_newest_first()
        {
            var a = B.Game("A");
            var s = new[] { B.S(a, "2026-01-10 20:00", 30), B.S(a, "2026-03-02 20:00", 30), B.S(a, "2026-03-05 20:00", 30) };
            var list = PeriodAvailability.Available(PeriodKind.Month, s, AchievementData.Empty, DayOfWeek.Monday, Now);
            Assert.Equal(new[] { B.Month(2026, 3), B.Month(2026, 1) }, list);
        }

        [Fact]
        public void Future_sessions_are_not_offered()
        {
            var a = B.Game("A");
            var list = PeriodAvailability.Available(PeriodKind.Week, new[] { B.S(a, "2026-03-23 20:00", 30) }, AchievementData.Empty, DayOfWeek.Monday, Now);
            Assert.Empty(list);
        }

        [Fact]
        public void Achievement_only_month_is_offered()
        {
            var a = B.Game("A");
            var ach = new AchievementData(new[] { new Unlock { GameId = a.Id, Name = "x", UnlockLocal = new DateTime(2026, 2, 3) } }, new Dictionary<Guid, int>());
            var list = PeriodAvailability.Available(PeriodKind.Month, new Session[0], ach, DayOfWeek.Monday, Now);
            Assert.Equal(new[] { B.Month(2026, 2) }, list);
        }
    }
}
