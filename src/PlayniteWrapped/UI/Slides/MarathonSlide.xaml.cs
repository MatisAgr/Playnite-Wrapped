using System;
using System.Globalization;
using System.Windows.Media;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    /// <summary>The longest session in one go: its length, the game and when.</summary>
    public partial class MarathonSlide : SlideBase
    {
        private bool hasFact;

        public override bool ForOneGame => true;
        public MarathonSlide()
        {
            InitializeComponent();
            Perf.Still(Cover);
        }

        public override bool HasData(WrappedReport r) => r.LongestSession != null && r.LongestSession.Duration >= TimeSpan.FromMinutes(20);

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            if (!Perf.Shadows) Art.Effect = null;
            var l = r.LongestSession;
            Featured = lib.Find(l.GameId);
            var art = ArtCache.Cover(Featured);
            Art.Background = art != null ? new ImageBrush(art) { Stretch = Stretch.UniformToFill } : ArtCache.CoverBrush(Featured, 480);
            Opens(Art, Featured);
            Lead.Text = Loc.Get("LOCWrapped_Marathon_Lead");
            Length.Text = Format.Duration(l.Duration);
            GameName.Text = Featured?.Name;
            When.Text = Loc.Format("LOCWrapped_Marathon_When", Format.Day(l.StartLocal), l.StartLocal.ToString("t", Loc.Culture));
            var ratio = r.AverageSession.TotalSeconds > 0 ? l.Duration.TotalSeconds / r.AverageSession.TotalSeconds : 0;
            hasFact = ratio >= 2;
            Fact.Text = hasFact ? Loc.Format("LOCWrapped_Marathon_Fact", Math.Round(ratio).ToString("N0", Loc.Culture)) : "";
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Length, 150, 60, 1000);
            Anim.Reveal(Cover, 300, 0.88, 1200);
            Anim.FadeUp(GameName, 500);
            Anim.FadeUp(When, 650);
            if (hasFact) Anim.FadeUp(Fact, 1300);
        }
    }
}
