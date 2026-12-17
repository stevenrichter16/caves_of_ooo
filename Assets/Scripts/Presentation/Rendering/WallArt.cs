using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal static class WallArt
    {
        // Read the live fraction without rounding half-hit-points up. The first
        // strike always shows, even if it skips several stages in one blow.
        internal static int DamageStage(DestructiblePart wall)
        {
            long hp=wall.HP, max=wall.MaxHP;
            if(max<=0 || hp>=max) return 0;
            if(hp*10<=max) return 5;
            if(hp*4<=max) return 4;
            if(hp*2<=max) return 3;
            return hp*4<=max*3 ? 2 : 1;
        }
    }
}
