using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            // Keep the boot down from the start of the drive until the
            // shoulders come back over it. The pack swings past on the catch.
            static int SwordStance(float wind, float u, float push, float pull, float clear, bool rising, bool level)
            {
                if (wind < .12f) return 0;
                if (wind < .32f) return 1;
                if (wind < .48f) return 2;
                if (wind < .71f) return rising ? 10 : 3;
                if (wind < .89f) return rising ? 11 : 4;
                // Keep the shoulder behind the hilt as the elbow folds.
                // Jumping past the wrist flips the forearm over the guard.
                if (level && wind < 1.07f) return 9;
                if (u < push) return 5;
                if (u < pull) return rising ? 12 : 6;
                if (level && u >= pull + .025f)
                {
                    if (u < clear - .045f) return 16;
                    return u < .89f ? 9 : u < .96f ? 8 : 0;
                }
                if (u < clear + .055f) return rising ? 13 : 14;
                if (u < clear + .10f) return rising ? 12 : 15;
                if (u < .85f) return rising ? 7 : 16;
                if (u < .89f) return 7;
                return u < .96f ? 8 : 0;
            }

            void SwordFrame(Vector2 target, MeleeWeaponVisual v, float u, MeleeImpact hit, int side, bool landed)
            {
                bool rising = v.RisingCut, hook = v.Geometry == MeleeGeometry.FishCutlass;
                bool hard = landed && hit.Material == ThrustMaterial.Metal;
                float wind = u / v.Contact;
                float push = landed ? hit.Push : v.Contact;
                float pull = landed ? hit.Pull : v.Contact;
                float clear = landed ? hit.Clear : v.Contact + .125f;
                float load = Smooth(.06f, .56f, wind);
                float drive = Mathf.InverseLerp(hook ? .64f : .70f, 1, wind);
                float seat = landed ? Smooth(v.Contact, hit.Stop, u) : 0;
                float wrench = Smooth(push, pull, u);
                float rip = Smooth(pull, clear, u);
                float settle = Smooth(clear, clear + .105f, u);
                float recover = Smooth(clear + .09f, .985f, u);
                var line = target - Feet - Vector2.up * 11;
                bool level = !rising && !meleeNorth && Mathf.Abs(line.y) < 8;
                meleePhase = SwordStance(wind, u, push, pull, clear, rising, level && landed && !hard);
                strike = wind >= .69f && u < clear;

                float aim = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                float guard = meleeNorth ? 64 : rising ? 28 : 49;
                float cock = meleeNorth ? (rising ? -14 : -67) : rising ? -148 : hook ? 137 : 182;
                // A chop stops level with the wound. Aim along the attacking
                // row on a step, and around the hood in the rear view.
                float contact = meleeNorth ? (rising ? 119 : 109) : rising ? aim - 12
                    : level ? 0 : aim;
                float turn = meleeNorth || rising ? 1 : -1;
                var normal = Rotate(Vector2.up * turn, contact);
                var edge = target - (landed ? Vector2.zero : line.normalized * 6);
                var grip = edge - Rotate(Vector2.right * v.Length, contact);

                // Step only as far as needed to leave room for a bent elbow.
                // The knee moves first. The wrist leads the point by two frames.
                var reach = grip - Feet - Socket(v.Motion, 5, false);
                var step = reach - Vector2.ClampMagnitude(reach, 6.5f);
                // Leave enough arm travel to follow the struck row up the
                // screen or down a step, even at the end of a diagonal lunge.
                if (landed && !hard && Mathf.Abs(line.y) > 8)
                    step += line.normalized * 3.5f;
                float plant = Smooth(.46f, .91f, wind) * (1 - Smooth(.80f, .97f, u));
                actorX = R(Feet.x + step.x * plant);
                actorY = R(Feet.y + step.y * plant);
                var pivot = new Vector2(actorX, actorY);
                shoulder = pivot + Socket(v.Motion, meleePhase, false);
                farShoulder = pivot + Socket(v.Motion, meleePhase, true);
                var ready = pivot + (meleeNorth ? new Vector2(7, 12) : new Vector2(3, 11));
                var drawn = pivot + (meleeNorth ? new Vector2(10, rising ? 9 : 13)
                    : rising ? new Vector2(-6, 8) : hook ? new Vector2(-7, 14) : new Vector2(-6, 18));
                var entry = edge + (landed ? new Vector2(hit.Shift.x * side, hit.Shift.y) : Vector2.zero);
                float angle;
                Vector2 hand;
                if (wind < 1)
                {
                    // Dip the hooked cutlass first, rolling the wrist under
                    // the belly. The long blade tips back behind the hood.
                    float roll = hook ? 46 * Mathf.Sin(load * Mathf.PI) : 0;
                    float lag = drive * (.25f + .75f * drive);
                    angle = Mathf.Lerp(Mathf.Lerp(guard, cock, load) - roll, contact, lag);
                    hand = Vector2.Lerp(Vector2.Lerp(ready, drawn, load), grip, drive * (1.85f - .85f * drive));
                    hand -= normal * (Mathf.Sin(drive * Mathf.PI) * (hook ? 5 : 3));
                    if (rising && line.y < -8)
                        hand -= line.normalized * (3 * Mathf.Sin(drive * Mathf.PI));
                    if (rising && !meleeNorth && line.y >= 0)
                        hand.y = Mathf.Max(hand.y, pivot.y + 2 - Mathf.Sin(angle * Mathf.Deg2Rad) * v.Length);
                }
                else
                {
                    float depth = landed ? hit.Depth : 0;
                    if (!rising && !hard)
                    {
                        // Drive with the shoulder, keeping the knuckles level.
                        // Retract along the cut before lifting back into guard.
                        var pressed = entry - Rotate(Vector2.right * (v.Length - depth), contact);
                        var withdrawn = pivot + (meleeNorth ? new Vector2(8, 15)
                            : level ? new Vector2(-2, 10) : new Vector2(-2, 11));
                        hand = Vector2.Lerp(pressed, withdrawn, rip);
                        float lift = .38f * Smooth(.45f, 1, rip) + .20f * settle;
                        angle = Mathf.Lerp(contact, guard, lift);
                    }
                    else
                    {
                        float checkedAngle = contact + turn * ((hard ? -8 : 5) * seat + 8 * wrench);
                        var pressed = entry - Rotate(Vector2.right * (v.Length - depth), checkedAngle);
                        float finish = hard ? contact - turn * 49 : meleeNorth ? 189
                            : line.y < -8 ? contact + 112 : 91;
                        var catchHand = pivot + (hard ? new Vector2(5, 15)
                            : meleeNorth ? new Vector2(-3, 16) : new Vector2(7, 19));
                        angle = Mathf.Lerp(checkedAngle, finish + turn * 9 * settle, rip);
                        hand = Vector2.Lerp(pressed, catchHand - Vector2.right * (settle * 3), rip);
                    }
                    angle = Mathf.Lerp(angle, guard, recover);
                    hand = Vector2.Lerp(hand, ready, recover);
                }

                meleeHand = ReachGrip(hand, shoulder, farShoulder, Vector2.zero);
                meleeElbow = ElbowAt(shoulder, meleeHand, true, fixedBend: true);
                var counter = meleeNorth ? new Vector2(-5, 0) : new Vector2(5, 1);
                var thrown = meleeNorth ? new Vector2(-7, -3) : new Vector2(-7, rising ? -4 : 3);
                farHand = farShoulder + Vector2.Lerp(counter, thrown, Smooth(.60f, 1, wind) * (1 - recover));
                if (!landed && hit.Active)
                    farHand = Vector2.Lerp(farHand, farShoulder + Vector2.ClampMagnitude(target - farShoulder, ArmReach),
                        Smooth(.26f, v.Contact, u) * (1 - Smooth(hit.Stop, hit.Clear, u)));
                farElbow = ElbowAt(farShoulder, farHand, false, fixedBend: true);
                var axis = Rotate(Vector2.right, angle);
                meleeEdge = meleeHand + axis * v.Length;
                // At the limit of the arm, clip only the steel actually
                // beyond the surface. The grip stays attached to the blade.
                float buried = landed ? Mathf.Clamp(Vector2.Dot(meleeEdge - entry, axis), 0, hit.Depth) : 0;
                if (landed && hit.Material == ThrustMaterial.Flesh && u >= pull && u < .89f)
                    thrustStain = hit.Stain;
                if (drive > .33f && u < v.Contact + .026f)
                    SwordTrace(meleeHand, angle, v.Length - buried, turn, v.TrailColor, Smooth(.33f, .8f, drive));
                if (rising && !hard && rip > .2f && settle < .5f)
                    SwordTrace(meleeHand, angle, v.Length - buried, turn, v.TrailColor, rip * (1 - settle * 2));
                DrawSleeve(back, farShoulder, farElbow, farHand, false);
                Gauntlet(back, farHand, 0, false, false);
                DrawSleeve(meleeNorth ? back : front, shoulder, meleeElbow, meleeHand, true);
                PaintMeleeWeapon(v, meleeHand, angle, v.Length, 3.5f, u, buried);
                Gauntlet(meleeNorth ? back : front, meleeHand, angle, true, false);
                if (landed && u >= v.Contact)
                    CutImpact(v, hit, target, normal, side);
            }

            // Two tapering glints on the moving edge, gone during the check.
            void SwordTrace(Vector2 hand, float angle, float length, float turn, int tint, float strength)
            {
                for (int j = 0; j < 2; j++)
                {
                    int span = j == 0 ? 16 : 9;
                    var prev = hand + Rotate(Vector2.right * (length - j * 3), angle);
                    for (int i = 1; i <= span; i++)
                    {
                        float t = (float)i / span;
                        var p = hand + Rotate(Vector2.right * (length - j * 3 + t * 2), angle - turn * i * 4);
                        front.Line(R(prev.x), R(prev.y), R(p.x), R(p.y), j == 0 ? tint : White,
                            1, R(strength * (1 - t) * (j == 0 ? 220 : 135)));
                        prev = p;
                    }
                }
            }

            void CutImpact(MeleeWeaponVisual v, MeleeImpact hit, Vector2 target, Vector2 across, int side)
            {
                if (strikingCloth) return;
                float u = hit.Progress;
                var outwards = new Vector2(hit.Direction.x * side, hit.Direction.y);
                var entry = target + new Vector2(hit.Shift.x * side, hit.Shift.y);
                var slash = (across + .55f * outwards).normalized;
                bool chop = v.IsSword && !v.RisingCut;
                bool flesh = hit.Material == ThrustMaterial.Flesh;
                bool metal = hit.Material == ThrustMaterial.Metal;
                bool bleedingCut = v.IsSword && flesh;
                if (bleedingCut)
                    SwordBlood(hit, target, entry, across, outwards, side);
                if (u >= hit.Guard) return;
                if (u < hit.Contact + .042f)
                {
                    var a = entry - slash * 6;
                    var b = entry + slash * 7;
                    front.Line(R(a.x), R(a.y), R(b.x), R(b.y), v.TrailColor, 1, 205);
                    front.Line(R(a.x), R(a.y), R(entry.x), R(entry.y), White);
                    front.Oval(R(entry.x), R(entry.y), 1, 1, White);
                }
                else if (flesh && !bleedingCut)
                {
                    float saw = Smooth(hit.Pull, hit.Clear, u);
                    var end = entry + slash * (1 + 5 * saw);
                    front.Line(R(entry.x), R(entry.y), R(end.x), R(end.y), hit.Stain, 1,
                        R(235 * (1 - Smooth(hit.Clear, hit.Guard, u))));
                }
                // Sword wounds already have a spray. Keep just the enchanted
                // flecks in that case, and the full debris on hard surfaces.
                if (bleedingCut && v.Element == MeleeElement.None) return;
                for (int i = 0; i < 9; i += bleedingCut ? 3 : 1)
                {
                    bool tear = i >= 4;
                    if (tear && metal) break;
                    float t = (u - (tear ? hit.Pull : hit.Contact)) / (tear ? .21f : .24f);
                    if (t <= 0 || t >= 1) continue;
                    var velocity = tear ? across * (7 + i % 3 * 3) + outwards * (i * 3 - 15)
                        : outwards * (8 + i % 2 * 5) + across * (6 * i - 10);
                    if (tear && chop) velocity = -outwards * (3 + i) + across * (i * 2 - 12);
                    var source = tear ? (chop ? entry : target + slash * 4) : target;
                    var p = source + velocity * t + Vector2.up * (t * (6 - 12 * t));
                    var tail = p - velocity * (.17f * (1 - t));
                    int color = i % 3 == 0 && v.Element != MeleeElement.None ? v.TrailColor
                        : flesh ? hit.Stain : metal ? GoldLight : Straw;
                    front.Line(R(tail.x), R(tail.y), R(p.x), R(p.y), color, 1, R(255 * (1 - t * t)));
                }
            }
        }
    }
}
