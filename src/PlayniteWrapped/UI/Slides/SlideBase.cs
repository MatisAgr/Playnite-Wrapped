using System;
using System.Windows;
using System.Windows.Controls;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI.Slides
{
    public class SlideBase : UserControl, ISlide
    {
        public virtual bool HasData(WrappedReport r) => true;
        public virtual void Bind(WrappedReport r, LibraryView lib) { }
        public GameInfo Featured { get; protected set; }
        public virtual void PlayIn() { }
        public virtual TimeSpan Duration => TimeSpan.FromSeconds(7);
        public bool Blocking { get; protected set; }
        public event Action Unblocked;
        public event Action PauseRequested;

        protected void Unblock() { Blocking = false; Unblocked?.Invoke(); }
        protected void RequestPause() => PauseRequested?.Invoke();

        protected static TextBlock Text(string text, string style, double size = 0)
        {
            var t = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis };
            t.SetResourceReference(StyleProperty, style);
            if (size > 0) { t.FontSize = size; t.LineHeight = size * 1.1; }
            return t;
        }

        /// <summary>Asks the window to show a game's sheet over the slide.</summary>
        public event Action<GameInfo, SheetAction> GameOpened;

        /// <summary>A click on the element opens the game's sheet; the hand cursor also gives it the hover glow.</summary>
        protected T Opens<T>(T element, GameInfo g) where T : FrameworkElement
        {
            if (g == null) return element;
            element.Cursor = System.Windows.Input.Cursors.Hand;
            // Handling the press too keeps the window's press-and-hold pause from starting.
            element.MouseLeftButtonDown += (_, e) => e.Handled = true;
            element.MouseLeftButtonUp += (_, e) => { e.Handled = true; OpenGame(g); };
            return element;
        }

        protected void OpenGame(GameInfo g, SheetAction action = null) { if (g != null) GameOpened?.Invoke(g, action); }

        protected Border CoverTile(GameInfo g, double width, double radius = 10, bool opens = true)
        {
            var b = new Border
            {
                Width = width, Height = width * 4 / 3, CornerRadius = new CornerRadius(radius),
                Background = UI.ArtCache.CoverBrush(g), ToolTip = g?.Name
            };
            return opens ? Opens(b, g) : b;
        }
    }
}
