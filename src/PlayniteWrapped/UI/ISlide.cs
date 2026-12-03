using System;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    public interface ISlide
    {
        bool HasData(WrappedReport r);
        void Bind(WrappedReport r, LibraryView lib);
        /// <summary>Game whose artwork and colour dress the backdrop; null keeps the previous one.</summary>
        GameInfo Featured { get; }
        void PlayIn();
        TimeSpan Duration { get; }
    }
}
