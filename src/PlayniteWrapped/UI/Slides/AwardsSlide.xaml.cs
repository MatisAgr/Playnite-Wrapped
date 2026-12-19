using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class AwardsSlide : SlideBase
    {
        private static readonly IEasingFunction Bounce = Frozen(new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.45 });

        public AwardsSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.Awards.Count > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Featured = r.TopGames.Select(t => lib.Find(t.GameId)).FirstOrDefault(g => g != null);
            Music = Featured;
            var accent = ArtCache.Accent(Featured);
            Title.Text = Loc.Get("LOCWrapped_Awards_Title");
            Sub.Text = Format.Count("LOCWrapped_Awards_Count", r.Awards.Count);
            // Fewer badges → bigger badges; past ten, six to a row without their descriptions so three rows fit.
            var compact = r.Awards.Count > 10;
            var size = r.Awards.Count <= 4 ? 220 : r.Awards.Count <= 6 ? 180 : compact ? 110 : 150;
            var width = r.Awards.Count <= 4 ? 400 : compact ? 230 : 270;
            foreach (var id in r.Awards)
            {
                var medal = AwardIcons.Medal(id, size, accent);
                var name = new TextBlock { Text = Loc.Get("LOCWrapped_Award_" + id), FontSize = compact ? 30 : 40, LineHeight = compact ? 34 : 44, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, compact ? 16 : 22, 0, 0) };
                name.SetResourceReference(StyleProperty, "Headline");
                var desc = new TextBlock { Text = Loc.Get("LOCWrapped_Award_" + id + "_Desc"), FontSize = 24, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0), Visibility = compact ? Visibility.Collapsed : Visibility.Visible };
                desc.SetResourceReference(StyleProperty, "Lead");
                var badge = new StackPanel { Width = width, Margin = new Thickness(0, 0, 40, 44) };
                badge.Children.Add(medal);
                badge.Children.Add(name);
                badge.Children.Add(desc);
                Badges.Children.Add(badge);
            }
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            Anim.FadeUp(Sub, 150);
            var i = 0;
            foreach (StackPanel badge in Badges.Children)
            {
                var delay = 400 + 170 * i++;
                var medal = badge.Children[0];
                medal.Opacity = 0;
                medal.Restart(OpacityProperty, Anim.To(0, 1, 300, delay, Anim.Soft));
                Audio.Play(Sfx.Badge, delay);
                var s = new ScaleTransform();
                medal.RenderTransform = s;
                medal.RenderTransformOrigin = new Point(0.5, 0.5);
                s.Restart(ScaleTransform.ScaleXProperty, Anim.To(0.3, 1, 750, delay, Bounce));
                s.Restart(ScaleTransform.ScaleYProperty, Anim.To(0.3, 1, 750, delay, Bounce));
                Anim.FadeUp(badge.Children[1], delay + 200, 20, 600);
                Anim.FadeUp(badge.Children[2], delay + 280, 20, 600);
            }
        }

        public override TimeSpan Duration => TimeSpan.FromSeconds(Math.Max(7, 3 + 0.6 * Badges.Children.Count));

        private static IEasingFunction Frozen(EasingFunctionBase e) { e.Freeze(); return e; }
    }
}
