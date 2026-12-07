using System.Linq;
using PlayniteWrapped.Stats;
using PlayniteWrapped.UI.Slides;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class TimelineLayoutTests
    {
        [Theory]
        [InlineData(PeriodKind.Week, 40)]
        [InlineData(PeriodKind.Month, 65)]
        [InlineData(PeriodKind.Year, 100)]
        [InlineData(PeriodKind.All, 100)]
        public void The_frieze_and_the_play_periods_keep_a_set_number_of_games(PeriodKind kind, int max) =>
            Assert.Equal(max, TimelineSlide.MaxGames(kind));

        [Fact]
        public void Games_far_apart_keep_the_frieze_at_its_width() =>
            Assert.Equal(5000, TimelineSlide.FitWidth(new[] { 0.0, 0.2, 0.4, 0.6, 0.8 }, 5000));

        [Fact]
        public void Games_started_close_together_widen_the_frieze_until_their_covers_fit()
        {
            // Twelve games over the first 6 % of a 5000 px frieze: 300 px for twelve 108 px covers on four lanes.
            var w = TimelineSlide.FitWidth(Enumerable.Range(0, 12).Select(i => i * 0.005).ToArray(), 5000);
            Assert.True(w > 5000, $"width {w}");
            Assert.True(w <= 10000, $"width {w}");
        }

        [Fact]
        public void The_frieze_grows_at_most_to_twice_its_width() =>
            Assert.Equal(10000, TimelineSlide.FitWidth(Enumerable.Repeat(0.5, 30).ToArray(), 5000));

        [Theory]
        [InlineData(20, 9000)]
        [InlineData(40, 9000)]
        [InlineData(60, 13500)]
        [InlineData(100, 22500)]
        [InlineData(200, 22500)]
        public void The_play_periods_scroll_longer_when_the_list_is_long(int rows, double ms) =>
            Assert.Equal(ms, GanttSlide.ScrollMsFor(rows));
    }
}
