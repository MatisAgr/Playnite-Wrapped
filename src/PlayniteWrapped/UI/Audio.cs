using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Threading;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// Sound effects and music for the Wrapped window. Music is the game's own track from UniPlaySong
    /// when it has one, otherwise the generated loop; it follows the game on screen with cross-fades.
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
        private static bool ducked;
        private static DateTime lastTick;

        private sealed class Track { public MediaPlayer Player; public string Path; public bool Dying; }

        public static void Start(WrappedSettings s)
        {
            settings = s;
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
            fader?.Stop();
            fader = null;
            settings = null;
        }

        /// <summary>Set while a video is rendered off screen: its slides must not make noise.</summary>
        public static bool Silent;

        public static void Play(Sfx kind, double delayMs = 0)
        {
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
            var p = new MediaPlayer { Volume = settings.EffectsVolume / 100.0 };
            p.MediaEnded += (_, __) => { p.Close(); effects.Remove(p); };
            p.MediaFailed += (_, __) => effects.Remove(p);
            effects.Add(p);
            p.Open(new Uri(File(kind.ToString(), () => Synth.Wav(Synth.Effect(kind), Synth.EffectRate))));
            p.Play();
        }

        /// <summary>Plays the game's music, or keeps the current one when the game has none.</summary>
        public static void Follow(GameInfo game)
        {
            if (settings == null || !settings.Music) return;
            var path = GameTrack(game) ?? music?.Path ?? File("Music", () => Synth.Wav(Synth.MusicLoop(), Synth.MusicRate));
            if (music != null && music.Path == path) return;
            if (music != null) music.Dying = true;
            var p = new MediaPlayer { Volume = 0 };
            var track = new Track { Player = p, Path = path };
            p.MediaEnded += (_, __) => { p.Position = TimeSpan.Zero; p.Play(); };
            p.Open(new Uri(path));
            p.Play();
            tracks.Add(track);
            music = track;
        }

        /// <summary>Lowers the music while the story is paused.</summary>
        public static void Duck(bool on) => ducked = on;

        private static void Fade()
        {
            if (settings == null) return;
            // Muted music keeps playing silently, so unmuting picks it up where it is.
            var target = settings.MusicMuted ? 0 : settings.MusicVolume / 100.0 * (ducked ? DuckLevel : 1);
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
            if (game == null) return null;
            try
            {
                var dir = Path.Combine(Playnite.SDK.API.Instance.Paths.ConfigurationPath, "ExtraMetadata", "UniPlaySong", "Games", game.Id.ToString());
                if (!Directory.Exists(dir)) return null;
                return Directory.EnumerateFiles(dir).Where(f => Playable.Contains(Path.GetExtension(f).ToLowerInvariant())).OrderBy(f => f).FirstOrDefault();
            }
            catch (Exception) { return null; } // no Playnite API or unreadable folder: fall back to the generated music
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
