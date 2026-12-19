using System;
using System.IO;
using System.Linq;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class ScreenshotsTests
    {
        private static readonly Guid A = Guid.Parse("11111111-1111-1111-1111-111111111111");

        private static string Folder(params string[] files)
        {
            var dir = Path.Combine(Path.GetTempPath(), "pw-ssv-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(dir);
            for (var i = 0; i < files.Length; i += 2) File.WriteAllText(Path.Combine(dir, files[i]), files[i + 1]);
            return dir;
        }

        [Fact]
        public void ScreenshotsVisualizer_reads_pictures_with_their_local_date()
        {
            var dir = Folder(A + ".json",
                "{\"Id\":\"" + A + "\",\"Items\":[" +
                "{\"FileName\":\"C:\\\\shots\\\\a.png\",\"Modifed\":\"2026-03-02T20:00:00Z\"}," +
                "{\"FileName\":\"C:\\\\shots\\\\clip.mp4\",\"Modifed\":\"2026-03-02T21:00:00Z\"}," +
                "{\"FileName\":\"C:\\\\shots\\\\b.JPG\",\"Modifed\":\"2026-03-03T10:00:00\"}]}",
                "not-a-game.json", "{}",
                "22222222-2222-2222-2222-222222222222.json", "{ broken");
            var shots = ScreenshotsVisualizerReader.Read(dir);
            Assert.Equal(new[] { @"C:\shots\a.png", @"C:\shots\b.JPG" }, shots.Select(s => s.Path));
            Assert.All(shots, s => Assert.Equal(A, s.GameId));
            Assert.Equal(new DateTime(2026, 3, 2, 20, 0, 0, DateTimeKind.Utc).ToLocalTime(), shots[0].TakenLocal);
            Assert.Equal(new DateTime(2026, 3, 3, 10, 0, 0), shots[1].TakenLocal);
        }

        [Theory]
        [InlineData(@"c:\program files (x86)\steam\userdata\299712897\760\remote\1601570\screenshots\20251002205444_1.jpg", "Steam")]
        [InlineData(@"C:\Users\me\Videos\Captures\Halo Infinite 2026-03-02 20-00-00.png", "Xbox Game Bar")]
        [InlineData(@"C:\Users\me\Videos\NVIDIA\Cyberpunk 2077\shot.png", "NVIDIA")]
        [InlineData(@"C:\Users\me\Pictures\GOG Galaxy\Screenshots\a.png", "GOG Galaxy")]
        [InlineData(@"C:\Users\me\Pictures\Ubisoft Connect\a.png", "Ubisoft Connect")]
        [InlineData(@"D:\RetroArch\screenshots\a.png", "RetroArch")]
        [InlineData(@"D:\Pictures\random\a.png", null)]
        public void A_screenshot_source_comes_from_its_folder(string path, string source)
        {
            Assert.Equal(source, ScreenshotsVisualizerReader.SourceOf(path));
        }

        [Fact]
        public void ScreenshotsVisualizer_missing_folder_is_empty()
        {
            Assert.Empty(ScreenshotsVisualizerReader.Read(@"C:\nope"));
        }

        [Fact]
        public void The_report_keeps_the_period_screenshots_of_visible_games_oldest_first()
        {
            var a = B.Game("A"); var hidden = B.Game("H", hidden: true);
            var lib = B.Lib(a, hidden);
            Screenshot Shot(GameInfo g, string at) => new Screenshot { GameId = g.Id, Path = at, TakenLocal = DateTime.Parse(at, System.Globalization.CultureInfo.InvariantCulture) };
            var shots = new[] { Shot(a, "2026-03-20 10:00"), Shot(a, "2026-02-27 10:00"), Shot(hidden, "2026-03-05 10:00"), Shot(a, "2026-03-02 10:00"),
                new Screenshot { GameId = Guid.NewGuid(), Path = "gone", TakenLocal = DateTime.Parse("2026-03-04 10:00", System.Globalization.CultureInfo.InvariantCulture) } };
            var r = WrappedCalculator.Calculate(B.Month(2026, 3), new[] { B.S(a, "2026-03-02 20:00", 60) }, AchievementData.Empty, lib, B.Opts, shots);
            Assert.Equal(new[] { "2026-03-02 10:00", "2026-03-20 10:00" }, r.Screenshots.Select(s => s.Path));
        }
    }
}
