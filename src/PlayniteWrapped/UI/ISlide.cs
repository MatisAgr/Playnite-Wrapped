using System;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    public interface ISlide
    {
        bool HasData(WrappedReport r);
        /// <summary>Kept in a game's own Wrapped (one game: no ranking, no genre mix, no backlog).</summary>
        bool ForOneGame { get; }
        void Bind(WrappedReport r, LibraryView lib);
        /// <summary>Game whose artwork and colour dress the backdrop; null keeps the previous one.</summary>
        GameInfo Featured { get; }
        /// <summary>Game whose music plays: one whose cover is on the slide; null keeps the music already playing.</summary>
        GameInfo Music { get; }
        /// <summary>Covers drawn on the slide.</summary>
        System.Collections.Generic.List<GameInfo> Shown { get; }
        /// <summary>The slide puts a game in the spotlight now (a hovered cover): its music and artwork.</summary>
        event Action<GameInfo, bool> Spotlighted;
        void PlayIn();
        TimeSpan Duration { get; }
        /// <summary>True while the slide waits for the user (the story clock holds and clicks don't navigate).</summary>
        bool Blocking { get; }
        event Action Unblocked;
        /// <summary>The user started exploring the slide: the story pauses until they resume or move on.</summary>
        event Action PauseRequested;
        /// <summary>A cover was clicked: the window shows that game's sheet, with the slide's own main button when it gives one.</summary>
        event Action<GameInfo, SheetAction> GameOpened;
        event Action<Func<Action, System.Windows.FrameworkElement>> OverlayOpened;
    }
}
