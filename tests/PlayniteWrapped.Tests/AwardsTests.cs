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

        private static GameInfo Y(string name, int year) { var g = B.Game(name); g.ReleaseYear = year; return g; }

        [Fact]
        public void NewReleases_and_Classics_need_half_the_dated_time()
        {
            var fresh = Y("New", 2026); var old = Y("Old", 2010); var mid = Y("Mid", 2022);
            var r = B.Calc(March, B.Lib(fresh, old, mid), B.S(fresh, "2026-03-02 15:00", 60), B.S(old, "2026-03-03 15:00", 30), B.S(mid, "2026-03-04 15:00", 30));
            Assert.True(Has(r, AwardId.NewReleases));
            Assert.False(Has(r, AwardId.Classics));
            var r2 = B.Calc(March, B.Lib(fresh, old), B.S(fresh, "2026-03-02 15:00", 59), B.S(old, "2026-03-03 15:00", 61));
            Assert.False(Has(r2, AwardId.NewReleases));
            Assert.True(Has(r2, AwardId.Classics));
        }

        [Fact]
        public void WideSpan_needs_twenty_years_between_release_dates()
        {
            var a = Y("A", 2026); var b = Y("B", 2006); var c = Y("C", 2007);
            Assert.True(Has(B.Calc(March, B.Lib(a, b), B.S(a, "2026-03-02 15:00", 10), B.S(b, "2026-03-03 15:00", 10)), AwardId.WideSpan));
            Assert.False(Has(B.Calc(March, B.Lib(a, c), B.S(a, "2026-03-02 15:00", 10), B.S(c, "2026-03-03 15:00", 10)), AwardId.WideSpan));
        }

        private static WrappedReport WithShots(Period p, int count, int games)
        {
            var g = Enumerable.Range(0, games).Select(i => B.Game("G" + i)).ToArray();
            var shots = Enumerable.Range(0, count).Select(i => new Screenshot { GameId = g[i % games].Id, Path = "s" + i, TakenLocal = p.Start.AddHours(1 + i) }).ToList();
            return WrappedCalculator.Calculate(p, new[] { B.S(g[0], p.Start.AddHours(1).ToString("yyyy-MM-dd HH:mm"), 30) }, AchievementData.Empty, B.Lib(g), B.Opts, shots);
        }

        [Fact]
        public void Photographer_needs_more_screenshots_over_a_longer_period()
        {
            Assert.True(Has(WithShots(B.Week("2026-03-02"), Awards.PhotographerShots(PeriodKind.Week), 1), AwardId.Photographer));
            Assert.False(Has(WithShots(March, Awards.PhotographerShots(PeriodKind.Month) - 1, 1), AwardId.Photographer));
            Assert.True(Has(WithShots(March, Awards.PhotographerShots(PeriodKind.Month), 1), AwardId.Photographer));
            Assert.Equal(new[] { 10, 25, 50 }, new[] { PeriodKind.Week, PeriodKind.Month, PeriodKind.Year }.Select(Awards.PhotographerShots));
        }

        [Fact]
        public void GlobeTrotter_needs_screenshots_in_five_games()
        {
            Assert.True(Has(WithShots(March, 5, 5), AwardId.GlobeTrotter));
            Assert.False(Has(WithShots(March, 8, 4), AwardId.GlobeTrotter));
        }

        [Fact]
        public void Revenant_needs_a_year_away()
        {
            var a = B.Game("A"); var b = B.Game("B");
            Assert.True(Has(B.Calc(March, B.Lib(a), B.S(a, "2025-03-01 15:00", 30), B.S(a, "2026-03-02 15:00", 30)), AwardId.Revenant));
            Assert.False(Has(B.Calc(March, B.Lib(b), B.S(b, "2025-03-10 15:00", 30), B.S(b, "2026-03-02 15:00", 30)), AwardId.Revenant));
        }

        [Fact]
        public void Collector_needs_ten_games_added()
        {
            var added = Enumerable.Range(0, 10).Select(i => B.Game("N" + i, added: new DateTime(2026, 3, 5))).ToList();
            var played = B.Game("P");
            var lib = B.Lib(added.Concat(new[] { played }).ToArray());
            Assert.True(Has(B.Calc(March, lib, B.S(played, "2026-03-02 15:00", 30)), AwardId.Collector));
            var fewer = B.Lib(added.Skip(1).Concat(new[] { played }).ToArray());
            Assert.False(Has(B.Calc(March, fewer, B.S(played, "2026-03-02 15:00", 30)), AwardId.Collector));
        }

        [Fact]
        public void Sprinter_completes_a_game_first_played_in_the_period()
        {
            var a = B.Game("A");
            var totals = new Dictionary<Guid, int> { [a.Id] = 1 };
            var fresh = WithAch(B.Lib(a), new[] { U(a, "2026-03-10 20:00") }, totals, B.S(a, "2026-03-02 15:00", 60));
            Assert.True(Has(fresh, AwardId.Sprinter));
            var known = WithAch(B.Lib(a), new[] { U(a, "2026-03-10 20:00") }, totals, B.S(a, "2026-01-02 15:00", 60), B.S(a, "2026-03-02 15:00", 60));
            Assert.False(Has(known, AwardId.Sprinter));
            Assert.True(Has(known, AwardId.Completionist));
        }
    }
}
