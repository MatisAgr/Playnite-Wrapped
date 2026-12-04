using System;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Threading;

namespace PlayniteWrapped.UI
{
    /// <summary>Polls the first XInput controller and turns button presses into the keys the window already handles.</summary>
    public sealed class Gamepad : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct XInputState
        {
            public uint PacketNumber;
            public ushort Buttons;
            public byte LeftTrigger, RightTrigger;
            public short ThumbLX, ThumbLY, ThumbRX, ThumbRY;
        }

        [DllImport("xinput1_4.dll")]
        private static extern int XInputGetState(int userIndex, out XInputState state);

        // XInput button bits → keys. B is Escape: back out of the story, the quiz or the help.
        private static readonly ushort[] Bits = { 0x0001, 0x0002, 0x0004, 0x0008, 0x1000, 0x2000, 0x4000, 0x8000, 0x0010, 0x0100, 0x0200 };
        private static readonly Key[] Keys = { Key.Up, Key.Down, Key.Left, Key.Right, Key.Enter, Key.Escape, Key.Space, Key.Q, Key.Enter, Key.PageUp, Key.Tab };

        private readonly DispatcherTimer timer;
        private readonly Func<Key, bool> press;
        private ushort previous;

        public Gamepad(Func<Key, bool> press)
        {
            this.press = press;
            timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            timer.Tick += (_, __) => Poll();
            timer.Start();
        }

        /// <summary>Bits newly pressed since the last poll.</summary>
        public static ushort Pressed(ushort before, ushort now) => (ushort)(now & ~before);

        private void Poll()
        {
            XInputState s;
            try
            {
                if (XInputGetState(0, out s) != 0) { previous = 0; return; } // no controller on slot 0
            }
            catch (Exception) { timer.Stop(); return; } // no XInput on this system
            var down = Pressed(previous, s.Buttons);
            previous = s.Buttons;
            for (var i = 0; i < Bits.Length; i++)
                if ((down & Bits[i]) != 0) press(Keys[i]);
        }

        public void Dispose() => timer.Stop();
    }
}
