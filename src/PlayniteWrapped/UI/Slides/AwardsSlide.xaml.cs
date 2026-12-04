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
            var accent = ArtCache.Accent(Featured);
            Title.Text = Loc.Get("LOCWrapped_Awards_Title");
            Sub.Text = Format.Count("LOCWrapped_Awards_Count", r.Awards.Count);
            // Fewer badges → bigger badges.
            var size = r.Awards.Count <= 4 ? 220 : r.Awards.Count <= 6 ? 180 : 150;
            var width = r.Awards.Count <= 4 ? 400 : r.Awards.Count <= 6 ? 270 : 270;
            foreach (var id in r.Awards)
            {
                var medal = new Grid { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Left };
                medal.Children.Add(new Ellipse
                {
                    Fill = new LinearGradientBrush(ArtCache.Mix(accent, Colors.White, 0.45), ArtCache.Mix(accent, Color.FromRgb(0x14, 0x0F, 0x2E), 0.45), 45),
                    Stroke = new SolidColorBrush(Color.FromArgb(0x66, 255, 255, 255)), StrokeThickness = 3
                });
                medal.Children.Add(new Path
                {
                    Data = AwardIcons.Get(id), Stroke = Brushes.White, StrokeThickness = 1.7, Stretch = Stretch.Uniform,
                    StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                    Margin = new Thickness(size * 0.27)
                });
                var name = new TextBlock { Text = Loc.Get("LOCWrapped_Award_" + id), FontSize = 40, LineHeight = 44, Margin = new Thickness(0, 22, 0, 0) };
                name.SetResourceReference(StyleProperty, "Headline");
                var desc = new TextBlock { Text = Loc.Get("LOCWrapped_Award_" + id + "_Desc"), FontSize = 24, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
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
