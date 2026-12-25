using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    public static partial class TradeFounding
    {
        static Entity LocalAccount(OverworldZoneManager map, Entity world, Entity shop, string role,
            string materials, int units, int drams, System.Func<Entity, bool> canWork = null)
        {
            if (shop == null || units < 0 || units > 50 || drams < 0) return null;
            var actor = map.Factory.CreateEntity("Creature");
            if (actor?.GetPart<BrainPart>() is not { } brain || actor.GetPart<InventoryPart>() is not { } pack) return null;
            actor.SetTag("Faction", FactionManager.GetFaction(shop));
            var health = actor.GetStat("Hitpoints");
            health.Max = health.BaseValue = 20;
            actor.GetStat("Strength").BaseValue = 14;
            TradeAppearance.Resident(actor, role, "&g");
            actor.GetPart<ExaminablePart>().Description = "A regular customer of the local exchange.";
            actor.SetIntProperty(WorkEscrowPart.Earnings, 1);
            TradeSystem.SetDrams(actor, drams);
            brain.Passive = true;
            brain.WandersRandomly = brain.Wanders = false;
            for (int n = 0; n < units; n++)
            {
                var piece = map.Factory.CreateEntity(materials);
                if (piece == null || !pack.AddRetrievedObject(piece)) return null;
            }
            if (pack.GetCarriedWeight() > pack.GetMaxCarryWeight()) return null;

            foreach (var pos in LocalStances(world, shop, actor))
                if (BusinessAction.Try(t => Place(actor, shop.SpatialZone, pos, t)
                    && (canWork == null || canWork(actor)))) return actor;
            return null;
        }

        // The counter needs a separate standing place for its local worker.
        // Check the proposed walks as well as previously published roads.
        static IEnumerable<TravelPoint> LocalStances(Entity world, Entity shop, Entity actor,
            WalkPlan outbound = null, WalkPlan home = null)
        {
            var avoid = new HashSet<TravelPoint>();
            if (outbound != null) avoid.UnionWith(outbound.Steps);
            if (home != null) avoid.UnionWith(home.Steps);
            var roads = world.GetPart<EstablishedRoadPart>();
            if (roads != null)
            foreach (var road in roads.Published)
            {
                avoid.UnionWith(road.Outward);
                avoid.UnionWith(road.Home);
            }
            var zone = shop.SpatialZone;
            foreach (var pos in TradePosts.Stances(shop))
            {
                var tile = zone.GetCell(pos.X, pos.Y);
                if (avoid.Contains(pos) || tile.IsFoundation || tile.HasObjectWithTag("ExcludeZoneArrival")
                    || tile.Occupants.Any(e => e.HasPart<DoorPart>() || e.HasTag("Furniture"))) continue;
                if (LocalPorterPart.ClearStep(actor, zone, tile)) yield return pos;
            }
        }

        internal static TradeServicePart StartIntake(OverworldZoneManager map, Entity world, Entity tally, int rounds, bool renewable = false)
        {
            if (world == null || world != TurnManager.World || WorldClock.CurrentTick != 0 || rounds < 1 || rounds > 50
                || tally?.GetPart<ForwardStockPart>() is not { } stock || world.GetIntProperty("IntakeFounded") != 0)
                return null;
            world.SetIntProperty("IntakeFounded", 1);
            var buyer = Counter(map, Marrowstye, "Scribe");
            var worker = OpenFoot(map, world, tally, buyer, "Linn", IntakeRoad, 1, 0, (10,13), (10,12), (11,12));
            if (worker == null) return null;
            // An empty tile next to the counter can be boxed in by furniture
            // and residents. Try the next stance before hiring a stranded keeper.
            var client = LocalAccount(map, world, buyer, "Intake provisioner", "RawMeat", renewable ? 0 : rounds,
                14 * rounds, canWork: renewable
                    ? keeper => Stockyard.Plots(world, keeper, staffed: true, plantPasture: true).Any()
                    : null);
            if (client == null)
            {
                world.Properties["RoadHold:" + IntakeRoad] = "No client";
                return null;
            }
            stock.Receiver = buyer;
            buyer.AddPart(new ShopSupplyPart { Use = Preserve, Goods = "PaleSalt", ContractPrice = 12, LandedLimit = 14,
                Site = Marrowstye, Target = 1, Dedicated = true });
            buyer.AddPart(new PaidCounterWorkPart { Use = Preserve, Fee = 14, Customer = client, Tickets = rounds });
            world.AddPart(new PreservationPart { Purpose = Preserve, Customer = client, Counter = buyer, NextTick = Day-1 });
            var shipment = new TradeServicePart { ServiceID = IntakeRoad, RoadID = IntakeRoad, Use = Preserve,
                Home = tally, Away = buyer, Worker = worker, Interval = 2 * Day, NextTick = 17000, AllowDiversion = true };
            world.AddPart(shipment);
            return shipment;
        }

        static bool StockMarket(OverworldZoneManager map, Entity world, Entity buyer, string role,
            string goods, int rounds, int price)
        {
            var supplier = LocalAccount(map, world, buyer, role, goods, rounds, 0);
            if (supplier == null) return false;
            var shop = new MarketSupplyPart { Seller = supplier, Buyer = buyer, Site = buyer.SpatialZone.ZoneID,
                Price = price, Target = CommercialStock.Read(buyer, goods).Ordinary, Goods = goods, NextTick = Day - 1 };
            if (price > 0 && !buyer.HasPart<MarketRequestPart>())
            {
                var sample = buyer.GetPart<InventoryPart>().Objects.FirstOrDefault(i => i.BlueprintName == goods);
                buyer.AddPart(new MarketRequestPart { Goods = goods, Site = shop.Site,
                    UnitName = sample != null ? InventoryPart.GetUnitDisplayName(sample) : goods });
            }
            world.AddPart(shop);
            return true;
        }

        internal static void StartSouth(OverworldZoneManager map, Entity world, int rounds = 15, bool renewable = false)
        {
            var food = StartRations(map, world);
            if (food == null) return;
            var salt = StartSalt(map, world, food.Away, requireSupplier: true);
            if (salt == null) return;
            StartIntake(map, world, food.Away, rounds, renewable);
            int initialSupply = renewable ? 0 : rounds;
            if (!StockMarket(map, world, food.Home, "meat curer", "DriedMeat", initialSupply, 5))
                world.Properties["LocalHold:" + RationRoad] = "No supplier";
            if (!StockMarket(map, world, salt.Away, "salt-pan worker", "PaleSalt", initialSupply, 0))
                world.Properties["LocalHold:" + SaltRoad] = "No supplier";
        }
    }
}
