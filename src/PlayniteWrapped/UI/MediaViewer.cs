using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PlayniteWrapped.Localization;

namespace PlayniteWrapped.UI
{
    /// <summary>A picture or a trailer over the whole screen, with the button that goes back to what was under it.</summary>
    public static class MediaViewer
    {
        public const string PlayGlyph = "\uE768", PauseGlyph = "\uE769", SoundGlyph = "\uE767", MutedGlyph = "\uE74F";

        /// <summary>A picture and its lines of text; a click anywhere goes back.</summary>
        /// <param name="preview">Shown while the picture loads (it may come from the web), and gives its proportions; the picture itself when null.</param>
        public static FrameworkElement Picture(ImageSource picture, ImageSource preview, Action close, params UIElement[] text)
        {
            var shape = preview ?? picture;
            var frame = new Border
            {
                Width = 1500, Height = 1500 * (shape == null ? 9.0 / 16 : shape.Height / shape.Width), MaxHeight = text.Length > 0 ? 840 : 920, CornerRadius = new CornerRadius(18),
                Background = preview == null ? null : new ImageBrush(preview) { Stretch = Stretch.Uniform },
                Child = picture == null ? null : new Border { CornerRadius = new CornerRadius(18), Background = new ImageBrush(picture) { Stretch = Stretch.Uniform } }
            };
            var card = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Children = { frame } };
            foreach (var line in text) card.Children.Add(line);
            var stage = Stage(close, 0xE0, card);
            stage.MouseLeftButtonUp += (_, __) => close();
            Anim.Reveal(card, 0, 0.94, 350);
            return stage;
        }

        /// <summary>The trailer goes on over the whole screen; a click on it pauses it.</summary>
        public static FrameworkElement Trailer(TrailerPlayer trailer, Action close)
        {
            if (Perf.FullTrailers) trailer.Enlarge();
            var video = new Border { Background = trailer.Picture };
            video.MouseLeftButtonUp += (_, __) => trailer.TogglePlay();
            var controls = Controls(trailer, 60);
            controls.HorizontalAlignment = HorizontalAlignment.Left;
            controls.VerticalAlignment = VerticalAlignment.Bottom;
            controls.Margin = new Thickness(60, 0, 0, 50);
            Anim.FadeUp(video, 0, 0, 350);
            return Stage(close, 0xFF, video, controls);
        }

        /// <summary>Pause and sound, which follow the trailer's state.</summary>
        public static StackPanel Controls(TrailerPlayer trailer, double size)
        {
            var play = Round(size, trailer.TogglePlay);
            var sound = Round(size, trailer.ToggleSound);
            sound.Margin = new Thickness(size / 5, 0, 0, 0);
            void Show()
            {
                play.Content = trailer.Playing ? PauseGlyph : PlayGlyph;
                play.ToolTip = Loc.Get(trailer.Playing ? "LOCWrapped_Trailer_Pause" : "LOCWrapped_Trailer_Play");
                sound.Content = trailer.Muted ? MutedGlyph : SoundGlyph;
                sound.ToolTip = Loc.Get(trailer.Muted ? "LOCWrapped_Trailer_Unmute" : "LOCWrapped_Trailer_Mute");
            }
            Show();
            // Heard only while on screen: the trailer outlives the full screen view.
            play.Loaded += (_, __) => { trailer.Changed -= Show; trailer.Changed += Show; Show(); };
            play.Unloaded += (_, __) => trailer.Changed -= Show;
            return new StackPanel { Orientation = Orientation.Horizontal, Children = { play, sound } };
        }

        private static Button Round(double size, Action click)
        {
            var b = new Button { Width = size, Height = size, Padding = new Thickness(0), FontSize = size * 0.4 };
            b.SetResourceReference(FrameworkElement.StyleProperty, "OverlayButton");
            b.Click += (_, __) => click();
            return b;
        }

        /// <summary>Covers the whole window, whatever its shape.</summary>
        private static Grid Stage(Action close, byte dim, params UIElement[] content)
        {
            var back = new Button { Content = "\u2190  " + Loc.Get("LOCWrapped_Viewer_Back"), FontSize = 26, Padding = new Thickness(34, 16, 34, 16), Margin = new Thickness(60, 34, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            back.SetResourceReference(FrameworkElement.StyleProperty, "Pill");
            back.SetResourceReference(Control.BackgroundProperty, "Paper");
            back.SetResourceReference(Control.ForegroundProperty, "Ink");
            back.Click += (_, __) => close();
            var page = new Grid { Width = 1920, Height = 1080 };
            foreach (var c in content) page.Children.Add(c);
            page.Children.Add(back);
            var stage = new Grid { Background = new SolidColorBrush(Color.FromArgb(dim, 0, 0, 0)), Children = { new Viewbox { Child = page } } };
            // Nothing under it hears these clicks.
            stage.MouseLeftButtonDown += (_, e) => e.Handled = true;
            stage.MouseLeftButtonUp += (_, e) => e.Handled = true;
            return stage;
        }
    }
}
