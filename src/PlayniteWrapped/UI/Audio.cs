using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// Sound effects and music for the Wrapped window. Music is the game's own track from UniPlaySong
    /// when it has one, else the generated loop (never UniPlaySong's default music); it follows the game
    /// on screen with cross-fades. UniPlaySong's own player is paused meanwhile so the two do not overlap.
    /// </summary>
    public static class Audio
    {
        private const double FadeSeconds = 0.9, DuckLevel = 0.3;
        private static readonly string[] Playable = { ".mp3", ".wav", ".wma", ".m4a", ".flac" }; // WPF's player cannot read OGG

        private static WrappedSettings settings;
        private static readonly List<MediaPlayer> effects = new List<MediaPlayer>();
        private static readonly List<Track> tracks = new List<Track>();
        private static readonly List<DispatcherTimer> pending = new List<DispatcherTimer>();
        private static DispatcherTimer fader;
        private static Track music;
        private static bool ducked, held;
        private static DateTime lastTick;

        private sealed class Track { public MediaPlayer Player; public string Path; public string Game; public bool Dying; }

        public const string UniPlaySongAddon = "UniPlaySong.a1b2c3d4-e5f6-7890-abcd-ef1234567890";
        private static readonly Guid UniPlaySongId = new Guid("a1b2c3d4-e5f6-7890-abcd-ef1234567890");
        private static string fallback;
        private static bool holdingUniPlaySong;

        public static void Start(WrappedSettings s)
        {
            settings = s;
            fallback = !s.Music ? null : File("Music", () => Synth.Wav(Synth.MusicLoop(), Synth.MusicRate));
            if (s.Music) HoldUniPlaySong(true);
            fader = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            fader.Tick += (_, __) => Fade();
            fader.Start();
        }

        public static void Stop()
        {
            CancelPending();
            foreach (var p in effects) p.Close();
            effects.Clear();
            foreach (var t in tracks) t.Player.Close();
            tracks.Clear();
            music = null;
            held = false;
            fader?.Stop();
            fader = null;
            settings?.Plugin?.SavePluginSettings(settings); // keeps the last game music for the next Wrapped
            settings = null;
            if (holdingUniPlaySong) HoldUniPlaySong(false);
        }

        /// <summary>Set while a video is rendered off screen: its slides must not make noise.</summary>
        public static bool Silent;

        /// <summary>Set while a video is rendered: takes the effects the slides play (kind, delay in ms) for its soundtrack.</summary>
        public static Action<Sfx, double> Recording;

        /// <summary>A video's effect and music volumes, from the settings; 0 when off. The mute buttons only silence the live story.</summary>
        public static double EffectsGain => settings == null || !settings.SoundEffects ? 0 : Level(settings.EffectsVolume);
        public static double MusicGain => settings == null || !settings.Music ? 0 : Level(settings.MusicVolume);

        public static void Play(Sfx kind, double delayMs = 0)
        {
            if (Recording != null) { if (EffectsGain > 0) Recording(kind, delayMs); return; }
            if (Silent || settings == null || !settings.SoundEffects || settings.EffectsMuted) return;
            if (kind == Sfx.Tick)
            {
                if ((DateTime.UtcNow - lastTick).TotalMilliseconds < 80) return; // a count-up ticks, it does not buzz
                lastTick = DateTime.UtcNow;
            }
            if (delayMs <= 0) { PlayNow(kind); return; }
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delayMs) };
            timer.Tick += (_, __) => { timer.Stop(); pending.Remove(timer); PlayNow(kind); };
            pending.Add(timer);
            timer.Start();
        }

        /// <summary>Drops sounds scheduled by the slide being left.</summary>
        public static void CancelPending()
        {
            foreach (var t in pending) t.Stop();
            pending.Clear();
        }

        private static void PlayNow(Sfx kind)
        {
            if (settings == null) return;
            var p = new MediaPlayer { Volume = Level(settings.EffectsVolume) };
            p.MediaEnded += (_, __) => { p.Close(); effects.Remove(p); };
            p.MediaFailed += (_, __) => effects.Remove(p);
            effects.Add(p);
            p.Open(new Uri(File(kind.ToString(), () => Synth.Wav(Synth.Effect(kind), Synth.EffectRate))));
            p.Play();
        }

        /// <summary>
        /// Plays the game's own music. A game without one keeps the last game music played (even from a previous
        /// Wrapped): the default music only plays before any game music, or when asked for with null (podium, hidden covers).
        /// </summary>
        public static void Follow(GameInfo game)
        {
            if (settings == null || !settings.Music) return;
            var path = GameTrack(game);
            var name = game?.Name;
            if (path == null && game != null && LastGameMusic() != null) { path = settings.LastMusic; name = settings.LastMusicGame; }
            Play(path ?? fallback, path == null ? null : name);
        }

        public static bool HasTrack(GameInfo game) => GameTrack(game) != null;

        /// <summary>The last game music played, from this Wrapped or a previous one, when it still exists.</summary>
        public static string LastTrack => settings == null ? null : LastGameMusic();

        /// <summary>
        /// The music the story plays on a slide, chosen as on screen (Show, Follow, Keep), for a video's soundtrack.
        /// <paramref name="current"/>: the music playing so far; <paramref name="lastGame"/>: the last game music, kept up to date.
        /// </summary>
        public static string VideoTrack(ISlide slide, string current, ref string lastGame)
        {
            var generated = File("Music", () => Synth.Wav(Synth.MusicLoop(), Synth.MusicRate));
            if (slide.Music == null) return current ?? lastGame ?? generated;
            var game = new[] { slide.Music }.Concat(slide.Shown).FirstOrDefault(HasTrack) ?? slide.Music;
            var path = GameTrack(game) ?? lastGame;
            if (path != null) lastGame = path;
            return path ?? generated;
        }

        private static string LastGameMusic() =>
            settings.GameMusic && !string.IsNullOrEmpty(settings.LastMusic) && System.IO.File.Exists(settings.LastMusic) ? settings.LastMusic : null;

        private static void Play(string path, string game)
        {
            if (music != null && music.Path == path) return;
            if (game != null) { settings.LastMusic = path; settings.LastMusicGame = game; } // saved with the settings when the story closes
            if (music != null) music.Dying = true;
            var p = new MediaPlayer { Volume = 0 };
            var track = new Track { Player = p, Path = path, Game = game };
            p.MediaEnded += (_, __) => { p.Position = TimeSpan.Zero; if (!held) p.Play(); };
            p.Open(new Uri(path));
            if (!held) p.Play();
            tracks.Add(track);
            music = track;
        }

        /// <summary>Keeps the music playing; starts the last game music, else the default one, when none plays yet.</summary>
        public static void Keep()
        {
            if (music != null || settings == null || !settings.Music) return;
            var last = LastGameMusic();
            Play(last ?? fallback, last == null ? null : settings.LastMusicGame);
        }

        /// <summary>What plays, for the music button's tooltip: the game and its track's file name; null for the generated music.</summary>
        public static string PlayingGame => music?.Game;
        public static string PlayingTrack => music?.Game == null ? null : Path.GetFileNameWithoutExtension(music.Path);

        /// <summary>A slider's percent as the player's volume, squared: the ear hears loudness logarithmically, so a straight percent barely changes anything until near zero.</summary>
        public static double Level(int percent) => percent <= 0 ? 0 : Audible(Math.Pow(Math.Min(100, percent) / 100.0, 2));

        /// <summary>The player keeps whole hundredths of volume: anything under 0.005 rounds to silence, so a sound that should play gets at least 0.01.</summary>
        private static double Audible(double volume) => volume <= 0 ? 0 : Math.Max(0.01, volume);

        /// <summary>Lowers the music while the story is paused.</summary>
        public static void Duck(bool on) => ducked = on;

        /// <summary>Stops the music where it is while a trailer plays with its sound, then goes on from there.</summary>
        public static void Hold(bool on)
        {
            if (held == on) return;
            held = on;
            foreach (var t in tracks) if (on) t.Player.Pause(); else t.Player.Play();
        }

        /// <summary>A trailer's volume: the music's, which it replaces; half way up when the music is off.</summary>
        public static double TrailerVolume => Level(settings != null && settings.Music && settings.MusicVolume > 0 ? settings.MusicVolume : 50);

        private static void Fade()
        {
            if (settings == null) return;
            // Muted music keeps playing silently, so unmuting picks it up where it is.
            var target = settings.MusicMuted ? 0 : Audible(Level(settings.MusicVolume) * (ducked ? DuckLevel : 1));
            var step = 0.04 / FadeSeconds;
            foreach (var t in tracks.ToList())
            {
                var goal = t.Dying ? 0 : target;
                var v = t.Player.Volume;
                t.Player.Volume = v < goal ? Math.Min(goal, v + step) : Math.Max(goal, v - step);
                if (t.Dying && t.Player.Volume <= 0) { t.Player.Close(); tracks.Remove(t); }
            }
        }

        private static string GameTrack(GameInfo game)
        {
            if (game == null || settings?.GameMusic == false) return null;
            try
            {
                var dir = Path.Combine(Playnite.SDK.API.Instance.Paths.ConfigurationPath, "ExtraMetadata", "UniPlaySong", "Games", game.Id.ToString());
                if (!Directory.Exists(dir)) return null;
                return Directory.EnumerateFiles(dir).Where(f => Playable.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f).FirstOrDefault();
            }
            catch (Exception) { return null; } // no Playnite API or unreadable folder: fall back to the generated music
        }

        private static Playnite.SDK.Plugins.Plugin UniPlaySong()
        {
            try { return Playnite.SDK.API.Instance.Addons.Plugins.FirstOrDefault(p => p.Id == UniPlaySongId); }
            catch (Exception) { return null; } // no Playnite API (tests)
        }

        /// <summary>
        /// Pauses UniPlaySong's player through its own pause stack, then releases it. Its API is internal:
        /// reflection, best effort, and a missing member just leaves both musics playing.
        /// </summary>
        private static void HoldUniPlaySong(bool hold)
        {
            try
            {
                var plugin = UniPlaySong();
                var service = plugin?.GetType().GetField("_playbackService", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(plugin);
                var method = service?.GetType().GetMethod(hold ? "AddPauseSource" : "RemovePauseSource");
                if (method == null) return;
                method.Invoke(service, new[] { Enum.Parse(method.GetParameters()[0].ParameterType, "ThemeOverlay") });
                holdingUniPlaySong = hold;
            }
            catch (Exception ex) { Playnite.SDK.LogManager.GetLogger().Warn(ex, "Wrapped: could not pause UniPlaySong"); }
        }

        private static readonly HashSet<Guid> requested = new HashSet<Guid>(); // once per game while Playnite runs: a failed search is not retried every opening

        /// <summary>
        /// Hands the games without music to UniPlaySong's own background download (the one it runs on library updates).
        /// A slide shown after a download ends plays the new track. Best effort through reflection, like the pause.
        /// </summary>
        public static void DownloadMissing(IEnumerable<Guid> ids)
        {
            if (settings?.GameMusic == false) return;
            try
            {
                var plugin = UniPlaySong();
                if (plugin == null) return;
                var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var files = plugin.GetType().GetField("_fileService", flags)?.GetValue(plugin);
                var service = plugin.GetType().GetField("_autoDownload", flags)?.GetValue(plugin);
                var hasMusic = files?.GetType().GetMethod("HasMusic");
                var download = service?.GetType().GetMethod("AutoDownloadMusicForGamesAsync");
                if (hasMusic == null || download == null) return;
                var games = ids.Where(requested.Add).Select(id => Playnite.SDK.API.Instance.Database.Games.Get(id))
                    .Where(g => g != null && !(bool)hasMusic.Invoke(files, new object[] { g })).ToList();
                if (games.Count == 0) return;
                if (settings != null)
                {
                    // Remembered so the temporary-music setting deletes only what Wrapped asked for.
                    foreach (var g in games) settings.MusicDownloads[g.Id.ToString()] = DateTime.UtcNow;
                    settings.Plugin?.SavePluginSettings(settings);
                }
                // Off the UI thread: called from it, UniPlaySong's method waits on work that needs that same thread and Playnite freezes.
                Task.Run(() => download.Invoke(service, new object[] { games }) as Task).ContinueWith(t =>
                {
                    if (t.IsFaulted) Playnite.SDK.LogManager.GetLogger().Warn(t.Exception, "Wrapped: UniPlaySong download failed");
                });
            }
            catch (Exception ex) { Playnite.SDK.LogManager.GetLogger().Warn(ex, "Wrapped: could not ask UniPlaySong for music"); }
        }

        public static readonly TimeSpan MusicKept = TimeSpan.FromDays(3);

        /// <summary>The games whose music Wrapped asked for more than <see cref="MusicKept"/> ago.</summary>
        public static List<string> Expired(IDictionary<string, DateTime> downloads, DateTime nowUtc) =>
            downloads.Where(d => nowUtc - d.Value > MusicKept).Select(d => d.Key).ToList();

        /// <summary>
        /// With the temporary-music setting on, has UniPlaySong delete (its own DeleteAllMusic) the music Wrapped asked it to
        /// download more than 3 days ago. Only those games: music the user got any other way stays. Runs on the UI thread.
        /// </summary>
        public static void ForgetOldMusic(WrappedSettings s)
        {
            if (!s.TemporaryMusic) return;
            var old = Expired(s.MusicDownloads, DateTime.UtcNow);
            if (old.Count == 0) return;
            try
            {
                var plugin = UniPlaySong();
                var files = plugin?.GetType().GetField("_fileService", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(plugin);
                var delete = files?.GetType().GetMethod("DeleteAllMusic");
                if (delete == null) return;
                foreach (var id in old)
                {
                    var game = Playnite.SDK.API.Instance.Database.Games.Get(Guid.Parse(id));
                    if (game != null) delete.Invoke(files, new object[] { game });
                    s.MusicDownloads.Remove(id);
                }
                s.Plugin?.SavePluginSettings(s);
            }
            catch (Exception ex) { Playnite.SDK.LogManager.GetLogger().Warn(ex, "Wrapped: could not delete old music"); }
        }

        /// <summary>Whether UniPlaySong can download music: its yt-dlp and FFmpeg paths are set and exist. Null when it is not there or unreadable.</summary>
        public static bool? UniPlaySongCanDownload()
        {
            try
            {
                var plugin = UniPlaySong();
                var s = plugin?.GetType().GetProperty("Settings")?.GetValue(plugin);
                if (s == null) return null;
                bool Exists(string name) => s.GetType().GetProperty(name)?.GetValue(s) is string path && path.Length > 0 && System.IO.File.Exists(path);
                return Exists("YtDlpPath") && Exists("FFmpegPath");
            }
            catch (Exception) { return null; }
        }

        /// <summary>Opens UniPlaySong's own settings page in Playnite.</summary>
        public static void OpenUniPlaySongSettings()
        {
            try { Playnite.SDK.API.Instance.MainView.OpenPluginSettings(UniPlaySongId); }
            catch (Exception ex) { Playnite.SDK.LogManager.GetLogger().Warn(ex, "Wrapped: could not open UniPlaySong's settings"); }
        }

        /// <summary>Generated sounds are written once to the temp folder: WPF's player reads files, not memory.</summary>
        private static string File(string name, Func<byte[]> make)
        {
            var dir = Path.Combine(Path.GetTempPath(), "PlayniteWrapped", "audio-v1");
            var path = Path.Combine(dir, name + ".wav");
            if (!System.IO.File.Exists(path))
            {
                Directory.CreateDirectory(dir);
                System.IO.File.WriteAllBytes(path, make());
            }
            return path;
        }
    }
}
