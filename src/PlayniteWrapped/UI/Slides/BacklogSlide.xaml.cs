using System.Linq;
using System.Windows;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    /// <summary>The never-launched pile, then one library game that fits the period's favourite genres.</summary>
    public partial class BacklogSlide : SlideBase
    {
        private const int PileCovers = 48;

        public BacklogSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Backlog.Count > 0 || r.Recommendation.HasValue;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            var hasPile = r.Backlog.Count > 0;
            Left.Visibility = hasPile ? Visibility.Visible : Visibility.Collapsed;
            Lead.Text = Loc.Get("LOCWrapped_Backlog_Lead");
            Count.Text = r.Backlog.Count.ToString("N0");
            Unit.Text = Loc.Get(r.Backlog.Count == 1 ? "LOCWrapped_Backlog_Unit_One" : "LOCWrapped_Backlog_Unit_Many");
            var owned = lib.Values.Count(g => !g.Hidden);
            Share.Text = owned == 0 ? "" : Loc.Format("LOCWrapped_Backlog_Share", Format.Percent(r.Backlog.Count / (double)owned));
            foreach (var g in r.Backlog.Select(lib.Find).Where(g => g?.CoverPath != null).Take(PileCovers))
            {
                var c = CoverTile(g, 150, 10);
                c.Margin = new Thickness(10);
                Pile.Children.Add(c);
            }

            var pick = r.Recommendation.HasValue ? lib.Find(r.Recommendation.Value) : null;
            Card.Visibility = pick != null ? Visibility.Visible : Visibility.Collapsed;
            Featured = pick ?? r.Backlog.Select(lib.Find).FirstOrDefault();
            if (pick == null) return;
            TryLead.Text = Loc.Get("LOCWrapped_Backlog_TryLead");
            TryCover.Background = ArtCache.CoverBrush(pick);
            TryName.Text = pick.Name;
            var because = r.RecommendationBecause.Select(id => lib.Find(id)?.Name).Where(n => n != null).ToList();
            TryWhy.Text = because.Count == 0 ? "" : Loc.Format("LOCWrapped_Backlog_Because", string.Join(" " + Loc.Get("LOCWrapped_And") + " ", because));
        }

        public override void PlayIn()
        {
            Pile.Opacity = 0;
            Pile.Restart(OpacityProperty, Anim.To(0, 0.14, 1400, 0, Anim.Soft));
            Anim.Drift(Pile, -40, 40, 9);
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Count, 150, 60, 1000);
            Anim.FadeUp(Unit, 350);
            Anim.FadeUp(Share, 550);
            if (Card.Visibility != Visibility.Visible) return;
            Anim.Reveal(Card, Left.Visibility == Visibility.Visible ? 1300 : 200, 0.9, 900);
            Anim.Reveal(TryCover, Left.Visibility == Visibility.Visible ? 1600 : 500, 0.7, 900);
        }

        public override System.TimeSpan Duration => System.TimeSpan.FromSeconds(8);
    }
}
