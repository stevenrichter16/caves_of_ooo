using System;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        // Only player melee presentation is slowed. Turn costs and movement
        // use the simulation clock, independent of these authored durations.
        internal const float MeleePlaybackRate = .70f;

        // These four short blades play at 70% of their earlier speed.
        // Stretch the authored stroke so contact and recoil stay in phase.
        private const float KnifeDuration = .30f / .70f;

        public enum MeleeMotion : byte
        {
            QuickJab,
            BladeArc,
            HeavyCleave,
            AxeChop,
            SpearThrust,
            PolearmSweep,
            BluntSwing,
            HammerSmash,
            UnarmedStrike,
        }

        public enum MeleeGeometry : byte
        {
            Unarmed,
            Dagger,
            Stiletto,
            ChoirSpine,
            Sword,
            FishCutlass,
            Greatsword,
            Hatchet,
            Battleaxe,
            Cleaver,
            Spear,
            Lance,
            Glaive,
            Cudgel,
            Mace,
            Pipe,
            SaltRake,
            Warhammer,
            Maul,
        }

        public enum MeleeElement : byte
        {
            None,
            Fire,
            Ice,
            Acid,
            Poison,
            Lightning,
            Sonic,
            Arcane,
            Spore,
            Salt,
        }

        public readonly struct MeleeWeaponVisual
        {
            public readonly string Key;
            public readonly MeleeMotion Motion;
            public readonly MeleeGeometry Geometry;
            public readonly MeleeElement Element;
            public readonly MyceliumKind Mycelium;
            public readonly float Length;
            public readonly float Duration;
            internal bool IsOverhead => Motion is MeleeMotion.AxeChop or MeleeMotion.HeavyCleave or MeleeMotion.HammerSmash;
            internal bool IsMace => Geometry == MeleeGeometry.Mace;
            internal bool IsSword => Motion == MeleeMotion.BladeArc;
            internal bool RisingCut => IsSword && Length <= 10;
            internal bool IsKnife => Geometry is MeleeGeometry.Stiletto or MeleeGeometry.ChoirSpine;
            // Diagonal steel loses pixels when rasterized against the
            // sleeve. Keep the same projection through entry and withdrawal.
            internal float KnifeExtension(Vector2 direction)
                => IsKnife && Mathf.Abs(direction.x) > .28f && Mathf.Abs(direction.y) > .45f ? 2.5f : 0;
            internal float KnifeDepth(Vector2 direction) => Length + KnifeExtension(direction) - 2;
            // On the row below, the helmet is nearer than the ribs. Keep the
            // player above the defender instead of stepping into their sprite.
            internal bool AimsHigh(Vector2 direction) => IsOverhead || !IsThrust && direction.y < -.5f;
            internal bool IsSpear => Motion == MeleeMotion.SpearThrust;
            internal bool IsThrust => IsSpear || Geometry == MeleeGeometry.Dagger;
            internal float WindupRate => Geometry == MeleeGeometry.Hatchet ? 3f : 1f;

            // Advance in authored seconds. On a frame that crosses contact,
            // only the time before impact gets the faster windup.
            internal float SwingDelta(float elapsed, float delta)
            {
                if (WindupRate == 1f) return delta;
                float remaining = Mathf.Max(0f, Duration * Contact - elapsed);
                return delta + Mathf.Min(delta, remaining / WindupRate) * (WindupRate - 1f);
            }

            // Contact is shared by the pose, target response, readout and sound.
            public float Contact => Motion switch
            {
                MeleeMotion.QuickJab when Geometry == MeleeGeometry.Dagger => MeleeImpact.DaggerContact,
                MeleeMotion.QuickJab => .395f,
                MeleeMotion.BladeArc => .445f,
                MeleeMotion.HeavyCleave => .515f,
                MeleeMotion.SpearThrust => MeleeImpact.SpearContact,
                MeleeMotion.PolearmSweep => .485f,
                MeleeMotion.BluntSwing => .465f,
                MeleeMotion.HammerSmash => .535f,
                MeleeMotion.UnarmedStrike => .405f,
                _ => Geometry == MeleeGeometry.Hatchet ? .45f : .50f
            };

            internal int HitHeight => Motion switch
            {
                MeleeMotion.QuickJab => 10,
                MeleeMotion.PolearmSweep => 9,
                MeleeMotion.HammerSmash => 14,
                MeleeMotion.HeavyCleave or MeleeMotion.UnarmedStrike => 13,
                MeleeMotion.SpearThrust or MeleeMotion.BluntSwing => 11,
                _ => 12
            };
            public readonly int PrimaryColor;
            public readonly int HighlightColor;
            public readonly int GuardColor;
            public readonly int HaftColor;
            public readonly int TrailColor;

            public MeleeWeaponVisual(
                string key,
                MeleeMotion motion,
                MeleeGeometry geometry,
                MeleeElement element,
                float length,
                float duration,
                int primaryColor,
                int highlightColor,
                int guardColor,
                int haftColor,
                int trailColor,
                MyceliumKind mycelium = MyceliumKind.None)
            {
                Key = key;
                Motion = motion;
                Geometry = geometry;
                Element = element;
                Mycelium = mycelium;
                Length = length;
                // The extra authored time adds a full lift and resisted release.
                float extra = motion is MeleeMotion.AxeChop or MeleeMotion.HeavyCleave or MeleeMotion.HammerSmash ? .16f : 0;
                Duration = (duration + extra) / MeleePlaybackRate;
                PrimaryColor = primaryColor;
                HighlightColor = highlightColor;
                GuardColor = guardColor;
                HaftColor = haftColor;
                TrailColor = trailColor;
            }
        }

        // Resolves every equippable melee weapon blueprint (plus ForgedWeapon attributes and unarmed fists)
        // into a distinct hand-pixelled geometry, choreography, palette, and elemental impact profile.
        public static MeleeWeaponVisual ResolveMeleeWeapon(Entity weapon)
        {
            if (weapon == null)
            {
                return new MeleeWeaponVisual(
                    "Unarmed", MeleeMotion.UnarmedStrike, MeleeGeometry.Unarmed, MeleeElement.None,
                    6f, .39f, Tan, GoldLight, Wood, Wood, White);
            }

            string bp = weapon.BlueprintName ?? "";
            if (string.Equals(bp, "Fist", StringComparison.OrdinalIgnoreCase)
                || bp.StartsWith("NaturalWeapon_", StringComparison.OrdinalIgnoreCase))
            {
                return new MeleeWeaponVisual(
                    "Unarmed", MeleeMotion.UnarmedStrike, MeleeGeometry.Unarmed, MeleeElement.None,
                    6f, .39f, Tan, GoldLight, Wood, Wood, White);
            }
            var mw = weapon.GetPart<MeleeWeaponPart>();
            string attrs = mw?.Attributes ?? "";

            switch (bp)
            {
                // --- Daggers & Short Blades ---
                case "Dagger":
                case "LoanerDagger":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Dagger, MeleeElement.None,
                        7.5f, MeleeImpact.DaggerDuration, Silver, White, Gold, Wood, Silver);
                case "AcidicDagger":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Dagger, MeleeElement.Acid,
                        7.5f, MeleeImpact.DaggerDuration, Green, Leaf, Steel, Bark, Leaf);
                case "VenomDagger":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Dagger, MeleeElement.Poison,
                        7.5f, MeleeImpact.DaggerDuration, Green, Light, Iron, Bark, Light);
                case "ChoirSpine":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.ChoirSpine, MeleeElement.Spore,
                        8.5f, KnifeDuration, Light, White, Green, Bark, Light);
                case "EchoKnife":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Stiletto, MeleeElement.Sonic,
                        8.0f, KnifeDuration, Foam, White, Blue, Deep, Foam);
                case "GlassblownStiletto":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Stiletto, MeleeElement.Fire,
                        8.5f, KnifeDuration, Red, GoldLight, Fire, Umber, Red);
                case "TemporalShard":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Stiletto, MeleeElement.Arcane,
                        9.0f, KnifeDuration, Water, Foam, Purple, Deep, Foam);

                // --- Short & Long Swords ---
                case "ShortSword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.None,
                        10.0f, .43f, Silver, White, Tan, Wood, White, MyceliumGraft.Read(weapon));
                case "LongSword":
                case "LoanerLongsword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.None,
                        12.0f, .49f, Silver, White, Gold, Wood, White, MyceliumGraft.Read(weapon));
                case "TemperedLongSword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.None,
                        12.5f, .49f, Foam, White, GoldLight, Bark, White, MyceliumGraft.Read(weapon));
                case "FlamingSword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Fire,
                        12.5f, .49f, Fire, GoldLight, Red, Bark, Fire);
                case "IceSword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Ice,
                        12.5f, .49f, Foam, White, Water, Deep, Foam);
                case "Sporeblade":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Spore,
                        12.0f, .49f, Green, Light, Leaf, Bark, Leaf, MyceliumGraft.Read(weapon));
                case "PalimpsestBlade":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Arcane,
                        12.5f, .49f, Purple, GoldLight, Gold, Plum, Purple);
                case "SeveranceEdge":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Ice,
                        12.0f, .49f, Foam, White, Steel, Deep, White);
                case "FrozenCutlassPerch":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.FishCutlass, MeleeElement.Ice,
                        10.5f, .46f, Water, Foam, Silver, Blue, Foam);

                // --- Heavy Two-Handed Swords ---
                case "Greatsword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HeavyCleave, MeleeGeometry.Greatsword, MeleeElement.None,
                        14.5f, 0.45f, Foam, White, Steel, Deep, Foam, MyceliumGraft.Read(weapon));
                case "Claymore":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HeavyCleave, MeleeGeometry.Greatsword, MeleeElement.Arcane,
                        15.0f, 0.45f, Silver, White, Purple, Plum, Purple);

                // --- Axes & Cleavers ---
                case "Hatchet":
                    return new MeleeWeaponVisual(bp, MeleeMotion.AxeChop, MeleeGeometry.Hatchet, MeleeElement.None,
                        9.5f, 0.44f, Silver, White, Gold, Tan, Silver);
                case "Battleaxe":
                    return new MeleeWeaponVisual(bp, MeleeMotion.AxeChop, MeleeGeometry.Battleaxe, MeleeElement.None,
                        13.0f, 0.44f, Silver, White, Steel, Bark, White);
                case "BreacherCleaver":
                    return new MeleeWeaponVisual(bp, MeleeMotion.AxeChop, MeleeGeometry.Cleaver, MeleeElement.Arcane,
                        12.5f, 0.44f, Purple, White, Plum, Bark, Purple);

                // --- Spears, Lances & Glaives ---
                case "Spear":
                case "LoanerSpear":
                    return new MeleeWeaponVisual(bp, MeleeMotion.SpearThrust, MeleeGeometry.Spear, MeleeElement.None,
                        14.5f, 0.38f, Silver, White, Gold, Tan, White);
                case "EmberSpear":
                    return new MeleeWeaponVisual(bp, MeleeMotion.SpearThrust, MeleeGeometry.Spear, MeleeElement.Fire,
                        14.5f, 0.38f, Fire, GoldLight, Red, Bark, Fire);
                case "CryoLance":
                    return new MeleeWeaponVisual(bp, MeleeMotion.SpearThrust, MeleeGeometry.Lance, MeleeElement.Ice,
                        15.5f, 0.38f, Foam, White, Water, Blue, Foam);
                case "FirstRootGlaive":
                    return new MeleeWeaponVisual(bp, MeleeMotion.PolearmSweep, MeleeGeometry.Glaive, MeleeElement.Spore,
                        15.0f, .52f, Leaf, White, Green, Wood, Light);

                // --- Clubs, Maces, Pipes & Improvised Blunt ---
                case "Cudgel":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.Cudgel, MeleeElement.None,
                        10.0f, .44f, Wood, Straw, Bark, Tan, Straw);
                case "Mace":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.Mace, MeleeElement.None,
                        11.0f, 0.39f, Steel, White, Iron, Wood, Silver);
                case "OldWorldPipe":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.Pipe, MeleeElement.None,
                        11.5f, .44f, Iron, Steel, Umber, Deep, Silver);
                case "CurationSaltRake":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.SaltRake, MeleeElement.Salt,
                        12.5f, .44f, White, Foam, Straw, Tan, White);

                // --- Warhammers & Mauls ---
                case "Warhammer":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Warhammer, MeleeElement.None,
                        12.0f, 0.45f, Steel, White, Gold, Wood, Silver);
                case "CounterweightMaul":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Maul, MeleeElement.None,
                        13.5f, 0.45f, Gold, GoldLight, Iron, Bark, GoldLight);
                case "ThunderHammer":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Warhammer, MeleeElement.Lightning,
                        12.5f, 0.45f, Gold, White, Water, Deep, GoldLight);
                case "DissolutionMaul":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Maul, MeleeElement.Acid,
                        13.5f, 0.45f, Green, Leaf, Deep, Bark, Leaf);
            }

            // Dynamic fallback for ForgedWeapon and any modded/custom melee weapon via attributes + display name
            return ResolveDynamicWeapon(bp, attrs, weapon.GetDisplayName() ?? "");
        }

        private static MeleeWeaponVisual ResolveDynamicWeapon(string bp, string attrs, string displayName)
        {
            var elem = MeleeElement.None;
            if (attrs.Contains("Fire", StringComparison.OrdinalIgnoreCase)) elem = MeleeElement.Fire;
            else if (attrs.Contains("Ice", StringComparison.OrdinalIgnoreCase) || attrs.Contains("Cold", StringComparison.OrdinalIgnoreCase)) elem = MeleeElement.Ice;
            else if (attrs.Contains("Acid", StringComparison.OrdinalIgnoreCase)) elem = MeleeElement.Acid;
            else if (attrs.Contains("Poison", StringComparison.OrdinalIgnoreCase)) elem = MeleeElement.Poison;
            else if (attrs.Contains("Lightning", StringComparison.OrdinalIgnoreCase) || attrs.Contains("Electric", StringComparison.OrdinalIgnoreCase)) elem = MeleeElement.Lightning;
            else if (attrs.Contains("Sonic", StringComparison.OrdinalIgnoreCase)) elem = MeleeElement.Sonic;

            int trail = elem switch
            {
                MeleeElement.Fire => Fire,
                MeleeElement.Ice => Foam,
                MeleeElement.Acid => Leaf,
                MeleeElement.Poison => Light,
                MeleeElement.Lightning => GoldLight,
                MeleeElement.Sonic => Foam,
                _ => White
            };

            if (attrs.Contains("Axe", StringComparison.OrdinalIgnoreCase) || displayName.Contains("axe", StringComparison.OrdinalIgnoreCase) || displayName.Contains("hatchet", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.AxeChop, MeleeGeometry.Battleaxe, elem, 11.5f, 0.44f, Silver, White, Gold, Wood, trail);
            if (attrs.Contains("Glaive", StringComparison.OrdinalIgnoreCase) || displayName.Contains("glaive", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.PolearmSweep, MeleeGeometry.Glaive, elem, 14.5f, .52f, Silver, White, Gold, Wood, trail);
            if (displayName.Contains("spear", StringComparison.OrdinalIgnoreCase) || displayName.Contains("lance", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.SpearThrust, MeleeGeometry.Spear, elem, 14.0f, 0.38f, Silver, White, Gold, Tan, trail);
            if (displayName.Contains("hammer", StringComparison.OrdinalIgnoreCase) || displayName.Contains("maul", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Warhammer, elem, 12.0f, 0.45f, Steel, White, Gold, Wood, trail);
            if (attrs.Contains("Cudgel", StringComparison.OrdinalIgnoreCase) || attrs.Contains("Bludgeoning", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.Mace, elem, 11.0f, 0.39f, Steel, White, Iron, Wood, trail);
            if (attrs.Contains("Piercing", StringComparison.OrdinalIgnoreCase) && !attrs.Contains("LongBlades", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Dagger, elem, 8.0f, MeleeImpact.DaggerDuration, Silver, White, Gold, Wood, trail);
            if (displayName.Contains("great", StringComparison.OrdinalIgnoreCase) || displayName.Contains("claymore", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.HeavyCleave, MeleeGeometry.Greatsword, elem, 14.5f, 0.45f, Silver, White, Gold, Bark, trail);

            return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, elem, 11.5f, .49f, Silver, White, Gold, Wood, trail);
        }

        public sealed class MeleeStudyCanvas : IDisposable
        {
            private readonly WorkArt _art;
            public readonly Texture2D BackTexture;
            public readonly Texture2D FrontTexture;
            public int ActorX => _art.actorX;
            public int ActorY => _art.actorY;

            public MeleeStudyCanvas(SpriteRenderer backRenderer, SpriteRenderer frontRenderer)
            {
                _art = new WorkArt
                {
                    back = new Sheet(backRenderer),
                    front = new Sheet(frontRenderer)
                };
                BackTexture = backRenderer.sprite.texture;
                FrontTexture = frontRenderer.sprite.texture;
            }

            public void RenderFrame(int targetX, int targetY, MeleeWeaponVisual visual, float progress)
                => _art.MeleeFrame(targetX, targetY, visual, progress);

            public void Dispose()
            {
                _art.back.Dispose();
                _art.front.Dispose();
            }
        }

        internal sealed partial class WorkArt
        {
            private static float Smooth(float a, float b, float u)
                => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, u));

            /// <summary>
            /// Renders one frame of a melee weapon swing at normalized progress <paramref name="u"/> in [0..1]
            /// targeting local sheet coordinates (<paramref name="x"/>, <paramref name="y"/>) relative to
            /// the traveler's foot pivot at (76, 44).
            /// </summary>
            internal void MeleeFrame(int x, int y, MeleeWeaponVisual v, float u, bool landed = true, bool metal = false, bool north = false,
                MeleeImpact impact = default, int facing = 1, StructureHit surface = StructureHit.None, bool outsideFoot = false)
            {
                strikingStructure = surface != StructureHit.None;
                strikingCloth = surface is StructureHit.Snag or StructureHit.Tear;
                landed |= strikingStructure;
                back.Clear();
                front.Clear();
                lean = 0f;
                crouch = 0f;
                moving = false;
                u = Mathf.Clamp01(u);

                Vector2 target = new(x, y);
                meleeNorth = north;
                thrustDepth = 0;
                thrustStain = 0;
                lodgeDepth = 0;
                // Study frames and the two-handed miss paths also need
                // the same authored clock as a live combat receipt.
                if (!impact.Active && (landed || v.IsOverhead || v.IsSpear))
                {
                    var direction = (target - Feet - Vector2.up * (v.IsOverhead ? 19 : 11)).normalized;
                    impact = new MeleeImpact(u, direction, north,
                        strikingStructure ? ThrustMaterial.Other : metal ? ThrustMaterial.Metal : ThrustMaterial.Flesh, MeleeImpact.Blood(null), v);
                }
                if (v.IsOverhead) OverheadFrame(target, v, impact, facing, landed);
                else if (v.IsMace) MaceFrame(target, v, u, impact, facing, landed);
                else if (v.IsSword) SwordFrame(target, v, u, impact, facing, landed);
                else if (v.IsSpear) SpearFrame(target, v, impact, facing, landed);
                else if (landed && v.IsThrust) DaggerFrame(target, v, impact, facing);
                else ArticulatedMelee(target, v, u, landed, impact, facing, outsideFoot);
                if (strikingStructure)
                {
                    float t = (u - v.Contact) / (1 - v.Contact);
                    if (strikingCloth) ThreadEnds(x, y, t, surface == StructureHit.Tear);
                    else Spall(x, y, t, surface == StructureHit.Break);
                    strikingCloth = strikingStructure = false;
                }
                else if (landed && v.IsThrust && v.Element != MeleeElement.None && u >= v.Contact)
                    ThrustElement(v, impact, target, facing);
                back.Flush();
                front.Flush();
            }
        }
    }
}
