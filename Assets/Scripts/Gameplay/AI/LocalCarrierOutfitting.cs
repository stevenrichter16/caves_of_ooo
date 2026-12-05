using System;
using System.Linq;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Core.Inventory.Planning;

namespace CavesOfOoo.Core
{
    /// <summary>Fits one physical piece of armor at a worker's own duty post.</summary>
    internal static class LocalCarrierOutfitting
    {
        private const string Action = "OutfitLocalCarrier";
        private const string Prefix = Action + "|";
        private static readonly EquipPlanner Planner = new EquipPlanner();

        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static bool Handle(Entity worker, GameEvent e, Func<Zone, bool> atPost)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            bool Current() => atPost(zone) && actor?.HasTag("Player") == true && LocalGatheringClaims.Alive(actor)
                && PreparationActions.CurrentActor(actor, zone) && WorldResourceActions.Nearby(actor, worker, zone)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && RouteWorkMenu.Visible(zone.GetEntityCell(worker)) && worker.GetPart<RenderPart>()?.Visible != false
                && !FactionManager.IsHostile(actor, worker) && !FactionManager.IsHostile(worker, actor);

            if (e.ID == "GetInventoryActions")
            {
                if (Current() && e.GetParameter<InventoryActionList>("Actions") is { } rows)
                    Offer(actor, worker, rows);
                return true;
            }

            string command = e.GetStringParameter("Command");
            if (e.ID != "InventoryAction" || !IsCommand(command)) return true;
            if (Current() && e.GetParameter<InventoryTransaction>("InventoryTransaction") is { } tx
                && Fit(actor, worker, zone, command, tx, Current)) e.Handled = true;
            return !e.Handled;
        }

        internal static string Describe(Entity worker)
        {
            var pack = worker.GetPart<InventoryPart>();
            if (pack == null) return null;
            var armor = pack.EquippedItems.Values.Distinct().Where(item => item?.HasPart<ArmorPart>() == true)
                .Select(item => item.GetDisplayName()).ToArray();
            string worn = armor.Length > 0 ? string.Join(", ", armor) : "no armor";
            return $"Wearing {worn}. Remaining cargo space {SpaceLabel(pack, 0)}.";
        }

        private static void Offer(Entity actor, Entity worker, InventoryActionList rows)
        {
            var pack = actor.GetPart<InventoryPart>();
            var destination = worker.GetPart<InventoryPart>();
            if (pack == null || destination == null) return;
            foreach (var item in pack.Objects)
            {
                if (!WorldResourceActions.Carried(actor, item) || OpenSlot(worker, item) is not { } slot) continue;
                int weight = InventoryPart.GetItemWeight(item);
                if (!Fits(destination, weight))
                {
                    rows.AddDisabled(Action, $"give {item.GetDisplayName()} to wear", "carrier-gear-weight",
                        $"This armor weighs {weight} lb. Remaining cargo space {SpaceLabel(destination, 0)}.", priority: 24)
                        .InGroup("outfit worker");
                    continue;
                }
                var armor = item.GetPart<ArmorPart>();
                string pace = armor.SpeedPenalty != 0 && worker.GetStat("Speed") != null
                    ? $" Speed modifier {-(long)armor.SpeedPenalty:+#;-#;0}." : "";
                rows.AddActionWithHint(Action, $"give {item.GetDisplayName()} to wear", Key(actor, worker, item, slot),
                    $"Give this armor to {worker.GetDisplayName()} permanently. {armor.AV:+#;-#;0} armor, {armor.DV:+#;-#;0} dodge.{pace} Remaining cargo space {SpaceLabel(destination, weight)}.",
                    priority: 24, time: ActionTime.OneAction).InGroup("outfit worker");
            }
        }

