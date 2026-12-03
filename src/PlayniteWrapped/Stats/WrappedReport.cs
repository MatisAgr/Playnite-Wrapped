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

    public sealed class WrappedReport
    {
        public Period Period { get; set; }
        public TimeSpan TotalTime { get; set; }
        public TimeSpan? PreviousTotalTime { get; set; }
        public double FilmEquivalent { get; set; }
        public IReadOnlyList<GameStat> TopGames { get; set; } = Array.Empty<GameStat>();
        /// <summary>Every known game played in the period, most played first.</summary>
        public IReadOnlyList<Guid> PlayedGames { get; set; } = Array.Empty<Guid>();
    }
}
