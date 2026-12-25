using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        // Search the published walk itself. Do not clear ground or move a
        // counter, and exercise the real kit and inventory actions.
        Entity RoadBox(JourneyPart trip, int? firstStop = null)
        {
            var box = scope.Factory.CreateEntity("CampBox");
            var bench = scope.Factory.CreateEntity("CampBench");
            var pack = player.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(box));
            Assert.True(pack.AddObject(bench));
            int after = firstStop ?? service.Worker.GetPart<FreightStopsPart>().Counter;
            var route = trip.Steps.ToHashSet();
            foreach (var step in trip.Steps.Skip(after + 1))
            {
                if (HeldPlaceZones.Classify(map, step.ZoneID) != HeldPlaceZoneClass.WildSurface) continue;
                var zone = map.CachedZones[step.ZoneID];
                var ground = new PlacementCheck.PlacementBatch(map, zone);
                bool Suitable(Entity kit, int x, int y) => !route.Contains(new TravelPoint(zone.ZoneID, x, y))
                    && ground.Evaluate(x, y, new PlacementSpec { GroundClass = PlacementCheck.OpenGround, Solid = kit == box }, kit).Ok;
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                {
                    int x = step.X + dx, y = step.Y + dy;
                    int bx = x + side, by = y + end;
                    if (!Suitable(box, x, y) || !Suitable(bench, bx, by)) continue;
                    var stance = new[] { zone.GetCell(x, by), zone.GetCell(bx, y) }
                        .FirstOrDefault(c => LocalPorterPart.ClearStep(player, zone, c));
                    if (stance == null) continue;
                    player.SpatialZone.RemoveEntity(player);
                    map.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
                    Assert.True(zone.AddEntity(player, stance.X, stance.Y));
                    for (int a = x - 2; a <= x + 2; a++)
                    for (int b = y - 2; b <= y + 2; b++)
                        if (zone.GetCell(a, b) is { } nearby) nearby.IsVisible = nearby.Explored = true;
                    void Place(Entity kit, int px, int py)
                    {
                        string tail = "|" + px + "|" + py + "|" + kit.ID;
                        var choice = InventorySystem.GetActions(player, kit).Single(row => row.Command != null
                            && row.Command.StartsWith("SetDown|") && row.Command.EndsWith(tail));
                        Assert.True(InventorySystem.PerformAction(player, kit, choice.Command, zone));
                    }
                    Place(box, x, y);
                    Place(bench, bx, by);
                    var boards = scope.Factory.CreateEntity("SalvagedTimber");
                    boards.GetPart<StackerPart>().StackCount = 4;
                    Assert.True(pack.AddObject(boards));
                    Assert.True(InventorySystem.PutInContainer(player, box, boards));
                    TestContext.WriteLine($"Box {zone.ZoneID} ({x},{y}), bench ({bx},{by}) beside ({step.X},{step.Y})");
                    return box;
                }
            }
            Assert.Fail("Found no permitted place beside the generated journey.");
            return null;
        }

        [Test]
        public void SillsRoadSupperIsOptionalAndRecordsOnlyAnOfferThePlayerReallyMade()
        {
            const string quest = "SillRoadSupper";
            Open(64);
            var old = StoryletPart.Current;
            var previous = StoryletPart.LocalPlayer;
            var cards = new StoryletPart();
            world.AddPart(cards);
            StoryletPart.Current = cards;
            StoryletPart.LocalPlayer = player;
            var food = scope.Factory.CreateEntity("DriedMeat");
            Assert.True(player.GetPart<InventoryPart>().AddObject(food));
            var story = File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Data/Storylets/SillRoadSupper.json"));
            var saved = StoryletRegistry.GetAll();

            void Talk()
            {
                Meet(service.Home);
                Assert.True(ConversationManager.StartConversation(service.Home, player));
                Assert.AreEqual("Shop_Provisioner", ConversationManager.CurrentConversation.ID);
                Assert.AreEqual("What sells best?", ConversationManager.VisibleChoices[0].Text);
                Assert.True(ConversationManager.VisibleChoices.Any(c => c.Text.Contains("lamp oil")));
                Assert.True(ConversationManager.VisibleChoices.Any(c => c.Text == "[Let's trade.]"));
            }
            void Choose(string next)
            {
                int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == next);
                Assert.GreaterOrEqual(index, 0, "Missing " + next + " from " + ConversationManager.CurrentNode.ID);
                Assert.True(ConversationManager.SelectChoice(index));
                Assert.AreEqual(next, ConversationManager.CurrentNode.ID);
            }
            try
            {
                StoryletRegistry.Reset();
                StoryletRegistry.LoadFromJson(story);
                ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                    "Resources/Content/Conversations/Shopkeepers.json")));
                Talk();
                Choose("RoadSupper");
                Choose("SupperBox");
                Assert.That(ConversationManager.CurrentText, Does.Contain("camp box").And.Contain("dried meat"));
                Choose("Spar");
                Assert.That(ConversationManager.CurrentText, Does.Contain("guard frame").And.Contain("assign").And.Contain("far side"));
                Assert.IsNull(cards.GetClosure(quest), "Just hearing about the camp is free of obligations.");
                Choose("SupperBox");
                Choose("TheNextPorter");
                Assert.True(cards.IsQuestActive(quest));
                Assert.AreEqual(service.Home.ID, cards.GetClosure(quest).GiverId);
                Assert.That(ConversationManager.CurrentText, Does.Contain("boot prints").And.Contain("beside"));
                Choose("NoTakers");
                Assert.That(ConversationManager.CurrentText, Does.Contain("two days").And.Contain("last roadside visit"));
                Choose("TheNextPorter");
                Choose("SupperReleased");
                Assert.False(cards.IsQuestActive(quest));
                Assert.AreEqual(ClosureState.Refused, cards.GetClosure(quest).State);
                Choose("Start");
                Choose("RoadSupper");
                Choose("SupperBox");
                Choose("TheNextPorter");
                ConversationManager.EndConversation();
                cards.OnTickEnd(null);
                Assert.True(cards.IsQuestActive(quest), "Possession alone cannot count as offering food.");
                Talk();
                Choose("TheNextPorter");
                ConversationManager.EndConversation();

                var box = RoadBox(service.Worker.GetPart<JourneyPart>());
                Assert.True(InventorySystem.PutInContainer(player, box, food));
                string id = box.ID;
                RoadsideTests.Post(player, box, "Meal", 1);
                RoadsideTests.Post(player, box, "Meal", -1);
                cards.OnTickEnd(null);
                Assert.True(cards.IsQuestActive(quest));
                Reload();
                StoryletPart.LocalPlayer = player;
                StoryletPart.Current = cards = world.GetPart<StoryletPart>();
                Assert.True(cards.IsQuestActive(quest));
                box = map.ActiveZone.GetReadOnlyEntities().Single(e => e.ID == id);
                var visitor = service.Worker.GetPart<RoadsideVisitorPart>();
                int meals = visitor.Purchases;
                RoadsideTests.Post(player, box, "Meal", 0);
                Assert.True(cards.IsQuestCompleted(quest));
                Assert.AreEqual(meals, visitor.Purchases);
                Assert.AreSame(player, box.GetPart<RoadsideOfferPart>().Host);
                Assert.True(string.IsNullOrEmpty(box.GetProperty("RoadsideReceipt")));
                RoadsideTests.Post(player, box, "Meal", -1);
                Reload();
                StoryletPart.LocalPlayer = player;
                StoryletPart.Current = cards = world.GetPart<StoryletPart>();
                Assert.True(cards.IsQuestCompleted(quest));
                Talk();
                Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "RoadSupper"));
                Choose("PassItOn");
                Choose("Spar");
                Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "TheNextPorter" || c.Target == "SupperBox"));
            }
            finally
            {
                ConversationManager.EndConversation();
                ConversationLoader.Reset();
                StoryletRegistry.Reset();
                foreach (var entry in saved) StoryletRegistry.Register(entry);
                StoryletPart.Current = old;
                StoryletPart.LocalPlayer = previous;
            }
        }

        [TestCase(2, false)]
        [TestCase(5, false)]
        [TestCase(2, true)]
        public void RoadsideOnGeneratedCorridor(int fee, bool cancel)
        {
            Open(64);
            var worker = service.Worker;
            var box = RoadBox(worker.GetPart<JourneyPart>());
            string id = box.ID;
            int initial = TradeSystem.GetDrams(player);
            RoadsideTests.Post(player, box, "Timber", fee);
            if (cancel) RoadsideTests.Post(player, box, "Timber", -1);
            player.SpatialZone.RemoveEntity(player);
            map.SetActiveZone(map.CachedZones["Overworld.10.10.1"]);
            SettlementRuntime.ActiveZone = map.ActiveZone;
            Assert.True(map.ActiveZone.AddEntity(player, 2, 2));
            Reload();
            worker = service.Worker;
            box = map.CachedZones.Values.SelectMany(z => z.GetReadOnlyEntities()).Single(e => e.ID == id);
            clock.AdvanceClock(WorldClock.DayLengthTicks);
            int paid = !cancel && fee == 2 ? 2 : 0;
            Assert.AreEqual(4 - paid, TradeSystem.GetDrams(worker));
            Assert.AreEqual(initial + paid, TradeSystem.GetDrams(player));
            Assert.AreEqual(4 - paid, BarterDeal.Units(box.GetPart<ContainerPart>().Contents.Single()));
            Assert.AreEqual(paid, worker.GetPart<InventoryPart>().Objects.Where(e => e.BlueprintName == "SalvagedTimber").Sum(BarterDeal.Units));
            Assert.IsFalse(worker.HasPart<JourneyPart>());
            if (paid == 2) StringAssert.Contains("2 drams", box.GetProperty("RoadsideReceipt"));
            if (fee == 5) Assert.AreEqual("price declined", box.GetPart<RoadsideOfferPart>().Refusal);
            Assert.AreEqual(1, service.Home.GetPart<PaidCounterWorkPart>().Completed);
            Assert.AreEqual(1, service.Away.GetPart<PaidCounterWorkPart>().Completed);
        }
    }
}
