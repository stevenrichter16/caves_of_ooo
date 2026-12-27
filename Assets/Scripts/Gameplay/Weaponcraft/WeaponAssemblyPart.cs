using System;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Records which components a forged weapon was assembled from, so the
    /// weapon can be RE-FORGED later — swap one component, keep the others,
    /// recompute stats. This is the RPG-identity heart of §7.1 Layer 1: a
    /// favorite weapon evolves with the character instead of being replaced.
    ///
    /// Stores blueprint NAMES (components are stateless items), so the save
    /// layer round-trips this via plain public string fields and a reforge
    /// can re-create the displaced component from its blueprint.
    /// </summary>
    public class WeaponAssemblyPart : Part, IInventoryActionReceiptOwner, IDescribeUse, IDescribeUseRows
    {
        public override string Name => "WeaponAssembly";

        public string BladeBlueprint = "";
        public string HaftBlueprint = "";
        public string BindingBlueprint = "";

        // Resolve field work from the fitted head, including after a refit or a load.
        // A weapon family alone (for instance, a battleaxe) grants no tool capability.
        internal static bool HasToolHead(Entity weapon, string head, EntityFactory factory)
        {
            bool Slot(string blueprint, string slot) => !string.IsNullOrEmpty(blueprint)
                && factory.Blueprints.TryGetValue(blueprint, out var entry)
                && entry.Parts.TryGetValue("WeaponComponent", out var component)
                && component.TryGetValue("Slot", out var declared)
                && string.Equals(declared, slot, StringComparison.OrdinalIgnoreCase);
            return factory != null && weapon?.BlueprintName == WeaponForgingService.ForgedWeaponBlueprintName
                && weapon.GetPart<WeaponAssemblyPart>() is WeaponAssemblyPart parts
                && parts.ParentEntity == weapon && parts.BladeBlueprint == head
                && weapon.Parts.Count(p => p is WeaponAssemblyPart) == 1
                && Slot(head, "Blade") && Slot(parts.HaftBlueprint, "Haft") && Slot(parts.BindingBlueprint, "Binding");
        }

        internal bool IsWoodAxe => HasToolHead(ParentEntity, "CinderhookAxeHeadComponent", HarvestablePart.Factory)
            && ParentEntity.GetPart<MeleeWeaponPart>()?.ParentEntity == ParentEntity
            && ParentEntity.Parts.Count(p => p is MeleeWeaponPart) == 1;

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<WeaponAssemblyPart>() == this
            && (FieldBindingActions.IsCommand(command) || CuttingToolPart.WoodCommand(command) && IsWoodAxe);

        public override bool HandleEvent(GameEvent e)
        {
            if (ParentEntity?.GetPart<WeaponAssemblyPart>() != this) return true;
            if ((e.ID is "GetInventoryActions" or "InventoryAction") && IsWoodAxe
                && !CuttingToolPart.HandleWood(this, e)) return false;
            return FieldBindingActions.Handle(ParentEntity, e);
        }

        public int Order=>40;
        public void AddUseRows(Entity actor,Zone zone,InventoryActionList rows)=>FieldBindingActions.AddUseRows(ParentEntity,actor,zone,rows);
        public void DescribeUse(DescribeContext context,UseGuide guide)
        {
            if (IsWoodAxe)
                guide.How.Add("Carry or wield the sound axe. Press C toward a tree for timber or a hedge to cut it back.");
            guide.How.Add("In your pack, replace an assembled weapon's binding with a carried binding and a sound cutter.");
            guide.Limits.Add("Rebinding takes one action and destroys the old binding. Carry one untempered weapon, unequipped. Head and haft stay. A forge refit returns its displaced component and can replace other slots.");
        }

        public override void OnAfterLoad(SaveReader reader)
        {
            SteelBladeFamilyCompatibility.RestoreAssembly(this);
        }

        /// <summary>
        /// The weapon is made of whatever its head is made of: steel carries a charge, a stone or peat
        /// mallet does not. Asked of the head's blueprint, so a swapped head answers at once and a
        /// weapon forged in an older save answers too.
        /// </summary>
        internal bool HeadConducts => !string.IsNullOrEmpty(BladeBlueprint) && HarvestablePart.Factory != null
            && HarvestablePart.Factory.Blueprints.TryGetValue(BladeBlueprint, out var head)
            && head.Parts.TryGetValue("Material", out var material) && material.TryGetValue("MaterialTagsRaw", out string tags)
            && ("," + tags.Replace(" ", "") + ",") is var all && (all.Contains(",Metal,") || all.Contains(",Conductor,"));

        public string GetBlueprintForSlot(string slot)
        {
            if (WeaponForgingService.IsBladeSlot(slot)) return BladeBlueprint;
            if (WeaponForgingService.IsHaftSlot(slot)) return HaftBlueprint;
            if (WeaponForgingService.IsBindingSlot(slot)) return BindingBlueprint;
            return "";
        }

        public void SetBlueprintForSlot(string slot, string blueprintName)
        {
            if (WeaponForgingService.IsBladeSlot(slot)) BladeBlueprint = blueprintName;
            else if (WeaponForgingService.IsHaftSlot(slot)) HaftBlueprint = blueprintName;
            else if (WeaponForgingService.IsBindingSlot(slot)) BindingBlueprint = blueprintName;
        }
    }
}
