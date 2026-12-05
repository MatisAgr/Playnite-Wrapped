using System;

namespace PlayniteWrapped.UI
{
    /// <summary>
    /// A video's soundtrack, mixed in memory as 48 kHz stereo floats: the story's music and sound effects placed at
    /// the times they play on screen, at the volumes of the settings.
    /// </summary>
    public sealed class AudioMix
    {
        public const int Rate = 48000;
        /// <summary>The live player's cross-fade between two musics (Audio.FadeSeconds).</summary>
        public const double FadeSeconds = 0.9;

        /// <summary>Interleaved left / right.</summary>
        public float[] Samples { get; }

        public AudioMix(double seconds) => Samples = new float[2 * (int)Math.Ceiling(Math.Max(0, seconds) * Rate)];

        /// <summary>A sound played once from <paramref name="at"/> (seconds into the story).</summary>
        public void AddEffect(float[] samples, int rate, double at, double gain) =>
            Mix(samples, 1, rate, at, at + (double)samples.Length / rate, gain, 0, 0, false);

        /// <summary>
        /// A music from its start, looping, between <paramref name="from"/> and <paramref name="to"/>; it fades out over
        /// <see cref="FadeSeconds"/> after <paramref name="to"/>, and fades in at <paramref name="from"/> when it takes over from another.
        /// </summary>
        public void AddMusic(float[] samples, int channels, int rate, double from, double to, double gain, bool fadeIn) =>
            Mix(samples, channels, rate, from, to, gain, fadeIn ? FadeSeconds : 0, FadeSeconds, true);

        private void Mix(float[] s, int ch, int rate, double from, double to, double gain, double fadeIn, double fadeOut, bool loop)
        {
            var frames = s.Length / ch;
            if (frames == 0 || gain <= 0) return;
            var first = Math.Max(0, (int)Math.Ceiling(from * Rate));
            var last = Math.Min(Samples.Length / 2, (int)Math.Ceiling((to + fadeOut) * Rate));
            for (var i = first; i < last; i++)
            {
                var now = (double)i / Rate;
                var pos = (i - from * Rate) * rate / Rate;
                if (!loop && pos > frames - 1 + 1e-6) break;
                pos %= frames;
                var k = Math.Min(frames - 1, (int)pos);
                var f = (float)(pos - k);
                var k2 = k + 1 < frames ? k + 1 : loop ? 0 : k;
                var g = gain;
                if (fadeIn > 0 && now - from < fadeIn) g *= (now - from) / fadeIn;
                if (now > to) g *= fadeOut > 0 ? Math.Max(0, 1 - (now - to) / fadeOut) : 0;
                for (var c = 0; c < 2; c++)
                {
                    var src = ch == 1 ? 0 : c; // mono on both sides; beyond stereo, the front pair
                    Samples[2 * i + c] += (float)(g * (s[k * ch + src] * (1 - f) + s[k2 * ch + src] * f));
                }
            }
        }

        /// <summary>16-bit PCM of [from, to), clipped rather than wrapped when sounds pile up.</summary>
        public byte[] Pcm16(double from, double to)
        {
            var a = Math.Max(0, (int)Math.Round(from * Rate));
            var b = Math.Min(Samples.Length / 2, (int)Math.Round(to * Rate));
            if (b <= a) return new byte[0];
            var bytes = new byte[(b - a) * 4];
            for (var i = 0; i < (b - a) * 2; i++)
            {
                var v = (int)Math.Round(Math.Max(-1f, Math.Min(1f, Samples[2 * a + i])) * short.MaxValue);
                bytes[2 * i] = (byte)v;
                bytes[2 * i + 1] = (byte)(v >> 8);
            }
            return bytes;
        }
    }
}
