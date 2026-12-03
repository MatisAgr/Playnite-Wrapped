using System;
using System.Globalization;
using System.Linq;
using Playnite.SDK;
using PlayniteWrapped.Data;
using PlayniteWrapped.Stats;

namespace PlayniteWrapped.UI
{
    /// <summary>Prototype data: real covers, numbers from Playnite's lifetime playtime.</summary>
    public static class SampleReport
    {
        public static WrappedReport Create(IPlayniteAPI api, out LibraryView lib)
        {
            var games = api.Database.Games.Where(g => g.Playtime > 0 && !g.Hidden).OrderByDescending(g => g.Playtime).Take(15).ToList();
            lib = new LibraryView(games.ToDictionary(g => g.Id, g => GameInfoMapper.From(g, api)));
            var total = TimeSpan.FromSeconds(games.Sum(g => (double)g.Playtime));
            var report = new WrappedReport
            {
                Period = Period.Containing(PeriodKind.Year, DateTime.Now, CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek),
                TotalTime = total,
                PreviousTotalTime = TimeSpan.FromTicks((long)(total.Ticks * 0.82)),
                FilmEquivalent = total.TotalHours / 2,
                TopGames = games.Take(5).Select(g => new GameStat
                {
                    GameId = g.Id,
                    Time = TimeSpan.FromSeconds(g.Playtime),
                    Sessions = (int)Math.Max(1, g.PlayCount),
                    Share = g.Playtime / total.TotalSeconds
                }).ToList(),
                PlayedGames = games.Select(g => g.Id).ToList()
            };
            return report;
        }
    }
}
