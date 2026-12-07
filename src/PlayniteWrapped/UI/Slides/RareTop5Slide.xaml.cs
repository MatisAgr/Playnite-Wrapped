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
    public partial class RareTop5Slide : SlideBase
    {
        public override bool ForOneGame => true;
        public RareTop5Slide() { InitializeComponent(); }

        // A single rare unlock is already the Achievements slide's card.
        public override bool HasData(WrappedReport r) => r.RarestUnlocks.Count >= 2;

        public override void Bind(WrappedReport r, LibraryView lib)
        {
            Title.Text = Loc.Get("LOCWrapped_RareTop5_Title");
            Featured = lib.Find(r.RarestUnlocks[0].GameId);
            Music = Featured; // no cover here: the list's first game
            foreach (var u in r.RarestUnlocks)
            {
                var game = lib.Find(u.GameId);
                var row = new Grid { Margin = new Thickness(0, 0, 0, 26), Height = 120 };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var icon = new Border
                {
                    Width = 120, Height = 120, CornerRadius = new CornerRadius(14),
                    Background = AchievementsSlide.IconBrush(u.IconPath, 160) ?? new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255))
                };
                if (Images.Load(u.IconPath, 160) == null)
                    icon.Child = new Path { Data = AwardIcons.Parse(AwardIcons.Trophy), Stroke = Brushes.White, StrokeThickness = 1.6, Stretch = Stretch.Uniform, Margin = new Thickness(28) };
                row.Children.Add(icon);

                var text = new StackPanel { Margin = new Thickness(36, 0, 30, 0), VerticalAlignment = VerticalAlignment.Center };
                text.Children.Add(Text(u.Name, "Headline", 44));
                if (!string.IsNullOrWhiteSpace(u.Description))
                {
                    var d = Text(u.Description.Trim(), "Lead", 26);
                    d.SetResourceReference(TextBlock.ForegroundProperty, "Paper");
                    text.Children.Add(d);
                }
                text.Children.Add(Text(game?.Name, "Lead", 24));
                Grid.SetColumn(text, 1);
                row.Children.Add(text);

                var pct = Text(u.GlobalPercent.Value.ToString(u.GlobalPercent < 1 ? "0.0#" : "0.#", Loc.Culture) + " %", "Hero", 72);
                pct.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(pct, 2);
                row.Children.Add(pct);
                Rows.Children.Add(row);
            }
        }

        public override void PlayIn()
        {
            Anim.FadeUp(Title, 0);
            Anim.Stagger(Rows.Children.Cast<UIElement>(), 160, 300, 50);
        }

        public override System.TimeSpan Duration => System.TimeSpan.FromSeconds(9);
    }
}
