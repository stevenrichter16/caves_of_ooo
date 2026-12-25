using System;
using System.Collections.Generic;
using System.Globalization;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Data definition for one tinkering recipe.
    /// Mirrors Qud's data-driven recipes: ID + output + bit cost + optional ingredient.
    /// </summary>
    [Serializable]
    public class TinkerRecipe
    {
        public string ID;
        public string DisplayName;
        public string Blueprint;
        public string Type;
        public string Cost;
        public string Ingredient;
        public int NumberMade = 1;

        // Optional mod-target constraints used when Type == "Mod".
        // These are intentionally simple for V1.
        public string TargetPart;
        public string TargetTag;
        public string TargetBlueprint;

        /// <summary>
        /// Optional player-facing effect summary shown in the Tinker
        /// description panel when the recipe is highlighted. Tier-agnostic —
        /// the recipe describes the EFFECT KIND ("Bonus damage vs Undead"),
        /// not the specific number (which depends on the mineral's tier).
        /// Per-instance tier-aware numbers surface when the player examines
        /// the enhanced item itself (via IItemEnhancement.GetEffectDescription).
        /// Empty for recipes that don't yet have a description.
        /// </summary>
        public string Description;

        /// <summary>
        /// What ordinary play pays: carried goods as "Blueprint*count" separated by commas, the main one first.
        /// Empty means the recipe exists only for the developer bit locker and is never listed.
        /// </summary>
        public string Materials;

        /// <summary>Where the work is done: Forge, Cutting (a carried cutting tool), Fire, or empty for hand work.</summary>
        public string Work;

        /// <summary>Recipe list section, a <see cref="PackRecipeCategory"/> name. Empty is Tinkering.</summary>
        public string Section;

        [NonSerialized] private (string Blueprint, int Count)[] _needs;

        /// <summary><see cref="Materials"/>, read once. Empty when any entry is malformed.</summary>
        internal IReadOnlyList<(string Blueprint, int Count)> Needs => _needs ??= ReadNeeds(Materials);

        internal void PriceIn(TinkerRecipe entry)
        {
            Materials = entry.Materials; Work = entry.Work; Section = entry.Section;
            _needs = null;
        }

        private static (string, int)[] ReadNeeds(string text)
        {
            var needs = new List<(string, int)>();
            foreach (string entry in (text ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = entry.Split('*');
                string blueprint = pair[0].Trim();
                if (pair.Length != 2 || blueprint.Length == 0 || needs.Exists(need => need.Item1 == blueprint)
                    || !int.TryParse(pair[1], NumberStyles.None, CultureInfo.InvariantCulture, out int count)
                    || count < 1) return Array.Empty<(string, int)>();
                needs.Add((blueprint, count));
            }
            return needs.ToArray();
        }
    }
}
