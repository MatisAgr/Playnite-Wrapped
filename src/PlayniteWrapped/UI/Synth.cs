using System;
using System.IO;
using System.Text;

namespace PlayniteWrapped.UI
{
    public enum Sfx { Tick, Turn, Reveal, Badge }

    /// <summary>Every sound Wrapped makes, computed from sine waves and noise: no audio file, nothing under copyright.</summary>
    public static class Synth
    {
        public const int EffectRate = 44100, MusicRate = 22050;

        public static float[] Effect(Sfx kind)
        {
            switch (kind)
            {
                case Sfx.Tick: return Tick();
                case Sfx.Turn: return Turn();
                case Sfx.Reveal: return Bells(new[] { 523.25, 659.25, 783.99, 1046.5 }, 0.09, 1.4, 4, 0.22);
                default: return Bells(new[] { 783.99, 1174.66 }, 0.12, 0.9, 6, 0.3);
            }
        }

        private static float[] Tick()
        {
            var s = new float[(int)(EffectRate * 0.03)];
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (double)EffectRate;
                s[i] = (float)(0.35 * Math.Sin(2 * Math.PI * 2200 * t) * Math.Exp(-t * 250));
            }
            return s;
        }

        /// <summary>The slide change: a soft, short blip gliding up a fifth, quiet so it marks the step without covering the music.</summary>
        private static float[] Turn()
        {
            var s = new float[(int)(EffectRate * 0.2)];
            double phase = 0;
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (double)EffectRate;
                var f = 520 + 260 * Math.Min(1, t / 0.08); // 520 Hz up to 780 Hz
                phase += 2 * Math.PI * f / EffectRate;
                var env = Math.Min(1, t / 0.006) * Math.Exp(-t * 26); // no click at the onset, then fades
                s[i] = (float)(0.1 * env * (Math.Sin(phase) + 0.15 * Math.Sin(2 * phase)));
            }
            return s;
        }

        /// <summary>Bell notes played one after the other, each a sine with a soft octave above.</summary>
        private static float[] Bells(double[] notes, double step, double seconds, double decay, double amp)
        {
            var s = new float[(int)(EffectRate * seconds)];
            for (var n = 0; n < notes.Length; n++)
            {
                var start = (int)(EffectRate * step * n);
                for (var i = start; i < s.Length; i++)
                {
                    var t = (i - start) / (double)EffectRate;
                    var attack = Math.Min(1, t / 0.004); // no click at the onset
                    s[i] += (float)(amp * attack * Math.Exp(-t * decay) * (Math.Sin(2 * Math.PI * notes[n] * t) + 0.3 * Math.Sin(4 * Math.PI * notes[n] * t)));
                }
            }
            return Normalize(s, 0.6f);
        }

        // A minor, F, C, G: four chords of 4 s, as root and the three notes of the chord.
        private static readonly double[][] Chords =
        {
            new[] { 110.0, 220.0, 261.63, 329.63 },
            new[] { 87.31, 174.61, 220.0, 261.63 },
            new[] { 130.81, 196.0, 261.63, 329.63 },
            new[] { 98.0, 196.0, 246.94, 293.66 },
        };

        /// <summary>A calm 16 s loop: soft pads and a slow arpeggio. Notes that ring past the end wrap to the start, so the loop is seamless.</summary>
        public static float[] MusicLoop()
        {
            const double chordSeconds = 4;
            var total = (int)(MusicRate * chordSeconds * Chords.Length);
            var s = new float[total];
            for (var c = 0; c < Chords.Length; c++)
            {
                var start = (int)(MusicRate * chordSeconds * c);
                var length = (int)(MusicRate * (chordSeconds + 1.5)); // overlaps the next chord
                foreach (var f in Chords[c])
                    for (var i = 0; i < length; i++)
                    {
                        var t = i / (double)MusicRate;
                        var env = Math.Min(1, t / 1.2) * Math.Min(1, (length - i) / (double)(MusicRate * 1.5));
                        var v = 0.08 * env * (Math.Sin(2 * Math.PI * f * t) + 0.5 * Math.Sin(2 * Math.PI * f * 1.003 * t));
                        s[(start + i) % total] += (float)v;
                    }
                // Arpeggio: eighth notes on the chord, two octaves up.
                for (var k = 0; k < 8; k++)
                {
                    var f = Chords[c][1 + k % 3] * 2;
                    var at = start + (int)(MusicRate * 0.5 * k);
                    var len = MusicRate * 2;
                    for (var i = 0; i < len; i++)
                    {
                        var t = i / (double)MusicRate;
                        var v = 0.05 * Math.Min(1, t / 0.01) * Math.Exp(-t * 3) * Math.Sin(2 * Math.PI * f * t);
                        s[(at + i) % total] += (float)v;
                    }
                }
            }
            return Normalize(s, 0.6f);
        }

        private static float[] Normalize(float[] s, float peak)
        {
            var max = 0f;
            foreach (var v in s) max = Math.Max(max, Math.Abs(v));
            if (max > 0) for (var i = 0; i < s.Length; i++) s[i] *= peak / max;
            return s;
        }

        /// <summary>16-bit mono PCM WAV.</summary>
        public static byte[] Wav(float[] samples, int rate)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + samples.Length * 2);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(samples.Length * 2);
                foreach (var v in samples) w.Write((short)Math.Round(Math.Max(-1, Math.Min(1, v)) * short.MaxValue));
                w.Flush();
                return ms.ToArray();
            }
        }
    }
}
