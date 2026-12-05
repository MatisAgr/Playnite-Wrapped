using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
            if (!Directory.Exists(gameActivityDir)) return new List<Session>();
            // One file per game, often hundreds: parsed in parallel, kept in file order.
            return Directory.GetFiles(gameActivityDir, "*.json").AsParallel().AsOrdered().SelectMany(ReadFile).ToList();
        }

        private static IEnumerable<Session> ReadFile(string file)
        {
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(file), out var gameId)) return Enumerable.Empty<Session>();
            try
            {
                var dto = JsonConvert.DeserializeObject<FileDto>(File.ReadAllText(file), settings);
                if (dto?.Items == null) return Enumerable.Empty<Session>();
                return dto.Items.Select(item => new Session { GameId = gameId, StartLocal = item.DateSession.ToLocalTime(), Seconds = item.ElapsedSeconds }).ToList();
            }
            catch (Exception e)
            {
                logger?.Warn(e, $"Wrapped: skipped unreadable GameActivity file {file}");
                return Enumerable.Empty<Session>();
            }
        }
    }
}
