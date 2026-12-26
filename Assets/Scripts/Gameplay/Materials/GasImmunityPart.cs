using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// G.6 — per-type gas immunity Part. Direct port of Qud's
    /// <c>XRL.World.Parts.GasImmunity</c> (GasImmunity.cs:1-41).
    ///
    /// <para><b>How it works.</b> Listens to <c>CheckGasCanAffect</c>
    /// (the event the filter pipeline in
    /// <see cref="IObjectGasBehaviorPart.CheckCanAffect"/> fires).
    /// When the event's <c>GasType</c> param matches this Part's
    /// <see cref="GasType"/>, <c>HandleEvent</c> returns false — which
    /// in CoO's event system causes <c>FireEvent</c> to return false →
    /// the gas treats it as vetoed (Entity.cs:255-265).</para>
    ///
    /// <para><b>Multi-type immunity.</b> A creature can carry multiple
    /// <c>GasImmunityPart</c> instances, one per immune type. They're
    /// independent — a creature with two GasImmunityParts (one for
    /// "Poison", one for "Cryo") is immune to both but still
    /// vulnerable to "Stun"/"Sleep"/etc. Empty <see cref="GasType"/>
    /// matches nothing (defensive — opt-out of "" being a blanket
    /// match).</para>
    /// </summary>
    public class GasImmunityPart : Part
    {
        public override string Name => "GasImmunity";

        /// <summary>The <see cref="GasPoolPart.GasType"/> this Part
        /// makes the wearer immune to. Case-sensitive: "Poison" ≠
        /// "poison" (mirroring the broader engine convention; see
        /// LA-followup for the related ImmuneElement case-insensitivity
        /// fix on liquids — gas-attribute strings are not user-facing
        /// content the same way, so leave case-sensitive for now).</summary>
        public string GasType = "";

        /// <summary>True when this immunity covers the gas type. Content may name the type ("Poison")
        /// or one gas of that type ("poison-vapor"); both read the same. Case-sensitive.</summary>
        public bool Covers(string gasType) => !string.IsNullOrEmpty(GasType) && !string.IsNullOrEmpty(gasType)
            && (string.Equals(GasType, gasType, System.StringComparison.Ordinal)
                || string.Equals(GasRegistry.Get(GasType)?.GasType, gasType, System.StringComparison.Ordinal));

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != "CheckGasCanAffect") return true;
            if (string.IsNullOrEmpty(GasType)) return true; // empty = no match
            string eventType = e.GetParameter<string>("GasType");
            if (Covers(eventType))
            {
                if (Diag.IsChannelEnabled("gas"))
                    Diag.Record("gas", "ImmunityVeto", ParentEntity, null,
                        new { immuneTo = GasType });
                // S55: a cloud that does nothing to the one standing in it is worth noticing.
                CreatureLessons.LearnHabit(ParentEntity, ParentEntity?.SpatialZone, CreatureLessons.Breathes + (GasRegistry.Get(GasType)?.DisplayName ?? GasType).ToLowerInvariant())?.Tell();
                return false; // veto: target is immune
            }
            return true;
        }
    }
}
