using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public partial class RhythmSlide : SlideBase
    {
        public RhythmSlide() { InitializeComponent(); }

        public override bool HasData(WrappedReport r) => r.SessionCount > 0;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Title.Text = Loc.Get("LOCWrapped_Rhythm_Title");
            var vs = Loc.Format("LOCWrapped_Rhythm_Vs", Format.PreviousLabel(r.Period));
            AddStat(r.SessionCount.ToString("N0"), Loc.Get(r.SessionCount == 1 ? "LOCWrapped_Rhythm_Sessions_One" : "LOCWrapped_Rhythm_Sessions_Many"),
                Format.Delta(r.SessionCount, r.PreviousSessionCount), vs);
            AddStat(r.ActiveDays.ToString("N0"), Loc.Format("LOCWrapped_Rhythm_ActiveDays", r.Period.Days),
                Format.Delta(r.ActiveDays, r.PreviousActiveDays), vs);
            AddStat(Format.Duration(r.AverageSession), Loc.Get("LOCWrapped_Rhythm_Average"),
                Format.Delta(r.AverageSession.TotalSeconds, r.PreviousAverageSession?.TotalSeconds), vs);

            // Say once, beside the title, what the chips compare against.
            VsText.Text = vs;
            VsChip.Visibility = r.PreviousSessionCount > 0 ? Visibility.Visible : Visibility.Collapsed;

            var l = r.LongestSession;
            Featured = l == null ? null : lib.Find(l.GameId);
            Longest.Visibility = l == null ? Visibility.Collapsed : Visibility.Visible;
            if (l == null) return;
            LongestCover.Background = ArtCache.CoverBrush(Featured);
            LongestLead.Text = Loc.Get("LOCWrapped_Rhythm_Longest");
            LongestValue.Text = Format.Duration(l.Duration);
            LongestDetail.Text = Loc.Format("LOCWrapped_Rhythm_LongestDetail", Featured?.Name, Format.Day(l.StartLocal));
        }

        private void AddStat(string value, string label, string delta, string vs)
        {
            var panel = new StackPanel();
            var v = new TextBlock { Text = value, FontSize = 170, LineHeight = 160 };
            v.SetResourceReference(StyleProperty, "Hero");
            var t = new TextBlock { Text = label, Margin = new Thickness(4, 10, 40, 0) };
            t.SetResourceReference(StyleProperty, "Lead");
            panel.Children.Add(v);
            panel.Children.Add(t);
            if (delta != null)
            {
                var chip = new Border
                {
                    CornerRadius = new CornerRadius(22), Padding = new Thickness(20, 6, 20, 8), Margin = new Thickness(4, 18, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Left, Background = new SolidColorBrush(Color.FromArgb(0x33, 255, 255, 255)), ToolTip = vs,
                    Child = DeltaContent(delta)
                };
                panel.Children.Add(chip);
            }
            Stats.Children.Add(panel);
        }

        /// <summary>"▲ 12 %" drawn with a Windows arrow icon instead of the text triangle.</summary>
        private static StackPanel DeltaContent(string delta)
        {
            var up = delta.StartsWith("▲");
            var icon = new TextBlock { Text = up ? "\uE74A" : "\uE74B", FontSize = 20, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 10, 0) };
            icon.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
            var text = new TextBlock { Text = delta.TrimStart('▲', '▼', ' '), FontSize = 26, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White };
            text.SetResourceReference(TextBlock.FontFamilyProperty, "TextFont");
            return new StackPanel { Orientation = Orientation.Horizontal, Children = { icon, text } };
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            if (VsChip.Visibility == Visibility.Visible) Anim.FadeUp(VsChip, 200, 20, 600);
            Anim.Stagger(Stats.Children.Cast<UIElement>(), 220, 350, 60);
            if (Longest.Visibility == Visibility.Visible)
            {
                Anim.Reveal(LongestCover, 1300, 0.85, 900);
                Anim.FadeUp(LongestLead, 1450);
                Anim.FadeUp(LongestValue, 1550);
                Anim.FadeUp(LongestDetail, 1650);
            }
        }
    }
}
