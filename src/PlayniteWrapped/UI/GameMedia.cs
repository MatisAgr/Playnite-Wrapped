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
    /// <summary>A picture or a video: the light version for a tile, the full one for the whole screen (often the same).</summary>
    public sealed class Media
    {
        public string Small { get; set; }
        public string Full { get; set; }
    }

    /// <summary>
    /// Pictures and a trailer for a game's sheet. Pictures: Steam's store screenshots (its public store API), else the game's
    /// Playnite background. Trailer: the one ExtraMetadataLoader saved, else Steam's MP4, downloaded first.
    /// Steam's newest trailers only exist as streams (DASH / HLS), which WPF cannot play: an older one of the game is used, if any.
    /// </summary>
    public static class GameMedia
    {
        public const int MaxTiles = 4;
        private const string Trailers = "https://video.akamai.steamstatic.com/store_trailers/";
        private const long MaxTrailer = 200L << 20; // a long one in full quality is around 120 MB
        private static readonly string Downloads = Path.Combine(Path.GetTempPath(), "PlayniteWrapped", "trailers");
        private static readonly Dictionary<string, Task<string>> steam = new Dictionary<string, Task<string>>();
        private static readonly Dictionary<Guid, Task<Media>> trailers = new Dictionary<Guid, Task<Media>>();

        /// <summary>Up to <see cref="MaxTiles"/> pictures; empty when there is none or Steam cannot be reached.</summary>
        public static async Task<List<Media>> Shots(GameInfo g)
        {
            var shots = SteamShots(await Steam(g), g.SteamAppId);
            if (shots.Count == 0 && !string.IsNullOrEmpty(g.BackgroundPath)) shots.Add(new Media { Small = g.BackgroundPath, Full = g.BackgroundPath });
            return shots;
        }

        /// <summary>The game's trailer; null when there is none that can be played.</summary>
        public static Task<Media> Trailer(GameInfo g)
        {
            if (!trailers.TryGetValue(g.Id, out var task) || (task.IsCompleted && task.Result == null)) // none found: maybe offline, or saved since
                trailers[g.Id] = task = FindTrailer(g);
            return task;
        }

        private static async Task<Media> FindTrailer(GameInfo g)
        {
            var saved = Saved(g, "VideoTrailer.mp4");
            if (saved != null) return saved;
            var movies = SteamMovies(await Steam(g), g.SteamAppId);
            // The microtrailer is six silent seconds: only when nothing better exists.
            return await Task.Run(() => movies.Where(Exists).Select(id => new Media { Small = Trailers + id + "/movie480.mp4", Full = Trailers + id + "/movie_max.mp4" }).FirstOrDefault())
                ?? Saved(g, "VideoMicrotrailer.mp4");
        }

        private static Media Saved(GameInfo g, string file)
        {
            try
            {
                var path = Path.Combine(Playnite.SDK.API.Instance.Paths.ConfigurationPath, "ExtraMetadata", "games", g.Id.ToString(), file);
                return File.Exists(path) ? new Media { Small = path, Full = path } : null;
            }
            catch (Exception) { return null; } // no Playnite API (tests)
        }

        private static bool Exists(long movie)
        {
            try
            {
                var ask = WebRequest.CreateHttp(Trailers + movie + "/movie480.mp4");
                ask.Method = "HEAD";
                ask.Timeout = 5000;
                ask.AllowAutoRedirect = false;
                using (var answer = (HttpWebResponse)ask.GetResponse()) return answer.StatusCode == HttpStatusCode.OK;
            }
            catch (WebException) { return false; }
        }

        /// <summary>
        /// A file the player can open: WPF's player crashes on https addresses, so a video from the web is downloaded first.
        /// Null when that fails or is given up.
        /// </summary>
        public static Task<string> Local(string source, Func<bool> cancelled) =>
            source.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? Task.Run(() => Download(source, cancelled)) : Task.FromResult(source);

        private static string Download(string url, Func<bool> cancelled)
        {
            var path = Path.Combine(Downloads, string.Concat(new Uri(url).AbsolutePath.Trim('/').Split('/').Skip(1)));
            if (File.Exists(path)) return path;
            var part = path + "." + Guid.NewGuid(); // the same trailer may still be downloading for a sheet just closed
            try
            {
                Directory.CreateDirectory(Downloads);
                var ask = WebRequest.CreateHttp(url);
                ask.Timeout = ask.ReadWriteTimeout = 10000;
                ask.AllowAutoRedirect = false; // never sent on to an http address
                bool whole;
                using (var answer = (HttpWebResponse)ask.GetResponse())
                using (var from = answer.GetResponseStream())
                using (var to = File.Create(part))
                {
                    whole = answer.StatusCode == HttpStatusCode.OK && Copy(from, to, MaxTrailer, cancelled);
                    if (!whole) ask.Abort(); // otherwise closing the answer reads the rest of it
                }
                if (whole && !File.Exists(path)) File.Move(part, path);
                return whole ? path : null;
            }
            catch (Exception e) // offline, refused, disk full: no trailer
            {
                Playnite.SDK.LogManager.GetLogger().Warn(e, "Wrapped: trailer not downloaded");
                return null;
            }
            finally { Delete(part); }
        }

        /// <summary>False when it is longer than <paramref name="max"/> bytes or given up.</summary>
        public static bool Copy(Stream from, Stream to, long max, Func<bool> cancelled)
        {
            var buffer = new byte[81920];
            int read;
            while ((read = from.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (cancelled() || (max -= read) < 0) return false;
                to.Write(buffer, 0, read);
            }
            return true;
        }

        /// <summary>Deletes the downloaded trailers; one still open goes the next time.</summary>
        public static void ClearDownloads()
        {
            if (Directory.Exists(Downloads)) foreach (var f in Directory.GetFiles(Downloads)) Delete(f);
        }

        private static void Delete(string file)
        {
            try { File.Delete(file); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>Steam's answer for the game, asked once while Playnite runs; "" for a game Steam does not know, or offline.</summary>
        private static Task<string> Steam(GameInfo g)
        {
            if (string.IsNullOrEmpty(g.SteamAppId)) return Task.FromResult("");
            if (!steam.TryGetValue(g.SteamAppId, out var task) || (task.IsCompleted && task.Result == ""))
                steam[g.SteamAppId] = task = Task.Run(() => Fetch(g.SteamAppId));
            return task;
        }

        private static string Fetch(string appId)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                using (var web = new WebClient { Encoding = Encoding.UTF8 })
                    return web.DownloadString("https://store.steampowered.com/api/appdetails?filters=screenshots,movies&appids=" + appId);
            }
            catch (Exception) { return ""; } // offline or refused: the sheet just shows no pictures
        }

        /// <summary>The first screenshots in Steam's appdetails answer.</summary>
        public static List<Media> SteamShots(string json, string appId) =>
            Items(json, appId, "screenshots").Select(s => new Media { Small = (string)s["path_thumbnail"], Full = (string)s["path_full"] ?? (string)s["path_thumbnail"] })
                .Where(m => !string.IsNullOrEmpty(m.Small)).Take(MaxTiles).ToList();

        /// <summary>The ids of the game's trailers, in the store's order.</summary>
        public static List<long> SteamMovies(string json, string appId) =>
            Items(json, appId, "movies").Select(m => (long?)m["id"] ?? 0).Where(id => id > 0).Take(8).ToList();

        private static IEnumerable<JToken> Items(string json, string appId, string kind)
        {
            try { return JObject.Parse(json)[appId]?["data"]?[kind] as JArray ?? new JArray(); }
            catch (Exception) { return new JArray(); } // not the answer expected (Steam sends an empty array for "data" when it has nothing)
        }
    }
}
