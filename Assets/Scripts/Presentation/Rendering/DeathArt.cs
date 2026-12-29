using System;
using CavesOfOoo.Core;
using UnityEngine;
using Motion = CavesOfOoo.Rendering.ToolFieldGuide.MeleeMotion;

namespace CavesOfOoo.Rendering
{
    internal enum DeathStyle
    {
        None, Stab, Impale, Slash, Chop, Blow, Crush, Stagger,
        Freeze, Burn, Dissolve, Shock,
        LastKnot, BloomWarden, BloomHound,
        Shale, Spines, SeedFlight, LanternDust, GlassHeart, GreatMaw, Constrict, Masonry, Burrow, WardIron,
        Poison
    }

    // Draw from the victim's own palette and transparent shape. The feet,
    // pelvis and ribs have separate pivots. All lengths are in world pixels.
    internal sealed partial class DeathArt : IDisposable
    {
        internal static DeathStyle Choose(Entity victim, Damage cause, Entity weapon, Motion? stroke)
        {
            if (cause?.IsAcidDamage() == true) return DeathStyle.Dissolve;
            if (cause?.IsHeatDamage() == true || cause?.FatalAffliction == BodyAffliction.Burning) return DeathStyle.Burn;
            if ((cause?.FatalAffliction == BodyAffliction.Poison || cause?.HasAttribute("Poison") == true) &&
                !cause.IsColdDamage() && !cause.IsElectricDamage()) return DeathStyle.Poison;
            if (cause?.IsColdDamage() == true || victim.HasEffect<FrozenEffect>()) return DeathStyle.Freeze;
            if (cause?.IsElectricDamage() == true) return DeathStyle.Shock;
            if (victim.HasEffect<BurningEffect>()) return DeathStyle.Burn;
            // Capture the infection before Died clears it. A cured creature
            // can keep its original blueprint without erupting on death.
            if (victim.HasEffect<BloomedEffect>())
                return victim.GetProperty("Anatomy") == "Quadruped"
                    ? DeathStyle.BloomHound : DeathStyle.BloomWarden;

            var lore = CreatureStyle(victim);
            if (lore != DeathStyle.None) return lore;

            // Use the weapon that dealt this loss, including the off hand.
            if (weapon != null && !weapon.HasTag("Creature") && !weapon.HasTag("Player"))
                stroke = ToolFieldGuide.ResolveMeleeWeapon(weapon).Motion;
            if (!stroke.HasValue && cause != null)
            {
                if (cause.IsBludgeoningDamage()) stroke = Motion.BluntSwing;
                else if (cause.HasAttribute("Axe")) stroke = Motion.AxeChop;
                else if (cause.HasAttribute("ShortBlades") || cause.HasAttribute("Piercing")) stroke = Motion.QuickJab;
                else if (cause.HasAttribute("Cutting") || cause.HasAttribute("LongBlades")) stroke = Motion.BladeArc;
                else if (cause.HasAttribute("Melee")) stroke = Motion.UnarmedStrike;
            }
            return stroke switch
            {
                Motion.QuickJab => DeathStyle.Stab,
                Motion.SpearThrust => DeathStyle.Impale,
                Motion.BladeArc or Motion.PolearmSweep => DeathStyle.Slash,
                Motion.AxeChop or Motion.HeavyCleave => DeathStyle.Chop,
                Motion.HammerSmash => DeathStyle.Crush,
                Motion.BluntSwing => DeathStyle.Blow,
                Motion.UnarmedStrike => DeathStyle.Stagger,
                _ => DeathStyle.None
            };
        }

        const int Side = 64, Base = 12;
        readonly Color32[] pixels = new Color32[Side * Side];
        readonly Texture2D texture;
        readonly BodySample body = new();
        readonly Sprite sprite;
        readonly SpriteRenderer plane;
        int side, blood, height, middle;
        bool flip;
        float hip, shoulder, radius, charred;
        internal DeathStyle Style { get; private set; }
        internal int Variant { get; private set; }
        internal bool StartsOnContact => IsAshSweep || Style is DeathStyle.Poison or DeathStyle.Dissolve;
        internal bool IsAshSweep => pyre == PyreTake.AshSweep;
        internal float Duration => IsAshSweep ? AshSweepDuration :
            pyre != PyreTake.Source ? 2.5f : fire != FireFinish.None ? 2.1f :
            bloom != FinalBloom.None ? 2f : Style switch
        {
            DeathStyle.LastKnot or DeathStyle.BloomWarden or DeathStyle.BloomHound => 1.66f,
            _ when IsCreatureStyle(Style) => 1.66f,
            DeathStyle.Burn => 1.64f,
            DeathStyle.Poison => PoisonDuration,
            DeathStyle.Dissolve => AcidDuration,
            DeathStyle.Freeze => 1.11f,
            DeathStyle.Shock => 1.13f,
            DeathStyle.Blow or DeathStyle.Crush or DeathStyle.Chop => .68f,
            _ => .86f
        };

