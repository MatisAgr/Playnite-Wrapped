using System.Collections.Generic;
using System.IO;
using System.Linq;
using Playnite.SDK;

namespace PlayniteWrapped.Data
{
    /// <summary>Everything Wrapped reads, loaded once per opening (safe to build off the UI thread).</summary>
    public sealed class LibrarySnapshot
    {
        public LibraryView Library { get; private set; }
        public IReadOnlyList<Session> Sessions { get; private set; }
        public AchievementData Achievements { get; private set; }
        public bool HasGameActivity => Sessions.Count > 0;
        public bool HasAchievements => Achievements.Unlocks.Count > 0 || Achievements.TotalByGame.Count > 0;

        public static LibrarySnapshot Load(IPlayniteAPI api)
        {
            var ext = api.Paths.ExtensionsDataPath;
            var paDb = Path.Combine(ext, PlayniteAchievementsReader.PluginDataFolder, PlayniteAchievementsReader.DbFile);
            var pa = File.Exists(paDb) ? PlayniteAchievementsReader.Read(paDb) : AchievementData.Empty;
            var ss = SuccessStoryReader.Read(Path.Combine(ext, SuccessStoryReader.PluginDataFolder, "SuccessStory"));
            return new LibrarySnapshot
            {
                Library = new LibraryView(api.Database.Games.ToDictionary(g => g.Id, g => GameInfoMapper.From(g, api))),
                Sessions = GameActivityReader.Read(Path.Combine(ext, GameActivityReader.PluginDataFolder, "GameActivity")),
                Achievements = AchievementSources.Merge(pa, ss),
            };
        }
    }
}
