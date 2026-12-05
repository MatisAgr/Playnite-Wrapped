using System;
using System.Collections.Generic;
using System.Linq;
using PlayniteWrapped.Data;
using PlayniteWrapped.Localization;

namespace PlayniteWrapped.Stats
{
    // Typed answers so the UI knows how to show each one.
    public struct QuizHours { public double Hours; }
    public struct QuizMonth { public DateTime Start; }
    public struct QuizDays { public int Days; }
    public struct QuizPercent { public double Share; }
    public struct QuizHour { public int Hour; }

    /// <summary>One question: text and explanation are LOCWrapped_Quiz_{Key} and LOCWrapped_Quiz_{Key}_A.</summary>
    public sealed class QuizQuestion
    {
        public string Key { get; set; }
        public object[] Args { get; set; } = new object[0];
        public IReadOnlyList<object> Choices { get; set; }
        public int Answer { get; set; }
        public object[] ExplainArgs { get; set; } = new object[0];
        /// <summary>Game whose artwork dresses the question.</summary>
        public Guid? Game { get; set; }
        /// <summary>What each choice is worth (hours…), shown under it once answered; empty when the question has no such value.</summary>
        public IReadOnlyList<object> Notes { get; set; } = new object[0];
    }

    /// <summary>All-time aggregates the quiz templates draw from (visible games only).</summary>
    public sealed class QuizData
    {
        public LibraryView Lib;
        public List<Session> Sessions;
        public Dictionary<Guid, double> Sec = new Dictionary<Guid, double>();
        public Dictionary<Guid, int> Count = new Dictionary<Guid, int>();
        public Dictionary<Guid, DateTime> First = new Dictionary<Guid, DateTime>();
        public List<Guid> Top;
        public Dictionary<DateTime, Dictionary<Guid, double>> ByDay = new Dictionary<DateTime, Dictionary<Guid, double>>();
        public Dictionary<DateTime, Dictionary<Guid, double>> ByMonth = new Dictionary<DateTime, Dictionary<Guid, double>>();
        public Dictionary<int, Dictionary<Guid, double>> ByYear = new Dictionary<int, Dictionary<Guid, double>>();
        public List<Unlock> Unlocks;
        public IReadOnlyDictionary<Guid, int> Totals;
        public List<Guid> Backlog;
        public int LibraryCount;
        public int NowYear;

        public static QuizData From(IReadOnlyList<Session> sessions, AchievementData ach, LibraryView lib, CalcOptions o)
        {
            Func<Guid, bool> visible = id => { var g = lib.Find(id); return g != null && !(o.ExcludeHidden && g.Hidden); };
            var d = new QuizData { Lib = lib, NowYear = o.NowLocal.Year, Totals = ach.TotalByGame };
            d.Sessions = sessions.Where(s => visible(s.GameId) && s.Seconds > 0).OrderBy(s => s.StartLocal).ToList();
            foreach (var s in d.Sessions)
            {
                Add(d.Sec, s.GameId, s.Seconds);
                if (s.Seconds >= WrappedCalculator.MinSessionSeconds) { d.Count.TryGetValue(s.GameId, out var c); d.Count[s.GameId] = c + 1; }
                if (!d.First.ContainsKey(s.GameId)) d.First[s.GameId] = s.StartLocal;
                Add(Bucket(d.ByDay, s.StartLocal.Date), s.GameId, s.Seconds);
                Add(Bucket(d.ByMonth, new DateTime(s.StartLocal.Year, s.StartLocal.Month, 1)), s.GameId, s.Seconds);
                Add(Bucket(d.ByYear, s.StartLocal.Year), s.GameId, s.Seconds);
            }
            d.Top = d.Sec.OrderByDescending(kv => kv.Value).Select(kv => kv.Key).ToList();
            d.Unlocks = ach.Unlocks.Where(u => visible(u.GameId)).ToList();
            d.Backlog = lib.Values.Where(g => visible(g.Id) && !d.Sec.ContainsKey(g.Id) && g.Playtime == TimeSpan.Zero).Select(g => g.Id).ToList();
            d.LibraryCount = lib.Values.Count(g => visible(g.Id));
            return d;
        }

        private static Dictionary<Guid, double> Bucket<TK>(Dictionary<TK, Dictionary<Guid, double>> map, TK key)
        {
            if (!map.TryGetValue(key, out var b)) map[key] = b = new Dictionary<Guid, double>();
            return b;
        }

        internal static void Add<TK>(Dictionary<TK, double> map, TK key, double v) { map.TryGetValue(key, out var x); map[key] = x + v; }
    }