        internal DeathArt(SpriteRenderer output)
        {
            plane = output;
            texture = new Texture2D(Side, Side, TextureFormat.RGBA32, false)
            {
                name = "Falling body", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            sprite = Sprite.Create(texture, new Rect(0, 0, Side, Side), new Vector2(.5f, Base / (float)Side),
                16, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            plane.sprite = sprite;
            plane.enabled = false;
        }

        internal bool Prepare(Sprite source, bool flipped, DeathStyle style, int direction, int ink,
            int variant = 0, DeathVariants choices = null, bool canUnravel = false, int loreTake = 0,
            FinalBloom bloom = FinalBloom.None, FireFinish fire = FireFinish.None, bool humanFire = false,
            bool poisonHands = false, bool acidHands = false)
        {
            if (!body.Read(source) || body.Crown - body.Foot < 2) return false;
            // No hidden or unreadable sprite can use up a rare death.
            this.acidHands = style == DeathStyle.Dissolve && acidHands;
            this.poisonHands = style == DeathStyle.Poison && poisonHands;
            this.fire = style == DeathStyle.Burn ? fire : FireFinish.None;
            pyre = PyreTake.Source;
            if (humanFire && style == DeathStyle.Burn)
                pyre = loreTake >= 1 && loreTake <= (int)PyreTake.Source
                    ? (PyreTake)loreTake : choices?.NextHumanFire() ?? PyreTake.Source;
            this.bloom = HasFirePerformance ? FinalBloom.None : bloom;
            Style = !HasFirePerformance && this.bloom == FinalBloom.None && canUnravel && choices != null && choices.UnravelNext()
                ? DeathStyle.LastKnot : style;
            side = direction;
            flip = flipped;
            blood = ink;
            height = body.Crown - body.Foot + 1;
            middle = (body.Left + body.Right + 1) / 2;
            radius = (body.Right - body.Left + 1) * .5f;
            hip = Mathf.Round(height * body.Hip);
            shoulder = Mathf.Round(height * body.Shoulder);
            // A signature finish never draws from the ordinary death shuffle.
            if (HasFirePerformance || this.bloom != FinalBloom.None)
            {
                Variant = 0;
                texture.name = pyre != PyreTake.Source ? $"Falling body {pyre}" :
                    this.fire != FireFinish.None ? $"Falling body {fire}" : $"Falling body {bloom}";
                return true;
            }
            Variant = (IsCreatureStyle(Style) || Style is DeathStyle.Poison or DeathStyle.Dissolve) &&
                      loreTake >= 1 && loreTake <= DeathVariants.Count(Style)
                ? loreTake - 1 : choices?.Next(Style) ?? variant;
            texture.name = $"Falling body {Style} {Variant}";
            return true;
        }

        internal void Paint(float t, bool beforeContact = false)
        {
            Array.Clear(pixels, 0, pixels.Length);
            Draw(t, beforeContact);
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            plane.enabled = true;
        }

        void Draw(float t, bool beforeContact = false)
        {
            scorch = 0;
            if (t <= 0 && (beforeContact || !StartsOnContact) &&
                (HasFirePerformance || bloom != FinalBloom.None || IsCreatureStyle(Style) || Style is DeathStyle.Poison or DeathStyle.Dissolve))
            {
                BodyPixels(Ground(0, 0, 0));
                return;
            }
            if (pyre != PyreTake.Source) { DrawPyre(Mathf.Clamp01(t / Duration)); return; }
            if (fire != FireFinish.None) { DrawFire(Mathf.Clamp01(t / Duration)); return; }
            if (bloom != FinalBloom.None) { DrawBloom(t); return; }
            switch (Style)
            {
                case DeathStyle.Poison: DrawPoison(Mathf.Clamp01(t / Duration)); break;
                case DeathStyle.Shale: Shale(t); break;
                case DeathStyle.Spines: Spines(t); break;
                case DeathStyle.SeedFlight: SeedFlight(t); break;
                case DeathStyle.LanternDust: LanternDust(t); break;
                case DeathStyle.GlassHeart: GlassHeart(t); break;
                case DeathStyle.GreatMaw: GreatMaw(t); break;
                case DeathStyle.Constrict: Constrict(t); break;
                case DeathStyle.Masonry: Masonry(t); break;
                case DeathStyle.Burrow: Burrow(t); break;
                case DeathStyle.WardIron: WardIron(t); break;
                case DeathStyle.LastKnot: LastKnot(t); break;
                case DeathStyle.BloomWarden: BloomWarden(t); break;
                case DeathStyle.BloomHound: BloomHound(t); break;
                case DeathStyle.Freeze: Freeze(t); break;
                case DeathStyle.Burn: Burn(t); break;
                case DeathStyle.Dissolve: Dissolve(Mathf.Clamp01(t / Duration)); break;
                case DeathStyle.Shock: Shock(t); break;
                default: Physical(t); break;
            }
        }

        static int R(float v) => Mathf.RoundToInt(v);
        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        static float Bell(float start, float end, float t) =>
            t <= start || t >= end ? 0 : Mathf.Sin(Mathf.PI * ((t - start) / (end - start)));
        static Color32 Ink(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static Color32 Tone(Color32 color, int rgb, float k) => Color32.Lerp(color, Ink(rgb), k);
        static float Noise(int i) => Mathf.Repeat(i * .618034f, 1);
        void Dot(float x, float y, int color) => Put(R(x), R(y), Ink(color));
        void Put(int x, int y, Color32 c)
        {
            x += Side / 2;
            y += Base;
            if ((uint)x < Side && (uint)y < Side && c.a > 32) pixels[x + Side * y] = c;
        }

        Color32 Skin(int x, int y)
        {
            x = flip ? middle - x - 1 : middle + x;
            y += body.Foot;
            if (x < body.Left || x > body.Right || y < body.Foot || y > body.Crown) return default;
            return body.Pixel(x, y);
        }

        // Inverse sampling keeps a closed silhouette while individual parts
        // rotate through steep angles. Overlap the seams by one painted row.
        void Segment(int low, int high, Vector2 pivot, float angle, float stretch, float thickness, float shade)
        {
            float a = angle * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            float reach = (high - low) * stretch, pad = (radius + 1) * thickness + 1;
            int left = R(pivot.x + Mathf.Min(0, s * reach) - pad);
            int right = R(pivot.x + Mathf.Max(0, s * reach) + pad);
            int bottom = Mathf.Max(-2, R(pivot.y + Mathf.Min(0, c * reach) - pad));
            int top = R(pivot.y + Mathf.Max(0, c * reach) + pad);
            for (int y = bottom; y <= top; ++y)
            for (int x = left; x <= right; ++x)
            {
                float dx = x - pivot.x, dy = y - pivot.y;
                int v = R((dx * s + dy * c) / stretch);
                if (v < 0 || v >= high - low) continue;
                int u = R((dx * c - dy * s) / thickness);
                var color = Skin(u, v + low);
                if (color.a < 64) continue;
                if (shade > 0) color = Tone(color, 0x261820, shade);
                if (Style == DeathStyle.Burn) color = Tone(color, 0x180e17, charred);
                Put(x, y, color);
            }
        }

        // The hips fold before the shoulders give way. Gravity accelerates
        // the last third, with one short bounce at ground contact.
        void Fall(float phase, float lean, float lift, float dip, float sway, int fallSide, float slip = 0)
        {
            float knees = Ease(.0f, .78f, phase);
            float tip = Ease(.18f, 1, phase * phase);
            float rest = Ease(.55f, 1, phase);
            float skid = sway * (1 - rest) - fallSide * height * .40f * knees;
            float ground = lift * (1 - knees) + rest * Mathf.Min(3, radius * .43f);
            float length = 1 - .14f * rest;
            float thickness = 1 - .36f * rest;
            float shinAngle = fallSide * (56 * knees + 34 * rest);
            float thigh = hip * Mathf.Max(.34f, 1 - dip - .25f * knees + .11f * rest);
            float a = shinAngle * Mathf.Deg2Rad;
            var pelvis = new Vector2(skid + Mathf.Sin(a) * thigh, ground + Mathf.Cos(a) * thigh);
            Segment(0, (int)hip + 1, new Vector2(skid, ground), shinAngle,
                thigh / Mathf.Max(1, hip), thickness, .35f * rest);
            float torso = Mathf.Lerp(lean + 17 * fallSide * knees, 90 * fallSide, tip);
            float trunk = Mathf.Max(.40f, length - dip * (1 - rest));
            pelvis.x += slip * (1 - rest);
            Segment((int)hip, (int)shoulder + 1, pelvis, torso, trunk, thickness, .25f * rest);
            a = torso * Mathf.Deg2Rad;
            var neck = pelvis + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * ((shoulder - hip) * trunk);
            Segment((int)shoulder, height, neck, torso - lean * .43f * (1 - rest),
                trunk, thickness, .18f * rest);
        }

        void Dust(float age, int dir)
        {
            if (age < 0 || age >= .25f) return;
            for (int i = 1; i <= 10; ++i)
            {
                float u = age * (4 + i % 3);
                if (u >= 1) continue;
                Dot((i % 2 == 0 ? 1 : -1) * (5 + (i + 2) * u) + 2 * dir,
                    4 * u * (1 - u) * (1 + i % 4), i % 3 == 1 ? 0xdbb569 : 0x817455);
            }
        }

        public void Dispose()
        {
            body.Dispose();
            if (Application.isPlaying) { UnityEngine.Object.Destroy(sprite); UnityEngine.Object.Destroy(texture); }
            else { UnityEngine.Object.DestroyImmediate(sprite); UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
