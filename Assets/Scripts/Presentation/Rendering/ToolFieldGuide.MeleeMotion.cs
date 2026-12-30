using UnityEngine;
using Bodies = CavesOfOoo.Rendering.PeatWorksFigures.MeleeBodies;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal int meleePhase;
            private Vector2 meleeEdge, meleeHand, meleeElbow, farHand, farElbow, farShoulder;

            // Each path uses ten keyed stances. The last frame returns to the
            // first. Time 1 is physical contact, independent of the wind-up time.
            // The grip is in actor space except during contact and follow-through
            // (keys 5 and 6), where X/Y describe the edge relative to the target.
            readonly struct StrokeKey
            {
                public readonly float Time, Angle, Spacing, Projection;
                public readonly Vector2 Point;

                public StrokeKey(float time, float x, float y, float angle, float spacing = 0, float projection = 1)
                {
                    Time = time;
                    Point = new Vector2(x,y);
                    Angle = angle;
                    Spacing = spacing;
                    Projection = projection;
                }
            }

            // Close the elbow beside the belt, turn the point up into the
            // ribs, then withdraw along the entry line behind the guard.
            static readonly StrokeKey[] KnifePath =
            {
                new(0, 3,11,32), new(.18f, 2,9,19), new(.4f,-1,8,6), new(.56f,-3,7,0),
                new(.71f,0,8,6), new(1,0,0,12), new(1.16f,1,1,15),
                new(1.36f,4,9,12), new(1.61f,0,9,20), new(1.84f,2,11,38), new(2,3,11,32)
            };

            // Tempered points come out of a high, closed guard. The barbed
            // spine scoops up from the hip and turns as the barb comes free.
            static readonly StrokeKey[] NeedlePath =
            {
                new(0,3,12,57), new(.15f,2,13,52), new(.32f,-1,14,28), new(.50f,-3,14,4),
                new(MeleeImpact.StilettoDrive,-2,13,-8), new(1,0,0,-9), new(1.14f,0,0,-9),
                new(1.34f,-2,12,-4), new(1.57f,-1,10,17), new(1.82f,3,11,51), new(2,3,12,57)
            };

            static readonly StrokeKey[] SpinePath =
            {
                new(0,2,11,34), new(.16f,0,10,23), new(.31f,-2,8,-8), new(.49f,-5,7,-33),
                new(MeleeImpact.SpineDrive,-3,7,-19), new(1,0,0,19), new(1.16f,0,0,25),
                new(1.38f,1,12,49), new(1.60f,-1,12,72), new(1.87f,2,10,41), new(2,2,11,34)
            };

            // Foreshorten the whole pole on the backswing. The wide grip
            // opens flat to camera for the cut and rolls away on the exit.
            static readonly StrokeKey[] SweepPath =
            {
                new(0,4,12,54,6), new(.16f,4,10,25,6), new(.32f,2,9,-11,7,.72f),
                new(.48f,-1,9,-73,7,.56f), new(.73f,-2,10,-114,7,.71f),
                new(1,0,0,6,6), new(1.27f,-3,9,62,6),
                new(1.43f,6,14,68,7,.74f), new(1.62f,5,13,92,7,.57f), new(1.84f,4,11,67,6), new(2,4,12,54,6)
            };

            // A wooden club falls from behind the shoulder and checks high.
            // The crooked pipe is slung low, then caught back at the hip.
            static readonly StrokeKey[] ClubPath =
            {
                new(0,2,11,57), new(.16f,0,10,69), new(.31f,-3,12,115), new(.49f,-7,15,174),
                new(.72f,-5,17,161), new(1,0,0,-14), new(1.16f,-4,4,24),
                new(1.38f,2,14,42), new(1.58f,-1,13,65), new(1.83f,1,10,51), new(2,2,11,57)
            };

            static readonly StrokeKey[] PipePath =
            {
                new(0,1,10,29), new(.17f,0,10,-6), new(.32f,-3,11,-57), new(.51f,-7,11,-153),
                new(.73f,-5,14,-143), new(1,0,0,18), new(1.12f,-4,-3,-12),
                new(1.36f,1,10,-8), new(1.58f,-2,10,-37), new(1.84f,0,10,14), new(2,1,10,29)
            };

            static readonly StrokeKey[] RakePath =
            {
                new(0,2,10,64), new(.16f,0,9,48), new(.35f,-4,11,57), new(.51f,-7,15,66),
                new(.72f,-5,16,41), new(1,0,0,2), new(1.28f,-4,-6,-21),
                new(1.45f,-4,8,-11), new(1.66f,-3,9,17), new(1.84f,1,10,55), new(2,2,10,64)
            };

            // Rear cross. Keep the opposite glove beside the chin. Turn the
            // knuckles over just before extension and immediately tuck back.
            static readonly StrokeKey[] CrossPath =
            {
                new(0,2,13,48), new(.18f,1,13,35), new(.37f,-1,11,26), new(.56f,-4,9,4),
                new(.73f,-2,10,0), new(1,0,0,0), new(1.12f,0,1,8),
                new(1.28f,2,14,42), new(1.54f,1,14,42), new(1.83f,1,12,40), new(2,2,13,48)
            };

            static StrokeKey[] StrokePath(MeleeWeaponVisual v) => v.Geometry switch
            {
                MeleeGeometry.Dagger => KnifePath,
                MeleeGeometry.Stiletto => NeedlePath,
                MeleeGeometry.ChoirSpine => SpinePath,
                MeleeGeometry.Glaive => SweepPath,
                MeleeGeometry.Cudgel => ClubPath,
                MeleeGeometry.Pipe => PipePath,
                MeleeGeometry.SaltRake => RakePath,
                _ => CrossPath
            };

            // Distance from the guiding hand to the edge. The balance of the
            // haft stays visible behind the rear fist, even during a slide.
            static float Exposed(MeleeWeaponVisual v, float spacing) => v.Motion switch
            {
                MeleeMotion.AxeChop when v.Geometry == MeleeGeometry.Hatchet => Mathf.Sqrt(58),
                MeleeMotion.UnarmedStrike => 2,
                MeleeMotion.PolearmSweep => v.Length - 4f,
                MeleeMotion.HeavyCleave => v.Length - 1.5f,
                MeleeMotion.AxeChop when v.Geometry == MeleeGeometry.Battleaxe => v.Length + 4 - spacing,
                MeleeMotion.HammerSmash when spacing > 0 => v.Length + 2.75f - spacing,
                _ => v.Length
            };

            static float Handle(MeleeWeaponVisual v) => v.Motion switch
            {
                MeleeMotion.PolearmSweep => v.Length + 7.5f,
                MeleeMotion.HeavyCleave => v.Length + 4.5f,
                MeleeMotion.HammerSmash => v.Length + 5f,
                MeleeMotion.AxeChop => v.Length + 6f,
                _ => v.Length + 3.5f
            };

            const float ArmReach = 8.85f;

            // A two-handed grip must be inside both reach circles. Correct the
            // position of the whole handle, never detach a hand from it.
            static Vector2 ReachGrip(Vector2 requested, Vector2 near, Vector2 far, Vector2 spacing)
            {
                if (spacing == Vector2.zero) return near + Vector2.ClampMagnitude(requested - near, ArmReach);
                var rearLimit = near + spacing;
                for (int i = 0; i < 4; i++)
                {
                    requested = far + Vector2.ClampMagnitude(requested - far, ArmReach);
                    requested = rearLimit + Vector2.ClampMagnitude(requested - rearLimit, ArmReach);
                }
                // The intersection nearest the requested side is the fallback
                // at full extension, e.g. a diagonal strike up a step.
                if ((requested - far).sqrMagnitude > ArmReach * ArmReach + .001f)
                {
                    var half = (rearLimit - far) * .5f;
                    var normal = new Vector2(-half.y, half.x).normalized;
                    var mid = far + half;
                    return mid + normal * Mathf.Sign(Vector2.Dot(requested - mid, normal)) *
                        Mathf.Sqrt(Mathf.Max(0, ArmReach * ArmReach - half.sqrMagnitude));
                }
                return requested;
            }

            Vector2 ElbowAt(Vector2 socket, Vector2 wrist, bool near, bool fixedBend = false)
            {
                var span = wrist - socket;
                var normal = span.sqrMagnitude < .0001f ? Vector2.down : new Vector2(span.y,-span.x).normalized;
                // During a straight thrust the wrist crosses shoulder height.
                // Preserve the elbow bend through that crossing.
                if (fixedBend)
                {
                    if (meleeNorth && !near) normal = -normal;
                }
                else if (meleeNorth && Mathf.Abs(span.y) > 1)
                {
                    if (near != (normal.x > 0)) normal = -normal;
                }
                else if (Mathf.Abs(span.x) < Mathf.Abs(span.y) * .6f)
                {
                    if (near == (normal.x > 0)) normal = -normal;
                }
                else if (normal.y > 0) normal = -normal;
                return socket + .5f * span + normal * Mathf.Sqrt(Mathf.Max(0,20.25f - span.sqrMagnitude * .25f));
            }

            Vector2 GuardWrist(MeleeMotion motion, Vector2 far, float beat)
            {
                float wind = Smooth(.04f,.56f,beat);
                float twist = Smooth(.58f,1,beat) * (1 - Smooth(1.29f,1.81f,beat));
                float load = wind * (1 - Smooth(1.56f,2,beat));
                if (meleeNorth) return far + new Vector2(-2 - 2 * twist, 2 + load - twist * 3);
                var offset = motion switch
                {
                    MeleeMotion.UnarmedStrike => new Vector2(4 + load - 3 * twist, 2 - twist),
                    MeleeMotion.QuickJab => new Vector2(3 + 2 * load - 4 * twist, 1 + load),
                    MeleeMotion.BluntSwing => new Vector2(3 - 2 * twist, 1 + load - 3 * twist),
                    _ => new Vector2(3 + load - 5 * twist, -2 + 2 * load - 3 * twist)
                };
                return far + offset;
            }

            Vector2 Socket(MeleeMotion style, int phase, bool far)
                => meleeNorth ? Bodies.NorthShoulder(style,phase,far) : Bodies.Shoulder(style,phase,far);

            Vector2 StrokeStep(MeleeWeaponVisual visual, Vector2 target, StrokeKey key, float aim)
            {
                // Spend the leg's reach only after the hands run out. This keeps
                // the soles fixed for side cuts and accommodates longer diagonals.
                var axis = Rotate(Vector2.right, aim + key.Angle);
                var hand = target - Feet - axis * Exposed(visual, key.Spacing);
                var feasible = ReachGrip(hand, Socket(visual.Motion, 5, false),
                    Socket(visual.Motion, 5, true), axis * key.Spacing);
                return hand - feasible;
            }

            void ArticulatedMelee(Vector2 target, MeleeWeaponVisual visual, float u, bool landed,
                MeleeImpact hit, int side, bool outsideFoot = false)
            {
                var style = visual.Motion;
                var path = meleeNorth ? Rear.Path(visual) : StrokePath(visual);
                bool fist = style == MeleeMotion.UnarmedStrike;
                bool thrust = fist || style == MeleeMotion.QuickJab;
                bool cut = style == MeleeMotion.PolearmSweep;
                bool rake = visual.Geometry == MeleeGeometry.SaltRake;
                bool metal = hit.Material == ThrustMaterial.Metal;
                float contact = visual.Contact;
                // Let cutters travel across the struck row after a short check.
                // A hard surface turns the edge straight back into the guard.
                float release = !landed ? contact : rake ? hit.Stop : hit.Pull;
                float beat = u < contact ? u / contact : 1 + Mathf.InverseLerp(release, 1, u);
                int i = 0;
                while (i < path.Length - 2 && path[i+1].Time < beat) i++;
                StrokeKey a = path[i], b = path[i+1];
                float t = Mathf.InverseLerp(a.Time,b.Time,beat);
                meleePhase = (i + (t < .5f ? 0 : 1)) % 10;
                strike = beat >= .72f && beat < 1.45f;

                var line = target - Feet - 11 * Vector2.up;
                float direction = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                float aim = meleeNorth ? 0 : direction;
                var approach = hit.Active ? hit.Direction : line.normalized;
                float extension = visual.KnifeExtension(approach);
                bool diagonal = extension > 0;
                var reach = target - Rotate(Vector2.right * extension, aim + path[5].Angle);
                if (visual.IsKnife && landed && !metal)
                {
                    // Plant for the hilt, not just the tip, keeping both arm
                    // segments bent even on the longer diagonal approaches.
                    float depth = hit.Material == ThrustMaterial.Flesh ? visual.KnifeDepth(approach) : 3;
                    reach += Rotate(Vector2.right * depth, aim + path[5].Angle);
                }
                var step = StrokeStep(visual, reach, path[5], aim);
                bool dagger = visual.Geometry == MeleeGeometry.Dagger;
                if (!dagger && step.sqrMagnitude > .01f)
                    step += step.normalized * (thrust ? 2 : 1.5f);
                if (diagonal && landed && !metal)
                {
                    // Keep the hood out of the entry line. Spend more of
                    // the step vertically and let the arm reach sideways.
                    var end = reach - Feet - Rotate(Vector2.right * visual.Length, aim + path[5].Angle)
                        - Socket(style, 5, false);
                    step = end - new Vector2(6, Mathf.Sign(line.y) * 4);
                }
                float plant = Smooth(visual.IsKnife ? .52f : .19f, dagger ? .97f : visual.IsKnife ? 1 : .88f, beat)
                    * (1 - Smooth(1.36f,1.92f,beat));
                // A low animal is almost directly under the projected
                // boots. Plant beside it and dip the lead shoulder so the
                // hand is the first point to cross its silhouette.
                if (outsideFoot && fist)step += new Vector2(-5,3);
                actorX = R(Feet.x + step.x * plant);
                actorY = R(Feet.y + step.y * plant);
                if (strikingStructure && target.y <= Feet.y) actorY = Mathf.Max(actorY, 43);
                var pivot = new Vector2(actorX, actorY);
                shoulder = pivot + Socket(style, meleePhase, false);
                farShoulder = pivot + Socket(style, meleePhase, true);
                // Dip the leading shoulder inside the coat on the low
                // punch. The soles stop short of the projected stone edge.
                if (strikingStructure && fist && target.y <= Feet.y) shoulder.y -= plant;
                if (outsideFoot && fist) shoulder += new Vector2(1,-2)*plant;

                // Anticipation and recovery ease into each other. On release
                // the grip leads the tip and the blade accelerates to contact.
                float ease = Mathf.SmoothStep(0,1,t);
                float handTime = i == 4 ? (thrust ? t * (.32f + .68f * t) : t * (1.55f - .55f * t))
                    : Mathf.Lerp(t,ease,.45f);
                float angleTime = i == 4 ? t * (.6f + .4f * t) : Mathf.Lerp(t,ease,.35f);
                float facing = Smooth(.34f,.98f,beat) * (1 - Smooth(1.26f,1.88f,beat));
                float angle = Mathf.Lerp(a.Angle,b.Angle,angleTime) + facing * aim;
                // Cock the blade outside the rear shoulder. Hold the
                // silhouette until the hand commits to the diagonal thrust.
                float outside = diagonal ? Smooth(.06f, .44f, beat) * (1 - Smooth(path[4].Time, 1, beat)) : 0;
                angle = Mathf.Lerp(angle, line.y > 0 ? 82 : -78, outside);
                float spread = Mathf.Lerp(a.Spacing,b.Spacing,handTime);
                float projection = Mathf.Lerp(a.Projection,b.Projection,handTime);
                if (landed && metal && (cut || rake))
                {
                    float turn = Mathf.Sign(path[4].Angle - path[5].Angle);
                    angle += turn * 38 * Smooth(1, 1.21f, beat) * (1 - Smooth(1.21f, 1.50f, beat));
                }
                var axis = Rotate(Vector2.right,angle);
                var separation = axis * (spread * projection);
                float length = (Exposed(visual, spread) + extension) * projection;
                float butt = (Handle(visual) + extension) * projection - length;

                var entry = target + new Vector2(hit.Shift.x * side, hit.Shift.y);
                var edge = entry + axis * hit.Depth;
                if (!landed)
                {
                    // The free hand may have scored the only hit of this turn.
                    // Carry the missed weapon past the near side of the target.
                    if (dagger) edge = target + Rotate(new Vector2(2,2) * Smooth(.78f,1.23f,beat), direction);
                    else
                    {
                        float turn = Mathf.Sign(path[5].Angle - path[4].Angle);
                        var slip = new Vector2(-6, turn * Mathf.Lerp(-1, 6, Smooth(.85f,1.24f,beat)));
                        edge = target + Rotate(slip, direction);
                    }
                }

                Vector2 Grip(StrokeKey key)
                {
                    if (key.Time < 1 || key.Time > path[6].Time) return pivot + key.Point;
                    var travel = Rotate(key.Point, aim);
                    if (landed && metal && key.Time > 1) travel = -line.normalized * 4;
                    return edge + travel - axis * length;
                }
                // During the cut the hand moves to its final grip, not all the
                // way round a second arc opposite the turning blade.
                var entryGrip = edge - Rotate(Vector2.right, aim + path[5].Angle) * (Exposed(visual, path[5].Spacing) + extension);
                var grip = Vector2.Lerp(Grip(a), i == 4 ? entryGrip : Grip(b), handTime);
                if (visual.IsKnife)
                {
                    float draw = Smooth(.08f, .48f, beat) * (1 - Smooth(.68f, .97f, beat));
                    grip -= line.normalized * (4 * draw);
                    grip = Vector2.Lerp(grip, pivot + new Vector2(-9, line.y > 0 ? 12 : 14), outside);
                }
                if (!meleeNorth && i == 4 && !thrust && !cut)
                    grip.x += Mathf.Sin(t * Mathf.PI) * (1.5f + 2 * Mathf.Max(0,-line.normalized.y));
                // A point or leading knuckle must not arrive a frame before
                // the receiver reacts. Reserve the last few pixels for entry.
                if (i == 4 && landed)
                {
                    float reserve = (thrust ? 2.5f : 1.5f) * Mathf.Sin(t * Mathf.PI);
                    // For the last few pixels, let the wrist catch up to the
                    // edge. Keep the solution continuous across contact.
                    reserve += 2.6f * Smooth(.48f, .92f, t) * (1 - Smooth(.97f, 1, t));
                    grip -= line.normalized * reserve;
                }
                grip = ReachGrip(grip,shoulder,farShoulder,separation);
                meleeHand = grip - separation;
                farHand = spread > 0 ? grip : GuardWrist(style, farShoulder, beat);
                if (!landed && hit.Active && spread == 0)
                {
                    float punch = Smooth(.26f, contact, u) * (1 - Smooth(hit.Stop, hit.Clear, u));
                    farHand = Vector2.Lerp(farHand, farShoulder + Vector2.ClampMagnitude(entry - farShoulder, ArmReach), punch);
                }
                meleeElbow = ElbowAt(shoulder, meleeHand, true, fixedBend: !dagger);
                farElbow = ElbowAt(farShoulder, farHand, false, fixedBend: !dagger);
                meleeEdge = grip + axis * length;

                if (cut && i == 4)
                    SwordTrace(grip, angle, length, 1, visual.TrailColor, Smooth(.35f, .85f, t));
                if (landed && (fist || style == MeleeMotion.BluntSwing && !rake))
                    StrikeBurst(target, line.normalized, hit, fist ? 7 : 9);
                if ((cut || visual.IsKnife) && landed && u >= hit.Pull && u < .88f && hit.Material == ThrustMaterial.Flesh)
                    thrustStain = hit.Stain;
                DrawSleeve(back, farShoulder, farElbow, farHand, false);
                if (spread == 0) Gauntlet(back, farHand, 48, false, fist);
                DrawSleeve(front, shoulder, meleeElbow, meleeHand, true);
                if (!fist)
                {
                    // Only hide the part that actually crossed the moving
                    // surface. On withdrawal the bevel emerges from the guard.
                    float buried = landed && visual.IsKnife && hit.Depth > 0
                        ? Mathf.Max(0, Vector2.Dot(meleeEdge - entry, axis)) : 0;
                    PaintMeleeWeapon(visual, grip, angle, length, butt, u, buried);
                }
                if (spread > 0) Gauntlet(meleeNorth ? back : front, farHand, angle, false, false);
                Gauntlet(meleeNorth && spread > 0 ? back : front, meleeHand, angle, true, fist);
                if (landed && u >= contact)
                {
                    if (cut)
                    {
                        CutImpact(visual, hit, target, Rotate(Vector2.up, aim + path[5].Angle), side);
                        return;
                    }
                    MeleeDebris(visual, target, direction, u, metal);
                    if (visual.IsKnife && hit.Material == ThrustMaterial.Flesh)
                        KnifeBlood(hit, target, entry, side);
                    else if (!metal && !fist && !visual.IsKnife)
                        DrawCut(visual, hit, entry, aim, path[6].Point);
                }
            }

            // A narrow highlight on the fast part of a sweep. Sample the
            // turning steel, so foreshortening also shortens the highlight.
            void EdgeTrace(Vector2 grip, float length, float angle, float start, float t, int color)
            {
                float arc = Mathf.Clamp(angle - start, -40, 40);
                float glow = Smooth(.12f, .65f, t);
                for (int j = 1; j <= 10; j++)
                {
                    var p = grip + Rotate(Vector2.right * length, angle - arc * j / 10);
                    front.Dot(R(p.x), R(p.y), color, R((11 - j) * 14 * glow));
                }
            }

            void DrawCut(MeleeWeaponVisual v, MeleeImpact hit, Vector2 entry, float aim, Vector2 travel)
            {
                if (strikingCloth) return;
                float fade = 1 - Smooth(hit.Clear, hit.Guard, hit.Elapsed);
                if (fade <= 0) return;
                float slice = Smooth(hit.Stop, hit.Clear, hit.Elapsed);
                if (v.Geometry == MeleeGeometry.SaltRake)
                {
                    // Two short tracks follow the teeth as they rake back.
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var a = entry + Rotate(new Vector2(0, i * 2), aim);
                        var b = a + Rotate(travel * slice, aim);
                        front.Line(R(a.x), R(a.y), R(b.x), R(b.y), White, 1, R(155 * fade));
                    }
                    return;
                }
                if (v.Motion == MeleeMotion.BluntSwing || hit.Material != ThrustMaterial.Flesh) return;
                var end = entry + Rotate(travel * slice, aim);
                if (hit.Elapsed > hit.Contact + .02f)
                    front.Line(R(entry.x), R(entry.y), R(end.x), R(end.y), hit.Stain, 1, R(195 * fade));
            }

            static void DrawSleeve(Sheet canvas, Vector2 socket, Vector2 elbow, Vector2 wrist, bool near)
            {
                void Line(Vector2 a, Vector2 b, int color, int size)
                    => canvas.Line(R(a.x),R(a.y),R(b.x),R(b.y),color,size);
                var cuff = Vector2.Lerp(elbow,wrist,.68f);
                Line(socket,elbow,Ink,5);
                Line(elbow,wrist,Ink,4);
                Line(socket,elbow,near ? 0x9e5e24 : 0x70401e,3);
                Line(socket+Vector2.up,elbow+Vector2.up,near ? 0xf6bc3d : 0xca8129,1);
                Line(elbow,wrist,near ? 0x84512c : 0x613522,2);
                Line(elbow,Vector2.Lerp(elbow,wrist,.39f),near ? 0xd2882a : 0xa06029,2);
                Line(cuff,cuff,near ? Straw : Tan,2);
            }

            static void Gauntlet(Sheet sheet, Vector2 wrist, float degrees, bool near, bool fist)
            {
                int x = R(wrist.x), y = R(wrist.y);
                sheet.Oval(x,y,2,2,Ink);
                sheet.Box(x-1,y-1,3,3,near ? 0x995531 : 0x653820);
                sheet.Box(x-1,y+1,3,1,near ? Straw : Tan);
                if (!fist) return;
                var tip = wrist + Rotate(Vector2.right * 2,degrees);
                sheet.Line(x,y,R(tip.x),R(tip.y),Ink,4);
                sheet.Line(x,y,R(tip.x),R(tip.y),near ? 0xc37d46 : 0x9e613e,2);
                sheet.Line(x,y+1,R(tip.x),R(tip.y)+1,near ? Gold : Tan);
                sheet.Dot(x,y-1,Straw);
                sheet.Dot(R(tip.x),R(tip.y),near ? Straw : Tan);
                sheet.Dot(R(tip.x)-1,R(tip.y)-1,0x854127);
            }

            // Enchanted variants keep the same thrust. Heat rises from the
            // entry, frost splinters across it, and liquid trails the point.
            void ThrustElement(MeleeWeaponVisual v, MeleeImpact hit, Vector2 target, int side)
            {
                bool liquid = v.Element is MeleeElement.Acid or MeleeElement.Poison;
                float t = (hit.Progress - (liquid ? hit.Pull : hit.Contact)) / (liquid ? .26f : .32f);
                if (t <= 0 || t >= 1) return;
                var axis = new Vector2(hit.Direction.x * side, hit.Direction.y);
                var entry = target + new Vector2(hit.Shift.x * side, hit.Shift.y);
                int alpha = R(220 * (1 - t * t));
                for (int i = -2; i <= 2; i++)
                {
                    float speed = i % 2 == 0 ? 8 : 12;
                    var velocity = liquid ? -axis * speed + Vector2.up * (i * 3)
                        : v.Element == MeleeElement.Fire ? new Vector2(i * 3, speed)
                        : Rotate(axis * speed, i * 48);
                    var p = entry + velocity * t;
                    if (liquid) p.y -= 9 * t * t;
                    var tail = p - velocity * ((1 - t) * (liquid ? .1f : .28f));
                    front.Line(R(p.x), R(p.y), R(tail.x), R(tail.y), v.PrimaryColor, 1, alpha);
                    front.Dot(R(p.x), R(p.y), v.HighlightColor, alpha);
                }
            }

            // A short spray of broken, outward strokes leaves the point
            // of percussion. The weapon is drawn over the burst.
            void StrikeBurst(Vector2 origin, Vector2 direction, MeleeImpact hit, int radius)
            {
                if (strikingCloth) return;
                float t = (hit.Elapsed - hit.Contact) / .145f;
                if (t < 0 || t >= 1) return;
                bool steel = hit.Material == ThrustMaterial.Metal;
                float spread = Mathf.Sqrt(t);
                for (int i = -2; i <= 2; i++)
                {
                    var ray = Rotate(direction, i * 41);
                    float length = radius * (i == 0 ? .85f : Mathf.Abs(i) == 1 ? 1 : .7f);
                    var a = origin + ray * (1 + spread * length);
                    var b = a + ray * (length * .45f * (1 - spread));
                    front.Line(R(a.x), R(a.y), R(b.x), R(b.y), steel ? GoldLight : White, 1, R(235 * (1 - t)));
                }
            }

            // Small material fragments leave the actual hit location. A short
            // electrical discharge and embers have no visible life on a miss.
            void MeleeDebris(MeleeWeaponVisual v, Vector2 target, float aim, float u, bool metal)
            {
                if (strikingStructure) return;
                float t = (u - v.Contact) / .31f;
                if (t >= 1) return;
                bool blunt = v.Motion is MeleeMotion.UnarmedStrike or MeleeMotion.BluntSwing or MeleeMotion.HammerSmash;
                int color = metal ? Gold : blunt ? 0xcc9b6f : 0x9f3231;
                int accent = v.Element switch
                {
                    MeleeElement.Ice => Foam,
                    MeleeElement.Lightning => White,
                    MeleeElement.Fire => Fire,
                    MeleeElement.Poison or MeleeElement.Acid or MeleeElement.Spore => Leaf,
                    MeleeElement.Arcane => Purple,
                    MeleeElement.Sonic => Light,
                    MeleeElement.Salt => Silver,
                    _ => metal ? Tan : blunt ? 0x836141 : 0x641e29
                };
                int count = v.Motion is MeleeMotion.UnarmedStrike or MeleeMotion.QuickJab ? 3 : 5;
                int alpha = R(255*(1-t*t));
                // Knife wounds have their own palette. Keep only the even
                // (elemental) motes unless the point has struck metal.
                int stride = v.IsKnife && !metal ? 2 : 1;
                for (int i=0; i<count; i+=stride)
                {
                    float distance = t * (i%2 == 0 ? 9 : 6);
                    float fall = v.Element == MeleeElement.Fire ? -3 : 8;
                    var chip = target + Rotate(new Vector2(2 + distance,t*(i*4-3)),aim) - Vector2.up*(fall*t*t);
                    int pigment = (i&1) == 1 ? color : accent;
                    front.Line(R(chip.x),R(chip.y),R(chip.x+1-t),R(chip.y),pigment,1,alpha);
                }
                if (v.Element != MeleeElement.Lightning || t > .49f) return;
                var spark = target + Rotate(new Vector2(3,2),aim);
                int x = R(spark.x), y = R(spark.y);
                front.Line(x,y,x+2,y+3,Foam);
                front.Line(x+2,y+3,x+1,y+4,White);
                front.Line(x+1,y+4,x+4,y+6,Water);
            }
        }
    }
}
