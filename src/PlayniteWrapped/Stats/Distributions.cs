using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PlayniteWrapped.Data;

namespace PlayniteWrapped.Stats
{
    public enum Chronotype { NightOwl, EarlyBird, Balanced }

    public enum PlayerProfile
    {
        Adventurer, Strategist, Competitor, Builder, Retro, Eclectic,
        Loyal, Racer, Athlete, Fighter, Sharpshooter, Survivor, Acrobat, Musician, Storyteller, Thinker,
    }

    public sealed class ShareItem
    {
        public const string OtherKey = "LOCWrapped_Other";
        public ShareItem(string name, TimeSpan time, double fraction) { Name = name; Time = time; Fraction = fraction; }
        public string Name { get; }
        public TimeSpan Time { get; }
        public double Fraction { get; }
    }

    /// <summary>Rhythm, streaks, share-by-category and profile, computed from the period's visible sessions.</summary>
    internal static class Distributions
    {
        private const int TopN = 6;

        private static readonly KeyValuePair<PlayerProfile, Regex>[] ProfileRules =
        {
            // The specific families first: "Action RPG" is an adventure, "Racing" is not a sport.
            Rule(PlayerProfile.Racer, "racing|driving"),
            Rule(PlayerProfile.Athlete, "sport"),
            Rule(PlayerProfile.Fighter, "fight|beat"),
            Rule(PlayerProfile.Sharpshooter, "shoot|fps"),
            Rule(PlayerProfile.Survivor, "horror|survival"),
            Rule(PlayerProfile.Acrobat, "platform"),
            Rule(PlayerProfile.Musician, "music|rhythm"),
            Rule(PlayerProfile.Storyteller, "novel|point|narrative|interactive"),
            Rule(PlayerProfile.Thinker, "puzzle"),
            Rule(PlayerProfile.Adventurer, "rpg|role|adventure|action"),
            Rule(PlayerProfile.Strategist, "strateg|tactic|turn"),
            Rule(PlayerProfile.Competitor, "moba|battle"),
            Rule(PlayerProfile.Builder, "simul|sandbox|build|manage|craft"),
        };

        public static void Fill(WrappedReport r, List<Session> inPeriod, LibraryView lib, CalcOptions o)
        {
            double total = inPeriod.Sum(s => (double)s.Seconds);
            var heat = new double[168];
            var byDay = new Dictionary<DateTime, double>();
            var byMonth = new double[13];
            double night = 0, morning = 0, emulated = 0, known = 0;
            var genres = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            var platforms = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            var sources = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

            foreach (var s in inPeriod)
            {
                var t = s.StartLocal;
                var dayIndex = ((int)t.DayOfWeek - (int)o.FirstDayOfWeek + 7) % 7;
                heat[dayIndex * 24 + t.Hour] += s.Seconds;
                byDay.TryGetValue(t.Date, out var d); byDay[t.Date] = d + s.Seconds;
                byMonth[t.Month] += s.Seconds;
                if (t.Hour < 5) night += s.Seconds;
                else if (t.Hour < 9) morning += s.Seconds;

                var g = lib.Find(s.GameId);
                if (g == null) continue;
                known += s.Seconds;
                if (g.IsEmulated) emulated += s.Seconds;
                Split(genres, g.Genres, s.Seconds);
                Split(platforms, g.Platforms, s.Seconds);
                if (!string.IsNullOrWhiteSpace(g.Source)) Split(sources, new[] { g.Source }, s.Seconds);
            }

            r.Heatmap = heat;
            r.Chronotype = total == 0 ? Chronotype.Balanced
                : night / total > 0.30 ? Chronotype.NightOwl
                : morning / total > 0.20 ? Chronotype.EarlyBird
                : Chronotype.Balanced;
            r.BusiestDay = byDay.Count == 0 ? (DateTime?)null : byDay.OrderByDescending(kv => kv.Value).First().Key;
            r.BusiestMonth = r.Period.Kind != PeriodKind.Year || total == 0 ? (int?)null
                : Enumerable.Range(1, 12).OrderByDescending(m => byMonth[m]).First();
            Streaks(byDay.Keys, out var streak, out var streakStart, out var gap);
            r.LongestStreakDays = streak;
            r.LongestStreakStart = streakStart;
            r.SecondsByDay = byDay;
            r.LongestBreakDays = gap;
            r.Genres = Top(genres);
            r.Platforms = Top(platforms);
            r.Sources = Top(sources);
            r.Profile = Profile(r.Genres, known == 0 ? 0 : emulated / known, r.TopGames.FirstOrDefault()?.Share ?? 0);
        }

        internal static void Split(Dictionary<string, double> into, IEnumerable<string> names, double seconds)
        {
            var list = (names ?? Enumerable.Empty<string>()).Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
            foreach (var n in list)
            {
                into.TryGetValue(n, out var v);
                into[n] = v + seconds / list.Count;
            }
        }

        private static IReadOnlyList<ShareItem> Top(Dictionary<string, double> map)
        {
            var sum = map.Values.Sum();
            if (sum <= 0) return Array.Empty<ShareItem>();
            var ordered = map.OrderByDescending(kv => kv.Value).ToList();
            var items = ordered.Take(TopN).Select(kv => new ShareItem(kv.Key, TimeSpan.FromSeconds(kv.Value), kv.Value / sum)).ToList();
            if (ordered.Count > TopN)
            {
                var rest = ordered.Skip(TopN).Sum(kv => kv.Value);
                items.Add(new ShareItem(ShareItem.OtherKey, TimeSpan.FromSeconds(rest), rest / sum));
            }
            return items;
        }

        private static void Streaks(IEnumerable<DateTime> activeDays, out int streak, out DateTime? streakStart, out int gap)
        {
            streak = 0; gap = 0; streakStart = null;
            var run = 0;
            DateTime? last = null;
            foreach (var day in activeDays.OrderBy(d => d))
            {
                var diff = last.HasValue ? (int)(day - last.Value).TotalDays : 0;
                run = diff == 1 ? run + 1 : 1;
                if (diff > 1) gap = Math.Max(gap, diff - 1);
                if (run > streak) { streak = run; streakStart = day.AddDays(1 - run); }
                last = day;
            }
        }

        private static PlayerProfile Profile(IReadOnlyList<ShareItem> genres, double emulatedShare, double topGameShare)
        {
            if (emulatedShare > 0.5) return PlayerProfile.Retro;
            if (topGameShare > 0.6) return PlayerProfile.Loyal;
            var top = genres.FirstOrDefault(g => g.Name != ShareItem.OtherKey);
            if (top == null || top.Fraction < 0.25) return PlayerProfile.Eclectic;
            foreach (var rule in ProfileRules)
                if (rule.Value.IsMatch(top.Name)) return rule.Key;
            return PlayerProfile.Eclectic;
        }

        private static KeyValuePair<PlayerProfile, Regex> Rule(PlayerProfile p, string pattern) =>
            new KeyValuePair<PlayerProfile, Regex>(p, new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled));
    }
}