    public static class Quiz
    {
        private static readonly string[] FallbackSources = { "Steam", "Epic", "GOG", "Xbox", "Ubisoft Connect", "EA app", "Battle.net" };
        private static readonly string[] FallbackPlatforms = { "PC (Windows)", "PlayStation 5", "Nintendo Switch", "Xbox Series X" };
        private static readonly string[] DayParts = { "LOCWrapped_Quiz_Part_Morning", "LOCWrapped_Quiz_Part_Afternoon", "LOCWrapped_Quiz_Part_Evening", "LOCWrapped_Quiz_Part_Night" };

        private static readonly Dictionary<string, Func<QuizData, Random, QuizQuestion>> Templates = new Dictionary<string, Func<QuizData, Random, QuizQuestion>>
        {
            ["TopAllTime"] = (d, r) => d.Top.Count < 4 ? null
                : Q("TopAllTime", d.Top[0], Others(d), r, explain: new object[] { d.Top[0], H(d.Sec[d.Top[0]]) }, game: d.Top[0], note: g => H(d.Sec[(Guid)g])),
            ["TopYear"] = (d, r) => TopIn("TopYear", d.ByYear.Where(kv => kv.Value.Count >= 4).Select(kv => (object)kv.Key.ToString()).ToList(),
                k => d.ByYear[int.Parse((string)k)], d, r),
            ["TopMonth"] = (d, r) => TopIn("TopMonth", d.ByMonth.Where(kv => kv.Value.Count >= 4).Select(kv => (object)new QuizMonth { Start = kv.Key }).ToList(),
                k => d.ByMonth[((QuizMonth)k).Start], d, r),
            ["HoursOnGame"] = (d, r) =>
            {
                var g = d.Top.Take(8).Where(id => d.Sec[id] >= 2 * 3600).OrderBy(_ => r.Next()).Cast<Guid?>().FirstOrDefault();
                if (g == null) return null;
                var h = H(d.Sec[g.Value]);
                return Q("HoursOnGame", h, Near(h.Hours, r).Select(x => (object)H(x * 3600)), r, args: new object[] { g.Value }, explain: new object[] { g.Value, h }, game: g);
            },
            ["Weekday"] = (d, r) =>
            {
                var byDay = new Dictionary<DayOfWeek, double>();
                foreach (var s in d.Sessions) QuizData.Add(byDay, s.StartLocal.DayOfWeek, s.Seconds);
                if (byDay.Count < 4) return null;
                var best = byDay.OrderByDescending(kv => kv.Value).First().Key;
                return Q("Weekday", best, Enum.GetValues(typeof(DayOfWeek)).Cast<object>(), r, explain: new object[] { best, H(byDay[best]) },
                    note: x => { byDay.TryGetValue((DayOfWeek)x, out var v); return H(v); });
            },
            ["DayPart"] = (d, r) =>
            {
                if (d.Sessions.Count < 10) return null;
                var parts = new double[4];
                foreach (var s in d.Sessions) parts[Part(s.StartLocal.Hour)] += s.Seconds;
                var best = DayParts[Array.IndexOf(parts, parts.Max())];
                return Q("DayPart", best, DayParts, r, explain: new object[] { best }, note: x => H(parts[Array.IndexOf(DayParts, (string)x)]));
            },
            ["RarestGame"] = (d, r) =>
            {
                var rare = d.Unlocks.Where(u => u.GlobalPercent.HasValue).OrderBy(u => u.GlobalPercent).FirstOrDefault();
                if (rare == null) return null;
                var pool = d.Unlocks.Select(u => u.GameId).Distinct().Concat(d.Top.Take(10)).Cast<object>();
                return Q("RarestGame", rare.GameId, pool, r, args: new object[] { rare.Name }, explain: new object[] { rare.GameId, rare.GlobalPercent.Value.ToString("0.#", Loc.Culture) }, game: rare.GameId);
            },
            ["FirstEver"] = (d, r) => Pick4("FirstEver", d.Top.Take(15), g => -d.First[g].Ticks, d, r, g => new object[] { g, d.First[g] }),
            ["LongestSessionGame"] = (d, r) =>
            {
                var l = d.Sessions.OrderByDescending(s => s.Seconds).FirstOrDefault();
                if (l == null) return null;
                return Q("LongestSessionGame", l.GameId, Others(d), r, explain: new object[] { l.GameId, TimeSpan.FromSeconds(l.Seconds), l.StartLocal.Date }, game: l.GameId);
            },
            ["LongestSessionLength"] = (d, r) =>
            {
                var l = d.Sessions.OrderByDescending(s => s.Seconds).FirstOrDefault();
                if (l == null || l.Seconds < 1200) return null;
                var t = Five(l.Seconds);
                return Q("LongestSessionLength", t, Near(t.TotalSeconds, r).Select(x => (object)Five(x)), r, explain: new object[] { l.GameId, t }, game: l.GameId);
            },
            ["DistinctGames"] = (d, r) => d.Sec.Count < 5 ? null : Num("DistinctGames", d.Sec.Count, r),
            ["BusiestMonthOfYear"] = (d, r) =>
            {
                var years = d.ByMonth.Keys.GroupBy(m => m.Year).Where(g => g.Count() >= 4).Select(g => g.Key).ToList();
                if (years.Count == 0) return null;
                var y = years[r.Next(years.Count)];
                var months = d.ByMonth.Where(kv => kv.Key.Year == y).ToDictionary(kv => kv.Key, kv => kv.Value.Values.Sum());
                var best = months.OrderByDescending(kv => kv.Value).First().Key;
                return Q("BusiestMonthOfYear", new QuizMonth { Start = best }, months.Keys.Select(m => (object)new QuizMonth { Start = m }), r,
                    args: new object[] { y.ToString() }, explain: new object[] { new QuizMonth { Start = best }, H(months[best]) }, note: m => H(months[((QuizMonth)m).Start]));
            },
            ["TopGenre"] = (d, r) => TopShare("TopGenre", d, g => g.Genres, null, r),
            ["TopPlatform"] = (d, r) => TopShare("TopPlatform", d, g => g.Platforms, FallbackPlatforms, r),
            ["TopDeveloper"] = (d, r) => TopShare("TopDeveloper", d, g => g.Developers, null, r),
            ["TopSource"] = (d, r) => TopShare("TopSource", d, g => string.IsNullOrEmpty(g.Source) ? new string[0] : new[] { g.Source }, FallbackSources, r),
            ["NeverLaunched"] = (d, r) =>
            {
                if (d.Backlog.Count == 0) return null;
                var g = d.Backlog[r.Next(d.Backlog.Count)];
                return Q("NeverLaunched", g, d.Top.Take(20).Cast<object>(), r, explain: new object[] { g, d.Backlog.Count }, game: g);
            },
            ["MostUnlocksGame"] = (d, r) =>
            {
                var best = d.Unlocks.GroupBy(u => u.GameId).OrderByDescending(g => g.Count()).FirstOrDefault();
                if (best == null || best.Count() < 2) return null;
                var pool = d.Unlocks.Select(u => u.GameId).Distinct().Concat(d.Top.Take(10)).Cast<object>();
                return Q("MostUnlocksGame", best.Key, pool, r, explain: new object[] { best.Key, best.Count() }, game: best.Key);
            },
            ["UnlockTotal"] = (d, r) => d.Unlocks.Count < 10 ? null : Num("UnlockTotal", d.Unlocks.Count, r),
            ["Comeback"] = (d, r) =>
            {
                Guid best = Guid.Empty; var gap = 0;
                foreach (var g in d.Sessions.GroupBy(s => s.GameId))
                {
                    var days = g.Select(s => s.StartLocal.Date).Distinct().ToList();
                    for (var i = 1; i < days.Count; i++)
                        if ((days[i] - days[i - 1]).Days > gap) { gap = (days[i] - days[i - 1]).Days; best = g.Key; }
                }
                if (gap < 60) return null;
                return Q("Comeback", best, Others(d), r, explain: new object[] { best, new QuizDays { Days = gap } }, game: best);
            },
            ["MostSessions"] = (d, r) =>
            {
                if (d.Count.Count < 4) return null;
                var best = d.Count.OrderByDescending(kv => kv.Value).First();
                return Q("MostSessions", best.Key, Others(d), r, explain: new object[] { best.Key, best.Value }, game: best.Key);
            },
            ["HeadToHead"] = (d, r) => Pick4("HeadToHead", d.Top.Take(15), g => d.Sec[g], d, r, g => new object[] { g, H(d.Sec[g]) }),
            ["FirstYearOfGame"] = (d, r) =>
            {
                if (d.ByYear.Count < 2) return null;
                var g = d.Top.Take(10).OrderBy(_ => r.Next()).FirstOrDefault();
                var y = d.First[g].Year;
                var pool = Enumerable.Range(y - 4, 9).Where(x => x <= d.NowYear).Select(x => (object)x.ToString());
                return Q("FirstYearOfGame", y.ToString(), pool, r, args: new object[] { g }, explain: new object[] { g, d.First[g] }, game: g);
            },
            ["BusiestDay"] = (d, r) =>
            {
                if (d.ByDay.Count < 5) return null;
                var day = d.ByDay.OrderByDescending(kv => kv.Value.Values.Sum()).First();
                var g = day.Value.OrderByDescending(kv => kv.Value).First().Key;
                return Q("BusiestDay", g, Others(d), r, args: new object[] { day.Key }, explain: new object[] { g, H(day.Value.Values.Sum()) }, game: g);
            },
            ["SessionTotal"] = (d, r) => d.Count.Values.Sum() < 10 ? null : Num("SessionTotal", d.Count.Values.Sum(), r),
            ["Completed"] = (d, r) =>
            {
                var byGame = d.Unlocks.GroupBy(u => u.GameId).ToDictionary(g => g.Key, g => g.Select(u => u.Name).Distinct().Count());
                var done = byGame.Where(kv => d.Totals.TryGetValue(kv.Key, out var n) && n > 0 && kv.Value >= n).Select(kv => kv.Key).ToList();
                if (done.Count == 0) return null;
                var g = done[r.Next(done.Count)];
                var pool = d.Totals.Keys.Where(id => !done.Contains(id) && d.Lib.Find(id) != null).Cast<object>();
                return Q("Completed", g, pool, r, explain: new object[] { g }, game: g);
            },
            ["LongestStreak"] = (d, r) =>
            {
                var days = d.ByDay.Keys.OrderBy(x => x).ToList();
                int best = 0, run = 0;
                for (var i = 0; i < days.Count; i++) { run = i > 0 && (days[i] - days[i - 1]).Days == 1 ? run + 1 : 1; best = Math.Max(best, run); }
                return best < 2 ? null : Num("LongestStreak", best, r);
            },
            ["OldestRelease"] = (d, r) => Pick4("OldestRelease", d.Top.Take(20).Where(g => d.Lib.Find(g).ReleaseYear.HasValue),
                g => -d.Lib.Find(g).ReleaseYear.Value, d, r, g => new object[] { g, d.Lib.Find(g).ReleaseYear.Value.ToString() }),
            ["LatestAdded"] = (d, r) => Pick4("LatestAdded", d.Lib.Values.Where(g => g.AddedLocal.HasValue && !g.Hidden).Select(g => g.Id),
                g => d.Lib.Find(g).AddedLocal.Value.Ticks, d, r, g => new object[] { g, d.Lib.Find(g).AddedLocal.Value.Date }),
            ["AverageSession"] = (d, r) =>
            {
                var counted = d.Sessions.Where(s => s.Seconds >= WrappedCalculator.MinSessionSeconds).ToList();
                if (counted.Count < 10) return null;
                var avg = Five(counted.Average(s => s.Seconds));
                if (avg.TotalMinutes < 10) return null;
                return Q("AverageSession", avg, Near(avg.TotalSeconds, r).Select(x => (object)Five(x)), r, explain: new object[] { avg });
            },
            ["NightGame"] = (d, r) => TopWhere("NightGame", s => s.StartLocal.Hour < 5, d, r),
            ["WeekendGame"] = (d, r) => TopWhere("WeekendGame", s => s.StartLocal.DayOfWeek == DayOfWeek.Saturday || s.StartLocal.DayOfWeek == DayOfWeek.Sunday, d, r),
            ["FirstGameOfYear"] = (d, r) =>
            {
                var years = d.ByYear.Keys.ToList();
                if (years.Count == 0) return null;
                var y = years[r.Next(years.Count)];
                var first = d.Sessions.First(s => s.StartLocal.Year == y);
                var pool = d.ByYear[y].Keys.Concat(d.Top.Take(10)).Cast<object>();
                return Q("FirstGameOfYear", first.GameId, pool, r, args: new object[] { y.ToString() }, explain: new object[] { first.GameId, first.StartLocal.Date }, game: first.GameId);
            },
            ["MorningGame"] = (d, r) => TopWhere("MorningGame", s => s.StartLocal.Hour >= 5 && s.StartLocal.Hour < 12, d, r),
            ["WeekdayGame"] = (d, r) => TopWhere("WeekdayGame", s => s.StartLocal.DayOfWeek != DayOfWeek.Saturday && s.StartLocal.DayOfWeek != DayOfWeek.Sunday, d, r),
            ["SummerGame"] = (d, r) => TopWhere("SummerGame", s => s.StartLocal.Month >= 6 && s.StartLocal.Month <= 8, d, r),
            ["WinterGame"] = (d, r) => TopWhere("WinterGame", s => s.StartLocal.Month == 12 || s.StartLocal.Month <= 2, d, r),
            ["TopPublisher"] = (d, r) => TopShare("TopPublisher", d, g => g.Publishers, null, r),
            ["ActiveDays"] = (d, r) => d.ByDay.Count < 10 ? null : Num("ActiveDays", d.ByDay.Count, r),
            ["GamesThisYear"] = (d, r) => !d.ByYear.TryGetValue(d.NowYear, out var y) || y.Count < 5 ? null
                : Num("GamesThisYear", y.Count, r, new object[] { d.NowYear.ToString() }),
            ["HoursThisYear"] = (d, r) =>
            {
                if (!d.ByYear.TryGetValue(d.NowYear, out var y) || y.Values.Sum() < 5 * 3600) return null;
                var h = H(y.Values.Sum());
                return Q("HoursThisYear", h, Near(h.Hours, r).Select(x => (object)H(x * 3600)), r, args: new object[] { d.NowYear.ToString() }, explain: new object[] { h });
            },
            ["BusiestYear"] = (d, r) =>
            {
                if (d.ByYear.Count < 2) return null;
                var best = d.ByYear.OrderByDescending(kv => kv.Value.Values.Sum()).First();
                var pool = Enumerable.Range(d.NowYear - 6, 7).Concat(d.ByYear.Keys).Select(x => (object)x.ToString());
                return Q("BusiestYear", best.Key.ToString(), pool, r, explain: new object[] { best.Key.ToString(), H(best.Value.Values.Sum()) },
                    note: y => d.ByYear.TryGetValue(int.Parse((string)y), out var g) ? H(g.Values.Sum()) : H(0));
            },
            ["LastLaunched"] = (d, r) =>
            {
                var last = new Dictionary<Guid, DateTime>();
                foreach (var s in d.Sessions) last[s.GameId] = s.StartLocal; // sessions are in time order
                return Pick4("LastLaunched", d.Top.Take(15), g => last[g].Ticks, d, r, g => new object[] { g, last[g].Date });
            },
            ["NewestRelease"] = (d, r) => Pick4("NewestRelease", d.Top.Take(20).Where(g => d.Lib.Find(g).ReleaseYear.HasValue),
                g => d.Lib.Find(g).ReleaseYear.Value, d, r, g => new object[] { g, d.Lib.Find(g).ReleaseYear.Value.ToString() }),
            ["LongestAverage"] = (d, r) => Pick4("LongestAverage", d.Top.Take(15).Where(g => d.Count.ContainsKey(g)),
                g => Five(d.Sec[g] / d.Count[g]).Ticks, d, r, g => new object[] { g, Five(d.Sec[g] / d.Count[g]) }),
            ["OftenLaunched"] = (d, r) => Pick4("OftenLaunched", d.Top.Take(15).Where(g => d.Count.ContainsKey(g)),
                g => d.Count[g], d, r, g => new object[] { g, d.Count[g] }),
            ["FirstUnlock"] = (d, r) =>
            {
                var first = d.Unlocks.OrderBy(u => u.UnlockLocal).FirstOrDefault();
                if (first == null) return null;
                var pool = d.Unlocks.Select(u => u.GameId).Distinct().Concat(d.Top.Take(10)).Cast<object>();
                return Q("FirstUnlock", first.GameId, pool, r, explain: new object[] { first.GameId, first.Name, first.UnlockLocal.Date }, game: first.GameId);
            },
            ["LongestBreak"] = (d, r) =>
            {
                var days = d.ByDay.Keys.OrderBy(x => x).ToList();
                var gap = 0;
                for (var i = 1; i < days.Count; i++) gap = Math.Max(gap, (days[i] - days[i - 1]).Days - 1);
                return gap < 3 ? null : Num("LongestBreak", gap, r);
            },
            ["LongestWait"] = (d, r) => Pick4("LongestWait", d.Top.Take(30).Where(g => Wait(d, g) >= 1),
                g => Shown(Wait(d, g)), d, r, g => new object[] { g, new QuizDays { Days = Wait(d, g) } }),
            ["OldAtLaunch"] = (d, r) => Pick4("OldAtLaunch", d.Top.Take(20).Where(g => d.Lib.Find(g).ReleaseYear < d.First[g].Year),
                g => d.First[g].Year - d.Lib.Find(g).ReleaseYear.Value, d, r,
                g => new object[] { g, new QuizDays { Days = 365 * (d.First[g].Year - d.Lib.Find(g).ReleaseYear.Value) }, d.Lib.Find(g).ReleaseYear.Value.ToString() }),
            ["FavoriteReleaseYear"] = (d, r) =>
            {
                var byYear = new Dictionary<int, double>();
                foreach (var kv in d.Sec) { var y = d.Lib.Find(kv.Key).ReleaseYear; if (y.HasValue) QuizData.Add(byYear, y.Value, kv.Value); }
                if (byYear.Count < 4) return null;
                var best = byYear.OrderByDescending(kv => kv.Value).First();
                return Q("FavoriteReleaseYear", best.Key.ToString(), byYear.Keys.Select(y => (object)y.ToString()), r,
                    explain: new object[] { best.Key.ToString(), H(best.Value) }, note: y => H(byYear[int.Parse((string)y)]));
            },
            ["BestScore"] = (d, r) => Pick4("BestScore", d.Top.Take(20).Where(g => d.Lib.Find(g).Score.HasValue),
                g => d.Lib.Find(g).Score.Value, d, r, g => new object[] { g, d.Lib.Find(g).Score.Value }),
            ["NeverLaunchedShare"] = (d, r) =>
            {
                if (d.Backlog.Count == 0 || d.LibraryCount < 10) return null;
                var p = (int)Math.Round(100.0 * d.Backlog.Count / d.LibraryCount);
                var pool = new[] { -20, -12, -6, 6, 12, 20 }.Select(x => p + x).Where(x => x > 0 && x < 100).Select(x => (object)new QuizPercent { Share = x / 100.0 });
                return Q("NeverLaunchedShare", new QuizPercent { Share = p / 100.0 }, pool, r, explain: new object[] { d.Backlog.Count, d.LibraryCount });
            },
            ["EmulatedGame"] = (d, r) =>
            {
                var emu = d.Top.Where(g => d.Lib.Find(g).IsEmulated).ToList();
                if (emu.Count < 4) return null;
                return Q("EmulatedGame", emu[0], emu.Skip(1).Take(8).Cast<object>(), r, explain: new object[] { emu[0], H(d.Sec[emu[0]]) }, game: emu[0],
                    note: g => H(d.Sec[(Guid)g]));
            },
            ["LoyalCompanion"] = (d, r) =>
            {
                var months = d.ByMonth.SelectMany(kv => kv.Value.Keys).GroupBy(g => g).ToDictionary(g => g.Key, g => g.Count());
                return Pick4("LoyalCompanion", d.Top.Take(15), g => months[g], d, r, g => new object[] { g, months[g] });
            },
            ["FirstWeek"] = (d, r) =>
            {
                var week = new Dictionary<Guid, double>();
                foreach (var s in d.Sessions) if (s.StartLocal < d.First[s.GameId].AddDays(7)) QuizData.Add(week, s.GameId, s.Seconds);
                return Pick4("FirstWeek", d.Top.Take(15), g => H(week[g]).Hours, d, r, g => new object[] { g, H(week[g]) });
            },
            ["OneShot"] = (d, r) =>
            {
                var n = d.Sessions.GroupBy(s => s.GameId).ToDictionary(g => g.Key, g => g.Count());
                var once = n.Where(kv => kv.Value == 1).Select(kv => kv.Key).ToList();
                if (once.Count == 0) return null;
                var g1 = once[r.Next(once.Count)];
                return Q("OneShot", g1, d.Top.Take(20).Where(id => n[id] >= 3).Cast<object>(), r, explain: new object[] { g1, d.First[g1].Date }, game: g1,
                    note: g => n[(Guid)g]);
            },
            ["FirstSessionHour"] = (d, r) =>
            {
                // A gaming day runs from 5:00 to 5:00: a session after midnight belongs to the evening before.
                var first = new Dictionary<DateTime, double>();
                foreach (var s in d.Sessions) // in time order
                {
                    var t = s.StartLocal.AddHours(-5);
                    if (!first.ContainsKey(t.Date)) first[t.Date] = t.TimeOfDay.TotalHours + 5;
                }
                if (first.Count < 10) return null;
                var h = (int)Math.Round(first.Values.Average()) % 24;
                var pool = new[] { -6, -4, -2, 2, 4, 6 }.Select(x => (object)new QuizHour { Hour = (h + x + 24) % 24 });
                return Q("FirstSessionHour", new QuizHour { Hour = h }, pool, r, explain: new object[] { new QuizHour { Hour = h } });
            },
            ["Holiday"] = (d, r) =>
            {
                var day = d.ByDay.Keys.Where(x => x.Month == 12 && (x.Day == 24 || x.Day == 25 || x.Day == 31)).OrderByDescending(x => x).Cast<DateTime?>().FirstOrDefault();
                if (day == null) return null;
                var games = d.ByDay[day.Value];
                var best = games.OrderByDescending(kv => kv.Value).First().Key;
                // Games also played that day would be right too: they are not offered.
                return Q("Holiday", best, d.Top.Where(g => !games.ContainsKey(g)).Take(8).Cast<object>(), r, args: new object[] { day.Value },
                    explain: new object[] { best, H(games[best]) }, game: best);
            },
            ["UnlockRecordDay"] = (d, r) =>
            {
                var day = d.Unlocks.GroupBy(u => u.UnlockLocal.Date).OrderByDescending(g => g.Count()).FirstOrDefault();
                if (day == null || day.Count() < 3) return null;
                var best = day.GroupBy(u => u.GameId).OrderByDescending(g => g.Count()).First();
                var that = day.Select(u => u.GameId).ToList();
                var pool = d.Unlocks.Select(u => u.GameId).Distinct().Concat(d.Top.Take(10)).Where(g => !that.Contains(g)).Cast<object>();
                return Q("UnlockRecordDay", best.Key, pool, r, args: new object[] { day.Key, day.Count() }, explain: new object[] { best.Key, best.Count() }, game: best.Key);
            },
            ["FastestUnlocker"] = (d, r) =>
            {
                var n = Unlocked(d);
                Func<Guid, TimeSpan> per = g => Five(d.Sec[g] / n[g]);
                return Pick4("FastestUnlocker", n.Keys.Where(g => d.Sec.ContainsKey(g) && d.Sec[g] >= 3600), g => -per(g).Ticks, d, r, g => new object[] { g, per(g) });
            },
            ["AlmostDone"] = (d, r) =>
            {
                var n = Unlocked(d);
                Func<Guid, int> count = g => { n.TryGetValue(g, out var c); return c; };
                Func<Guid, double> share = g => Math.Floor(100.0 * count(g) / d.Totals[g]) / 100; // floored: never "100 %" when one is missing
                var open = d.Totals.Where(kv => kv.Value > 0 && count(kv.Key) < kv.Value && d.Lib.Find(kv.Key) != null).Select(kv => kv.Key).ToList();
                var best = open.OrderByDescending(share).FirstOrDefault();
                if (best == Guid.Empty || share(best) < 0.5) return null; // "almost there" must be true
                return Q("AlmostDone", best, open.Where(g => share(g) < share(best)).Cast<object>(), r,
                    explain: new object[] { best, new QuizPercent { Share = share(best) } }, game: best, note: g => new QuizPercent { Share = share((Guid)g) });
            },
        };

