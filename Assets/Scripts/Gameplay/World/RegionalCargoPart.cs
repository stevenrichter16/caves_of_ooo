using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Observes native consignment pickup and exposes any handling
    /// terms that apply to this actual cargo at its source.</summary>
    public sealed class RegionalCargoPart : Part, IInventoryActionReceiptOwner
    {
        internal const string SplitCommand = "GantrySplitSand";
        private const string Label = "break the caravan seal for two loose measures";
        public int BankX = -1, BankY = -1;
        public override string Name => "RegionalCargo";
        public bool OwnsInventoryReceipt(string command) => command == SplitCommand;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "Taken")
            {
                if (e.GetParameter<Entity>("Item") == ParentEntity)
                    RegionalSituations.RegisterTakenCargo(ParentEntity,e.GetParameter<Entity>("Actor"));
                return true;
            }
            if (e.ID != "GetInventoryActions" && (e.ID != "InventoryAction" || e.GetStringParameter("Command") != SplitCommand))
                return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            var manager = WorldLocationContext.For(zone);
            var request = SplitRequest(actor, zone, manager);
            if (request == null) return true;

            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                var menuCell = e.GetParameter<Cell>("WorldMenuCell");
                if (menuCell != null && menuCell != zone.GetEntityCell(ParentEntity)) return true;
                var pack = actor.GetPart<InventoryPart>();
                if (pack.MaxWeight >= 0 && (long)pack.GetCarriedWeight() + GantrySandTerms.Job.ItemCount > pack.MaxWeight)
                    actions?.AddDisabled(SplitCommand, Label, "sand-pack-full", "Make room for two pounds of silver sand.");
                else actions?.AddActionWithHint(SplitCommand, Label, SplitCommand,
                    "Keep the two pounds of silver sand. Give up the twelve drams and fire clay. The merchant gets no sand.",
                    'b', 9, time: ActionTime.OneAction);
                return true;
            }
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (tx == null || !StageSplit(actor, zone, manager, request, tx)) return true;
            e.Handled = true;
            return false;
        }

        private RegionalRequestPart SplitRequest(Entity actor, Zone zone, OverworldZoneManager manager)
        {
            var sack = ParentEntity;
            var job = GantrySandTerms.Job;
            if (manager == null || zone?.ZoneID != job.SourceZoneId || !manager.CachedZones.TryGetValue(zone.ZoneID, out var live)
                || live != zone || sack?.GetPart<RegionalCargoPart>() != this || actor == null
                || actor.GetPart<InventoryPart>()?.ParentEntity != actor
                || !WorldResourceActions.Nearby(actor,sack,zone)
                || !WorldResourceActions.DisclosedGroundOccupant(sack,zone,zone.GetEntityCell(sack))
                || !GantrySandTerms.BacksSix(actor)) return null;
            var request = GantrySandTerms.AcceptedRequest(manager,actor);
            if (request == null || !RegionalSituations.IsOriginalCargo(manager,actor,sack,job,request.InstanceId)) return null;
            var at = zone.GetEntityCell(sack);
            bool atBank = BankX == -1 && BankY == -1 ? RegionalSituations.LegacySandBank(zone,actor,sack,at)
                : at.X == BankX && at.Y == BankY;
            return atBank ? request : null;
        }

        private bool StageSplit(Entity actor, Zone zone, OverworldZoneManager manager, RegionalRequestPart request, InventoryTransaction tx)
        {
            var sack = ParentEntity;
            var actorCell = zone.GetEntityCell(actor);
            var bank = zone.GetEntityCell(sack);
            var pack = actor.GetPart<InventoryPart>();
            var job = GantrySandTerms.Job;
            var trader = request.ParentEntity;
            string instance = request.InstanceId;
            if (!tx.TryClaim(sack,actor,SplitCommand) || !tx.TryClaim(trader,actor,SplitCommand)) return false;

            // Packing can merge into an existing stack. Register each transfer
            // before its first packing callback and watch the final merged owner.
            var transfers = new List<InventoryTransferSnapshot>(job.ItemCount);
            for (int i = 0; i < job.ItemCount; i++)
            {
                var sand = RegionalSituations.CreateItem(manager.Factory,job.ItemBlueprint);
                if (sand == null || !tx.TryClaim(sand,actor,SplitCommand)) return false;
                var transfer = InventoryTransferSnapshot.Capture(pack,sand);
                tx.Do(null,transfer.Restore);
                if (!transfer.Apply(() => pack.AddCraftedUnitWithinCapacity(sand,out _))
                    || !transfer.ClaimChanges(tx,actor,SplitCommand)) return false;
                transfers.Add(transfer);
            }
            foreach (var transfer in transfers) transfer.WatchChangedOwners(tx);
            tx.BeforeCommit(() => SplitRequest(actor,zone,manager) == request && request.InstanceId == instance
                && zone.GetEntityCell(actor) == actorCell && zone.GetEntityCell(sack) == bank
                && actor.GetPart<InventoryPart>() == pack && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight));

            // Leave the whole parcel where it is until the exchange can settle.
            // A failed preview, packing callback, or stale choice cannot spend it.
            tx.ApplyAtCommit(() =>
            {
                if (!zone.RemoveEntity(sack)) throw new InvalidOperationException("The sealed parcel left the bank.");
            }, () =>
            {
                if (sack.SpatialZone == null && sack.GetPart<PhysicsPart>()?.InInventory == null)
                    zone.AddEntity(sack,bank.X,bank.Y);
            });
            request.SettleFieldSplit(tx,actor,job,instance);
            return true;
        }
    }
}
