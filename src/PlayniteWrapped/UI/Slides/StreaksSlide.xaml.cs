using System;
using System.Collections.Generic;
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
    public partial class StreaksSlide : SlideBase
    {
        private const double StripWidth = 1620, StripHeight = 200;

        public override bool ForOneGame => true;
        public StreaksSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.ActiveDays >= 2;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Featured = r.TopGames.Skip(2).Concat(r.TopGames).Select(t => lib.Find(t.GameId)).FirstOrDefault(g => g != null);
            var accent = ArtCache.Mix(ArtCache.Accent(Featured), Colors.White, 0.35);
            Lead.Text = Loc.Get("LOCWrapped_Streak_Lead");
            Days.Text = r.LongestStreakDays.ToString("N0", Loc.Culture);
            Unit.Text = Loc.Get(r.LongestStreakDays == 1 ? "LOCWrapped_Streak_Day_One" : "LOCWrapped_Streak_Day_Many");
            var start = r.LongestStreakStart ?? r.Period.Start;
            var end = start.AddDays(r.LongestStreakDays - 1);
            Range.Text = r.LongestStreakDays > 1 ? Loc.Format("LOCWrapped_Streak_Range", Format.Day(start), Format.Day(end)) : Format.Day(start);
            Break.Text = r.LongestBreakDays > 0 ? Format.Count("LOCWrapped_Streak_Break", r.LongestBreakDays) : Loc.Get("LOCWrapped_Streak_NoBreak");

            // One bar per day of the period, height by time played; the streak is lit in the game's colour.
            var days = r.Period.Days;
            var slot = StripWidth / days;
            var max = r.SecondsByDay.Values.DefaultIfEmpty(1).Max();
            for (var i = 0; i < days; i++)
            {
                var day = r.Period.Start.AddDays(i);
                r.SecondsByDay.TryGetValue(day, out var sec);
                var inStreak = day >= start && day <= end;
                var h = sec <= 0 ? 6 : 16 + (StripHeight - 16) * Math.Sqrt(sec / max);
                var bar = new Rectangle
                {
                    Width = Math.Max(2, slot * 0.68), Height = h, RadiusX = Math.Min(6, slot * 0.3), RadiusY = Math.Min(6, slot * 0.3),
                    Fill = sec <= 0 ? new SolidColorBrush(Color.FromArgb(0x22, 255, 255, 255))
                        : new SolidColorBrush(inStreak ? accent : Color.FromArgb(0x88, 255, 255, 255)),
                    RenderTransformOrigin = new Point(0.5, 1),
                };
                Canvas.SetLeft(bar, i * slot);
                Canvas.SetTop(bar, StripHeight - h);
                Strip.Children.Add(bar);
            }

            // Time marks under the bars: months for a year, weeks for a month, days for a week.
            var c = Loc.Culture;
            foreach (var i in AxisDays(r.Period))
            {
                var day = r.Period.Start.AddDays(i);
                var text = r.Period.Kind == PeriodKind.Year ? day.ToString("MMM", c).TrimEnd('.')
                    : r.Period.Kind == PeriodKind.Month ? day.ToString("d MMM", c).TrimEnd('.')
                    : day.ToString("ddd", c).TrimEnd('.');
                var label = Text(c.TextInfo.ToTitleCase(text), "Small", 22);
                label.Opacity = 0.7;
                // A week centres each name under its bar; longer periods start the mark at the day.
                label.Width = r.Period.Kind == PeriodKind.Week ? slot : double.NaN;
                label.TextAlignment = r.Period.Kind == PeriodKind.Week ? TextAlignment.Center : TextAlignment.Left;
                Canvas.SetLeft(label, i * slot - (r.Period.Kind == PeriodKind.Week ? slot * 0.16 : 0));
                Axis.Children.Add(label);
            }
        }

        /// <summary>Day indexes (from the period start) that get a time mark under the strip.</summary>
        public static IEnumerable<int> AxisDays(Period p)
        {
            if (p.Kind == PeriodKind.Week) return Enumerable.Range(0, p.Days);
            if (p.Kind == PeriodKind.Month) return Enumerable.Range(0, p.Days).Where(i => i % 7 == 0);
            return Enumerable.Range(0, 12).Select(m => (int)(p.Start.AddMonths(m) - p.Start).TotalDays);
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Days, 150, 60, 1000);
            Anim.FadeUp(Unit, 300);
            Anim.FadeUp(Range, 450);
            // The timeline draws itself left to right in about 1.4 s, whatever the period length.
            var step = 1400.0 / Strip.Children.Count;
            var i = 0;
            foreach (UIElement bar in Strip.Children)
            {
                var s = new ScaleTransform(1, 0);
                bar.RenderTransform = s;
                s.Restart(ScaleTransform.ScaleYProperty, Anim.To(0, 1, 700, 600 + step * i++));
            }
            Anim.FadeUp(Axis, 1200, 16, 700);
            Anim.FadeUp(Break, 2000);
        }
    }
}