        public static IReadOnlyList<string> Keys => Templates.Keys.ToList();

        public static QuizQuestion Make(string key, QuizData d, Random rnd) => Templates[key](d, rnd);

        /// <summary>Up to <paramref name="count"/> questions from different templates, in random order.</summary>
        public static IReadOnlyList<QuizQuestion> Build(QuizData d, Random rnd, int count = 10)
        {
            var list = new List<QuizQuestion>();
            foreach (var key in Templates.Keys.OrderBy(_ => rnd.Next()))
            {
                if (list.Count == count) break;
                var q = Templates[key](d, rnd);
                if (q != null) list.Add(q);
            }
            return list;
        }

        // ---- helpers ----

        private static QuizQuestion Q(string key, object correct, IEnumerable<object> pool, Random r, object[] args = null, object[] explain = null, Guid? game = null, Func<object, object> note = null)
        {
            var others = pool.Where(x => !Equals(x, correct)).Distinct().OrderBy(_ => r.Next()).Take(3).ToList();
            if (others.Count < 3) return null;
            var choices = others.Concat(new[] { correct }).OrderBy(_ => r.Next()).ToList();
            return new QuizQuestion
            {
                Key = key, Args = args ?? new object[0], Choices = choices, Answer = choices.IndexOf(correct), ExplainArgs = explain ?? new object[0], Game = game,
                Notes = note == null ? new object[0] : choices.Select(note).ToList()
            };
        }

