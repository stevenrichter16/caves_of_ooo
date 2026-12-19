using System;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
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
            public readonly float Length;
            public readonly float Duration;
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
                int trailColor)
            {
                Key = key;
                Motion = motion;
                Geometry = geometry;
                Element = element;
                Length = length;
                Duration = duration;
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
                    6f, 0.24f, Tan, GoldLight, Wood, Wood, White);
            }

            string bp = weapon.BlueprintName ?? "";
            if (string.Equals(bp, "Fist", StringComparison.OrdinalIgnoreCase)
                || bp.StartsWith("NaturalWeapon_", StringComparison.OrdinalIgnoreCase))
            {
                return new MeleeWeaponVisual(
                    "Unarmed", MeleeMotion.UnarmedStrike, MeleeGeometry.Unarmed, MeleeElement.None,
                    6f, 0.24f, Tan, GoldLight, Wood, Wood, White);
            }
            var mw = weapon.GetPart<MeleeWeaponPart>();
            string attrs = mw?.Attributes ?? "";

            switch (bp)
            {
                // --- Daggers & Short Blades ---
                case "Dagger":
                case "LoanerDagger":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Dagger, MeleeElement.None,
                        7.5f, 0.26f, Silver, White, Gold, Wood, Silver);
                case "AcidicDagger":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Dagger, MeleeElement.Acid,
                        7.5f, 0.26f, Green, Leaf, Steel, Bark, Leaf);
                case "VenomDagger":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Dagger, MeleeElement.Poison,
                        7.5f, 0.26f, Green, Light, Iron, Bark, Light);
                case "ChoirSpine":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.ChoirSpine, MeleeElement.Spore,
                        8.5f, 0.27f, Light, White, Green, Bark, Light);
                case "EchoKnife":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Stiletto, MeleeElement.Sonic,
                        8.0f, 0.26f, Foam, White, Blue, Deep, Foam);
                case "GlassblownStiletto":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Stiletto, MeleeElement.Fire,
                        8.5f, 0.25f, Red, GoldLight, Fire, Umber, Red);
                case "TemporalShard":
                    return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Stiletto, MeleeElement.Arcane,
                        9.0f, 0.26f, Water, Foam, Purple, Deep, Foam);

                // --- Short & Long Swords ---
                case "ShortSword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.None,
                        10.0f, 0.30f, Silver, White, Tan, Wood, White);
                case "LongSword":
                case "LoanerLongsword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.None,
                        12.0f, 0.32f, Silver, White, Gold, Wood, White);
                case "TemperedLongSword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.None,
                        12.5f, 0.31f, Foam, White, GoldLight, Bark, White);
                case "FlamingSword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Fire,
                        12.5f, 0.32f, Fire, GoldLight, Red, Bark, Fire);
                case "IceSword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Ice,
                        12.5f, 0.32f, Foam, White, Water, Deep, Foam);
                case "Sporeblade":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Spore,
                        12.0f, 0.32f, Green, Light, Leaf, Bark, Leaf);
                case "PalimpsestBlade":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Arcane,
                        12.5f, 0.33f, Purple, GoldLight, Gold, Plum, Purple);
                case "SeveranceEdge":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, MeleeElement.Ice,
                        12.0f, 0.30f, Foam, White, Steel, Deep, White);
                case "FrozenCutlassPerch":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.FishCutlass, MeleeElement.Ice,
                        10.5f, 0.31f, Water, Foam, Silver, Blue, Foam);

                // --- Heavy Two-Handed Swords ---
                case "Greatsword":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HeavyCleave, MeleeGeometry.Greatsword, MeleeElement.None,
                        14.5f, 0.38f, Foam, White, Steel, Deep, Foam);
                case "Claymore":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HeavyCleave, MeleeGeometry.Greatsword, MeleeElement.Arcane,
                        15.0f, 0.39f, Silver, White, Purple, Plum, Purple);

                // --- Axes & Cleavers ---
                case "Hatchet":
                    return new MeleeWeaponVisual(bp, MeleeMotion.AxeChop, MeleeGeometry.Hatchet, MeleeElement.None,
                        9.5f, 0.30f, Silver, White, Gold, Tan, Silver);
                case "Battleaxe":
                    return new MeleeWeaponVisual(bp, MeleeMotion.AxeChop, MeleeGeometry.Battleaxe, MeleeElement.None,
                        13.0f, 0.37f, Silver, White, Steel, Bark, White);
                case "BreacherCleaver":
                    return new MeleeWeaponVisual(bp, MeleeMotion.AxeChop, MeleeGeometry.Cleaver, MeleeElement.Arcane,
                        12.5f, 0.37f, Purple, White, Plum, Bark, Purple);

                // --- Spears, Lances & Glaives ---
                case "Spear":
                case "LoanerSpear":
                    return new MeleeWeaponVisual(bp, MeleeMotion.SpearThrust, MeleeGeometry.Spear, MeleeElement.None,
                        14.5f, 0.31f, Silver, White, Gold, Tan, White);
                case "EmberSpear":
                    return new MeleeWeaponVisual(bp, MeleeMotion.SpearThrust, MeleeGeometry.Spear, MeleeElement.Fire,
                        14.5f, 0.31f, Fire, GoldLight, Red, Bark, Fire);
                case "CryoLance":
                    return new MeleeWeaponVisual(bp, MeleeMotion.SpearThrust, MeleeGeometry.Lance, MeleeElement.Ice,
                        15.5f, 0.33f, Foam, White, Water, Blue, Foam);
                case "FirstRootGlaive":
                    return new MeleeWeaponVisual(bp, MeleeMotion.PolearmSweep, MeleeGeometry.Glaive, MeleeElement.Spore,
                        15.0f, 0.37f, Leaf, White, Green, Wood, Light);

                // --- Clubs, Maces, Pipes & Improvised Blunt ---
                case "Cudgel":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.Cudgel, MeleeElement.None,
                        10.0f, 0.31f, Wood, Straw, Bark, Tan, Straw);
                case "Mace":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.Mace, MeleeElement.None,
                        11.0f, 0.33f, Steel, White, Iron, Wood, Silver);
                case "OldWorldPipe":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.Pipe, MeleeElement.None,
                        11.5f, 0.33f, Iron, Steel, Umber, Deep, Silver);
                case "CurationSaltRake":
                    return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.SaltRake, MeleeElement.Salt,
                        12.5f, 0.34f, White, Foam, Straw, Tan, White);

                // --- Warhammers & Mauls ---
                case "Warhammer":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Warhammer, MeleeElement.None,
                        12.0f, 0.37f, Steel, White, Gold, Wood, Silver);
                case "CounterweightMaul":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Maul, MeleeElement.None,
                        13.5f, 0.40f, Gold, GoldLight, Iron, Bark, GoldLight);
                case "ThunderHammer":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Warhammer, MeleeElement.Lightning,
                        12.5f, 0.38f, Gold, White, Water, Deep, GoldLight);
                case "DissolutionMaul":
                    return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Maul, MeleeElement.Acid,
                        13.5f, 0.40f, Green, Leaf, Deep, Bark, Leaf);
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
                return new MeleeWeaponVisual(bp, MeleeMotion.AxeChop, MeleeGeometry.Battleaxe, elem, 11.5f, 0.34f, Silver, White, Gold, Wood, trail);
            if (attrs.Contains("Glaive", StringComparison.OrdinalIgnoreCase) || displayName.Contains("glaive", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.PolearmSweep, MeleeGeometry.Glaive, elem, 14.5f, 0.37f, Silver, White, Gold, Wood, trail);
            if (displayName.Contains("spear", StringComparison.OrdinalIgnoreCase) || displayName.Contains("lance", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.SpearThrust, MeleeGeometry.Spear, elem, 14.0f, 0.31f, Silver, White, Gold, Tan, trail);
            if (displayName.Contains("hammer", StringComparison.OrdinalIgnoreCase) || displayName.Contains("maul", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.HammerSmash, MeleeGeometry.Warhammer, elem, 12.0f, 0.38f, Steel, White, Gold, Wood, trail);
            if (attrs.Contains("Cudgel", StringComparison.OrdinalIgnoreCase) || attrs.Contains("Bludgeoning", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.BluntSwing, MeleeGeometry.Mace, elem, 11.0f, 0.33f, Steel, White, Iron, Wood, trail);
            if (attrs.Contains("Piercing", StringComparison.OrdinalIgnoreCase) && !attrs.Contains("LongBlades", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.QuickJab, MeleeGeometry.Dagger, elem, 8.0f, 0.26f, Silver, White, Gold, Wood, trail);
            if (displayName.Contains("great", StringComparison.OrdinalIgnoreCase) || displayName.Contains("claymore", StringComparison.OrdinalIgnoreCase))
                return new MeleeWeaponVisual(bp, MeleeMotion.HeavyCleave, MeleeGeometry.Greatsword, elem, 14.5f, 0.38f, Silver, White, Gold, Bark, trail);

            return new MeleeWeaponVisual(bp, MeleeMotion.BladeArc, MeleeGeometry.Sword, elem, 11.5f, 0.32f, Silver, White, Gold, Wood, trail);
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
            internal void MeleeFrame(int x, int y, MeleeWeaponVisual v, float u)
            {
                back.Clear();
                front.Clear();
                lean = 0f;
                crouch = 0f;
                moving = false;
                u = Mathf.Clamp01(u);

                Vector2 target = new(x, y);
                // Aim vector from player shoulder toward defender center
                Vector2 baseShoulder = Feet + new Vector2(2f, 12f);
                Vector2 toTarget = target - baseShoulder;
                if (toTarget.sqrMagnitude < 1f) toTarget = new Vector2(14f, 0f);
                float aimDeg = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;

                // Determine timing phases per weapon choreography
                float windEnd, hitPeak, hitEnd, impactU;
                float windDeg, followDeg, lungeDist, crouchAmp;
                bool isThrust = v.Motion is MeleeMotion.QuickJab or MeleeMotion.SpearThrust or MeleeMotion.UnarmedStrike;
                bool twoHanded = v.Motion is MeleeMotion.HeavyCleave or MeleeMotion.HammerSmash or MeleeMotion.PolearmSweep
                    || v.Geometry is MeleeGeometry.Battleaxe or MeleeGeometry.Spear or MeleeGeometry.Lance or MeleeGeometry.SaltRake;

                switch (v.Motion)
                {
                    case MeleeMotion.QuickJab:
                        windEnd = 0.20f; hitPeak = 0.44f; hitEnd = 0.62f; impactU = 0.38f;
                        windDeg = -22f; followDeg = 20f; lungeDist = 5.5f; crouchAmp = 0.22f;
                        break;
                    case MeleeMotion.SpearThrust:
                        windEnd = 0.24f; hitPeak = 0.48f; hitEnd = 0.66f; impactU = 0.41f;
                        windDeg = -10f; followDeg = 6f; lungeDist = 6.5f; crouchAmp = 0.26f;
                        break;
                    case MeleeMotion.UnarmedStrike:
                        windEnd = 0.20f; hitPeak = 0.44f; hitEnd = 0.62f; impactU = 0.38f;
                        windDeg = -15f; followDeg = 12f; lungeDist = 5.0f; crouchAmp = 0.20f;
                        break;
                    case MeleeMotion.HeavyCleave:
                        windEnd = 0.30f; hitPeak = 0.56f; hitEnd = 0.74f; impactU = 0.46f;
                        windDeg = 132f; followDeg = -58f; lungeDist = 7.0f; crouchAmp = 0.32f;
                        break;
                    case MeleeMotion.PolearmSweep:
                        windEnd = 0.28f; hitPeak = 0.55f; hitEnd = 0.72f; impactU = 0.45f;
                        windDeg = 126f; followDeg = -56f; lungeDist = 6.5f; crouchAmp = 0.28f;
                        break;
                    case MeleeMotion.HammerSmash:
                        windEnd = 0.32f; hitPeak = 0.56f; hitEnd = 0.74f; impactU = 0.46f;
                        windDeg = 138f; followDeg = -46f; lungeDist = 6.5f; crouchAmp = 0.35f;
                        break;
                    case MeleeMotion.AxeChop:
                        windEnd = 0.27f; hitPeak = 0.53f; hitEnd = 0.70f; impactU = 0.44f;
                        windDeg = 122f; followDeg = -48f; lungeDist = 6.0f; crouchAmp = 0.28f;
                        break;
                    case MeleeMotion.BluntSwing:
                        windEnd = 0.24f; hitPeak = 0.50f; hitEnd = 0.68f; impactU = 0.42f;
                        windDeg = 104f; followDeg = -42f; lungeDist = 5.5f; crouchAmp = 0.24f;
                        break;
                    default: // BladeArc
                        windEnd = 0.24f; hitPeak = 0.50f; hitEnd = 0.68f; impactU = 0.41f;
                        windDeg = 112f; followDeg = -46f; lungeDist = 6.0f; crouchAmp = 0.24f;
                        break;
                }

                float wind = Smooth(0f, windEnd, u) * (1f - Smooth(windEnd, hitPeak, u));
                float swing = Smooth(windEnd, hitPeak, u);
                float recover = Smooth(hitEnd, 1f, u);
                float activeSwing = swing * (1f - recover);

                // Body lunge, crouch, lean & attack stance
                Vector2 dir = toTarget.normalized;
                float advance = -2.2f * wind + lungeDist * activeSwing;
                Vector2 feetPos = Feet + dir * advance;
                actorX = R(feetPos.x);
                actorY = R(feetPos.y);
                crouch = crouchAmp * (0.5f * wind + activeSwing);
                lean = 9f * wind - 11f * activeSwing;
                strike = u >= windEnd * 0.75f && u <= hitEnd;
                shoulder = new Vector2(actorX, actorY) + Rotate(new Vector2(2f, 12f - 2f * crouch), lean);

                Vector2 grip, tipDir;
                float weaponAngle;

                if (isThrust)
                {
                    float retract = v.Motion == MeleeMotion.SpearThrust ? 7.5f : 5.0f;
                    float extend = v.Motion == MeleeMotion.SpearThrust ? 9.5f : (v.Motion == MeleeMotion.UnarmedStrike ? 11.0f : 8.0f);
                    float reachDist = Mathf.Lerp(-retract, extend, swing) * (1f - recover * 0.85f);
                    float angleOffset = Mathf.Lerp(windDeg, followDeg, swing) * (1f - recover);
                    weaponAngle = aimDeg + angleOffset;
                    tipDir = Rotate(Vector2.right, weaponAngle);
                    grip = shoulder + dir * (2.5f + reachDist) + Rotate(new Vector2(0f, -1.5f + 2.5f * swing), aimDeg);

                    // Draw thrust speed streaks right along the strike line during peak lunge
                    if (u >= windEnd + 0.04f && u <= hitEnd + 0.06f)
                    {
                        float trailAlpha = 1f - Mathf.Abs(u - impactU) / 0.24f;
                        if (trailAlpha > 0.05f)
                            DrawThrustStreaks(grip, tipDir, v, trailAlpha);
                    }
                }
                else
                {
                    // Sweeping arc choreography (blades, axes, glaives, blunt, hammers)
                    float arcAngle = Mathf.Lerp(windDeg, followDeg, swing);
                    // Ease smoothly back toward ready guard during recovery
                    float restAngle = 22f;
                    float localAngle = Mathf.Lerp(arcAngle, restAngle, recover);
                    weaponAngle = aimDeg + localAngle;
                    tipDir = Rotate(Vector2.right, weaponAngle);

                    // Grip orbits smoothly from raised back-shoulder -> extended forward strike -> recovered guard
                    float gripRadius = Mathf.Lerp(4.0f, 7.2f, activeSwing);
                    Vector2 orbit = Rotate(new Vector2(gripRadius, 0f), weaponAngle * 0.55f + aimDeg * 0.45f);
                    grip = shoulder + orbit + dir * (2.0f * activeSwing);

                    // Draw curved pixel motion-arc smear trailing behind the swinging weapon!
                    if (u >= windEnd + 0.03f && u <= hitEnd + 0.04f)
                    {
                        float smearFade = 1f - Smooth(hitPeak, hitEnd + 0.04f, u);
                        float prevSwing = Smooth(windEnd, hitPeak, Mathf.Max(windEnd, u - 0.14f));
                        float prevAngle = aimDeg + Mathf.Lerp(windDeg, followDeg, prevSwing);
                        DrawSlashArc(shoulder + dir * 2.5f, v, prevAngle, weaponAngle, smearFade);
                    }
                }

                // Draw back/support hand on two-handed weapons behind the weapon shaft
                if (twoHanded && v.Geometry != MeleeGeometry.Unarmed)
                {
                    Vector2 rearGrip = grip - tipDir * 3.0f;
                    DrawBackArm(rearGrip);
                }

                // Draw the bespoke hand-pixelled weapon silhouette!
                DrawMeleeWeapon(grip, weaponAngle, v, u);

                // Draw primary articulated forearm + gloved hand gripping the weapon
                if (v.Geometry == MeleeGeometry.Unarmed)
                {
                    Grip(grip);
                    // Extra knuckle flash on peak punch
                    if (u >= impactU - 0.04f && u <= impactU + 0.14f)
                    {
                        int hx = R(grip.x + tipDir.x * 2f), hy = R(grip.y + tipDir.y * 2f);
                        front.Oval(hx, hy, 2, 2, White, 220);
                    }
                }
                else
                {
                    Grip(grip);
                }

                // Draw contact impact burst & elemental VFX at the defender's contact point!
                if (u >= impactU)
                {
                    Vector2 hitSpot = Vector2.Lerp(grip + tipDir * v.Length, target, 0.55f);
                    DrawMeleeImpact(R(hitSpot.x), R(hitSpot.y), v, (u - impactU) / Mathf.Max(0.05f, 1f - impactU));
                }

                back.Flush();
                front.Flush();
            }

            private void DrawBackArm(Vector2 hand)
            {
                Vector2 backShoulder = shoulder + new Vector2(-3f, 0f);
                Vector2 elbow = Vector2.Lerp(backShoulder, hand, 0.48f) + Vector2.down * 1.5f;
                back.Line(R(backShoulder.x), R(backShoulder.y), R(elbow.x), R(elbow.y), Ink, 4);
                back.Line(R(elbow.x), R(elbow.y), R(hand.x), R(hand.y), Ink, 3);
                back.Line(R(backShoulder.x), R(backShoulder.y), R(elbow.x), R(elbow.y), Umber, 2);
                back.Line(R(elbow.x), R(elbow.y), R(hand.x), R(hand.y), Wood, 1);
                back.Oval(R(hand.x), R(hand.y), 2, 1, Ink);
                back.Box(R(hand.x) - 1, R(hand.y), 2, 1, Tan);
            }

            private void DrawSlashArc(Vector2 pivot, MeleeWeaponVisual v, float startDeg, float endDeg, float alpha)
            {
                if (alpha <= 0.05f) return;
                float outerR = v.Length + 5.5f;
                float innerR = Mathf.Max(4.0f, v.Length * 0.45f);
                int steps = 18;
                for (int i = 0; i < steps; i++)
                {
                    float frac = (i + 1) / (float)steps;
                    float a = Mathf.Lerp(startDeg, endDeg, frac);
                    float aPrev = Mathf.Lerp(startDeg, endDeg, i / (float)steps);
                    // Taper thickness smoothly from feathered tail (frac=0) to bold crescent leading edge (frac=1)
                    float weight = frac * frac;
                    float bandR0 = Mathf.Lerp(outerR - 1.5f, innerR, Mathf.Sqrt(frac));
                    int opFill = R(alpha * weight * 155f);
                    int opBright = R(alpha * weight * 235f);
                    if (opFill <= 10) continue;

                    // Filled translucent crescent rib from inner band to outer tip
                    Vector2 rIn = pivot + Rotate(new Vector2(bandR0, 0f), a);
                    Vector2 rMid = pivot + Rotate(new Vector2(Mathf.Lerp(bandR0, outerR, 0.62f), 0f), a);
                    Vector2 rOut = pivot + Rotate(new Vector2(outerR, 0f), a);
                    front.Line(R(rIn.x), R(rIn.y), R(rMid.x), R(rMid.y), v.PrimaryColor, 2, opFill);
                    front.Line(R(rMid.x), R(rMid.y), R(rOut.x), R(rOut.y), v.TrailColor, 2, opBright);

                    // Crisp luminous leading rim along outer edge
                    Vector2 o0 = pivot + Rotate(new Vector2(outerR, 0f), aPrev);
                    Vector2 o1 = pivot + Rotate(new Vector2(outerR, 0f), a);
                    if (frac > 0.35f)
                        front.Line(R(o0.x), R(o0.y), R(o1.x), R(o1.y), frac > 0.65f ? White : v.HighlightColor, 1, opBright);
                }
            }

            private void DrawThrustStreaks(Vector2 grip, Vector2 dir, MeleeWeaponVisual v, float alpha)
            {
                Vector2 perp = new(-dir.y, dir.x);
                int opHi = R(Mathf.Clamp01(alpha) * 215f);
                int opLo = R(Mathf.Clamp01(alpha) * 140f);
                Vector2 tip = grip + dir * (v.Length + 2f);
                Vector2 tail = grip + dir * 2f;
                front.Line(R(tail.x), R(tail.y), R(tip.x), R(tip.y), White, 1, opHi);
                Vector2 s1a = tail + perp * 2.2f, s1b = tip - dir * 1.5f + perp * 1.4f;
                Vector2 s2a = tail - perp * 2.2f, s2b = tip - dir * 1.5f - perp * 1.4f;
                front.Line(R(s1a.x), R(s1a.y), R(s1b.x), R(s1b.y), v.TrailColor, 1, opLo);
                front.Line(R(s2a.x), R(s2a.y), R(s2b.x), R(s2b.y), v.TrailColor, 1, opLo);
            }

            private void DrawMeleeWeapon(Vector2 grip, float angle, MeleeWeaponVisual v, float u)
            {
                Vector2 P(float lx, float ly = 0f) => grip + Rotate(new Vector2(lx, ly), angle);
                float len = v.Length;

                switch (v.Geometry)
                {
                    case MeleeGeometry.Unarmed:
                        break;

                    case MeleeGeometry.Dagger:
                        Stroke(P(-2.5f), P(0.5f), Ink, 3);
                        Stroke(P(-2.5f), P(0.5f), v.HaftColor);
                        Stroke(P(1f, -2.5f), P(1f, 2.5f), Ink, 3);
                        Stroke(P(1f, -2f), P(1f, 2f), v.GuardColor);
                        Stroke(P(1.5f), P(len), Ink, 3);
                        Stroke(P(1.5f), P(len - 0.5f), v.PrimaryColor, 2);
                        Stroke(P(2f, 0.6f), P(len, 0.3f), v.HighlightColor);
                        break;

                    case MeleeGeometry.Stiletto:
                        Stroke(P(-2.5f), P(0.5f), Ink, 3);
                        Stroke(P(-2.5f), P(0.5f), v.HaftColor);
                        front.Oval(R(P(1f).x), R(P(1f).y), 2, 2, Ink);
                        front.Dot(R(P(1f).x), R(P(1f).y), v.GuardColor);
                        Stroke(P(1.5f), P(len), Ink, 3);
                        Stroke(P(1.5f), P(len), v.PrimaryColor);
                        Stroke(P(3f, 0.5f), P(len, 0f), v.HighlightColor);
                        break;

                    case MeleeGeometry.ChoirSpine:
                        Stroke(P(-2f), P(1f), Ink, 3);
                        Stroke(P(-2f), P(1f), v.HaftColor);
                        Stroke(P(1f), P(len * 0.55f, 1.2f), Ink, 3);
                        Stroke(P(len * 0.55f, 1.2f), P(len, -0.5f), Ink, 3);
                        Stroke(P(1f), P(len * 0.55f, 1.2f), v.PrimaryColor, 2);
                        Stroke(P(len * 0.55f, 1.2f), P(len, -0.5f), v.HighlightColor);
                        // Barbed serrated thorns along outer spine
                        front.Dot(R(P(4f, 2.2f).x), R(P(4f, 2.2f).y), v.GuardColor);
                        front.Dot(R(P(6.5f, 1.8f).x), R(P(6.5f, 1.8f).y), v.HighlightColor);
                        break;

                    case MeleeGeometry.Sword:
                        Stroke(P(-3f), P(1f), Ink, 3);
                        Stroke(P(-3f), P(1f), v.HaftColor);
                        front.Dot(R(P(-3f).x), R(P(-3f).y), v.GuardColor);
                        Stroke(P(1.2f, -3.2f), P(1.2f, 3.2f), Ink, 3);
                        Stroke(P(1.2f, -2.5f), P(1.2f, 2.5f), v.GuardColor);
                        Stroke(P(2f), P(len), Ink, 4);
                        Stroke(P(2f), P(len - 0.5f), v.PrimaryColor, 2);
                        Stroke(P(2.5f, 0.8f), P(len, 0.4f), v.HighlightColor);
                        break;

                    case MeleeGeometry.FishCutlass:
                        // Forked tail-fin pommel + curved icy perch blade + frosty eye!
                        Stroke(P(-3.5f, -2f), P(-1f, 0f), Ink, 3);
                        Stroke(P(-3.5f, 2f), P(-1f, 0f), Ink, 3);
                        Stroke(P(-3.5f, -2f), P(-1f, 0f), v.GuardColor);
                        Stroke(P(-3.5f, 2f), P(-1f, 0f), v.GuardColor);
                        Stroke(P(-1f, 0f), P(len * 0.55f, 1.4f), Ink, 5);
                        Stroke(P(len * 0.55f, 1.4f), P(len, 0.2f), Ink, 4);
                        Stroke(P(-0.5f, 0f), P(len * 0.55f, 1.2f), v.PrimaryColor, 3);
                        Stroke(P(len * 0.55f, 1.2f), P(len, 0.2f), v.HighlightColor, 2);
                        // Bright frosty dorsal edge & frozen fish eye near nose
                        Stroke(P(2f, 2.2f), P(len - 1.5f, 1.6f), White);
                        front.Dot(R(P(len - 2.2f, 0.6f).x), R(P(len - 2.2f, 0.6f).y), Ink);
                        break;

                    case MeleeGeometry.Greatsword:
                        Stroke(P(-4.5f), P(1.5f), Ink, 3);
                        Stroke(P(-4.5f), P(1.5f), v.HaftColor);
                        front.Oval(R(P(-4.5f).x), R(P(-4.5f).y), 1, 1, v.GuardColor);
                        Stroke(P(1.5f, -4.2f), P(1.5f, 4.2f), Ink, 3);
                        Stroke(P(1.5f, -3.5f), P(1.5f, 3.5f), v.GuardColor);
                        Stroke(P(2f), P(len), Ink, 5);
                        Stroke(P(2f), P(len - 0.5f), v.PrimaryColor, 3);
                        Stroke(P(2.5f, 1.0f), P(len, 0.4f), v.HighlightColor);
                        Stroke(P(3f, -0.5f), P(len - 2f, -0.5f), Steel);
                        break;

                    case MeleeGeometry.Hatchet:
                        Stroke(P(-3f), P(len), Ink, 3);
                        Stroke(P(-3f), P(len), v.HaftColor);
                        Stroke(P(-3f), P(-2f), Red);
                        for (int i = -3; i <= 2; i++)
                        {
                            float w = i < 0 ? 2.5f : 1.0f;
                            Stroke(P(len - w, i), P(len + w, i), Ink, 3);
                        }
                        for (int i = -3; i <= 2; i++)
                        {
                            float w = i < 0 ? 2.5f : 1.0f;
                            Stroke(P(len - w, i), P(len + w, i), i == -3 ? v.HighlightColor : i < 0 ? v.PrimaryColor : Steel);
                        }
                        break;

                    case MeleeGeometry.Battleaxe:
                        Stroke(P(-4.5f), P(len), Ink, 3);
                        Stroke(P(-4.5f), P(len), v.HaftColor);
                        // Sweeping double-bit crescent axe head
                        for (int i = -4; i <= 4; i++)
                        {
                            float flare = Mathf.Abs(i) >= 2 ? 3.0f : 1.4f;
                            Stroke(P(len - 1f - flare, i), P(len - 1f + flare, i), Ink, 3);
                        }
                        for (int i = -4; i <= 4; i++)
                        {
                            float flare = Mathf.Abs(i) >= 2 ? 3.0f : 1.4f;
                            int col = Mathf.Abs(i) == 4 ? v.HighlightColor : (Mathf.Abs(i) >= 2 ? v.PrimaryColor : v.GuardColor);
                            Stroke(P(len - 1f - flare, i), P(len - 1f + flare, i), col);
                        }
                        break;

                    case MeleeGeometry.Cleaver:
                        Stroke(P(-3.5f), P(len * 0.45f), Ink, 3);
                        Stroke(P(-3.5f), P(len * 0.45f), v.HaftColor);
                        // Heavy wedge-cleaver blade belly
                        for (int i = -3; i <= 2; i++)
                        {
                            float backX = i < 0 ? 3.5f : 2.5f;
                            Stroke(P(backX, i), P(len, i), Ink, 3);
                        }
                        for (int i = -3; i <= 2; i++)
                        {
                            float backX = i < 0 ? 3.5f : 2.5f;
                            int col = i == -3 ? v.HighlightColor : (i < 0 ? v.PrimaryColor : v.GuardColor);
                            Stroke(P(backX, i), P(len, i), col);
                        }
                        break;

                    case MeleeGeometry.Spear:
                        Stroke(P(-5.5f), P(len - 3.5f), Ink, 3);
                        Stroke(P(-5.5f), P(len - 3.5f), v.HaftColor);
                        Stroke(P(len - 4f, -1.2f), P(len - 4f, 1.2f), v.GuardColor);
                        Stroke(P(len - 3.5f), P(len + 1f), Ink, 4);
                        Stroke(P(len - 3.2f), P(len), v.PrimaryColor, 2);
                        Stroke(P(len - 2.5f, 0.5f), P(len + 1f, 0f), v.HighlightColor);
                        break;

                    case MeleeGeometry.Lance:
                        Stroke(P(-5f), P(1f), Ink, 3);
                        Stroke(P(-5f), P(1f), v.HaftColor);
                        // Conical jousting vamplate hand-guard + long tapered frosted lance
                        Stroke(P(1f, -3.2f), P(1f, 3.2f), Ink, 3);
                        Stroke(P(1.5f, -2.5f), P(1.5f, 2.5f), v.GuardColor, 2);
                        Stroke(P(2f), P(len * 0.65f), Ink, 5);
                        Stroke(P(len * 0.65f), P(len + 1f), Ink, 3);
                        Stroke(P(2f), P(len * 0.65f), v.PrimaryColor, 3);
                        Stroke(P(len * 0.65f), P(len + 1f), v.HighlightColor, 2);
                        Stroke(P(2.5f, 1.0f), P(len, 0.3f), White);
                        break;

                    case MeleeGeometry.Glaive:
                        Stroke(P(-5.5f), P(len - 5.5f), Ink, 3);
                        Stroke(P(-5.5f), P(len - 5.5f), v.HaftColor);
                        Stroke(P(len - 5.5f, -1.5f), P(len - 5.5f, 1.5f), v.GuardColor, 2);
                        // Sweeping curved emerald glaive blade
                        Stroke(P(len - 5f, 0f), P(len - 1f, 1.8f), Ink, 4);
                        Stroke(P(len - 1f, 1.8f), P(len + 1.5f, -0.8f), Ink, 3);
                        Stroke(P(len - 5f, 0f), P(len - 1f, 1.6f), v.PrimaryColor, 2);
                        Stroke(P(len - 1f, 1.6f), P(len + 1.5f, -0.8f), v.HighlightColor);
                        Stroke(P(len - 4f, 1.4f), P(len, 1.8f), White);
                        break;

                    case MeleeGeometry.Cudgel:
                        Stroke(P(-3f), P(len * 0.45f), Ink, 3);
                        Stroke(P(len * 0.45f), P(len), Ink, 5);
                        Stroke(P(-3f), P(len * 0.45f), v.HaftColor);
                        Stroke(P(len * 0.45f), P(len), v.PrimaryColor, 3);
                        Stroke(P(len * 0.5f, 1f), P(len - 0.5f, 1f), v.HighlightColor);
                        break;

                    case MeleeGeometry.Mace:
                        Stroke(P(-3.5f), P(len - 2.5f), Ink, 3);
                        Stroke(P(-3.5f), P(len - 2.5f), v.HaftColor);
                        // Flanged steel mace head
                        front.Oval(R(P(len - 1f).x), R(P(len - 1f).y), 3, 3, Ink);
                        front.Oval(R(P(len - 1f).x), R(P(len - 1f).y), 2, 2, v.PrimaryColor);
                        Stroke(P(len - 1f, -3f), P(len - 1f, 3f), v.HighlightColor);
                        Stroke(P(len - 3.5f), P(len + 1.5f), v.HighlightColor);
                        break;

                    case MeleeGeometry.Pipe:
                        // Heavy dark-iron industrial pipe with threaded elbow collar!
                        Stroke(P(-3.5f), P(len), Ink, 4);
                        Stroke(P(-3.5f), P(len), v.PrimaryColor, 2);
                        Stroke(P(-3f, 0.8f), P(len - 1f, 0.8f), v.HighlightColor);
                        // Bent elbow collar at tip
                        Stroke(P(len - 0.5f, 0f), P(len + 0.5f, -2.5f), Ink, 4);
                        Stroke(P(len - 0.5f, 0f), P(len + 0.5f, -2.5f), v.GuardColor, 2);
                        break;

                    case MeleeGeometry.SaltRake:
                        // Long wooden shaft + wide salt-crusted cross-bar with tines!
                        Stroke(P(-4.5f), P(len - 1f), Ink, 3);
                        Stroke(P(-4.5f), P(len - 1f), v.HaftColor);
                        Stroke(P(len - 1f, -4.5f), P(len - 1f, 4.5f), Ink, 3);
                        Stroke(P(len - 1f, -4f), P(len - 1f, 4f), v.GuardColor);
                        for (int ti = -4; ti <= 4; ti += 2)
                        {
                            Stroke(P(len - 1f, ti), P(len + 1.5f, ti), Ink, 2);
                            Stroke(P(len - 0.5f, ti), P(len + 1.5f, ti), v.PrimaryColor);
                        }
                        break;

                    case MeleeGeometry.Warhammer:
                        Stroke(P(-4f), P(len), Ink, 3);
                        Stroke(P(-4f), P(len), v.HaftColor);
                        // Bevelled forge hammer block + back spike
                        Stroke(P(len - 1f, -3.5f), P(len - 1f, 3.5f), Ink, 5);
                        Stroke(P(len - 1f, -3f), P(len - 1f, 3f), v.PrimaryColor, 3);
                        Stroke(P(len, -2.5f), P(len, 2.5f), v.HighlightColor);
                        Stroke(P(len - 1f, 2.5f), P(len - 1f, 4.5f), v.GuardColor);
                        break;

                    case MeleeGeometry.Maul:
                        Stroke(P(-4.5f), P(len), Ink, 3);
                        Stroke(P(-4.5f), P(len), v.HaftColor);
                        // Massive heavy maul counterweight cylinder
                        Stroke(P(len - 1.5f, -4.5f), P(len - 1.5f, 4.5f), Ink, 6);
                        Stroke(P(len - 1.5f, -4f), P(len - 1.5f, 4f), v.PrimaryColor, 4);
                        Stroke(P(len - 0.2f, -3.5f), P(len - 0.2f, 3.5f), v.HighlightColor, 2);
                        Stroke(P(len - 1.5f, -1f), P(len - 1.5f, 1f), v.GuardColor, 3);
                        break;
                }

                // Live elemental aura glimmer along the weapon tip during the swing!
                if (v.Element != MeleeElement.None && u > 0.10f && u < 0.88f)
                {
                    Vector2 tip = P(len);
                    int tx = R(tip.x), ty = R(tip.y);
                    int phase = R(u * 14f);
                    switch (v.Element)
                    {
                        case MeleeElement.Fire:
                            front.Glow(tx, ty, 3, Fire, 110);
                            front.Dot(tx + ((phase & 1) == 0 ? 1 : -1), ty + 2, GoldLight);
                            break;
                        case MeleeElement.Ice:
                            front.Glow(tx, ty, 3, Foam, 95);
                            front.Dot(tx, ty + ((phase & 1) == 0 ? 1 : -1), White);
                            break;
                        case MeleeElement.Lightning:
                            front.Glow(tx, ty, 3, GoldLight, 115);
                            front.Line(tx - 2, ty + 1, tx + 2, ty - 1, White);
                            break;
                        case MeleeElement.Acid:
                        case MeleeElement.Poison:
                            front.Dot(tx, ty - 2 - (phase % 3), v.HighlightColor);
                            front.Dot(tx + 1, ty - 1, v.PrimaryColor);
                            break;
                        case MeleeElement.Arcane:
                        case MeleeElement.Sonic:
                            front.Glow(tx, ty, 3, v.TrailColor, 100);
                            break;
                        case MeleeElement.Spore:
                            front.Dot(tx - 1, ty + 2, Light);
                            front.Dot(tx + 2, ty + 1, Leaf);
                            break;
                    }
                }
            }

            private void DrawMeleeImpact(int hx, int hy, MeleeWeaponVisual v, float p)
            {
                if (p < 0f || p >= 1f) return;
                int fade = 255 - R(p * p * 245f);

                // Crisp white-hot contact cross starburst in first moments of hit
                if (p < 0.42f)
                {
                    float flash = 1f - p / 0.42f;
                    int arm = R(2f + 4f * flash);
                    int fAlpha = R(240f * flash);
                    front.Line(hx - arm, hy, hx + arm, hy, White, 1, fAlpha);
                    front.Line(hx, hy - arm, hx, hy + arm, White, 1, fAlpha);
                    front.Dot(hx, hy, GoldLight, fAlpha);
                }

                // Blunt / Hammer / Sonic / Lightning expanding shockwave ring
                if (v.Motion is MeleeMotion.BluntSwing or MeleeMotion.HammerSmash or MeleeMotion.UnarmedStrike
                    || v.Element is MeleeElement.Sonic or MeleeElement.Lightning)
                {
                    int rad = R(2f + (v.Motion == MeleeMotion.HammerSmash ? 11f : 8f) * p);
                    int ringCol = v.Element == MeleeElement.Sonic ? Foam
                        : v.Element == MeleeElement.Lightning ? GoldLight
                        : v.Element == MeleeElement.Salt ? White : Gold;
                    front.Ring(hx, hy, rad, Math.Max(2, rad * 2 / 3), ringCol, R(fade * 0.85f));
                    if (v.Element == MeleeElement.Sonic && p > 0.16f)
                    {
                        int r2 = R(1f + 6f * (p - 0.16f));
                        front.Ring(hx, hy, r2, Math.Max(1, r2 * 2 / 3), White, R(fade * 0.7f));
                    }
                }

                // Lightning jagged bolt forks on ThunderHammer impact!
                if (v.Element == MeleeElement.Lightning && p < 0.55f)
                {
                    int la = R((1f - p / 0.55f) * 245f);
                    front.Line(hx, hy, hx + 4, hy + 5, GoldLight, 1, la);
                    front.Line(hx + 4, hy + 5, hx + 2, hy + 9, White, 1, la);
                    front.Line(hx, hy, hx - 5, hy + 3, GoldLight, 1, la);
                    front.Line(hx - 5, hy + 3, hx - 7, hy - 2, Foam, 1, la);
                }

                // Radial spark / elemental particle burst leaving contact point
                int count = v.Motion is MeleeMotion.HeavyCleave or MeleeMotion.HammerSmash or MeleeMotion.PolearmSweep ? 10 : 7;
                int spread = v.Motion is MeleeMotion.HeavyCleave or MeleeMotion.HammerSmash ? 14 : 10;
                int mainCol = v.Element switch
                {
                    MeleeElement.Fire => Fire,
                    MeleeElement.Ice => Foam,
                    MeleeElement.Acid => Leaf,
                    MeleeElement.Poison => Light,
                    MeleeElement.Lightning => GoldLight,
                    MeleeElement.Sonic => Foam,
                    MeleeElement.Arcane => Purple,
                    MeleeElement.Spore => Leaf,
                    MeleeElement.Salt => White,
                    _ => GoldLight
                };
                int secCol = v.Element switch
                {
                    MeleeElement.Fire => GoldLight,
                    MeleeElement.Ice => White,
                    MeleeElement.Acid => Green,
                    MeleeElement.Poison => Green,
                    MeleeElement.Lightning => White,
                    MeleeElement.Arcane => GoldLight,
                    MeleeElement.Spore => Light,
                    _ => White
                };

                for (int i = 0; i < count; i++)
                {
                    float ang = (i * 2.39996f) + 0.4f; // golden-angle radial scatter
                    float dist = spread * p * (0.65f + (i % 3) * 0.22f);
                    float grav = (v.Element is MeleeElement.Acid or MeleeElement.Salt or MeleeElement.None) ? -4.5f * p * p : 1.5f * p;
                    int px = hx + R(Mathf.Cos(ang) * dist);
                    int py = hy + R(Mathf.Sin(ang) * dist + grav);
                    int col = (i & 1) == 0 ? mainCol : secCol;
                    front.Box(px, py, (i % 3 == 0 && p < 0.5f) ? 2 : 1, 1, col, fade);
                }
            }
        }
    }
}
