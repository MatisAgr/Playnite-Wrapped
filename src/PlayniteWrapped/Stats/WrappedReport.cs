using System;
using System.Collections.Generic;

namespace PlayniteWrapped.Stats
{
    public sealed class GameStat
    {
        public Guid GameId { get; set; }
        public TimeSpan Time { get; set; }
        public int Sessions { get; set; }
        public double Share { get; set; }
    }

    public sealed class SessionHighlight
    {
        public Guid GameId { get; set; }
        public DateTime StartLocal { get; set; }
        public TimeSpan Duration { get; set; }
    }

    public sealed class WrappedReport
    {
        public Period Period { get; set; }
        public TimeSpan TotalTime { get; set; }
        public TimeSpan? PreviousTotalTime { get; set; }
        public int SessionCount { get; set; }
        public int ActiveDays { get; set; }
        public TimeSpan AverageSession { get; set; }
        public SessionHighlight LongestSession { get; set; }
        public IReadOnlyList<GameStat> TopGames { get; set; } = Array.Empty<GameStat>();
        /// <summary>Every known game played in the period, most played first.</summary>
        public IReadOnlyList<Guid> PlayedGames { get; set; } = Array.Empty<Guid>();
        public IReadOnlyList<Guid> FirstTimeGames { get; set; } = Array.Empty<Guid>();
        public IReadOnlyList<Guid> AddedGames { get; set; } = Array.Empty<Guid>();
        public int DistinctGames => PlayedGames.Count;
        public int UnlockCount { get; set; }
        public bool IsEmpty => TotalTime == TimeSpan.Zero && UnlockCount == 0;
    }
}