        /// <summary>Four games drawn from <paramref name="candidates"/>; the answer is the one with the highest score (scores must differ).</summary>
        private static QuizQuestion Pick4(string key, IEnumerable<Guid> candidates, Func<Guid, double> score, QuizData d, Random r, Func<Guid, object[]> explain)
        {
            var pick = new List<Guid>();
            foreach (var g in candidates.Distinct().OrderBy(_ => r.Next()))
                if (pick.Count < 4 && pick.All(p => score(p) != score(g))) pick.Add(g);
            if (pick.Count < 4) return null;
            var best = pick.OrderByDescending(score).First();
            return new QuizQuestion
            {
                Key = key, Choices = pick.Cast<object>().ToList(), Answer = pick.IndexOf(best), ExplainArgs = explain(best), Game = best,
                Notes = pick.Select(g => explain(g).Skip(1).FirstOrDefault()).ToList() // the value its explanation gives
            };
        }

        private static QuizQuestion TopIn(string key, List<object> periods, Func<object, Dictionary<Guid, double>> games, QuizData d, Random r)
        {
            if (periods.Count == 0) return null;
            var p = periods[r.Next(periods.Count)];
            var ranked = games(p).OrderByDescending(kv => kv.Value).Select(kv => kv.Key).ToList();
            var best = ranked[0];
            return Q(key, best, ranked.Skip(1).Take(6).Cast<object>(), r, args: new[] { p }, explain: new object[] { best, H(games(p)[best]) }, game: best,
                note: g => H(games(p)[(Guid)g]));
        }

