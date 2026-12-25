using System.Linq;

namespace CavesOfOoo.Core
{
    public static partial class TradeFounding
    {
        // New games only. Never move a resident away from an existing job.
        // The two-day offsets leave the loading windows to the freight crews.
        static void StartRoadVisits(OverworldZoneManager map, Entity world)
        {
            if (world.GetPart<EstablishedRoadPart>() is not { } roads || world.HasPart<RoadVisitSchedulePart>()) return;
            var lanes = RoadVisitRoute.Lanes(roads);
            // Sill's provisioner has one approach. Aim to arrive after
            // the Dusk reedfrog run, before the carrier returns from Gantry.
            // Like ConnectWindows, budget ten ticks per published step.
            if (roads.TryGet(FirstRoad, out var books))
                Add(FirstRoad, Day + Day / 2 + 1000 - 10 * books.Home.Count, "Dessa, apprentice binder", RoadPurpose.Shopping,
                    "There's a gap in my wall. The rain's getting at my books.", "TimberWallPanel", "a timber wall panel", 8);
            Add(SpikeRoad, 10800, "Tovan, woodcutter", RoadPurpose.Shopping,
                "My axe is past sharpening.", "CinderhookAxeHeadComponent", "a cinderhook axe head", 52);
            Add(RationRoad, 850, "Pella, pack porter", RoadPurpose.Market,
                "Food and light for the journey.", load: new[] { "DriedMeat", "DriedMeat", "Torch" });
            Add(OilRoad, 6150, "Ornett, pack porter", RoadPurpose.Market,
                "I carry repair supplies.", load: new[] { "KnotflaxCord", "LeatherBindingComponent", "MendleafSprig" });
            Add(IntakeRoad, 2300, "Mavis, reed cutter", RoadPurpose.Visit,
                "I owe a friend at the counter a visit.");
            Add(SaltRoad, 4560, "Tebb, well hand", RoadPurpose.Visit,
                "A friend there always has a new song for me.");

            void Add(string key, int offset, string name, RoadPurpose kind, string reason,
                string goods = null, string label = null, int drams = 4, string[] load = null)
            {
                if (offset <= 0 || !roads.TryGet(key, out var road)) return;
                var line = world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.RoadID == key);
                var barter = world.Parts.OfType<BarterCircuitPart>().FirstOrDefault(s => s.RoadID == key);
                var from = line?.Away ?? barter?.Away;
                var to = line?.Home ?? barter?.Home;
                if (from?.SpatialZone == null || to?.SpatialZone == null) return;
                var route = road.Home;
                if (from.SpatialZone.ZoneID != route[0].ZoneID || to.SpatialZone.ZoneID != route[route.Count-1].ZoneID)
                    return;

                var actor = kind == RoadPurpose.Market ? Porter(map, name) : map.Factory.CreateEntity("Creature");
                if (actor?.GetPart<BrainPart>() is not { } brain || actor.GetPart<InventoryPart>() is not { } pack) return;
                if (kind != RoadPurpose.Market)
                {
                    actor.SetTag("Faction", "Villagers");
                    var health = actor.GetStat("Hitpoints");
                    health.Max = health.BaseValue = 20;
                    actor.GetStat("Strength").BaseValue = 14;
                    actor.AddPart(new TravelerSafetyPart());
                    actor.AddPart(new TravelCarePart());
                    actor.AddPart(new RoadsideVisitorPart());
                    actor.AddPart(new TravelMemoryPart());
                }
                TradeAppearance.Resident(actor, name, kind == RoadPurpose.Market ? "&Y" : "&c");
                actor.GetPart<ExaminablePart>().Description = kind == RoadPurpose.Market
                    ? "A porter who sells from a shoulder pack between markets."
                    : "A traveler in a patched coat. There is road dust on the hem.";
                brain.ClearGoals();
                brain.Passive = true;
                brain.Wanders = brain.WandersRandomly = false;
                actor.AddPart(new ConversationPart { ConversationID = RoadTravelerPart.Conversation });
                if (kind == RoadPurpose.Shopping) actor.AddPart(new TraderPart { Drams = 0 });
                TradeSystem.SetDrams(actor, drams);
                if (load != null)
                    foreach (var item in load)
                        if (map.Factory.CreateEntity(item) is not { } piece || !pack.AddObject(piece)) return;
                if (!LocalLabor.Fits(pack) || RoadVisitRoute.Home(map, actor, from, route, lanes) is not { } home) return;
                var person = new RoadTravelerPart
                {
                    Kind = kind, Host = to, RoadID = key, Home = home.ZoneID, HomeX = home.X, HomeY = home.Y,
                    Destination = to.SpatialZone.ZoneID, Goods = goods, ItemName = label, Reason = reason
                };
                var entry = new RoadVisitSchedulePart { ID = key, Traveler = actor, NextTick = offset, Interval = 2 * Day };
                if (!BusinessAction.Try(tx =>
                {
                    if (!Place(actor, from.SpatialZone, home, tx)) return false;
                    Attach(actor, person, tx);
                    Attach(world, entry, tx);
                    return true;
                })) return;
            }
        }
    }
}
