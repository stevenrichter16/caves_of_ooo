using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A recipe with its materials chosen. The main material may be another that suits the piece, and the cord of a
    /// weapon may be any finished weapon binding. The recipe row, its preview, its cost and the made thing all read
    /// their numbers here, so none of them can disagree.
    /// </summary>
    internal sealed class GearPlan
    {
        /// <summary>Property on a finished piece: the material, or else the binding, that made it something other than the ordinary one.</summary>
        internal const string MadeWith = "MadeWith";
        const string Cord = "KnotflaxCord", Weapon = "Weapon", Armor = "Armor";

        readonly EntityFactory factory;
        readonly WeaponBinding binding;
        internal readonly TinkerRecipe Recipe;
        internal readonly GearSwap Swap;
        internal readonly string Binding;
        internal readonly IReadOnlyList<(string Blueprint, int Count)> Needs;
        internal bool Plain => Swap == null && Binding == null;
        internal string Work => string.IsNullOrEmpty(Swap?.Work) ? Recipe.Work : Swap.Work;

        sealed class WeaponBinding { internal int Pen, Hit; internal string OnHit, Name; }

        GearPlan(EntityFactory factory, TinkerRecipe recipe, GearSwap swap, string bindingBlueprint, WeaponBinding binding)
        {
            this.factory = factory; this.binding = binding; Recipe = recipe; Swap = swap; Binding = bindingBlueprint;
            if (Plain) { Needs = recipe.Needs; return; }
            var needs = new List<(string Blueprint, int Count)>();
            for (int i = 0; i < recipe.Needs.Count; i++)
            {
                var need = recipe.Needs[i];
                if (i == 0 && swap != null) need = (swap.Use, need.Count * swap.Per);
                else if (i > 0 && binding != null && need.Blueprint == Cord) need = (bindingBlueprint, 1);
                int same = needs.FindIndex(n => n.Blueprint == need.Blueprint);
                if (same < 0) needs.Add(need); else needs[same] = (need.Blueprint, needs[same].Count + need.Count);
            }
            Needs = needs;
        }

        /// <summary>Null when that material or binding does not suit this recipe. Empty names mean the usual ones.</summary>
        internal static GearPlan Create(EntityFactory factory, TinkerRecipe recipe, string with = "", string bindWith = "")
        {
            if (factory == null || recipe == null || recipe.Needs.Count == 0) return null;
            if (string.IsNullOrEmpty(with) && string.IsNullOrEmpty(bindWith)) return new GearPlan(factory, recipe, null, null, null);
            GearSwap swap = null; WeaponBinding binding = null;
            if (!string.IsNullOrEmpty(with) && (swap = Swaps(factory, recipe).FirstOrDefault(s => s.Use == with)) == null) return null;
            if (string.IsNullOrEmpty(bindWith)) bindWith = null;
            else if (!TakesBinding(factory, recipe) || (binding = ReadBinding(factory, bindWith)) == null) return null;
            return new GearPlan(factory, recipe, swap, bindWith, binding);
        }

        /// <summary>The materials that could replace this recipe's main one.</summary>
        internal static IEnumerable<GearSwap> Swaps(EntityFactory factory, TinkerRecipe recipe)
        {
            string kind = Kind(factory, recipe);
            // A piece with a bonus of its own is a special make, such as a sealed acid apron, and keeps its material.
            if (kind == null || Text(Fields(factory, recipe.Blueprint, "Equippable"), "EquipBonuses").Length > 0) yield break;
            foreach (var swap in TinkerRecipeRegistry.Swaps)
                if (swap.For == recipe.Needs[0].Blueprint && (string.IsNullOrEmpty(swap.On) || swap.On == kind)
                    && (swap.Most == 0 || recipe.Needs[0].Count <= swap.Most) && factory.Blueprints.ContainsKey(swap.Use)) yield return swap;
        }

        internal static bool TakesBinding(EntityFactory factory, TinkerRecipe recipe)
            => Kind(factory, recipe) == Weapon && recipe.Needs.Skip(1).Any(need => need.Blueprint == Cord);

        // Keep the binding fixed. There is no stock or station test for looking at a pattern.
        internal IEnumerable<GearPlan> Materials()
        {
            yield return new GearPlan(factory, Recipe, null, Binding, binding);
            foreach (var swap in Swaps(factory, Recipe))
                yield return new GearPlan(factory, Recipe, swap, Binding, binding);
        }

        /// <summary>A finished binding that does something a length of cord would not.</summary>
        internal static bool IsBinding(EntityFactory factory, string blueprint) => ReadBinding(factory, blueprint) != null;

        static WeaponBinding ReadBinding(EntityFactory factory, string blueprint)
        {
            var fields = Fields(factory, blueprint, "WeaponComponent");
            if (fields == null || !WeaponForgingService.IsBindingSlot(Text(fields, "Slot"))) return null;
            var found = new WeaponBinding { Pen = Number(fields, "PenBonus"), Hit = Number(fields, "HitBonus"),
                OnHit = Text(fields, "OnHitEffectSpec"), Name = Text(fields, "NameFragment") };
            return found.Pen == 0 && found.Hit == 0 && found.OnHit.Length == 0 || found.Name.Length == 0 ? null : found;
        }

        static string Kind(EntityFactory factory, TinkerRecipe recipe)
        {
            if (!GearMaking.IsBuild(recipe) || recipe.NumberMade != 1) return null;
            return Fields(factory, recipe.Blueprint, "MeleeWeapon") != null ? Weapon
                : Fields(factory, recipe.Blueprint, "Armor") != null ? Armor : null;
        }

        // ── what the choice changes ─────────────────────────────────────

        static bool Edged(string attributes) => attributes?.IndexOf("Cutting", StringComparison.Ordinal) >= 0
            || attributes?.IndexOf("Piercing", StringComparison.Ordinal) >= 0;
        internal string Damage(string dice, string attributes)
            => Swap == null ? dice : Plus(dice, Edged(attributes) ? Swap.EdgeDamage : Swap.BluntDamage);
        internal int Pen(int pen, string attributes)
            => pen + (binding?.Pen ?? 0) + (Swap == null ? 0 : Edged(attributes) ? Swap.EdgePen : Swap.BluntPen);
        internal int Hit(int hit) => hit + (binding?.Hit ?? 0);
        internal string OnHit(string specs)
            => string.IsNullOrEmpty(binding?.OnHit) ? specs : string.IsNullOrWhiteSpace(specs) ? binding.OnHit : specs + ";" + binding.OnHit;
        internal int AV(int av) => av + (Swap?.AV ?? 0);
        internal int DV(int dv) => dv + (Swap?.DV ?? 0);
        internal string Bonuses(string bonuses) => string.IsNullOrEmpty(Swap?.Bonuses) ? bonuses : Swap.Bonuses;
        internal int Weight(int weight)
        {
            if (Swap == null || weight < 1) return weight;
            // Never heavier by more than the extra stuff that went into it.
            int extra = Recipe.Needs[0].Count * (Swap.Per * Number(Fields(factory, Swap.Use, "Physics"), "Weight")
                - Number(Fields(factory, Swap.For, "Physics"), "Weight"));
            return Math.Max(1, Math.Min((weight * Swap.WeightPercent + 50) / 100, weight + Math.Max(0, extra)));
        }

        /// <summary>A dearer material is worth its difference and no more, so no choice turns a profit.</summary>
        int Value(int value) => Math.Max(1, value + Cost(Needs) - Cost(Recipe.Needs));
        int Cost(IReadOnlyList<(string Blueprint, int Count)> needs)
            => needs.Sum(need => need.Count * Number(Fields(factory, need.Blueprint, "Commerce"), "Value"));

        internal string Title(string name)
        {
            if (Swap != null)
                name = Swap.Name + " " + (!string.IsNullOrEmpty(Swap.Replaces) && name.StartsWith(Swap.Replaces + " ", StringComparison.OrdinalIgnoreCase)
                    ? name.Substring(Swap.Replaces.Length + 1) : name);
            return binding == null ? name : binding.Name + " " + name;
        }
        internal string Label => Title(MaterialProcessActions.Label(factory, Recipe.Blueprint));

        /// <summary>The choice alone, for the list: "bone, serrated". Null for the usual materials.</summary>
        internal string Variant => Plain ? null : string.Join(", ", new[] { Swap?.Name, binding?.Name }.Where(word => word != null));

        /// <summary>What the material is like, then what it does for the kind of piece this is.</summary>
        internal string Note
        {
            get
            {
                string more = Swap == null ? null : Kind(factory, Recipe) != Weapon ? Swap.Worn
                    : Weight(Number(Fields(factory, Recipe.Blueprint, "Physics"), "Weight")) >= MaterialTraits.ShoveWeight ? Swap.Heavy : null;
                return string.IsNullOrEmpty(more) ? Swap?.Note : Swap.Note + " " + more;
            }
        }

        internal string EnhancementText()
        {
            if (Kind(factory, Recipe) != Weapon || string.IsNullOrEmpty(Swap?.Enhancement)) return null;
            EnhancementFactory.EnsureInitialized();
            var effect = EnhancementFactory.Create(Swap.Enhancement, Swap.EnhancementTier);
            return effect is EnhancementChoirIron choir
                ? "+" + choir.BonusDamage + " damage against fungal creatures"
                : effect?.GetEffectDescription();
        }

        /// <summary>Turn a newly made ordinary piece into this one. False leaves a piece that must be thrown away.</summary>
        internal bool Apply(Entity made)
        {
            if (Plain) return true;
            if (made.GetPart<RenderPart>() is not RenderPart render || made.GetPart<PhysicsPart>() is not PhysicsPart physics) return false;
            render.DisplayName = Title(render.DisplayName);
            if (made.GetPart<MeleeWeaponPart>() is MeleeWeaponPart weapon)
            {
                weapon.BaseDamage = Damage(weapon.BaseDamage, weapon.Attributes);
                weapon.PenBonus = Pen(weapon.PenBonus, weapon.Attributes);
                weapon.HitBonus = Hit(weapon.HitBonus);
                weapon.OnHitEffectsRaw = OnHit(weapon.OnHitEffectsRaw);
            }
            if (made.GetPart<ArmorPart>() is ArmorPart armor) { armor.AV = AV(armor.AV); armor.DV = DV(armor.DV); }
            if (made.GetPart<EquippablePart>() is EquippablePart worn) worn.EquipBonuses = Bonuses(worn.EquipBonuses);
            physics.Weight = Weight(physics.Weight);
            if (made.GetPart<CommercePart>() is CommercePart price) price.Value = Value(price.Value);
            made.Properties[MadeWith] = Swap?.Use ?? Binding;
            if (Swap == null) return true;

            if (made.GetPart<ExaminablePart>() is ExaminablePart look)
                look.Description = (string.IsNullOrEmpty(Swap.Replaces) ? look.Description
                    : look.Description?.Replace(" " + Swap.Replaces + " ", " " + Swap.Name + " ")) + " " + Note;
            if (made.GetPart<MaterialPart>() is not MaterialPart material) made.AddPart(material = new MaterialPart());
            material.Become(Swap.MaterialID, Swap.MaterialTags, Swap.Combustibility, Swap.Conductivity, Swap.Brittleness, Swap.Porosity);
            if (made.GetPart<CompositionPart>() is CompositionPart composition) composition.MaterialsRaw = Swap.Composition ?? "";
            // A metal brace does not mend bone or stone.
            if (!material.HasMaterialTag("Metal") && made.GetPart<RepairablePart>() is RepairablePart repair) made.RemovePart(repair);
            return string.IsNullOrEmpty(Swap.Enhancement) || !made.HasPart<MeleeWeaponPart>()
                || ItemEnhancing.Apply(made, Swap.Enhancement, Swap.EnhancementTier);
        }

        /// <summary>The swap a finished piece was made with, or null.</summary>
        internal static GearSwap SwapOf(Entity item)
        {
            if (item == null || !item.Properties.TryGetValue(MadeWith, out string use)) return null;
            foreach (var swap in TinkerRecipeRegistry.Swaps) if (swap.Use == use) return swap;
            return null;
        }

        // ── words ───────────────────────────────────────────────────────

        /// <summary>What else would do, in one or two sentences. Empty when nothing would.</summary>
        internal static string Alternatives(EntityFactory factory, TinkerRecipe recipe)
        {
            string text = "";
            var swaps = Swaps(factory, recipe).ToArray();
            if (swaps.Length > 0)
                text = " Instead of the " + MaterialProcessActions.Label(factory, recipe.Needs[0].Blueprint) + ": "
                    + string.Join(" or ", swaps.Select(s => recipe.Needs[0].Count * s.Per + " × " + MaterialProcessActions.Label(factory, s.Use)
                        + (recipe.Work == GearMaking.Forge && s.Work == GearMaking.Cutting ? " (cut with a knife, no forge)" : ""))) + ".";
            return TakesBinding(factory, recipe) ? text + " A finished weapon binding can replace the cord." : text;
        }

        internal static bool Uses(EntityFactory factory, TinkerRecipe recipe, string blueprint)
            => recipe.Needs.Any(need => need.Blueprint == blueprint) || Swaps(factory, recipe).Any(swap => swap.Use == blueprint)
                || TakesBinding(factory, recipe) && IsBinding(factory, blueprint);

        static string Plus(string dice, int more)
        {
            if (more == 0 || string.IsNullOrWhiteSpace(dice)) return dice;
            int at = dice.LastIndexOfAny(new[] { '+', '-' }), flat = 0;
            if (at > 0 && !int.TryParse(dice.Substring(at), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out flat)) return dice;
            flat += more;
            return (at > 0 ? dice.Substring(0, at) : dice) + (flat == 0 ? "" : flat.ToString("+0;-0", CultureInfo.InvariantCulture));
        }

        static Dictionary<string, string> Fields(EntityFactory factory, string blueprint, string part)
            => blueprint != null && factory.Blueprints.TryGetValue(blueprint, out var found) && found.Parts.TryGetValue(part, out var fields) ? fields : null;
        static string Text(Dictionary<string, string> fields, string key) => fields != null && fields.TryGetValue(key, out string text) ? text?.Trim() ?? "" : "";
        static int Number(Dictionary<string, string> fields, string key)
            => int.TryParse(Text(fields, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;
    }
}
