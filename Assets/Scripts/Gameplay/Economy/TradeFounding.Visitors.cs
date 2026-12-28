namespace CavesOfOoo.Core
{
    public static partial class TradeFounding
    {
        // One new-world errand. Only a published, staffed road has a destination.
        static void StartBinder(OverworldZoneManager map, Entity world, TradeServicePart service)
        {
            if (world.GetPart<EstablishedRoadPart>() is not { } roads || world.HasPart<RoadVisitSchedulePart>()
                || service == null || service.RoadID != FirstRoad || !roads.TryGet(FirstRoad, out var road)) return;
            var lanes = RoadVisitRoute.Lanes(roads);
            // Sill's provisioner has one approach. Aim to arrive after
            // the Dusk reedfrog run, before the carrier returns from Gantry.
            // Like ConnectWindows, budget ten ticks per published step.
            int offset = Day + Day / 2 + 1000 - 10 * road.Home.Count;
            if (offset <= 0) return;
            var from = service.Away;
            var to = service.Home;
            if (from?.SpatialZone == null || to?.SpatialZone == null) return;
            var route = road.Home;
            if (from.SpatialZone.ZoneID != route[0].ZoneID || to.SpatialZone.ZoneID != route[route.Count-1].ZoneID)
                return;

            var actor = map.Factory.CreateEntity("Creature");
            if (actor?.GetPart<BrainPart>() is not { } brain || actor.GetPart<InventoryPart>() is not { } pack) return;
            actor.SetTag("Faction", "Villagers");
            var health = actor.GetStat("Hitpoints");
            health.Max = health.BaseValue = 20;
            actor.GetStat("Strength").BaseValue = 14;
            actor.AddPart(new TravelerSafetyPart());
            actor.AddPart(new TravelCarePart());
            actor.AddPart(new RoadsideVisitorPart { AllowedService = "Meal" });
            actor.AddPart(new TravelMemoryPart());
            TradeAppearance.Resident(actor, "Dessa, apprentice binder", "&g");
            actor.GetPart<ExaminablePart>().Description = "A binder in a patched coat, carrying a bundle of damp books.";
            brain.ClearGoals();
            brain.Passive = true;
            brain.Wanders = brain.WandersRandomly = false;
            actor.AddPart(new ConversationPart { ConversationID = RoadTravelerPart.Conversation });
            actor.AddPart(new TraderPart { Drams = 0 });
            TradeSystem.SetDrams(actor, 8);
            if (!LocalLabor.Fits(pack) || RoadVisitRoute.Home(map, actor, from, route, lanes) is not { } home) return;
            var person = new RoadTravelerPart
            {
                Host = to, RoadID = FirstRoad, Home = home.ZoneID, HomeX = home.X, HomeY = home.Y,
                Destination = to.SpatialZone.ZoneID, Goods = "TimberWallPanel", ItemName = "a new, unused timber wall panel",
                Reason = "There’s a gap in my wall. The rain’s getting at my books."
            };
            var entry = new RoadVisitSchedulePart { ID = FirstRoad, Traveler = actor, NextTick = offset, Interval = 2 * Day };
            BusinessAction.Try(tx =>
            {
                if (!Place(actor, from.SpatialZone, home, tx)) return false;
                Attach(actor, person, tx);
                Attach(world, entry, tx);
                return true;
            });
        }
    }
}
