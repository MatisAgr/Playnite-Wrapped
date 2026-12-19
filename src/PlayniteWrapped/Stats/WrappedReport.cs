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
        public DateTime FirstLocal { get; set; }
        public DateTime LastLocal { get; set; }
        public TimeSpan Longest { get; set; }
    }

    public sealed class SessionHighlight
    {
        public Guid GameId { get; set; }
        public DateTime StartLocal { get; set; }
        public TimeSpan Duration { get; set; }
    }

    public sealed class Milestone
    {
        public int Hours { get; set; }
        public IReadOnlyList<Guid> Games { get; set; } = Array.Empty<Guid>();
    }

    public sealed class Comeback
    {
        public Guid GameId { get; set; }
        public int DaysAway { get; set; }
    }

    /// <summary>New = released in the period's year, Recent = 1 to 7 years before, Classic = 8 years or more.</summary>
    public enum ReleaseAge { New, Recent, Classic }

    public sealed class ReleaseAgeShare
    {
        public ReleaseAge Age { get; set; }
        public double Fraction { get; set; }
        /// <summary>The most played game of this age.</summary>
        public Guid TopGame { get; set; }
    }

    public sealed class TimelineEntry
    {
        public Guid GameId { get; set; }
        public DateTime FirstLocal { get; set; }
        /// <summary>When the game was played, sessions close together merged: the bars of the Gantt slide.</summary>
        public IReadOnlyList<PlaySpan> Spans { get; set; } = Array.Empty<PlaySpan>();
    }

    public sealed class PlaySpan
    {
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
    }

    public sealed class RecommendationItem
    {
        public Guid GameId { get; set; }
        public IReadOnlyList<Guid> Because { get; set; } = Array.Empty<Guid>();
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
        /// <summary>Each game's longest session, longest first (top 5).</summary>
        public IReadOnlyList<SessionHighlight> Marathons { get; set; } = Array.Empty<SessionHighlight>();
        public IReadOnlyList<GameStat> TopGames { get; set; } = Array.Empty<GameStat>();
        /// <summary>Every game played in the period, most time first (TopGames is its first five).</summary>
        public IReadOnlyList<GameStat> Games { get; set; } = Array.Empty<GameStat>();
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
        public int? PreviousSessionCount { get; set; }
        public int? PreviousActiveDays { get; set; }
        public TimeSpan? PreviousAverageSession { get; set; }
        /// <summary>Owned by the period end, visible, never launched (no session, no Playnite playtime).</summary>
        public IReadOnlyList<Guid> Backlog { get; set; } = Array.Empty<Guid>();
        public Guid? Recommendation { get; set; }
        /// <summary>The user's genre that best explains the recommendation.</summary>
        /// <summary>Played games the recommendation is most like, strongest first (up to two).</summary>
        public IReadOnlyList<Guid> RecommendationBecause { get; set; } = Array.Empty<Guid>();
        /// <summary>The next ideas after <see cref="Recommendation"/> (which is the first), for the "another idea" button.</summary>
        public IReadOnlyList<RecommendationItem> Recommendations { get; set; } = Array.Empty<RecommendationItem>();
        public IReadOnlyList<ShareItem> Developers { get; set; } = Array.Empty<ShareItem>();
        /// <summary>Highest threshold first.</summary>
        public IReadOnlyList<Milestone> Milestones { get; set; } = Array.Empty<Milestone>();
        public int PreviousMilestoneCount { get; set; }
        /// <summary>Longest absence first.</summary>
        public IReadOnlyList<Comeback> Comebacks { get; set; } = Array.Empty<Comeback>();
        public int? HeartYear { get; set; }
        public int? OldYear { get; set; }
        public int? GuessedAge { get; set; }
        /// <summary>Share of dated play time by release age, in New, Recent, Classic order; ages with no time are left out.</summary>
        public IReadOnlyList<ReleaseAgeShare> ReleaseAges { get; set; } = Array.Empty<ReleaseAgeShare>();
        public IReadOnlyList<TimelineEntry> Timeline { get; set; } = Array.Empty<TimelineEntry>();
        /// <summary>ScreenshotsVisualizer pictures taken in the period, oldest first.</summary>
        public IReadOnlyList<Screenshot> Screenshots { get; set; } = Array.Empty<Screenshot>();
        public IReadOnlyList<Unlock> RarestUnlocks { get; set; } = Array.Empty<Unlock>();
        /// <summary>Set for a game's own Wrapped: the story keeps the slides that make sense for one game.</summary>
        public Guid? Focus { get; set; }
        /// <summary>How many games a Wrapped of some games covers; 0 for the whole library.</summary>
        public int Selection { get; set; }
        public bool IsEmpty => TotalTime == TimeSpan.Zero && UnlockCount == 0;
    }
}
