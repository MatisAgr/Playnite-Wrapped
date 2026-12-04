using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    /// <summary>The sheet's main button: what it says and what it does.</summary>
    public sealed class SheetAction
    {
        public string Label { get; set; }
        public Action Run { get; set; }
    }

    /// <summary>A game's sheet over the slide: its period numbers and a way to Playnite. A click outside the card closes it.</summary>
    public static class GameSheet
    {
        /// <param name="stat">The game's period stats; null when it was not played in the period.</param>
        public static FrameworkElement Build(GameInfo g, GameStat stat, Action close, SheetAction action)
        {
            var text = new StackPanel { Margin = new Thickness(56, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            var name = Text(g.Name, "Headline", 58);
            name.TextWrapping = TextWrapping.Wrap;
            name.MaxHeight = 200;
            text.Children.Add(name);
            if (stat != null)
            {
                var time = Text(Format.HoursShort(stat.Time), "Hero", 110);
                time.Margin = new Thickness(0, 28, 0, 0);
                text.Children.Add(time);
                text.Children.Add(Text(Loc.Get("LOCWrapped_Sheet_InPeriod") + "  ·  " + Format.Count("LOCWrapped_Sessions", stat.Sessions), "Lead", 30));
                var dates = Text(Loc.Format("LOCWrapped_Sheet_First", Format.Day(stat.FirstLocal)) + "\n" + Loc.Format("LOCWrapped_Sheet_Last", Format.Day(stat.LastLocal)), "Lead", 28);
                dates.Margin = new Thickness(0, 24, 0, 0);
                text.Children.Add(dates);
            }
            else
            {
                var none = Text(Loc.Get("LOCWrapped_Sheet_NotPlayed"), "Lead", 32);
                none.Margin = new Thickness(0, 28, 0, 0);
                text.Children.Add(none);
                if (g.Playtime > TimeSpan.Zero) text.Children.Add(Text(Loc.Format("LOCWrapped_Sheet_AllTime", Format.HoursShort(g.Playtime)), "Lead", 28));
            }

            var show = Button(action.Label, (_, __) => action.Run());
            show.SetResourceReference(Control.BackgroundProperty, "Paper");
            show.SetResourceReference(Control.ForegroundProperty, "Ink");
            var back = Button(Loc.Get("LOCWrapped_Sheet_Close"), (_, __) => close());
            back.Margin = new Thickness(14, 0, 0, 0);
            text.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 40, 0, 0), Children = { show, back } });

            var cover = new Border { Width = 330, Height = 440, CornerRadius = new CornerRadius(18), Background = ArtCache.CoverBrush(g), VerticalAlignment = VerticalAlignment.Center };
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition() } };
            row.Children.Add(cover);
            Grid.SetColumn(text, 1);
            row.Children.Add(text);

            var card = new Border
            {
                CornerRadius = new CornerRadius(28), Padding = new Thickness(56), MaxWidth = 1300,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidColorBrush(Color.FromArgb(0xF2, 0x14, 0x0F, 0x2E)), Child = row
            };
            // The card swallows clicks so only the dimmed area around it closes the sheet.
            card.MouseLeftButtonDown += (_, e) => e.Handled = true;
            card.MouseLeftButtonUp += (_, e) => e.Handled = true;

            var stage = new Grid { Width = 1920, Height = 1080, Background = new SolidColorBrush(Color.FromArgb(0xB8, 0, 0, 0)), Children = { card } };
            stage.MouseLeftButtonDown += (_, e) => e.Handled = true;
            stage.MouseLeftButtonUp += (_, e) => { e.Handled = true; close(); };
            Anim.Reveal(card, 0, 0.92, 350);
            return new Viewbox { Child = stage };
        }

        private static TextBlock Text(string s, string style, double size)
        {
            var t = new TextBlock { Text = s, FontSize = size, LineHeight = size * 1.1 };
            t.SetResourceReference(FrameworkElement.StyleProperty, style);
            return t;
        }

        private static Button Button(string label, RoutedEventHandler click)
        {
            var b = new Button { Content = label, FontSize = 26, Padding = new Thickness(34, 16, 34, 16) };
            b.SetResourceReference(FrameworkElement.StyleProperty, "Pill");
            b.Click += click;
            return b;
        }
    }
}
