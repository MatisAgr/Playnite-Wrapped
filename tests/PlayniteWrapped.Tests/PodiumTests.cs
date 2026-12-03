using System;
using System.Linq;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class PodiumTests
    {
        private static readonly Guid A = Guid.NewGuid(), Bg = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid();

        [Fact]
        public void Score_gives_two_points_per_exact_place_and_one_per_podium_game()
        {
            var s = Podium.Score(new[] { A, C, D }, new[] { A, Bg, C });
            Assert.Equal(1, s.Exact);
            Assert.Equal(1, s.Misplaced);
            Assert.Equal(3, s.Points);
            Assert.Equal(6, Podium.Score(new[] { A, Bg, C }, new[] { A, Bg, C }).Points);
        }

        [Fact]
        public void Choices_hold_the_top_three_and_up_to_three_decoys()
        {
            var games = Enumerable.Range(0, 9).Select(i => B.Game("G" + i)).ToArray();
            var sessions = games.Select((g, i) => B.S(g, "2026-03-02 20:00", 100 - i * 10)).ToArray();
            var r = B.Calc(B.Month(2026, 3), B.Lib(games), sessions);
            var choices = Podium.Choices(r, new Random(3));
            Assert.Equal(6, choices.Count);
            Assert.Equal(6, choices.Distinct().Count());
            Assert.All(r.TopGames.Take(3), t => Assert.Contains(t.GameId, choices));
        }

        [Fact]
        public void Needs_four_played_games()
        {
            var games = Enumerable.Range(0, 3).Select(i => B.Game("G" + i)).ToArray();
            var r = B.Calc(B.Month(2026, 3), B.Lib(games), games.Select(g => B.S(g, "2026-03-02 20:00", 60)).ToArray());
            Assert.False(Podium.Playable(r));
        }
    }
}
