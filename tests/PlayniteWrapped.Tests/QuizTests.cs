using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class QuizTests
    {
        private static readonly string[] Genres = { "Shooter", "RPG", "Racing", "Puzzle", "Strategy", "Sport" };
        private static readonly string[] Platforms = { "PC (Windows)", "PlayStation 5", "Nintendo Switch" };
        private static readonly string[] Sources = { "Steam", "Epic", "GOG", "Xbox", "Ubisoft Connect" };

        /// <summary>Two years of play on 12 games, two never launched, one launched once, achievements on four (one complete), five emulated.</summary>
        private static QuizData Rich(out List<GameInfo> games)
        {
            games = new List<GameInfo>();
            for (var i = 0; i < 14; i++)
            {
                var g = B.Game("Game " + i, new[] { Genres[i % 6], Genres[(i + 2) % 6] }, new[] { Platforms[i % 3] },
                    added: new DateTime(2024, 1, 1).AddDays(17 * i), source: Sources[i % 5]);
                g.ReleaseYear = 1998 + i * 2;
                g.Developers = new[] { "Dev " + (i % 5) };
                g.Publishers = new[] { "Pub " + (i % 4) };
                g.Score = 60 + i * 2;
                g.IsEmulated = i >= 6 && i <= 10;
                games.Add(g);
            }
            var once = B.Game("Once", new[] { "Puzzle" }, new[] { Platforms[0] }, added: new DateTime(2024, 3, 1), source: "Steam");
            once.ReleaseYear = 2030;
            games.Add(once);
            var sessions = new List<Session>();
            for (var i = 0; i < 12; i++)
            {
                var n = 30 - 2 * i; // game 0 is played most
                for (var k = 0; k < n; k++)
                {
                    var day = new DateTime(2025, 1, 3).AddDays(k * 21 + i * 5);
                    sessions.Add(B.S(games[i], day.AddHours(8 + (k * 5 + i) % 16).ToString("yyyy-MM-dd HH:mm"), 30 + (k * 37 + i * 11) % 200));
                }
            }
            sessions.Add(B.S(games[3], "2025-02-01 23:30", 300)); // the longest session
            sessions.Add(B.S(games[5], "2026-11-20 01:00", 120)); // late comeback
            sessions.Add(B.S(games[2], "2025-12-25 20:00", 90)); // Christmas
            sessions.Add(B.S(once, "2025-09-09 21:00", 45)); // launched once
            var unlocks = new List<Unlock>();
            for (var i = 0; i < 4; i++)
                for (var k = 0; k <= i * 2; k++)
                    unlocks.Add(new Unlock { GameId = games[i].Id, Name = "A" + i + "_" + k, GlobalPercent = 2 + i * 7 + k, UnlockLocal = new DateTime(2025, 6, 1).AddDays(k + i) });
            var totals = new Dictionary<Guid, int> { [games[0].Id] = 1, [games[1].Id] = 10, [games[2].Id] = 10, [games[3].Id] = 10, [games[4].Id] = 20 };
            return QuizData.From(sessions, new AchievementData(unlocks, totals), B.Lib(games.ToArray()), B.Opts);
        }

        [Fact]
        public void There_are_at_least_sixty_templates()
        {
            Assert.True(Quiz.Keys.Count >= 62, Quiz.Keys.Count + " templates");
        }

        [Fact]
        public void Every_template_builds_four_distinct_choices_with_a_valid_answer()
        {
            var data = Rich(out _);
            var built = new HashSet<string>();
            foreach (var key in Quiz.Keys)
                for (var seed = 0; seed < 25; seed++)
                {
                    var q = Quiz.Make(key, data, new Random(seed));
                    if (q == null) continue;
                    built.Add(key);
                    Assert.Equal(4, q.Choices.Count);
                    Assert.Equal(4, q.Choices.Distinct().Count());
                    Assert.InRange(q.Answer, 0, 3);
                }
            var missing = Quiz.Keys.Except(built).ToList();
            Assert.True(missing.Count <= 2, "Templates never built on rich data: " + string.Join(", ", missing));
        }

        [Fact]
        public void Build_draws_ten_different_questions()
        {
            var qs = Quiz.Build(Rich(out _), new Random(7));
            Assert.Equal(10, qs.Count);
            Assert.Equal(10, qs.Select(q => q.Key).Distinct().Count());
        }

        [Fact]
        public void Top_all_time_answer_is_the_most_played_game()
        {
            var data = Rich(out var games);
            var q = Quiz.Make("TopAllTime", data, new Random(1));
            Assert.Equal(games[0].Id, q.Choices[q.Answer]);
        }

        [Fact]
        public void Busiest_month_notes_give_every_month_its_hours()
        {
            var data = Rich(out _);
            var q = Quiz.Make("BusiestMonthOfYear", data, new Random(1));
            Assert.Equal(q.Choices.Count, q.Notes.Count);
            for (var i = 0; i < q.Choices.Count; i++)
            {
                var month = ((QuizMonth)q.Choices[i]).Start;
                var hours = data.ByMonth[month].Values.Sum() / 3600;
                Assert.Equal(hours >= 10 ? Math.Round(hours) : Math.Round(hours, 1), ((QuizHours)q.Notes[i]).Hours);
            }
        }

        [Fact]
        public void Head_to_head_notes_give_every_game_its_hours()
        {
            var data = Rich(out _);
            var q = Quiz.Make("HeadToHead", data, new Random(1));
            Assert.All(q.Notes, n => Assert.IsType<QuizHours>(n));
            Assert.Equal(q.Notes.Max(n => ((QuizHours)n).Hours), ((QuizHours)q.Notes[q.Answer]).Hours);
        }

        [Fact]
        public void Longest_session_answer_is_that_session_game()
        {
            var data = Rich(out var games);
            var q = Quiz.Make("LongestSessionGame", data, new Random(1));
            Assert.Equal(games[3].Id, q.Choices[q.Answer]);
        }

        [Fact]
        public void Never_launched_answer_is_a_backlog_game()
        {
            var data = Rich(out var games);
            var q = Quiz.Make("NeverLaunched", data, new Random(2));
            Assert.Contains(q.Choices[q.Answer], new object[] { games[12].Id, games[13].Id });
        }

        [Fact]
        public void Completed_answer_is_the_fully_unlocked_game()
        {
            var data = Rich(out var games);
            var q = Quiz.Make("Completed", data, new Random(3));
            Assert.Equal(games[0].Id, q.Choices[q.Answer]);
        }

        [Fact]
        public void Longest_wait_answer_waited_longest_between_added_and_first_launch()
        {
            var q = Quiz.Make("LongestWait", Rich(out _), new Random(1));
            Assert.Equal(q.Notes.Max(n => ((QuizDays)n).Days), ((QuizDays)q.Notes[q.Answer]).Days);
        }

        [Fact]
        public void Favorite_release_year_is_the_year_of_the_most_played_games()
        {
            var q = Quiz.Make("FavoriteReleaseYear", Rich(out _), new Random(1));
            Assert.Equal("1998", q.Choices[q.Answer]);
        }

        [Fact]
        public void Never_launched_share_is_backlog_over_library()
        {
            var q = Quiz.Make("NeverLaunchedShare", Rich(out _), new Random(1));
            Assert.Equal(0.13, ((QuizPercent)q.Choices[q.Answer]).Share, 6); // 2 of 15, rounded to a whole percent
        }

        [Fact]
        public void One_shot_answer_was_launched_once()
        {
            var q = Quiz.Make("OneShot", Rich(out var games), new Random(1));
            Assert.Equal(games[14].Id, q.Choices[q.Answer]);
        }

        [Fact]
        public void Holiday_answer_is_what_was_played_on_the_latest_holiday()
        {
            var g = Enumerable.Range(0, 6).Select(i => B.Game("G" + i)).ToArray();
            var sessions = new List<Session>
            {
                B.S(g[0], "2024-12-31 22:00", 200), // an older holiday
                B.S(g[1], "2025-12-25 15:00", 90), B.S(g[2], "2025-12-25 18:00", 30),
                B.S(g[3], "2025-06-01 15:00", 300), B.S(g[4], "2025-06-02 15:00", 250), B.S(g[5], "2025-06-03 15:00", 220),
            };
            var q = Quiz.Make("Holiday", QuizData.From(sessions, AchievementData.Empty, B.Lib(g), B.Opts), new Random(1));
            Assert.Equal(new DateTime(2025, 12, 25), q.Args[0]);
            Assert.Equal(g[1].Id, q.Choices[q.Answer]);
            Assert.DoesNotContain((object)g[2].Id, q.Choices); // also played that day: not a wrong answer
        }

        [Fact]
        public void Almost_done_answer_is_the_most_advanced_unfinished_game()
        {
            var q = Quiz.Make("AlmostDone", Rich(out var games), new Random(1));
            Assert.Equal(games[3].Id, q.Choices[q.Answer]);
        }

        [Fact]
        public void Almost_done_is_not_asked_when_no_game_is_half_done()
        {
            var g = Enumerable.Range(0, 5).Select(i => B.Game("G" + i)).ToArray();
            var unlocks = g.Select((x, i) => new Unlock { GameId = x.Id, Name = "A", UnlockLocal = new DateTime(2026, 1, 1).AddDays(i) }).ToList();
            var totals = g.Select((x, i) => new { x.Id, n = 3 + i }).ToDictionary(x => x.Id, x => x.n); // 1 of 3 at best: 33 %
            var data = QuizData.From(g.Select(x => B.S(x, "2026-01-01 20:00", 60)).ToList(), new AchievementData(unlocks, totals), B.Lib(g), B.Opts);
            Assert.Null(Quiz.Make("AlmostDone", data, new Random(1)));
        }

        [Fact]
        public void Emulated_answer_is_the_most_played_emulated_game()
        {
            var q = Quiz.Make("EmulatedGame", Rich(out var games), new Random(1));
            Assert.Equal(games[6].Id, q.Choices[q.Answer]);
        }

        [Fact]
        public void First_session_hour_is_when_days_usually_start()
        {
            var g = B.Game("G");
            var sessions = new List<Session>();
            for (var i = 0; i < 12; i++)
            {
                var day = new DateTime(2026, 3, 1).AddDays(i);
                sessions.Add(B.S(g, day.ToString("yyyy-MM-dd") + " 20:00", 60));
                sessions.Add(B.S(g, day.ToString("yyyy-MM-dd") + " 23:30", 60));
                if (i % 3 == 0) sessions.Add(B.S(g, day.AddDays(1).ToString("yyyy-MM-dd") + " 01:00", 30)); // after midnight: still that evening
            }
            var q = Quiz.Make("FirstSessionHour", QuizData.From(sessions, AchievementData.Empty, B.Lib(g), B.Opts), new Random(1));
            Assert.Equal(20, ((QuizHour)q.Choices[q.Answer]).Hour);
        }

        [Fact]
        public void Empty_data_builds_no_question_and_does_not_throw()
        {
            var empty = QuizData.From(new Session[0], AchievementData.Empty, B.Lib(), B.Opts);
            Assert.Empty(Quiz.Build(empty, new Random(1)));
        }
    }
}
