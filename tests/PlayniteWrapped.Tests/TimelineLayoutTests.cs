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
        [InlineData(PeriodKind.Year, 200)]
        [InlineData(PeriodKind.All, 100)]
        public void The_frieze_keeps_a_set_number_of_games(PeriodKind kind, int max) =>
            Assert.Equal(max, TimelineSlide.MaxGames(kind));

        [Fact]
        public void Games_far_apart_stay_at_their_date() =>
            Assert.Equal(new[] { 0.0, 1000, 2000 }, TimelineSlide.Spread(new[] { 0.0, 0.2, 0.4 }, 5000));

        [Fact]
        public void Games_started_together_are_pushed_a_quarter_cover_apart() =>
            Assert.Equal(new[] { 500.0, 527, 554 }, TimelineSlide.Spread(new[] { 0.5, 0.5, 0.5 }, 1000));

        [Fact]
        public void Games_after_a_crowd_keep_their_distance_from_it() =>
            Assert.Equal(new[] { 100.0, 127, 927 }, TimelineSlide.Spread(new[] { 0.1, 0.1, 0.9 }, 1000));

        [Fact]
        public void Months_never_get_closer_than_their_usual_spacing()
        {
            // A crowd in July pushes late-July games into August; September must not slide back towards August.
            var f = new[] { 0.55, 0.55, 0.55, 0.55, 0.55, 0.6 };
            var spread = TimelineSlide.Spread(f, 1000);
            var aug = TimelineSlide.MapX(0.58, f, spread, 1000);
            var sep = TimelineSlide.MapX(0.67, f, spread, 1000);
            Assert.True(sep - aug >= 90, $"August {aug}, September {sep}");
        }

        [Fact]
        public void A_few_games_fit_the_screen_without_scrolling()
        {
            var width = TimelineSlide.FitWidth(new[] { 0.1, 0.5, 0.9 }, 5110, out var baseWidth);
            Assert.Equal(1620, baseWidth);
            Assert.Equal(1620, width);
        }

        [Fact]
        public void Many_games_take_the_narrower_of_the_two_layouts()
        {
            // 100 games on the same day: pushed apart either way, the screen-wide layout ends narrower.
            var f = Enumerable.Repeat(0.5, 100).ToArray();
            var width = TimelineSlide.FitWidth(f, 5110, out var baseWidth);
            Assert.Equal(1620, baseWidth);
            Assert.Equal(1620 + 99 * 27, width, 6);
        }

        [Fact]
        public void Dates_after_a_crowd_move_right_by_the_push()
        {
            var f = new[] { 0.5, 0.5 };
            var spread = TimelineSlide.Spread(f, 1000);
            Assert.Equal(400, TimelineSlide.MapX(0.4, f, spread, 1000));
            Assert.Equal(627, TimelineSlide.MapX(0.6, f, spread, 1000));
        }

        [Theory]
        [InlineData(PeriodKind.Week, 40)]
        [InlineData(PeriodKind.Month, 65)]
        [InlineData(PeriodKind.Year, 100)]
        public void The_play_periods_keep_at_most_100_games(PeriodKind kind, int max) =>
            Assert.Equal(max, GanttSlide.MaxGames(kind));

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
    }
}
