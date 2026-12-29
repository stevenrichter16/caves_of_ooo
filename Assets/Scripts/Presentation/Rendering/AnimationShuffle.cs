using System;

namespace CavesOfOoo.Rendering
{
    // Draw each take once. The first draw after a shuffle excludes the
    // previous last take. Use a separate random stream per animation set.
    internal sealed class AnimationShuffle
    {
        private readonly Random random;
        private readonly int[] order;
        private int cursor;
        private bool dealt;

        internal AnimationShuffle(int seed, int count)
        {
            random = new Random(seed);
            order = new int[count];
            for (int i = 0; i < count; ++i) order[i] = i;
            cursor = count;
        }

        internal int Next()
        {
            if (cursor == order.Length)
            {
                int first = random.Next(dealt ? order.Length - 1 : order.Length);
                (order[0], order[first]) = (order[first], order[0]);
                for (int i = order.Length - 1; i > 1; --i)
                {
                    int other = 1 + random.Next(i);
                    (order[i], order[other]) = (order[other], order[i]);
                }
                cursor = 0;
                dealt = true;
            }
            return order[cursor++];
        }
    }
}
