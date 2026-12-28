using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // Personal stores stay in the buyer's real pack. They grant no title
    // to a shipment and consume weight even on an otherwise empty return.
    internal sealed class RoadPickup : IRoadsideService
    {
        readonly bool returning;
        internal RoadPickup(bool returning = false) { this.returning = returning; }
        public string Key => returning ? "Return" : "Timber";
        public string Label => returning ? "guarded return load of one cord" : "two sound lengths of reclaimed timber";
        public int Units => returning ? 1 : 2;
        public int Price => Units;
        string Goods => returning ? "KnotflaxCord" : "SalvagedTimber";

        bool Grade(Entity item) => item?.BlueprintName == Goods && !item.HasTag("NoTrade")
            && item.GetPart<PhysicsPart>() is { Takeable: true, Weight: 1 }
            && item.GetPart<StackerPart>() is { } stack && stack.StackCount >= Units && stack.StackCount <= stack.MaxStack
            && PreparationRecipeService.SoundTimberReady(item) && !item.HasEffect<FrozenEffect>()
            && !item.HasPart<CommercialLotPart>() && !item.HasPart<CargoPermitPart>()
            && (stack.StackCount == Units || stack.CanSplit());

        bool Producer(Entity host, Entity box, Zone zone, Entity facility)
        {
            if (!returning)
                return RoadsideActions.Standing(facility, box, zone, CampKinds.Bench)
                    && ForgeWorkReceipt.Ready(facility, zone);
            var site = box.GetPart<FieldSitePart>();
            return site != null && site.SiteOwner == host && site.Defense == facility
                && site.GroundAnchor != null && zone.GetEntityCell(site.GroundAnchor) == zone.GetEntityCell(box)
                && site.InstallationID == box.GetPart<InstallationMarkerPart>()?.InstallationId
                && FieldSiteAssignments.HasFittedFrame(site, zone)
                && FieldSiteAssignments.PlayerAssignment(site)?.Ready(zone) == true;
        }

        public bool Offer(Entity host, Entity box, Zone zone, out Entity stock, out Entity facility)
        {
            facility = null;
            stock = box.GetPart<ContainerPart>().Contents.FirstOrDefault(item => Grade(item) && PorterMealCache.PublicSupply(item, box));
            if (stock == null) return false;
            facility = returning ? box.GetPart<FieldSitePart>()?.Defense
                : RoadsideActions.Nearby(box, zone, CampKinds.Bench, e => ForgeWorkReceipt.Ready(e, zone));
            return facility != null && WorldResourceActions.DisclosedGroundOccupant(facility, zone, zone.GetEntityCell(facility))
                && Producer(host, box, zone, facility);
        }

        bool OnDuty(Entity worker, RoadsideOfferPart grant)
        {
            var trip = worker.GetPart<JourneyPart>();
            var stops = worker.GetPart<FreightStopsPart>();
            if (trip == null || trip.Arrived || worker.HasPart<CargoRoutePart>()
                || !Producer(grant.Host, grant.ParentEntity, worker.SpatialZone, grant.Facility)) return false;
            if (stops != null && (stops.DutyID != trip.WorkID || WorldClock.CurrentTick >= stops.Deadline)) return false;
            if (!returning) return RoadTimber.Interested(worker, stops);
            return stops is { Stage: FreightStopStage.Returning or FreightStopStage.Empty }
                && trip.Cursor >= stops.Counter && grant.Facility.GetPart<FieldSiteDefensePart>()
                    .ReachesContact(worker.SpatialZone, worker.SpatialZone.GetEntityCell(worker), false) == true;
        }

        static bool Fits(InventoryPart pack, int added)
        {
            long weight = (long)pack.GetCarriedWeight() + added;
            int limit = pack.GetMaxCarryWeight();
            return weight >= 0 && weight <= int.MaxValue && (limit == -1 || weight <= limit)
                && (pack.MaxWeight == -1 || weight <= pack.MaxWeight);
        }

        public bool Requested(Entity worker, RoadsideOfferPart grant)
        {
            var item = grant.Stock;
            if (!OnDuty(worker, grant) || !Grade(item) || !PorterMealCache.PublicSupply(item, grant.ParentEntity)
                || worker.GetPart<InventoryPart>() is not { } pack || pack.Objects.Any(e => e?.BlueprintName == Goods)
                || !Fits(pack, Units)) return false;
            // Leave the contracted load's return room intact. A raised mat
            // that admits the courier now may not carry another pound.
            var trip = worker.GetPart<JourneyPart>();
            var world = WorldLocationContext.For(worker.SpatialZone);
            var route = trip.Steps;
            int spare = worker.GetPart<FreightStopsPart>() is { Stage: FreightStopStage.Outbound } stops
                ? Math.Max(0, stops.ReturnWeight) : 0;
            if (spare > int.MaxValue - Units || !Fits(pack, Units + spare)) return false;
            for (int i = trip.Cursor + 1; i < route.Count; i++)
            {
                var step = route[i];
                if (world == null || !world.CachedZones.TryGetValue(step.ZoneID, out var zone)) return false;
                var cell = zone.GetCell(step.X, step.Y);
                if (FirmMirePart.At(cell, false) != null && !FirmMirePart.Safe(cell, worker, Units + spare)) return false;
            }
            return true;
        }

        public bool Stage(Entity worker, RoadsideOfferPart grant, Func<bool> current, InventoryTransaction tx)
        {
            var box = grant.ParentEntity;
            var stock = grant.Stock;
            var container = box.GetPart<ContainerPart>();
            var pack = worker.GetPart<InventoryPart>();
            if (!tx.TryClaim(stock, worker, Key)) return false;
            int before = BarterDeal.Units(stock);
            var source = InventoryTransferSnapshot.Capture(container);
            tx.Do(null, source.Restore);
            Entity lot = stock;
            if (before > Units)
            {
                if (!source.Apply(() => (lot = stock.GetPart<StackerPart>().SplitStack(Units)) != null)) return false;
            }
            else if (!source.Apply(() => container.RemoveItem(stock))) return false;
            if (!tx.TryClaim(lot, worker, Key)) return false;
            var destination = InventoryTransferSnapshot.Capture(pack, lot);
            tx.Do(null, destination.Restore);
            if (!destination.Apply(() => pack.AddRetrievedObject(lot))) return false;
            destination.WatchChangedOwners(tx);
            if (!returning) RoadTimber.Remember(worker, lot, tx);
            tx.BeforeCommit(() => current() && OnDuty(worker, grant) && box.GetPart<ContainerPart>() == container
                && worker.GetPart<InventoryPart>() == pack && Fits(pack, 0)
                && (before == Units ? !container.Contents.Contains(stock) : grant.Stock == stock
                    && BarterDeal.Units(stock) == before - Units && PorterMealCache.PublicSupply(stock, box))
                && Grade(lot) && LooseStock.IsFree(lot) && BarterDeal.Units(lot) == Units
                && WorldResourceActions.Carried(worker, lot, false));
            return true;
        }
    }
}
