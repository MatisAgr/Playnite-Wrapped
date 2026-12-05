using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PlayniteWrapped.Localization;

namespace PlayniteWrapped.UI
{
    /// <summary>Help bars in controller buttons (A, B, D-pad, LB/RB) for when the controller is in use.</summary>
    public static class PadHints
    {
        public const string DPad = "dpad", A = "A", B = "B", Bumpers = "LBRB";

        /// <summary>A row of button badges, each followed by its label: pairs of (button, Loc key).</summary>
        public static StackPanel Build(double size, params string[] pairs)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            for (var i = 0; i + 1 < pairs.Length; i += 2)
            {
                var badge = Badge(pairs[i], size);
                badge.Margin = new Thickness(i == 0 ? 0 : size * 1.1, 0, size * 0.35, 0);
                badge.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(badge);
                var label = new TextBlock { Text = Loc.Get(pairs[i + 1]), VerticalAlignment = VerticalAlignment.Center };
                label.SetResourceReference(FrameworkElement.StyleProperty, "Small");
                label.FontSize = size * 0.75;
                row.Children.Add(label);
            }
            return row;
        }

        private static FrameworkElement Badge(string button, double size)
        {
            if (button == DPad)
            {
                // A plus sign: the cross itself.
                var cross = new Path { Data = Geometry.Parse("M10,0 H20 V10 H30 V20 H20 V30 H10 V20 H0 V10 H10 Z"), Stretch = Stretch.Uniform, Width = size, Height = size };
                cross.SetResourceReference(Shape.FillProperty, "Paper");
                return cross;
            }
            if (button == Bumpers)
            {
                var pair = new StackPanel { Orientation = Orientation.Horizontal };
                pair.Children.Add(Bumper("LB", size));
                var rb = Bumper("RB", size);
                rb.Margin = new Thickness(size * 0.2, 0, 0, 0);
                pair.Children.Add(rb);
                return pair;
            }
            // Face buttons in the colours printed on Xbox controllers.
            var color = button == A ? Color.FromRgb(0x6C, 0xC2, 0x4A) : Color.FromRgb(0xF2, 0x5C, 0x54);
            return new Border
            {
                Width = size, Height = size, CornerRadius = new CornerRadius(size / 2), Background = new SolidColorBrush(color),
                Child = Letter(button, size * 0.58, Brushes.White)
            };
        }

        private static FrameworkElement Bumper(string text, double size)
        {
            var b = new Border { Height = size * 0.85, Padding = new Thickness(size * 0.25, 0, size * 0.25, 0), CornerRadius = new CornerRadius(size * 0.22), Background = new SolidColorBrush(Color.FromArgb(0x40, 255, 255, 255)) };
            var t = Letter(text, size * 0.48, null);
            t.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
            b.Child = t;
            return b;
        }

        private static TextBlock Letter(string text, double size, Brush brush)
        {
            var t = new TextBlock { Text = text, FontSize = size, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            if (brush != null) t.Foreground = brush;
            t.SetResourceReference(TextBlock.FontFamilyProperty, "DisplayFont");
            return t;
        }

        /// <summary>Puts the pad bar where the keyboard bar is, and shows whichever matches the last input used.</summary>
        public static void Swap(FrameworkElement keyboard, FrameworkElement pad)
        {
            pad.HorizontalAlignment = keyboard.HorizontalAlignment;
            pad.VerticalAlignment = keyboard.VerticalAlignment;
            pad.Margin = keyboard.Margin;
            pad.Opacity = Math.Max(keyboard.Opacity, 0.85); // the badges' colours need it
            ((Panel)keyboard.Parent).Children.Add(pad);
            Action update = () =>
            {
                keyboard.Visibility = Gamepad.InUse ? Visibility.Collapsed : Visibility.Visible;
                pad.Visibility = Gamepad.InUse ? Visibility.Visible : Visibility.Collapsed;
            };
            update();
            // Subscribed while on screen only: the event is static, it would keep a closed view alive.
            pad.Loaded += (_, __) => { Gamepad.InUseChanged -= update; Gamepad.InUseChanged += update; update(); };
            pad.Unloaded += (_, __) => Gamepad.InUseChanged -= update;
        }
    }
}
