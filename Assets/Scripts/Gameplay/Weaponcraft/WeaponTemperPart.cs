namespace CavesOfOoo.Core
{
    /// <summary>
    /// Temper state on a forged/tempered weapon (§7.1 Layer 2). Tracks how
    /// many quenches the metal has taken and the total Hitpoints-max penalty
    /// applied, so a re-forge can restore it exactly (re-forging melts the
    /// temper away — see WeaponForgingService.TryReforge).
    ///
    /// Plain public fields → save-layer friendly via reflection, like
    /// RentalPart/WeaponAssemblyPart.
    /// </summary>
    public class WeaponTemperPart : Part
    {
        public override string Name => "WeaponTemper";

        /// <summary>Quenches taken. Capped at WeaponTemperingService.MaxTempers.</summary>
        public int TemperCount = 0;

        /// <summary>Total Hitpoints-max penalty applied — restored on re-forge.</summary>
        public int HpPenaltyTotal = 0;

        /// <summary>The on-hit specs the tempers appended (';'-joined), for display/debugging.</summary>
        public string AppliedSpecsRaw = "";

        // Stacks and old saves need the full, original RenderPart name.
        internal static string ResolveDisplayName(string name)
        {
            int space = name.IndexOf(' ');
            int next = space + 1;
            if (space < 1 || name.Length <= next * 2 || string.CompareOrdinal(name, 0, name, next, next) != 0)
                return name;

            string first = name.Substring(0, space);
            return first == "quenched" || first.EndsWith("-quenched", System.StringComparison.Ordinal)
                ? "twice " + name.Substring(next) : name;
        }
    }
}
