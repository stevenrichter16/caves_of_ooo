using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// What a steady mind is worth (Docs/SYSTEMIC-DEPTH.md §S53): the wait before an ability can be used again, and whatever clouds the mind (confusion, sleep, a spell's calm, being shaken),
    /// are shorter for it. The same goes for whoever has the attribute, so a guardian told to stand is hard to talk down. Ten is ordinary, and below ten nothing is worse.
    ///
    /// <para>A few percent of a short wait is less than a turn, so what is left over is kept for the next time, the way practice does it (<see cref="CombatMomentum.Cast"/>).</para>
    /// </summary>
    public static class Willpower
    {
        public const string Attribute = "Willpower";
        public const int Ordinary = 10, PercentPerPoint = 5, MostPercent = 75;
        /// <summary>What the creature lessons call it.</summary>
        public const string Habit = "willed";
        const string Credit = "Willpower.Credit";

        public static string Promise => "A steady mind. Each point above " + Ordinary + " makes every ability ready again " + PercentPerPoint
            + "% sooner, and confusion, sleep and the like pass " + PercentPerPoint + "% sooner.";

        /// <summary>How much sooner, in percent.</summary>
        public static int Percent(Entity who)
            => who == null ? 0 : Math.Max(0, Math.Min(MostPercent, (who.GetStatValue(Attribute, Ordinary) - Ordinary) * PercentPerPoint));

        /// <summary>Never less than one turn, and never an end to what has none.</summary>
        public static int Shorten(Entity who, int turns)
        {
            int percent = Percent(who);
            if (percent == 0 || turns <= 1) return turns;
            long off = Math.Max(0, Math.Min(99, who.GetIntProperty(Credit))) + (long)percent * turns;
            who.SetIntProperty(Credit, (int)(off % 100), removeIfZero: true);
            return Math.Max(1, turns - (int)(off / 100));
        }

        /// <summary>How long until this one can do that again.</summary>
        internal static int Recover(Entity who, string what, int turns) => Told("skill", "RecoveryShortened", who, who, what, turns);

        /// <summary>How long something that clouds the mind holds this one.</summary>
        internal static int Resist(Entity who, string what, int turns, Entity source) => Told("effect", "WillShortened", who, source, what, turns);

        static int Told(string category, string kind, Entity who, Entity source, string what, int turns)
        {
            int left = Shorten(who, turns);
            if (left < turns && Diag.IsChannelEnabled(category))
                Diag.Record(category: category, kind: kind, actor: source, target: who, payload: new { what, turns, left, percent = Percent(who) });
            return left;
        }

        /// <summary>Did it run its course in a mind that cut it short? What was cured, or ended by a blow, is nobody's will.</summary>
        internal static bool ShookOff(Entity who, Effect effect) => effect.LastRemovalCause == Effect.CAUSE_DURATION_EXPIRED && Percent(who) > 0;

        /// <summary>Whoever sees it shaken off knows that about the kind.</summary>
        internal static void Show(Entity who) => CreatureLessons.LearnHabit(who, who.SpatialZone, Habit)?.Tell();
    }
}
