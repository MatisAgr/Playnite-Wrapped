using System;
using System.Windows;
using System.Windows.Media;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// One trailer, painted by <see cref="Picture"/> wherever it shows (its tile, the whole screen) without starting over.
    /// It starts muted and loops; with its sound on, Wrapped's music waits until the trailer ends, is paused, muted or closed.
    /// </summary>
    public sealed class TrailerPlayer
    {
        private readonly VideoDrawing drawing = new VideoDrawing { Rect = new Rect(0, 0, 16, 9) };
        private readonly Media media;
        private MediaPlayer player, opening; // opening is kept too: a player nobody holds is collected, and stops
        private bool full, closed;

        /// <summary>16:9, filled once the video opens.</summary>
        public Brush Picture { get; }
        public bool Playing { get; private set; } = true;
        public bool Muted { get; private set; } = true;

        /// <summary>The first picture is ready.</summary>
        public event Action Opened;
        /// <summary>Playing or Muted changed.</summary>
        public event Action Changed;
        /// <summary>It cannot be played.</summary>
        public event Action Failed;

        public TrailerPlayer(Media media)
        {
            this.media = media;
            Picture = new DrawingBrush(drawing) { Stretch = Stretch.UniformToFill };
            Open(media.Small, TimeSpan.Zero);
        }

        private async void Open(string source, TimeSpan from)
        {
            var file = await GameMedia.Local(source, () => closed);
            if (closed) return;
            if (file == null)
            {
                if (player == null) { Close(); Failed?.Invoke(); } // else the light version goes on
                return;
            }
            var next = new MediaPlayer { IsMuted = true, Volume = Audio.TrailerVolume };
            opening = next;
            next.MediaOpened += (_, __) =>
            {
                if (closed) return;
                opening = null;
                var old = player;
                if (old != null) from = old.Position; // the light version kept playing while the full one opened
                player = next;
                if (next.NaturalVideoHeight > 0) drawing.Rect = new Rect(0, 0, next.NaturalVideoWidth, next.NaturalVideoHeight);
                drawing.Player = next;
                next.Position = from;
                old?.Close();
                Sync();
                Opened?.Invoke();
            };
            next.MediaEnded += (_, __) =>
            {
                if (next != player) return;
                next.Position = TimeSpan.Zero;
                if (!Muted) Playing = false; // watched to the end: the music comes back
                Sync();
            };
            next.MediaFailed += (_, __) => { if (player == null || next == player) { Close(); Failed?.Invoke(); } };
            next.Open(new Uri(file));
            next.Play();
        }

        /// <summary>Goes on in full quality, once that version is ready.</summary>
        public void Enlarge()
        {
            if (full || media.Full == media.Small || player == null) return;
            full = true;
            Open(media.Full, player.Position);
        }

        public void TogglePlay() { Playing = !Playing; Sync(); }
        public void ToggleSound() { Muted = !Muted; Sync(); }

        private void Sync()
        {
            if (player != null)
            {
                player.IsMuted = Muted;
                if (Playing) player.Play(); else player.Pause();
            }
            Audio.Hold(!closed && Playing && !Muted);
            Changed?.Invoke();
        }

        public void Close()
        {
            if (closed) return;
            closed = true;
            player?.Close();
            opening?.Close();
            Audio.Hold(false);
        }
    }
}
