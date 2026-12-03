using PlayniteWrapped.UI;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class PickerFanTests
    {
        [Fact]
        public void No_cover_gives_no_card() => Assert.Empty(PeriodPickerView.FanSlots(0));

        [Fact]
        public void Top_game_always_takes_the_front_slot()
        {
            Assert.Equal(new[] { 2 }, PeriodPickerView.FanSlots(1));
            Assert.Equal(new[] { 1, 2 }, PeriodPickerView.FanSlots(2));
            Assert.Equal(new[] { 0, 1, 2 }, PeriodPickerView.FanSlots(3));
        }
    }
}
