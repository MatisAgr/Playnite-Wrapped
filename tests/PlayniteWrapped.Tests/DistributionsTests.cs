using System;
using System.Linq;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class DistributionsTests
    {
        private static readonly Period March = B.Month(2026, 3);

        [Fact]
        public void Heatmap_indexes_by_weekday_and_start_hour()
        {
            var a = B.Game("A");
            var r = B.Calc(B.Week("2026-03-04"), B.Lib(a), B.S(a, "2026-03-04 22:10", 90)); // Wednesday
            Assert.Equal(168, r.Heatmap.Length);
            Assert.Equal(90 * 60, r.Heatmap[2 * 24 + 22]);
            Assert.Equal(90 * 60, r.Heatmap.Sum());
        }

        [Fact]
        public void Night_owl_above_thirty_percent_after_midnight()
        {
            var a = B.Game("A");
            var r = B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 01:00", 31), B.S(a, "2026-03-02 15:00", 69));
            Assert.Equal(Chronotype.NightOwl, r.Chronotype);
            Assert.Equal(Chronotype.Balanced, B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 01:00", 29), B.S(a, "2026-03-02 15:00", 71)).Chronotype);
        }

        [Fact]
        public void Early_bird_above_twenty_percent_in_the_morning()
        {
            var a = B.Game("A");
            Assert.Equal(Chronotype.EarlyBird, B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 07:00", 25), B.S(a, "2026-03-02 15:00", 75)).Chronotype);
        }

        [Fact]
        public void Streak_and_break_between_active_days()
        {
            var a = B.Game("A");
            var r = B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 20:00", 30), B.S(a, "2026-03-03 20:00", 30), B.S(a, "2026-03-04 20:00", 30), B.S(a, "2026-03-06 20:00", 30));
            Assert.Equal(3, r.LongestStreakDays);
            Assert.Equal(1, r.LongestBreakDays);
            Assert.Equal(new DateTime(2026, 3, 2), r.LongestStreakStart);
            Assert.Equal(4, r.SecondsByDay.Count);
            Assert.Equal(30 * 60, r.SecondsByDay[new DateTime(2026, 3, 6)]);
        }

        [Fact]
        public void Busiest_day_and_month()
        {
            var a = B.Game("A");
            var r = B.Calc(B.Year(2026), B.Lib(a), B.S(a, "2026-03-02 20:00", 30), B.S(a, "2026-07-14 20:00", 300), B.S(a, "2026-03-20 20:00", 200));
            Assert.Equal(new DateTime(2026, 7, 14), r.BusiestDay);
            Assert.Equal(7, r.BusiestMonth);
            Assert.Null(B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 20:00", 30)).BusiestMonth);
        }

        [Fact]
        public void Multi_genre_game_splits_its_time()
        {
            var a = B.Game("A", genres: new[] { "RPG", "Action" });
            var r = B.Calc(March, B.Lib(a), B.S(a, "2026-03-02 20:00", 120));
            Assert.Equal(2, r.Genres.Count);
            Assert.All(r.Genres, g => Assert.Equal(TimeSpan.FromHours(1), g.Time));
            Assert.All(r.Genres, g => Assert.Equal(0.5, g.Fraction, 6));
        }

        [Fact]
        public void More_than_six_genres_collapse_into_other()
        {
            var games = Enumerable.Range(1, 8).Select(i => B.Game("G" + i, genres: new[] { "Genre" + i })).ToArray();
            var r = B.Calc(March, B.Lib(games), games.Select((g, i) => B.S(g, "2026-03-02 20:00", 10 * (i + 1))).ToArray());
            Assert.Equal(7, r.Genres.Count);
            Assert.Equal("Genre8", r.Genres[0].Name);
            Assert.Equal("LOCWrapped_Other", r.Genres[6].Name);
            Assert.Equal(TimeSpan.FromMinutes(30), r.Genres[6].Time);
        }

        [Fact]
        public void Retro_profile_when_mostly_emulated()
        {
            var emu = B.Game("Emu", genres: new[] { "Platform" }, emulated: true);
            var pc = B.Game("Pc", genres: new[] { "Shooter" });
            Assert.Equal(PlayerProfile.Retro, B.Calc(March, B.Lib(emu, pc), B.S(emu, "2026-03-02 20:00", 180), B.S(pc, "2026-03-03 20:00", 120)).Profile);
        }

        [Fact]
        public void Profile_follows_top_genre_or_eclectic()
        {
            Assert.Equal(PlayerProfile.Adventurer, ProfileOf("Role-playing (RPG)"));
            Assert.Equal(PlayerProfile.Eclectic, ProfileOf("Card Game"));
        }

        [Fact]
        public void Profile_names_the_genre_family()
        {
            Assert.Equal(PlayerProfile.Racer, ProfileOf("Racing"));
            Assert.Equal(PlayerProfile.Athlete, ProfileOf("Sport"));
            Assert.Equal(PlayerProfile.Fighter, ProfileOf("Fighting"));
            Assert.Equal(PlayerProfile.Sharpshooter, ProfileOf("Shooter"));
            Assert.Equal(PlayerProfile.Survivor, ProfileOf("Horror"));
            Assert.Equal(PlayerProfile.Acrobat, ProfileOf("Platform"));
            Assert.Equal(PlayerProfile.Musician, ProfileOf("Music"));
            Assert.Equal(PlayerProfile.Storyteller, ProfileOf("Visual Novel"));
            Assert.Equal(PlayerProfile.Thinker, ProfileOf("Puzzle"));
            Assert.Equal(PlayerProfile.Strategist, ProfileOf("Strategy"));
            Assert.Equal(PlayerProfile.Competitor, ProfileOf("MOBA"));
            Assert.Equal(PlayerProfile.Builder, ProfileOf("Simulator"));
        }

        [Fact]
        public void One_game_over_sixty_percent_of_the_time_is_the_loyal_profile()
        {
            var main = B.Game("Main", genres: new[] { "Racing" });
            var side = B.Game("Side", genres: new[] { "Racing" });
            Assert.Equal(PlayerProfile.Loyal, B.Calc(March, B.Lib(main, side), B.S(main, "2026-03-02 20:00", 70), B.S(side, "2026-03-03 20:00", 30)).Profile);
        }

        // Two games of the same genre, half the time each: the genre decides, not one game.
        private static PlayerProfile ProfileOf(string genre)
        {
            var a = B.Game("A", genres: new[] { genre });
            var b = B.Game("B", genres: new[] { genre });
            return B.Calc(March, B.Lib(a, b), B.S(a, "2026-03-02 20:00", 60), B.S(b, "2026-03-03 20:00", 60)).Profile;
        }

        [Fact]
        public void Platforms_and_sources_are_distributed()
        {
            var a = B.Game("A", platforms: new[] { "PC" }, source: "Steam");
            var b = B.Game("B", platforms: new[] { "Nintendo Switch" }, source: "Emulator");
            var r = B.Calc(March, B.Lib(a, b), B.S(a, "2026-03-02 20:00", 90), B.S(b, "2026-03-03 20:00", 30));
            Assert.Equal(new[] { "PC", "Nintendo Switch" }, r.Platforms.Select(p => p.Name));
            Assert.Equal(0.75, r.Sources[0].Fraction, 6);
        }
    }
}
