using UnityEngine;
using Bodies = CavesOfOoo.Rendering.PeatWorksFigures.MeleeBodies;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            // These keys use the same planted feet and sleeve sockets as the
            // body atlas. Do not pass through an idle stance between jabs.
            private static int BladePhase(MeleeBeat beat, float time)
            {
                if (beat.Shank) return time switch
                {
                    < .038f => 0, < .090f => 1, < .135f => 2, < .206f => 3,
                    < .236f => 4, < .264f => 5, < .342f => 6, < .436f => 7,
                    < .546f => 8, < .609f => 9, < .68f => 10, < .73f => 11,
                    < .794f => 12, _ => 0
                };
                if (beat.Last && time > beat.Pull)
                {
                    float t = (time - beat.Pull) / (beat.End - beat.Pull);
                    return t < .33f ? 14 : t < .57f ? 15 : t < .8f ? 16 : 0;
                }
                return time switch
                {
                    < .026f => 0, < .055f => 1, < .096f => 2, < .130f => 3,
                    < .209f => 4, < .245f => 5, < .308f => 6, < .348f => 7,
                    < .425f => 8, < .461f => 9, < .557f => 10, < .598f => 11,
                    < .67f => 12, _ => 13
                };
            }

            // Use the target's entry plane and a bent elbow to find a step
            // that works in 16x24 cells, including the long diagonal.
            private Vector2 BladeStep(Vector2 target, MeleeWeaponVisual v, MeleeBeat beat, Vector2 aim, float length)
            {
                int phase = beat.Shank ? 7 : 12;
                var near = Bodies.BladeShoulder(beat.Ability, phase, false, meleeNorth);
                var far = Bodies.BladeShoulder(beat.Ability, phase, true, meleeNorth);
                var spacing = v.IsSpear ? aim * 5 : Vector2.zero;
                float exposed = v.IsSpear ? length - 4 : 2.25f;
                var wrist = target - Feet - aim * exposed + spacing + aim * 2;
                var step = wrist - ReachGrip(wrist, near, far, spacing);
                // Put weight on the front foot even at point-blank range.
                return Vector2.Dot(step, aim) < 1.5f ? aim * 1.5f : step;
            }

            internal void ShortBladeFrame(int x, int y, MeleeWeaponVisual v, MeleeBeat beat, MeleeImpact impact, int facing)
            {
                back.Clear();
                front.Clear();
                lean = crouch = lodgeDepth = thrustDepth = 0;
                moving = false;
                thrustStain = 0;
                meleeNorth = impact.North;
                float time = Mathf.Lerp(beat.Start, beat.End, beat.Progress);
                meleePhase = BladePhase(beat, time);
                strike = time >= beat.Drive && time < beat.Clear;
                var target = new Vector2(x, y);
                var line = target - Feet - Vector2.up * 11;
                float bearing = meleeNorth ? 108 : Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                float broadside = Mathf.Abs(impact.Direction.x);
                float pitch = beat.Shank ? 26 : beat.Index == 0 ? 10 : beat.Index == 1 ? -24 : 18;
                float tilt = v.IsSpear ? .48f : 1;
                float aim = bearing + tilt * (meleeNorth ? pitch * .32f : pitch * broadside);
                var approach = Rotate(Vector2.right, aim);
                var across = new Vector2(-approach.y, approach.x);
                var attackLine = Rotate(Vector2.right, bearing);

                // First point goes low, second returns from above, final one
                // comes through the middle. Follow the rising ribs on Shank.
                float lane = beat.Shank ? -1 : beat.Index == 0 ? -2 : beat.Index == 1 ? 2 : 0;
                var mark = target + new Vector2(0, lane * broadside);
                var entry = mark + new Vector2(impact.Shift.x * facing, impact.Shift.y);
                float length = MeleeBeat.WeaponLength(v, impact.Direction, meleeNorth);
                float wind = beat.Index > 0 ? 1 : beat.At(beat.Start, beat.Drive);
                float drive = Mathf.InverseLerp(beat.Drive, beat.Contact, time);
                float stab = drive * (.27f + .73f * drive);
                float recoil = beat.At(beat.Pull, beat.Last ? beat.Clear + .038f : beat.End);
                float guard = beat.Last ? beat.At(beat.Clear + .038f, beat.End) : 0;
                float plant = Smooth(beat.Shank ? .165f : .043f, beat.Shank ? .285f : .155f, time)
                    * (1 - (beat.Last ? beat.At(beat.Pull, beat.End - .022f) : 0));
                Vector2 step = BladeStep(target, v, beat, attackLine, length);
                float coil = (beat.Shank ? 2 : 1) * wind * (1 - drive) * (beat.Index == 0 ? 1 : 0);
                var basePoint = Feet + step * plant - attackLine * coil;

                // Keep the off-hand high to check the defender. Sweep the
                // knife back past the hip, with a higher catch on beat two.
                Vector2 ready = meleeNorth ? new Vector2(7, 11) : new Vector2(3, 11);
                Vector2 low = meleeNorth ? new Vector2(9, 7) : new Vector2(-6, 6);
                Vector2 high = meleeNorth ? new Vector2(9, 15) : new Vector2(0, 17);
                Vector2 load = beat.Index == 1 ? high : low;
                Vector2 check = beat.Last ? (meleeNorth ? new Vector2(9, 10) : new Vector2(-4, 9))
                    : beat.Index == 0 ? high : low;
                if (v.IsSpear && !meleeNorth)
                {
                    ready.x -= 6;
                    load.x -= 2;
                    check.x -= 2;
                }

                float guardAngle = meleeNorth ? 70 : 28;
                float lowAngle = meleeNorth ? 52 : -9;
                float highAngle = meleeNorth ? 122 : -36;
                float angle = Mathf.LerpAngle(guardAngle, beat.Index == 1 ? highAngle : lowAngle, wind);
                float snap = Smooth(beat.Drive - .018f, beat.Contact - .006f, time);
                angle = Mathf.LerpAngle(angle, aim, snap);
                if (beat.Shank && beat.Hit) angle -= 12 * tilt * beat.At(beat.Stop, beat.Pull);
                float returnAngle = beat.Last ? (meleeNorth ? 54 : -12) : beat.Index == 0 ? highAngle : lowAngle;
                angle = Mathf.LerpAngle(angle, returnAngle, Smooth(beat.Pull, beat.Last ? beat.Clear + .04f : beat.End, time));
                angle = Mathf.LerpAngle(angle, guardAngle, guard);
                var axis = Rotate(Vector2.right, angle);

                float depth = impact.Depth;
                if (!beat.Hit && !beat.Blocked)
                {
                    // Carry a miss past the near shoulder with the full point
                    // visible. No hit stop, stain, or contact spark.
                    entry += across * 4;
                    depth = 3.5f * beat.At(beat.Contact, beat.Stop);
                    recoil = beat.At(beat.Stop, beat.Last ? beat.Clear + .038f : beat.End);
                }
                if (beat.Blocked) recoil = beat.At(beat.Contact, beat.Last ? beat.Clear + .038f : beat.End);
                Vector2 rest = Vector2.Lerp(ready, load, wind);
                float planted = stab * (1 - recoil);
                float spacing = v.IsSpear ? Mathf.Lerp(7, 5, planted) : 0;
                Vector2 span = spacing * axis;
                var sockets = Bodies.BladeShoulder(beat.Ability, meleePhase, false, meleeNorth);
                var other = Bodies.BladeShoulder(beat.Ability, meleePhase, true, meleeNorth);
                var inserted = entry - axis * (length - depth);
                // On a diagonal, close any last gap with a foot adjustment.
                // The arm segments never stretch to make the blade connect.
                if (planted > 0)
                {
                    var request = inserted + span - basePoint;
                    var correction = request - ReachGrip(request, sockets, other, span);
                    basePoint += correction * planted;
                }
                actorX = R(basePoint.x);
                actorY = R(basePoint.y);
                var pivot = new Vector2(actorX, actorY);
                shoulder = pivot + sockets;
                farShoulder = pivot + other;
                var wrist = Vector2.Lerp(pivot + rest, inserted, stab);
                wrist = Vector2.Lerp(wrist, pivot + check, recoil);
                wrist = Vector2.Lerp(wrist, pivot + ready, guard);
                meleeHand = ReachGrip(wrist + span, shoulder, farShoulder, span) - span;
                farHand = v.IsSpear ? meleeHand + span : farShoulder + (meleeNorth
                    ? new Vector2(-2 - plant * 2, 2 - 4 * planted)
                    : new Vector2(4 - 5 * planted, 3 - 6 * planted));
                meleeEdge = meleeHand + axis * length;
                meleeElbow = ElbowAt(shoulder, meleeHand, true, v.IsSpear);
                farElbow = ElbowAt(farShoulder, farHand, false, v.IsSpear);
                if (beat.Hit)
                {
                    thrustDepth = Mathf.Clamp(Vector2.Dot(meleeEdge - entry, axis), 0, depth);
                    if (time >= beat.Pull && impact.Material == ThrustMaterial.Flesh) thrustStain = impact.Stain;
                }

                DrawSleeve(back, farShoulder, farElbow, farHand, false);
                if (!v.IsSpear) Gauntlet(back, farHand, 45, false, false);
                DrawSleeve(meleeNorth && v.IsSpear ? back : front, shoulder, meleeElbow, meleeHand, true);
                BladeWake(beat, v, axis, time);
                var grip = v.IsSpear ? farHand : meleeHand;
                float butt = v.IsSpear ? v.Length + 10 - (length - spacing) : 3.5f;
                PaintMeleeWeapon(v, grip, angle, length - spacing, butt, beat.Progress);
                if (v.IsSpear) Gauntlet(meleeNorth ? back : front, farHand, angle, false, false);
                Gauntlet(front, meleeHand, angle, true, false);
                if ((beat.Hit || beat.Blocked) && time >= beat.Contact)
                {
                    StrikeBurst(mark, approach, impact, beat.Heavy ? 7 : 4);
                    ThrustDebris(impact, mark, entry, approach);
                    if (beat.Hit && v.Element != MeleeElement.None) ThrustElement(v, impact, mark, facing);
                }
                back.Flush();
                front.Flush();
            }

            private void BladeWake(MeleeBeat beat, MeleeWeaponVisual v, Vector2 axis, float time)
            {
                var normal = new Vector2(-axis.y, axis.x);
                // A single bevel glint at full draw, then two unequal slivers
                // of reflected light following the direction of the drive.
                if (beat.Shank || beat.Ability == CavesOfOoo.Core.MeleeAbility.Backstab)
                {
                    float glint = Mathf.Clamp01(1 - Mathf.Abs(time - beat.Drive + .015f) / .045f);
                    if (glint > 0)
                    {
                        int x = R(meleeEdge.x), y = R(meleeEdge.y), h = R(glint * 3);
                        front.Line(x, y-h, x, y+h, White, 1, R(glint * 230));
                        front.Line(x-h, y, x+h, y, GoldLight, 1, R(glint * 205));
                    }
                }
                if (time < beat.Drive || time > beat.Contact + .033f) return;
                float flare = beat.At(beat.Drive, beat.Contact) * (1 - beat.At(beat.Contact, beat.Contact + .033f));
                for (int side = -1; side <= 1; side += 2)
                {
                    var tip = meleeEdge - axis * (2 + thrustDepth) + normal * (side == 1 ? 2 : -3);
                    var tail = tip - axis * (side == 1 ? 10 : 6) * flare;
                    front.Line(R(tail.x), R(tail.y), R(tip.x), R(tip.y), v.TrailColor, 1, R(185 * flare));
                }
            }
        }
    }
}
