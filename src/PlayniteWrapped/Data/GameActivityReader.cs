using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Playnite.SDK;

namespace PlayniteWrapped.Data
{
    /// <summary>Reads GameActivity's per-game session files (read-only).</summary>
    public static class GameActivityReader
    {
        public const string PluginDataFolder = "afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4";
        private static readonly ILogger logger = LogManager.GetLogger();
        private static readonly JsonSerializerSettings settings = new JsonSerializerSettings { DateTimeZoneHandling = DateTimeZoneHandling.Utc };

        private sealed class FileDto { public List<ItemDto> Items { get; set; } }
        private sealed class ItemDto { public DateTime DateSession { get; set; } public int ElapsedSeconds { get; set; } }

        public static IReadOnlyList<Session> Read(string gameActivityDir)
        {
            var sessions = new List<Session>();
            if (!Directory.Exists(gameActivityDir)) return sessions;

            foreach (var file in Directory.EnumerateFiles(gameActivityDir, "*.json"))
            {
                if (!Guid.TryParse(Path.GetFileNameWithoutExtension(file), out var gameId)) continue;
                try
                {
                    var dto = JsonConvert.DeserializeObject<FileDto>(File.ReadAllText(file), settings);
                    if (dto?.Items == null) continue;
                    foreach (var item in dto.Items)
                        sessions.Add(new Session { GameId = gameId, StartLocal = item.DateSession.ToLocalTime(), Seconds = item.ElapsedSeconds });
                }
                catch (Exception e)
                {
                    logger?.Warn(e, $"Wrapped: skipped unreadable GameActivity file {file}");
                }
            }
            return sessions;
        }
    }
}
