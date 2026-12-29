using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Data-only definition of a liquid (LQ.2). Mirrors Qud's
    /// flyweight <c>BaseLiquid</c> (one shared definition per liquid
    /// type), but JSON-driven instead of <c>[IsLiquid]</c>-reflected —
    /// matching CoO's <see cref="MaterialReactionBlueprint"/> loading
    /// convention so a new liquid is a JSON row, not a C# class.
    ///
    /// <para>Unity <see cref="UnityEngine.JsonUtility"/> cannot
    /// deserialize <c>Dictionary</c> or nested generics beyond
    /// <c>List&lt;[Serializable]&gt;</c>, so the modifier collections
    /// are <c>List&lt;LiquidStatMod&gt;</c> and per-turn damage is a
    /// nested <c>[Serializable]</c> class — the same shape that works
    /// for <see cref="MaterialReactionBlueprint"/>.</para>
    /// </summary>
    [Serializable]
    public class LiquidDefinition
    {
        /// <summary>Stable lookup key (e.g. "water", "oil", "acid").</summary>
        public string Id;

        /// <summary>Human-readable noun ("water").</summary>
        public string DisplayName;

        /// <summary>Optional ground-reaction family. Aqueous solutions retain
        /// their literal identity for collection but share water's tile reactions.</summary>
        public string GroundReactionFamily = "";

        /// <summary>Coat adjective shown on the creature ("wet",
        /// "oily", "acid-covered").</summary>
        public string Adjective;

        /// <summary>Pool glyph + CGA color (for LQ.3 puddle render).</summary>
        public string Glyph = "~";
        public string Color = "&c";

        /// <summary>Electric-damage amplification driver (Qud's
        /// MixedElectricalConductivity). Water ~100, oil 0.</summary>
        public int Conductivity;

        /// <summary>Fire-damage amplification driver (Qud's
        /// Combustibility). Oil 90, water negative.</summary>
        public int Combustibility;

        /// <summary>Percent fire-damage REDUCTION while coated
        /// (water damps fire). 0 = none.</summary>
        public int FireDampen;

        /// <summary>Ignition point for the coat/soaked items
        /// (Qud's FlameTemperature). 99999 = won't ignite.</summary>
        public int FlameTemperature = 99999;

        /// <summary>How readily it coats per contact (Qud's
        /// Adsorbence). 100 = fully.</summary>
        public int Adsorbence = 100;

        /// <summary>Drip-off amount per turn (Qud's Fluidity).</summary>
        public int Fluidity;

        /// <summary>Evaporation amount per turn (Qud's
        /// Evaporativity).</summary>
        public int Evaporativity;

        /// <summary>Stain conversion rate (LQ.8 deferred — carried
        /// now so the data shape is stable).</summary>
        public int Staining;

        /// <summary>Stepping onto this liquid can slide you one random
        /// cell (Qud's <c>SlipperyWhenWet/Frozen</c>; the roll lives in
        /// <see cref="LiquidSlipSystem"/>, Docs/LIQUID-SLIP.md). The gate;
        /// <see cref="SlipChance"/> is the odds.</summary>
        public bool Slippery;

        /// <summary>Percent chance to slip per step onto the liquid when
        /// <see cref="Slippery"/>. Absent from JSON ⇒ 50, deliberately
        /// not 0: a row that says slippery must BE slippery, never a
        /// silent flag (the fail-silent shape the status study kept
        /// finding). Flat for now — the Agility save is a documented
        /// follow-up that will modify this base, not replace it
        /// (Docs/LIQUID-SLIP.md §7). Clamped to [0,100] at read time.</summary>
        public int SlipChance = 50;

        /// <summary>Pool applies stuck/slow on enter (honey-class,
        /// LQ.5/LQ.6).</summary>
        public bool Sticky;

        /// <summary>Ongoing damage each turn the coat persists
        /// (acid-class). Null/zero = no tick.</summary>
        public LiquidPerTurnDamage PerTurnDamage;

        /// <summary>Combat-stat deltas applied while coated, reversed
        /// on removal (LQ.6 stat liquids — pitch, ichor).</summary>
        public List<LiquidStatMod> StatModifiers;

        /// <summary>Resistance-stat deltas applied while coated,
        /// reversed on removal (LQ.6 — brine, ichor).</summary>
        public List<LiquidStatMod> ResistanceModifiers;

        /// <summary>Optional status-effect name applied while coated
        /// (LQ.5). Empty = none.</summary>
        public string FollowOnEffect;

        /// <summary>LB: if &gt; 0, the coat attaches a
        /// <c>LightSourcePart</c> with this radius (lantern-beetle
        /// ichor). 0 = no light. Wired by
        /// <c>LiquidCoveredEffect.OnApply/OnRemove</c>.</summary>
        public int LightRadius;

        /// <summary>LB: color code (e.g. "&amp;Y") for the attached
        /// LightSourcePart. Ignored when <see cref="LightRadius"/> is 0.</summary>
        public string LightColor;

        /// <summary>LB: if &gt; 0, the coat intercepts a killing blow
        /// (memory-bath one-shot resurrection). Restores HP to
        /// <c>Max * percent / 100</c>, consumes the coat. 0 = no anchor.
        /// Wired by <c>LiquidCoveredEffect.OnBeforeTakeDamage</c>.</summary>
        public int DeathAnchorPercent;

        /// <summary>LA: if non-empty, incoming damage carrying the matching
        /// elemental flag is fully nullified (Amount→0). Distinct from
        /// resistance, which scales. One of "Heat", "Cold", "Electric",
        /// "Acid" — matched via <c>Damage.Is{Element}Damage()</c> so the
        /// alias-collapse precedent (Lightning→Electric, Fire→Heat, etc.)
        /// applies automatically. Empty = no immunity.
        /// Wired by <c>LiquidCoveredEffect.OnBeforeTakeDamage</c>
        /// (veined-pulse-mycelium).</summary>
        public string ImmuneElement;

        /// <summary>LA: if &gt; 0, X% of the damage that lands on the wearer
        /// is dealt back to the attacker on a separate <c>ApplyDamage</c>
        /// call with <c>source=null</c> — the null source is the
        /// cycle-breaker that prevents two mirror-coated entities from
        /// infinitely bouncing damage. 0 = no reflect.
        /// Wired by <c>LiquidCoveredEffect.OnTakeDamage</c>
        /// (choir-mirror-mucilage).</summary>
        public int ReflectPercent;

        /// <summary>LA: if true, the coat snapshots HP at
        /// <c>OnApply</c>/<c>OnTurnStart</c> and writes it back at
        /// <c>OnTurnEnd</c> BEFORE the dry-down — damage taken during
        /// the turn is undone (felling-counter resin, Antikythera-style
        /// time-tech, §L3). Only undoes net damage (a higher current HP
        /// from intra-turn healing is preserved); does not resurrect
        /// (a dead wearer at OnTurnEnd is not revived).
        /// Wired by <c>LiquidCoveredEffect.OnTurnStart/OnTurnEnd</c>
        /// (felling-counter-resin).</summary>
        public bool HpRewindOnTurnEnd;

        /// <summary>LA: if true, every hit (with a non-null Source) shoves
        /// the wearer 1 cell directly opposite the attacker via
        /// <c>Zone.MoveEntity</c>. Threshold-greeting / Drosera rejection
        /// (§L6). Blocked cells / out-of-bounds = no-op (MoveEntity
        /// returns false; no crash). Resolves the zone via
        /// <c>SettlementRuntime.ActiveZone</c>; a null zone (EditMode
        /// without a built scene) silently skips knockback.
        /// Wired by <c>LiquidCoveredEffect.OnTakeDamage</c>
        /// (pebble-sundew-dew).</summary>
        public bool KnockbackOnHit;

        /// <summary>LA: if true, fatal incoming damage is forced to
        /// <c>Amount=0</c> — permanently, with no consumption (distinct
        /// from <see cref="DeathAnchorPercent"/> which is one-shot). The
        /// wearer becomes effectively undying for as long as the coat
        /// persists. Pairs with <see cref="BlockAction"/> for the
        /// "Held Breath / Apatheia" total-non-violence configuration
        /// (§L8): the coat refuses to die but also refuses to act.
        /// Wired by <c>LiquidCoveredEffect.OnBeforeTakeDamage</c>
        /// (held-breath-lacquer).</summary>
        public bool PreventDeath;

        /// <summary>LA: if true, the coat overrides
        /// <see cref="LiquidCoveredEffect.AllowAction"/> to return false
        /// — the wearer cannot take any action (attack, cast, move
        /// IF the action-loop consults AllowAction). Held Breath /
        /// Apatheia total-pacifism. Wearer can still be hit; pairs with
        /// <see cref="PreventDeath"/> for the "I cannot die, but I will
        /// not strike" configuration.
        /// Wired by <c>LiquidCoveredEffect.AllowAction</c>
        /// (held-breath-lacquer).</summary>
        public bool BlockAction;

        /// <summary>The numbers at which a liquid is said to burn readily, carry a charge, or damp fire in a reader: the data's own scale (oil and pitch 90, sap 70; water and brine 100, iron-gall ink 60; water 40, mire 50).</summary>
        public const int BurnsReadilyAt = 70, CarriesChargeAt = 50, DampsFireAt = 30;

        /// <summary>What this liquid is good or bad for, in one plain sentence ("It burns readily and makes ground slippery."), derived from its own numbers and flags and never showing one; empty when there is nothing to say.</summary>
        public string DescribeTraits()
        {
            var traits = new List<string>(5);
            if (Combustibility >= BurnsReadilyAt) traits.Add("burns readily");
            if (Conductivity >= CarriesChargeAt) traits.Add("conducts electricity");
            if (FireDampen >= DampsFireAt) traits.Add("damps fire");
            if (Slippery) traits.Add("makes ground slippery");
            if (Sticky) traits.Add("clings");
            if (traits.Count == 0) return "";
            string last = traits[traits.Count - 1];
            return "It " + (traits.Count == 1 ? last : string.Join(", ", traits.GetRange(0, traits.Count - 1)) + " and " + last) + ".";
        }
    }

    [Serializable]
    public class LiquidPerTurnDamage
    {
        public int Amount;
        public string Type;
    }

    [Serializable]
    public class LiquidStatMod
    {
        public string Stat;
        public int Delta;
    }

    [Serializable]
    public class LiquidDefinitionCollection
    {
        public List<LiquidDefinition> Liquids;
    }
}