        private static bool Fit(Entity actor, Entity worker, Zone zone, string command, InventoryTransaction tx, Func<bool> current)
        {
            var fields = command.Split('|');
            if (fields.Length != 5) return false;
            var item = WorldResourceActions.ExactCarried(actor, fields[3]);
            if (!WorldResourceActions.Carried(actor, item) || OpenSlot(worker, item) is not { } slot
                || command != Key(actor, worker, item, slot)) return false;
            var source = actor.GetPart<InventoryPart>();
            var destination = worker.GetPart<InventoryPart>();
            var body = worker.GetPart<Body>();
            var physics = item.GetPart<PhysicsPart>();
            if (destination?.ParentEntity != worker || !Fits(destination, InventoryPart.GetItemWeight(item))
                || destination.Objects.Concat(destination.EquippedItems.Values).Any(other => other?.ID == item.ID)
                || !tx.TryClaim(worker, actor, Action) || !tx.TryClaim(item, actor, Action)) return false;

            var sourceReceipt = InventoryTransferSnapshot.Capture(source, item);
            var destinationReceipt = InventoryTransferSnapshot.Capture(destination, item);
            // A forced drop or other independently settled custody cannot be unmade by a failed fitting.
            bool StillInTransfer() => item.SpatialZone == null && item.GetPart<PhysicsPart>() == physics
                && (physics.InInventory == null || physics.InInventory == actor || physics.InInventory == worker)
                && (physics.Equipped == null || physics.Equipped == worker);
            tx.Do(null, () => { if (StillInTransfer()) sourceReceipt.Restore(); });
            tx.Do(null, () => { if (StillInTransfer()) destinationReceipt.Restore(); });
            if (!sourceReceipt.Apply(() => destinationReceipt.Apply(() => source.RemoveObject(item) && destination.AddRetrievedObject(item))))
                return false;

            bool SameParticipants() => current() && actor.GetPart<InventoryPart>() == source
                && worker.GetPart<InventoryPart>() == destination && worker.GetPart<Body>() == body
                && item.GetPart<PhysicsPart>() == physics && item.SpatialZone == null && !source.Objects.Any(other => other?.ID == item.ID);
            bool Ready(Entity prepared) => prepared == item && SameParticipants() && WorldResourceActions.Carried(worker, item)
                && OpenSlot(worker, item) == slot && Fits(destination, 0);
            var context = new InventoryContext(worker, zone);
            if (!Ready(item) || !EquipCommand.ExecuteInternal(context, tx, item, slot, allowDisplacements: false,
                    emitPlanFailureMessage: false, emitSuccessMessage: false, validatePreparedChoice: Ready).Success) return false;
            tx.BeforeCommit(() => SameParticipants() && body.GetParts().Contains(slot) && slot._Equipped == item
                && physics.Equipped == worker && physics.InInventory == null && !destination.Objects.Contains(item)
                && destination.EquippedItems.Values.Contains(item) && Fits(destination, 0));
            tx.AfterCommit(() => MessageLog.Add($"{worker.GetDisplayName()} puts on {item.GetDisplayName()}."));
            return true;
        }

        private static BodyPart OpenSlot(Entity worker, Entity item)
        {
            if (item?.GetPart<ArmorPart>() is not { } armor || armor.ParentEntity != item || armor.AV <= 0 && armor.DV <= 0
                || SecondExplorationActions.Special(item) || item.HasPart<RentalPart>() || item.HasTag("NoDrop")
                || LocalPorterReservationPart.Blocks(item)) return null;
            var plan = Planner.Build(worker, item);
            return plan.IsValid && plan.Displacements.Count == 0 && plan.ClaimedParts.Count == 1
                && plan.Body.ParentEntity == worker ? plan.ClaimedParts[0] : null;
        }

        private static bool Fits(InventoryPart pack, int additional)
        {
            int limit = CarriedStorage.CombinedWeightLimit(pack);
            return limit < 0 || (long)pack.GetCarriedWeight() + additional <= limit;
        }

        private static string SpaceLabel(InventoryPart pack, int additional)
        {
            int limit = CarriedStorage.CombinedWeightLimit(pack);
            return limit < 0 ? "unlimited" : $"{Math.Max(0L, (long)limit - pack.GetCarriedWeight() - additional)} lb";
        }

        private static string Key(Entity actor, Entity worker, Entity item, BodyPart slot)
            => FormattableString.Invariant($"{Prefix}{PreparationActions.Escaped(actor)}|{PreparationActions.Escaped(worker)}|{PreparationActions.Escaped(item)}|{slot.ID}");
    }
}
