using System;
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
    }
}
