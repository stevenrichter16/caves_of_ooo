using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal bool meleeNorth;

            // From behind, the free arm opens on the left and the right elbow
            // carries the weapon around the hood. The four intermediate keys
            // retain each style's original timing and hand spacing.
            static StrokeKey[] RearPath(StrokeKey[] basePath, Vector3 rest, Vector3 wind,
                Vector3 release, float contact, Vector3 through, Vector3 retract, Vector3 recover)
            {
                StrokeKey Key(int index, Vector3 v)
                {
                    var k = basePath[index];
                    return new StrokeKey(k.Time, v.x, v.y, v.z, k.Spacing, k.Projection);
                }
                return new[]
                {
                    Key(0,rest), Key(1,Vector3.Lerp(rest,wind,.26f)),
                    Key(2,Vector3.Lerp(rest,wind,.83f)), Key(3,wind), Key(4,release),
                    Key(5,new Vector3(0,0,contact)), Key(6,through), Key(7,retract),
                    Key(8,recover), Key(9,Vector3.Lerp(recover,rest,.65f)), Key(10,rest)
                };
            }

            // Use lazy initialization as the side paths live in another partial.
            // Angles are absolute sheet directions. The through-key is the blade
            // offset relative to the receiver, not a second target.
            static class Rear
            {
                internal static readonly StrokeKey[] Knife = RearPath(KnifePath,
                    new(7,12,76),new(9,8,31),new(8,15,71),118,new(0,1,115),new(8,16,99),new(9,11,78));
                internal static readonly StrokeKey[] Sword = RearPath(SabrePath,
                    new(6,11,33),new(7,9,-12),new(8,13,32),108,new(-6,-3,138),new(2,16,149),new(8,15,97));
                internal static readonly StrokeKey[] Glaive = RearPath(SweepPath,
                    new(3,13,48),new(4,10,-16),new(4,14,27),89,new(-8,-3,134),new(-5,14,163),new(-2,15,113));
                internal static readonly StrokeKey[] Club = RearPath(HookPath,
                    new(7,12,64),new(8,9,-18),new(10,15,35),111,new(-1,-1,123),new(9,16,81),new(8,12,39));
                internal static readonly StrokeKey[] Fist = RearPath(CrossPath,
                    new(7,14,78),new(8,11,50),new(8,15,70),94,new(1,1,94),new(7,16,95),new(8,13,86));
                internal static StrokeKey[] Path(MeleeWeaponVisual v) => v.Motion switch
                {
                    MeleeMotion.QuickJab => Knife,
                    MeleeMotion.BladeArc => Sword,
                    MeleeMotion.PolearmSweep => Glaive,
                    MeleeMotion.BluntSwing => Club,
                    _ => Fist
                };
            }
        }
    }
}
