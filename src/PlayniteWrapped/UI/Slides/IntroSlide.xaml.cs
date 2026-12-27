using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class IntroSlide : SlideBase
    {
        public override bool ForOneGame => true;
        public IntroSlide() { InitializeComponent(); }

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            if (!Perf.Fades) Wall.OpacityMask = null;
            Label.Text = Format.PeriodLabel(r.Period);
            // A game's own Wrapped opens on its name.
            var title = r.Focus.HasValue ? lib.Find(r.Focus.Value)?.Name : null;
            foreach (var word in (title ?? Format.ByKind("LOCWrapped_Intro_Title", r.Period.Kind)).Split(' '))
            {
                // Resource reference: the slide is not in the window yet when bound.
                var tb = new TextBlock { Text = word + " ", FontSize = 84, LineHeight = 90 };
                tb.SetResourceReference(StyleProperty, "Headline");
                TitleWords.Children.Add(tb);
            }

            var games = r.PlayedGames.Select(lib.Find).Where(g => g != null && ArtCache.Cover(g) != null).Take(15).ToList();
            Featured = games.FirstOrDefault();
            games.ForEach(Shows);
            if (games.Count == 0) return;
            var cols = new[] { Col0, Col1, Col2 };
            for (var i = 0; i < 15; i++)
            {
                var g = games[i % games.Count];
                cols[i % 3].Children.Add(new Border
                {
                    Width = 300, Height = 420, Margin = new Thickness(14), CornerRadius = new CornerRadius(12),
                    Background = new ImageBrush(ArtCache.Cover(g)) { Stretch = Stretch.UniformToFill }
                });
            }
        }

        public override void PlayIn()
        {
            Anim.Reveal(Wall, 0, 1.06, 1600);
            Anim.Drift(Col0, 0, -220, 9);
            Anim.Drift(Col1, -260, -40, 9);
            Anim.Drift(Col2, 40, -180, 9);
            Anim.FadeUp(LabelBox, 250, 80, 1100);
            Anim.Stagger(TitleWords.Children.Cast<UIElement>(), 110, 650, 30);
        }
    }
}
