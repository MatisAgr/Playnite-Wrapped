using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class ExtrasTests
    {
        private static readonly Period March = B.Month(2026, 3);

        private static GameInfo G(string name, string[] genres = null, int? score = null, int? year = null, double playtimeHours = 0,
            string[] devs = null, string[] pubs = null, bool hidden = false, DateTime? added = null)
        {
            var g = B.Game(name, genres, hidden: hidden, added: added);
            g.Score = score;
            g.ReleaseYear = year;
            g.Playtime = TimeSpan.FromHours(playtimeHours);
            g.Developers = devs ?? new string[0];
            g.Publishers = pubs ?? new string[0];
            return g;
        }

        [Fact]
        public void Backlog_is_visible_games_never_launched_and_owned_by_period_end()
        {
            var played = G("played");
            var never = G("never");
            var hidden = G("hidden", hidden: true);
            var playnite = G("playnite time", playtimeHours: 2);
            var later = G("later", added: new DateTime(2026, 5, 1));
            var r = B.Calc(March, B.Lib(played, never, hidden, playnite, later), B.S(played, "2026-03-02 20:00", 60));
            Assert.Equal(new[] { never.Id }, r.Backlog);
        }

        [Fact]
        public void Recommendation_is_the_unplayed_game_closest_to_what_you_play_most()
        {
            var rpg = G("R", new[] { "RPG", "Open World" });
            var racer = G("Car", new[] { "Racing" });
            var likeRpg = G("Like R", new[] { "RPG", "Open World" });
            var likeRacer = G("Like Car", new[] { "Racing" });
            var sessions = new[] { B.S(rpg, "2026-03-02 20:00", 600), B.S(racer, "2026-03-03 20:00", 30) };

            var r = B.Calc(March, B.Lib(rpg, racer, likeRpg, likeRacer), sessions);
            Assert.Equal(likeRpg.Id, r.Recommendation);
            Assert.Equal(new[] { rpg.Id }, r.RecommendationBecause);
        }

        [Fact]
        public void Recommendations_list_the_next_ideas_best_first()
        {
            var rpg = G("R", new[] { "RPG", "Open World" });
            var close = G("Close", new[] { "RPG", "Open World" });
            var half = G("Half", new[] { "RPG" });
            var other = G("Other", new[] { "Racing" });
            var r = B.Calc(March, B.Lib(rpg, close, half, other), B.S(rpg, "2026-03-02 20:00", 600));
            Assert.Equal(new[] { close.Id, half.Id }, r.Recommendations.Select(x => x.GameId));
            Assert.Equal(new[] { rpg.Id }, r.Recommendations[1].Because);
        }

        [Fact]
        public void Games_set_aside_with_the_later_tag_are_not_recommended()
        {
            var rpg = G("R", new[] { "RPG", "Open World" });
            var close = G("Close", new[] { "RPG", "Open World" });
            close.Tags = new[] { "Later" };
            var half = G("Half", new[] { "RPG" });
            var opts = B.Opts;
            opts.LaterTag = "Later";
            var r = WrappedCalculator.Calculate(March, new[] { B.S(rpg, "2026-03-02 20:00", 600) }, AchievementData.Empty, B.Lib(rpg, close, half), opts);
            Assert.Equal(half.Id, r.Recommendation);
        }

        [Fact]
        public void Recommendation_weighs_first_tags_more()
        {
            var souls = G("Souls", new[] { "Action" });
            souls.Tags = new[] { "Souls-like", "Dark Fantasy", "Cute" };
            var sameTop = G("Same top tag", new[] { "Action" });
            sameTop.Tags = new[] { "Souls-like", "Puzzle" };
            var sameLast = G("Same last tag", new[] { "Action" });
            sameLast.Tags = new[] { "Puzzle", "Cute" };

            var r = B.Calc(March, B.Lib(souls, sameTop, sameLast), B.S(souls, "2026-03-02 20:00", 60));
            Assert.Equal(sameTop.Id, r.Recommendation);
        }

        [Fact]
        public void Recommendation_explains_with_up_to_two_played_games_and_breaks_ties_by_score()
        {
            var a = G("A", new[] { "Shooter" });
            var b = G("B", new[] { "Shooter" });
            var c = G("C", new[] { "Shooter" });
            var low = G("Low", new[] { "Shooter" }, score: 50);
            var high = G("High", new[] { "Shooter" }, score: 80);
            var r = B.Calc(March, B.Lib(a, b, c, low, high),
                B.S(a, "2026-03-02 20:00", 300), B.S(b, "2026-03-03 20:00", 200), B.S(c, "2026-03-04 20:00", 100));
            Assert.Equal(high.Id, r.Recommendation);
            Assert.Equal(new[] { a.Id, b.Id }, r.RecommendationBecause);
        }

        [Fact]
        public void Recommendation_skips_games_with_an_hour_or_more()
        {
            var shooter = G("S", new[] { "Shooter" });
            var veteran = G("V", new[] { "Shooter" }, playtimeHours: 1);
            var r = B.Calc(March, B.Lib(shooter, veteran), B.S(shooter, "2026-03-02 20:00", 60));
            Assert.Null(r.Recommendation);
        }

        [Fact]
        public void Studios_split_a_game_time_equally_between_developers()
        {
            var a = G("A", devs: new[] { "X", "Y" }, pubs: new[] { "P" });
            var b = G("B", devs: new[] { "X" });
            var r = B.Calc(March, B.Lib(a, b), B.S(a, "2026-03-02 20:00", 60), B.S(b, "2026-03-03 20:00", 30));
            Assert.Equal(new[] { "X", "Y" }, r.Developers.Select(d => d.Name));
            Assert.Equal(TimeSpan.FromMinutes(60), r.Developers[0].Time);
        }

        [Fact]
        public void Milestones_count_the_highest_threshold_crossed_in_the_period()
        {
            var a = G("A"); var b = G("B"); var c = G("C"); var d = G("D");
            var r = B.Calc(March, B.Lib(a, b, c, d),
                B.S(a, "2026-02-10 20:00", 9 * 60), B.S(a, "2026-03-02 20:00", 120),      // 9 h -> 11 h
                B.S(b, "2026-01-10 20:00", 45 * 60), B.S(b, "2026-03-03 20:00", 60 * 60), // 45 h -> 105 h
                B.S(c, "2026-03-04 20:00", 5 * 60),                                       // 5 h: none
                B.S(d, "2026-02-04 20:00", 12 * 60));                                     // crossed 10 h in February
            Assert.Equal(new[] { 100, 10 }, r.Milestones.Select(m => m.Hours));
            Assert.Equal(new[] { b.Id }, r.Milestones[0].Games);
            Assert.Equal(new[] { a.Id }, r.Milestones[1].Games);
            Assert.Equal(1, r.PreviousMilestoneCount);
        }

        [Fact]
        public void Comebacks_need_180_days_away_for_a_year_and_90_otherwise()
        {
            var a = G("A"); var b = G("B"); var c = G("C");
            var s = new[]
            {
                B.S(a, "2025-03-01 20:00", 60), B.S(a, "2026-02-01 20:00", 60),
                B.S(b, "2025-10-01 20:00", 60), B.S(b, "2026-01-10 20:00", 60),
                B.S(c, "2026-01-12 20:00", 60),
            };
            var year = B.Calc(B.Year(2026), B.Lib(a, b, c), s);
            var only = Assert.Single(year.Comebacks);
            Assert.Equal(a.Id, only.GameId);
            Assert.Equal(337, only.DaysAway);

            var jan = B.Calc(B.Month(2026, 1), B.Lib(a, b, c), s);
            Assert.Equal(new[] { b.Id }, jan.Comebacks.Select(x => x.GameId));
        }

        [Fact]
        public void Generation_uses_time_weighted_median_and_oldest_fifteen_percent()
        {
            var a = G("A", year: 2016); var b = G("B", year: 2004); var c = G("C", year: 2020); var d = G("D");
            var r = B.Calc(March, B.Lib(a, b, c, d),
                B.S(a, "2026-03-02 20:00", 60), B.S(b, "2026-03-03 20:00", 20),
                B.S(c, "2026-03-04 20:00", 30), B.S(d, "2026-03-05 20:00", 100));
            Assert.Equal(2016, r.HeartYear);
            Assert.Equal(2004, r.OldYear);
            Assert.Equal(34, r.GuessedAge);
        }

        [Fact]
        public void Release_ages_split_time_into_new_recent_and_classic_games()
        {
            // March 2026: new = released in 2026, recent = 2019 to 2025, classic = 2018 and before; undated games are left out.
            var a = G("A", year: 2026); var b = G("B", year: 2024); var c = G("C", year: 2019); var e = G("E", year: 2018); var d = G("D");
            var r = B.Calc(March, B.Lib(a, b, c, e, d),
                B.S(a, "2026-03-02 20:00", 60), B.S(b, "2026-03-03 20:00", 20), B.S(c, "2026-03-04 20:00", 10),
                B.S(e, "2026-03-05 20:00", 10), B.S(d, "2026-03-06 20:00", 100));
            Assert.Equal(new[] { ReleaseAge.New, ReleaseAge.Recent, ReleaseAge.Classic }, r.ReleaseAges.Select(x => x.Age));
            Assert.Equal(new[] { 0.6, 0.3, 0.1 }, r.ReleaseAges.Select(x => Math.Round(x.Fraction, 3)));
            Assert.Equal(new[] { a.Id, b.Id, e.Id },r.ReleaseAges.Select(x => x.TopGame));
        }

        [Fact]
        public void Release_ages_are_empty_without_release_years()
        {
            var a = G("A");
            Assert.Empty(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 20:00", 60)).ReleaseAges);
        }

        [Fact]
        public void Generation_is_null_without_release_years()
        {
            var a = G("A");
            Assert.Null(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 20:00", 60)).HeartYear);
        }

        [Fact]
        public void Timeline_lists_each_game_at_its_first_play_in_the_period()
        {
            var a = G("A"); var b = G("B");
            var r = B.Calc(March, B.Lib(a, b),
                B.S(a, "2026-02-20 20:00", 60), B.S(b, "2026-03-05 20:00", 60),
                B.S(a, "2026-03-10 20:00", 60), B.S(a, "2026-03-02 20:00", 60));
            Assert.Equal(new[] { a.Id, b.Id }, r.Timeline.Select(t => t.GameId));
            Assert.Equal(new DateTime(2026, 3, 2, 20, 0, 0), r.Timeline[0].FirstLocal);
        }

        [Fact]
        public void Timeline_spans_merge_sessions_less_than_a_day_apart_in_a_month()
        {
            var a = G("A");
            var r = B.Calc(March, B.Lib(a),
                B.S(a, "2026-03-02 20:00", 60), B.S(a, "2026-03-03 10:00", 60), B.S(a, "2026-03-10 20:00", 30));
            var spans = r.Timeline[0].Spans;
            Assert.Equal(2, spans.Count);
            Assert.Equal(new DateTime(2026, 3, 2, 20, 0, 0), spans[0].Start);
            Assert.Equal(new DateTime(2026, 3, 3, 11, 0, 0), spans[0].End);
            Assert.Equal(new DateTime(2026, 3, 10, 20, 30, 0), spans[1].End);
        }

        [Fact]
        public void Timeline_spans_stop_at_the_period_end()
        {
            var a = G("A");
            var r = B.Calc(March, B.Lib(a), B.S(a, "2026-03-31 23:00", 180));
            Assert.Equal(March.End, r.Timeline[0].Spans[0].End);
        }

        [Fact]
        public void Rarest_unlocks_are_the_five_lowest_percentages_in_the_period()
        {
            var a = G("A");
            var unlocks = new[] { 9.0, 1.0, 50.0, 3.0, 0.5, 7.0 }
                .Select((p, i) => new Unlock { GameId = a.Id, Name = "u" + i, GlobalPercent = p, UnlockLocal = new DateTime(2026, 3, 2 + i) })
                .Concat(new[] { new Unlock { GameId = a.Id, Name = "none", UnlockLocal = new DateTime(2026, 3, 9) } })
                .ToList();
            var r = WrappedCalculator.Calculate(March, new Session[0], new AchievementData(unlocks, new Dictionary<Guid, int>()), B.Lib(a), B.Opts);
            Assert.Equal(new[] { 0.5, 1.0, 3.0, 7.0, 9.0 }, r.RarestUnlocks.Select(u => u.GlobalPercent.Value));
        }

        [Fact]
        public void Previous_rhythm_counts_sessions_days_and_average()
        {
            var a = G("A");
            var r = B.Calc(March, B.Lib(a),
                B.S(a, "2026-02-02 20:00", 40), B.S(a, "2026-02-03 20:00", 0.5), B.S(a, "2026-02-04 20:00", 80),
                B.S(a, "2026-03-02 20:00", 60));
            Assert.Equal(2, r.PreviousSessionCount);
            Assert.Equal(3, r.PreviousActiveDays);
            Assert.Equal(TimeSpan.FromMinutes(60), r.PreviousAverageSession);

            Assert.Null(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 20:00", 60)).PreviousSessionCount);
        }
    }
}
