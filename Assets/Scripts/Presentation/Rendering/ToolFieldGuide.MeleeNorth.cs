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
                internal static readonly StrokeKey[] Needle = RearPath(NeedlePath,
                    new(7,13,72),new(9,10,39),new(9,14,69),112,new(0,0,112),new(8,12,98),new(9,12,65));
                internal static readonly StrokeKey[] Spine = RearPath(SpinePath,
                    new(7,11,59),new(9,8,-15),new(10,11,21),118,new(0,0,127),new(6,16,147),new(8,12,103));
                internal static readonly StrokeKey[] Glaive = RearPath(SweepPath,
                    new(4,14,51),new(5,10,-62),new(7,12,-45),89,new(-9,-2,162),new(-4,14,170),new(-1,16,124));
                internal static readonly StrokeKey[] Club = RearPath(ClubPath,
                    new(7,12,64),new(9,11,-43),new(10,16,-11),111,new(3,-3,95),new(10,16,61),new(8,12,32));
                internal static readonly StrokeKey[] Pipe = RearPath(PipePath,
                    new(7,11,49),new(9,9,-78),new(10,11,-51),111,new(3,-3,91),new(10,14,82),new(8,10,17));
                internal static readonly StrokeKey[] Rake = RearPath(RakePath,
                    new(7,11,67),new(10,9,-17),new(9,13,35),103,new(-6,-6,132),new(5,10,114),new(8,11,65));
                internal static readonly StrokeKey[] Fist = RearPath(CrossPath,
                    new(7,14,78),new(10,8,8),new(10,10,34),94,new(0,0,94),new(7,14,95),new(8,13,86));

                internal static StrokeKey[] Path(MeleeWeaponVisual v) => v.Geometry switch
                {
                    MeleeGeometry.Dagger => Knife,
                    MeleeGeometry.Stiletto => Needle,
                    MeleeGeometry.ChoirSpine => Spine,
                    MeleeGeometry.Glaive => Glaive,
                    MeleeGeometry.Cudgel => Club,
                    MeleeGeometry.Pipe => Pipe,
                    MeleeGeometry.SaltRake => Rake,
                    _ => Fist
                };
            }
        }
    }
}
