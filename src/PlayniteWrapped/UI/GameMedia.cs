using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// Pictures and a trailer for a game's sheet: Steam's store screenshots for a Steam game (its public store API),
    /// else the game's Playnite background; the trailer ExtraMetadataLoader saved, when there is one.
    /// Steam's own trailers are streams (DASH / HLS) that WPF cannot play.
    /// </summary>
    public static class GameMedia
    {
        public const int MaxShots = 4;
        private static readonly Dictionary<string, Task<List<string>>> steam = new Dictionary<string, Task<List<string>>>();

        /// <summary>Up to <see cref="MaxShots"/> pictures; empty when there is none or Steam cannot be reached.</summary>
        public static Task<List<string>> Shots(GameInfo g)
        {
            var local = string.IsNullOrEmpty(g.BackgroundPath) ? new List<string>() : new List<string> { g.BackgroundPath };
            if (string.IsNullOrEmpty(g.SteamAppId)) return Task.FromResult(local);
            if (!steam.TryGetValue(g.SteamAppId, out var task))
                steam[g.SteamAppId] = task = Task.Run(() => Fetch(g.SteamAppId)); // once per game while Playnite runs
            return task.ContinueWith(t => t.Result.Count > 0 ? t.Result : local, TaskScheduler.Default);
        }

        private static List<string> Fetch(string appId)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                using (var web = new WebClient { Encoding = Encoding.UTF8 })
                    return SteamShots(web.DownloadString("https://store.steampowered.com/api/appdetails?filters=screenshots&appids=" + appId), appId);
            }
            catch (Exception) { return new List<string>(); } // offline or refused: the sheet just shows no pictures
        }

        /// <summary>The screenshot thumbnails in Steam's appdetails answer.</summary>
        public static List<string> SteamShots(string json, string appId)
        {
            try
            {
                var shots = JObject.Parse(json)[appId]?["data"]?["screenshots"] as JArray;
                return shots?.Select(s => (string)s["path_thumbnail"]).Where(u => !string.IsNullOrEmpty(u)).Take(MaxShots).ToList() ?? new List<string>();
            }
            catch (Exception) { return new List<string>(); }
        }

        /// <summary>The short trailer ExtraMetadataLoader saved, else its full one; null when there is none.</summary>
        public static string Video(GameInfo g)
        {
            try
            {
                var dir = Path.Combine(Playnite.SDK.API.Instance.Paths.ConfigurationPath, "ExtraMetadata", "games", g.Id.ToString());
                return new[] { "VideoMicrotrailer.mp4", "VideoTrailer.mp4" }.Select(f => Path.Combine(dir, f)).FirstOrDefault(File.Exists);
            }
            catch (Exception) { return null; } // no Playnite API (tests)
        }
    }
}
