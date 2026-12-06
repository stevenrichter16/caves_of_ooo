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

        InventoryAction Rite()
        {
            var target = WorldInteractionSystem.ResolveTarget(location, actor);
            return WorldInteractionSystem.GatherCellActions(target, location, actor)
                .SingleOrDefault(row => row.Name == "Purify the well");
        }

        [Test]
        public void ReadingTheGrimoireAllowsOneTemporaryPurificationAtTheWell()
        {
            int tick = 500;
            world.SetTurnProvider(() => tick);
            var site = world.SettlementManager.GetSite(town.ZoneID, SettlementSiteDefinitions.MainWellSiteId);
            var book = factory.CreateEntity("PurifyWaterGrimoire");
            var copy = factory.CreateEntity("GrimoireCopy");
            copy.GetPart<GrimoirePart>().KnowledgeProperty = SettlementSiteDefinitions.StartingVillageKnowledgeProperty;
            foreach (var item in new[] { book, copy, manual, sand }) Assert.True(pack.AddObject(item));
            TradeSystem.SetDrams(actor, 50);
            Assert.IsNull(Rite(), "Owning the grimoire is not the same as learning its rite.");
            var read = InventorySystem.GetActions(actor, book).Single(row => row.Command == "ReadGrimoire");
            Assert.True(InventorySystem.PerformAction(actor, book, read.Command, town));
            var examine = well.GetPart<ExaminablePart>();
            string fouled = examine.BuildWorldExamineLine(town, location, actor).ToLowerInvariant();
            Assert.That(fouled, Does.Contain("crack").And.Contain("ring"));
            var bill = ExamineDocumentBuilder.BuildWorld(well, town, location, actor).Sections;
            Assert.That(bill.Any(section => section.Text.Contains("water-purification rite") && section.Text.Contains("away")), Is.True);
            var offered = Rite();
            Assert.NotNull(offered);
            Assert.False(offered.IsDisabled);
            Assert.AreEqual(ActionTime.OneAction, offered.Time);
            Assert.True(InventorySystem.PerformAction(actor, offered.Via ?? well, offered.Command, town));
            Assert.AreEqual(RepairStage.TemporarilyPurified, site.Stage);
            Assert.AreEqual(RepairMethodId.PurifySpell, site.ResolvedByMethod);
            int expires = tick + SettlementRepairDefinitions.PurifyRelapseTurns;
            Assert.AreEqual(expires, site.RelapseAtTurn);
            string temporary = examine.BuildWorldExamineLine(town, location, actor).ToLowerInvariant();
            Assert.That(temporary, Does.Contain("clear water").And.Contain("crack"));
            Assert.False(world.SettlementManager.HasCondition(town.ZoneID, WellKeeperPurification.Condition));
            foreach (var item in new[] { book, copy, manual, sand }) Assert.True(pack.Contains(item));
            Assert.AreEqual(50, TradeSystem.GetDrams(actor));

            tick = expires - 1;
            world.GetZone(town.ZoneID);
            Assert.AreEqual(RepairStage.TemporarilyPurified, site.Stage);
            Assert.IsNull(Rite());
            Assert.False(Use(offered.Command));
            Assert.False(world.SettlementManager.ApplyRepairMethod(town.ZoneID, site.SiteId, RepairMethodId.PurifySpell, actor));
            Assert.AreEqual(expires, site.RelapseAtTurn);
            tick = expires;
            world.GetZone(town.ZoneID);
            Assert.AreEqual(RepairStage.Fouled, site.Stage);
            Assert.False(Use(offered.Command), "Reopening the rite after relapse needs a fresh offer.");
            Assert.NotNull(Rite());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SavedRiteKnowledgeNeedsNeitherANewBookNorAWellQuest(bool storedAsTag)
        {
            string knowledge = SettlementSiteDefinitions.StartingVillageKnowledgeProperty;
            if (storedAsTag) actor.SetTag(knowledge);
            else actor.Properties[knowledge] = "true";
            Assert.True(town.RemoveEntity(actor));
            actor = PartRoundTripHelper.RoundTripEntityViaTokenGraph(actor);
            StoryletPart.LocalPlayer = actor;
            Assert.True(town.AddEntity(actor, location.X - 1, location.Y));
            var offered = Rite();
            Assert.NotNull(offered);
            Assert.True(Use(offered.Command));
        }

        [TestCase("forgotten")]
        [TestCase("moved well")]
        [TestCase("stable")]
        [TestCase("caretaker")]
        public void PhysicalRiteRechecksKnowledgeWellAndStageAtUse(string change)
        {
            const string knowledge = SettlementSiteDefinitions.StartingVillageKnowledgeProperty;
            actor.Properties[knowledge] = "true";
            var site = world.SettlementManager.GetSite(town.ZoneID, SettlementSiteDefinitions.MainWellSiteId);
            var offered = Rite();
            Assert.NotNull(offered);
            if (change == "forgotten") actor.Properties.Remove(knowledge);
            if (change == "moved well") Assert.True(town.MoveEntity(well, location.X, location.Y + 1));
            if (change == "stable") site.Stage = RepairStage.StableRepair;
            if (change == "caretaker") site.Stage = RepairStage.ImprovedWithCaretaker;
            var before = site.Stage;
            Assert.False(Use(offered.Command));
            Assert.IsNull(Rite());
            if (before >= RepairStage.StableRepair)
                Assert.False(world.SettlementManager.ApplyRepairMethod(town.ZoneID, site.SiteId, RepairMethodId.PurifySpell, actor));
            Assert.AreEqual(before, site.Stage);
            Assert.IsNull(site.RelapseAtTurn);
        }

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
