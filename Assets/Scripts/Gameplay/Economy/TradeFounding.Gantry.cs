using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public static partial class TradeFounding
    {
        internal const string Cinderhold = "Overworld.6.6.0", Gantry = "Overworld.7.8.0";
        internal const string SpikeRoad = "cinderhold-gantry", OilRoad = "sill-gantry";
        internal const string CaseRepair = "gantry.case", LampRefill = "gantry.light";

        // Found independently of the ink trade. Both imports compete for
        // one purse and both use the ordinary quote, walk and receipt owners.
        internal static void StartGantry(OverworldZoneManager map, TurnManager turns, Entity world, int rounds = 15, bool gatherOil = false)
        {
            if (map?.Factory == null || turns == null || turns != TurnManager.Active || turns.TickCount != 0
                || world == null || world != TurnManager.World || !world.HasTag("WorldEntity")
                || world.GetIntProperty("GantryFounded") != 0 || rounds < 1 || rounds > 50
                || world.GetPart<JourneySchedulePart>()?.StopNewDepartures == true) return;
            world.SetIntProperty("GantryFounded", 1);
            if (!world.HasPart<JourneySchedulePart>()) world.AddPart(new JourneySchedulePart());
            using var quiet = MessageLog.WithoutObserver();
            var exchange = Counter(map, Gantry, "Merchant");
            if (exchange == null) return;
            var smith = Counter(map, Cinderhold, "Weaponsmith");
            var shop = Counter(map, Sill, "Provisioner");
            var spikes = OpenFoot(map, world, smith, exchange, "Bram", SpikeRoad, 3, 0, (6,7), (7,7));
            var oil = OpenFoot(map, world, shop, exchange, "Wick", OilRoad, 1, 0,
                (9,10), (8,10), (7,10), (7,9));
            if (spikes == null && oil == null) return;
            var roads = world.GetPart<EstablishedRoadPart>();
            var avoid = new[] { SpikeRoad, OilRoad, FirstRoad }.SelectMany(id => roads.TryGet(id, out var road)
                ? road.Outward.Concat(road.Home) : Enumerable.Empty<TravelPoint>()).ToArray();
            var buyer = FieldEquipmentOrderPart.Prepare(map.Factory, spikes != null ? rounds : 0,
                oil != null ? rounds : 0, ((spikes != null ? 12 : 0) + (oil != null ? 20 : 0)) * rounds);
            var spot = TradePosts.Stances(exchange).FirstOrDefault(p => buyer != null && !avoid.Contains(p)
                && LocalPorterPart.ClearStep(buyer, exchange.SpatialZone, exchange.SpatialZone.GetCell(p.X, p.Y)));
            if (buyer == null || spot.ZoneID == null || !BusinessAction.Try(tx => Place(buyer, exchange.SpatialZone, spot, tx)))
            {
                Hold(SpikeRoad, spikes, "Customer");
                Hold(OilRoad, oil, "Customer");
                return;
            }

            if (spikes != null)
            {
                var allocation = new OpeningStock(Cinderhold, "Weaponsmith", "IronSpikeComponent", 1, 1);
                bool allocated = allocation.Allocate(map.Factory, smith);
                var tool = allocated ? null : SpareTool(smith);
                if ((allocated || tool != null) && Supply(smith, "IronSpikeComponent", rounds, tool))
                    Enroll(spikes, smith, SpikeRoad, CaseRepair, "IronSpikeComponent", 10, 3000, FieldWorkKind.Catch);
                else Hold(SpikeRoad, spikes, "Workshop");
            }
            if (oil != null)
            {
                if ((shop.GetIntProperty("OpeningStock:LampOil", -1) >= 0 || OpeningStock.SillOil.Allocate(map.Factory, shop))
                    && Supply(shop, "LampOil", gatherOil ? 0 : rounds))
                    Enroll(oil, shop, OilRoad, LampRefill, "LampOil", 18, 14500, FieldWorkKind.Refill);
                else Hold(OilRoad, oil, "Workshop");
            }

            void Hold(string id, Entity worker, string reason)
            {
                if (worker == null) return;
                world.Properties["RoadHold:" + id] = reason;
                if (!worker.HasPart<JourneyPart>() && !world.Parts.OfType<TradeServicePart>().Any(s => s.Worker == worker))
                    worker.SpatialZone?.RemoveEntity(worker);
            }

            // Only a full shelf may use this fallback. Reassign a real spare
            // tool to the worker and let the first paid batch fill the order.
            // An unavailable merchant, reserved hammer or missing retail
            // stock must never turn into permission to use protected goods.
            Entity SpareTool(Entity merchant)
            {
                var pack = merchant.GetPart<InventoryPart>();
                var stock = CommercialStock.Read(merchant, "IronSpikeComponent");
                if (stock.Owner != merchant || stock.Ordinary != stock.Retained || pack.MaxWeight < 0
                    || (long)pack.GetCarriedWeight() + 3 <= pack.MaxWeight
                    || merchant.GetIntProperty("OpeningStock:IronSpikeComponent", -1) != -1
                    || string.IsNullOrEmpty(merchant.GetProperty(TraderRestockSystem.StockOrigin))) return null;
                return CommercialStock.Read(merchant, "Warhammer").FindLot(1);
            }

            bool Supply(Entity merchant, string product, int batches, Entity shopTool = null)
            {
                if (merchant.GetPart<LocalSupplyPart>() is { } existing) return existing.Goods == product;
                var stock = CommercialStock.Read(merchant, product);
                return BusinessAction.Try(tx =>
                {
                    if (!LocalSupplyPart.TrySetUp(map.Factory, merchant, product,
                        Math.Max(stock.Retained + 1, stock.Ordinary), batches, tx, avoid, shopTool)) return false;
                    var local = merchant.GetPart<LocalSupplyPart>();
                    Attach(world, new CounterSchedulePart { Merchant = merchant, Client = local.Worker,
                        Use = "produce." + product, CounterID = "produce." + product,
                        NextTick = shopTool == null ? Day-1 : 1 }, tx);
                    return true;
                });
            }

            void Enroll(Entity worker, Entity source, string id, string use, string goods, int price,
                int firstWindow, FieldWorkKind kind)
            {
                exchange.AddPart(new ShopSupplyPart { Use = use, Goods = goods, Site = Gantry, Target = 1,
                    ContractPrice = price, LandedLimit = price + 2 });
                exchange.AddPart(new PaidCounterWorkPart { Use = use, Customer = buyer, Tickets = rounds, Fee = price + 2 });
                world.AddPart(new EquipmentAppointmentPart { Merchant = exchange, Customer = buyer,
                    Use = use, Kind = kind, NextTick = Day-1 });
                world.AddPart(new TradeServicePart { ServiceID = id, RoadID = id, Worker = worker,
                    Home = source, Away = exchange, Use = use, NextTick = firstWindow, Interval = 2 * Day,
                    AllowDiversion = true });
            }
        }
    }
}
