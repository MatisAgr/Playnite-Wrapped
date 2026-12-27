using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace PlayniteWrapped.Data
{
    public sealed class Session
    {
        public Guid GameId { get; set; }
        public DateTime StartLocal { get; set; }
        public int Seconds { get; set; }
    }

    public sealed class Unlock
    {
        public Guid GameId { get; set; }
        public string Name { get; set; }
        public DateTime UnlockLocal { get; set; }
        public double? GlobalPercent { get; set; }
        public string IconPath { get; set; }
        public string Description { get; set; }
    }

    /// <summary>A picture ScreenshotsVisualizer lists for a game.</summary>
    public sealed class Screenshot
    {
        public Guid GameId { get; set; }
        public string Path { get; set; }
        public DateTime TakenLocal { get; set; }
    }

    public sealed class AchievementData
    {
        public static readonly AchievementData Empty = new AchievementData(new Unlock[0], new Dictionary<Guid, int>());

        public IReadOnlyList<Unlock> Unlocks { get; }
        public IReadOnlyDictionary<Guid, int> TotalByGame { get; }

        public AchievementData(IReadOnlyList<Unlock> unlocks, IReadOnlyDictionary<Guid, int> totalByGame)
        {
            Unlocks = unlocks;
            TotalByGame = totalByGame;
        }
    }

    public sealed class GameInfo
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string CoverPath { get; set; }
        public string BackgroundPath { get; set; }
        /// <summary>The Steam app id of a game from the Steam library, or whose links lead to its Steam page; null otherwise.</summary>
        public string SteamAppId { get; set; }
        public IReadOnlyList<string> Genres { get; set; } = Array.Empty<string>();
        /// <summary>In Playnite's order: stores list the most voted tags first.</summary>
        public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> Platforms { get; set; } = Array.Empty<string>();
        public string Source { get; set; }
        public DateTime? AddedLocal { get; set; }
        public bool Hidden { get; set; }
        public bool IsEmulated { get; set; }
        /// <summary>Playnite's own lifetime playtime (may predate GameActivity).</summary>
        public TimeSpan Playtime { get; set; }
        public int? ReleaseYear { get; set; }
        public IReadOnlyList<string> Developers { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> Publishers { get; set; } = Array.Empty<string>();
        /// <summary>Critic score, else community score (0-100).</summary>
        public int? Score { get; set; }
    }

    public sealed class LibraryView : ReadOnlyDictionary<Guid, GameInfo>
    {
        public LibraryView(IDictionary<Guid, GameInfo> games) : base(games) { }

        public GameInfo Find(Guid id) => TryGetValue(id, out var g) ? g : null;
    }
}
