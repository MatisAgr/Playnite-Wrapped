using System;
using System.Linq;
using System.Text;
using PlayniteWrapped.UI;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class SynthTests
    {
        [Fact]
        public void Wav_has_a_pcm_header_and_two_bytes_per_sample()
        {
            var wav = Synth.Wav(new float[] { 0f, 1f, -1f }, 22050);
            Assert.Equal("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
            Assert.Equal("WAVE", Encoding.ASCII.GetString(wav, 8, 4));
            Assert.Equal(44 + 3 * 2, wav.Length);
            Assert.Equal(22050, BitConverter.ToInt32(wav, 24));
            Assert.Equal(short.MaxValue, BitConverter.ToInt16(wav, 46)); // 1.0 → full scale
        }

        [Theory]
        [InlineData(Sfx.Tick)]
        [InlineData(Sfx.Whoosh)]
        [InlineData(Sfx.Reveal)]
        [InlineData(Sfx.Badge)]
        public void Every_effect_is_audible_and_never_clips(Sfx kind)
        {
            var s = Synth.Effect(kind);
            Assert.NotEmpty(s);
            Assert.InRange(s.Max(Math.Abs), 0.05f, 1f);
        }

        [Fact]
        public void Music_loop_joins_without_a_click()
        {
            var s = Synth.MusicLoop();
            Assert.True(s.Length >= Synth.MusicRate * 10, "at least 10 s");
            Assert.InRange(s.Max(Math.Abs), 0.1f, 1f);
            Assert.True(Math.Abs(s[s.Length - 1] - s[0]) < 0.05f, "end meets start");
        }
    }
}
