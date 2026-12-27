using System.Linq;
using PlayniteWrapped.UI;
using Xunit;

namespace PlayniteWrapped.Tests
{
    [Collection("Anim.Recorder")]
    public class PerfTests
    {
        [Theory]
        [InlineData(GraphicsMode.Auto, false, GraphicsMode.High, GraphicsMode.High)]
        [InlineData(GraphicsMode.Auto, true, GraphicsMode.High, GraphicsMode.Low)]
        [InlineData(GraphicsMode.Auto, false, GraphicsMode.Medium, GraphicsMode.Medium)]
        [InlineData(GraphicsMode.High, true, GraphicsMode.Low, GraphicsMode.High)] // the user's choice wins over the detection
        [InlineData(GraphicsMode.Low, false, GraphicsMode.High, GraphicsMode.Low)]
        public void Level_FollowsTheSettingThenThePc(GraphicsMode mode, bool noGraphicsCard, GraphicsMode measured, GraphicsMode level)
        {
            Assert.Equal(level, Perf.Pick(mode, noGraphicsCard, measured));
        }

        [Theory]
        [InlineData(GraphicsMode.High, 600, true, true, true)]
        [InlineData(GraphicsMode.Medium, 450, false, true, true)]
        [InlineData(GraphicsMode.Low, 300, false, false, false)]
        public void Level_SetsWhatIsDrawn_ButExportsGetEverything(GraphicsMode mode, int coverWidth, bool movingBackground, bool shadows, bool trailers)
        {
            try
            {
                Perf.Apply(new WrappedSettings { Graphics = mode });
                Assert.Equal(coverWidth, Perf.Pixels(600));
                Assert.Equal(movingBackground, Perf.MovingBackground);
                Assert.Equal(shadows, Perf.Shadows);
                Assert.Equal(trailers, Perf.Trailers);
                Assert.Equal(600, Perf.Export(() => Perf.Pixels(600)));
                Assert.Equal(coverWidth, Perf.Pixels(600));
            }
            finally { Perf.Apply(new WrappedSettings { Graphics = GraphicsMode.High }); }
        }

        [Fact]
        public void Slow_IsTheTypicalFrameNotTheHiccups()
        {
            Assert.False(Perf.IsSlow(Enumerable.Repeat(8.0, 100).Concat(Enumerable.Repeat(300.0, 5)).ToList()));
            Assert.False(Perf.IsSlow(Enumerable.Repeat(41.7, 36).ToList())); // a TV at 24 Hz
            Assert.True(Perf.IsSlow(Enumerable.Repeat(77.0, 20).ToList()));
            Assert.False(Perf.IsSlow(new double[0]));
        }

        [Fact]
        public void Settings_CancelPutsPerformanceBack()
        {
            var s = new WrappedSettings();
            Assert.Equal(GraphicsMode.Auto, s.Graphics);
            Assert.Equal(0, s.FrameRate); // no limit unless asked for
            s.BeginEdit();
            s.Graphics = GraphicsMode.Low;
            s.FrameRate = 30;
            s.CancelEdit();
            Assert.Equal(GraphicsMode.Auto, s.Graphics);
            Assert.Equal(0, s.FrameRate);
        }
    }
}
