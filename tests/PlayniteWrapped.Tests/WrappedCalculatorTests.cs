using System;
using System.Diagnostics;
using System.Linq;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class WrappedCalculatorTests
    {
        private static readonly Period March = B.Month(2026, 3);

        [Fact]
        public void Total_includes_deleted_games_but_top_does_not()
        {
            var a = B.Game("A");
            var r = B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 21:00", 60), B.S(Guid.NewGuid(), "2026-03-03 21:00", 30));
            Assert.Equal(TimeSpan.FromMinutes(90), r.TotalTime);
            Assert.Equal(new[] { a.Id }, r.TopGames.Select(t => t.GameId));
            Assert.Equal(new[] { a.Id }, r.PlayedGames);
        }

        [Fact]
        public void Every_played_game_keeps_its_time_and_first_and_last_session_of_the_period()
        {
            var a = B.Game("A"); var b = B.Game("B");
            var r = B.Calc(March, B.Lib(a, b),
                B.S(a, "2026-02-27 21:00", 60), B.S(a, "2026-03-20 21:00", 30), B.S(a, "2026-03-02 21:00", 60),
                B.S(b, "2026-03-05 10:00", 10));
            var ga = Assert.Single(r.Games, g => g.GameId == a.Id);
            Assert.Equal(TimeSpan.FromMinutes(90), ga.Time);
            Assert.Equal(new DateTime(2026, 3, 2, 21, 0, 0), ga.FirstLocal);
            Assert.Equal(new DateTime(2026, 3, 20, 21, 0, 0), ga.LastLocal);
            Assert.Equal(TimeSpan.FromMinutes(60), ga.Longest);
            Assert.Equal(2, r.Games.Count);
        }

        [Fact]
        public void Short_sessions_count_time_not_sessions()
        {
            var a = B.Game("A");
            var r = B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 21:00", 0.5), B.S(a, "2026-03-02 22:00", 10));
            Assert.Equal(1, r.SessionCount);
            Assert.Equal(TimeSpan.FromMinutes(10.5), r.TotalTime);
            Assert.Equal(TimeSpan.FromMinutes(10), r.AverageSession);
        }

        [Fact]
        public void Hidden_games_excluded_by_default()
        {
            var h = B.Game("H", hidden: true);
            var r = B.Calc(March, B.Lib(h), B.S(h, "2026-03-02 21:00", 60));
            Assert.Equal(TimeSpan.Zero, r.TotalTime);
            Assert.True(r.IsEmpty);
        }

        [Fact]
        public void Hidden_games_kept_when_option_off()
        {
            var h = B.Game("H", hidden: true);
            var r = WrappedCalculator.Calculate(March, new[] { B.S(h, "2026-03-02 21:00", 60) }, AchievementData.Empty, B.Lib(h),
                new CalcOptions { ExcludeHidden = false, NowLocal = B.Opts.NowLocal });
            Assert.Equal(TimeSpan.FromMinutes(60), r.TotalTime);
        }

        [Fact]
        public void Total_time_alone_matches_the_full_report()
        {
            var a = B.Game("A"); var h = B.Game("H", hidden: true); var gone = B.Game("Gone");
            var sessions = new[]
            {
                B.S(a, "2026-02-27 21:00", 60), B.S(a, "2026-03-02 21:00", 45), B.S(h, "2026-03-03 21:00", 30),
                B.S(gone, "2026-03-04 21:00", 20), B.S(a, "2026-04-01 00:30", 10)
            };
            var lib = B.Lib(a, h); // "Gone" was deleted: its time still counts
            Assert.Equal(TimeSpan.FromMinutes(65), WrappedCalculator.TotalTime(March, sessions, lib, B.Opts));
            Assert.Equal(WrappedCalculator.Calculate(March, sessions, AchievementData.Empty, lib, B.Opts).TotalTime,
                WrappedCalculator.TotalTime(March, sessions, lib, B.Opts));
        }

        [Fact]
        public void Session_counts_on_start_day()
        {
            var a = B.Game("A");
            var week = B.Week("2026-03-04");
            // Sunday 23:30 belongs to the week of Monday 2 March, even though it ends on Monday 9.
            var r = B.Calc(week, B.Lib(a), B.S(a, "2026-03-08 23:30", 120));
            Assert.Equal(1, r.ActiveDays);
            Assert.Equal(TimeSpan.FromMinutes(120), r.TotalTime);
            Assert.True(B.Calc(week.Next(), B.Lib(a), B.S(a, "2026-03-08 23:30", 120)).IsEmpty);
        }

        [Fact]
        public void Marathons_rank_games_by_their_longest_session()
        {
            var games = Enumerable.Range(0, 7).Select(i => B.Game("G" + i)).ToArray();
            var sessions = games.Select((g, i) => B.S(g, "2026-03-0" + (i + 1) + " 20:00", 30 + 10 * i)).ToList();
            sessions.Add(B.S(games[0], "2026-03-09 20:00", 300)); // G0's best session beats everyone
            var r = B.Calc(March, B.Lib(games), sessions.ToArray());
            Assert.Equal(new[] { games[0].Id, games[6].Id, games[5].Id, games[4].Id, games[3].Id }, r.Marathons.Select(m => m.GameId));
            Assert.Equal(TimeSpan.FromMinutes(300), r.Marathons[0].Duration);
        }

        [Fact]
        public void Longest_session_is_the_longest_known_one()
        {
            var a = B.Game("A"); var b = B.Game("B");
            var r = B.Calc(March, B.Lib(a, b), B.S(a, "2026-03-02 21:00", 60), B.S(b, "2026-03-05 14:00", 200), B.S(Guid.NewGuid(), "2026-03-06 14:00", 500));
            Assert.Equal(b.Id, r.LongestSession.GameId);
            Assert.Equal(TimeSpan.FromMinutes(200), r.LongestSession.Duration);
        }

        [Fact]
        public void First_time_game_requires_no_earlier_session()
        {
            var a = B.Game("A"); var b = B.Game("B");
            var r = B.Calc(March, B.Lib(a, b), B.S(a, "2026-02-10 21:00", 60), B.S(a, "2026-03-02 21:00", 60), B.S(b, "2026-03-03 21:00", 60));
            Assert.Equal(new[] { b.Id }, r.FirstTimeGames);
        }

        [Fact]
        public void Added_games_are_those_added_in_the_period()
        {
            var a = B.Game("A", added: new DateTime(2026, 3, 15)); var b = B.Game("B", added: new DateTime(2026, 2, 15));
            Assert.Equal(new[] { a.Id }, B.Calc(March, B.Lib(a, b), B.S(a, "2026-03-16 21:00", 10)).AddedGames);
        }

        [Fact]
        public void Top_is_five_ordered_by_time_with_share()
        {
            var games = Enumerable.Range(1, 6).Select(i => B.Game("G" + i)).ToArray();
            var sessions = games.Select((g, i) => B.S(g, "2026-03-0" + (i + 1) + " 20:00", 10 * (i + 1))).ToArray();
            var r = B.Calc(March, B.Lib(games), sessions);
            Assert.Equal(5, r.TopGames.Count);
            Assert.Equal(games[5].Id, r.TopGames[0].GameId);
            Assert.Equal(60.0 / 210, r.TopGames[0].Share, 6);
            Assert.True(r.TopGames.Zip(r.TopGames.Skip(1), (x, y) => x.Time >= y.Time).All(ok => ok));
            Assert.Equal(6, r.DistinctGames);
        }

        [Fact]
        public void Previous_total_from_previous_period_or_null()
        {
            var a = B.Game("A");
            Assert.Null(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 21:00", 60)).PreviousTotalTime);
            Assert.Equal(TimeSpan.FromMinutes(30), B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 21:00", 60), B.S(a, "2026-02-20 21:00", 30)).PreviousTotalTime);
        }

        [Fact]
        public void Empty_period_is_empty()
        {
            Assert.True(B.Calc(March, B.Lib()).IsEmpty);
        }

        [Fact]
        public void Fifty_thousand_sessions_under_200ms()
        {
            var games = Enumerable.Range(0, 2000).Select(i => B.Game("G" + i, genres: new[] { "Action", "RPG" })).ToArray();
            var rnd = new Random(1);
            var start = new DateTime(2024, 1, 1);
            var sessions = Enumerable.Range(0, 50000).Select(i => new Session
            {
                GameId = games[rnd.Next(games.Length)].Id,
                StartLocal = start.AddMinutes(rnd.Next(0, 3 * 365 * 24 * 60)),
                Seconds = rnd.Next(30, 14400)
            }).ToArray();
            var lib = B.Lib(games);
            WrappedCalculator.Calculate(B.Year(2025), sessions, AchievementData.Empty, lib, B.Opts); // warm-up (JIT)
            var sw = Stopwatch.StartNew();
            WrappedCalculator.Calculate(B.Year(2025), sessions, AchievementData.Empty, lib, B.Opts);
            Assert.True(sw.ElapsedMilliseconds < 200, sw.ElapsedMilliseconds + " ms");
        }
    }
}
