using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class AwardsTests
    {
        private static readonly Period March = B.Month(2026, 3);

        private static bool Has(WrappedReport r, AwardId a) => r.Awards.Contains(a);

        private static Unlock U(GameInfo g, string when, double? pct = 50, string name = null) => new Unlock
        {
            GameId = g.Id, Name = name ?? Guid.NewGuid().ToString("N"), GlobalPercent = pct,
            UnlockLocal = DateTime.Parse(when, System.Globalization.CultureInfo.InvariantCulture)
        };

        private static WrappedReport WithAch(LibraryView lib, Unlock[] unlocks, Dictionary<Guid, int> totals, params Session[] s) =>
            WrappedCalculator.Calculate(March, s, new AchievementData(unlocks, totals), lib, B.Opts);

        [Fact]
        public void Marathon_needs_a_session_over_four_hours()
        {
            var a = B.Game("A");
            Assert.True(Has(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 14:00", 241)), AwardId.Marathon));
            Assert.False(Has(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 14:00", 240)), AwardId.Marathon));
        }

        [Fact]
        public void Night_owl_and_early_bird_follow_chronotype()
        {
            var a = B.Game("A");
            Assert.True(Has(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 02:00", 40), B.S(a, "2026-03-02 15:00", 60)), AwardId.NightOwl));
            Assert.True(Has(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 07:00", 30), B.S(a, "2026-03-02 15:00", 70)), AwardId.EarlyBird));
            var r = B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 15:00", 100));
            Assert.False(Has(r, AwardId.NightOwl));
            Assert.False(Has(r, AwardId.EarlyBird));
        }

        [Fact]
        public void Loyal_when_one_game_takes_most_time()
        {
            var a = B.Game("A"); var b = B.Game("B");
            Assert.True(Has(B.Calc(March, B.Lib(a, b), B.S(a, "2026-03-02 15:00", 70), B.S(b, "2026-03-03 15:00", 50)), AwardId.Loyal));
            Assert.False(Has(B.Calc(March, B.Lib(a, b), B.S(a, "2026-03-02 15:00", 60), B.S(b, "2026-03-03 15:00", 60)), AwardId.Loyal));
        }

        [Fact]
        public void Loyal_needs_one_hour()
        {
            var a = B.Game("A");
            Assert.False(Has(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 15:00", 30)), AwardId.Loyal));
        }

        [Fact]
        public void Explorer_threshold_depends_on_period()
        {
            var games = Enumerable.Range(1, 5).Select(i => B.Game("G" + i)).ToArray();
            var sessions = games.Select(g => B.S(g, "2026-03-04 15:00", 20)).ToArray();
            Assert.True(Has(B.Calc(March, B.Lib(games), sessions), AwardId.Explorer));
            Assert.False(Has(B.Calc(March, B.Lib(games), sessions.Take(4).ToArray()), AwardId.Explorer));
            Assert.True(Has(B.Calc(B.Week("2026-03-04"), B.Lib(games), sessions.Take(3).ToArray()), AwardId.Explorer));
            Assert.False(Has(B.Calc(B.Year(2026), B.Lib(games), sessions), AwardId.Explorer));
        }

        [Fact]
        public void Regular_needs_a_seven_day_streak_or_five_in_a_week()
        {
            var a = B.Game("A");
            Session[] Days(int n) => Enumerable.Range(2, n).Select(d => B.S(a, $"2026-03-{d:00} 20:00", 20)).ToArray();
            Assert.True(Has(B.Calc(March, B.Lib(a), Days(7)), AwardId.Regular));
            Assert.False(Has(B.Calc(March, B.Lib(a), Days(6)), AwardId.Regular));
            Assert.True(Has(B.Calc(B.Week("2026-03-04"), B.Lib(a), Days(5)), AwardId.Regular));
        }

        [Fact]
        public void Weekend_warrior_above_sixty_percent_on_weekends()
        {
            var a = B.Game("A");
            Assert.True(Has(B.Calc(March, B.Lib(a), B.S(a, "2026-03-07 15:00", 70), B.S(a, "2026-03-04 15:00", 30)), AwardId.WeekendWarrior));
            Assert.False(Has(B.Calc(March, B.Lib(a), B.S(a, "2026-03-07 15:00", 50), B.S(a, "2026-03-04 15:00", 50)), AwardId.WeekendWarrior));
        }

        [Fact]
        public void Retro_for_any_emulated_time()
        {
            var e = B.Game("E", emulated: true); var a = B.Game("A");
            Assert.True(Has(B.Calc(March, B.Lib(e, a), B.S(e, "2026-03-02 15:00", 5), B.S(a, "2026-03-02 16:00", 300)), AwardId.Retro));
            Assert.False(Has(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 16:00", 300)), AwardId.Retro));
        }

        [Fact]
        public void Versatile_needs_three_platforms()
        {
            var g = new[] { "PC", "PlayStation 5", "Nintendo Switch" }.Select(p => B.Game(p, platforms: new[] { p })).ToArray();
            var s = g.Select(x => B.S(x, "2026-03-02 15:00", 20)).ToArray();
            Assert.True(Has(B.Calc(March, B.Lib(g), s), AwardId.Versatile));
            Assert.False(Has(B.Calc(March, B.Lib(g), s.Take(2).ToArray()), AwardId.Versatile));
        }

        [Fact]
        public void Rare_hunter_and_achievement_stats()
        {
            var a = B.Game("A"); var b = B.Game("B");
            var unlocks = new[] { U(a, "2026-03-03 20:00", 12), U(a, "2026-03-04 20:00", 3.5, "Rare"), U(b, "2026-03-05 20:00", 60), U(a, "2026-02-01 20:00", 1) };
            var r = WithAch(B.Lib(a, b), unlocks, new Dictionary<Guid, int>());
            Assert.Equal(3, r.UnlockCount);
            Assert.Equal(3, r.UnlocksInPeriod.Count);
            Assert.Equal("Rare", r.RarestUnlock.Name);
            Assert.Equal(a.Id, r.MostUnlocksGame);
            Assert.Equal(2, r.MostUnlocksCount);
            Assert.True(Has(r, AwardId.RareHunter));
            Assert.False(Has(WithAch(B.Lib(a), new[] { U(a, "2026-03-03 20:00", 12) }, new Dictionary<Guid, int>()), AwardId.RareHunter));
        }

        [Fact]
        public void Completionist_when_last_achievement_falls_in_period()
        {
            var a = B.Game("A");
            var totals = new Dictionary<Guid, int> { [a.Id] = 2 };
            var r = WithAch(B.Lib(a), new[] { U(a, "2026-02-01 20:00"), U(a, "2026-03-10 20:00") }, totals);
            Assert.Equal(new[] { a.Id }, r.CompletedGames);
            Assert.True(Has(r, AwardId.Completionist));
            var notYet = WithAch(B.Lib(a), new[] { U(a, "2026-03-10 20:00") }, totals);
            Assert.Empty(notYet.CompletedGames);
            var before = WithAch(B.Lib(a), new[] { U(a, "2026-02-01 20:00"), U(a, "2026-02-10 20:00") }, totals);
            Assert.False(Has(before, AwardId.Completionist));
        }

        [Fact]
        public void No_achievement_data_gives_no_achievement_awards()
        {
            var a = B.Game("A");
            var r = B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 15:00", 300));
            Assert.Equal(0, r.UnlockCount);
            Assert.Null(r.RarestUnlock);
            Assert.False(Has(r, AwardId.RareHunter));
            Assert.False(Has(r, AwardId.Completionist));
        }
    }
}
