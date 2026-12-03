using System;
using System.Globalization;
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
    public partial class HeatmapSlide : SlideBase
    {
        public HeatmapSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.SessionCount >= 3;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Featured = r.TopGames.Skip(1).Select(t => lib.Find(t.GameId)).FirstOrDefault(g => g != null)
                       ?? r.TopGames.Select(t => lib.Find(t.GameId)).FirstOrDefault(g => g != null);
            var color = ArtCache.Mix(ArtCache.Accent(Featured), Colors.White, 0.45);
            Title.Text = Loc.Get("LOCWrapped_Heatmap_Title");

            var first = (int)WrappedWindow.FirstDayOfWeek;
            var names = CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedDayNames;
            for (var d = 0; d < 7; d++)
            {
                var label = new TextBlock { Text = names[(first + d) % 7], FontSize = 26, VerticalAlignment = VerticalAlignment.Center };
                label.SetResourceReference(StyleProperty, "Small");
                DayLabels.Children.Add(label);
            }
            foreach (var h in new[] { 0, 6, 12, 18 })
            {
                var label = new TextBlock { Text = h + " h", FontSize = 24, HorizontalAlignment = HorizontalAlignment.Left };
                label.SetResourceReference(StyleProperty, "Small");
                label.Margin = new Thickness(h / 24.0 * 1510, 0, 0, 0); // 1510 ≈ grid width, labels sit at the start of their hour
                HourLabels.Children.Add(label);
            }

            var max = r.Heatmap.Max();
            var dayNames = CultureInfo.CurrentCulture.DateTimeFormat.DayNames;
            for (var d = 0; d < 7; d++)
                for (var h = 0; h < 24; h++)
                {
                    var v = max <= 0 ? 0 : r.Heatmap[d * 24 + h] / max;
                    Cells.Children.Add(new Rectangle
                    {
                        Margin = new Thickness(3), RadiusX = 6, RadiusY = 6,
                        Fill = v <= 0 ? new SolidColorBrush(Color.FromArgb(0x14, 255, 255, 255)) : new SolidColorBrush(color) { Opacity = 0.15 + 0.85 * v },
                        Tag = h,
                        ToolTip = Loc.Format("LOCWrapped_Tip_HeatCell", dayNames[(first + d) % 7], h,
                            Format.Duration(TimeSpan.FromSeconds(r.Heatmap[d * 24 + h])))
                    });
                }

            AddFact(Loc.Get("LOCWrapped_Chrono_" + r.Chronotype), Loc.Get("LOCWrapped_Chrono_" + r.Chronotype + "_Desc"));
            if (r.BusiestDay.HasValue)
                AddFact(Format.Day(r.BusiestDay.Value), Loc.Format("LOCWrapped_Heatmap_BusiestDay", Format.HoursShort(TimeSpan.FromSeconds(r.SecondsByDay[r.BusiestDay.Value]))));
            if (r.BusiestMonth.HasValue)
                AddFact(CultureInfo.CurrentCulture.TextInfo.ToTitleCase(CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(r.BusiestMonth.Value)), Loc.Get("LOCWrapped_Heatmap_BusiestMonth"));
        }

        private void AddFact(string head, string body)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 40, 0) };
            var h = new TextBlock { Text = head, FontSize = 60, LineHeight = 64 };
            h.SetResourceReference(StyleProperty, "Headline");
            var b = new TextBlock { Text = body, FontSize = 28, Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap };
            b.SetResourceReference(StyleProperty, "Lead");
            panel.Children.Add(h);
            panel.Children.Add(b);
            Facts.Children.Add(panel);
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            Anim.Stagger(DayLabels.Children.Cast<UIElement>(), 40, 150, 20);
            // Cells light up hour by hour, left to right.
            foreach (FrameworkElement cell in Cells.Children)
                Anim.Reveal(cell, 250 + 45 * (int)cell.Tag, 0.4, 600);
            Anim.FadeUp(HourLabels, 400);
            Anim.Stagger(Facts.Children.Cast<UIElement>(), 200, 1500, 40);
        }

        public override TimeSpan Duration => TimeSpan.FromSeconds(8);
    }
}
