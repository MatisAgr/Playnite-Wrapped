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

        protected static Border CoverTile(GameInfo g, double width, double radius = 10) => new Border
        {
            Width = width, Height = width * 4 / 3, CornerRadius = new CornerRadius(radius),
            Background = UI.ArtCache.CoverBrush(g), ToolTip = g?.Name
        };
    }
}
