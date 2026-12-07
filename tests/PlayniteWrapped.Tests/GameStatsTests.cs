using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class GameStatsTests
    {
        private static readonly Guid Game = Guid.NewGuid(), Other = Guid.NewGuid();

        private static GameStats Stats(AchievementData a, params Session[] s) => GameStats.For(Game, s, a ?? AchievementData.Empty);

        [Fact]
        public void Sums_only_the_game_sessions()
        {
            var g = Stats(null,
                B.S(Game, "2026-03-02 20:00", 60), B.S(Game, "2026-03-03 21:00", 120), B.S(Game, "2026-03-05 20:30", 30),
                B.S(Other, "2026-03-02 10:00", 500));
            Assert.True(g.HasData);
            Assert.Equal(TimeSpan.FromMinutes(210), g.Total);
            Assert.Equal(3, g.Sessions);
            Assert.Equal(3, g.DaysPlayed);
            Assert.Equal(new DateTime(2026, 3, 2, 20, 0, 0), g.First);
            Assert.Equal(new DateTime(2026, 3, 5, 20, 30, 0), g.Last);
            Assert.Equal(TimeSpan.FromMinutes(120), g.LongestDuration);
            Assert.Equal(new DateTime(2026, 3, 3, 21, 0, 0), g.LongestStart);
            Assert.Equal(TimeSpan.FromMinutes(70), g.Average);
            Assert.Equal(2, g.LongestStreak);
            Assert.Equal(DayOfWeek.Tuesday, g.FavoriteDay);
            Assert.Equal(21, g.PeakHour);
        }

        [Fact]
        public void Best_month_and_the_month_bars_run_from_the_first_month_to_the_last()
        {
            var g = Stats(null, B.S(Game, "2026-01-10 20:00", 60), B.S(Game, "2026-03-10 20:00", 180), B.S(Game, "2026-03-11 20:00", 60));
            Assert.Equal(new DateTime(2026, 3, 1), g.BestMonth);
            Assert.Equal(TimeSpan.FromHours(4), g.BestMonthTime);
            Assert.Equal(new[] { 1, 2, 3 }, g.Months.Select(m => m.Key.Month));
            Assert.Equal(new[] { 1.0, 0, 4 }, g.Months.Select(m => m.Value.TotalHours));
        }

        [Fact]
        public void Month_bars_keep_the_last_two_years()
        {
            var g = Stats(null, B.S(Game, "2020-01-10 20:00", 60), B.S(Game, "2026-03-10 20:00", 60));
            Assert.Equal(24, g.Months.Count);
            Assert.Equal(new DateTime(2026, 3, 1), g.Months.Last().Key);
        }

        [Fact]
        public void Achievements_count_the_game_unlocks_and_name_the_rarest()
        {
            var a = new AchievementData(new[]
            {
                new Unlock { GameId = Game, Name = "Common", GlobalPercent = 60, UnlockLocal = new DateTime(2026, 3, 2) },
                new Unlock { GameId = Game, Name = "Rare", GlobalPercent = 2.5, UnlockLocal = new DateTime(2026, 3, 4) },
                new Unlock { GameId = Other, Name = "Rarer", GlobalPercent = 0.1, UnlockLocal = new DateTime(2026, 3, 4) },
            }, new Dictionary<Guid, int> { { Game, 10 } });
            var g = Stats(a);
            Assert.True(g.HasData);
            Assert.Equal(2, g.Unlocked);
            Assert.Equal(10, g.AchievementTotal);
            Assert.Equal("Rare", g.Rarest.Name);
            Assert.Equal(0, g.Sessions);
        }

        [Fact]
        public void A_game_never_played_has_no_data()
        {
            Assert.False(Stats(null, B.S(Other, "2026-03-02 10:00", 50)).HasData);
        }

        [Fact]
        public void A_scope_keeps_only_its_sessions_and_unlocks()
        {
            var a = new AchievementData(new[]
            {
                new Unlock { GameId = Game, Name = "Old", UnlockLocal = new DateTime(2025, 5, 2) },
                new Unlock { GameId = Game, Name = "New", UnlockLocal = new DateTime(2026, 3, 4) },
            }, new Dictionary<Guid, int> { { Game, 10 } });
            var s = new[] { B.S(Game, "2025-05-02 20:00", 60), B.S(Game, "2026-03-02 20:00", 30) };
            var g = GameStats.For(Game, s, a, B.Year(2026));
            Assert.Equal(TimeSpan.FromMinutes(30), g.Total);
            Assert.Equal(1, g.Unlocked);
            Assert.Equal(10, g.AchievementTotal);
        }

        [Fact]
        public void The_scope_setting_gives_the_current_period_or_the_whole_history()
        {
            var s = new[] { B.S(Game, "2025-05-02 20:00", 60), B.S(Game, "2026-03-02 20:00", 30), B.S(Other, "2020-01-01 10:00", 5) };
            var now = new DateTime(2026, 12, 7);
            Assert.Equal(B.Year(2026), GameStats.Scope(PeriodKind.Year, Game, s, now, DayOfWeek.Monday));
            Assert.Equal(B.Week("2026-12-07"), GameStats.Scope(PeriodKind.Week, Game, s, now, DayOfWeek.Monday));
            var all = GameStats.Scope(PeriodKind.All, Game, s, now, DayOfWeek.Monday);
            Assert.Equal(new DateTime(2025, 5, 2), all.Start);
            Assert.Equal(new DateTime(2026, 3, 3), all.End);
        }

        [Fact]
        public void All_time_also_covers_unlocks_older_than_the_first_session()
        {
            var s = new[] { B.S(Game, "2026-03-02 20:00", 30) };
            var unlocks = new[] { new Unlock { GameId = Game, Name = "Old", UnlockLocal = new DateTime(2024, 5, 2) } };
            var all = GameStats.Scope(PeriodKind.All, Game, s, new DateTime(2026, 12, 7), DayOfWeek.Monday, unlocks);
            Assert.Equal(new DateTime(2024, 5, 2), all.Start);
        }
    }
}
