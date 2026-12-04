using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class GenerationSlide : SlideBase
    {
        // First release year of each console generation, matched to LOCWrapped_Era_0..7.
        private static readonly int[] EraStarts = { 0, 1983, 1990, 1996, 2001, 2006, 2013, 2020 };
        private int year;

        public GenerationSlide() { InitializeComponent(); }

        internal static string EraName(int year) => Loc.Get("LOCWrapped_Era_" + (EraStarts.Count(s => year >= s) - 1));

        public override bool HasData(WrappedReport r) => r.HeartYear.HasValue;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            year = r.HeartYear.Value;
            Lead.Text = Loc.Get("LOCWrapped_Generation_Lead");
            Era.Text = EraName(year);
            GuessLead.Text = Loc.Get("LOCWrapped_Generation_GuessLead");
            GuessText.Text = Loc.Format("LOCWrapped_Generation_Guess", r.GuessedAge);
            GuessWhy.Text = Loc.Format("LOCWrapped_Generation_GuessWhy", r.OldYear);

            // A shelf of the period's games from oldest to newest, sampled evenly.
            var dated = r.PlayedGames.Select(lib.Find).Where(g => g?.ReleaseYear != null).OrderBy(g => g.ReleaseYear).ToList();
            var n = System.Math.Min(5, dated.Count);
            var picks = Enumerable.Range(0, n).Select(i => dated[n == 1 ? 0 : i * (dated.Count - 1) / (n - 1)]).Distinct().ToList();
            Featured = r.PlayedGames.Select(lib.Find).FirstOrDefault(g => g?.ReleaseYear == year) ?? picks.FirstOrDefault();
            foreach (var g in picks)
            {
                var item = new StackPanel { Margin = new Thickness(14, 0, 14, 0) };
                item.Children.Add(CoverTile(g, 150, 10));
                var t = Text(g.ReleaseYear.ToString(), "Headline", 34);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                t.Margin = new Thickness(0, 16, 0, 0);
                item.Children.Add(t);
                Shelf.Children.Add(item);
            }
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Year, 150, 60, 1000);
            Anim.CountUp(Year, year, "{0:0}", 1600, 150);
            Anim.FadeUp(Era, 900);
            Anim.Stagger(Shelf.Children.Cast<UIElement>(), 160, 500, 60);
            Anim.Reveal(Guess, 2200, 0.9, 900);
        }

        public override System.TimeSpan Duration => System.TimeSpan.FromSeconds(8);
    }
}
