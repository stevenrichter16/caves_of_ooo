using CavesOfOoo.Core;
using UnityEngine;
using Bodies = CavesOfOoo.Rendering.PeatWorksFigures.MeleeBodies;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        // The stop can be four rows away, beyond the player's action plane.
        // A sliding landing kicks up dirt. Only a collision throws sparks.
        internal static void PaintSlamLanding(Sheet sheet, float age, Vector2 direction, bool collision)
        {
            sheet.Clear();
            var feet = new Vector2(76, 45);
            float u = age / .31f;
            for (int i = 0; i < 12; ++i)
            {
                float k = Mathf.Clamp01((u - .045f * (i % 4)) * 1.23f);
                int s = i % 2 == 0 ? 1 : -1;
                var p = feet + new Vector2(s * (3 + k * (4 + i % 6)), 4 * k * (1 - k) * (1 + i % 4));
                p += direction * (k * (collision ? -5 : 4));
                sheet.Line(R(p.x), R(p.y), R(p.x) + s * 2, R(p.y), i % 4 == 0 ? Straw : Steel, 1, R(184 * (1 - k)));
            }
            if (collision && age < .185f)
            {
                var point = feet + Vector2.up * 10 + direction * 7;
                float f = Mathf.Sqrt(age / .185f);
                var side = new Vector2(-direction.y, direction.x);
                for (int i = -5; i <= 5; i++)
                {
                    var v = (side * i - direction * (1 + Mathf.Abs(i) % 3)).normalized * (11 + i * i % 7);
                    var a = point + v * f;
                    var b = a - v * (.38f * (1 - f));
                    sheet.Line(R(a.x), R(a.y), R(b.x), R(b.y), i % 2 == 0 ? White : Gold, 1, R(255 * (1 - f * f)));
                }
            }
            sheet.Flush();
        }

        internal sealed partial class WorkArt
        {
            private void KnockbackStroke(MeleeBeat beat, Vector2 mark, Vector2 line, float length, float offset,
                float span, ref Vector2 origin, ref Vector2 hand, ref float angle, ref Vector2 free)
            {
                bool pound = beat.Ability == MeleeAbility.GroundPound;
                float load = beat.At(.015f, beat.Drive * .90f);
                // Accelerate into the last frame instead of settling onto
                // the mark while the strike is still in the air.
                float weight = Mathf.InverseLerp(beat.Drive, beat.Contact, beat.Progress * beat.Duration);
                float drive = weight * (.21f + .79f * weight);
                float press = beat.At(beat.Contact, beat.Stop);
                float carry = beat.At(beat.Stop, beat.Pull);
                float draw = beat.At(beat.Pull, beat.Clear);
                float reset = beat.At(beat.Clear, beat.End - .022f);
                var ready = hand;
                float guard = angle;
                Vector2 target, wind, caught;
                float backAngle, contactAngle;
                if (pound)
                {
                    float rise = beat.At(.10f, .283f);
                    float lift = rise * (1 - drive);
                    origin.y += 3 * lift;
                    wind = Vector2.Lerp(new Vector2(6, 6), new Vector2(meleeNorth ? 6 : -4, 21), rise);
                    target = Feet + new Vector2(meleeNorth ? 10 : 9, meleeNorth ? 5 : 2);
                    backAngle = Mathf.Lerp(15, meleeNorth ? 63 : 142, rise);
                    contactAngle = (meleeNorth ? -54 : -40) + (meleeNorth ? -1 : 1) * offset * 4;
                    caught = new Vector2(7, 7);
                    free = Vector2.Lerp(free, new Vector2(-6, 2), lift);
                }
                else
                {
                    // Counter-wind at belt height. Strike through the ribs,
                    // freeze for the compression, then carry the head past.
                    wind = meleeNorth ? new Vector2(10, 9) : new Vector2(-9, 10);
                    backAngle = meleeNorth ? -19 : 168;
                    var d = mark - Feet - Vector2.up * 10;
                    contactAngle = meleeNorth ? 103 : Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + offset * 4;
                    target = mark + line * (1.5f * press + 5 * carry) + Vector2.up * (5 * carry);
                    caught = new Vector2(7, 17);
                    free = Vector2.Lerp(free, new Vector2(-6, -2), load * (1 - reset));
                    origin += line * (drive * 1.75f - load) * (1 - draw);
                }
                angle = Mathf.Lerp(guard, backAngle, load);
                angle = Mathf.Lerp(angle, contactAngle, drive);
                if (!pound) angle += (meleeNorth ? -1 : 1) * (6 * press + 31 * carry);
                angle = Mathf.LerpAngle(angle, pound ? -12 : 75, draw);
                angle = Mathf.LerpAngle(angle, guard, reset);

                var axis = Rotate(Vector2.right, angle);
                var grip = target - Rotate(new Vector2(length, meleeNorth ? offset : -offset), angle);
                var near = Bodies.BladeShoulder(beat.Ability, meleePhase, false, meleeNorth);
                var far = Bodies.BladeShoulder(beat.Ability, meleePhase, true, meleeNorth);
                var ask = grip - origin;
                origin += (ask - ReachGrip(ask, near, far, axis * span)) * (drive * drive * (1 - draw));
                hand = Vector2.Lerp(ready, wind, load);
                hand = Vector2.Lerp(hand, grip - origin, drive * drive);
                hand.y += (pound ? 1 : 3) * Mathf.Sin(drive * Mathf.PI);
                hand = Vector2.Lerp(hand, caught, draw);
                hand = Vector2.Lerp(hand, ready, reset);
            }

            private void KnockbackEffects(MeleeBeat beat, Vector2 mark, Vector2 line, float age)
            {
                if (age < 0 || age >= .51f) return;
                if (beat.Ability == MeleeAbility.Slam)
                {
                    DustKick(age / .28f, 1);
                    FocusStar(mark, 6, GoldLight, 1 - age / .102f);
                    var side = new Vector2(-line.y, line.x);
                    float f = Mathf.Sqrt(Mathf.Clamp01(age / .18f));
                    for (int i = -10; i <= 10 && f < 1; ++i)
                    {
                        float k = i / 10f;
                        var p = mark + side * (k * 12 * f) + line * (f * (10 - 8 * k * k));
                        front.Dot(R(p.x), R(p.y), i % 3 == 0 ? White : Gold, R(238 * (1 - f * f)));
                    }
                    return;
                }

                var ground = Feet + new Vector2(meleeNorth ? 10 : 9, meleeNorth ? 5 : 2);
                FocusStar(ground, 6, White, 1 - age / .108f);
                // Fractures draw out from the planted weapon as a broken
                // amber rim passes. The rear half goes behind the traveler.
                for (int j = 0; j < 8; j++)
                {
                    var along = Rotate(Vector2.right, j * 45 + 19);
                    var last = ground;
                    for (int i = 1; i <= 4; ++i)
                    {
                        if (age < i * .022f) break;
                        var p = ground + along * (i * (3 + j % 3)) + new Vector2(along.y, -along.x) * (i % 2 == 0 ? 1 : -1);
                        p.y = Mathf.Lerp(ground.y, p.y, .64f);
                        back.Line(R(last.x), R(last.y), R(p.x), R(p.y), Ink, 1, R(174 * (1 - beat.At(.706f, .976f))));
                        last = p;
                    }
                }
                float phase = Mathf.Clamp01(age / .397f);
                float radius = 2 + 36 * (1 - (1 - phase) * (1 - phase));
                var centre = Vector2.Lerp(ground, Feet + Vector2.up * 2, Mathf.Clamp01(phase * 3));
                for (int i = 0; i < 192 && phase < 1; i++)
                {
                    if (i % 19 >= 16 || phase > .43f && i % 7 == 1) continue;
                    var dir = Rotate(Vector2.right, i * 1.875f);
                    dir.y *= .72f;
                    var p = centre + dir * radius;
                    var layer = dir.y < -.18f ? front : back;
                    int fade = R(233 * (1 - phase * phase));
                    layer.Dot(R(p.x), R(p.y) - 1, Tan, fade / 2);
                    layer.Dot(R(p.x), R(p.y), i % 4 == 0 ? White : GoldLight, fade);
                    if (i % 13 < 8)
                    {
                        p -= dir * (1 + 6 * phase);
                        layer.Dot(R(p.x), R(p.y), Straw, fade / 2);
                    }
                }
                for (int i = 0; i < 25; ++i)
                {
                    float u = (age - .009f * (i % 8)) / .386f;
                    if (u < 0 || u >= 1) continue;
                    var dir = Rotate(Vector2.right, 137 * i);
                    dir.y *= .65f;
                    var p = ground + dir * (u * (12 + i % 6 * 4));
                    p.y += 4 * u * (1 - u) * (4 + i % 9);
                    var layer = dir.y < 0 ? front : back;
                    layer.Box(R(p.x), R(p.y), 1 + i % 2, 2, Deep, R(229 * (1 - u * u)));
                    layer.Dot(R(p.x), R(p.y) + 1, i % 3 == 0 ? Straw : Silver, R(240 * (1 - u * u)));
                }
            }
        }
    }
}
