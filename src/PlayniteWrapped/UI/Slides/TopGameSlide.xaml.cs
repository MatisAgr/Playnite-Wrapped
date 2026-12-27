using System.Linq;
using System.Windows;
using System.Windows.Media;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class TopGameSlide : SlideBase
    {
        private double hours;
        private string hoursFormat;

        public TopGameSlide()
        {
            InitializeComponent();
            Perf.Still(Cover);
        }

        public override bool HasData(WrappedReport r) => r.TopGames.Count > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            if (!Perf.Shadows) Art.Effect = null;
            var top = r.TopGames.First();
            Featured = lib.Find(top.GameId);
            hours = Format.Hours(top.Time);
            hoursFormat = Format.HoursFormat(top.Time);
            Lead.Text = Format.ByKind("LOCWrapped_TopGame_Lead", r.Period.Kind);
            GameName.Text = Featured?.Name;
            Detail.Text = Loc.Format("LOCWrapped_TopGame_Detail", Format.Percent(top.Share), Format.Count("LOCWrapped_Sessions", top.Sessions));
            Opens(Art, Featured);
            var cover = ArtCache.Cover(Featured);
            var accent = ArtCache.Accent(Featured);
            Art.Background = cover != null
                ? (Brush)new ImageBrush(cover) { Stretch = Stretch.UniformToFill }
                : new LinearGradientBrush(accent, ArtCache.Mix(accent, Colors.Black, 0.7), 60);
        }

        public override void PlayIn()
        {
            Anim.Reveal(Cover, 100, 0.88, 1300);
            Audio.Play(Sfx.Reveal, 100);
            Anim.FadeUp(Lead, 500);
            Anim.FadeUp(GameName, 650);
            Anim.FadeUp(Hours, 900, 60);
            Anim.CountUp(Hours, hours, Loc.Get("LOCWrapped_Hours_Short").Replace("{0}", hoursFormat), 1500, 900);
            Anim.FadeUp(Detail, 1700);
        }
    }
}
