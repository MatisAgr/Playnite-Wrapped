using System.Linq;
using PlayniteWrapped.UI.Slides;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class StreakAxisTests
    {
        [Fact]
        public void A_year_is_marked_at_each_month_start() =>
            Assert.Equal(new[] { 0, 31, 59, 90, 120, 151, 181, 212, 243, 273, 304, 334 }, StreaksSlide.AxisDays(B.Year(2026)).ToArray());

        [Fact]
        public void A_month_is_marked_every_week_from_the_first() =>
            Assert.Equal(new[] { 0, 7, 14, 21, 28 }, StreaksSlide.AxisDays(B.Month(2026, 3)).ToArray());

        [Fact]
        public void A_week_is_marked_every_day() =>
            Assert.Equal(Enumerable.Range(0, 7).ToArray(), StreaksSlide.AxisDays(B.Week("2026-03-04")).ToArray());
    }
}
