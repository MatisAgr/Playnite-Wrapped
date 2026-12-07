using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class TotalTimeSlide : SlideBase
    {
        private static readonly Random random = new Random();
        private double hours;
        private string hoursFormat;
        private List<string> facts = new List<string>();
        private int factIndex;

        public override bool ForOneGame => true;
        public TotalTimeSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.TotalTime > TimeSpan.Zero;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Featured = lib.Find((r.TopGames.ElementAtOrDefault(1) ?? r.TopGames.FirstOrDefault())?.GameId ?? Guid.Empty);
            hours = Format.Hours(r.TotalTime);
            hoursFormat = Format.HoursFormat(r.TotalTime);
            Lead.Text = Loc.Get("LOCWrapped_TotalTime_Lead");
            Unit.Text = Loc.Get("LOCWrapped_TotalTime_Unit");
            facts = FunFacts.For(r.TotalTime, r.Period).OrderBy(_ => random.Next()).Select(f => Describe(f, r.Period.Kind)).ToList();
            Fact.Text = facts.FirstOrDefault();
            NextFact.ToolTip = Loc.Get("LOCWrapped_FunFact_Next");
            NextFact.Visibility = facts.Count > 1 ? Visibility.Visible : Visibility.Collapsed;

            if (r.PreviousTotalTime is TimeSpan prev && prev > TimeSpan.Zero)
            {
                var delta = (r.TotalTime.TotalSeconds - prev.TotalSeconds) / prev.TotalSeconds;
                var key = delta >= 0 ? "LOCWrapped_Trend_Up" : "LOCWrapped_Trend_Down";
                // "8 931 % de plus" reads as noise: past ×4, say how many times more.
                TrendIcon.Text = delta >= 0 ? "\uE74A" : "\uE74B";
                TrendText.Text = (delta >= 3
                    ? Loc.Format("LOCWrapped_Trend_Times", (r.TotalTime.TotalSeconds / prev.TotalSeconds).ToString("N0", Loc.Culture), Format.PreviousLabel(r.Period))
                    : Loc.Format(key, Format.Percent(Math.Abs(delta)), Format.PreviousLabel(r.Period)));
                var accent = ArtCache.Accent(Featured);
                Trend.Background = new SolidColorBrush(ArtCache.Mix(accent, Colors.White, 0.35));
                TrendText.SetResourceReference(ForegroundProperty, "Ink");
                TrendIcon.SetResourceReference(ForegroundProperty, "Ink");
                Trend.Visibility = Visibility.Visible;
            }
        }

        private static string Describe(FunFact f, PeriodKind kind)
        {
            var key = "LOCWrapped_Fact_" + f.Key + (f.Key == "PeriodShare" ? "_" + kind : "");
            var value = f.IsFraction ? f.Value.ToString(f.Value < 0.1 ? "P1" : "P0", Loc.Culture)
                : f.Value >= 10 ? Math.Round(f.Value).ToString("N0", Loc.Culture) : f.Value.ToString("0.#", Loc.Culture);
            return Loc.Format(key, value);
        }

        private void NextFact_Click(object sender, RoutedEventArgs e)
        {
            factIndex = (factIndex + 1) % facts.Count;
            Fact.Text = facts[factIndex];
            Anim.FadeUp(Fact, 0, 16, 450);
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(HeroRow, 150, 60, 1000);
            Anim.CountUp(Hours, hours, hoursFormat, 1900, 150);
            Anim.FadeUp(FactRow, 1500);
            if (Trend.Visibility == Visibility.Visible) Anim.Reveal(Trend, 2100, 0.8, 700);
        }
    }
}
