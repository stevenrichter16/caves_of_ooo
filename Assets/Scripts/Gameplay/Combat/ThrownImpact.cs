using System;

namespace CavesOfOoo.Core
{
    /// <summary>Additional properties of the unit in flight. A material keeps its
    /// original crafting and melee behaviour when it isn't being thrown.</summary>
    internal readonly struct ThrownImpact
    {
        enum Kind { None, Confuse, Bleed, Bypass }
        readonly Kind kind;
        readonly int chance;

        ThrownImpact(Kind kind, int chance)
        {
            this.kind = kind;
            this.chance = chance;
        }

        public static ThrownImpact For(Entity unit) => unit?.BlueprintName switch
        {
            "SlingBall" when unit.GetPart<SlingGearPart>()?.Spiked==true => new(Kind.Bleed,25),
            "SlingBall" or "SillBankGravel" or "ChoirIron" or "MuteStone" => new(Kind.Confuse, 15),
            "GlowQuartz" or "SpurgrassSpine" => new(Kind.Bleed, OnHitClassEffects.CUTTING_BLEED_CHANCE_PERCENT),
            "IronSpikeComponent" or "Spear" or "LoanerSpear" or "EmberSpear" => new(Kind.Bypass, 15),
            _ => default
        };

        // Some hard goods have no Material part. Keep the physical rule
        // independent of the presence, sight or hostility of any listener.
        internal static bool Clatters(Entity unit, Cell landing)
        {
            if (landing == null || landing.Level != WalkLevel.Ground || landing.HasObjectWithPart<HushStripPart>())
                return false;
            foreach (var other in landing.Occupants)
                if (other.GetPart<LiquidPoolPart>() is { Volume: > 0 }) return false;
            return CanClatter(unit);
        }

        internal static bool CanClatter(Entity unit) => unit != null
            && (unit.HasTag("Metal") || unit.HasTag("Glass") || unit.HasTag("Stone")
                || unit.BlueprintName is "Bone" or "GoldCoin" or "SlingBall" or "SillBankGravel"
                    or "ChoirIron" or "GlowQuartz" or "MemoryMarble" or "Tepuibone"
                    or "LiquidFlask" or "ClayFlask" or "TonicFlask" or "WritingInkVial");

        public string Description => kind switch
        {
            Kind.Confuse => $"Throw · {chance}% base chance to confuse for {OnHitClassEffects.PIERCING_CONFUSE_DURATION} turns on damage.",
            Kind.Bleed => $"Throw · {chance}% base chance to cause bleeding on damage.",
            Kind.Bypass => $"Throw · {chance}% base chance to ignore armor on this hit.",
            _ => null
        };

        public bool BypassesArmor(int armor, int classPoints, Random rng) =>
            kind == Kind.Bypass && armor > 0 && rng.Next(100) < CombatMomentum.AfflictionChance(chance, classPoints);

        // Keep the normal damage attributes and weapon hooks intact. Never give
        // a modified weapon a second roll for an effect it already has by class.
        public void AfterDamage(Damage damage, int lost, Entity target, Entity source, Zone zone, Random rng)
        {
            if (lost <= 0) return;
            if (kind == Kind.Confuse && !damage.HasAttribute("Piercing"))
                OnHitClassEffects.TryApplyConfused(target, source, zone, rng, damage.AfflictionChance(chance));
            if (kind == Kind.Bleed && !damage.HasAttribute("Cutting"))
                OnHitClassEffects.TryApplyBleeding(target, source, zone, rng, damage.AfflictionChance(chance));
        }
    }
}
