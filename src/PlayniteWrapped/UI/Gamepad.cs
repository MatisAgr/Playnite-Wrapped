using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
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

        /// <summary>The item the controller is on: Theme.xaml rings it. Inherited, so the ring inside the item ("CursorRing") sees it.</summary>
        public static readonly DependencyProperty SelectedProperty = DependencyProperty.RegisterAttached(
            "Selected", typeof(bool), typeof(Gamepad), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));
        public static bool GetSelected(DependencyObject d) => (bool)d.GetValue(SelectedProperty);
        public static void SetSelected(DependencyObject d, bool on) => d.SetValue(SelectedProperty, on);

        private readonly DispatcherTimer timer;
        private readonly Func<Key, bool> press;
        private ushort previous;

        // Fullscreen Playnite reads the controller too and sends it to its own window whenever Wrapped is not the active one:
        // its handling is turned off while Wrapped reads the controller, and back on afterwards.
        // shortcut: reaches Playnite internals (PlayniteApplication.Current.GameController) by reflection; if an update renames them, the launcher gets the input again.
        private readonly object playnitePad;
        private readonly PropertyInfo playniteHandling;
        private readonly bool playniteWasOn;
        private bool muted;

        public Gamepad(Func<Key, bool> press)
        {
            this.press = press;
            try
            {
                var app = Type.GetType("Playnite.PlayniteApplication, Playnite")?.GetProperty("Current")?.GetValue(null);
                playnitePad = app?.GetType().GetProperty("GameController")?.GetValue(app);
                playniteHandling = playnitePad?.GetType().GetProperty("StandardProcessingEnabled");
                playniteWasOn = playniteHandling != null && (bool)playniteHandling.GetValue(playnitePad);
            }
            catch (Exception) { playniteHandling = null; }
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
                // No controller on slot 0: a pad XInput does not see (a DualSense) still goes through Playnite.
                if (XInputGetState(0, out s) != 0) { previous = 0; MutePlaynite(false); return; }
            }
            catch (Exception) { timer.Stop(); return; } // no XInput on this system
            MutePlaynite(true); // every tick: Playnite turns its handling back on whenever it gets the focus back
            var down = Pressed(previous, s.Buttons);
            previous = s.Buttons;
            for (var i = 0; i < Bits.Length; i++)
                if ((down & Bits[i]) != 0) press(Keys[i]);
        }

        private void MutePlaynite(bool mute)
        {
            if (playniteHandling == null || (!mute && !muted)) return;
            playniteHandling.SetValue(playnitePad, !mute && playniteWasOn);
            muted = mute;
        }

        public void Dispose()
        {
            timer.Stop();
            MutePlaynite(false);
        }
    }
}
