using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class MilestonesSlide : SlideBase
    {
        public override bool ForOneGame => true;
        public MilestonesSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Milestones.Count > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            var count = r.Milestones.Sum(m => m.Games.Count);
            Lead.Text = Loc.Get("LOCWrapped_Milestones_Lead");
            Count.Text = count.ToString("N0", Loc.Culture);
            Unit.Text = Loc.Get(count == 1 ? "LOCWrapped_Milestones_Unit_One" : "LOCWrapped_Milestones_Unit_Many");
            Vs.Text = Loc.Format("LOCWrapped_Milestones_Vs", r.PreviousMilestoneCount, Format.PreviousLabel(r.Period));

            foreach (var m in r.Milestones)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 12) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) });
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.Children.Add(Text(Loc.Format("LOCWrapped_Hours_Short", m.Hours.ToString("N0", Loc.Culture)), "Hero", 72));
                var shown = string.Join(", ", m.Games.Take(3).Select(id => lib.Find(id)?.Name));
                if (m.Games.Count > 3) shown += " " + Loc.Format("LOCWrapped_AndMore", m.Games.Count - 3);
                var names = Text(shown, "Lead", 32);
                names.TextWrapping = TextWrapping.NoWrap;
                names.VerticalAlignment = VerticalAlignment.Center;
                names.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                Grid.SetColumn(names, 1);
                row.Children.Add(names);
                Rows.Children.Add(row);
            }

            var games = r.Milestones.SelectMany(m => m.Games).Select(lib.Find).Where(g => g != null).Take(12).ToList();
            Featured = games.FirstOrDefault();
            var w = games.Count <= 2 ? 360 : games.Count <= 6 ? 260 : 200;
            foreach (var g in games)
            {
                var c = CoverTile(g, w, 14);
                c.Margin = new Thickness(14);
                Wall.Children.Add(c);
            }
        }

        public override void PlayIn()
        {
            Wall.Opacity = 0;
            Wall.Restart(OpacityProperty, Anim.To(0, 0.22, 1600, 200, Anim.Soft));
            Anim.Drift(Wall, 60, -60, 8);
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Count, 150, 60, 1000);
            Anim.FadeUp(Unit, 350);
            Anim.Stagger(Rows.Children.Cast<UIElement>(), 180, 700);
            Anim.FadeUp(Vs, 900 + 180 * Rows.Children.Count);
        }
    }
}
