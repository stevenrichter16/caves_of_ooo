using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using static CavesOfOoo.Tests.JourneyBindingTests;

namespace CavesOfOoo.Tests
{
    public sealed class RoadWearTests
    {
        FirstHourAmbushSaveTests.Fixture f;
        TurnManager prior;
        Entity world;
        RoadWearPart wear;
        TravelPoint At(int x, int y = 10) => new TravelPoint(f.Zone.ZoneID,x,y);
        Entity Place(int x, int y, string name = "Floor")
        {
            var e = f.Manager.Factory.CreateEntity(name);
            Assert.True(f.Zone.AddEntity(e,x,y));
            return e;
        }

        [SetUp]
        public void Begin()
        {
            prior = TurnManager.Active;
            world = TurnManager.World;
            TurnManager.World = new Entity { ID = "test-roads", BlueprintName = "World" };
            FactionManager.Initialize();
            f = new FirstHourAmbushSaveTests.Fixture("GleanersPorter",false);
            Prepare(f);
            wear = new RoadWearPart();
            TurnManager.World.AddPart(wear);
        }

        [TearDown]
        public void End()
        {
            f.Dispose();
            FactionManager.Reset();
            TurnManager.World = world;
            typeof(TurnManager).GetProperty("Active").SetValue(null, prior);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AWalkIsUnaffectedAndOnlyRealStepsWearTheFloor(bool enabled)
        {
            wear.Disabled = !enabled;
            Place(21,10); Place(22,10);
            var wall = Place(21,10,"Wall");
            var trip = Bind(f,new[] { At(20),At(21),At(22),At(21) });
            Assert.AreEqual(0,wear.Count);
            Step(f);
            Assert.AreEqual(0,wear.Count);
            Assert.AreEqual(0,trip.Cursor);
            f.Zone.RemoveEntity(wall);
            Step(f);
            var c = f.Zone.GetCell(21,10);
            c.Explored = true;
            c.IsVisible = false;
            Assert.IsNull(RoadWearPart.Disclosed(f.Zone,c));
            c.IsVisible = true;
            if (enabled) StringAssert.Contains("boot prints", CellStatusReadout.GroundLine(f.Zone,c));
            wear.Passage(trip,0);
            Assert.AreEqual(enabled?3:0,wear.Wear(At(21),0));
            Step(f); Step(f);
            Assert.True(trip.Arrived);
            Assert.AreEqual(enabled?6:0,wear.Wear(At(21),0));
            Assert.AreEqual(enabled?5:0,wear.Wear(At(21),RoadWearPart.Season));
            Assert.AreEqual(0,wear.Wear(At(21),6*RoadWearPart.Season));
            Assert.AreEqual(4,trip.LastStep.Sequence);
        }

        [Test]
        public void SharedApproachCollectsTwoTravelersButPreservesPlantingAndOwnership()
        {
            Place(21,10);
            Place(22,10,"Grass");
            Place(23,10).SetTag("Protected");
            Place(24,10).Properties["OwnerID"] = f.Player.ID;
            Place(25,10); Place(25,10,"GoldCoin");
            var first = Bind(f,new[] { At(20),At(21),At(22),At(23),At(24),At(25) });
            for (int i=0;i<5;i++) Step(f);
            Assert.True(first.Arrived);
            Assert.AreEqual(1,wear.Count);
            f.Actor = Place(20,10,"GleanersPorter");
            f.Actor.GetPart<BrainPart>().CurrentZone = f.Zone;
            Prepare(f);
            Bind(f,new[] {At(20),At(21)});
            Step(f);
            Assert.AreEqual(6,wear.Wear(At(21),0));
            Assert.AreEqual(f.Player.ID,f.Zone.GetCell(24,10).Objects.Find(e=>e.HasTag("Terrain")).GetProperty("OwnerID"));
        }

        [Test]
        public void RepeatedCrossingMakesAWaymarkWithoutOpeningOrReportingTheRoad()
        {
            var to = new Zone(WorldMap.GetAdjacentZoneID(f.Zone.ZoneID,1,0));
            f.Manager.SetActiveZone(to);
            f.Manager.SetActiveZone(f.Zone);
            int x = Zone.Width-1;
            Assert.True(f.Zone.MoveEntity(f.Actor,x,10));
            Assert.True(to.AddEntity(f.Manager.Factory.CreateEntity("Floor"),0,10));
            var there = new TravelPoint(to.ZoneID,0,10);
            var trip = Bind(f,new[] {At(x),there,At(x),there});
            var schedule = new JourneySchedulePart();
            TurnManager.World.AddPart(schedule);
            Assert.True(BusinessAction.Try(tx=>schedule.TryEnroll(f.Actor,tx)));
            var turns = Step(f);
            Assert.AreEqual(RoadSign.None,wear.Sign(there,0));
            turns.AdvanceClock(100);
            Assert.True(trip.Arrived);
            Assert.AreEqual(RoadSign.Waymark,wear.Sign(there,turns.TickCount));
            var cell = to.GetCell(0,10);
            Assert.False(cell.Explored);
            Assert.IsNull(RoadWearPart.Disclosed(to,cell));
        }

        [Test]
        public void MealLeavesEvidenceOnlyOnCommitAndAwayFromThePlayersBox()
        {
            f.Actor.AddPart(new TravelCarePart());
            var turns = TurnManager.Active;
            TradeSystem.SetDrams(f.Player,5); TradeSystem.SetDrams(f.Actor,2);
            turns.RestoreSavedState(0,true,f.Player,new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = f.Player, Energy = 1000 } });
            Bind(f,new[] { At(20),At(21) });
            var schedule = new JourneySchedulePart();
            TurnManager.World.AddPart(schedule);
            Assert.True(BusinessAction.Try(tx=>schedule.TryEnroll(f.Actor,tx)));
            var box = TravelCareTests.Offer(f.Manager,f.Zone,f.Player,f.Actor,1);
            Place(20,9).Properties["OwnerID"] = f.Player.ID;
            Place(21,10);
            f.Actor.GetStat("Hitpoints").BaseValue = 1;
            var failed = new InventoryTransaction();
            Assert.True(PorterMealCache.StageRoadMeal(f.Actor,box,f.Zone,failed));
            failed.Rollback();
            Assert.AreEqual(RoadSign.None,wear.Sign(At(21),0));
            Assert.True(BusinessAction.Try(tx=>PorterMealCache.StageRoadMeal(f.Actor,box,f.Zone,tx)));
            Assert.AreEqual(RoadSign.None,wear.Sign(At(20,9),0));
            Assert.AreEqual(RoadSign.Meal,wear.Sign(At(21),0));
            Assert.AreEqual(RoadSign.None,wear.Sign(At(21),RoadWearPart.Season));
        }

        [Test]
        public void MemorialNeedsAnActualVisibleBodyAndPermission()
        {
            Place(20,9);
            var body = Place(21,10,"CreatureCorpse");
            Assert.False(WayReportsPart.TryObserve(f.Actor,At(21),WayFinding.Fallen,body,out _));
            body.Properties["SourceID"] = "known-traveler";
            Assert.True(WayReportsPart.TryObserve(f.Actor,At(21),WayFinding.Fallen,body,out _,false));
            Assert.AreEqual(RoadSign.None,wear.Sign(At(20,9),0));
            Assert.True(WayReportsPart.TryObserve(f.Actor,At(21),WayFinding.Fallen,body,out _));
            Assert.AreEqual(RoadSign.Memorial,wear.Sign(At(20,9),0));
            Assert.IsNull(f.Player.GetPart<WayReportsPart>());
        }
    }
}
