using System;
using System.Globalization;
using System.Linq;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.Tests
{
    internal static class B
    {
        public static GameInfo Game(string name, string[] genres = null, string[] platforms = null, bool hidden = false,
            bool emulated = false, DateTime? added = null, string source = null) => new GameInfo
        {
            Id = Guid.NewGuid(), Name = name, Genres = genres ?? new string[0], Platforms = platforms ?? new[] { "PC" },
            Hidden = hidden, IsEmulated = emulated, AddedLocal = added, Source = source
        };

        public static Session S(GameInfo g, string localStart, double minutes) => S(g.Id, localStart, minutes);

        public static Session S(Guid id, string localStart, double minutes) => new Session
        {
            GameId = id,
            StartLocal = DateTime.SpecifyKind(DateTime.Parse(localStart, CultureInfo.InvariantCulture), DateTimeKind.Local),
            Seconds = (int)Math.Round(minutes * 60)
        };

        public static LibraryView Lib(params GameInfo[] games) => new LibraryView(games.ToDictionary(g => g.Id));

        public static Period Month(int year, int month) => Period.Containing(PeriodKind.Month, new DateTime(year, month, 10), DayOfWeek.Monday);
        public static Period Week(string anyDay) => Period.Containing(PeriodKind.Week, DateTime.Parse(anyDay, CultureInfo.InvariantCulture), DayOfWeek.Monday);
        public static Period Year(int year) => Period.Containing(PeriodKind.Year, new DateTime(year, 6, 1), DayOfWeek.Monday);

        public static CalcOptions Opts => new CalcOptions { NowLocal = new DateTime(2026, 12, 31, 12, 0, 0) };

        public static WrappedReport Calc(Period p, LibraryView lib, params Session[] s) =>
            WrappedCalculator.Calculate(p, s, AchievementData.Empty, lib, Opts);
    }
}
