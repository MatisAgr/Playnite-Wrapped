using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class ComebacksSlide : SlideBase
    {
        public override bool ForOneGame => true;
        public ComebacksSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Comebacks.Count > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            var top = r.Comebacks[0];
            Featured = lib.Find(top.GameId);
            Lead.Text = Loc.Get("LOCWrapped_Comebacks_Lead");
            GameName.Text = Featured?.Name;
            After.Text = Loc.Get("LOCWrapped_Comebacks_After");
            Away.Text = Format.Away(top.DaysAway);
            BigCover.Background = ArtCache.CoverBrush(Featured, 420);
            Opens(BigCover, Featured);

            foreach (var c in r.Comebacks.Skip(1).Take(3))
            {
                var g = lib.Find(c.GameId);
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
                var cover = CoverTile(g, 60, 6);
                cover.ToolTip = null; // the name is written beside it
                row.Children.Add(cover);
                var t = Text(g?.Name + "  ·  " + Loc.Format("LOCWrapped_Comebacks_Row", Format.Away(c.DaysAway)), "Lead", 30);
                t.VerticalAlignment = VerticalAlignment.Center;
                t.Margin = new Thickness(24, 0, 0, 0);
                t.MaxWidth = 900;
                row.Children.Add(t);
                Others.Children.Add(row);
            }
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(GameName, 150);
            Anim.FadeUp(After, 450);
            Anim.FadeUp(Away, 600, 60, 1000);
            Anim.Reveal(BigCover, 300, 0.85, 1100);
            Anim.Stagger(Others.Children.Cast<UIElement>(), 150, 1300);
        }
    }
}
