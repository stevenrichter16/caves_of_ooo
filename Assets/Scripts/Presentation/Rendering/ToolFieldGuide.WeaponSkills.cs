using CavesOfOoo.Core;
using UnityEngine;
using Bodies = CavesOfOoo.Rendering.PeatWorksFigures.MeleeBodies;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal bool turnLeft;

            // The hand axe has a dedicated pixel profile shared with its
            // ordinary chop. The other heads come from the weapon atlas.
            private void SkillWeapon(MeleeWeaponVisual v, Vector2 grip, float angle, float length, float butt, float u)
            {
                if (v.Geometry == MeleeGeometry.Hatchet) PaintHandAxe(grip, angle);
                else PaintMeleeWeapon(v, grip, angle, length, butt, u, pointFirst: true);
            }

            static int SkillPose(MeleeBeat beat, float t)
            {
                if (beat.Ability == MeleeAbility.Whirlwind && t >= beat.Drive && t < beat.Clear)
                    return t < .271f ? 4 : t < .385f ? 5 : t < .465f ? 6 : t < .53f ? 7 :
                        t < .65f ? 8 : t < .73f ? 6 : 4;
                if (beat.Ability == MeleeAbility.ChargingStrike && t >= .058f && t < beat.Drive)
                    return t < .111f ? 2 : t < .154f ? 3 : t < .204f ? 2 : 3;
                if (t < beat.Drive) return t < .028f ? 0 : t < beat.Drive * .46f ? 1 : t < beat.Drive * .78f ? 2 : 3;
                if (t < beat.Contact) return t < Mathf.Lerp(beat.Drive, beat.Contact, .75f) ? 4 : 5;
                if (t < beat.Stop) return 5;
                if (t < beat.Pull) return t < Mathf.Lerp(beat.Stop, beat.Pull, .72f) ? 6 : 7;
                if (t < beat.Clear) return t < Mathf.Lerp(beat.Pull, beat.Clear, .48f) ? 7 : 8;
                float reset = beat.At(beat.Clear, beat.End);
                return reset < .37f ? 9 : reset < .85f ? 10 : 11;
            }

            // All points are on the 16 x 24 grid. The head of an axe strikes
            // below its shaft, so solve for the actual last pixel of the edge.
            internal void WeaponSkillFrame(int x, int y, MeleeWeaponVisual v, MeleeBeat beat, MeleeImpact impact,
                int facing, MeleeSequence action, MeleeWeaponVisual dropped, bool stepping)
            {
                back.Clear();
                front.Clear();
                lean = crouch = lodgeDepth = thrustDepth = 0;
                moving = turnLeft = false;
                thrustStain = 0;
                meleeNorth = impact.North;
                float t = beat.Progress * beat.Duration;
                var kind = beat.Ability;
                meleePhase = SkillPose(beat, t);
                strike = t >= beat.Drive && t < beat.Clear;
                bool spin = kind == MeleeAbility.Whirlwind;
                bool sword = kind == MeleeAbility.FollowThrough;
                bool hook = kind == MeleeAbility.HookAndDrag;
                bool split = kind == MeleeAbility.RendArmor;
                bool conk = kind == MeleeAbility.Conk;
                bool disarm = kind == MeleeAbility.Disarm;
                bool charge = kind == MeleeAbility.ChargingStrike;
                float space = v.IsSpear ? 5 : v.Geometry is MeleeGeometry.Greatsword or MeleeGeometry.Battleaxe
                    or MeleeGeometry.Maul || v.Geometry == MeleeGeometry.Warhammer && v.Key != "ThunderHammer" ? 3.75f : 0;
                float length = v.Geometry == MeleeGeometry.Hatchet ? 7.5f : Exposed(v, space);
                float offset = v.IsOverhead ? HeadOffset(v) : 0;
                float guard = meleeNorth ? 57 : v.IsThrust ? 26 : 54;
                var ready = meleeNorth ? new Vector2(7, 12) : new Vector2(4, 10);
                var hand = ready;
                float angle = guard;
                var mark = new Vector2(x, y);
                var line = new Vector2(impact.Direction.x * facing, impact.Direction.y);
                var origin = Feet;
                var free = new Vector2(meleeNorth ? -3 : 4, 2);
                float load = beat.At(.013f, beat.Drive);
                float push = Mathf.InverseLerp(beat.Drive, beat.Contact, t);
                float drive = push * (.23f + .77f * push);
                float check = beat.At(beat.Contact, beat.Stop);
                float release = beat.Blocked ? beat.Contact : beat.Connects || beat.Self ? beat.Pull : beat.Stop;
                float draw = beat.At(release, beat.Clear);
                float reset = beat.At(beat.Clear, beat.End - .018f);
                float plant = beat.At(beat.Drive * .48f, beat.Contact) * (1 - beat.At(beat.Clear, beat.End - .03f));
                float reach = drive * (1 - draw);
                var entry = mark + new Vector2(impact.Shift.x * facing, impact.Shift.y);
                float spinAngle = 0;

                if (spin)
                {
                    spinAngle = 112.5f - 360 * Mathf.Clamp((t - MeleeBeat.SpinStart) / MeleeBeat.SpinPeriod, 0, 1.076f);
                    var radial = Rotate(Vector2.right, spinAngle);
                    turnLeft = radial.x < -.28f && t > .24f && t < .715f;
                    meleeNorth = radial.y > .64f && t > .145f && t < .79f;
                    float flare = beat.At(.081f, beat.Drive + .064f) * (1 - beat.At(.758f, .98f));
                    var rim = radial * (v.Geometry == MeleeGeometry.Hatchet ? 15.5f : 18.5f);
                    rim.y *= 1.27f;
                    var aim = new Vector2(rim.x, rim.y + 1);
                    angle = Mathf.LerpAngle(guard, spinAngle + (meleeNorth ? -12 : 12), flare);
                    hand = Vector2.Lerp(ready, Vector2.up * 10 + aim -
                        Rotate(new Vector2(length, (meleeNorth ? 1 : -1) * offset), angle), flare);
                    free = -radial * 5 + Vector2.up;
                    origin += radial * (1.65f * flare);
                    SpinWake(v, t, spinAngle, flare);
                }
                else if (kind is MeleeAbility.Slam or MeleeAbility.GroundPound)
                {
                    KnockbackStroke(beat, mark, line, length, offset, space, ref origin, ref hand, ref angle, ref free);
                }
                else if (beat.Self)
                {
                    if (kind == MeleeAbility.EnGarde)
                    {
                        // A quiet salute snaps out to a level, guarded point.
                        var salute = new Vector2(meleeNorth ? 9 : 7, 14);
                        hand = Vector2.Lerp(ready, salute, load);
                        hand = Vector2.Lerp(hand, new Vector2(meleeNorth ? 6 : 8, 10), beat.At(beat.Drive, beat.Contact));
                        angle = Mathf.Lerp(guard, 89, load);
                        angle = Mathf.Lerp(angle, meleeNorth ? 105 : 12, drive);
                        angle += (meleeNorth ? -1 : 1) * (8 * check + 11 * draw);
                        free = Vector2.Lerp(free, new Vector2(-5, 4), plant);
                    }
                    else if (kind == MeleeAbility.Berserk)
                    {
                        // Tuck across the chest and heave the axe above the hood.
                        float roar = beat.At(beat.Drive, beat.Contact);
                        float strain = Mathf.Sin(58 * t) * check * (1 - draw);
                        hand = Vector2.Lerp(ready, new Vector2(5, 5), load);
                        hand = Vector2.Lerp(hand, new Vector2(meleeNorth ? 6 : -4, 20 + strain), roar);
                        angle = Mathf.Lerp(guard, meleeNorth ? 10 : 18, load);
                        angle = Mathf.Lerp(angle, meleeNorth ? 61 : 126, roar) + 4 * strain;
                        hand = Vector2.Lerp(hand, ready + Vector2.right * 2, draw);
                        angle = Mathf.Lerp(angle, 72, draw);
                        free = Vector2.Lerp(free, new Vector2(meleeNorth ? -5 : 6, 5), roar * (1 - draw));
                    }
                    else
                    {
                        // In retreat, keep the point towards the abandoned cell.
                        // An empty charge keeps the club tucked and has no impact.
                        float flee = beat.At(.06f, .185f) * (1 - beat.At(.42f, .58f));
                        angle = Mathf.Lerp(guard, charge ? 141 : meleeNorth ? 97 : 5, flee);
                        hand = Vector2.Lerp(ready, new Vector2(charge ? -4 : 8, charge ? 12 : 10), flee);
                        float hop = Mathf.Sin(Mathf.PI * beat.At(.119f, .431f));
                        origin.y += charge ? Mathf.Abs(Mathf.Sin(31 * t)) * 2 * flee : hop * 3;
                        free = Vector2.Lerp(free, new Vector2(charge ? 5 : -6, -3), flee);
                    }
                    hand = Vector2.Lerp(hand, ready, reset);
                    angle = Mathf.LerpAngle(angle, guard, reset);
                }
                else
                {
                    // Sword shears level. Hook reaches round the far shoulder.
                    // Disarm starts underneath the grip and Conk strikes the crown.
                    var relative = mark - Feet - Vector2.up * 11;
                    float bearing = Mathf.Atan2(relative.y, relative.x) * Mathf.Rad2Deg;
                    float aim = meleeNorth ? (sword ? 105 : hook ? 86 : conk ? 108 : disarm ? 112 : 91) :
                        sword ? Mathf.Abs(line.y) < .2f ? 0 : bearing :
                        Mathf.Clamp(bearing + (hook ? 26 : split ? 32 : conk ? -12 : disarm ? -8 : 13), -89, 86);
                    var wind = meleeNorth ? new Vector2(10, disarm ? 6 : 16) :
                        sword ? new Vector2(-7, 18) : hook ? new Vector2(-9, 14) : split ? new Vector2(-4, 20) :
                        conk ? new Vector2(1, 20) : disarm ? new Vector2(-5, 5) : new Vector2(-5, 9);
                    float cock = meleeNorth ? (conk ? 14 : split ? -12 : disarm ? -36 : -19) :
                        sword ? 156 : hook ? 153 : split ? 154 : conk ? 112 : disarm ? -153 : -167;
                    float pass = !beat.Connects ? beat.At(beat.Contact, beat.Stop) : 0;
                    var catchPoint = meleeNorth ? new Vector2(9, disarm ? 18 : 13) :
                        sword ? new Vector2(6, 12) : hook ? new Vector2(-5, 8) : split ? new Vector2(-3, 18) :
                        conk ? new Vector2(5, 17) : disarm ? new Vector2(6, 18) : new Vector2(1, 13);
                    float caught = meleeNorth ? 43 : sword ? 24 : hook ? 56 : split ? 99 :
                        conk ? 82 : disarm ? 94 : 75;
                    hand = Vector2.Lerp(ready, wind, load);
                    angle = Mathf.Lerp(guard, cock, load);
                    angle = Mathf.Lerp(angle, aim, drive);
                    angle += (meleeNorth ? -1 : 1) * (hook ? 20 * check : split ? -9 * check :
                        disarm ? 33 * check : charge ? 13 * check : 0);
                    angle += (disarm || charge ? 1 : -1) * (meleeNorth ? -1 : 1) * (sword ? 0 : 41) * pass;
                    angle = Mathf.LerpAngle(angle, caught, draw);
                    angle = Mathf.LerpAngle(angle, guard, reset);
                    var axis = Rotate(Vector2.right, angle);
                    var relativeEdge = Rotate(new Vector2(length, (meleeNorth ? 1 : -1) * offset), angle);
                    var grip = entry - relativeEdge + axis * impact.Depth;
                    grip += (new Vector2(-line.y, line.x) * 5 + line * 3) * pass;
                    if (sword && beat.Hit) grip += line * (2 * draw);
                    if (conk) origin.y += 2 * Mathf.Sin(Mathf.PI * beat.At(.081f, beat.Contact));
                    if (charge) origin.y += 2 * Mathf.Abs(Mathf.Sin(31 * t)) * (1 - push);
                    origin += line * (plant * (charge ? 1 : .65f) - (hook ? draw * (1 - reset) * 3 : 0));
                    var socket = Bodies.BladeShoulder(kind, meleePhase, false, meleeNorth);
                    var other = Bodies.BladeShoulder(kind, meleePhase, true, meleeNorth);
                    var request = grip - origin;
                    // Shift the feet to keep the edge seated without stretching the arm.
                    origin += (request - ReachGrip(request, socket, other, axis * space)) * reach;
                    hand = Vector2.Lerp(hand, grip - origin, push * (1.65f - .65f * push));
                    hand += new Vector2(meleeNorth ? 3 : 0, disarm ? -2 : charge ? 0 : 4) * Mathf.Sin(push * Mathf.PI);
                    hand = Vector2.Lerp(hand, catchPoint, draw);
                    hand = Vector2.Lerp(hand, ready, reset);
                    free = Vector2.Lerp(free, new Vector2(hook ? 5 : -5, hook || disarm ? 1 : -3), plant);
                    if (beat.Hit && impact.Material == ThrustMaterial.Flesh)
                    {
                        thrustDepth = impact.Depth;
                        if (t >= beat.Pull && (sword || hook)) thrustStain = impact.Stain;
                    }
                    if (stepping) free.y += Mathf.Sin(reset * Mathf.PI) * 3;
                }

                actorX = R(origin.x);
                actorY = R(origin.y);
                var pivot = new Vector2(actorX, actorY);
                var near = Bodies.BladeShoulder(kind, meleePhase, false, meleeNorth);
                var far = Bodies.BladeShoulder(kind, meleePhase, true, meleeNorth);
                if (turnLeft) { near.x *= -1; far.x *= -1; }
                shoulder = pivot + near;
                farShoulder = pivot + far;
                var along = Rotate(Vector2.right, angle);
                var span = along * space;
                var lead = ReachGrip(pivot + hand, shoulder, farShoulder, span);
                meleeHand = lead - span;
                farHand = space > 0 ? lead : farShoulder + free;
                meleeEdge = lead + Rotate(new Vector2(length, (meleeNorth ? 1 : -1) * offset), angle);
                meleeElbow = ElbowAt(shoulder, meleeHand, true, space > 0);
                farElbow = ElbowAt(farShoulder, farHand, false, space > 0);
                var arm = meleeNorth ? back : front;
                if (disarm && dropped.Key != null && t < beat.Contact)
                    SkillWeapon(dropped, mark, 41, dropped.Length * .78f, 2, 0);
                DrawSleeve(back, farShoulder, farElbow, farHand, false);
                if (space == 0) Gauntlet(back, farHand, 50, false, false);
                DrawSleeve(arm, shoulder, meleeElbow, meleeHand, true);
                if (!beat.Self || kind == MeleeAbility.GroundPound) SkillArc(v, beat, t, lead, angle, length);
                SkillWeapon(v, lead, angle, length, Mathf.Max(3.5f, Handle(v) - length), beat.Progress);
                if (space > 0) Gauntlet(arm, farHand, angle, false, false);
                Gauntlet(arm, meleeHand, angle, true, false);
                WeaponSkillEffects(beat, impact, action, v, dropped, mark, entry, line, along, t, facing);
                back.Flush();
                front.Flush();
            }
        }
    }
}
