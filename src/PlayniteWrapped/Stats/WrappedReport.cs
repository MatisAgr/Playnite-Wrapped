using System;
using System.Collections.Generic;
using PlayniteWrapped.Data;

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
        public Unlock RarestUnlock { get; set; }
        public Guid? MostUnlocksGame { get; set; }
        public int MostUnlocksCount { get; set; }
        public IReadOnlyList<Guid> CompletedGames { get; set; } = Array.Empty<Guid>();
        public IReadOnlyList<AwardId> Awards { get; set; } = Array.Empty<AwardId>();
        public double[] Heatmap { get; set; } = new double[168];
        public Chronotype Chronotype { get; set; } = Chronotype.Balanced;
        public DateTime? BusiestDay { get; set; }
        public int? BusiestMonth { get; set; }
        public int LongestStreakDays { get; set; }
        public DateTime? LongestStreakStart { get; set; }
        /// <summary>Seconds played per active day (local date).</summary>
        public IReadOnlyDictionary<DateTime, double> SecondsByDay { get; set; } = new Dictionary<DateTime, double>();
        public IReadOnlyList<Unlock> UnlocksInPeriod { get; set; } = Array.Empty<Unlock>();
        public int LongestBreakDays { get; set; }
        public IReadOnlyList<ShareItem> Genres { get; set; } = Array.Empty<ShareItem>();
        public IReadOnlyList<ShareItem> Platforms { get; set; } = Array.Empty<ShareItem>();
        public IReadOnlyList<ShareItem> Sources { get; set; } = Array.Empty<ShareItem>();
        public PlayerProfile Profile { get; set; } = PlayerProfile.Eclectic;
        public bool IsEmpty => TotalTime == TimeSpan.Zero && UnlockCount == 0;
    }
}
