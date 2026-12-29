using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;
namespace CavesOfOoo.Core
{
    public sealed class MineralPreparationPart : Part, IDescribeUse, IDescribeUseRows, IInventoryActionReceiptOwner
    {
        public override string Name => "MineralPreparation";

        public bool OwnsInventoryReceipt(string command)
            => ParentEntity?.BlueprintName == SaltCuring.Salt && ParentEntity.GetPart<MineralPreparationPart>() == this
                && SaltCuring.IsSaltCommand(command);

        public override void OnAfterLoad(SaveReader reader)
        {
            // Older pale-salt predates the regional salt trade. Keep the existing
            // physical stack and restore its ability to join salt and serve as tender.
            if (ParentEntity?.BlueprintName == "PaleSalt" && !ParentEntity.HasTag(RegionalValue.SaltTag))
                ParentEntity.Tags.Add(RegionalValue.SaltTag, "");
        }

        public int Order => 0;

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            var modification = Modification(ParentEntity?.BlueprintName);
            if (modification == null) return;

            if (ParentEntity.BlueprintName == SaltCuring.Salt)
                guide.How.Add("Use 1 pale-salt from your pack to cure 2 fresh perch without a fire. Lake and cutlass perch both work.");
            guide.How.Add("At a usable forge, open this mineral's inventory actions and choose an item to infuse.");
            guide.Needs.Add("for infusion, a compatible unequipped item with a free enhancement slot");
            guide.Limits.Add("Infusion spends one unit of the mineral and fills one enhancement slot.");
            var effect = modification.DescribeEnhancement();
            if (!string.IsNullOrWhiteSpace(effect)) guide.Limits.Add(effect + ".");

            if (context.Viewer == null) return;
            if (!PreparationActions.Carried(context.Viewer, ParentEntity))
                guide.WhyNot = UseGuides.PickUpFirst;
            else if (!ForgePart.IsNearForge(context.Viewer, context.Zone))
                guide.WhyNot = "stand within reach of a usable forge";
            else
                guide.WhyNot = "carry a compatible unequipped item with a free enhancement slot";
        }

        public void AddUseRows(Entity actor, Zone zone, InventoryActionList rows)
        {
            SaltCuring.AddFromSalt(actor, ParentEntity, MaterialReactionResolver.Factory, rows);
            if (ForgePart.IsNearForge(actor, zone))
                AddInfusionRows(actor, ParentEntity, Modification(ParentEntity?.BlueprintName), true, rows);
        }

