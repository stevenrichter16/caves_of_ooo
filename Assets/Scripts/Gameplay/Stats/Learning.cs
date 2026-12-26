using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// What a quick mind is worth (Docs/SYSTEMIC-DEPTH.md §S53): more skill points from the same levels, and more experience from whatever is worked out along the way
    /// (<see cref="LevelingSystem.AwardLessonXP"/>). Ten is ordinary, and below ten nothing is worse.
    /// </summary>
    public static class Learning
    {
        public const string Attribute = "Intelligence";
        /// <summary>A point above ordinary earns one skill point in this many levels.</summary>
        public const int Ordinary = 10, LevelsPerPoint = 10, PercentPerPoint = 10;
        const string PaidKey = "Learning.SkillPointsPaid";

        public static string Promise => "Learning. Each point above " + Ordinary + " earns an extra skill point for every " + LevelsPerPoint + " levels, the ones behind you included, and "
            + PercentPerPoint + "% more experience from whatever you work out for yourself.";

        /// <summary>Extra skill points earned by a mind this quick on the way to this level.</summary>
        public static int SkillPointsDue(int intelligence, int level) => Math.Max(0, intelligence - Ordinary) * Math.Max(0, level - 1) / LevelsPerPoint;

        /// <summary>Extra skill points had so far.</summary>
        public static int Paid(Entity who) => who?.GetIntProperty(PaidKey) ?? 0;

        /// <summary>Pays whatever is owed and not yet paid, so it comes to the same whether the attribute or the level came first. The points paid.</summary>
        public static int PayPoints(Entity who)
        {
            var points = who?.GetStat("SP"); if (points == null) return 0;
            int intelligence = who.GetStat(Attribute)?.BaseValue ?? Ordinary, level = who.GetStatValue("Level", 1), owed = SkillPointsDue(intelligence, level) - Paid(who);
            if (owed <= 0) return 0;
            points.BaseValue += owed; who.SetIntProperty(PaidKey, Paid(who) + owed);
            if (Diag.IsChannelEnabled("progression")) Diag.Record(category: "progression", kind: "SkillPointsLearned", actor: who, payload: new { points = owed, intelligence, level });
            return owed;
        }

        /// <summary>How much more, in percent, this one gets out of working something out.</summary>
        public static int Percent(Entity who) => who == null ? 0 : Math.Max(0, who.GetStatValue(Attribute, Ordinary) - Ordinary) * PercentPerPoint;

        /// <summary>What a lesson worth this much is worth to this one, to the nearest point.</summary>
        public static int Worth(Entity learner, int xp) => (int)(((long)xp * (100 + Percent(learner)) + 50) / 100);
    }
}
