using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Threading;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// Polls the first XInput controller: the D-pad or left stick (repeating while held), A, B, LB and RB, as keys.
    /// No button runs a feature directly: the window moves its focus with the directions and A activates it.
    /// </summary>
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

        public const ushort Up = 0x0001, Down = 0x0002, Left = 0x0004, Right = 0x0008, Directions = 0x000F;
        // XInput button bits → keys: D-pad, A, B, LB, RB.
        private static readonly ushort[] Bits = { Up, Down, Left, Right, 0x1000, 0x2000, 0x0100, 0x0200 };
        private static readonly Key[] Keys = { Key.Up, Key.Down, Key.Left, Key.Right, Key.Enter, Key.Escape, Key.PageUp, Key.PageDown };
        private const int StickDeadZone = 16000, RepeatDelayMs = 400, RepeatMs = 130;

        /// <summary>True since the controller was last used, false since a key was: the help bars show the matching buttons.</summary>
        public static bool InUse { get; private set; }
        public static event Action InUseChanged;

        public static void SetInUse(bool on)
        {
            if (on == InUse) return;
            InUse = on;
            InUseChanged?.Invoke();
        }

        private readonly DispatcherTimer timer;
        private readonly Action<Key> press;
        private ushort previous;
        private int repeatAt;

        // Fullscreen Playnite reads the controller too and sends it to its own window whenever Wrapped is not the active one:
        // its handling is turned off while Wrapped reads the controller, and back on afterwards.
        // shortcut: reaches Playnite internals (PlayniteApplication.Current.GameController) by reflection; if an update renames them, the launcher gets the input again.
        private readonly object playnitePad;
        private readonly PropertyInfo playniteHandling;
        private readonly bool playniteWasOn;
        private bool muted;

        public Gamepad(Action<Key> press)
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

        /// <summary>The left stick as a D-pad direction: the axis pushed furthest, past the dead zone (y grows upwards).</summary>
        public static ushort Stick(short x, short y)
        {
            if (Math.Abs((int)x) < StickDeadZone && Math.Abs((int)y) < StickDeadZone) return 0;
            if (Math.Abs((int)x) >= Math.Abs((int)y)) return x > 0 ? Right : Left;
            return y > 0 ? Up : Down;
        }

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
            var buttons = (ushort)(s.Buttons | Stick(s.ThumbLX, s.ThumbLY));
            var down = Pressed(previous, buttons);
            // A direction held keeps moving, after a pause.
            var now = Environment.TickCount;
            var held = buttons & Directions;
            if (held == 0 || held != (previous & Directions)) repeatAt = now + RepeatDelayMs;
            else if (now - repeatAt >= 0) { down |= (ushort)held; repeatAt = now + RepeatMs; }
            previous = buttons;
            for (var i = 0; i < Bits.Length; i++)
                if ((down & Bits[i]) != 0) { SetInUse(true); press(Keys[i]); }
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
