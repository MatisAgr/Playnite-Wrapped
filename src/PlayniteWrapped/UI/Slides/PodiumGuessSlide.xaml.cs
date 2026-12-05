using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    /// <summary>Before the #1 reveal: the user picks their top 3 in order, then the real podium shows with a score.</summary>
    public partial class PodiumGuessSlide : SlideBase
    {
        private const double CoverW = 230;
        private static readonly Color Good = Color.FromRgb(0x7C, 0xF2, 0xB0), Close = Color.FromRgb(0xFF, 0xD2, 0x7A), Wrong = Color.FromRgb(0xFF, 0x7A, 0x8A);

        private sealed class Choice
        {
            public Guid Id;
            public FrameworkElement Root, Frame;
            public Border Badge;
            public TextBlock BadgeText, Caption;
        }

        private readonly List<Choice> choices = new List<Choice>();
        private readonly List<Guid> guess = new List<Guid>();
        private List<Guid> truth;
        private WrappedReport report;
        private LibraryView lib;
        private bool answered;
        private int cursor = -1; // cover picked with arrows or a controller

        public PodiumGuessSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => Podium.Playable(r);

        public override void Bind(WrappedReport r, LibraryView library)
        {
            report = r;
            lib = library;
            Blocking = true;
            truth = r.TopGames.Take(3).Select(t => t.GameId).ToList();
            Title.Text = Loc.Get("LOCWrapped_Podium_Title");
            Lead.Text = Loc.Get("LOCWrapped_Podium_Lead");
            SkipButton.Content = Loc.Get("LOCWrapped_Podium_Skip");
            var offered = Podium.Choices(r, new Random());
            // A decoy dresses the backdrop: a podium game's artwork would give the answer away.
            Featured = offered.Where(id => !truth.Contains(id)).Select(lib.Find).FirstOrDefault();

            foreach (var id in offered)
            {
                var game = lib.Find(id);
                Shows(game);
                var cover = CoverTile(game, CoverW, 14, opens: false);
                var badgeText = new TextBlock { FontSize = 30, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                badgeText.SetResourceReference(TextBlock.FontFamilyProperty, "DisplayFont");
                var badge = new Border
                {
                    Width = 64, Height = 64, CornerRadius = new CornerRadius(32), Margin = new Thickness(-14, -14, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Child = badgeText, Visibility = Visibility.Hidden
                };
                var frame = new Grid { Cursor = Cursors.Hand };
                frame.Children.Add(cover);
                frame.Children.Add(badge);
                var ring = new Border { CornerRadius = new CornerRadius(22) };
                ring.SetResourceReference(StyleProperty, "CursorRing");
                frame.Children.Add(ring);
                var caption = Text("", "Headline", 30);
                caption.HorizontalAlignment = HorizontalAlignment.Center;
                caption.Margin = new Thickness(0, 18, 0, 0);
                var root = new StackPanel { Width = CoverW, Margin = new Thickness(0, 0, 32, 0), Children = { frame, caption } };
                var c = new Choice { Id = id, Root = root, Frame = frame, Badge = badge, BadgeText = badgeText, Caption = caption };
                Spotlights(frame, game);
                frame.MouseLeftButtonDown += (_, e) => { if (!answered) e.Handled = true; };
                frame.MouseLeftButtonUp += (_, e) => { if (answered) return; e.Handled = true; Toggle(c); };
                choices.Add(c);
                Choices.Children.Add(root);
            }
        }

        private void Toggle(Choice c)
        {
            if (guess.Contains(c.Id)) guess.Remove(c.Id); else guess.Add(c.Id);
            foreach (var x in choices)
            {
                var rank = guess.IndexOf(x.Id);
                x.Badge.Visibility = rank < 0 ? Visibility.Hidden : Visibility.Visible;
                x.Badge.SetResourceReference(Border.BackgroundProperty, "Paper");
                x.BadgeText.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
                x.BadgeText.Text = (rank + 1).ToString();
            }
            if (guess.Count == 3) Reveal(animate: true);
        }

        /// <summary>Keyboard and controller: Left/Right move between the covers, Enter picks or unpicks one. False past either end, so the story moves on.</summary>
        public bool HandleKey(Key key)
        {
            if (answered || choices.Count == 0) return false;
            if (key == Key.Left || key == Key.Right)
            {
                var next = cursor < 0 ? 0 : cursor + (key == Key.Left ? -1 : 1);
                if (next < 0 || next >= choices.Count) return false;
                if (cursor >= 0) Gamepad.SetSelected(choices[cursor].Frame, false);
                cursor = next;
                Gamepad.SetSelected(choices[cursor].Frame, true);
                return true;
            }
            if ((key == Key.Enter || key == Key.Space) && cursor >= 0) { Toggle(choices[cursor]); return true; }
            return false;
        }

        private void Skip_Click(object sender, RoutedEventArgs e) => Reveal(animate: true);

        private void Reveal(bool animate)
        {
            answered = true;
            if (cursor >= 0) Gamepad.SetSelected(choices[cursor].Frame, false);
            SkipButton.Visibility = Visibility.Collapsed;
            for (var i = 0; i < choices.Count; i++)
            {
                var c = choices[i];
                var real = truth.IndexOf(c.Id);
                var mine = guess.IndexOf(c.Id);
                if (real >= 0)
                {
                    var stat = report.TopGames[real];
                    c.Caption.Text = Loc.Format("LOCWrapped_Podium_Rank", real + 1) + " · " + Format.HoursShort(stat.Time);
                }
                else c.Caption.Text = "";
                // Through an animation: the entrance animation holds Opacity, a plain value would be ignored.
                c.Root.Restart(OpacityProperty, Anim.To(animate ? 1 : 0, real >= 0 ? 1 : 0.35, animate ? 500 : 800, animate ? 0 : 300 + 90 * i, Anim.Soft));
                if (mine >= 0)
                {
                    var color = mine == real ? Good : real >= 0 ? Close : Wrong;
                    c.Badge.Background = new SolidColorBrush(color);
                    c.BadgeText.Foreground = (Brush)FindResource("Ink");
                }
                if (animate) Anim.FadeUp(c.Caption, 150 + 120 * Math.Max(0, 2 - real), 20, 600);
            }

            var score = Podium.Score(guess, truth);
            Result.Text = guess.Count < 3 ? ""
                : score.Points == 6 ? Loc.Get("LOCWrapped_Podium_Perfect")
                : Loc.Format("LOCWrapped_Podium_Result", score.Exact + score.Misplaced, score.Exact, score.Points);
            if (animate) { Anim.FadeUp(Result, 500); Audio.Play(Sfx.Reveal); }
            if (Blocking) Unblock();
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            Anim.FadeUp(Lead, 150);
            var i = 0;
            foreach (var c in choices) Anim.Reveal(c.Root, 300 + 90 * i++, 0.85, 800);
            if (answered) Reveal(animate: false);
            else Anim.FadeUp(SkipButton, 900);
        }

        public override TimeSpan Duration => TimeSpan.FromSeconds(6);
    }
}
