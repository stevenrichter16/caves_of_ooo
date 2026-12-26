namespace CavesOfOoo.Core
{
    /// <summary>
    /// The two material properties that decide most experiments, in words
    /// (Docs/SYSTEMIC-DEPTH.md §S7). Each clause asks the same predicate the
    /// simulation asks, so the reader cannot promise what the world refuses.
    /// It states properties and never what to do with them.
    ///
    /// <para>Objects only. A creature's answers depend on resistances and saves, and
    /// those are for the player to find out (<see cref="CreatureLessons"/>). Current
    /// state (wet, spent, alight) is reported elsewhere: this is what the thing is
    /// made of.</para>
    /// </summary>
    public static class MaterialBehaviour
    {
        const string Charge = "carries electricity";

        /// <summary>Null when neither property is worth a line.</summary>
        public static string Describe(Entity thing)
        {
            var material = thing?.GetPart<MaterialPart>();
            if (material == null && thing?.GetPart<WeaponAssemblyPart>()?.HeadConducts == true) return Charge;
            if (material == null) return MaterialTraits.Describe(thing);
            if (material.ParentEntity != thing || thing.HasTag("Creature")) return null;
            string fire = Fire(thing, material);
            string charge = ObjectStatusMatrix.IsConductiveMaterial(material)
                || material.Conductivity >= TilePropagationSystem.ConductiveThreshold ? Charge : null;
            string worn = MaterialTraits.Describe(thing), own = fire == null ? charge : charge == null ? fire : fire + "; " + charge;
            return own == null ? worn : worn == null ? own : own + "; " + worn;
        }

        static string Fire(Entity thing, MaterialPart material)
        {
            var thermal = thing.GetPart<ThermalPart>();
            if (thermal == null || !(material.Combustibility > 0f) || !ObjectStatusMatrix.Burns(thing)
                // Built to hold a fire (a hearth, a lit campfire): already past its own flame point.
                || thermal.IsAflame) return null;
            // Heat needed from rest, measured against the game's own doses.
            float joules = (thermal.GetEffectiveFlameTemperature() - thermal.AmbientTemperature)
                * (thermal.HeatCapacity > 0f ? thermal.HeatCapacity : 1f);
            return joules <= FireDose.TinderIgnition ? "catches fire easily"
                : joules <= FireDose.Ignition ? "burns" : "burns, but slow to catch";
        }
    }
}