        private static QuizQuestion TopShare(string key, QuizData d, Func<GameInfo, IReadOnlyList<string>> names, string[] fallback, Random r)
        {
            var share = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in d.Sec)
            {
                var list = names(d.Lib.Find(kv.Key)).Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
                foreach (var n in list) QuizData.Add(share, n, kv.Value / list.Count);
            }
            if (share.Count == 0 || (share.Count < 4 && fallback == null)) return null;
            var best = share.OrderByDescending(kv => kv.Value).First();
            var pool = share.Keys.Concat(fallback ?? new string[0]).Where(n => !string.Equals(n, best.Key, StringComparison.OrdinalIgnoreCase)).Cast<object>();
            return Q(key, best.Key, pool, r, explain: new object[] { best.Key, H(best.Value) }, note: n => { share.TryGetValue((string)n, out var v); return H(v); });
        }

        private static QuizQuestion TopWhere(string key, Func<Session, bool> filter, QuizData d, Random r)
        {
            var sec = new Dictionary<Guid, double>();
            foreach (var s in d.Sessions.Where(filter)) QuizData.Add(sec, s.GameId, s.Seconds);
            if (sec.Count == 0) return null;
            var best = sec.OrderByDescending(kv => kv.Value).First();
            if (best.Value < 3600) return null;
            return Q(key, best.Key, Others(d), r, explain: new object[] { best.Key, H(best.Value) }, game: best.Key, note: g => { sec.TryGetValue((Guid)g, out var v); return H(v); });
        }

