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

            // Draw the point back past the leading knee, then rise through
            // the ribs. The wrist rolls over and catches in a high guard.
            static readonly StrokeKey[] SabrePath =
            {
                new(0,1,10,-17), new(.18f,-1,10,-25), new(.39f,-2,10,-33), new(.54f,-4,10,-39),
                new(.75f,-1,9,-27), new(1,0,0,8), new(1.22f,-1,6,34),
                new(1.42f,7,14,60), new(1.63f,6,12,71), new(1.86f,4,11,52), new(2,3,10,42)
            };

            // Project the shaft into the picture plane as the pelvis turns.
            // The hands, butt and blade shorten together when angled in depth.
            static readonly StrokeKey[] SweepPath =
            {
                new(0,3,11,55,7), new(.19f,2,10,38,7), new(.4f,0,8,17,8,.81f),
                new(.59f,-4,8,-16,8,.61f), new(.74f,-1,9,-20,8,.78f),
                new(1,0,0,-4,7), new(1.24f,0,4,14,7,.93f),
                new(1.46f,7,12,21,7,.59f), new(1.64f,6,12,39,7,.72f), new(1.85f,5,10,54,7), new(2,4,11,51,7)
            };

            // Mace and club start low. Drive the elbow up first and let the
            // weight catch it. A hard hit checks the head and folds the wrist.
            static readonly StrokeKey[] HookPath =
            {
                new(0,2,10,57), new(.17f,0,9,31), new(.39f,-3,8,5), new(.61f,-5,10,-30),
                new(.78f,0,9,-22), new(1,0,0,6), new(1.18f,-1,2,24),
                new(1.38f,4,13,51), new(1.61f,0,11,29), new(1.86f,1,9,45), new(2,2,10,57)
            };

            // Rear cross. Keep the opposite glove beside the chin. Turn the
            // knuckles over just before extension and immediately tuck back.
            static readonly StrokeKey[] CrossPath =
            {
                new(0,2,13,48), new(.18f,1,13,35), new(.40f,0,12,21), new(.56f,-2,11,8),
                new(.71f,3,12,3), new(1,0,0,0), new(1.14f,1,0,-3),
                new(1.35f,6,12,8), new(1.57f,2,13,25), new(1.83f,1,12,40), new(2,2,13,48)
            };

            static StrokeKey[] StrokePath(MeleeMotion style) => style switch
            {
                MeleeMotion.QuickJab => KnifePath,
                MeleeMotion.BladeArc => SabrePath,
                MeleeMotion.PolearmSweep => SweepPath,
                MeleeMotion.BluntSwing => HookPath,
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
                MeleeMotion.HammerSmash => v.Length + 2.75f - spacing,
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

            internal static Vector2 MeleeKick(Vector2 target, MeleeWeaponVisual v, float u)
            {
                var d = (target - Feet - Vector2.up * 11).normalized;
                float t = Mathf.InverseLerp(v.Contact, 1, u);
                var impulse = v.Motion switch
                {
                    MeleeMotion.QuickJab => new Vector2(1,-1),
                    MeleeMotion.BladeArc => new Vector2(2,-1),
                    MeleeMotion.PolearmSweep => new Vector2(2,1),
                    MeleeMotion.BluntSwing => new Vector2(3,1),
                    _ => new Vector2(2,1)
                };
                float give = Smooth(0,.19f,t) * (1 - Smooth(.34f,.91f,t));
                var offset = give * (d * impulse.x + Vector2.up * (impulse.y * Mathf.Abs(d.x)));
                return new Vector2(R(offset.x),R(offset.y));
            }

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

            void ArticulatedMelee(Vector2 target, MeleeWeaponVisual visual, float u, bool landed, bool metal)
            {
                var style = visual.Motion;
                var path = meleeNorth ? Rear.Path(visual) : StrokePath(style);
                float contact = visual.Contact;
                float pause = !landed ? 0 : style switch
                {
                    MeleeMotion.QuickJab or MeleeMotion.UnarmedStrike => .026f,
                    _ => .045f
                };
                float beat = u < contact ? u / contact : 1 + Mathf.InverseLerp(contact + pause, 1, u);
                int i = 0;
                while (i < path.Length - 2 && path[i+1].Time < beat) i++;
                StrokeKey a = path[i], b = path[i+1];
                float t = Mathf.InverseLerp(a.Time,b.Time,beat);
                meleePhase = (i + (t < .5f ? 0 : 1)) % 10;
                strike = beat >= .72f && beat < 1.45f;

                var line = target - Feet - 11 * Vector2.up;
                float direction = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                float aim = meleeNorth ? 0 : direction;
                var step = StrokeStep(visual, target, path[5], aim);
                float plant = Smooth(.19f,.97f,beat) * (1 - Smooth(1.36f,1.92f,beat));
                actorX = R(Feet.x + step.x * plant);
                actorY = R(Feet.y + step.y * plant);
                var pivot = new Vector2(actorX, actorY);
                shoulder = pivot + Socket(style, meleePhase, false);
                farShoulder = pivot + Socket(style, meleePhase, true);

                // Anticipation and recovery ease into each other. On release
                // the grip leads the tip and the blade accelerates to contact.
                float ease = Mathf.SmoothStep(0,1,t);
                bool thrust = style is MeleeMotion.QuickJab or MeleeMotion.UnarmedStrike;
                float handTime = i == 4 ? (thrust ? t * (.32f + .68f * t) : t * (1.55f - .55f * t))
                    : Mathf.Lerp(t,ease,.45f);
                float angleTime = i == 4 ? t * (.6f + .4f * t) : Mathf.Lerp(t,ease,.35f);
                float facing = Smooth(.34f,.98f,beat) * (1 - Smooth(1.26f,1.88f,beat));
                float angle = Mathf.Lerp(a.Angle,b.Angle,angleTime) + facing * aim;
                float spread = Mathf.Lerp(a.Spacing,b.Spacing,handTime);
                float projection = Mathf.Lerp(a.Projection,b.Projection,handTime);
                var axis = Rotate(Vector2.right,angle);
                var separation = axis * (spread * projection);
                float length = Exposed(visual, spread) * projection;
                float butt = Handle(visual) * projection - length;

                var edge = target;
                if (!landed)
                {
                    // A miss carries past the line without checking the wrist.
                    float through = Smooth(.78f,1.23f,beat);
                    var slip = style switch
                    {
                        MeleeMotion.QuickJab or MeleeMotion.UnarmedStrike => new Vector2(2,2),
                        MeleeMotion.BluntSwing or MeleeMotion.PolearmSweep or MeleeMotion.BladeArc => new Vector2(1,4),
                        _ => new Vector2(-2,-4)
                    };
                    edge += Rotate(slip * through, direction);
                }

                Vector2 Grip(StrokeKey key) => key.Time >= 1 && key.Time <= path[6].Time
                    ? edge + Rotate(key.Point,aim) - axis * length
                    : pivot + key.Point;
                // During the cut the hand moves to its final grip, not all the
                // way round a second arc opposite the turning blade.
                var entryGrip = edge - Rotate(Vector2.right, aim + path[5].Angle) * Exposed(visual,path[5].Spacing);
                var grip = Vector2.Lerp(Grip(a), i == 4 ? entryGrip : Grip(b), handTime);
                if (!meleeNorth && i == 4 && !thrust && style != MeleeMotion.BladeArc && style != MeleeMotion.PolearmSweep)
                    grip.x += Mathf.Sin(t * Mathf.PI) * (1.5f + 2 * Mathf.Max(0,-line.normalized.y));
                // A point or leading knuckle must not arrive a frame before
                // the receiver reacts. Reserve the last few pixels for entry.
                if (i == 4 && thrust && landed)
                    grip -= line.normalized * (1.7f * Mathf.Sin(t * Mathf.PI));
                grip = ReachGrip(grip,shoulder,farShoulder,separation);
                meleeHand = grip - separation;
                farHand = spread > 0 ? grip : GuardWrist(style, farShoulder, beat);
                meleeElbow = ElbowAt(shoulder, meleeHand, true);
                farElbow = ElbowAt(farShoulder, farHand, false);
                meleeEdge = grip + axis * length;

                bool fist = style == MeleeMotion.UnarmedStrike;
                DrawSleeve(back, farShoulder, farElbow, farHand, false);
                if (spread == 0) Gauntlet(back, farHand, 48, false, fist);
                DrawSleeve(front, shoulder, meleeElbow, meleeHand, true);
                if (!fist) PaintMeleeWeapon(visual, grip, angle, length, butt, u);
                if (spread > 0) Gauntlet(meleeNorth ? back : front, farHand, angle, false, false);
                Gauntlet(meleeNorth && spread > 0 ? back : front, meleeHand, angle, true, fist);
                if (landed && u >= contact) MeleeDebris(visual, target, direction, u, metal);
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

            // Small material fragments leave the actual hit location. A short
            // electrical discharge and embers have no visible life on a miss.
            void MeleeDebris(MeleeWeaponVisual v, Vector2 target, float aim, float u, bool metal)
            {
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
                for (int i=0; i<count; i++)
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
