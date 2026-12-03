using System;
using System.Collections.Generic;
using System.Linq;

namespace PlayniteWrapped.Data
{
    public static class AchievementSources
    {
        /// <summary>Per game, PlayniteAchievements wins; SuccessStory only fills games PlayniteAchievements does not know.</summary>
        public static AchievementData Merge(AchievementData pa, AchievementData ss)
        {
            var known = new HashSet<Guid>(pa.TotalByGame.Keys);
            foreach (var u in pa.Unlocks) known.Add(u.GameId);

            var unlocks = pa.Unlocks.Concat(ss.Unlocks.Where(u => !known.Contains(u.GameId))).ToList();
            var totals = pa.TotalByGame.ToDictionary(kv => kv.Key, kv => kv.Value);
            foreach (var kv in ss.TotalByGame)
                if (!known.Contains(kv.Key)) totals[kv.Key] = kv.Value;
            return new AchievementData(unlocks, totals);
        }
    }
}
