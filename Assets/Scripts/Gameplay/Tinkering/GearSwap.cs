using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// One material that can stand in for another as the main stuff of a weapon or a piece of armor, and what it is
    /// like. Authored beside the recipe costs, so it holds for every recipe with that main material. The numbers
    /// describe the material; no recipe names a substitute.
    /// </summary>
    [Serializable]
    public sealed class GearSwap
    {
        /// <summary>The usual main material, and the carried good that replaces it.</summary>
        public string For, Use;
        /// <summary>How many are needed for each one of the usual material.</summary>
        public int Per = 1;
        /// <summary>The largest piece it can make, counted in the usual material. Zero is no limit.</summary>
        public int Most;
        /// <summary>Weapon or Armor. Empty is both.</summary>
        public string On;
        /// <summary>Where it is worked, when that differs from the recipe's own place.</summary>
        public string Work;
        /// <summary>The word for it in a name, and the usual material's word that it replaces ("iron helmet").</summary>
        public string Name, Replaces;
        /// <summary>One plain sentence for the recipe and the finished thing, and one more for what it does as armour or as a weapon with weight behind it.</summary>
        public string Note, Worn, Heavy;
        /// <summary>Short properties for comparing materials before choosing one.</summary>
        public string Trait, WornTrait;

        public int WeightPercent = 100;
        /// <summary>Damage added to an edged or pointed weapon, and to a blunt one.</summary>
        public int EdgeDamage, BluntDamage;
        /// <summary>Penetration added to an edged or pointed weapon, and to a blunt one.</summary>
        public int EdgePen, BluntPen;
        public int AV, DV;
        /// <summary>Added to the wearer while it is worn, in the ordinary equipment form ("AcidResistance:-15").</summary>
        public string Bonuses;

        public string MaterialID, MaterialTags, Composition;
        public float Combustibility, Conductivity, Brittleness, Porosity;
        /// <summary>An enhancement the material itself carries into a weapon.</summary>
        public string Enhancement;
        public int EnhancementTier = 1;
        /// <summary>What a finished piece comes apart into.</summary>
        public string Remains;

        internal bool Valid => !string.IsNullOrWhiteSpace(For) && !string.IsNullOrWhiteSpace(Use) && For != Use
            && !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Remains) && Per > 0 && WeightPercent > 0 && Most >= 0;
    }
}
