using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    /// <summary>The never-launched pile, then one library game that fits the period's favourite genres.</summary>
    public partial class BacklogSlide : SlideBase
    {
        private const int PileCovers = 48;

        public BacklogSlide()
        {
            InitializeComponent();
            // The card shows one idea at a time: the click opens whichever is on screen.
            TryCover.Cursor = System.Windows.Input.Cursors.Hand;
            TryCover.MouseLeftButtonDown += (_, e) => e.Handled = true;
            TryCover.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (ideas.Count > 0) OpenGame(lib.Find(ideas[current].GameId), new SheetAction { Label = Loc.Get("LOCWrapped_Backlog_Later"), Run = SetAside }); };
        }

        public override bool HasData(WrappedReport r) => r.Backlog.Count > 0 || r.Recommendation.HasValue;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            var hasPile = r.Backlog.Count > 0;
            Left.Visibility = hasPile ? Visibility.Visible : Visibility.Collapsed;
            Lead.Text = Loc.Get("LOCWrapped_Backlog_Lead");
            Count.Text = r.Backlog.Count.ToString("N0", Loc.Culture);
            Unit.Text = Loc.Get(r.Backlog.Count == 1 ? "LOCWrapped_Backlog_Unit_One" : "LOCWrapped_Backlog_Unit_Many");
            var owned = lib.Values.Count(g => !g.Hidden);
            Share.Text = owned == 0 ? "" : Loc.Format("LOCWrapped_Backlog_Share", Format.Percent(r.Backlog.Count / (double)owned));
            foreach (var g in r.Backlog.Select(lib.Find).Where(g => g?.CoverPath != null).Take(PileCovers))
            {
                Shows(g);
                var c = CoverTile(g, 150, 10, opens: false); // background texture
                c.Margin = new Thickness(10);
                Pile.Children.Add(c);
            }

            this.lib = lib;
            ideas = r.Recommendations.Where(i => lib.Find(i.GameId) != null).ToList();
            var pick = ideas.Count > 0 ? lib.Find(ideas[0].GameId) : null;
            Card.Visibility = pick != null ? Visibility.Visible : Visibility.Collapsed;
            Featured = pick ?? r.Backlog.Select(lib.Find).FirstOrDefault();
            if (pick == null) return;
            TryLead.Text = Loc.Get("LOCWrapped_Backlog_TryLead");
            NextButton.Content = Loc.Get("LOCWrapped_Backlog_Next");
            LaterButton.Content = Loc.Get("LOCWrapped_Backlog_Later");
            ShowIdea(0);
        }

        private LibraryView lib;
        private List<RecommendationItem> ideas = new List<RecommendationItem>();
        private int current;

        private void ShowIdea(int index)
        {
            current = index;
            var idea = ideas[index];
            var pick = lib.Find(idea.GameId);
            TryCover.Background = ArtCache.CoverBrush(pick, 240);
            Music = pick;
            Spotlight(pick);
            TryName.Text = pick.Name;
            var because = idea.Because.Select(id => lib.Find(id)?.Name).Where(n => n != null).ToList();
            TryWhy.Text = because.Count == 0 ? "" : Loc.Format("LOCWrapped_Backlog_Because", string.Join(" " + Loc.Get("LOCWrapped_And") + " ", because));
            NextButton.Visibility = ideas.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            ShowIdea((current + 1) % ideas.Count);
            Anim.Reveal(TryCover, 0, 0.85, 500);
        }

        private void Later_Click(object sender, RoutedEventArgs e) => SetAside();

        // Tags the game in Playnite, so the next Wrapped (and this one, if reopened) leaves it out.
        private void SetAside()
        {
            if (ideas.Count == 0) return;
            try
            {
                var db = Playnite.SDK.API.Instance.Database;
                var game = db.Games.Get(ideas[current].GameId);
                if (game != null)
                {
                    var tag = db.Tags.Add(Loc.Get("LOCWrapped_LaterTag"));
                    if (game.TagIds == null) game.TagIds = new List<Guid>();
                    if (!game.TagIds.Contains(tag.Id))
                    {
                        game.TagIds.Add(tag.Id);
                        db.Games.Update(game);
                    }
                }
            }
            catch (Exception ex)
            {
                Playnite.SDK.LogManager.GetLogger().Error(ex, "Could not tag the game for later");
                return;
            }
            ideas.RemoveAt(current);
            LaterButton.Content = Loc.Get("LOCWrapped_Backlog_SetAside");
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.2) };
            t.Tick += (_, __) => { t.Stop(); LaterButton.Content = Loc.Get("LOCWrapped_Backlog_Later"); LaterButton.IsEnabled = ideas.Count > 0; };
            t.Start();
            if (ideas.Count == 0) { NextButton.Visibility = Visibility.Collapsed; LaterButton.IsEnabled = false; return; }
            ShowIdea(current % ideas.Count);
            Anim.Reveal(TryCover, 0, 0.85, 500);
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
