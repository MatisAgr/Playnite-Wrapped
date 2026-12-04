using System;
using System.Collections.Generic;

namespace PlayniteWrapped.Stats
{
    public sealed class FunFact
    {
        /// <summary>Localization suffix: LOCWrapped_Fact_{Key}.</summary>
        public string Key { get; set; }
        public double Value { get; set; }
        /// <summary>Value is a 0..1 share shown as a percentage.</summary>
        public bool IsFraction { get; set; }
    }

    /// <summary>Everyday comparisons for a playtime. Only facts that read well are returned.</summary>
    public static class FunFacts
    {
        // Hours that one unit of each comparison lasts.
        private static readonly KeyValuePair<string, double>[] Counts =
        {
            U("Films", 2),
            U("Moon", 72),              // Apollo 11 reached the Moon in about three days
            U("ParisNewYork", 8),
            U("Marathons", 4.5),
            U("Football", 1.5),
            U("Songs", 3.5 / 60),
            U("LordOfTheRings", 11.4),  // extended trilogy
            U("IssOrbits", 92.0 / 60),
            U("Sunlight", 8.3 / 60),     // light from the Sun reaches Earth in 8.3 minutes
            U("WorkDays", 7),
            U("Episodes", 0.75),
            U("Naps", 20.0 / 60),
            U("Nights", 8),
            U("Books", 6),              // a 300-page novel
            U("TransSiberian", 166),    // Moscow to Vladivostok, about 6 days 22 h
            U("TourDeFrance", 82),      // the winner's total time, give or take
            U("ParisMarseille", 3.2),   // by high-speed train
            U("Eggs", 3.0 / 60),        // soft-boiled
            U("Heartbeats", 1.0 / 4200), // about 70 beats a minute
            U("Titanic", 3.25),
        };

        private static KeyValuePair<string, double> U(string key, double hours) => new KeyValuePair<string, double>(key, hours);

        private const double WalkingKmh = 5, EarthCircumferenceKm = 40075;

        public static IReadOnlyList<FunFact> For(TimeSpan total, Period period)
        {
            var facts = new List<FunFact>();
            var h = total.TotalHours;
            if (h <= 0) return facts;

            // From 2 up: the texts are plural ("1 trajets" reads wrong in every language).
            foreach (var c in Counts)
                if (h / c.Value >= 2) facts.Add(new FunFact { Key = c.Key, Value = h / c.Value });

            AddFraction(facts, "PeriodShare", total.TotalDays / period.Days);
            AddFraction(facts, "WalkAroundEarth", h * WalkingKmh / EarthCircumferenceKm);
            return facts;
        }

        private static void AddFraction(List<FunFact> facts, string key, double share)
        {
            if (share >= 0.01) facts.Add(new FunFact { Key = key, Value = share, IsFraction = true });
        }
    }
}
