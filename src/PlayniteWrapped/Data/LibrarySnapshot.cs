using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Playnite.SDK;

namespace PlayniteWrapped.Data
{
    /// <summary>Everything Wrapped reads, loaded once per opening (safe to build off the UI thread).</summary>
    public sealed class LibrarySnapshot
    {
        public LibraryView Library { get; private set; }
        public IReadOnlyList<Session> Sessions { get; private set; }
        public AchievementData Achievements { get; private set; }
        public IReadOnlyList<Screenshot> Screenshots { get; private set; } = new Screenshot[0];
        public bool HasGameActivity => Sessions.Count > 0;
        public bool HasAchievements => Achievements.Unlocks.Count > 0 || Achievements.TotalByGame.Count > 0;

        /// <summary>The same data cut down to some games: their own Wrapped.</summary>
        public LibrarySnapshot ForGames(ICollection<System.Guid> games) => new LibrarySnapshot
        {
            Library = new LibraryView(Library.Where(g => games.Contains(g.Key)).ToDictionary(g => g.Key, g => g.Value)),
            Sessions = Sessions.Where(s => games.Contains(s.GameId)).ToList(),
            Achievements = new AchievementData(Achievements.Unlocks.Where(u => games.Contains(u.GameId)).ToList(),
                Achievements.TotalByGame.Where(t => games.Contains(t.Key)).ToDictionary(t => t.Key, t => t.Value)),
            Screenshots = Screenshots.Where(x => games.Contains(x.GameId)).ToList(),
        };

        public static LibrarySnapshot Load(IPlayniteAPI api)
        {
            var ext = api.Paths.ExtensionsDataPath;
            var paDb = Path.Combine(ext, PlayniteAchievementsReader.PluginDataFolder, PlayniteAchievementsReader.DbFile);
            // The sources are independent: read side by side.
            var pa = Task.Run(() => File.Exists(paDb) ? PlayniteAchievementsReader.Read(paDb) : AchievementData.Empty);
            var ss = Task.Run(() => SuccessStoryReader.Read(Path.Combine(ext, SuccessStoryReader.PluginDataFolder, "SuccessStory")));
            var shots = Task.Run(() => ScreenshotsVisualizerReader.Read(Path.Combine(ext, ScreenshotsVisualizerReader.PluginDataFolder, "ScreenshotsVisualizer")));
            var sessions = Task.Run(() => GameActivityReader.Read(Path.Combine(ext, GameActivityReader.PluginDataFolder, "GameActivity")));
            var library = new LibraryView(api.Database.Games.ToDictionary(g => g.Id, g => GameInfoMapper.From(g, api)));
            return new LibrarySnapshot
            {
                Library = library,
                Sessions = sessions.GetAwaiter().GetResult(), // GetResult, not Result: a reader error keeps its own message
                Achievements = AchievementSources.Merge(pa.GetAwaiter().GetResult(), ss.GetAwaiter().GetResult()),
                Screenshots = shots.GetAwaiter().GetResult(),
            };
        }
    }
}
