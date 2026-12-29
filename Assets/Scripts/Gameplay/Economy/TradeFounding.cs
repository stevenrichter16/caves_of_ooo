using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Called by new-game assembly, never by an entry event or the
    /// restore path. Only the two named counters receive opening stock.</summary>
    public static partial class TradeFounding
    {
        internal const string FirstRoad = "sill-quillhold";
        internal const string Lamp = "copy-office.lighting", Records = "shop.records";
        internal const string Sill = "Overworld.10.10.0", Quillhold = "Overworld.14.9.0";
        const int Day = WorldClock.DayLengthTicks;

        public static TradeServicePart Start(OverworldZoneManager map, TurnManager turns, Entity world,
            bool shareOil = false, int rounds = 15, bool gatherOil = false, bool gatherInk = false)
        {
            if (rounds < 1 || rounds > 50 || world == null || world != TurnManager.World || !world.HasTag("WorldEntity")
                || map?.Factory == null || turns == null || turns != TurnManager.Active || turns.TickCount != 0
                || world.GetIntProperty("TradeFounded", 0) != 0
                || world.GetPart<JourneySchedulePart>()?.StopNewDepartures == true) return null;
            world.SetIntProperty("TradeFounded", 1);
            if (!world.HasPart<JourneySchedulePart>()) world.AddPart(new JourneySchedulePart());
            using var quiet = MessageLog.WithoutObserver();
            var seller = Counter(map, Sill, "Provisioner");
            var buyer = Counter(map, Quillhold, "Scribe");
            if (seller == null || buyer == null) return null;
            var worker = Porter(map, "Nell");
            if (worker == null) return null;
            var search = new RoadFounding(map, worker, RoadFounding.Corridor(map.WorldMap, Sill,
                WorldMap.ToZoneID(11, 10), WorldMap.ToZoneID(12, 10), WorldMap.ToZoneID(13, 10),
                WorldMap.ToZoneID(14, 10), Quillhold), TradePosts.Stances(seller), TradePosts.Stances(buyer), 1, 1);
            while (search.State == RoadFoundingState.Pending) search.Advance();
            if (!search.TryPublish(world, FirstRoad))
            {
                world.Properties["RoadHold:" + FirstRoad] = search.Hold.ToString();
                return null;
            }
            var stock = shareOil ? new OpeningStock(Sill, "Provisioner", "LampOil", 2, 2) : OpeningStock.SillOil;
            if (!stock.Allocate(map.Factory, seller)) return null;
            var avoid = search.Outward.Steps.Concat(search.Home.Steps).ToArray();
            var service = new TradeServicePart { RoadID = FirstRoad, ServiceID = FirstRoad, Home = seller,
                Away = buyer, Worker = worker, Use = Lamp, ReturnUse = Records, ReturnWeight = 1, Interval = 2 * Day,
                AllowDiversion = shareOil };
            if (!BusinessAction.Try(tx => Place(worker, seller.SpatialZone, avoid[0], tx)
                && SupplyShop(map, world, seller, "LampOil", "InkVial", Records, 17, gatherOil ? 0 : 2*rounds, avoid, tx)
                && SupplyShop(map, world, buyer, "InkVial", "LampOil", Lamp, 11, gatherInk ? 0 : rounds, avoid, tx)))
            {
                world.Properties["RoadHold:" + FirstRoad] = "Workshop";
                return null;
            }
            world.AddPart(service);
            service.Review(0);
            if (service.Departures == 1) turns.StartUnderway(worker);
            return service;
        }

        static Entity Counter(OverworldZoneManager map, string id, string role)
        {
            var zone = map.GetZone(id);
            if (zone == null || zone.ZoneID != id) return null;
            var merchant = zone.GetEntitiesWithTag("Creature").Where(e => e.BlueprintName == role)
                .OrderBy(e => zone.GetEntityCell(e).Y).ThenBy(e => zone.GetEntityCell(e).X)
                .FirstOrDefault(MerchantStockService.CounterAvailable);
            if (merchant != null) MerchantStockService.Reconcile(merchant, zone, 0);
            return merchant;
        }

        static Entity Porter(OverworldZoneManager map, string name)
        {
            var worker = map.Factory.CreateEntity("GleanersPorter");
            if (worker?.GetPart<BrainPart>() is not { } brain) return null;
            worker.GetPart<RenderPart>().DisplayName = name + ", road porter";
            worker.GetPart<ExaminablePart>().Description = "A carrier of the Gleaners. The counters keep dated records of deliveries.";
            brain.ClearGoals();
            worker.AddPart(new TravelerSafetyPart());
            worker.AddPart(new TravelCarePart());
            worker.AddPart(new RoadsideVisitorPart());
            worker.AddPart(new TravelMemoryPart());
            TradeSystem.SetDrams(worker, 0);
            return worker;
        }

        static bool Place(Entity worker, Zone zone, TravelPoint at, InventoryTransaction tx)
        {
            if (at.ZoneID != zone.ZoneID || !LocalPorterPart.ClearStep(worker, zone, zone.GetCell(at.X, at.Y))) return false;
            bool placed = false;
            tx.Do(() => placed = zone.AddEntity(worker, at.X, at.Y), () =>
            {
                if (placed && worker.SpatialZone == zone) zone.RemoveEntity(worker);
            });
            if (!placed) return false;
            var brain = worker.GetPart<BrainPart>();
            brain.CurrentZone = zone;
            brain.Stay(at.X, at.Y);
            tx.BeforeCommit(() => worker.SpatialZone == zone && zone.GetEntityCell(worker) == zone.GetCell(at.X, at.Y));
            return true;
        }

        static void Attach(Entity owner, Part part, InventoryTransaction tx) =>
            tx.Do(() => owner.AddPart(part), () => owner.RemovePart(part));

        static bool SupplyShop(OverworldZoneManager map, Entity world, Entity shop, string makes, string needs,
            string job, int fee, int batches, IReadOnlyList<TravelPoint> avoid, InventoryTransaction tx)
        {
            var stock = CommercialStock.Read(shop, makes);
            if (!LocalSupplyPart.TrySetUp(map.Factory, shop, makes, Math.Max(stock.Retained + 1, stock.Ordinary),
                    batches, tx, avoid)) return false;
            var client = shop.GetPart<LocalSupplyPart>().Worker;
            Attach(shop, new ShopSupplyPart { Use = job, Site = shop.SpatialZone.ZoneID, Goods = needs,
                Target = 1, ContractPrice = 18, LandedLimit = 20 }, tx);
            Attach(shop, new PaidCounterWorkPart { Customer = client, Use = job, Fee = fee }, tx);
            Attach(world, new CounterSchedulePart { CounterID = job, Use = job, Merchant = shop,
                Client = client, NextTick = Day - 1 }, tx);
            return true;
        }
    }
}