        private static QuizQuestion Num(string key, int value, Random r, object[] args = null)
        {
            var pool = Near(value, r).Select(x => (int)Math.Round(x)).Where(x => x > 0).Concat(new[] { value + 1, value + 2, value - 1, value + 3 }.Where(x => x > 0));
            return Q(key, value, pool.Cast<object>(), r, args, explain: new object[] { value });
        }

        private static IEnumerable<object> Others(QuizData d) => d.Top.Skip(1).Take(8).Cast<object>();

        /// <summary>Plausible wrong values around v; distinct once rounded the way the UI shows them.</summary>
        private static IEnumerable<double> Near(double v, Random r) =>
            new[] { 0.45, 0.6, 0.75, 1.3, 1.6, 2.1 }.OrderBy(_ => r.Next()).Select(f => v * f);

        private static QuizHours H(double seconds)
        {
            var h = seconds / 3600;
            return new QuizHours { Hours = h >= 10 ? Math.Round(h) : Math.Round(h, 1) };
        }

        private static TimeSpan Five(double seconds) => TimeSpan.FromMinutes(Math.Max(5, Math.Round(seconds / 300) * 5));

        /// <summary>Days between adding a game to the library and its first session; -1 without an added date.</summary>
        private static int Wait(QuizData d, Guid g)
        {
            var added = d.Lib.Find(g).AddedLocal;
            return added.HasValue ? (d.First[g].Date - added.Value.Date).Days : -1;
        }

        /// <summary>Days as QuizDays reads them (whole years, then months), so two waits that read the same never compete.</summary>
        private static int Shown(int days) => days >= 365 ? days / 365 * 365 : days >= 60 ? days / 30 * 30 : days;

        private static Dictionary<Guid, int> Unlocked(QuizData d) =>
            d.Unlocks.GroupBy(u => u.GameId).ToDictionary(g => g.Key, g => g.Select(u => u.Name).Distinct().Count());

        private static int Part(int hour) => hour < 5 ? 3 : hour < 12 ? 0 : hour < 18 ? 1 : 2;
    }
}
