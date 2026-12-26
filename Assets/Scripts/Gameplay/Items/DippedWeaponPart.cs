namespace CavesOfOoo.Core
{
    /// <summary>What a porous weapon has soaked up, and how many wounds it will still reach. Gone when the last is spent.</summary>
    public sealed class DippedWeaponPart : Part
    {
        public override string Name => "DippedWeapon";

        /// <summary>A liquid's id, or <see cref="BoneDipping.Venom"/>.</summary>
        public string Carries = "";
        public int Hits;
    }
}
