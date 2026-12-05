using PlayniteWrapped.UI;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class GameMediaTests
    {
        [Fact]
        public void SteamShots_TakesTheFirstThumbnails()
        {
            var json = "{\"10\":{\"success\":true,\"data\":{\"screenshots\":["
                + "{\"id\":0,\"path_thumbnail\":\"https://x/a.600x338.jpg\",\"path_full\":\"https://x/a.jpg\"},"
                + "{\"id\":1,\"path_thumbnail\":\"https://x/b.600x338.jpg\"},{\"id\":2,\"path_thumbnail\":\"https://x/c.jpg\"},"
                + "{\"id\":3,\"path_thumbnail\":\"https://x/d.jpg\"},{\"id\":4,\"path_thumbnail\":\"https://x/e.jpg\"}]}}}";
            var shots = GameMedia.SteamShots(json, "10");
            Assert.Equal(GameMedia.MaxShots, shots.Count);
            Assert.Equal("https://x/a.600x338.jpg", shots[0]);
        }

        [Theory]
        [InlineData("{\"10\":{\"success\":false}}")]
        [InlineData("{\"10\":{\"success\":true,\"data\":{}}}")]
        [InlineData("not json")]
        [InlineData("")]
        public void SteamShots_NoneWhenSteamHasNothing(string json)
        {
            Assert.Empty(GameMedia.SteamShots(json, "10"));
        }
    }
}

namespace PlayniteWrapped.Tests
{
    public class TemporaryMusicTests
    {
        [Fact]
        public void Expired_OnlyDownloadsOlderThanThreeDays()
        {
            var now = new System.DateTime(2026, 12, 5, 12, 0, 0, System.DateTimeKind.Utc);
            var downloads = new System.Collections.Generic.Dictionary<string, System.DateTime>
            {
                ["old"] = now.AddDays(-3).AddMinutes(-1),
                ["fresh"] = now.AddDays(-2),
            };
            Assert.Equal(new[] { "old" }, PlayniteWrapped.UI.Audio.Expired(downloads, now));
        }
    }
}

namespace PlayniteWrapped.Tests
{
    public class VolumeTests
    {
        [Theory]
        [InlineData(1)]
        [InlineData(7)]
        public void Level_LowPercentsStayAudible(int percent)
        {
            // The player keeps whole hundredths: under 0.005 it rounds to silence.
            Assert.True(PlayniteWrapped.UI.Audio.Level(percent) >= 0.01);
        }

        [Fact]
        public void Level_ZeroIsSilentAndFullIsFull()
        {
            Assert.Equal(0, PlayniteWrapped.UI.Audio.Level(0));
            Assert.Equal(1, PlayniteWrapped.UI.Audio.Level(100));
        }
    }
}
