using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    public static partial class TradeFounding
    {
        internal const string Tally = "Overworld.10.14.0", Wellmeet = "Overworld.8.16.0", Marrowstye = "Overworld.12.12.0";
        internal const string RationRoad = "sill-tally", SaltRoad = "tally-wellmeet", IntakeRoad = "tally-marrowstye";
        internal const string Rations = "exchange.rations", Preserve = "intake.preservation";

        static Entity OpenFoot(OverworldZoneManager map, Entity world, Entity seller, Entity buyer, string name,
            string roadID, int load, int returning, params (int x, int y)[] via)
            => OpenFoot(map, world, seller, buyer, name, roadID, load, returning, out _, null, via);

        static Entity OpenFoot(OverworldZoneManager map, Entity world, Entity seller, Entity buyer, string name,
            string roadID, int load, int returning, out RoadHold roadHold,
            Func<Entity, WalkPlan, WalkPlan, string> prepareCounter,
            params (int x, int y)[] via)
        {
            roadHold = RoadHold.InvalidRequest;
            if (seller?.SpatialZone == null || buyer?.SpatialZone == null || seller == buyer) return null;
            // Reuse an established counter position and its actual worker.
            // Another idle body here can seal the shop's only door. Distinct
            // stops and calendars still revalidate the worker on each trip.
            var existing = world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.Home == seller);
            var barter = world.Parts.OfType<BarterCircuitPart>().FirstOrDefault(s => s.Home == seller);
            var shared = existing?.Worker ?? barter?.Worker;
            var worker = shared ?? Porter(map, name);
            if (worker == null) return null;
            var spine = new List<string> { seller.SpatialZone.ZoneID };
            spine.AddRange(via.Select(v => WorldMap.ToZoneID(v.x, v.y)));
            spine.Add(buyer.SpatialZone.ZoneID);
            var roads = world.GetPart<EstablishedRoadPart>();
            var starts = TradePosts.Stances(seller);
            if (shared != null && roads != null && roads.TryGet(existing?.RoadID ?? barter.RoadID, out var route))
                starts = new[] { route.Outward[0] };
            else if (roads != null)
            {
                var receiving = new HashSet<TravelPoint>();
                foreach (var inbound in world.Parts.OfType<TradeServicePart>().Where(s => s.Away == seller))
                    if (roads.TryGet(inbound.RoadID, out var incoming))
                    {
                        receiving.UnionWith(incoming.Outward);
                        receiving.UnionWith(incoming.Home);
                    }
                starts = starts.Where(p => !receiving.Contains(p));
            }
            var search = new RoadFounding(map, worker, RoadFounding.Corridor(map.WorldMap, spine.ToArray()),
                starts, TradePosts.Stances(buyer), load, returning);
            while (search.State == RoadFoundingState.Pending) search.Advance();
            roadHold = search.Hold;
            if (search.State == RoadFoundingState.Ready
                && prepareCounter?.Invoke(worker, search.Outward, search.Home) is string refusal)
            {
                world.Properties["RoadHold:" + roadID] = refusal;
                return null;
            }
            if (!search.TryPublish(world, roadID))
            {
                roadHold = search.Hold;
                world.Properties["RoadHold:" + roadID] = search.Hold.ToString();
                return null;
            }
            return shared != null || BusinessAction.Try(t => Place(worker, seller.SpatialZone, search.Outward.Steps[0], t)) ? worker : null;
        }

        internal static TradeServicePart StartRations(OverworldZoneManager map, Entity world)
        {
            if (WorldClock.CurrentTick != 0 || world == null || world != TurnManager.World
                || world.GetIntProperty("ExchangeFounded") != 0) return null;
            world.SetIntProperty("ExchangeFounded", 1);
            var tally = Counter(map, Tally, "Merchant");
            if (tally == null) return null;
            // Only at founding, before there is any order or cargo. A safe
            // ordinary merchant may contract independently with the curer
            // when the provisioner's approach is cut off. Neither oil supply
            // nor retail goods can move between those counters this way.
            Entity seller = null, worker = null;
            foreach (string role in new[] { "Provisioner", "Merchant", "Innkeeper" })
            {
                seller = Counter(map, Sill, role);
                if (seller == null || Tender.For(seller) != TenderKind.Drams
                    || !CommercialExchange.Willing(seller, tally)) return null;
                string Prepare(Entity visitor, WalkPlan outward, WalkPlan home)
                {
                    if (role != "Provisioner" && !LocalStances(world, seller, visitor, outward, home).Any())
                        return "No counter space";
                    return new OpeningStock(Sill, role, "DriedMeat", 1, 1).Allocate(map.Factory, seller)
                        ? null : "No opening stock";
                }
                worker = OpenFoot(map, world, seller, tally, "Fen", RationRoad, 2, 0, out var hold,
                    Prepare, (10,11), (10,12), (10,13));
                if (worker != null) break;
                if (hold is not (RoadHold.NoWalk or RoadHold.Danger)) return null;
            }
            if (worker == null) return null;
            world.Properties.Remove("RoadHold:" + RationRoad);
            tally.AddPart(new ShopSupplyPart { Use = Rations, Goods = "DriedMeat", Target = 1,
                ContractPrice = 7, LandedLimit = 9, Site = Tally, Dedicated = true });
            tally.AddPart(new ForwardStockPart { Intake = Rations, Onward = Preserve, Exchange = SaltRoad });
            var service = new TradeServicePart { ServiceID = RationRoad, RoadID = RationRoad, Worker = worker,
                Home = seller, Away = tally, Use = Rations, NextTick = 7600, Interval = 2 * Day, AllowDiversion = true };
            world.AddPart(service);
            return service;
        }

        internal static BarterCircuitPart StartSalt(OverworldZoneManager map, Entity world, Entity tally,
            bool requireSupplier = false)
        {
            if (world == null || world != TurnManager.World || WorldClock.CurrentTick != 0
                || tally?.GetPart<ForwardStockPart>() == null || world.GetIntProperty("SaltFounded") != 0) return null;
            world.SetIntProperty("SaltFounded", 1);
            // Any selected shop still needs barter tender, a real two-way
            // approach and room for the crew. Only salt and the delivered
            // rations participate. Seeds and water remain on the retail shelf.
            foreach (string role in new[] { "Quartermaster", "Merchant", "Farmer", "WellKeeper" })
            {
                var market = Counter(map, Wellmeet, role);
                if (market == null || Tender.For(market) != TenderKind.Barter) continue;
                var worker = OpenFoot(map, world, tally, market, "Minn", SaltRoad, 2, 1, out _,
                    (visitor, outward, home) => !requireSupplier || LocalStances(world, market, visitor, outward, home).Any()
                        ? null : "No counter space",
                    (9,14), (8,14), (8,15));
                if (worker == null) continue;
                // The first measure stays available for the scales. Seed
                // only the missing amount, with no zone-entry purse refill.
                if (!new OpeningStock(Wellmeet, role, "PaleSalt", 2, 2).Allocate(map.Factory, market)) return null;
                var opening = CommercialStock.Read(market, "PaleSalt", 1).FindLot(1);
                if (opening == null) continue;
                market.AddPart(new BarterDemandPart { Wants = "DriedMeat", Offers = "PaleSalt", Retain = 1, Export = opening });
                world.Properties.Remove("RoadHold:" + SaltRoad);
                var line = new BarterCircuitPart { RoadID = SaltRoad, Home = tally, Away = market, Worker = worker,
                    NextTick = 11000, Interval = 2 * Day };
                world.AddPart(line);
                return line;
            }
            return null;
        }
    }
}
