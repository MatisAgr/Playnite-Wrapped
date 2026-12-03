using System;
using System.Collections.Generic;
using System.Linq;

namespace PlayniteWrapped.Stats
{
    /// <summary>"Guess your podium": the covers offered and the score of a guess.</summary>
    public static class Podium
    {
        public sealed class Result
        {
            public int Exact { get; set; }
            public int Misplaced { get; set; }
            public int Points => 2 * Exact + Misplaced;
        }

        public static bool Playable(WrappedReport r) => r.TopGames.Count >= 3 && r.PlayedGames.Count >= 4;

        /// <summary>The top 3 and up to 3 decoys from the next most played games, shuffled.</summary>
        public static IReadOnlyList<Guid> Choices(WrappedReport r, Random rnd)
        {
            var top = r.TopGames.Take(3).Select(t => t.GameId).ToList();
            var decoys = r.PlayedGames.Skip(3).Take(12).OrderBy(_ => rnd.Next()).Take(3);
            return top.Concat(decoys).OrderBy(_ => rnd.Next()).ToList();
        }

        public static Result Score(IReadOnlyList<Guid> guess, IReadOnlyList<Guid> truth)
        {
            var res = new Result();
            for (var i = 0; i < guess.Count; i++)
            {
                if (i < truth.Count && guess[i] == truth[i]) res.Exact++;
                else if (truth.Take(3).Contains(guess[i])) res.Misplaced++;
            }
            return res;
        }
    }
}
