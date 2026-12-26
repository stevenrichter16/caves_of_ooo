using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A tended source anchored to a physical installation. One ripe
    /// crop at most. Only cutting it starts another growing interval.</summary>
    public sealed class LocalYieldPart : Part, IDescribeState
    {
        public Entity Keeper;
        public string Goods, Site, Label, KeeperID;
        public int X, Y, Yield, Period, RipeAt, Gathered;
        public bool Closed, StoreOnSite;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 48;
        public string DescribeState(DescribeContext context) => context.Owner != ParentEntity ? null :
            Label + (Closed ? " is closed." : WorldClock.CurrentTick < RipeAt ? " is recovering."
                : ParentEntity.GetPart<GatheringSitePart>()?.Condition() ?? " is ready for gathering.");

        internal int Room(int limit)
        {
            var pack = (StoreOnSite ? ParentEntity : Keeper)?.GetPart<InventoryPart>();
            if (pack == null || limit <= 0 || string.IsNullOrEmpty(Goods)) return 0;
            int held = pack.Objects.Where(i => i.BlueprintName == Goods).Sum(BarterDeal.Units);
            int amount = Math.Min(Yield, limit - held);
            if (ParentEntity.GetPart<GatheringSitePart>() is { } site) amount = Math.Min(amount, site.Available());
            if (amount <= 0) return 0;
            // Avoid booking an impossible trip, or stranding a worker whose
            // load changed en route. Actual mass is checked again at commit.
            var factory = WorldLocationContext.For(ParentEntity.SpatialZone)?.Factory;
            if (factory == null) return 0;
            int weight = SiftableStockPart.Weight(factory, Goods);
            long total = pack.GetCarriedWeight() + (long)Math.Max(0, weight) * amount;
            int carry = pack.GetMaxCarryWeight();
            return (pack.MaxWeight < 0 || total <= pack.MaxWeight) && (carry < 0 || total <= carry) ? amount : 0;
        }

        internal bool TryGather(Entity actor, int limit, int now, InventoryTransaction tx, JourneyPart visit = null)
        {
            var source = ParentEntity;
            var zone = source?.SpatialZone;
            var factory = WorldLocationContext.For(zone)?.Factory;
            var holder = StoreOnSite ? source : actor;
            var pack = holder?.GetPart<InventoryPart>();
            var site = source?.GetPart<GatheringSitePart>();
            bool OnDuty() => visit == null ? site == null && LocalLabor.Ready(actor, source, now)
                : visit.ParentEntity == actor && visit.Enrolled && visit.PendingVisit >= 0
                && visit.OwnerID == source.ID && TurnManager.Active?.CurrentActor == actor
                && WorkerCalendarPart.MayWork(actor, visit.WorkID, visit.OwnerID, true)
                && (site == null || site.CanReach(actor));
            string goods = Goods;
            int due = RipeAt, picked = Gathered, capacity = Yield, period = Period;
            bool Ready() => ParentEntity == source && source.Parts.Contains(this) && !Closed
                && Keeper == actor && actor.ID == KeeperID && Goods == goods && RipeAt == due
                && Gathered == picked && Yield == capacity && Period == period
                && now == WorldClock.CurrentTick && zone.ZoneID == Site
                && zone.GetEntityCell(source) is { Level: WalkLevel.Ground } at && at.X == X && at.Y == Y
                && LocalGatheringClaims.Ground(source, zone) && CommercialExchange.Beside(actor, source)
                && LocalLabor.Sound(source) && source.GetPart<GatheringSitePart>() == site
                && (StoreOnSite ? source : actor) == holder && holder.GetPart<InventoryPart>() == pack && OnDuty();
            bool Safe()
            {
                var here = zone.GetEntityCell(actor);
                var ground = new TravelGround(WorldLocationContext.For(zone), Site, actor, null);
                var view = ground.Read(new TravelPoint(Site, here.X, here.Y), false);
                return view.Passable && view.Risk != WalkRisk.Immediate;
            }
            int Held() => pack.Objects.Where(i => i.BlueprintName == goods).Sum(i => BarterDeal.Units(i));
            if (actor == null || factory == null || pack == null || tx == null || now < due || due < 0 || period <= 0
                || now > int.MaxValue - period || capacity < 1 || capacity > HarvestablePart.MaximumYieldCount
                || picked < 0 || picked > int.MaxValue - capacity || string.IsNullOrEmpty(goods)
                || !factory.Blueprints.ContainsKey(goods) || !Ready()) return false;
            int before = Held();
            int amount = Room(limit);
            if (limit < 1 || amount < 1 || !Safe() || visit == null && !tx.TryClaimAction(actor)
                || !tx.TryClaim(actor, actor, "Gather") || !tx.TryClaim(source, actor, "Gather")) return false;
            var units = new Entity[amount];
            for (int i = 0; i < amount; i++)
            {
                var item = units[i] = factory.CreateEntity(goods);
                if (item?.BlueprintName != goods || item.SpatialZone != null || BarterDeal.Units(item) != 1
                    || item.GetPart<PhysicsPart>() is not { Takeable: true, Solid: false, InInventory: null, Equipped: null }
                    || !tx.TryClaim(item, actor, "Gather")) return false;
            }
            if (site != null && !site.StageHarvest(actor, units, tx)) return false;
            var snapshot = InventoryTransferSnapshot.Capture(pack, units);
            tx.Do(null, snapshot.Restore);
            if (!snapshot.Apply(() => units.All(pack.AddRetrievedObject))) return false;
            snapshot.WatchChangedOwners(tx);
            bool Complete() => Ready() && Safe() && Held() == before + amount && LocalLabor.Fits(pack)
                && units.All(i => LocalGatheringClaims.Carried(i, holder, pack) && BarterDeal.Units(i) == 1);
            tx.BeforeCommit(Complete);
            tx.ApplyAtCommit(() => { RipeAt = now + period; Gathered += amount; },
                () => { RipeAt = due; Gathered = picked; });
            return Complete();
        }
    }

    internal static class LocalLabor
    {
        internal static bool Sound(Entity fixture) => fixture != null
            && fixture.GetPart<DestructiblePart>()?.Gone != true && fixture.GetStatValue("Hitpoints", 1) > 0
            && !fixture.HasEffect<BrokenEffect>() && !fixture.HasEffect<BurningEffect>()
            && fixture.GetPart<ThermalPart>()?.IsAflame != true;

        internal static bool AtStation(Entity worker, Entity station) =>
            Sound(station) && worker?.SpatialZone is { } zone && station.SpatialZone == zone
            && zone.GetEntityCell(worker) is { } cell && zone.GetEntityCell(station) == cell;

        internal static bool Ready(Entity actor, Entity site, int now) =>
            actor != null && site != null && !actor.HasTag("Player") && LocalGatheringClaims.Alive(actor)
            && actor.GetPart<BrainPart>() is { Target: null } && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
            && now >= 0 && now < int.MaxValue && now == WorldClock.CurrentTick
            && WorkerCalendarPart.Available(actor, "local-" + site.ID, site.ID, now, now + 1);

        internal static bool CanTrade(Entity worker, Entity counter) =>
            CommercialExchange.Beside(worker, counter) && CommercialExchange.Willing(worker, counter)
            && Ready(worker, counter, WorldClock.CurrentTick) && MerchantStockService.CounterAvailable(counter)
            && !WorkerCalendarPart.Booked(counter) && Tender.For(worker) == TenderKind.Drams
            && Tender.For(counter) == TenderKind.Drams;

        internal static Entity Make(Entity worker, string goods, InventoryTransaction tx)
        {
            var factory = WorldLocationContext.For(worker.SpatialZone)?.Factory;
            var pack = worker.GetPart<InventoryPart>();
            if (pack == null || factory == null || !factory.Blueprints.ContainsKey(goods)) return null;
            var unit = factory.CreateEntity(goods);
            if (unit?.BlueprintName != goods || BarterDeal.Units(unit) != 1 || !LooseStock.IsFree(unit)
                || !tx.TryClaim(unit, worker, "ProcessSupply")) return null;
            var snapshot = InventoryTransferSnapshot.Capture(pack, unit);
            tx.Do(null, snapshot.Restore);
            if (!snapshot.Apply(() => pack.AddRetrievedObject(unit)) || !Fits(pack)) return null;
            return unit;
        }

        internal static bool Consume(InventoryPart pack, Entity unit, InventoryTransaction tx)
        {
            if (!tx.TryClaim(unit, pack.ParentEntity, "ConsumeSupply")) return false;
            var snapshot = InventoryTransferSnapshot.Capture(pack);
            tx.Do(null, snapshot.Restore);
            if (!snapshot.Apply(() => pack.TryStageConsumeOne(unit, tx))) return false;
            snapshot.WatchChangedOwners(tx);
            return true;
        }

        internal static bool Fits(InventoryPart pack) => (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight)
            && (pack.GetMaxCarryWeight() < 0 || pack.GetCarriedWeight() <= pack.GetMaxCarryWeight());

        internal static int Tomorrow(int now) => now > int.MaxValue - WorldClock.DayLengthTicks
            ? -1 : now + WorldClock.DayLengthTicks;
    }

    /// <summary>Only the appointment knows when to visit and how much to store.</summary>
    public sealed class GatheringShiftPart : Part, IWorldAppointment
    {
        public Entity Source, Worker, Workplace, Market;
        public string Goods, Product;
        public string Delivery, Export; // Optional incoming and outgoing order purposes.

        // Do not take more stock while a portion is drying, on hand, or
        // already supplied at the counter (including by the player).
        internal bool HasOutputRoom() => Market != null && LocalLabor.Sound(Workplace)
            && Workplace.SpatialZone == Market.SpatialZone
            && LocalExportPart.Find(Market, Export) is { Full: false } sale && sale.Maker == Worker;

        internal bool NeedsInput() => NeedsInput(null);

        // A sale receipt has already counted this same shelf under the trade view.
        internal bool NeedsInput(int? saleCount)
        {
            // A consignment needs its actual paid input and room for the return lot.
            // Check again at the gate before spending a mature animal.
            if (!string.IsNullOrEmpty(Delivery))
            {
                if (!HasOutputRoom()
                    || ForwardStockPart.Unused(Market, Delivery) is not { Cargo: { } unit } order
                    || unit.ID != order.LotID || BarterDeal.Units(unit) != 1
                    || ShopSupplyPart.Find(Market, Delivery) is not { } job
                    || !CommercialStock.Read(Market, job.Goods).Offers(unit, 1)) return false;
            }
            if (string.IsNullOrEmpty(Product)) return true;
            if (Market == null || Worker?.GetPart<InventoryPart>() is not { } pack || !LocalLabor.Sound(Workplace)
                || pack.Objects.Any(i => i.BlueprintName == Product)) return false;
            var supply = ParentEntity.Parts.OfType<MarketSupplyPart>().FirstOrDefault(m =>
                m.Buyer == Market && m.Seller == Worker && m.Goods == Product);
            if (supply == null) return false;
            if (supply.Price == 0) return supply.HasBarterPayment();
            if (Workplace.GetPart<InventoryPart>()?.Objects.Count != 0) return false;
            if (saleCount.HasValue) return saleCount.Value < supply.Target;
            var stock = CommercialStock.Read(Market, Product);
            return stock.Owner == Market && stock.Uncommitted < supply.Target;
        }

        public int NextTick, Limit, Interval = WorldClock.DayLengthTicks;
        string IWorldAppointment.AppointmentID => "gather." + Source?.ID + "." + Goods;
        int IWorldAppointment.Due => NextTick;
        internal LocalYieldPart Crop => Source?.Parts.OfType<LocalYieldPart>()
            .FirstOrDefault(c => c.Goods == Goods && c.Keeper == Worker);

        void IWorldAppointment.Review(int tick)
        {
            NextTick = Interval > 0 && tick <= int.MaxValue - Interval ? tick + Interval : -1;
            Source?.GetPart<GatheringSitePart>()?.StartShift(tick);
            if (ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures != true && NeedsInput() && Crop is { } crop)
            {
                if (Workplace != null || Source.HasPart<GatheringSitePart>()) GatheringVisitPart.Depart(this, crop, tick);
                else BusinessAction.Try(tx => crop.TryGather(Worker, Limit, tick, tx));
            }
        }
    }
}