        public override bool HandleEvent(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor"); var mineral = ParentEntity; var zone = PreparationActions.ZoneFor(e, actor);
            var modification = Modification(mineral.BlueprintName); string enhancement = "Enhancement" + mineral.BlueprintName;
            if (e.ID == "GetInventoryActions")
            {
                var rows = e.GetParameter<InventoryActionList>("Actions");
                SaltCuring.AddFromSalt(actor, mineral, MaterialReactionResolver.Factory, rows);
                AddInfusionRows(actor, mineral, modification, ForgePart.IsNearForge(actor, zone), rows);
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(command))
            {
                if (!SaltCuring.TryCure(actor, mineral, zone, MaterialReactionResolver.Factory, command,
                    e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true;
                return false;
            }
            if (e.ID != "InventoryAction" || command == null || !command.StartsWith("InfuseMineral|", StringComparison.Ordinal)) return true;
            if (e.GetParameter<bool>("PreparationAttempted")) return true; e.SetParameter("PreparationAttempted", true);
            var item = WorldResourceActions.ExactCarried(actor, command.Substring(14)); var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (mineral.GetPart<MineralPreparationPart>() != this || modification == null || !Compatible(actor, item, modification, enhancement)
                || !ForgePart.IsNearForge(actor, zone) || !PreparationActions.Begin(actor, mineral, zone, tx, command) || !tx.TryClaim(item, actor, command))
            { PreparationActions.Reject(actor, mineral, command, "mineral_target_or_forge"); return true; }
            var pack = actor.GetPart<InventoryPart>(); var receipt = InventoryTransferSnapshot.Capture(pack);
            string display = item.GetPart<RenderPart>()?.DisplayName; int modifications = item.GetIntProperty("ModificationCount");
            bool hadCount = item.IntProperties.ContainsKey("ModificationCount"); var original = new HashSet<Part>(item.Parts); var introduced = new List<IItemEnhancement>(); bool restored = false;
            Action restore = () =>
            {
                if (restored) return; restored = true;
                foreach (var added in introduced)
                    if (item.Parts.Contains(added)) { added.Remove(item); item.RemovePart(added); }
                if (item.GetPart<RenderPart>() is RenderPart render) render.DisplayName = display;
                if (hadCount) item.SetIntProperty("ModificationCount", modifications); else item.IntProperties.Remove("ModificationCount");
                receipt.Restore();
            };
            tx.Do(null, restore);
            // The target is carried; never inherit a legacy tinker caller's equipped owner.
            bool applied;
            try { applied = modification.ApplyToUnequipped(item); }
            finally
            {
                // Freeze this call's actual additions before the outer command publishes callbacks.
                foreach (var part in item.Parts) if (part is IItemEnhancement added && !original.Contains(added)) introduced.Add(added);
            }
            if (!applied || !PreparationActions.Carried(actor, item) || !receipt.Apply(() => pack.TryConsumeOne(mineral))
                || !receipt.ClaimChanges(tx, actor, command)) { restore(); PreparationActions.Reject(actor, mineral, command, "infusion_or_transfer"); return true; }
            PreparationActions.Complete(tx, actor, item, command, "You work one " + InventoryPart.GetUnitDisplayName(mineral) + " into " + InventoryPart.GetUnitDisplayName(item) + ".");
            e.Handled = true; return false;
        }

        static void AddInfusionRows(Entity actor, Entity mineral, MineralInfusionTinkerModification modification, bool atForge,
            InventoryActionList rows)
        {
            if (rows == null || modification == null || !PreparationActions.Carried(actor, mineral)) return;

            string enhancement = "Enhancement" + mineral.BlueprintName;
            var preview = modification.EnhancementPreview();
            var light = preview as EnhancementGlowQuartz;
            string generalEffect = preview?.GetEffectDescription();
            string[] damageHighlights = preview is EnhancementTagBonusBase damage
                ? new[] { "+" + damage.BonusDamage + " damage vs " + damage.TargetMaterialTag }
                : null;
            foreach (var target in actor.GetPart<InventoryPart>().Objects)
            {
                if (!Compatible(actor, target, modification, enhancement)) continue;
                string name = "InfuseMineral" + target.ID;
                string label = "infuse " + InventoryPart.GetUnitDisplayName(target) + " at forge (1 "
                    + InventoryPart.GetUnitDisplayName(mineral) + "; one enhancement slot)";
                var row = atForge
                    ? rows.AddAction(name, label, "InfuseMineral|" + PreparationActions.Escaped(target), '\0', 17)
                    : rows.AddDisabled(name, label, "forge-required", "Stand beside a working forge.", '\0', 17);
                string effect = light?.DescribeLight(target) ?? generalEffect;
                string[] highlights = light == null ? damageHighlights
                    : new[] { $"+{light.RadiusBonus} light radius ({light.LightCondition(target)})" };
                if (light != null && atForge) row.Hint = effect;
                row.AsRecipe(PackRecipeCategory.EquipmentWork, InventoryPart.GetUnitDisplayName(target), "",
                    effects: effect, highlights: highlights, purpose: "Enhance this item with a mineral at a forge.",
                    recipeId: "infuse:" + mineral.BlueprintName).WithRecipePartner(target);
            }
        }

        internal static bool FitsRecipe(Entity item, string mineral) =>
            Modification(mineral) is { } modification && Fits(item, modification, "Enhancement" + mineral);

        static bool Compatible(Entity actor, Entity item, MineralInfusionTinkerModification modification, string enhancement) =>
            PreparationActions.Carried(actor, item) && Fits(item, modification, enhancement);

        static bool Fits(Entity item, MineralInfusionTinkerModification modification, string enhancement) =>
            (item.GetPart<StackerPart>()?.StackCount ?? 1) == 1
            && item.GetPart(enhancement) == null && modification.CanApply(item, out _);
        static MineralInfusionTinkerModification Modification(string name) => name switch
        { "PaleSalt" => new PaleSaltTinkerModification(), "ChoirIron" => new ChoirIronTinkerModification(), "GlowQuartz" => new GlowQuartzTinkerModification(), _ => null };
    }
}
