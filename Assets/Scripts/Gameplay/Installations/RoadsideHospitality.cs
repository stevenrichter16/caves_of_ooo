using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    internal static partial class RoadsideActions
    {
        internal static bool Standing(Entity fixture, Entity box, Zone zone, string kind) =>
            fixture != null && WorldResourceActions.Ground(fixture, zone)
            && HeldFixtureActions.IsPlayerHeld(fixture) && CommercialExchange.Beside(box, fixture)
            && fixture.GetPart<PackableFixturePart>() is { SetTick: >= 0 } kit && kit.Kind == kind
            && PackableFixtureRegistry.Get(kind)?.Blueprint == fixture.BlueprintName
            && fixture.GetPart<PhysicsPart>()?.Takeable == false && !fixture.HasEffect<FrozenEffect>()
            && fixture.GetPart<DestructiblePart>()?.Gone != true && !RepairablePart.BlocksFunction(fixture)
            && !LocalPorterReservationPart.Blocks(fixture);

        internal static Entity Nearby(Entity box, Zone zone, string kind, Func<Entity,bool> available) =>
            zone.GetReadOnlyEntitiesWithPart<PackableFixturePart>().FirstOrDefault(e =>
                Standing(e, box, zone, kind) && WorldResourceActions.DisclosedGroundOccupant(e, zone, zone.GetEntityCell(e))
                && available(e));
    }

    internal static partial class PorterMealCache
    {
        internal static bool PublicSupply(Entity item, Entity box) => StoredSupply(item, box)
            && !CommercialLotPart.Held(item) && Read(box)?.Item != item.ID
            && !MaterialProcessStock.ListedInGroundedContainer(box.SpatialZone, item, box)
            && !LooseStock.ListedInGroundedInventory(box.SpatialZone, item);

        internal static bool StageTreatment(Entity worker, RoadsideOfferPart grant, Func<bool> current, InventoryTransaction tx)
        {
            var box = grant.ParentEntity;
            var item = grant.Stock;
            if (!PublicSupply(item, box) || !SoddenPreparationRules.Dressing(item)
                || !tx.TryClaim(item, worker, grant.Service) || !MaterialProcessService.ReserveInput(item, tx)) return false;
            bool Same() => SoddenPreparationRules.Dressing(item);
            bool Spend() => MaterialProcessPayment.Spend(worker, item, box, worker.SpatialZone, tx, Same);
            bool Valid() => current() && Same() && GuestStock(item, tx) && Read(box)?.Item != item.ID;
            return SoddenDressingPart.Treat(worker, item, tx, Valid, Spend, out _);
        }
    }

    internal sealed class RoadWater : IRoadsideService
    {
        internal static readonly RoadWater Flask = new RoadWater(flask: true);
        readonly bool flask;
        internal RoadWater(bool flask = false) => this.flask = flask;
        public string Key => "Water";
        public string Label => "drink";
        public int Units => 1;
        public int Price => 1;

        internal static bool Clean(Entity item, Entity box) => item != null && box != null
            && WaterTransferActions.WaterLevel(item, out int amount, out _) && amount > 0
            && StoredWaterTransfer.SingleVessel(item) && !item.HasEffect<FrozenEffect>()
            && PorterMealCache.PublicSupply(item, box) && BarterDeal.Units(item) == 1;

        public bool Offer(Entity host, Entity box, Zone zone, out Entity stock, out Entity facility)
        {
            facility = null;
            stock = box.GetPart<ContainerPart>().Contents.FirstOrDefault(e =>
                e != null && e.HasPart<LiquidVesselPart>() == flask && Clean(e, box));
            return stock != null;
        }

        public bool Requested(Entity worker, RoadsideOfferPart offer) => worker.HasEffect<ParchedEffect>()
            && HydrationReliefReceipt.ValidContext(worker) && Clean(offer.Stock, offer.ParentEntity);

        public bool Stage(Entity worker, RoadsideOfferPart offer, Func<bool> current, InventoryTransaction tx)
        {
            var item = offer.Stock;
            if (item == null || !WaterTransferActions.WaterLevel(item, out int before, out int capacity)) return false;
            var same = RouteWorkMenu.Identity(item);
            if (!tx.TryClaim(item, worker, Key)
                || !HydrationReliefReceipt.TryApply(worker, 1, tx, out var relief) || relief.Relieved != 1) return false;

            // The offered vessel stays put. A later veto can reverse this
            // measure but must not replace different contents with water.
            bool Ready() => same() && offer.Stock == item && Clean(item, offer.ParentEntity)
                && WaterTransferActions.WaterLevel(item, out int amount, out int cap) && amount == before && cap == capacity;
            bool written = false;
            tx.ApplyAtCommit(() =>
            {
                if (!Ready()) throw new InvalidOperationException("The offered water changed.");
                WaterTransferActions.SetUnits(item, before - 1);
                written = true;
            }, () =>
            {
                if (written && same() && WaterTransferActions.WaterLevel(item, out int left, out int limit) && left < limit)
                    WaterTransferActions.SetUnits(item, left + 1);
            });
            return true;
        }
    }

    internal sealed class RoadDressing : IRoadsideService
    {
        public string Key => "Dressing";
        public string Label => "field dressing for bleeding or ordinary poison";
        public int Units => 1;
        public int Price => 2;
        public bool Offer(Entity host, Entity box, Zone zone, out Entity stock, out Entity facility)
        {
            stock = box.GetPart<ContainerPart>().Contents.FirstOrDefault(e =>
                PorterMealCache.PublicSupply(e, box) && SoddenPreparationRules.Dressing(e));
            facility = stock == null ? null : RoadsideActions.Nearby(box, zone, CampKinds.Bench, e => ForgeWorkReceipt.Ready(e, zone));
            return facility != null;
        }

        static bool Ready(Entity worker, RoadsideOfferPart grant) =>
            RoadsideActions.Standing(grant.Facility, grant.ParentEntity, worker.SpatialZone, CampKinds.Bench)
            && CommercialExchange.Beside(worker, grant.Facility) && ForgeWorkReceipt.Ready(grant.Facility, worker.SpatialZone);
        public bool Requested(Entity worker, RoadsideOfferPart grant) => Ready(worker, grant)
            && worker.GetPart<StatusEffectsPart>()?.GetAllEffects().Any(SoddenDressingPart.TreatsActiveEffect) == true;
        public bool Stage(Entity worker, RoadsideOfferPart grant, Func<bool> current, InventoryTransaction tx)
        {
            tx.BeforeCommit(() => Ready(worker, grant));
            return PorterMealCache.StageTreatment(worker, grant, () => current() && Ready(worker, grant), tx);
        }
    }

    // A roadside bed grants use of an accessible roll underfoot. A guest
    // never opens a private door or leaves the itinerary to get to it.
    internal sealed class RoadBed : IRoadsideService
    {
        public string Key => "Bed";
        public string Label => "bedroll until dawn";
        public int Units => 1;
        public int Price => 1;
        public bool Offer(Entity host, Entity box, Zone zone, out Entity stock, out Entity facility)
        {
            stock = null;
            facility = RoadsideActions.Nearby(box, zone, CampKinds.Bedroll, e =>
                e.GetPart<BedPart>() is { Occupied: false } bed && bed.Owner == host.ID);
            return facility != null;
        }

        static bool Here(Entity worker, Entity roll) => worker.SpatialZone is { } zone
            && zone.GetEntityCell(worker) is { } at && zone.GetEntityCell(roll) == at
            && !PlayerFurnitureUse.HasOtherCreature(worker, roll, zone)
            && !at.Objects.Any(e => e.GetPart<DoorPart>()?.IsClosed == true);

        public bool Requested(Entity worker, RoadsideOfferPart grant) =>
            WorldClock.TickOfDay(WorldClock.CurrentTick) >= WorldClock.BandLengthTicks * 3
            && !worker.HasEffect<SittingEffect>() && !DragSystem.IsDragging(worker)
            && RoadsideActions.Standing(grant.Facility, grant.ParentEntity, worker.SpatialZone, CampKinds.Bedroll)
            && grant.Facility.GetPart<BedPart>() is { Occupied: false } bed
            && bed.Owner == grant.Host.ID && Here(worker, grant.Facility);

        public bool Stage(Entity worker, RoadsideOfferPart grant, Func<bool> current, InventoryTransaction tx)
        {
            var visitor = worker.GetPart<RoadsideVisitorPart>();
            var roll = grant.Facility;
            int now = WorldClock.CurrentTick;
            long dawn = (long)now + WorldClock.DayLengthTicks - WorldClock.TickOfDay(now);
            if (dawn > int.MaxValue || !roll.GetPart<BedPart>().TryRestGuest(worker, tx)) return false;
            tx.BeforeCommit(() => Here(worker, roll) && RoadsideActions.Standing(roll, grant.ParentEntity,
                worker.SpatialZone, CampKinds.Bedroll) && roll.GetPart<BedPart>()?.Owner == grant.Host.ID);
            tx.ApplyAtCommit(() => { visitor.WakeTick = (int)dawn; visitor.Bed = roll; },
                () => { visitor.WakeTick = 0; visitor.Bed = null; });
            return true;
        }

        internal static bool Resting(RoadsideVisitorPart visitor)
        {
            var worker = visitor.ParentEntity;
            if (visitor.WakeTick <= 0) return false;
            var seat = worker.GetEffect<SittingEffect>();
            var roll = visitor.Bed;
            if (roll != null && seat?.Furniture == roll)
            {
                if (WorldClock.CurrentTick < visitor.WakeTick && Here(worker, roll)
                    && worker.GetPart<BrainPart>()?.Target == null && roll.GetPart<BedPart>()?.Occupied == true
                    && HeldFixtureActions.IsPlayerHeld(roll)) return true;
                worker.GetPart<StatusEffectsPart>()?.RemoveEffect(seat);
            }
            visitor.WakeTick = 0;
            visitor.Bed = null;
            return false;
        }
    }
}
