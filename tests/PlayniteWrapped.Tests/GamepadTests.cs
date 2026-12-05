using System.Windows;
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

        [Fact]
        public void The_stick_acts_as_the_d_pad_past_its_dead_zone()
        {
            Assert.Equal(0, Gamepad.Stick(8000, -9000));                 // resting / drifting
            Assert.Equal(Gamepad.Right, Gamepad.Stick(30000, 12000));
            Assert.Equal(Gamepad.Left, Gamepad.Stick(-30000, 0));
            Assert.Equal(Gamepad.Up, Gamepad.Stick(5000, 32767));        // y grows upwards
            Assert.Equal(Gamepad.Down, Gamepad.Stick(-20000, -32768));   // the axis pushed furthest wins
        }

        // A 3 × 2 grid of 100 × 50 cells, 20 apart, and a wide button under its left half.
        private static readonly Rect[] Cells =
        {
            new Rect(0, 0, 100, 50), new Rect(120, 0, 100, 50), new Rect(240, 0, 100, 50),
            new Rect(0, 70, 100, 50), new Rect(120, 70, 100, 50), new Rect(240, 70, 100, 50),
            new Rect(0, 200, 200, 60),
        };

        [Fact]
        public void The_focus_goes_to_the_neighbour_that_way()
        {
            Assert.Equal(1, PadFocus.Pick(Cells[0], Cells, 1, 0));   // right along the row
            Assert.Equal(4, PadFocus.Pick(Cells[1], Cells, 0, 1));   // down the column
            Assert.Equal(6, PadFocus.Pick(Cells[4], Cells, 0, 1));   // down to the wide button it overlaps
            Assert.Equal(3, PadFocus.Pick(Cells[6], Cells, 0, -1));  // back up: the nearest cell above
            Assert.Equal(-1, PadFocus.Pick(Cells[2], Cells, 1, 0));  // nothing further right
            Assert.Equal(-1, PadFocus.Pick(Cells[0], Cells, 0, -1)); // nothing above
        }
    }
}
