using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;

namespace CavesOfOoo.Rendering
{
    public partial class InventoryUI
    {
        // This is a preview of a particular carried piece. Never resolve it by
        // blueprint, rebuild the action list, or spend a replacement at commit.
        private sealed class ReclamationPreview
        {
            readonly Entity actor, item;
            readonly Zone zone;
            readonly EntityFactory factory;
            readonly InventoryAction action;
            readonly string command, id, blueprint;
            readonly int count, worth;
            readonly GearDismantling.Yield? recovered;
            readonly (string Head, string Haft, string Binding) assembly;
            readonly (string Liquid, int? Volume, int? Capacity, string Load) contents;
            readonly (string Material, int Mods, string Temper, int? Hits) improvements;
            readonly (IItemEnhancement Part, int Tier)[] enhancements;
            public readonly string Source, Result;
            public readonly bool Confirm;
            public string Details => "Lose " + Source + "\nRecover " + Result;

            public ReclamationPreview(InventoryUI ui, Entity item, InventoryAction action)
            {
                actor = ui.PlayerEntity;
                zone = ui.CurrentZone;
                factory = ForgePart.Factory;
                this.item = item;
                this.action = action;
                command = action.Command;
                id = item.ID;
                blueprint = item.BlueprintName;
                count = item.GetPart<StackerPart>()?.StackCount ?? 1;
                worth = TradeSystem.GetItemValue(item, 1);
                var skin = item.GetPart<WaterskinPart>();
                var flask = item.GetPart<LiquidVesselPart>();
                var trap = item.GetPart<SpringTrapKitPart>();
                var weapon = item.GetPart<WeaponAssemblyPart>();
                assembly = (weapon?.BladeBlueprint, weapon?.HaftBlueprint, weapon?.BindingBlueprint);
                contents = (flask?.LiquidId, skin?.Charges ?? flask?.Volume, skin?.Capacity ?? flask?.Capacity, trap?.Loaded);
                improvements = (item.GetProperty(GearPlan.MadeWith), item.GetIntProperty("ModificationCount"),
                    item.GetPart<WeaponTemperPart>()?.AppliedSpecsRaw, item.GetPart<DippedWeaponPart>()?.Hits);
                enhancements = item.Parts.OfType<IItemEnhancement>().Select(part => (part, part.Tier)).ToArray();

                var state = new List<string>();
                if (skin != null) state.Add(skin.Charges == 0 ? "empty" : skin.ToolMenuState() + " water");
                if (flask != null) state.Add(flask.ToolMenuState());
                if (!string.IsNullOrEmpty(trap?.Loaded)) state.Add(MaterialProcessActions.Label(factory, trap.Loaded));
                if (item.HasPart<ContainerPart>()) state.Add("empty");
                if (enhancements.Length > 0) state.Add("enhanced");
                if (improvements.Mods > 0) state.Add("upgraded");
                if (improvements.Temper != null) state.Add("tempered");
                if (CraftingMarkPart.IsMarked(item)) state.Add("set aside");
                string name = item.GetDisplayName(includeStackCount: false);
                Source = StorageLabels.WithMark(item, name + (state.Count == 0 ? "" : " (" + string.Join(", ", state) + ")"));
                if (count > 1) Source = "1 of " + count + " " + Source;
                Result = action.RecipeResult;
                if (action.Name == GearDismantling.Command && GearDismantling.TryYield(item, factory, out var recovery))
                {
                    recovered = recovery;
                    if (recovery.Count == 1) Result = "1 " + Result;
                }

                // Low-value plain gear (a common cudgel, for instance) stays
                // one step. Protect the last vessel or working cutter as well.
                bool reusable = skin != null || flask != null || item.HasPart<ContainerPart>()
                    || item.HasPart<CuttingToolPart>() || item.HasPart<FlintStrikerPart>();
                Confirm = worth >= 20 || weapon != null || contents.Volume > 0 || !string.IsNullOrEmpty(contents.Load)
                    || enhancements.Length > 0 || improvements.Mods > 0 || improvements.Material != null
                    || improvements.Temper != null || improvements.Hits > 0 || CraftingMarkPart.IsMarked(item)
                    || item.HasPart<StorageLabelPart>()
                    || reusable && count == 1 && !actor.GetPart<InventoryPart>().Objects.Any(other =>
                        other != item && other?.BlueprintName == blueprint && PreparationRecipeService.UsableStock(actor, other));
            }

            public bool Current(InventoryUI ui)
            {
                if (ui.PlayerEntity != actor || ui.CurrentZone != zone || ForgePart.Factory != factory
                    || !PreparationActions.Carried(actor, item) || !actor.GetPart<InventoryPart>().CanConsumeOne(item)
                    || item.ID != id || item.BlueprintName != blueprint || action.Command != command
                    || item.GetPart<ContainerPart>()?.Contents.Count > 0) return false;
                var now = new ReclamationPreview(ui, item, action);
                return count == now.count && worth == now.worth && Confirm == now.Confirm
                    && Source == now.Source && Result == now.Result && contents == now.contents
                    && assembly == now.assembly && improvements == now.improvements && enhancements.SequenceEqual(now.enhancements)
                    && (action.Name != GearDismantling.Command || recovered is { } expected && now.recovered is { } actual
                        && actual.Equals(expected) && GearDismantling.Describe(factory, actual) == action.RecipeResult);
            }
        }

        private const string ReclamationChanged = "That item changed. Review the recipe again.";

        private void ReviewReclamation(ReclamationPreview preview, Func<bool> stillSelected, Action commit)
        {
            bool Current()
            {
                if (stillSelected() && preview.Current(this)) return true;
                SetActionFailure(ReclamationChanged);
                Render();
                return false;
            }

            if (!Current()) return;
            if (!preview.Confirm) { commit(); return; }

            _ledgerCommandTitle = "TAKE APART THIS ITEM?";
            _ledgerCommands.Clear();
            _ledgerCommandIndex = 0;
            AddLedgerCommand("Keep " + preview.Source, CancelLedgerCommands, hint: preview.Details);
            AddLedgerCommand("Destroy " + preview.Source, () => { if (Current()) commit(); }, hint: preview.Details);
            _ledgerCommandsOpen = true;
            Render();
        }
    }
}
