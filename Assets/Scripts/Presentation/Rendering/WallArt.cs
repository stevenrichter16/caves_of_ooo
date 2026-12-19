using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal static class WallArt
    {
        internal static int DamageStage(DestructiblePart wall)
            => DestructiblePart.DamageBand(wall.HP,wall.MaxHP);
    }
}
