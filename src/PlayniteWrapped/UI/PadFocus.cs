using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// A free focus that arrows or a controller move over everything clickable on screen, ringed through an adorner.
    /// Not WPF's keyboard focus: in fullscreen mode Wrapped is often not the active window, which has none.
    /// </summary>
    public sealed class PadFocus
    {
        private readonly Visual top;
        private FrameworkElement current;
        private Adorner ring;

        public PadFocus(Visual top) { this.top = top; }

        public FrameworkElement Current => current;
        /// <summary>The user is moving the focus around: when its element goes away, another takes its place.</summary>
        public bool Engaged { get; private set; }
        public Rect Last { get; private set; }

        /// <summary>Clickable: a button, or what the code base marks with the hand cursor (covers, podium choices, progress bars).</summary>
        public static bool Clickable(FrameworkElement f) => f is ButtonBase || f.Cursor == Cursors.Hand;

        /// <summary>The visible, enabled clickables under the root that lie on screen, outermost only.</summary>
        public List<FrameworkElement> Candidates(FrameworkElement root)
        {
            var found = new List<FrameworkElement>();
            var screen = new Rect(top is FrameworkElement t ? t.RenderSize : new Size(double.MaxValue, double.MaxValue));
            Walk(root, found, screen);
            return found;
        }

        private void Walk(DependencyObject d, List<FrameworkElement> found, Rect screen)
        {
            if (d is UIElement u && (!u.IsVisible || !u.IsHitTestVisible)) return;
            if (d is FrameworkElement f && Clickable(f))
            {
                if (f.IsEnabled && Bounds(f) is Rect r && r.IntersectsWith(screen)) found.Add(f);
                return;
            }
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(d); i++) Walk(VisualTreeHelper.GetChild(d, i), found, screen);
        }

        public Rect? Bounds(FrameworkElement f)
        {
            try { return f.TransformToAncestor(top).TransformBounds(new Rect(f.RenderSize)); }
            catch (InvalidOperationException) { return null; } // no longer under the window
        }

        public void Set(FrameworkElement f)
        {
            Drop();
            if (f == null) return;
            current = f;
            Engaged = true;
            Last = Bounds(f) ?? Last;
            current.IsVisibleChanged += Hidden;
            var layer = AdornerLayer.GetAdornerLayer(f);
            if (layer != null) layer.Add(ring = new Ring(f));
        }

        /// <summary>Forgets the focus on purpose (a new slide): the next move starts afresh.</summary>
        public void Clear()
        {
            Drop();
            Engaged = false;
        }

        private void Drop()
        {
            if (current == null) return;
            current.IsVisibleChanged -= Hidden;
            if (ring != null) AdornerLayer.GetAdornerLayer(current)?.Remove(ring);
            ring = null;
            current = null;
        }

        private void Hidden(object sender, DependencyPropertyChangedEventArgs e) { if (!(bool)e.NewValue) Drop(); }

        /// <summary>Moves to the nearest candidate that way, from the focused item or from where the lost one was.</summary>
        public bool Move(int dx, int dy, IList<FrameworkElement> all)
        {
            if (current == null && !Engaged) return false;
            var from = current != null ? Bounds(current) ?? Last : Last;
            var others = all.Where(f => f != current).ToList();
            var i = Pick(from, others.Select(f => Bounds(f) ?? Rect.Empty).ToList(), dx, dy);
            if (i < 0) return false;
            Set(others[i]);
            return true;
        }

        /// <summary>Clicks the focused item: a button's Click, or the mouse release the other clickables listen to.</summary>
        public bool Activate()
        {
            if (current == null) return false;
            if (current is ButtonBase b) b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            else current.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });
            return true;
        }

        /// <summary>The candidate whose centre is nearest the point, within max.</summary>
        public FrameworkElement Nearest(Point p, IEnumerable<FrameworkElement> all, double max)
        {
            FrameworkElement best = null;
            foreach (var f in all)
            {
                var r = Bounds(f);
                if (r == null) continue;
                var d = (Center(r.Value) - p).Length;
                if (d <= max) { max = d; best = f; }
            }
            return best;
        }

        public static Point Center(Rect r) => new Point(r.X + r.Width / 2, r.Y + r.Height / 2);

        /// <summary>
        /// Index of the rect to go to from <paramref name="from"/> in direction (dx, dy), or -1.
        /// Only rects ahead count; the distance ahead adds to twice the sideways gap, so a neighbour in the same row or column wins.
        /// </summary>
        public static int Pick(Rect from, IList<Rect> rects, int dx, int dy)
        {
            var c = Center(from);
            var best = -1;
            var bestScore = double.MaxValue;
            for (var i = 0; i < rects.Count; i++)
            {
                var r = rects[i];
                if (r.IsEmpty) continue;
                var o = Center(r);
                var ahead = dx != 0 ? (o.X - c.X) * dx : (o.Y - c.Y) * dy;
                if (ahead < 1) continue;
                var side = dx != 0 ? Gap(from.Top, from.Bottom, r.Top, r.Bottom) : Gap(from.Left, from.Right, r.Left, r.Right);
                var score = ahead + 2 * side;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        private static double Gap(double a0, double a1, double b0, double b1) => Math.Max(0, Math.Max(b0 - a1, a0 - b1));

        /// <summary>The "CursorRing" border of Theme.xaml around the focused element; pills get round ends.</summary>
        private sealed class Ring : Adorner
        {
            private readonly Border border = new Border();

            public Ring(FrameworkElement el) : base(el)
            {
                IsHitTestVisible = false;
                border.SetResourceReference(StyleProperty, "CursorRing");
                var h = el.ActualHeight;
                border.CornerRadius = new CornerRadius(h <= 72 ? h / 2 + 8 : 24);
                AddVisualChild(border);
            }

            protected override int VisualChildrenCount => 1;
            protected override Visual GetVisualChild(int index) => border;

            protected override Size MeasureOverride(Size constraint)
            {
                border.Measure(AdornedElement.RenderSize);
                return AdornedElement.RenderSize;
            }

            protected override Size ArrangeOverride(Size finalSize)
            {
                border.Arrange(new Rect(AdornedElement.RenderSize));
                return finalSize;
            }
        }
    }
}
