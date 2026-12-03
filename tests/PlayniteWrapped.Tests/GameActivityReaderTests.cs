using System;
using PlayniteWrapped.Data;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class GameActivityReaderTests
    {
        private static readonly Guid Game = Guid.Parse("11111111-1111-1111-1111-111111111111");

        [Fact]
        public void Reads_sessions_and_converts_to_local()
        {
            var s = GameActivityReader.Read(Fixture.Path("GameActivity"));
            Assert.Equal(2, s.Count);
            Assert.All(s, x => Assert.Equal(Game, x.GameId));
            Assert.Contains(s, x => x.StartLocal == new DateTime(2026, 3, 1, 23, 30, 0, DateTimeKind.Utc).ToLocalTime() && x.Seconds == 3600);
            Assert.All(s, x => Assert.Equal(DateTimeKind.Local, x.StartLocal.Kind));
        }

        [Fact]
        public void Corrupted_file_is_skipped_not_thrown()
        {
            Assert.DoesNotContain(GameActivityReader.Read(Fixture.Path("GameActivity")), x => x.GameId == Guid.Parse("22222222-2222-2222-2222-222222222222"));
        }

        [Fact]
        public void Missing_folder_returns_empty()
        {
            Assert.Empty(GameActivityReader.Read(@"C:\nope\nope"));
        }
    }
}
