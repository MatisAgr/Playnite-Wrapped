using System;
using System.Linq;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class FunFactsTests
    {
        private static readonly Period Year2026 = Period.Containing(PeriodKind.Year, new DateTime(2026, 6, 1), DayOfWeek.Monday);

        [Fact]
        public void Films_are_two_hours_each()
        {
            var f = FunFacts.For(TimeSpan.FromHours(10), Year2026).Single(x => x.Key == "Films");
            Assert.Equal(5, f.Value);
        }

        [Fact]
        public void A_count_below_two_is_left_out_since_the_texts_are_plural()
        {
            Assert.DoesNotContain(FunFacts.For(TimeSpan.FromHours(4), Year2026), x => x.Key == "ParisMarseille");
        }

        [Fact]
        public void Moon_trip_needs_at_least_one_full_trip()
        {
            Assert.DoesNotContain(FunFacts.For(TimeSpan.FromHours(50), Year2026), x => x.Key == "Moon");
            Assert.Equal(2, FunFacts.For(TimeSpan.FromHours(144), Year2026).Single(x => x.Key == "Moon").Value);
        }

        [Fact]
        public void Period_share_is_a_fraction_of_the_period()
        {
            var f = FunFacts.For(TimeSpan.FromHours(876), Year2026).Single(x => x.Key == "PeriodShare");
            Assert.True(f.IsFraction);
            Assert.Equal(0.1, f.Value, 3);
        }

        [Fact]
        public void Tiny_fractions_are_left_out()
        {
            Assert.DoesNotContain(FunFacts.For(TimeSpan.FromHours(1), Year2026), x => x.Key == "WalkAroundEarth");
        }

        [Fact]
        public void Zero_time_has_no_facts()
        {
            Assert.Empty(FunFacts.For(TimeSpan.Zero, Year2026));
        }

        [Fact]
        public void Large_total_offers_many_facts()
        {
            Assert.True(FunFacts.For(TimeSpan.FromHours(500), Year2026).Count >= 8);
        }

        [Fact]
        public void There_are_at_least_twenty_kinds_of_comparison()
        {
            Assert.True(FunFacts.For(TimeSpan.FromHours(1000), Year2026).Count >= 20);
        }
    }
}
