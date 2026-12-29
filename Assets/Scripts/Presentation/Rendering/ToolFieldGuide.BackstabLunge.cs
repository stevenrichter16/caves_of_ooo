using CavesOfOoo.Core;
using UnityEngine;
using Bodies = CavesOfOoo.Rendering.PeatWorksFigures.MeleeBodies;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            // The knife is caught high over the shoulder. Only the flank
            // follow-up drives the elbow down a second time, without a redraw.
            static int BackstabPose(float t, bool flank) => t switch
            {
                < .034f => 0, < .083f => 1, < .124f => 2, < .163f => 3,
                < .217f => 4, < .262f => 5, < .294f => 6, < .354f => 7,
                < .441f => 8, < .496f => 9, < .555f => flank ? 10 : 9,
                < .620f => 11, < .677f => 12, < .739f => 13, < .791f => 14,
                < .885f => 15, _ => 0
            };

            static int LungePose(float t) => t switch
            {
                < .033f => 0, < .070f => 1, < .115f => 2, < .174f => 3,
                < .210f => 4, < .249f => 5, < .285f => 6, < .348f => 7,
                < .423f => 8, < .518f => 9, < .576f => 10, < .624f => 11,
                < .678f => 12, < .731f => 13, < .792f => 14, < .842f => 15,
                _ => 0
            };

            internal void BackstabOrLungeFrame(int x, int y, MeleeWeaponVisual v, MeleeBeat beat,
                MeleeImpact impact, int facing)
            {
                back.Clear();
                front.Clear();
                lean = crouch = lodgeDepth = thrustDepth = 0;
                moving = false;
                thrustStain = 0;
                meleeNorth = impact.North;
                bool lunge = beat.Ability == MeleeAbility.Lunge;
                bool heavy = v.Geometry == MeleeGeometry.Greatsword;
                bool paired = heavy || v.IsSpear;
                float t = beat.Progress * beat.Duration;
                meleePhase = lunge ? LungePose(t) : BackstabPose(t, beat.Flank);
                strike = t >= beat.Drive && t < beat.Clear;

                // Keep the steel the same length from guard through extraction.
                // Select the near shoulder for the knife and the ribs for a lunge.
                var line = new Vector2(impact.Direction.x * facing, impact.Direction.y);
                var mark = new Vector2(x, y + (lunge ? 0 : R(2 * line.x)));
                var entry = mark + new Vector2(impact.Shift.x * facing, impact.Shift.y);
                float bearing = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                float aim = meleeNorth ? lunge ? 103 : 126
                    : lunge ? bearing : bearing - (v.IsSpear ? 22 : 54) * line.x;
                var axis = Rotate(Vector2.right, aim);
                float length = lunge ? v.Length + 2 * Mathf.Abs(line.y)
                    : MeleeBeat.WeaponLength(v, impact.Direction, meleeNorth);
                float separation = v.IsSpear ? 5 : heavy ? 3.25f : 0;
                float load = beat.At(.024f, beat.Drive - .035f);
                float drive = Mathf.InverseLerp(beat.Drive, beat.Contact, t);
                float push = drive * (.28f + .72f * drive);
                float recovery = beat.At(beat.Clear + .024f, beat.End - .012f);
                float release = beat.Blocked ? beat.Contact : beat.Hit ? beat.Pull : beat.Stop;
                float pull = beat.At(release, beat.Clear + .03f);
                float force = push * (1 - pull);
                float twist = beat.Flank ? beat.At(MeleeBeat.FlankTime - .018f, MeleeBeat.FlankTime + .054f) : 0;

                // The far hand holds the grip below the guard on long weapons.
                // Solve the deepest position once in pose space, leaving an
                // elbow bend. Only the presented sprite and shadow advance.
                var near = Bodies.BladeShoulder(beat.Ability, 8, false, meleeNorth);
                var far = Bodies.BladeShoulder(beat.Ability, 8, true, meleeNorth);
                float seat = lunge ? Mathf.Min(5.5f, v.Length * .41f) : v.IsSpear ? 4 : length - 2.25f;
                var brace = mark - Feet - axis * (length - seat) + line * (lunge ? 3.75f : 1.7f);
                var step = brace - ReachGrip(brace, near, far, axis * separation);
                if (Vector2.Dot(step, line) < 0) step = Vector2.zero;
                float plant = beat.At(beat.Drive - .044f, beat.Contact + .029f)
                    * (1 - beat.At(beat.Pull + .012f, beat.End - .058f));
                float coil = load * (1 - drive);
                var origin = Feet + step * plant - line * ((lunge ? 2.5f : 1.25f) * coil);

                // The sword leaves the hip point-first. The knife comes up in
                // a reverse grip and turns around the buried tip at contact.
                float guard = meleeNorth ? 66 : lunge ? 66 : -27;
                float wind = meleeNorth ? lunge ? 73 : 35 : lunge ? 7 : v.IsSpear ? 21 : -80;
                float angle = Mathf.LerpAngle(guard, wind, load);
                angle = Mathf.LerpAngle(angle, aim, Smooth(beat.Drive - .026f, beat.Contact - .012f, t));
                angle += (meleeNorth ? -1 : 1) * twist * (v.IsSpear ? 9 : 24);
                float check = meleeNorth ? 54 : lunge ? 28 : -18;
                angle = Mathf.LerpAngle(angle, check, beat.At(beat.Hit ? beat.Clear - .038f : release, beat.Clear + .07f));
                angle = Mathf.LerpAngle(angle, guard, recovery);
                var along = Rotate(Vector2.right, angle);
                var span = along * separation;
                var point = entry + along * impact.Depth;
                if (!beat.Hit && !beat.Blocked)
                {
                    // Let a miss run through beside the near shoulder.
                    point += new Vector2(-axis.y, axis.x) * 5 + axis * (3 * beat.At(beat.Contact, beat.Stop));
                }
                var grip = point - along * length;
                near = Bodies.BladeShoulder(beat.Ability, meleePhase, false, meleeNorth);
                far = Bodies.BladeShoulder(beat.Ability, meleePhase, true, meleeNorth);
                var request = grip - origin;
                origin += (request - ReachGrip(request, near, far, span)) * force;
                actorX = R(origin.x);
                actorY = R(origin.y);
                var pivot = new Vector2(actorX, actorY);
                shoulder = pivot + near;
                farShoulder = pivot + far;

                var ready = meleeNorth ? new Vector2(7, 12) : new Vector2(2, lunge ? 12 : 9);
                var wound = meleeNorth ? new Vector2(9, lunge ? 7 : 18)
                    : lunge ? new Vector2(-6, 9) : v.IsSpear ? new Vector2(-4, 19) : new Vector2(-10, 20);
                var drawn = meleeNorth ? new Vector2(9, lunge ? 9 : 15)
                    : lunge ? new Vector2(-4, 11) : new Vector2(0, 18);
                var wrist = Vector2.Lerp(ready, wound, load);
                if (!lunge && !meleeNorth) wrist.x -= 4 * Mathf.Sin(load * Mathf.PI);
                wrist = Vector2.Lerp(pivot + wrist, grip, push);
                if (!lunge && !meleeNorth) wrist.y += 5 * Mathf.Sin(push * Mathf.PI);
                wrist = Vector2.Lerp(wrist, pivot + drawn, pull);
                wrist = Vector2.Lerp(wrist, pivot + ready, recovery);
                var lead = ReachGrip(wrist, shoulder, farShoulder, span);
                meleeHand = lead - span;
                meleeEdge = lead + along * length;
                var free = meleeNorth ? new Vector2(-3, 1) : new Vector2(4, 2);
                var reach = lunge ? new Vector2(-7, -2) : meleeNorth ? new Vector2(-2, 5) : new Vector2(4, 1);
                farHand = paired ? lead : farShoulder + Vector2.Lerp(free, reach, plant);
                meleeElbow = ElbowAt(shoulder, meleeHand, true, paired || lunge);
                farElbow = ElbowAt(farShoulder, farHand, false, paired);
                if (beat.Hit)
                {
                    thrustDepth = Mathf.Clamp(Vector2.Dot(meleeEdge - entry, along), 0, impact.Depth);
                    if (t >= beat.Pull && impact.Material == ThrustMaterial.Flesh) thrustStain = impact.Stain;
                }

                DrawSleeve(back, farShoulder, farElbow, farHand, false);
                if (!paired) Gauntlet(back, farHand, 45, false, false);
                var arm = meleeNorth && paired ? back : front;
                DrawSleeve(arm, shoulder, meleeElbow, meleeHand, true);
                BladeWake(beat, v, along, t);
                if (lunge) LungeTrail(v, beat, line, step, t);
                float butt = v.IsSpear ? v.Length + 10 - length : heavy ? 5.5f : 3.5f;
                PaintMeleeWeapon(v, lead, angle, length, butt, beat.Progress, pointFirst: true);
                if (paired) Gauntlet(arm, farHand, angle, false, false);
                Gauntlet(arm, meleeHand, angle, true, false);

                if ((beat.Hit || beat.Blocked) && t >= beat.Contact)
                {
                    StrikeBurst(mark, axis, impact, lunge ? 10 : 6);
                    if (beat.Hit && impact.Material == ThrustMaterial.Flesh)
                    {
                        if (lunge) SwordBlood(impact, mark, entry, new Vector2(-axis.y, axis.x), axis, facing);
                        else KnifeBlood(impact, mark, entry, facing);
                    }
                    else ThrustDebris(impact, mark, entry, axis);
                    if (beat.Hit && v.Element != MeleeElement.None) ThrustElement(v, impact, mark, facing);
                }
                back.Flush();
                front.Flush();
            }

            private void LungeTrail(MeleeWeaponVisual v, MeleeBeat beat, Vector2 line, Vector2 step, float time)
            {
                if (time < beat.Drive || time >= beat.Stop) return;
                // Two short reflections peel away from the moving point. A
                // scuff remains at the launch foot on the longer step.
                var across = new Vector2(-line.y, line.x);
                float speed = beat.At(beat.Drive, beat.Contact) * (1 - beat.At(beat.Contact, beat.Stop));
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var tip = meleeHand + across * (sign * 3);
                    var tail = tip - line * (speed * (sign == 1 ? 12 : 8));
                    back.Line(R(tail.x), R(tail.y), R(tip.x), R(tip.y), v.TrailColor, 1, R(165 * speed));
                }
                if (step.sqrMagnitude < 16) return;
                float age = Mathf.InverseLerp(beat.Drive, beat.Stop, time);
                for (int i = -2; i <= 2; i++)
                {
                    var p = Feet - line * (age * (6 + i)) + across * (i * age * 2);
                    p.y += 1 + (4 - Mathf.Abs(i)) * Mathf.Sin(age * Mathf.PI);
                    back.Dot(R(p.x), R(p.y), i % 2 == 0 ? Tan : GoldLight, R(220 * (1 - age)));
                }
            }
        }
    }
}
