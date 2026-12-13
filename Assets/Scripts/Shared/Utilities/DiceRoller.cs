using System;
using System.Text.RegularExpressions;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Parses and rolls dice expressions like "1d4", "2d6+3", "1d8-1".
    /// Faithful to Qud's dice notation. Seedable RNG for deterministic tests.
    /// </summary>
    public static class DiceRoller
    {
        private static readonly Regex DicePattern = new Regex(
            @"^(\d+)d(\d+)([+-]\d+)?$",
            RegexOptions.Compiled);

        /// <summary>
        /// Roll a dice expression string. Returns the total.
        /// Format: NdS[+/-M] where N=count, S=sides, M=modifier.
        /// </summary>
        public static int Roll(string expression, Random rng)
        {
            if (string.IsNullOrEmpty(expression))
                return 0;

            var match = DicePattern.Match(expression.Trim());
            if (!match.Success)
                return 0;

            int count = int.Parse(match.Groups[1].Value);
            int sides = int.Parse(match.Groups[2].Value);
            int modifier = 0;
            if (match.Groups[3].Success)
                modifier = int.Parse(match.Groups[3].Value);

            int total = modifier;
            for (int i = 0; i < count; i++)
                total += rng.Next(1, sides + 1);

            return total;
        }

        /// <summary>
        /// Roll a single die: 1 to sides inclusive.
        /// </summary>
        public static int Roll(int sides, Random rng)
        {
            return rng.Next(1, sides + 1);
        }

        // Bounds shared by healing previews and actions that spend a finite serving.
        internal static bool TryGetHealingRange(string expression, out int minimum, out int maximum)
        {
            var (count, sides, modifier) = Parse(expression);
            long low = (long)count + modifier;
            long high = (long)count * sides + modifier;
            minimum = maximum = 0;
            if (count is <= 0 or > 100 || sides <= 0 || sides == int.MaxValue || low <= 0 || high > int.MaxValue / 2)
                return false;
            minimum = (int)low;
            maximum = (int)high;
            return true;
        }

        /// <summary>
        /// Parse a dice expression into its components.
        /// Returns (count, sides, modifier). Returns (0,0,0) if invalid.
        /// </summary>
        public static (int count, int sides, int modifier) Parse(string expression)
        {
            if (string.IsNullOrEmpty(expression))
                return (0, 0, 0);

            var match = DicePattern.Match(expression.Trim());
            int modifier = 0;
            if (!match.Success || !int.TryParse(match.Groups[1].Value, out int count)
                || !int.TryParse(match.Groups[2].Value, out int sides)
                || (match.Groups[3].Success && !int.TryParse(match.Groups[3].Value, out modifier)))
                return (0, 0, 0);

            return (count, sides, modifier);
        }
    }
}