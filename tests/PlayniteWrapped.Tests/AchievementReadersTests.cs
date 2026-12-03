using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PlayniteWrapped.Data;
using SqlNado;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class AchievementReadersTests
    {
        private static readonly Guid A = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid B = Guid.Parse("44444444-4444-4444-4444-444444444444");

        [Fact]
        public void SuccessStory_reads_unlocked_items_and_totals()
        {
            var d = SuccessStoryReader.Read(Fixture.Path("SuccessStory"));
            var u = Assert.Single(d.Unlocks);
            Assert.Equal("Rare one", u.Name);
            Assert.Equal("Do the rare thing", u.Description);
            Assert.Equal(3.2, u.GlobalPercent);
            Assert.Equal(new DateTime(2025, 1, 26, 8, 29, 0, DateTimeKind.Utc).ToLocalTime(), u.UnlockLocal);
            Assert.Equal(3, d.TotalByGame[A]);
        }

        [Fact]
        public void SuccessStory_missing_folder_is_empty()
        {
            Assert.Empty(SuccessStoryReader.Read(@"C:\nope").Unlocks);
        }

        private static string MakePaDb()
        {
            var dir = Path.Combine(Path.GetTempPath(), "pw-pa-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "achievement_cache.db");
            using (var db = new SQLiteDatabase(path))
            {
                foreach (var sql in new[]
                {
                    "CREATE TABLE Users (Id INTEGER PRIMARY KEY, IsCurrentUser INTEGER)",
                    "CREATE TABLE Games (Id INTEGER PRIMARY KEY, PlayniteGameId TEXT)",
                    "CREATE TABLE UserGameProgress (Id INTEGER PRIMARY KEY, UserId INTEGER, GameId INTEGER, HasAchievements INTEGER, TotalAchievements INTEGER)",
                    "CREATE TABLE PlatformDefinitions (Id INTEGER PRIMARY KEY, DisplayName TEXT, GlobalPercentUnlocked REAL, UnlockedIconPath TEXT, Description TEXT)",
                    "CREATE TABLE AchievementMetadataLayer (AchievementDefinitionId INTEGER PRIMARY KEY, DisplayName TEXT, GlobalPercentUnlocked REAL, Cleared INTEGER, Description TEXT)",
                    "CREATE TABLE UserAchievements (Id INTEGER PRIMARY KEY, UserGameProgressId INTEGER, AchievementDefinitionId INTEGER, Unlocked INTEGER, UnlockTimeUtc TEXT)",
                    "INSERT INTO Users VALUES (1, 1), (2, 0)",
                    $"INSERT INTO Games VALUES (10, '{B}')",
                    "INSERT INTO UserGameProgress VALUES (100, 1, 10, 1, 40), (200, 2, 10, 1, 40)",
                    @"INSERT INTO PlatformDefinitions VALUES (1000, 'Mine', 1.5, 'icon_cache\x.jpg', 'Base text'), (2000, 'Friend', 9.0, NULL, NULL)",
                    "INSERT INTO AchievementMetadataLayer VALUES (1000, NULL, NULL, 0, 'Override text')",
                    "INSERT INTO UserAchievements VALUES (1, 100, 1000, 1, '2026-08-29T15:04:19.0000000Z'), (2, 200, 2000, 1, '2026-08-29T15:04:19.0000000Z'), (3, 100, 2000, 0, NULL)",
                })
                    db.ExecuteNonQuery(sql);
            }
            return path;
        }

        [Fact]
        public void PlayniteAchievements_reads_only_current_user_unlocks()
        {
            var path = MakePaDb();
            var d = PlayniteAchievementsReader.Read(path);
            var u = Assert.Single(d.Unlocks);
            Assert.Equal(B, u.GameId);
            Assert.Equal("Mine", u.Name);
            Assert.Equal("Override text", u.Description);
            Assert.Equal(1.5, u.GlobalPercent);
            Assert.Equal(Path.Combine(Path.GetDirectoryName(path), @"icon_cache\x.jpg"), u.IconPath);
            Assert.Equal(new DateTime(2026, 8, 29, 15, 4, 19, DateTimeKind.Utc).ToLocalTime(), u.UnlockLocal);
            Assert.Equal(40, d.TotalByGame[B]);
        }

        [Fact]
        public void PlayniteAchievements_missing_or_garbage_db_is_empty()
        {
            Assert.Empty(PlayniteAchievementsReader.Read(@"C:\nope\achievement_cache.db").Unlocks);
            var garbage = Path.Combine(Path.GetTempPath(), "pw-garbage-" + Guid.NewGuid().ToString("N") + ".db");
            File.WriteAllText(garbage, "this is not sqlite");
            Assert.Empty(PlayniteAchievementsReader.Read(garbage).Unlocks);
        }

        private static Unlock U(Guid g, string n) => new Unlock { GameId = g, Name = n, UnlockLocal = DateTime.Now };

        [Fact]
        public void Merge_prefers_PlayniteAchievements_per_game()
        {
            var pa = new AchievementData(new[] { U(A, "pa1"), U(A, "pa2") }, new Dictionary<Guid, int> { [A] = 10 });
            var ss = new AchievementData(new[] { U(A, "ss1"), U(B, "ss2") }, new Dictionary<Guid, int> { [A] = 12, [B] = 3 });
            var m = AchievementSources.Merge(pa, ss);
            Assert.Equal(new[] { "pa1", "pa2", "ss2" }, m.Unlocks.Select(x => x.Name).OrderBy(x => x));
            Assert.Equal(10, m.TotalByGame[A]);
            Assert.Equal(3, m.TotalByGame[B]);
        }
    }
}
