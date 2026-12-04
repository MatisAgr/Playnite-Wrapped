using PlayniteWrapped.UI;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class GamepadTests
    {
        [Fact]
        public void Only_newly_pressed_buttons_fire()
        {
            Assert.Equal(0x1000, Gamepad.Pressed(0x0000, 0x1000)); // A pressed
            Assert.Equal(0, Gamepad.Pressed(0x1000, 0x1000));      // A held: no repeat
            Assert.Equal(0x0008, Gamepad.Pressed(0x1000, 0x1008)); // right added while A is held
        }
    }
}
