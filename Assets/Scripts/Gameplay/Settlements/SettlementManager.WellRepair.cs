using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public partial class SettlementManager
    {
        internal const string HandRebuiltWellCondition = "RebuiltByHand.MainWell";
        private const string MainWell = SettlementSiteDefinitions.MainWellSiteId;
        private const string Manual = SettlementRepairDefinitions.WellMaintenanceManualBlueprint;
        private const string Sand = SettlementRepairDefinitions.SilverSandBlueprint;

        // Teaching is the latest work performed, while the contract or hand rebuild
        // records who controls the water. Older saves may retain only the repair method.
        internal RepairMethodId WellOwnership(RepairableSiteState site)
        {
            var sill = ExistingSettlement(SillCourtComposition.ZoneID);
            if (site == null || sill?.GetSite(MainWell) != site) return RepairMethodId.None;
            if (site.ResolvedByMethod == RepairMethodId.Contracted || sill.HasCondition(ContractCondition(MainWell)))
                return RepairMethodId.Contracted;
            if (site.ResolvedByMethod == RepairMethodId.ManualRepair || sill.HasCondition(HandRebuiltWellCondition))
                return RepairMethodId.ManualRepair;
            return RepairMethodId.None;
        }

        private static void RememberWellOwnership(SettlementState state, RepairableSiteState site)
        {
            if (state.SettlementId != SillCourtComposition.ZoneID || site?.SiteId != MainWell
                || site.SiteType != RepairableSiteType.Well || site.Stage < RepairStage.StableRepair) return;
            if (state.HasCondition(ContractCondition(MainWell)) || site.ResolvedByMethod == RepairMethodId.Contracted)
            {
                state.SetCondition(ContractCondition(MainWell), true);
                state.SetCondition(HandRebuiltWellCondition, false);
            }
            else if (site.ResolvedByMethod == RepairMethodId.ManualRepair)
                state.SetCondition(HandRebuiltWellCondition, true);
        }

        internal static Entity FindWellRepairItem(Entity actor, string blueprint)
            => actor?.GetPart<InventoryPart>()?.Objects.Find(item => WellRepairItemHeld(actor, item, blueprint));

        internal bool CanPurifyWell(string settlementId, Entity actor)
        {
            var site = ExistingSettlement(settlementId)?.GetSite(MainWell);
            return actor != null && KnowsPurifyWater(actor) && site?.SiteId == MainWell
                && site.SiteType == RepairableSiteType.Well && site.Stage == RepairStage.Fouled
                && WellOwnership(site) == RepairMethodId.None;
        }

        private void PublishWellPurification(SettlementState state, RepairableSiteState site)
        {
            SyncConditions(state);
            RaiseSiteChanged(state.SettlementId, site);
            MessageLog.AddAnnouncement("You purify the bitter water for now. The filtration ring still needs repair.");
        }

        internal bool QueueWellPurification(string settlementId, Entity actor, InventoryTransaction transaction, Func<bool> stillAtWell)
        {
            if (!CanPurifyWell(settlementId, actor)) return false;
            var state = ExistingSettlement(settlementId);
            var site = state.GetSite(MainWell);
            var previous = site.Clone();
            bool applied = false;
            transaction.ApplyAtCommit(() =>
            {
                if (Current != this || ExistingSettlement(settlementId) != state || state.GetSite(MainWell) != site
                    || !CanPurifyWell(settlementId, actor) || !stillAtWell())
                    throw new InvalidOperationException("The well can no longer be purified here.");
                PurifyWell(site);
                applied = true;
            }, () =>
            {
                if (!applied) return;
                site.Stage = previous.Stage;
                site.OutcomeTier = previous.OutcomeTier;
                site.ResolvedByMethod = previous.ResolvedByMethod;
                site.ResolvedAtTurn = previous.ResolvedAtTurn;
                site.RelapseAtTurn = previous.RelapseAtTurn;
            });
            transaction.AfterCommit(() => PublishWellPurification(state, site));
            return true;
        }

        private static bool WellRepairItemHeld(Entity actor, Entity item, string blueprint)
        {
            if ((blueprint != Manual && blueprint != Sand) || item?.BlueprintName != blueprint) return false;
            var pack = actor?.GetPart<InventoryPart>();
            if (pack == null || pack.ParentEntity != actor || !pack.CanConsumeOne(item)
                || LocalPorterReservationPart.Blocks(item) || CraftingMarkPart.IsMarked(item)
                || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(item)
                || item.HasPart<ContainerPart>() || item.HasPart<InventoryPart>()
                || item.GetPart<DestructiblePart>()?.Gone == true) return false;
            var physics = item.GetPart<PhysicsPart>();
            var stack = item.GetPart<StackerPart>();
            bool SameIdentity(Entity other) => other == item || !string.IsNullOrEmpty(item.ID) && other?.ID == item.ID;
            return physics?.ParentEntity == item && physics.Takeable && physics.InInventory == actor
                && physics.Equipped == null && item.SpatialZone == null
                && (stack == null || stack.ParentEntity == item && stack.StackCount <= stack.MaxStack)
                && pack.Objects.Count(SameIdentity) == 1 && !pack.EquippedItems.Values.Any(SameIdentity)
                && pack.FindEquippedBodyPart(item) == null
                && !pack.Objects.Any(owner => owner?.GetPart<ContainerPart>()?.Contents?.Any(SameIdentity) == true)
                && actor.SpatialZone?.GetReadOnlyEntities().Any(SameIdentity) != true;
        }

        private bool TryManualWellRepair(string settlementId, Entity player)
        {
            var transaction = new InventoryTransaction();
            try
            {
                var manual = FindWellRepairItem(player, Manual);
                var sand = FindWellRepairItem(player, Sand);
                if (!QueueManualWellRepair(settlementId, player, manual, sand, transaction)) return false;
                transaction.Commit();
                return true;
            }
            catch (InvalidOperationException) { return false; }
            finally { transaction.Rollback(); }
        }

        /// <summary>Queue one exact loose measure and the lasting repair together. The caller
        /// owns this transaction and may bind a physical well or a conversation to it.</summary>
        internal bool QueueManualWellRepair(string settlementId, Entity actor, Entity manual, Entity sand,
            InventoryTransaction transaction, Func<bool> liveContext = null)
        {
            var state = ExistingSettlement(settlementId);
            var site = state?.GetSite(MainWell);
            if (site?.SiteType != RepairableSiteType.Well || site.SiteId != MainWell
                || (site.Stage != RepairStage.Fouled && site.Stage != RepairStage.TemporarilyPurified)
                || transaction == null || transaction.IsCommitted || transaction.IsRolledBack || transaction.ActionCommitted
                || !WellRepairItemHeld(actor, manual, Manual) || !WellRepairItemHeld(actor, sand, Sand)) return false;

            bool sill = settlementId == SillCourtComposition.ZoneID;
            var pack = actor.GetPart<InventoryPart>();
            var zone = actor.SpatialZone;
            var previous = site.Clone();
            var manualId = manual.ID;
            var sandId = sand.ID;
            var sandStack = sand.GetPart<StackerPart>();
            int units = sandStack?.StackCount ?? 1;
            var manualPhysics = manual.GetPart<PhysicsPart>();
            var sandPhysics = sand.GetPart<PhysicsPart>();

            bool CurrentTerms() => Current == this && ExistingSettlement(settlementId) == state
                && state.GetSite(MainWell) == site && site.SiteId == MainWell && site.SiteType == previous.SiteType
                && site.Stage == previous.Stage && site.OutcomeTier == previous.OutcomeTier
                && site.ResolvedByMethod == previous.ResolvedByMethod && site.ResolvedAtTurn == previous.ResolvedAtTurn
                && site.RelapseAtTurn == previous.RelapseAtTurn && (!sill || WellOwnership(site) == RepairMethodId.None)
                && actor.SpatialZone == zone && actor.GetPart<InventoryPart>() == pack
                && manual.ID == manualId && sand.ID == sandId
                && manual.GetPart<PhysicsPart>() == manualPhysics && sand.GetPart<PhysicsPart>() == sandPhysics
                && sand.GetPart<StackerPart>() == sandStack && (sandStack?.StackCount ?? 1) == units
                && WellRepairItemHeld(actor, manual, Manual) && WellRepairItemHeld(actor, sand, Sand)
                && (liveContext == null || liveContext());

            if (!CurrentTerms() || !transaction.TryClaim(manual, actor, "ManualWellRepair")
                || !transaction.TryClaim(sand, actor, "ManualWellRepair")) return false;

            // Wait until settlement to withdraw the sand. Cancellation and a newer
            // inventory mutation therefore leave the player's actual items untouched.
            InventoryTransferSnapshot payment = null;
            bool wroteSite = false;
            transaction.ApplyAtCommit(() =>
            {
                if (!CurrentTerms()) throw new InvalidOperationException("The well or its repair materials have changed.");
                int turn = GetCurrentTurn();
                payment = InventoryTransferSnapshot.Capture(pack);
                if (!payment.Apply(() => pack.TryStageConsumeOne(sand, transaction)))
                    throw new InvalidOperationException("The silver sand is no longer available.");

                wroteSite = true;
                site.Stage = RepairStage.StableRepair;
                site.OutcomeTier = RepairOutcomeTier.Stable;
                site.ResolvedByMethod = RepairMethodId.ManualRepair;
                site.ResolvedAtTurn = turn;
                site.RelapseAtTurn = null;
                if (sill) state.SetCondition(HandRebuiltWellCondition, true);
            }, () =>
            {
                if (wroteSite)
                {
                    site.Stage = previous.Stage;
                    site.OutcomeTier = previous.OutcomeTier;
                    site.ResolvedByMethod = previous.ResolvedByMethod;
                    site.ResolvedAtTurn = previous.ResolvedAtTurn;
                    site.RelapseAtTurn = previous.RelapseAtTurn;
                    if (sill) state.SetCondition(HandRebuiltWellCondition, false);
                }
                payment?.Restore();
            });
            transaction.AfterCommit(() => RaiseSiteChanged(settlementId, site));
            transaction.AfterCommit(() =>
            {
                if (this == Current) Concerns.ConcernRegistry.AcknowledgeRepairs(actor, settlementId, MainWell);
            });
            transaction.AfterCommit(() => MessageLog.AddAnnouncement("You rebuild the well's filtration ring with silver sand and set the water running clear again."));
            return true;
        }
    }
}
