using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// A bubble under a sound button while it is hovered: what it is about, then it grows down to a volume slider
    /// bound to a setting. It stays open while the mouse is on the button or the bubble, and while the slider is dragged.
    /// </summary>
    public sealed class SoundBubble : Border
    {
        private const double TrackW = 240, ThumbD = 18;

        private readonly FrameworkElement anchor;
        private readonly Func<int> get;
        private readonly Action<int> set;
        private readonly Action commit;
        private readonly TextBlock title = Line(17, Colors.White), sub = Line(14, Color.FromArgb(0xD0, 255, 255, 255)),
            hint = Line(12, Color.FromArgb(0x80, 255, 255, 255)), percent = Line(14, Colors.White);
        private readonly Grid slider = new Grid { Width = TrackW, Height = 28, Background = Brushes.Transparent, Cursor = Cursors.Hand };
        private readonly Rectangle fill = Bar(Colors.White);
        private readonly Ellipse thumb = new Ellipse { Width = ThumbD, Height = ThumbD, Fill = Brushes.White, HorizontalAlignment = HorizontalAlignment.Left };
        private readonly ScaleTransform grow = new ScaleTransform(1, 0);
        private readonly DispatcherTimer closer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        private bool open, dragging;

        /// <summary>Asks for the texts just before the bubble opens, so they are never stale.</summary>
        public event Action Opening;

        /// <param name="commit">Runs once a change is done (released or wheeled): saving, a preview sound.</param>
        public SoundBubble(FrameworkElement anchor, Func<int> get, Action<int> set, Action commit)
        {
            this.anchor = anchor;
            this.get = get;
            this.set = set;
            this.commit = commit;
            HorizontalAlignment = HorizontalAlignment.Right;
            VerticalAlignment = VerticalAlignment.Top;
            MinWidth = 300;
            MaxWidth = 460;
            Background = new SolidColorBrush(Color.FromArgb(0xF2, 0x1B, 0x15, 0x40));
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x33, 255, 255, 255));
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(16);
            Padding = new Thickness(18, 10, 18, 10);
            Opacity = 0;
            IsHitTestVisible = false;
            RenderTransform = new TranslateTransform();

            title.FontWeight = FontWeights.SemiBold;
            title.TextWrapping = TextWrapping.Wrap;
            sub.TextTrimming = TextTrimming.CharacterEllipsis;
            sub.Margin = new Thickness(0, 2, 0, 0);
            hint.Margin = new Thickness(0, 6, 0, 0);
            slider.Children.Add(Bar(Color.FromArgb(0x40, 255, 255, 255)));
            slider.Children.Add(fill);
            slider.Children.Add(thumb);
            percent.VerticalAlignment = VerticalAlignment.Center;
            percent.Margin = new Thickness(14, 0, 0, 0);
            percent.MinWidth = 44;
            // LayoutTransform, not RenderTransform: the bubble's own height grows with the row, so it extends downwards.
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 2), LayoutTransform = grow, Children = { slider, percent } };
            Child = new StackPanel { Children = { title, sub, row, hint } };

            slider.MouseLeftButtonDown += (_, e) => { dragging = true; slider.CaptureMouse(); SetFrom(e.GetPosition(slider).X); e.Handled = true; };
            slider.MouseMove += (_, e) => { if (dragging) SetFrom(e.GetPosition(slider).X); };
            slider.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (!dragging) return; dragging = false; slider.ReleaseMouseCapture(); commit(); LaterClose(); };
            // The window navigates on clicks: none may go through the bubble.
            MouseLeftButtonDown += (_, e) => e.Handled = true;
            MouseLeftButtonUp += (_, e) => e.Handled = true;
            MouseWheel += (_, e) =>
            {
                // 5 % a notch (120); a touchpad's small deltas still move by at least 1 %.
                var step = (int)Math.Round(e.Delta / 24.0);
                Change(get() + (step != 0 ? step : Math.Sign(e.Delta)));
                commit();
                e.Handled = true;
            };

            anchor.MouseEnter += (_, __) => Open();
            anchor.MouseLeave += (_, __) => LaterClose();
            MouseEnter += (_, __) => closer.Stop();
            MouseLeave += (_, __) => LaterClose();
            closer.Tick += (_, __) => { closer.Stop(); if (!IsMouseOver && !anchor.IsMouseOver && !dragging) Close(); };
        }

        public void SetText(string titleText, string subText, string hintText)
        {
            title.Text = titleText;
            sub.Text = subText ?? "";
            sub.Visibility = string.IsNullOrEmpty(subText) ? Visibility.Collapsed : Visibility.Visible;
            hint.Text = hintText;
        }

        private void Open()
        {
            closer.Stop();
            if (open) return;
            open = true;
            Opening?.Invoke();
            Refresh();
            IsHitTestVisible = true;
            this.Restart(OpacityProperty, Anim.To(Opacity, 1, 200, 0, Anim.Soft));
            ((TranslateTransform)RenderTransform).Restart(TranslateTransform.YProperty, Anim.To(-10, 0, 260, 0, Anim.Out));
            grow.Restart(ScaleTransform.ScaleYProperty, Anim.To(grow.ScaleY, 1, 320, 140, Anim.Out));
        }

        private void LaterClose() { closer.Stop(); closer.Start(); }

        private void Close()
        {
            open = false;
            IsHitTestVisible = false;
            this.Restart(OpacityProperty, Anim.To(Opacity, 0, 160, 0, Anim.Soft));
            grow.Restart(ScaleTransform.ScaleYProperty, Anim.To(grow.ScaleY, 0, 160, 0, Anim.Soft));
        }

        private void SetFrom(double x) => Change((int)Math.Round(Math.Max(0, Math.Min(1, x / TrackW)) * 100));

        private void Change(int value)
        {
            set(Math.Max(0, Math.Min(100, value)));
            Refresh();
        }

        private void Refresh()
        {
            var v = get();
            fill.Width = TrackW * v / 100;
            thumb.Margin = new Thickness(Math.Max(0, Math.Min(TrackW - ThumbD, TrackW * v / 100 - ThumbD / 2)), 0, 0, 0);
            percent.Text = v + " %";
        }

        private static TextBlock Line(double size, Color color)
        {
            var t = new TextBlock { FontSize = size, Foreground = new SolidColorBrush(color) };
            t.SetResourceReference(TextBlock.FontFamilyProperty, "TextFont");
            return t;
        }

        private static Rectangle Bar(Color color) => new Rectangle
        {
            Height = 6, RadiusX = 3, RadiusY = 3, Fill = new SolidColorBrush(color),
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Width = TrackW
        };
    }
}
