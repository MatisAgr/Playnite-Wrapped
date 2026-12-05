using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Playnite.SDK;

namespace PlayniteWrapped.Data
{
    /// <summary>Reads SuccessStory's per-game achievement files (read-only).</summary>
    public static class SuccessStoryReader
    {
        public const string PluginDataFolder = "cebe6d32-8c46-4459-b993-5a5189d60788";
        private static readonly ILogger logger = LogManager.GetLogger();
        private static readonly JsonSerializerSettings settings = new JsonSerializerSettings { DateTimeZoneHandling = DateTimeZoneHandling.Utc };

        private sealed class FileDto { public List<ItemDto> Items { get; set; } }
        private sealed class ItemDto
        {
            public string Name { get; set; }
            public string Description { get; set; }
            public string UrlUnlocked { get; set; }
            public double? Percent { get; set; }
            public DateTime? DateUnlocked { get; set; }
        }

        public static AchievementData Read(string successStoryDir)
        {
            var unlocks = new List<Unlock>();
            var totals = new Dictionary<Guid, int>();
            if (!Directory.Exists(successStoryDir)) return AchievementData.Empty;

            // Files are parsed in parallel, then merged in file order.
            var parsed = Directory.GetFiles(successStoryDir, "*.json").AsParallel().AsOrdered().Select(file =>
            {
                if (!Guid.TryParse(Path.GetFileNameWithoutExtension(file), out var gameId)) return null;
                try
                {
                    var dto = JsonConvert.DeserializeObject<FileDto>(File.ReadAllText(file), settings);
                    return dto?.Items == null || dto.Items.Count == 0 ? null : new { gameId, dto.Items };
                }
                catch (Exception e)
                {
                    logger?.Warn(e, $"Wrapped: skipped unreadable SuccessStory file {file}");
                    return null;
                }
            }).Where(x => x != null).ToList();
            foreach (var f in parsed)
            {
                totals[f.gameId] = f.Items.Count;
                foreach (var item in f.Items)
                {
                    // SuccessStory writes 0001-01-01 for locked achievements.
                    if (item.DateUnlocked is DateTime d && d.Year > 1)
                        unlocks.Add(new Unlock { GameId = f.gameId, Name = item.Name, UnlockLocal = d.ToLocalTime(), GlobalPercent = item.Percent, IconPath = item.UrlUnlocked, Description = item.Description });
                }
            }
            return new AchievementData(unlocks, totals);
        }
    }
}
