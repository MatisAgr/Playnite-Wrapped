using System;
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
        private double hours;

        public TotalTimeSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.TotalTime > TimeSpan.Zero;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Featured = lib.Find((r.TopGames.ElementAtOrDefault(1) ?? r.TopGames.FirstOrDefault())?.GameId ?? Guid.Empty);
            hours = Format.Hours(r.TotalTime);
            Lead.Text = Loc.Get("LOCWrapped_TotalTime_Lead");
            Unit.Text = Loc.Get("LOCWrapped_TotalTime_Unit");
            Films.Text = Loc.Format("LOCWrapped_TotalTime_Films", Math.Round(r.FilmEquivalent).ToString("N0"));

            if (r.PreviousTotalTime is TimeSpan prev && prev > TimeSpan.Zero)
            {
                var delta = (r.TotalTime.TotalSeconds - prev.TotalSeconds) / prev.TotalSeconds;
                var key = delta >= 0 ? "LOCWrapped_Trend_Up" : "LOCWrapped_Trend_Down";
                TrendText.Text = (delta >= 0 ? "▲  " : "▼  ") + Loc.Format(key, Format.Percent(Math.Abs(delta)), Format.PreviousLabel(r.Period));
                var accent = ArtCache.Accent(Featured);
                Trend.Background = new SolidColorBrush(ArtCache.Mix(accent, Colors.White, 0.35));
                TrendText.SetResourceReference(ForegroundProperty, "Ink");
                Trend.Visibility = Visibility.Visible;
            }
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(HeroRow, 150, 60, 1000);
            Anim.CountUp(Hours, hours, "{0:N0}", 1900, 150);
            Anim.FadeUp(Films, 1500);
            if (Trend.Visibility == Visibility.Visible) Anim.Reveal(Trend, 2100, 0.8, 700);
        }
    }
}
