using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            private void FocusStar(Vector2 point, int size, int color, float light)
            {
                if (light <= 0) return;
                int x = R(point.x), y = R(point.y), h = R(size * light);
                front.Line(x - h, y, x + h, y, color, 1, R(222 * light));
                front.Line(x, y - h, x, y + h, color, 1, R(222 * light));
                front.Dot(x, y, White, R(255 * light));
            }

            private void SkillArc(MeleeWeaponVisual v, MeleeBeat beat, float time, Vector2 grip, float angle, float radius)
            {
                if (time < beat.Drive || time >= beat.Contact + .036f) return;
                float speed = beat.At(beat.Drive, beat.Contact) * (1 - beat.At(beat.Contact, beat.Contact + .036f));
                bool rising = beat.Ability is MeleeAbility.Disarm or MeleeAbility.ChargingStrike;
                float sweep = (meleeNorth || rising ? -1 : 1) * (beat.Ability == MeleeAbility.Conk ? 45 : 69);
                for (int band = 0; band < 2; band++)
                {
                    var last = meleeEdge;
                    for (int j = 0; j < 10; j++)
                    {
                        float u = (j + 1) * .1f;
                        var point = grip + Rotate(Vector2.right * (radius + 1 - 3 * band), angle + sweep * speed * u);
                        if (j > 0)
                            back.Line(R(last.x), R(last.y), R(point.x), R(point.y),
                                band == 0 ? v.TrailColor : v.PrimaryColor, 1, R(205 * speed * (1 - u)));
                        last = point;
                    }
                }
            }

            private void SpinWake(MeleeWeaponVisual v, float time, float angle, float extension)
            {
                if (time < MeleeBeat.SpinStart || extension <= 0) return;
                var center = Feet + Vector2.up * 11;
                float spread = Mathf.Min((time - MeleeBeat.SpinStart) * 610, 134);
                for (int j = 0; j < 3; j++)
                {
                    Vector2 last = default;
                    for (int i = 0; i <= 36; i++)
                    {
                        float k = i / 36f;
                        var dir = Rotate(Vector2.right, angle + (spread - 16 * j) * k);
                        dir.y *= 1.2f;
                        var next = center + dir * ((v.Geometry == MeleeGeometry.Hatchet ? 18 : 20) - j * 2 - k * k * 3) * extension;
                        var layer = dir.y > 0 ? back : front;
                        if (i > 0 && (i < 25 || j == 0))
                            layer.Line(R(last.x), R(last.y), R(next.x), R(next.y), j == 0 ? v.HighlightColor : v.TrailColor,
                                1, R((202 - 45 * j) * extension * (1 - k)));
                        last = next;
                    }
                }
            }

            private void DustKick(float age, float direction)
            {
                if (age < 0 || age >= 1) return;
                for (int i = 0; i < 8; i++)
                {
                    float u = Mathf.Clamp01(age * 1.45f - .055f * i);
                    int x = R(Feet.x - direction * (2 + (i % 3 + 1) * u * 4));
                    int y = R(Feet.y + 1 + (1 + i % 5) * 4 * u * (1 - u));
                    back.Line(x, y, x + R(direction * (i % 3) * u), y, i % 3 == 0 ? Gold : Tan, 1, R(190 * (1 - u)));
                }
            }

            private void SpinContacts(MeleeSequence action, float t)
            {
                foreach (var cut in action.Sweep)
                {
                    var cell = cut.Cell;
                    if (!cell.IsVisible || !cell.Explored) continue;
                    float age = t - MeleeBeat.SweepTime(action.Contact, cell);
                    if (age < 0 || age >= .24f || cut.Result.Outcome is MeleeStrikeOutcome.NaturalMiss or MeleeStrikeOutcome.Cancelled) continue;
                    var delta = new Vector2(16 * (cell.X - action.Contact.X), 24 * (action.Contact.Y - cell.Y));
                    var dir = delta.normalized;
                    var at = Feet + Vector2.up * 11 + delta - dir * 6;
                    var side = new Vector2(dir.y, -dir.x);
                    bool flesh = cut.Result.ActualDamage > 0 && MeleeImpact.Surface(cut.Target) == ThrustMaterial.Flesh;
                    int stain = flesh ? MeleeImpact.Blood(cut.Target.GetTag("BloodColor", "&r")) : Steel;
                    FocusStar(at, 5, flesh ? GoldLight : Foam, Mathf.Max(0, 1 - age / .09f));
                    for (int i = -1; i <= 1; i++)
                    {
                        float k = age / .23f;
                        var velocity = side * (10 + 3 * i) + dir * (6 + 6 * i);
                        if (flesh) BloodDrop(at, velocity + Vector2.up * 6, k, stain);
                        else
                        {
                            var p = at + velocity * k;
                            front.Dot(R(p.x), R(p.y), GoldLight, R(245 * (1 - k)));
                        }
                    }
                }
            }

            private void WeaponSkillEffects(MeleeBeat beat, MeleeImpact impact, MeleeSequence action, MeleeWeaponVisual v,
                MeleeWeaponVisual dropped, Vector2 mark, Vector2 entry, Vector2 line, Vector2 axis, float t, int facing)
            {
                float age = t - beat.Contact;
                if (beat.Ability is MeleeAbility.Slam or MeleeAbility.GroundPound)
                {
                    KnockbackEffects(beat, mark, line, age);
                    return;
                }
                if (beat.Ability == MeleeAbility.Disengage)
                {
                    DustKick((t - .105f) / .256f, -1);
                    DustKick((t - .427f) / .238f, 1);
                    float flash = beat.At(.104f, .175f) * (1 - beat.At(.305f, .45f));
                    var tail = meleeEdge - axis * (11 * flash);
                    back.Line(R(meleeEdge.x), R(meleeEdge.y) + 2, R(tail.x), R(tail.y) + 2, v.TrailColor, 1, R(177 * flash));
                    return;
                }
                if (beat.Ability == MeleeAbility.ChargingStrike)
                {
                    DustKick((t - .05f) / .196f, 1);
                    DustKick((t - .21f) / .215f, 1);
                }
                if (beat.Ability == MeleeAbility.Whirlwind)
                {
                    SpinContacts(action, t);
                    DustKick((t - .42f) / .24f, 1);
                    return;
                }
                if (beat.Ability == MeleeAbility.EnGarde)
                {
                    float guard = beat.At(.233f, .345f) * (1 - beat.At(.509f, .69f));
                    var p = Vector2.Lerp(meleeHand, meleeEdge, beat.At(.24f, .514f));
                    FocusStar(p, 3, Foam, guard);
                    var center = Feet + (meleeNorth ? new Vector2(0, 18) : new Vector2(5, 11));
                    for (int i = -9; i <= 9; i++)
                    {
                        var a = center + Rotate(Vector2.right * 10, (meleeNorth ? 90 : 0) + i * 6);
                        back.Dot(R(a.x), R(a.y), i == 0 ? White : Foam, R(172 * guard * (1 - Mathf.Abs(i) / 11f)));
                    }
                    return;
                }
                if (age < 0) return;
                if (beat.Ability == MeleeAbility.Berserk)
                {
                    DustKick(age / .23f, 1);
                    DustKick(age / .23f, -1);
                    for (int i = 0; i < 19; i++)
                    {
                        float u = (age - .014f * (i % 8)) / .465f;
                        if (u < 0 || u >= 1) continue;
                        int side = i % 2 == 0 ? -1 : 1;
                        int x = R(Feet.x + side * (6 + i % 6 + u * 5 + 2 * Mathf.Sin(i + 8 * u)));
                        int y = R(Feet.y + 3 + u * (18 + i % 11));
                        back.Line(x, y, x - side, y - R((1 - u) * 4), Red, 1, R(236 * (1 - u)));
                        back.Dot(x, y, i % 4 == 0 ? GoldLight : Fire, R(240 * (1 - u)));
                    }
                    FocusStar(meleeEdge, 4, Gold, Mathf.Max(0, 1 - age * 7));
                    return;
                }
                if (beat.Self || !beat.Connects) return;
                if (beat.Hit || beat.Blocked || beat.EffectOnly)
                    StrikeBurst(mark, line, impact, beat.Ability == MeleeAbility.ChargingStrike ? 11 : 7);
                if (beat.Hit && impact.Material == ThrustMaterial.Flesh &&
                    beat.Ability is MeleeAbility.FollowThrough or MeleeAbility.HookAndDrag)
                    SwordBlood(impact, mark, entry, new Vector2(-axis.y, axis.x), axis, facing);
                if (beat.Blocked || beat.Hit && impact.Material != ThrustMaterial.Flesh)
                    ThrustDebris(impact, mark, entry, axis);
                if (beat.Hit && v.Element != MeleeElement.None) ThrustElement(v, impact, mark, facing);

                switch (beat.Ability)
                {
                    case MeleeAbility.Conk when beat.Rider:
                        for (int i = 0; i < 3; i++)
                        {
                            float w = age * 14 + i * 2 * Mathf.PI / 3;
                            var p = mark + new Vector2(7 * Mathf.Cos(w), 4 + Mathf.Sin(w) * 2.7f);
                            FocusStar(p, 2, Gold, (.78f + .22f * Mathf.Sin(w)) * (1 - beat.At(.525f, .696f)));
                        }
                        break;
                    case MeleeAbility.ChargingStrike when beat.Hit:
                        if (age < .15f)
                        {
                            float u = Mathf.Sqrt(age / .15f);
                            for (int j = -10; j <= 10; j++)
                            {
                                var p = mark + Rotate(line, j * 7) * (3 + u * 11);
                                front.Dot(R(p.x), R(p.y), GoldLight, R(212 * (1 - u)));
                            }
                        }
                        break;
                    case MeleeAbility.Disarm when dropped.Key != null:
                        // One arc, a short bounce, then the real floor pickup takes over.
                        float flight = Mathf.Clamp01(age / .468f);
                        var landing = Feet + new Vector2(16 * (action.Contact.X - action.Origin.X) * facing,
                            24 * (action.Origin.Y - action.Contact.Y) + 3);
                        var hilt = Vector2.Lerp(mark, landing, flight);
                        hilt.y += 64 * flight * (1 - flight);
                        hilt.x += 10 * Mathf.Sin(Mathf.PI * flight);
                        float bounce = Mathf.Clamp01((age - .468f) / .102f);
                        hilt.y += 9 * bounce * (1 - bounce);
                        if (bounce < 1)
                            SkillWeapon(dropped, hilt, 41 + 321 * flight + 12 * Mathf.Sin(Mathf.PI * bounce),
                                dropped.Length * .78f, 2, flight);
                        break;
                    case MeleeAbility.RendArmor:
                        for (int i = 0; i < 8; i++)
                        {
                            float k = (age - (i > 2 ? .168f : 0)) / .35f;
                            if (k < 0 || k >= 1) continue;
                            int h = i % 3 + 1;
                            int px = R(entry.x + (i % 2 == 0 ? -1 : 1) * (5 + i) * k);
                            int py = R(entry.y + k * (8 + 6 * h) - 33 * k * k);
                            int alpha = R(255 * (1 - k * k));
                            front.Box(px - 1, py - 1, h + 1, 3, Iron, alpha);
                            front.Line(px, py, px + h - 1, py + (i % 2), i % 3 == 0 ? Gold : Silver, 1, alpha);
                            front.Dot(px, py, White, alpha);
                        }
                        break;
                }
            }
        }
    }
}
