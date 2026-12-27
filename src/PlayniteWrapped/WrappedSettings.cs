using System;
using System.Collections.Generic;
using Playnite.SDK;

namespace PlayniteWrapped
{
    public class WrappedSettings : ISettings
    {
        internal WrappedPlugin Plugin; // not serialized: non-public
        private WrappedSettings editing;

        public bool ExcludeHidden { get; set; } = true;
        public bool NotifyNewPeriod { get; set; } = true;
        public bool AutoAdvance { get; set; } = true;
        public bool SoundEffects { get; set; } = true;
        public int EffectsVolume { get; set; } = 20;
        public bool Music { get; set; } = true;
        public int MusicVolume { get; set; } = 30;
        /// <summary>The two buttons at the top right of the Wrapped window, remembered between sessions.</summary>
        public bool EffectsMuted { get; set; }
        public bool MusicMuted { get; set; }
        public DateTime? LastNotifiedWeek { get; set; }
        public DateTime? LastNotifiedMonth { get; set; }
        public DateTime? LastNotifiedYear { get; set; }
        /// <summary>Periods watched up to the summary (Period.ToString()); the picker shows their podium.</summary>
        public List<string> SeenPeriods { get; set; } = new List<string>();
        /// <summary>Off: the picker hides the covers / the hours of a period until it is watched.</summary>
        public bool SpoilCovers { get; set; }
        public bool SpoilStats { get; set; }
        public bool HelpSeen { get; set; }
        public bool SettingsSeen { get; set; }
        /// <summary>Music Wrapped asked UniPlaySong to download older than 3 days is deleted.</summary>
        public bool TemporaryMusic { get; set; }
        /// <summary>Game id → when Wrapped asked UniPlaySong for its music (UTC).</summary>
        public Dictionary<string, DateTime> MusicDownloads { get; set; } = new Dictionary<string, DateTime>();
        /// <summary>MP4 export: 720, 1080, 1440 or 2160 lines, at 24, 30 or 60 frames a second.</summary>
        public int VideoHeight { get; set; } = 1080;
        public int VideoFps { get; set; } = 30;
        /// <summary>Exported or copied share image: 720, 1080, 1440 or 2160 pixels on its short side.</summary>
        public int ImageHeight { get; set; } = 2160;
        /// <summary>Simpler graphics for a PC that struggles; Auto decides on its own.</summary>
        public UI.GraphicsMode Graphics { get; set; }
        /// <summary>The story's animations: 30, 60 or 120 frames a second; 0 follows the screen.</summary>
        public int FrameRate { get; set; }
        /// <summary>Asks UniPlaySong for the music of the story's games that have none (it downloads in the background).</summary>
        public bool AutoDownloadMusic { get; set; }
        /// <summary>Off: Wrapped plays only its own music and never touches UniPlaySong's tracks.</summary>
        public bool GameMusic { get; set; } = true;
        /// <summary>The last game track played and its game: a game without music keeps it instead of the default music.</summary>
        public string LastMusic { get; set; }
        public string LastMusicGame { get; set; }
        /// <summary>What a game's page and its own Wrapped cover: the current week, month or year, or All its history.</summary>
        public Stats.PeriodKind GameScope { get; set; } = Stats.PeriodKind.All;

        private string language = "";
        /// <summary>A code from Loc.Languages, or empty to follow Playnite's language. Applied as soon as it is picked, so the settings page changes language too.</summary>
        public string Language
        {
            get => language;
            set
            {
                if (language == (value ?? "")) return;
                language = value ?? "";
                if (Plugin != null) Localization.Loc.Load(Plugin.PlayniteApi.ApplicationSettings.Language, language);
            }
        }

        public void BeginEdit() => editing = (WrappedSettings)MemberwiseClone();

        public void CancelEdit()
        {
            if (editing == null) return;
            ExcludeHidden = editing.ExcludeHidden;
            NotifyNewPeriod = editing.NotifyNewPeriod;
            AutoAdvance = editing.AutoAdvance;
            SoundEffects = editing.SoundEffects;
            EffectsVolume = editing.EffectsVolume;
            Music = editing.Music;
            MusicVolume = editing.MusicVolume;
            VideoHeight = editing.VideoHeight;
            VideoFps = editing.VideoFps;
            ImageHeight = editing.ImageHeight;
            Graphics = editing.Graphics;
            FrameRate = editing.FrameRate;
            AutoDownloadMusic = editing.AutoDownloadMusic;
            GameMusic = editing.GameMusic;
            TemporaryMusic = editing.TemporaryMusic;
            SeenPeriods = editing.SeenPeriods;
            SpoilCovers = editing.SpoilCovers;
            SpoilStats = editing.SpoilStats;
            GameScope = editing.GameScope;
            Language = editing.Language; // puts the previous language back
        }

        public void EndEdit()
        {
            Plugin?.SavePluginSettings(this);
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            return true;
        }
    }
}
