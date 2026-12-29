using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>One new-world assembly point. Continue resumes the saved
    /// appointments, grants and actual actors. Preparation never visits a
    /// counter on the player's behalf.</summary>
    public static partial class TradeFounding
    {
        internal readonly struct Line
        {
            public readonly string Name, From, To, Cargo, Requires;
            public readonly TenderKind Tender;
            public Line(string id, string from, string to, string cargo, string requires = null,
                TenderKind tender = TenderKind.Drams)
            { Name = id; From = from; To = to; Cargo = cargo; Requires = requires; Tender = tender; }
        }

        internal static readonly Line[] Lines =
        {
            new Line(FirstRoad, Sill, Quillhold, "LampOil"),
            new Line(SpikeRoad, Cinderhold, Gantry, "IronSpikeComponent"),
            new Line(OilRoad, Sill, Gantry, "LampOil"),
            new Line(RationRoad, Sill, Tally, "DriedMeat"),
            new Line(SaltRoad, Tally, Wellmeet, "DriedMeat", RationRoad, TenderKind.Barter),
            new Line(IntakeRoad, Tally, Marrowstye, "PaleSalt", SaltRoad)
        };

        internal static bool Valid(OverworldZoneManager map, IEnumerable<Line> lines)
        {
            if (map?.Factory == null || lines == null) return false;
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.Name) || string.IsNullOrWhiteSpace(line.Cargo)
                    || !map.Factory.Blueprints.ContainsKey(line.Cargo) || line.From == line.To
                    || line.Tender is not (TenderKind.Drams or TenderKind.Barter)
                    || line.Requires != null && !names.Contains(line.Requires) || !names.Add(line.Name)) return false;
                foreach (string stop in new[] { line.From, line.To })
                {
                    if (!TravelGround.ValidZone(stop)) return false;
                    var address = WorldMap.FromZoneID(stop);
                    if (map.WorldMap.GetPOI(address.x, address.y) == null) return false;
                }
            }
            return names.Count > 0;
        }

        public static bool Enroll(OverworldZoneManager map, TurnManager turns, Entity world,
            bool watches = false, int rounds = 15, bool renewable = false)
        {
            if (world == null || world != TurnManager.World || !world.HasTag("WorldEntity") || turns == null
                || turns != TurnManager.Active || turns.TickCount != 0 || rounds < 1 || rounds > 50
                || world.GetIntProperty("TradeFounded", 0) != 0 || !Valid(map, Lines)
                || world.GetPart<JourneySchedulePart>()?.StopNewDepartures == true) return false;
            using var quiet = MessageLog.WithoutObserver();
            if (!world.HasPart<RoadWearPart>()) world.AddPart(new RoadWearPart());
            if (!world.HasPart<ShortcutBookPart>()) world.AddPart(new ShortcutBookPart());
            var first = Start(map, turns, world, true, rounds, gatherOil: renewable, gatherInk: renewable);
            StartGantry(map, turns, world, rounds, renewable);
            StartSouth(map, world, rounds, renewable);
            ConnectWindows(world);
            foreach (var service in world.Parts.OfType<TradeServicePart>())
            {
                service.Away.AddPart(new CommercialHistoryPart { Service = service.ServiceID, Purpose = service.Use });
                if (service.ReturnUse != null)
                    service.Home.AddPart(new CommercialHistoryPart
                        { Service = service.ServiceID, Purpose = service.ReturnUse, Back = true });
            }
            if (world.GetPart<PreservationPart>() is { } work)
                work.Counter.AddPart(new RepeatCustomerPart { Use = work.Purpose, Client = work.Customer });
            // A standing two-day contract. Reprice only subsequent offers,
            // never the ink already paid for or a player's trade.
            if (first != null && world.GetPart<PreservationPart>() != null)
            {
                var ink = ShopSupplyPart.Find(first.Home, Records);
                ink.ContractPrice = 20; ink.LandedLimit = 22;
            }
            if (watches) StartWatch(map, turns, world);
            if (renewable)
            {
                RenewWorkshops(world);
                // A failed trade approach leaves the town's beds and pens unstaffed.
                if (first == null) InkGarden(world, Counter(map, Quillhold, "Scribe"), null);
                if (first == null && !world.Parts.OfType<TradeServicePart>().Any(s => s.ServiceID == OilRoad))
                    ReedfrogPen(world, Counter(map, Sill, "Provisioner"), staffed: false);
                RenewSouth(world);
                StartSaltworks(map, world);
                if (!world.Parts.OfType<MarketSupplyPart>().Any(m => m.Goods == "DriedMeat"))
                    Stockyard.Place(world, Counter(map, Sill, "Provisioner"), "DomesticRabbit", "rabbit pen",
                        staffed: false, growingTicks: Day);
                BindAccounts(world);
                world.SetIntProperty("TradeRenewal",1);
            }
            return true;
        }

        // Keep the advertised cadence. Each connection allows enough time
        // for this seed's road and visits, then checks actual arrival when due.
        static void ConnectWindows(Entity world)
        {
            var roads = world.GetPart<EstablishedRoadPart>();
            if (roads == null) return;
            TradeServicePart Service(string key) => world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.RoadID == key);
            int Travel(string key, bool both) => roads.TryGet(key, out var road)
                ? 10 * (road.Outward.Count + (both ? road.Home.Count : 0)) + 150 : 0;
            if (Service(RationRoad) is not { } food) return;
            if (Service(FirstRoad)?.Worker == food.Worker)
                food.NextTick = Math.Max(food.NextTick, Travel(FirstRoad, true));
            if (Service(OilRoad) is { } oil && oil.Worker == food.Worker)
                oil.NextTick = Math.Max(oil.NextTick, food.NextTick + Travel(RationRoad, true));
            if (world.GetPart<BarterCircuitPart>() is not { } swap) return;
            swap.NextTick = Math.Max(swap.NextTick, food.NextTick + Travel(RationRoad, false));
            if (Service(IntakeRoad) is { } finish)
                finish.NextTick = Math.Max(finish.NextTick, swap.NextTick + Travel(SaltRoad, true));
        }
    }
}
