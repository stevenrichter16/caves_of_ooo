using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class SillFilterRingActionTests
    {
        HotbarSaveFixture scope;
        EntityFactory factory;
        OverworldZoneManager world;
        Entity actor, well, manual, sand;
        Zone town;
        Cell location;
        StoryletPart acts;
        InventoryPart pack;

        [SetUp]
        public void SetUp()
        {
            scope = new HotbarSaveFixture(false, false);
            factory = GrovelandsCompositionTests.Factory();
            world = new OverworldZoneManager(factory, 65);
            town = world.GetZone(WorldMap.StartingZoneID);
            world.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            well = town.GetReadOnlyEntitiesWithPart<WellSitePart>().Single(e => e.BlueprintName == "Well");
            location = town.GetEntityCell(well);
            location.IsVisible = location.Explored = true;
            actor = factory.CreateEntity("Player");
            pack = actor.GetPart<InventoryPart>();
            Assert.True(town.AddEntity(actor, location.X - 1, location.Y));
            StoryletPart.LocalPlayer = actor;
            StoryletPart.Current = acts = new StoryletPart();
            manual = factory.CreateEntity("WellMaintenanceManual");
            sand = factory.CreateEntity("SilverSand");
        }

        [TearDown] public void TearDown() { scope.Dispose(); }

        InventoryAction Row()
        {
            var actions = new InventoryActionList();
            var e = GameEvent.New("GetInventoryActions");
            e.SetParameter("Actor", (object)actor);
            e.SetParameter("Zone", (object)town);
            e.SetParameter("Actions", (object)actions);
            well.FireEvent(e);
            return actions.Actions.SingleOrDefault(a => a.Name == "Rebuild the filtration ring");
        }

        void Accept() => acts.StartQuest(new QuestState { QuestId = ConcernRegistry.QuestIdFor("sill.well") });
        bool Use(string command) => InventorySystem.PerformAction(actor, well, command, town);

        [Test]
        public void AtTheVillageWellAnAcceptedTravelerCanUseTheBookAndSand()
        {
            Assert.That(Row(), Is.Null);
            Accept();
            Assert.That(Row().DisabledReason, Does.Contain("manual").And.Contain("silver sand"));
            Assert.True(pack.AddObject(manual));
            Assert.That(Row().DisabledReason, Does.Contain("silver sand").And.Not.Contain("manual"));
            Assert.True(pack.AddObject(sand));
            var offered = Row();
            Assert.False(offered.IsDisabled);
            Assert.AreEqual(ActionTime.OneAction, offered.Time);
            Assert.True(Use(offered.Command));
            Assert.True(pack.Contains(manual));
            Assert.False(pack.Contains(sand));
            Assert.That(world.SettlementManager.GetSite(town.ZoneID, "MainWell").Stage, Is.EqualTo(RepairStage.StableRepair));
            Assert.That(Row(), Is.Null);
            Assert.False(Use(offered.Command));
            string description = well.GetPart<WellSitePart>().DescribeState(new DescribeContext {
                Owner = well, Viewer = actor, Zone = town, Cell = location
            });
            Assert.That(description, Does.Contain("village hands"));
        }

        [TestCase(RepairMethodId.ManualRepair, "village hands")]
        [TestCase(RepairMethodId.Contracted, "under contract")]
        [TestCase(RepairMethodId.TeachCaretaker, null)]
        public void InspectingAnOlderRingOnlyAttributesRecordedWork(RepairMethodId method, string expected)
        {
            var site = world.SettlementManager.GetSite(town.ZoneID, SettlementSiteDefinitions.MainWellSiteId);
            site.Stage = method == RepairMethodId.TeachCaretaker ? RepairStage.ImprovedWithCaretaker : RepairStage.StableRepair;
            site.ResolvedByMethod = method;
            string description = well.GetPart<WellSitePart>().DescribeState(new DescribeContext {
                Owner = well, Viewer = actor, Zone = town, Cell = location
            });
            if (expected == null) Assert.IsNull(description);
            else Assert.That(description, Does.Contain(expected));
        }

        [TestCase("movement")]
        [TestCase("hidden")]
        [TestCase("replacement")]
        public void StaleWellWorkKeepsTheMaterials(string change)
        {
            Accept();
            Assert.True(pack.AddObject(manual));
            Assert.True(pack.AddObject(sand));
            var command = Row().Command;
            if (change == "movement")
            {
                Assert.True(town.RemoveEntity(actor));
                Assert.True(town.AddEntity(actor, 2, 2));
            }
            if (change == "hidden") location.IsVisible = false;
            if (change == "replacement")
            {
                Assert.True(pack.RemoveObject(sand));
                var replacement = factory.CreateEntity("SilverSand");
                replacement.ID = sand.ID;
                sand = replacement;
                Assert.True(pack.AddObject(sand));
            }
            Assert.False(Use(command));
            Assert.True(pack.Contains(sand));
            Assert.True(pack.Contains(manual));
            Assert.That(world.SettlementManager.GetSite(town.ZoneID, "MainWell").Stage, Is.EqualTo(RepairStage.Fouled));
        }
    }
}
