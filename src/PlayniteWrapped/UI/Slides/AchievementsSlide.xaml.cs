using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class AchievementsSlide : SlideBase
    {
        private const int RainIcons = 18;
        private static readonly Random random = new Random();

        public override bool ForOneGame => true;
        public AchievementsSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.UnlockCount > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Lead.Text = Loc.Get("LOCWrapped_Ach_Lead");
            Count.Text = r.UnlockCount.ToString("N0", Loc.Culture);
            Unit.Text = Loc.Get(r.UnlockCount == 1 ? "LOCWrapped_Ach_Unit_One" : "LOCWrapped_Ach_Unit_Many");
            var extra = new List<string>();
            var most = r.MostUnlocksGame.HasValue ? lib.Find(r.MostUnlocksGame.Value) : null;
            if (most != null && r.UnlockCount > 1) extra.Add(Loc.Format("LOCWrapped_Ach_MostGame", r.MostUnlocksCount, most.Name));
            if (r.CompletedGames.Count > 0) extra.Add(Format.Count("LOCWrapped_Ach_Completed", r.CompletedGames.Count));
            Extra.Text = string.Join("\n", extra);
            foreach (var g in r.CompletedGames.Select(lib.Find).Where(g => g != null).Take(6))
            {
                var c = new Border { Width = 90, Height = 120, CornerRadius = new CornerRadius(8), Margin = new Thickness(8), Background = ArtCache.CoverBrush(g, 90), ToolTip = g.Name };
                Completed.Children.Add(Opens(c, g));
            }

            var rare = r.RarestUnlock;
            Featured = rare != null ? lib.Find(rare.GameId) : most;
            RareCard.Visibility = rare != null ? Visibility.Visible : Visibility.Collapsed;
            if (rare != null)
            {
                RareLead.Text = Loc.Get("LOCWrapped_Ach_RareLead");
                RareIcon.Background = IconBrush(rare.IconPath, 256) ?? (Brush)new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255));
                if (Images.Load(rare.IconPath, 256) == null)
                    RareIcon.Child = new Path { Data = AwardIcons.Parse(AwardIcons.Trophy), Stroke = Brushes.White, StrokeThickness = 1.6, Stretch = Stretch.Uniform, Margin = new Thickness(40), StrokeLineJoin = PenLineJoin.Round };
                RareName.Text = rare.Name;
                RareGame.Text = lib.Find(rare.GameId)?.Name;
                RareDesc.Text = rare.Description?.Trim() ?? "";
                RareDesc.Visibility = string.IsNullOrWhiteSpace(rare.Description) ? Visibility.Collapsed : Visibility.Visible;
                RarePercent.Text = rare.GlobalPercent.Value.ToString(rare.GlobalPercent < 1 ? "0.0#" : "0.#", Loc.Culture) + " %";
                RarePercentText.Text = Loc.Get("LOCWrapped_Ach_RarePercent");
            }

            // shortcut: rain uses the period's first icons, not a random sample; fine until users ask.
            var icons = r.UnlocksInPeriod.Where(u => !string.IsNullOrEmpty(u.IconPath)).GroupBy(u => u.IconPath).Select(g => g.First()).Take(RainIcons).ToList();
            for (var i = 0; i < icons.Count; i++)
            {
                var brush = IconBrush(icons[i].IconPath, 96);
                if (brush == null) continue;
                var size = 70 + random.Next(50);
                var icon = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(12), Background = brush, Tag = i, ToolTip = UnlockTip(icons[i], lib) };
                Canvas.SetLeft(icon, 820 + random.Next(1000));
                Canvas.SetTop(icon, 60 + random.Next(900));
                Rain.Children.Add(icon);
            }
        }

        internal static string UnlockTip(Unlock u, LibraryView lib) =>
            string.Join("\n", new[] { u.Name, u.Description?.Trim(), lib.Find(u.GameId)?.Name }.Where(s => !string.IsNullOrEmpty(s)));

        internal static Brush IconBrush(string path, int width)
        {
            var img = Images.Load(path, width);
            return img == null ? null : new ImageBrush(img) { Stretch = Stretch.UniformToFill };
        }

        public override void PlayIn()
        {
            foreach (FrameworkElement icon in Rain.Children)
            {
                var delay = 60 * (int)icon.Tag;
                icon.Opacity = 0;
                icon.Restart(OpacityProperty, Anim.To(0, 1, 600, delay, Anim.Soft));
                var t = new TranslateTransform();
                icon.RenderTransform = t;
                t.Restart(TranslateTransform.YProperty, Anim.To(-260, 0, 1400, delay));
            }
            Anim.FadeUp(Lead, 0);
            Anim.FadeUp(Count, 150, 60, 1000);
            Anim.FadeUp(Unit, 350);
            Anim.FadeUp(Extra, 600);
            var k = 0;
            foreach (UIElement c in Completed.Children) Anim.Reveal(c, 800 + 90 * k++, 0.7, 800);
            if (RareCard.Visibility != Visibility.Visible) return;
            Anim.Reveal(RareCard, 1300, 0.9, 900);
            Anim.Reveal(RareIcon, 1600, 0.6, 900);
            Anim.FadeUp(RarePercent, 1900, 40, 900);
        }

        public override TimeSpan Duration => TimeSpan.FromSeconds(8);
    }
}
