using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.UI
{
    /// <summary>Game artwork behind the slides, shaded with its colour. Shared by the window and the video export.</summary>
    public sealed class Backdrop : Grid
    {
        private readonly Image artA = Art(), artB = Art();
        private readonly GradientStop shade0 = Stop(0xF0, 0), shade1 = Stop(0xC8, 0.55), shade2 = Stop(0x70, 1);
        private Guid? game;
        private bool aOnTop;

        public Backdrop()
        {
            // Own panel: the cross-fade reorders the two images with ZIndex, which must not lift them over the shades.
            Children.Add(new Grid { Children = { artA, artB } });
            Children.Add(new Rectangle { Fill = new LinearGradientBrush(new GradientStopCollection { shade0, shade1, shade2 }, new Point(0, 0.5), new Point(1, 0.5)) });
            Children.Add(new Rectangle
            {
                Fill = new LinearGradientBrush(new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(0x80, 0, 0, 0), 0), new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.18),
                    new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.75), new GradientStop(Color.FromArgb(0x99, 0, 0, 0), 1)
                }, new Point(0, 0), new Point(0, 1))
            });
        }

        private static Image Art()
        {
            var i = new Image { Stretch = Stretch.UniformToFill, Opacity = 0 };
            RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
            return i;
        }

        private static GradientStop Stop(byte alpha, double offset) => new GradientStop(Color.FromArgb(alpha, 0x14, 0x0F, 0x2E), offset);

        /// <summary>Cross-fades to the game's artwork; false when it is already shown.</summary>
        public bool Show(GameInfo g)
        {
            if (g == null || game == g.Id) return false;
            game = g.Id;
            var incoming = aOnTop ? artB : artA;
            var outgoing = aOnTop ? artA : artB;
            aOnTop = !aOnTop;

            var art = ArtCache.Backdrop(g);
            incoming.Source = art;
            SetZIndex(incoming, 1); SetZIndex(outgoing, 0);
            incoming.Restart(OpacityProperty, Anim.To(0, art == null ? 0 : 1, 900, 0, Anim.Soft));
            outgoing.Restart(OpacityProperty, Anim.To(outgoing.Opacity, 0, 900, 0, Anim.Soft));
            if (!Perf.MovingBackground) incoming.RenderTransform = null; // still, even if it was moving before
            else if (art != null) Anim.KenBurns(incoming, 14);

            var ink = (Color)FindResource("InkColor");
            var tint = ArtCache.Mix(ink, ArtCache.Accent(g), 0.32);
            Tint(shade0, Color.FromArgb(0xF2, tint.R, tint.G, tint.B));
            Tint(shade1, Color.FromArgb(0xB0, tint.R, tint.G, tint.B));
            Tint(shade2, Color.FromArgb(0x40, tint.R, tint.G, tint.B));
            return true;
        }

        private static void Tint(GradientStop stop, Color to) =>
            Anim.Play(stop, GradientStop.ColorProperty, new ColorAnimation(to, TimeSpan.FromMilliseconds(900)) { EasingFunction = Anim.Soft }, restart: false);
    }
}
