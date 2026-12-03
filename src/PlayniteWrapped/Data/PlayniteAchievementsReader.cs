using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Playnite.SDK;
using SqlNado;

namespace PlayniteWrapped.Data
{
    /// <summary>Reads PlayniteAchievements' SQLite cache, read-only (it may be open by that plugin).</summary>
    public static class PlayniteAchievementsReader
    {
        public const string PluginDataFolder = "e6aad2c9-6e06-4d8d-ac55-ac3b252b5f7b";
        public const string DbFile = "achievement_cache.db";
        private static readonly ILogger logger = LogManager.GetLogger();

        private const string UnlocksSql = @"
SELECT g.PlayniteGameId, COALESCE(m.DisplayName, d.DisplayName), ua.UnlockTimeUtc,
       COALESCE(m.GlobalPercentUnlocked, d.GlobalPercentUnlocked), d.UnlockedIconPath,
       COALESCE(m.Description, d.Description)
FROM UserAchievements ua
JOIN UserGameProgress p ON p.Id = ua.UserGameProgressId
JOIN Users u ON u.Id = p.UserId AND u.IsCurrentUser = 1
JOIN Games g ON g.Id = p.GameId
JOIN PlatformDefinitions d ON d.Id = ua.AchievementDefinitionId
LEFT JOIN AchievementMetadataLayer m ON m.AchievementDefinitionId = d.Id AND m.Cleared = 0
WHERE ua.Unlocked = 1 AND ua.UnlockTimeUtc IS NOT NULL AND g.PlayniteGameId IS NOT NULL";

        private const string TotalsSql = @"
SELECT g.PlayniteGameId, p.TotalAchievements FROM UserGameProgress p
JOIN Users u ON u.Id = p.UserId AND u.IsCurrentUser = 1
JOIN Games g ON g.Id = p.GameId
WHERE p.HasAchievements = 1 AND g.PlayniteGameId IS NOT NULL";

        public static AchievementData Read(string dbPath)
        {
            if (!File.Exists(dbPath)) return AchievementData.Empty;
            var baseDir = Path.GetDirectoryName(dbPath);
            try
            {
                using (var db = new SQLiteDatabase(dbPath, SQLiteOpenOptions.SQLITE_OPEN_READONLY))
                {
                    var totals = new Dictionary<Guid, int>();
                    foreach (var row in db.LoadRows(TotalsSql))
                        if (Guid.TryParse(row.Values[0] as string, out var id))
                            totals[id] = Convert.ToInt32(row.Values[1] ?? 0);

                    var unlocks = new List<Unlock>();
                    foreach (var row in db.LoadRows(UnlocksSql))
                    {
                        if (!Guid.TryParse(row.Values[0] as string, out var id)) continue;
                        if (!DateTime.TryParse(row.Values[2] as string, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var utc)) continue;
                        var icon = row.Values[4] as string;
                        unlocks.Add(new Unlock
                        {
                            GameId = id,
                            Name = row.Values[1] as string,
                            UnlockLocal = utc.ToLocalTime(),
                            Description = row.Values[5] as string,
                            GlobalPercent = row.Values[3] == null ? (double?)null : Convert.ToDouble(row.Values[3]),
                            IconPath = string.IsNullOrEmpty(icon) || Path.IsPathRooted(icon) || icon.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                                ? icon : Path.Combine(baseDir, icon)
                        });
                    }
                    return new AchievementData(unlocks, totals);
                }
            }
            catch (Exception e)
            {
                logger?.Warn(e, "Wrapped: could not read PlayniteAchievements database");
                return AchievementData.Empty;
            }
        }
    }
}
