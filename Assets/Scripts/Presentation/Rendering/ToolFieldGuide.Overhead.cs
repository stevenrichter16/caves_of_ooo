using UnityEngine;
using Hatchet = CavesOfOoo.Rendering.PeatWorksFigures.HatchetBodies;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal MeleeTargetBody contactSurface;
            private float lodgeDepth;

            // The last sharpened pixel sits below the haft, not at its centre.
            static float HeadOffset(MeleeWeaponVisual v) => v.Geometry switch
            {
                MeleeGeometry.Greatsword => 1,
                MeleeGeometry.Cleaver => 2,
                _ => 3
            };

            // Times here are fractions of the lift and fall to contact. The
            // grip draws the weight behind the head, then leads it over the top.
            static readonly StrokeKey[] HandChop =
            {
                new(0, 2,9,62), new(.14f, 1,7,55), new(.29f,-2,9,67),
                new(.43f,-5,14,96), new(.56f,-7,19,132), new(.65f,-6,20,144),
                new(.73f,-2,21,134), new(.81f,3,20,111)
            };
            // The sword rolls around the back shoulder. The axe keeps the
            // head outside the body and slides the forward hand down the haft.
            static readonly StrokeKey[] SwordLift =
            {
                new(0,4,12,59,4), new(.13f,2,10,48,4), new(.25f,0,11,81,4),
                new(.39f,-2,14,119,4), new(.51f,-6,15,173,4), new(.64f,-6,16,192,4),
                new(.73f,-3,19,178,4), new(.81f,2,21,148,4)
            };
            static readonly StrokeKey[] AxeLift =
            {
                new(0,4,10,74,6), new(.16f,3,8,62,6), new(.30f,2,11,84,6),
                new(.42f,0,16,100,6), new(.51f,-3,18,132,6), new(.64f,-6,17,163,5.5f),
                new(.72f,-1,20,156,5), new(.81f,4,21,123,4.5f)
            };
            static readonly StrokeKey[] WedgeLift =
            {
                new(0,1,10,38), new(.12f,-1,9,61), new(.23f,-4,10,106),
                new(.36f,-6,12,143), new(.49f,-7,14,179), new(.58f,-7,15,183),
                new(.71f,-5,17,184), new(.79f,0,18,148)
            };
            // Lift the maul close to the chest. It hangs almost vertically
            // until the leading knee drops. A hammer travels in a wider loop.
            static readonly StrokeKey[] MaulDrop =
            {
                new(0,4,11,78,7), new(.14f,3,8,62,7), new(.28f,4,9,58,7),
                new(.44f,4,14,71,7), new(.56f,3,18,87,6), new(.65f,1,20,103,6),
                new(.76f,1,21,109,5), new(.85f,4,21,99,4.5f)
            };
            static readonly StrokeKey[] HammerDrop =
            {
                new(0,3,10,54,6), new(.12f,1,8,42,6), new(.26f,-1,10,76,6),
                new(.38f,-2,14,107,6), new(.51f,-4,17,134,6), new(.61f,-4,18,141,6),
                new(.71f,-2,20,141,5.5f), new(.80f,3,21,118,5)
            };
            static readonly StrokeKey[] RearChop =
            {
                new(0,7,12,42), new(.14f,7,10,27), new(.29f,8,11,8),
                new(.43f,9,13,-14), new(.56f,9,16,-23), new(.65f,8,18,-10),
                new(.73f,7,19,14), new(.81f,7,20,38)
            };
            static readonly StrokeKey[] RearCleave =
            {
                new(0,3,14,53,4), new(.14f,3,12,39,4), new(.29f,4,12,20,4),
                new(.43f,4,13,-10,4), new(.56f,5,13,-63,4), new(.66f,6,15,-59,4),
                new(.73f,6,17,-36,4), new(.81f,4,19,9,4)
            };
            static readonly StrokeKey[] RearSmash =
            {
                new(0,3,14,61,6), new(.14f,4,11,46,6), new(.29f,5,12,22,6),
                new(.43f,5,14,8,6), new(.56f,4,15,-9,6), new(.65f,4,16,-12,6),
                new(.73f,4,18,5,5.5f), new(.81f,4,19,31,5)
            };
            static readonly StrokeKey[] RearAxe =
            {
                new(0,4,14,64,6), new(.16f,5,11,38,6), new(.30f,6,10,8,6),
                new(.42f,6,12,-21,6), new(.51f,6,14,-47,6), new(.62f,6,16,-42,5.5f),
                new(.70f,5,17,-15,5), new(.78f,3,19,26,4.5f)
            };
            static readonly StrokeKey[] RearMaul =
            {
                new(0,4,13,63,7), new(.14f,4,11,52,7), new(.28f,5,11,38,7),
                new(.44f,5,13,18,7), new(.56f,5,14,3,6), new(.65f,5,16,6,6),
                new(.77f,4,19,6,5), new(.85f,3,20,30,4.5f)
            };
            static int OverheadPose(float lift, float after, float recovery, bool hit)
            {
                if (lift < 1) return lift switch
                {
                    < .08f => 0, < .21f => 1, < .36f => 10, < .49f => 2,
                    < .60f => 11, < .69f => 3, < .77f => 12, < .85f => 4, < .96f => 13, _ => 5
                };
                if (hit && after < .25f) return after switch
                {
                    < .035f => 5, < .10f => 6, < .162f => 14, < .216f => 15, _ => 16
                };
                if (!hit && after < .13f) return after < .035f ? 5 : 6;
                return recovery switch { < .18f => 16, < .42f => 7, < .68f => 8, < .89f => 9, _ => 0 };
            }

            void OverheadFrame(Vector2 target, MeleeWeaponVisual v, MeleeImpact impact, int facing, bool landed)
            {
                bool hatchet = v.Geometry == MeleeGeometry.Hatchet;
                bool hammer = v.Motion == MeleeMotion.HammerSmash;
                bool maul = v.Geometry == MeleeGeometry.Maul;
                bool axe = v.Geometry == MeleeGeometry.Battleaxe;
                bool sword = v.Geometry == MeleeGeometry.Greatsword;
                bool slice = sword && landed && impact.Material != ThrustMaterial.Metal;
                bool one = hatchet || v.Geometry == MeleeGeometry.Cleaver || v.Key == "ThunderHammer";
                var path = v.Geometry switch
                {
                    MeleeGeometry.Greatsword => meleeNorth ? RearCleave : SwordLift,
                    MeleeGeometry.Battleaxe => meleeNorth ? RearAxe : AxeLift,
                    MeleeGeometry.Cleaver => meleeNorth ? RearChop : WedgeLift,
                    MeleeGeometry.Maul => meleeNorth ? RearMaul : MaulDrop,
                    MeleeGeometry.Warhammer when !one => meleeNorth ? RearSmash : HammerDrop,
                    _ => meleeNorth ? RearChop : HandChop
                };
                float u = impact.Progress, lift = Mathf.Min(1, u / v.Contact), after = u - v.Contact;
                float recovery = Mathf.InverseLerp(landed ? impact.Clear : v.Contact + .13f, 1, u);
                meleePhase = OverheadPose(lift, after, recovery, landed);
                chopPose = meleePhase;
                strike = lift >= .75f && recovery < .35f;

                // Key the blade and hands separately. The last swing accelerates
                // even though there is now more time to see the weight gather.
                int i = 0;
                while (i < path.Length - 2 && lift > path[i+1].Time) i++;
                var a = path[i];
                var b = path[i+1];
                float k = Mathf.InverseLerp(a.Time, b.Time, lift);
                float arc = Mathf.Lerp(k, Mathf.SmoothStep(0, 1, k), .42f);
                float drive = Mathf.InverseLerp(b.Time, 1, lift);
                if (i != path.Length - 2) drive = 0;
                float throwHand = drive * (1.48f - .48f * drive);
                float lead = maul ? .12f : sword ? .28f : axe ? .22f : .45f;
                float swing = drive * (lead + (1 - lead) * drive);
                float strain = landed ? Smooth(impact.Push, impact.Pull, u) : 0;
                float free = landed ? Smooth(impact.Clear - .008f, impact.Clear + .058f, u) : 0;
                float catchUp = Smooth(.18f, .71f, recovery);
                float reset = Smooth(.62f, 1, recovery);

                Vector2 Joint(int phase, bool far) => hatchet ? Hatchet.Shoulder(phase, far, meleeNorth)
                    : Socket(v.Motion, phase, far);
                Vector2 EdgeOffset(float degrees, float spacing)
                {
                    float shaft = hatchet ? 7 : Exposed(v, spacing);
                    return Rotate(new Vector2(shaft, HeadOffset(v) * (meleeNorth ? 1 : -1)), degrees);
                }

                var line = target - Feet - Vector2.up * 19;
                float bearing = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                float pitch = meleeNorth ? (one ? 79 : maul ? 88 : hammer ? 82 : axe ? 85 : 91) :
                    Mathf.Clamp(bearing + (hatchet ? 50 : maul ? 44 : hammer ? 38 : axe ? 35 : sword ? 22 : 28), -77, 82);
                float spread = one ? 0 : 4;
                var driving = Rotate(Vector2.right, pitch);
                var desired = target - Feet - EdgeOffset(pitch, spread);
                var step = desired - ReachGrip(desired, Joint(5, false), Joint(5, true), driving * spread);
                if (step.sqrMagnitude > 1) step += step.normalized * .82f;
                float plant = Smooth(.28f, hatchet ? .96f : .86f, lift) * (1 - Smooth(.08f, .84f, recovery));
                actorX = R(Feet.x + step.x * plant);
                actorY = R(Feet.y + step.y * plant);
                var pivot = new Vector2(actorX, actorY);
                shoulder = pivot + Joint(meleePhase, false);
                farShoulder = pivot + Joint(meleePhase, true);

                float drop = landed ? Smooth(v.Contact, impact.Stop, u) : Smooth(v.Contact, v.Contact + .13f, u);
                float seated = pitch + (meleeNorth ? 1 : -1) *
                    (drop * (landed ? (hammer ? 5 : 9) : 54) - 6 * strain);
                // On the row below a wide cut can exceed half a turn.
                // Keep the falling edge travelling over the shoulder.
                float liftAngle = Mathf.Lerp(a.Angle, b.Angle, arc);
                float angle = hatchet ? Mathf.LerpAngle(liftAngle, seated, swing) : Mathf.Lerp(liftAngle, seated, swing);
                float space = Mathf.Lerp(Mathf.Lerp(a.Spacing, b.Spacing, arc), spread, throwHand);
                float wrench = meleeNorth ? (sword ? 8 : axe ? 19 : maul ? 55 : 31)
                    : one ? 110 : maul ? 69 : hammer ? 95 : sword ? 133 : 119;
                // The heavy sword rips across the front of the knee.
                // A hammer springs off the crown and the axe wrenches up.
                if (slice)
                    wrench = meleeNorth ? 176 : -44;
                angle = hatchet ? Mathf.LerpAngle(angle, wrench, free) : Mathf.Lerp(angle, wrench, free);
                float catchAngle = meleeNorth ? (axe ? -17 : maul ? 43 : 16)
                    : hatchet ? 82 : sword ? 110 : axe ? 84 : maul ? 48 : 61;
                if (slice)
                    catchAngle = meleeNorth ? 108 : -21;
                angle = Mathf.LerpAngle(angle, catchAngle, catchUp);
                angle = Mathf.LerpAngle(angle, path[0].Angle, reset);
                space = Mathf.Lerp(space, path[0].Spacing, catchUp);

                // The moving entry pixel is shared with the bent defender.
                // During resistance only the hips and handle start to reverse.
                var entry = target + (landed ? new Vector2(impact.Shift.x * facing, impact.Shift.y) : Vector2.zero);
                var into = meleeNorth ? new Vector2(-.98f, -.20f) : new Vector2(.50f, -.866f);
                var edge = entry + (landed ? into * impact.Depth : into * (8 * drop));
                var grip = pivot + Vector2.Lerp(a.Point, b.Point, arc);
                grip = Vector2.Lerp(grip, edge - EdgeOffset(seated, spread), throwHand);
                var haul = meleeNorth ? new Vector2(one ? 9 : 5, maul ? 16 : 18)
                    : sword ? new Vector2(-2, 16) : new Vector2(one ? 1 : 3, maul ? 14 : 18);
                var check = meleeNorth ? new Vector2(one ? 8 : 4, 11)
                    : hammer ? new Vector2(3, 9) : new Vector2(0, 11);
                if (slice)
                {
                    haul = meleeNorth ? new Vector2(-2, 18) : new Vector2(7, 12);
                    // Tuck the handle to the rear hip before turning the
                    // point back up. Otherwise it cuts through the target
                    // a second time on the way back to guard.
                    check = meleeNorth ? new Vector2(3, 14) : new Vector2(-3, 10);
                }
                grip = Vector2.Lerp(grip, pivot + haul, free);
                grip = Vector2.Lerp(grip, pivot + check, catchUp);
                grip = Vector2.Lerp(grip, pivot + path[0].Point, reset);
                if (slice && !meleeNorth)
                    grip.x -= 3 * Mathf.Sin(reset * Mathf.PI);
                var separation = Rotate(Vector2.right * space, angle);
                grip = ReachGrip(grip, shoulder, farShoulder, separation);
                meleeHand = grip - separation;
                farHand = one ? farShoulder + new Vector2(-3, 2 - 4 * plant) : grip;
                meleeElbow = ElbowAt(shoulder, meleeHand, true, fixedBend: true);
                farElbow = ElbowAt(farShoulder, farHand, false, fixedBend: true);
                meleeEdge = grip + EdgeOffset(angle, space);
                if (hatchet) { chopEdge = meleeEdge; chopHand = meleeHand; chopElbow = meleeElbow; }
                if (!hatchet && swing > 0 && lift < 1)
                {
                    if (hammer) EdgeTrace(grip, Exposed(v, space), angle, b.Angle, drive, v.TrailColor);
                    else SwordTrace(grip, angle, Exposed(v, space), meleeNorth ? 1 : -1,
                        v.TrailColor, Smooth(.35f, .88f, drive));
                }
                if (hammer && landed)
                    StrikeBurst(target, Vector2.down, impact, maul ? 13 : 10);
                if (sword && landed && impact.Material == ThrustMaterial.Flesh && u >= impact.Clear && u < .94f)
                    thrustStain = impact.Stain;
                if (!hatchet || meleeNorth) DrawSleeve(back, farShoulder, farElbow, farHand, false);
                if (one && (!hatchet || meleeNorth)) Gauntlet(back, farHand, 65, false, false);
                DrawSleeve(front, shoulder, meleeElbow, meleeHand, true);
                if (hatchet) PaintHandAxe(grip, angle);
                else
                {
                    float length = Exposed(v, space);
                    PaintMeleeWeapon(v, grip, angle, length, Handle(v)-length,
                        landed && u >= impact.Stop && u < impact.Push ? impact.Stop : u);
                }
                if (landed && u >= v.Contact)
                {
                    lodgeDepth = impact.Depth;
                    OverheadContact(v, impact, entry, into, facing);
                }
                if (!one) Gauntlet(meleeNorth ? back : front, farHand, angle, false, false);
                Gauntlet(front, meleeHand, angle, true, false);
            }

            void OverheadContact(MeleeWeaponVisual v, MeleeImpact hit, Vector2 entry, Vector2 into, int facing)
            {
                bool flesh = hit.Material == ThrustMaterial.Flesh;
                int x = R(entry.x), y = R(entry.y);
                // Reveal only real covered head pixels, leaving the bevel,
                // shaft and the negative space around the silhouette intact.
                if (lodgeDepth > .15f)
                {
                    for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        float along = dx * into.x + dy * into.y;
                        if (along < .65f || along > lodgeDepth + 1 || dx*dx + dy*dy > 15) continue;
                        if (contactSurface != null && !contactSurface.Covers(dx * facing, dy)) continue;
                        front.Erase(x + dx, y + dy);
                    }
                }
                if (v.Motion == MeleeMotion.HammerSmash)
                {
                    MeleeDebris(v, entry, -90, hit.Elapsed, hit.Material == ThrustMaterial.Metal);
                    return;
                }
                if (v.Geometry != MeleeGeometry.Hatchet)
                {
                    var origin = entry - new Vector2(hit.Shift.x * facing, hit.Shift.y);
                    CutImpact(v, hit, origin, into, facing);
                    return;
                }
                if (!flesh || v.Element != MeleeElement.None)
                    MeleeDebris(v, entry, 0, hit.Elapsed, hit.Material == ThrustMaterial.Metal);
                if (!flesh) return;
                float fade = 1 - Smooth(hit.Guard, 1, hit.Progress);
                int alpha = R(255 * fade);
                if (hit.Progress > hit.Contact + .014f)
                {
                    front.Line(x, y, x+1, y-1, 0x500f18, 1, alpha);
                    front.Line(x, y, x, y-R(3 * Smooth(hit.Contact, hit.Clear, hit.Progress)), hit.Stain, 1, alpha);
                }
                // A dark speck of the victim's own colour follows the exiting
                // steel until the hand returns to guard.
                if (hit.Progress > hit.Clear && hit.Progress < hit.Guard)
                    front.Dot(R(meleeEdge.x), R(meleeEdge.y), hit.Stain, R(221 * (1 - Smooth(hit.Clear, hit.Guard, hit.Progress))));
                // First a compact spray at impact, then flecks follow the
                // weapon out and fall away from the cut under gravity.
                float t = (hit.Elapsed - hit.Contact) / .148f;
                bool pull = hit.Progress >= hit.Pull;
                if (pull) t = (hit.Progress - hit.Pull) / .19f;
                if (t < 0 || t >= 1) return;
                for (int n = 0; n < (pull ? 5 : 3); n++)
                {
                    float d = (n % 2 == 0 ? 1 : -1) * (3 + n) + (pull ? -6 : 4);
                    var start = entry + new Vector2(d * t, (10 + n * 2) * t - 19 * t * t);
                    front.Line(R(start.x), R(start.y), R(start.x + d * .13f), R(start.y + .8f - 2*t),
                        (n & 1) == 0 ? hit.Stain : 0x580d18, 1, R(255 * (1 - t*t)));
                }
            }
        }
    }
}
