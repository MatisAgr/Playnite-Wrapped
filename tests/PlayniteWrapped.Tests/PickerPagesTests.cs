using System;
using System.Linq;
using PlayniteWrapped.Stats;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class PickerPagesTests
    {
        [Fact]
        public void Month_page_is_the_twelve_months_of_its_year()
        {
            var page = PickerPages.Page(B.Month(2026, 3), 2019, DayOfWeek.Monday);
            Assert.Equal(12, page.Count);
            Assert.Equal(new DateTime(2026, 1, 1), page[0].Start);
            Assert.Equal(new DateTime(2026, 12, 1), page[11].Start);
        }

        [Fact]
        public void Week_page_holds_the_weeks_whose_thursday_falls_in_the_month()
        {
            var page = PickerPages.Page(B.Week("2026-12-02"), 2019, DayOfWeek.Monday);
            Assert.Equal(new[] { 30, 7, 14, 21, 28 }, page.Select(w => w.Start.Day));
            Assert.Equal("December 2026", PickerPages.Month(page[0]).ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture));
        }

        [Fact]
        public void Year_page_runs_from_the_oldest_year_to_the_selected_one_at_least()
        {
            var page = PickerPages.Page(B.Year(2024), 2022, DayOfWeek.Monday, 2026);
            Assert.Equal(new[] { 2022, 2023, 2024, 2025, 2026 }, page.Select(y => y.Start.Year));
        }

        [Fact]
        public void Years_come_twelve_per_page_counted_back_from_the_last_year()
        {
            Assert.Equal(Enumerable.Range(2015, 12), PickerPages.Page(B.Year(2023), 1982, DayOfWeek.Monday, 2026).Select(y => y.Start.Year));
            Assert.Equal(Enumerable.Range(2003, 12), PickerPages.Page(B.Year(2014), 1982, DayOfWeek.Monday, 2026).Select(y => y.Start.Year));
            // The oldest page stops at the oldest year.
            Assert.Equal(Enumerable.Range(1982, 9), PickerPages.Page(B.Year(1982), 1982, DayOfWeek.Monday, 2026).Select(y => y.Start.Year));
        }
    }
}
