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
    /// <summary>Share of play time on new releases, recent games and classics, as a ring.</summary>
    public partial class ReleaseAgesSlide : SlideBase
    {
        private const double GapDegrees = 1.6;
        // New, Recent, Classic: gold, violet, teal.
        private static readonly Color[] AgeColors = { Color.FromRgb(0xE2, 0xB6, 0x5A), Color.FromRgb(0x8B, 0x7C, 0xF6), Color.FromRgb(0x4F, 0xB3, 0xA9) };

        public ReleaseAgesSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.ReleaseAges.Count > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            // Same "this year" as Extras: the period's last day.
            var year = r.Period.End.AddDays(-1).Year;
            var top = r.ReleaseAges.OrderByDescending(a => a.Fraction).First();
            Featured = lib.Find(top.TopGame);
            Lead.Text = Loc.Get("LOCWrapped_ReleaseAges_Lead");
            TopShare.Text = Format.Percent(top.Fraction);
            TopName.Text = Loc.Get("LOCWrapped_ReleaseAges_" + top.Age);

            double start = -90;
            foreach (var a in r.ReleaseAges)
            {
                var color = AgeColors[(int)a.Age];
                var sweep = a.Fraction * 360;
                Arcs.Children.Add(GenresProfileSlide.Arc(start, sweep - (r.ReleaseAges.Count > 1 ? GapDegrees : 0), color));
                start += sweep;

                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 30) };
                var cover = CoverTile(lib.Find(a.TopGame), 110, 10);
                cover.Margin = new Thickness(0, 0, 36, 0);
                cover.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(cover, Dock.Left);
                row.Children.Add(cover);

                var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var head = new StackPanel { Orientation = Orientation.Horizontal };
                head.Children.Add(new Ellipse { Width = 24, Height = 24, Fill = new SolidColorBrush(color), Margin = new Thickness(0, 0, 18, 0), VerticalAlignment = VerticalAlignment.Center });
                head.Children.Add(Text(Format.Percent(a.Fraction), "Headline", 64));
                var name = Text(Loc.Get("LOCWrapped_ReleaseAges_" + a.Age), "Lead", 34);
                name.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                text.Children.Add(head);
                text.Children.Add(name);
                text.Children.Add(Text(Loc.Format("LOCWrapped_ReleaseAges_" + a.Age + "_Desc", year, year - 7, year - 1, year - 8), "Lead", 26));
                row.Children.Add(text);
                Rows.Children.Add(row);
            }
        }

        public override void PlayIn()
        {
            // The ring draws segment by segment, as on the genres slide.
            var i = 0;
            foreach (UIElement arc in Arcs.Children)
            {
                var rot = new RotateTransform(-24, 300, 300);
                arc.RenderTransform = rot;
                arc.Opacity = 0;
                var delay = 150 + 160 * i++;
                arc.Restart(OpacityProperty, Anim.To(0, 1, 500, delay, Anim.Soft));
                rot.Restart(RotateTransform.AngleProperty, Anim.To(-24, 0, 1100, delay));
            }
            Anim.Reveal(RingCenter, 600, 0.85, 900);
            Anim.FadeUp(Lead, 100);
            Anim.Stagger(Rows.Children.Cast<UIElement>(), 180, 500, 40);
        }

        public override TimeSpan Duration => TimeSpan.FromSeconds(8);
    }
}
