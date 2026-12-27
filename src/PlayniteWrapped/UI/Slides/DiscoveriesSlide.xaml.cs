using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class DiscoveriesSlide : SlideBase
    {
        private const int MaxCovers = 12;

        public DiscoveriesSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.FirstTimeGames.Count > 0 || r.AddedGames.Count > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            var firstTime = r.FirstTimeGames.Count > 0;
            var ids = firstTime ? r.FirstTimeGames : r.AddedGames;
            Lead.Text = Loc.Get(firstTime ? "LOCWrapped_Discoveries_Lead" : "LOCWrapped_Discoveries_AddedLead");
            Count.Text = ids.Count.ToString("N0", Loc.Culture);
            Detail.Text = Loc.Get(firstTime
                ? (ids.Count == 1 ? "LOCWrapped_Discoveries_FirstTime_One" : "LOCWrapped_Discoveries_FirstTime_Many")
                : (ids.Count == 1 ? "LOCWrapped_Discoveries_Added_One" : "LOCWrapped_Discoveries_Added_Many"));
            Added.Text = firstTime && r.AddedGames.Count > 0 ? Format.Count("LOCWrapped_Discoveries_AlsoAdded", r.AddedGames.Count) : "";

            var games = ids.Select(lib.Find).Where(g => g != null).Take(MaxCovers).ToList();
            Featured = games.FirstOrDefault();
            // Fewer covers → bigger covers, so a single discovery still fills the slide.
            var w = games.Count <= 2 ? 330 : games.Count <= 6 ? 250 : 190;
            Covers.MaxWidth = games.Count <= 2 ? 2 * (w + 24) : games.Count <= 6 ? 3 * (w + 24) : 4 * (w + 24);
            foreach (var g in games)
                Covers.Children.Add(Opens(new Border
                {
                    Width = w, Height = w * 4 / 3, Margin = new Thickness(12), CornerRadius = new CornerRadius(12),
                    Background = ArtCache.CoverBrush(g, w), ToolTip = g.Name
                }, g));
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Count, 120, 60, 1000);
            Anim.FadeUp(Detail, 300);
            Anim.FadeUp(Added, 500);
            var i = 0;
            foreach (UIElement c in Covers.Children) Anim.Reveal(c, 350 + 70 * i++, 0.8, 800);
        }
    }
}
