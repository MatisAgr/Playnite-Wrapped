using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Playnite.SDK;

namespace PlayniteWrapped.Data
{
    /// <summary>Reads ScreenshotsVisualizer's per-game lists of screenshots (read-only).</summary>
    public static class ScreenshotsVisualizerReader
    {
        public const string PluginDataFolder = "c6c8276f-91bf-48e5-a1d1-4bee0b493488";
        private static readonly ILogger logger = LogManager.GetLogger();
        // shortcut: formats WPF decodes out of the box; videos, WebP and AVIF are left out until someone asks for them.
        private static readonly string[] Pictures = { ".png", ".jpg", ".jpeg", ".bmp" };

        private sealed class FileDto { public List<ItemDto> Items { get; set; } }
        private sealed class ItemDto
        {
            public string FileName { get; set; }
            public DateTime Modifed { get; set; } // sic: the plugin's own spelling
        }

        public static List<Screenshot> Read(string dir)
        {
            if (!Directory.Exists(dir)) return new List<Screenshot>();
            return Directory.GetFiles(dir, "*.json").AsParallel().AsOrdered().SelectMany(file =>
            {
                if (!Guid.TryParse(Path.GetFileNameWithoutExtension(file), out var gameId)) return Enumerable.Empty<Screenshot>();
                try
                {
                    var dto = JsonConvert.DeserializeObject<FileDto>(File.ReadAllText(file));
                    return (dto?.Items ?? new List<ItemDto>())
                        .Where(i => !string.IsNullOrEmpty(i.FileName) && Pictures.Contains(Path.GetExtension(i.FileName).ToLowerInvariant()))
                        .Select(i => new Screenshot { GameId = gameId, Path = i.FileName, TakenLocal = i.Modifed.Kind == DateTimeKind.Utc ? i.Modifed.ToLocalTime() : i.Modifed })
                        .ToList();
                }
                catch (Exception e)
                {
                    logger?.Warn(e, $"Wrapped: skipped unreadable ScreenshotsVisualizer file {file}");
                    return Enumerable.Empty<Screenshot>();
                }
            }).ToList();
        }
    }
}
