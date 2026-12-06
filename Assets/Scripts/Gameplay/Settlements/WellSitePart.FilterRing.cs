using System;
using System.Runtime.CompilerServices;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    public partial class WellSitePart : IDescribeQuickWorldState, IDescribeUseRows, IInventoryActionReceiptOwner
    {
        const string RingCommand = "RebuildSillFilter|";
        const string RingName = "Rebuild the filtration ring";
        const string PurifyCommand = "PurifySillWell|";
        const string PurifyName = "Purify the well";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 41;

        internal SettlementManager LocalWell(Zone zone)
        {
            var world = WorldLocationContext.For(zone);
            var owner = ParentEntity;
            if (world == null || world.ActiveZone != zone || world.SettlementManager != SettlementManager.Current
                || !SillCourtComposition.MatchesSite(world, zone.ZoneID) || SettlementId != zone.ZoneID
                || SiteId != SettlementSiteDefinitions.MainWellSiteId || owner?.BlueprintName != "Well"
                || owner.GetPart<WellSitePart>() != this || owner.GetProperty("SettlementId") != SettlementId
                || owner.GetProperty("SettlementSiteId") != SiteId || !WorldResourceActions.Ground(owner, zone)
                || !world.CachedZones.TryGetValue(zone.ZoneID, out var cached) || cached != zone) return null;
            // Old and new Sill share the village square. A moved marker or a
            // duplicate well elsewhere cannot authorize work on the settlement.
            var (x, y) = VillageBuilder.GetVillageSquareCenter();
            var cell = zone.GetEntityCell(owner);
            return cell?.X == x && cell.Y == y ? world.SettlementManager : null;
        }

        bool AtWell(Entity actor, Zone zone, SettlementManager manager)
        {
            return manager != null && actor?.HasTag("Player") == true && StoryletPart.LocalPlayer == actor
                && WorldResourceActions.Nearby(actor, ParentEntity, zone) && WorldAmbience.IsPresentPlayer(actor, zone)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true && zone.GetEntityCell(ParentEntity)?.IsVisible == true;
        }

        bool RingWorkAvailable(SettlementManager manager)
        {
            string work = ConcernRegistry.QuestIdFor("sill.well");
            return StoryletPart.Current?.IsQuestActive(work) == true && StoryletPart.Current.GetQuestState(work)?.CurrentStageIndex == 0
                && manager.TryGetExistingSite(SettlementId, SiteId, out var site)
                && (site.Stage == RepairStage.Fouled || site.Stage == RepairStage.TemporarilyPurified);
        }

        // A menu can outlive an object replacement or Continue. Persistent IDs
        // identify the saved items; these weak keys identify this live offer.
        sealed class LiveMark { internal readonly string Value = Guid.NewGuid().ToString("N"); }
        static readonly ConditionalWeakTable<Entity, LiveMark> Marks = new();
        static string Mark(Entity entity) => Marks.GetValue(entity, _ => new LiveMark()).Value;
        string Quote(Entity actor, Entity manual, Entity sand) =>
            RingCommand + Mark(ParentEntity) + "|" + Mark(actor) + "|" + Mark(manual) + "|" + Mark(sand);
        string RiteQuote(Entity actor, SettlementManager manager) =>
            PurifyCommand + Mark(ParentEntity) + "|" + Mark(actor) + "|" + manager.GetCurrentTurn();

        public void AddUseRows(Entity actor, Zone zone, InventoryActionList rows)
        {
            var manager = LocalWell(zone);
            if (rows == null || !AtWell(actor, zone, manager)) return;
            if (manager.CanPurifyWell(SettlementId, actor))
                rows.AddActionWithHint(PurifyName, PurifyName, RiteQuote(actor, manager),
                    "Speak the rite you learned to clear the water for a time. The ring will still need repair.", 'p', 24,
                    time: ActionTime.OneAction);
            if (!RingWorkAvailable(manager)) return;
            var manual = SettlementManager.FindWellRepairItem(actor, SettlementRepairDefinitions.WellMaintenanceManualBlueprint);
            var sand = SettlementManager.FindWellRepairItem(actor, SettlementRepairDefinitions.SilverSandBlueprint);
            if (manual == null || sand == null)
            {
                string missing = manual == null && sand == null ? "the well maintenance manual and one pouch of loose silver sand"
                    : manual == null ? "the well maintenance manual" : "one pouch of loose silver sand";
                rows.AddDisabled(RingName, RingName, "sill-filter-materials", "Bring " + missing + " here to rebuild the cracked filter.");
                return;
            }
            rows.AddActionWithHint(RingName, RingName, Quote(actor, manual, sand),
                "Follow the builders' manual and pack one measure of silver sand into the village filter. You keep the manual.", 'r', 25,
                time: ActionTime.OneAction);
        }

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<WellSitePart>() == this
            && command != null && (command.StartsWith(RingCommand, StringComparison.Ordinal) || command.StartsWith(PurifyCommand, StringComparison.Ordinal));

        bool HandleWellAction(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = PreparationActions.ZoneFor(e, actor);
            if (e.ID == "GetInventoryActions")
            {
                AddUseRows(actor, zone, e.GetParameter<InventoryActionList>("Actions"));
                return true;
            }
            var command = e.GetStringParameter("Command");
            if (!OwnsInventoryReceipt(command)) return true;
            var manager = LocalWell(zone);
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (tx == null || !AtWell(actor, zone, manager)) return true;
            bool StillAtWell() => LocalWell(zone) == manager && AtWell(actor, zone, manager);
            if (command.StartsWith(PurifyCommand, StringComparison.Ordinal))
            {
                if (RiteQuote(actor, manager) != command || !tx.TryClaim(ParentEntity, actor, PurifyName)
                    || !manager.QueueWellPurification(SettlementId, actor, tx,
                        () => StillAtWell() && RiteQuote(actor, manager) == command)) return true;
            }
            else
            {
                if (!RingWorkAvailable(manager)) return true;
                var manual = SettlementManager.FindWellRepairItem(actor, SettlementRepairDefinitions.WellMaintenanceManualBlueprint);
                var sand = SettlementManager.FindWellRepairItem(actor, SettlementRepairDefinitions.SilverSandBlueprint);
                if (manual == null || sand == null || Quote(actor, manual, sand) != command
                    || !tx.TryClaim(ParentEntity, actor, RingName)
                    || !manager.QueueManualWellRepair(SettlementId, actor, manual, sand, tx,
                        () => StillAtWell() && RingWorkAvailable(manager))) return true;
            }
            tx.AfterCommit(() => manager.RefreshActiveZonePresentation(zone));
            tx.AfterCommit(SettlementRuntime.MarkZoneDirty);
            e.Handled = true;
            return false;
        }

        public string DescribeState(DescribeContext context)
        {
            if (context?.Owner != ParentEntity || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, context?.Zone, context?.Cell)) return null;
            var manager = LocalWell(context.Zone);
            if (manager == null || !manager.TryGetExistingSite(SettlementId, SiteId, out var site)) return null;
            if (site.Stage == RepairStage.Fouled)
                return "The filtration ring is cracked. An oily sheen clings to the bucket.";
            if (site.Stage == RepairStage.TemporarilyPurified)
                return "The bucket brings up clear water. The filtration ring is still cracked.";
            bool taught = site.Stage == RepairStage.ImprovedWithCaretaker;
            var ownership = manager.WellOwnership(site);
            if (ownership == RepairMethodId.Contracted)
                return taught ? "The keeper tends the repaired ring. The Concord still holds the maintenance contract."
                    : "The ring bears the Concord mason's mark. Its upkeep is under contract.";
            if (ownership == RepairMethodId.ManualRepair)
                return taught ? "The keeper tends the repaired ring. The village keeps its well."
                    : "The hand-packed filtration ring is clear. Its upkeep is in village hands.";
            return null;
        }
    }
}
