using System;
using System.Collections.Generic;

namespace CavesOfOoo.Rendering
{
    // Separate from combat RNG and from the pooled bodies. For each cause of
    // death, deal every take before reshuffling. Exclude the previous
    // last version from the first draw of the new set.
    internal sealed class DeathVariants
    {
        private readonly int seed;
        private readonly Dictionary<DeathStyle, AnimationShuffle> bags = new();
        private AnimationShuffle humanoidFire;

        private readonly Random spacing;
        private int untilKnot;

        internal DeathVariants(int seed)
        {
            this.seed = seed;
            spacing = new Random(unchecked(seed ^ 0x36E08AF9));
            untilKnot = spacing.Next(1, 6);
        }

        // A rare unbinding punctuates ordinary physical deaths without
        // consuming the next weapon variation or rolling combat randomness.
        internal bool UnravelNext()
        {
            if (--untilKnot > 0) return false;
            untilKnot = spacing.Next(4, 7);
            return true;
        }

        internal static int Count(DeathStyle style) => style is DeathStyle.Poison or DeathStyle.Dissolve ? 10 : 3;

        internal int Next(DeathStyle style)
        {
            if (!bags.TryGetValue(style, out var bag))
                bags[style] = bag = new AnimationShuffle(unchecked(seed + (int)style * 7919), Count(style));
            return bag.Next();
        }

        internal PyreTake NextHumanFire() =>
            (PyreTake)(1 + (humanoidFire ??= new AnimationShuffle(seed ^ 0x13fe42ad, (int)PyreTake.Source)).Next());
    }
}
