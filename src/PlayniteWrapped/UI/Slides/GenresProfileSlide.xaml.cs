using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class GenresProfileSlide : SlideBase
    {
        private const double Radius = 255, Thickness = 62, GapDegrees = 1.6;
        private static readonly Color OtherColor = Color.FromRgb(0x5A, 0x54, 0x70);

        public GenresProfileSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Genres.Count > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Featured = r.TopGames.Select(t => lib.Find(t.GameId)).FirstOrDefault(g => g != null);
            var accent = ArtCache.Mix(ArtCache.Accent(Featured), Colors.White, 0.25);
            Lead.Text = Loc.Get("LOCWrapped_Genres_Lead");
            TopShare.Text = Format.Percent(r.Genres[0].Fraction);
            TopGenre.Text = Format.ShareName(r.Genres[0].Name);

            double start = -90;
            for (var i = 0; i < r.Genres.Count; i++)
            {
                var g = r.Genres[i];
                // Ranked tints of the featured game's colour, fading towards the ink as share drops.
                var color = g.Name == ShareItem.OtherKey ? OtherColor : ArtCache.Mix(accent, Color.FromRgb(0x2A, 0x22, 0x55), i * 0.13);
                var sweep = g.Fraction * 360;
                var arc = Arc(start, sweep - (r.Genres.Count > 1 ? GapDegrees : 0), color);
                Arcs.Children.Add(arc);
                start += sweep;

                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
                row.Children.Add(new Ellipse { Width = 22, Height = 22, Fill = new SolidColorBrush(color), Margin = new Thickness(0, 0, 20, 0), VerticalAlignment = VerticalAlignment.Center });
                var pct = new TextBlock { Text = Format.Percent(g.Fraction), FontSize = 32, Margin = new Thickness(24, 0, 0, 0) };
                pct.SetResourceReference(StyleProperty, "Lead");
                DockPanel.SetDock(pct, Dock.Right);
                row.Children.Add(pct);
                var name = new TextBlock { Text = Format.ShareName(g.Name), FontSize = 32, TextTrimming = TextTrimming.CharacterEllipsis };
                name.SetResourceReference(StyleProperty, "Lead");
                name.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                row.Children.Add(name);
                Legend.Children.Add(row);
            }

            ProfileLead.Text = Loc.Get("LOCWrapped_Profile_Lead");
            ProfileName.Text = Loc.Get("LOCWrapped_Profile_" + r.Profile);
            ProfileDesc.Text = Loc.Get("LOCWrapped_Profile_" + r.Profile + "_Desc");
        }

        internal static Path Arc(double startDeg, double sweepDeg, Color color)
        {
            sweepDeg = Math.Max(0.5, Math.Min(359.9, sweepDeg));
            const double c = 300;
            Point At(double deg) => new Point(c + Radius * Math.Cos(deg * Math.PI / 180), c + Radius * Math.Sin(deg * Math.PI / 180));
            var figure = new PathFigure { StartPoint = At(startDeg), IsClosed = false };
            figure.Segments.Add(new ArcSegment(At(startDeg + sweepDeg), new Size(Radius, Radius), 0, sweepDeg > 180, SweepDirection.Clockwise, true));
            var geo = new PathGeometry(new[] { figure });
            geo.Freeze();
            return new Path
            {
                Data = geo, Stroke = new SolidColorBrush(color), StrokeThickness = Thickness,
                RenderTransformOrigin = new Point(0.5, 0.5), Width = 600, Height = 600
            };
        }

        public override void PlayIn()
        {
            // The ring "draws" segment by segment: each one swings in from a few degrees back.
            var i = 0;
            foreach (UIElement arc in Arcs.Children)
            {
                var rot = new RotateTransform(-24, 300, 300);
                arc.RenderTransform = rot;
                arc.Opacity = 0;
                var delay = 150 + 130 * i++;
                arc.Restart(OpacityProperty, Anim.To(0, 1, 500, delay, Anim.Soft));
                rot.Restart(RotateTransform.AngleProperty, Anim.To(-24, 0, 1100, delay));
            }
            Anim.Reveal(RingCenter, 600, 0.85, 900);
            Anim.FadeUp(Lead, 100);
            Anim.Stagger(Legend.Children.Cast<UIElement>(), 110, 400, 30);
            Anim.FadeUp(ProfileLead, 1900);
            Anim.Reveal(ProfileName, 2100, 0.9, 1000);
            Anim.FadeUp(ProfileDesc, 2500);
        }

        public override TimeSpan Duration => TimeSpan.FromSeconds(9);
    }
}
