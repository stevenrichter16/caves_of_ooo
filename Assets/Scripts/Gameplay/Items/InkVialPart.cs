using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// BIOME-OVERHAUL A6 — a "use" consumable that refills the actor's
    /// Ink wallet (the weapon-rental currency). Before this existed the
    /// starting 50 Ink was a character's LIFETIME supply: the GiveInk
    /// conversation action was registered but called by zero content
    /// files, so the Quartermaster's rental economy went permanently
    /// inert once spent. Scribes stock these (they copy grimoires for a
    /// living); the vial also circulates in the general trade pool.
    /// Action/consume shape mirrors <see cref="TonicPart"/>.
    /// </summary>
    public class InkVialPart : Part, IInventoryActionReceiptOwner
    {
        private const string BottlePrefix = "BottleWritingInk|";
        private const string WritingVial = "WritingInkVial";
        public override string Name => "InkVial";

        /// <summary>Ink granted per use.</summary>
        public int InkAmount = 25;

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(BottlePrefix, StringComparison.Ordinal) == true;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                var actor = e.GetParameter<Entity>("Actor");
                if (actor == null || actor.GetPart<InventoryPart>()?.CanConsumeOne(ParentEntity) == true)
                    actions?.AddActionWithHint("Use", $"Add {InkAmount} to rental ink", "UseInkVial",
                        "Spend one vial to add ink to your rental balance.", 'u', 20);
                var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
                string quote = Quote(actor, zone);
                if (quote != null)
                    actions?.AddActionWithHint("BottleWritingInk", "Bottle 25 blots as writing ink", quote,
                        "Open one ink vial. Keep 25 blots in a reusable bottle for transfers and grimoires.",
                        '\0', 19, false, ActionTime.OneAction);
                return true;
            }

            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                var actor = e.GetParameter<Entity>("Actor");
                if (OwnsInventoryReceipt(command))
                {
                    if (!Bottle(actor, e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone,
                        e.GetParameter<InventoryTransaction>("InventoryTransaction"), command)) return true;
                    e.Handled = true;
                    return false;
                }
                if (command != "UseInkVial") return true;
                if (actor == null) return true;
                if (!InventoryPart.TryConsumeOne(actor, ParentEntity))
                    return true;

                RentalSystem.AddInk(actor, InkAmount);
                int total = RentalSystem.GetInk(actor);
                MessageLog.Add($"You decant the ink. (+{InkAmount} ink, {total} total)");

                if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("trade"))
                {
                    CavesOfOoo.Diagnostics.Diag.Record(
                        category: "trade", kind: "InkRefilled",
                        actor: actor,
                        payload: new { amount = InkAmount, total });
                }

                e.Handled = true;
                return false;
            }

            return true;
        }

        internal bool LegacyPayload(Entity vial) => ParentEntity == vial && vial?.BlueprintName == "InkVial"
            && InkAmount == MeasuredGrimoireInk.BatchVolume && vial.GetPart<InkVialPart>() == this
            && vial.Parts.Count(part => part is InkVialPart) == 1 && !vial.HasPart<LiquidVesselPart>()
            && !LocalPorterReservationPart.Blocks(vial);

        private string Quote(Entity actor, Zone zone)
        {
            var vial = ParentEntity;
            var pack = actor?.GetPart<InventoryPart>();
            return LegacyPayload(vial) && !string.IsNullOrEmpty(actor?.ID)
                && InkActionRules.CurrentActor(actor, zone, zone?.GetEntityCell(actor))
                && InkActionRules.Carried(actor, pack, vial) && pack.CanConsumeOne(vial) && StorageLabels.TryRead(vial, out _)
                && SeedPart.Factory?.Blueprints.ContainsKey(WritingVial) == true
                ? $"{BottlePrefix}{Uri.EscapeDataString(actor.ID)}|{Uri.EscapeDataString(vial.ID)}|{vial.GetPart<StackerPart>()?.StackCount ?? 1}"
                : null;
        }

        private bool Bottle(Entity actor, Zone zone, InventoryTransaction transaction, string command)
        {
            var legacy = ParentEntity;
            if (transaction == null || Quote(actor, zone) != command
                || !transaction.TryClaim(actor, actor, command) || !transaction.TryClaim(legacy, actor, command)) return false;

            var pack = actor.GetPart<InventoryPart>();
            var anchor = zone.GetEntityCell(actor);
            var factory = SeedPart.Factory;
            var stack = legacy.GetPart<StackerPart>();
            var physical = legacy.GetPart<PhysicsPart>();
            int quantity = stack?.StackCount ?? 1;
            string legacyId = legacy.ID;
            var label = StorageLabels.Read(legacy);
            bool PayloadCurrent() => LegacyPayload(legacy) && legacy.ID == legacyId && legacy.GetPart<StackerPart>() == stack
                && legacy.GetPart<PhysicsPart>() == physical && StorageLabels.TryRead(legacy, out var current) && current.Equals(label);
            bool ActorCurrent() => InkActionRules.CurrentActor(actor, zone, anchor) && actor.GetPart<InventoryPart>() == pack;

            if (!MaterialProcessService.ReserveInput(legacy, transaction)) return false;
            var output = factory.CreateEntity(WritingVial);
            var vessel = output?.GetPart<LiquidVesselPart>();
            string outputId = output?.ID;
            bool Full() => output.ID == outputId && output.BlueprintName == WritingVial
                && !output.HasPart<InkVialPart>() && !output.HasPart<StackerPart>()
                && output.GetPart<LiquidVesselPart>() == vessel && output.Parts.Count(part => part is LiquidVesselPart) == 1
                && vessel is { Capacity: MeasuredGrimoireInk.BatchVolume, Volume: MeasuredGrimoireInk.BatchVolume,
                    LiquidId: MeasuredGrimoireInk.LiquidId } && vessel.ParentEntity == output;
            if (!ActorCurrent() || SeedPart.Factory != factory || !PayloadCurrent() || !InkActionRules.Carried(actor, pack, legacy)
                || (stack?.StackCount ?? 1) != quantity || !PreparationActions.Fresh(output, WritingVial) || !Full()
                || output.HasPart<StorageLabelPart>()
                || pack.Objects.Any(item => item?.ID == outputId) || zone.GetReadOnlyEntities().Any(item => item?.ID == outputId)
                || !transaction.TryClaim(output, actor, command) || !MaterialProcessService.ReserveInput(output, transaction)) return false;
            if (label.Mode != StorageLabelMode.None)
                output.AddPart(new StorageLabelPart { Mode = (int)label.Mode, ColorIndex = label.ColorIndex, Text = label.Text });

            bool revoked = true;
            if (!MaterialProcessPayment.Spend(actor, legacy, actor, zone, transaction, PayloadCurrent, refundAllowed: () => revoked)) return false;
            var destination = output.GetPart<PhysicsPart>();
            transaction.Do(null, () =>
            {
                MaterialProcessService.Detach(output);
                revoked = output.SpatialZone == null && destination.InInventory == null && destination.Equipped == null
                    && !pack.Objects.Contains(output);
            });
            if (!pack.AddCraftedUnitWithinCapacity(output, out var received) || received != output) return false;
            transaction.BeforeCommit(() => ActorCurrent() && PayloadCurrent()
                && (quantity > 1 ? InkActionRules.Carried(actor, pack, legacy) && stack.StackCount == quantity - 1
                    : legacy.SpatialZone == null && physical.InInventory == null && physical.Equipped == null
                        && !pack.Objects.Any(item => item?.ID == legacyId))
                && Full() && InkActionRules.Carried(actor, pack, output)
                && StorageLabels.TryRead(output, out var currentLabel) && currentLabel.Equals(label));
            transaction.AfterCommit(() =>
            {
                MessageLog.Add("You bottle 25 blots of writing ink.");
                EntityVisualHooks.EmitTool(actor, zone, anchor, ToolGesture.BottleInk, MeasuredGrimoireInk.LiquidId);
            });
            return true;
        }
    }
}
