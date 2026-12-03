using PlayniteWrapped.UI;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class SlideDeckTests
    {
        [Fact]
        public void Next_skips_slides_without_content()
        {
            var d = new SlideDeck(new[] { true, false, true });
            Assert.True(d.Next());
            Assert.Equal(2, d.Current);
            Assert.False(d.Next());
        }

        [Fact]
        public void Starts_on_first_slide_with_content()
        {
            Assert.Equal(1, new SlideDeck(new[] { false, true }).Current);
        }

        [Fact]
        public void Previous_at_start_stays()
        {
            var d = new SlideDeck(new[] { true, true });
            Assert.False(d.Previous());
            Assert.Equal(0, d.Current);
        }

        [Fact]
        public void Previous_skips_slides_without_content()
        {
            var d = new SlideDeck(new[] { true, false, true });
            d.JumpToLast();
            Assert.Equal(2, d.Current);
            Assert.True(d.Previous());
            Assert.Equal(0, d.Current);
        }
    
        [Fact]
        public void JumpTo_moves_only_to_a_visible_other_slide()
        {
            var d = new SlideDeck(new[] { true, false, true });
            Assert.False(d.JumpTo(1));
            Assert.False(d.JumpTo(0));
            Assert.True(d.JumpTo(2));
            Assert.Equal(2, d.Current);
        }
    }
}
