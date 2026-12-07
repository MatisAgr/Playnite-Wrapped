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

        [Theory]
        [InlineData(0, 0)]      // the first rows show without scrolling
        [InlineData(9, 0)]      // row 10 ends at 600 px, inside the 690 px chart less one row
        [InlineData(11, 90)]    // row 12 ends at 720 px: the list moves just enough to keep it a row above the bottom
        [InlineData(99, 5310)]  // the last row stops at the list's end
        public void The_play_periods_scroll_only_once_the_reveal_nears_the_bottom(int row, double offset) =>
            Assert.Equal(offset, GanttSlide.ScrollFor(row, 100));

        [Fact]
        public void The_play_periods_scroll_at_one_speed_from_the_bottom_row_to_the_last()
        {
            // 20 rows appearing every 100 ms: row 9 is the last one that fits, row 19 the last of all.
            var span = GanttSlide.ScrollSpan(Enumerable.Range(0, 20).Select(i => 1000.0 + i * 100).ToList());
            Assert.Equal(1900, span.Key);
            Assert.Equal(2900, span.Value);
        }
    }
}
