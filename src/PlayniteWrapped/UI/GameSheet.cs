using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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

    /// <summary>A game's sheet over the slide: its period numbers, what Playnite knows of it and a way there. A click outside the card closes it.</summary>
    public static class GameSheet
    {
        /// <param name="stat">The game's period stats; null when it was not played in the period.</param>
        /// <param name="unlocks">Achievements unlocked in the game during the period.</param>
        /// <param name="open">Shows something over the sheet, built with the action that goes back to it.</param>
        public static FrameworkElement Build(GameInfo g, GameStat stat, int unlocks, Action close, SheetAction action, Action<Func<Action, FrameworkElement>> open)
        {
            var text = new StackPanel { Margin = new Thickness(56, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            var name = Text(g.Name, "Headline", 54);
            name.TextWrapping = TextWrapping.Wrap;
            name.MaxHeight = 130;
            text.Children.Add(name);
            if (stat != null)
            {
                var time = Text(Format.HoursShort(stat.Time), "Hero", 96);
                time.Margin = new Thickness(0, 18, 0, 0);
                text.Children.Add(time);
                text.Children.Add(Text(Loc.Get("LOCWrapped_Sheet_InPeriod") + "  ·  " + Format.Count("LOCWrapped_Sessions", stat.Sessions)
                    + "  ·  " + Loc.Format("LOCWrapped_Sheet_Share", Format.Percent(stat.Share)), "Lead", 28));
                var lines = new List<string>
                {
                    Loc.Format("LOCWrapped_Sheet_First", Format.Day(stat.FirstLocal)),
                    Loc.Format("LOCWrapped_Sheet_Last", Format.Day(stat.LastLocal)),
                    Loc.Format("LOCWrapped_Sheet_Longest", Format.HoursShort(stat.Longest))
                };
                if (unlocks > 0) lines.Add(Format.Count("LOCWrapped_Sheet_Unlocks", unlocks));
                var details = Text(string.Join("\n", lines), "Lead", 25);
                details.Margin = new Thickness(0, 18, 0, 0);
                text.Children.Add(details);
            }
            else
            {
                var none = Text(Loc.Get("LOCWrapped_Sheet_NotPlayed"), "Lead", 32);
                none.Margin = new Thickness(0, 28, 0, 0);
                text.Children.Add(none);
            }

            // What Playnite knows of the game: only the fields it has.
            var facts = new WrapPanel { Margin = new Thickness(0, 26, 0, 0), MaxWidth = 780 };
            void Fact(string key, string value)
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                var label = Text(Loc.Get(key), "Small", 18);
                var shown = Text(value, "Lead", 22);
                shown.TextTrimming = TextTrimming.CharacterEllipsis;
                shown.Foreground = Brushes.White;
                facts.Children.Add(new StackPanel { Width = 250, Margin = new Thickness(0, 0, 10, 14), Children = { label, shown } });
            }
            string List(IEnumerable<string> items) => string.Join(", ", items.Take(3));
            Fact("LOCWrapped_Sheet_Genres", List(g.Genres));
            Fact("LOCWrapped_Sheet_Developer", List(g.Developers.Take(2)));
            Fact("LOCWrapped_Sheet_Released", g.ReleaseYear?.ToString());
            Fact("LOCWrapped_Sheet_Platform", List(g.Platforms));
            Fact("LOCWrapped_Sheet_Library", g.Source);
            Fact("LOCWrapped_Sheet_Total", g.Playtime > TimeSpan.Zero ? Format.HoursShort(g.Playtime) : null);
            Fact("LOCWrapped_Sheet_Added", g.AddedLocal.HasValue ? Format.Date(g.AddedLocal.Value) : null);
            if (facts.Children.Count > 0) text.Children.Add(facts);

            var show = Button(action.Label, (_, __) => action.Run());
            show.SetResourceReference(Control.BackgroundProperty, "Paper");
            show.SetResourceReference(Control.ForegroundProperty, "Ink");
            var back = Button(Loc.Get("LOCWrapped_Sheet_Close"), (_, __) => close());
            back.Margin = new Thickness(14, 0, 0, 0);
            text.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0), Children = { show, back } });

            var cover = new Border { Width = 330, Height = 440, CornerRadius = new CornerRadius(18), Background = ArtCache.CoverBrush(g, 330), VerticalAlignment = VerticalAlignment.Center };
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition() } };
            row.Children.Add(cover);
            Grid.SetColumn(text, 1);
            row.Children.Add(text);

            var card = new Border
            {
                CornerRadius = new CornerRadius(28), Padding = new Thickness(56, 48, 56, 48), MaxWidth = 1350,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Background = new SolidColorBrush(Color.FromArgb(0xF2, 0x14, 0x0F, 0x2E)), Child = new StackPanel { Children = { row, Strip(g, open) } }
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

        /// <summary>The trailer (muted, looping) then pictures, in a row under the cover; each opens over the whole screen. Hidden until one arrives.</summary>
        private static FrameworkElement Strip(GameInfo g, Action<Func<Action, FrameworkElement>> open)
        {
            const double w = 280, h = w * 9 / 16;
            var strip = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 30, 0, 0), Visibility = Visibility.Collapsed };
            // The picture and what lies over it are side by side: the controller's focus stops at the first clickable it meets.
            Grid Tile(Brush picture, Action click, UIElement over = null)
            {
                var face = new Border { Background = picture, Cursor = Cursors.Hand };
                face.MouseLeftButtonUp += (_, __) => click();
                var tile = new Grid { Width = w, Height = h, Margin = new Thickness(0, 0, 14, 0), Clip = new RectangleGeometry(new Rect(0, 0, w, h), 12, 12), Children = { face } };
                if (over != null) tile.Children.Add(over);
                return tile;
            }
            var closed = false;
            strip.Unloaded += (_, __) => closed = true;

            async void Fill()
            {
                try
                {
                    var trailer = Perf.Trailers ? GameMedia.Trailer(g) : Task.FromResult<Media>(null);
                    var shots = await GameMedia.Shots(g);
                    foreach (var shot in shots)
                    {
                        var small = Images.Load(shot.Small, Perf.Pixels(560));
                        if (small == null) continue;
                        strip.Children.Add(Tile(new ImageBrush(small) { Stretch = Stretch.UniformToFill },
                            () => open(close => MediaViewer.Picture(Images.Load(shot.Full, 1920), small, close))));
                    }
                    if (strip.Children.Count > 0) strip.Visibility = Visibility.Visible;

                    var video = await trailer;
                    if (video == null || closed) return;
                    var player = new TrailerPlayer(video);
                    strip.Unloaded += (_, __) => player.Close();
                    var controls = MediaViewer.Controls(player, 34);
                    controls.HorizontalAlignment = HorizontalAlignment.Left;
                    controls.VerticalAlignment = VerticalAlignment.Bottom;
                    controls.Margin = new Thickness(10);
                    var tile = Tile(player.Picture, () => open(close => MediaViewer.Trailer(player, close)), controls);
                    var shown = false;
                    player.Opened += () =>
                    {
                        if (shown) return;
                        shown = true;
                        while (strip.Children.Count >= GameMedia.MaxTiles) strip.Children.RemoveAt(strip.Children.Count - 1);
                        strip.Children.Insert(0, tile);
                        strip.Visibility = Visibility.Visible;
                        Anim.FadeUp(tile, 0, 0, 350);
                    };
                    player.Failed += () => strip.Children.Remove(tile);
                }
                catch (Exception e) { Playnite.SDK.LogManager.GetLogger().Warn(e, "Wrapped: no pictures for the game's sheet"); }
            }
            Fill();
            return strip;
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
