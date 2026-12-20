using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAppointmentTests;
using static CavesOfOoo.Tests.RoadWardenHiringTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenDispatchTests
    {
        TurnManager old;
        Entity world;
        Zone previous;
        [SetUp] public void Start()
        {
            old = TurnManager.Active;
            world = TurnManager.World;
            previous = SettlementRuntime.ActiveZone;
            TurnManager.World = null;
            FactionManager.Initialize();
        }
        [TearDown] public void Stop()
        {
            FactionManager.Reset();
            TurnManager.World = world;
            SettlementRuntime.ActiveZone = previous;
            typeof(TurnManager).GetProperty("Active").SetValue(null, old);
        }

        internal static Zone BookSeam(Yard y, bool walking = false, int extent = 1)
        {
            var f = y.F;
            var z = f.Zone;
            var post = new Zone(WorldMap.GetAdjacentZoneID(z.ZoneID, 1, 0));
            f.Manager.SetActiveZone(post);
            f.Manager.SetActiveZone(z);
            SettlementRuntime.ActiveZone = z;
            Assert.True(z.MoveEntity(y.Worker, Zone.Width - 1, 10));
            y.Worker.GetStat("Speed").BaseValue = 250;
            var trail = new List<Cell> { post.GetCell(1, 10) };
            for (int x = 2; x <= Math.Max(extent, walking ? 2 : 1); x++) trail.Add(post.GetCell(x, 10));
            Assert.True(PatrolArea.TryBind("border", 2, post, y.Worker, trail,
                post.GetCell(1, 11), post.GetCell(1, 9), out y.Area));
            y.Hours = new ShiftWindow(20, 36);
            TurnManager.Active.RestoreSavedState(0, true, f.Player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = f.Player, Energy = 1000 } });
            TurnManager.World = new Entity { ID = "calendar", BlueprintName = "World" };
            TurnManager.World.AddPart(new JourneySchedulePart());
            y.Board.ParentEntity.AddPart(new WatchDispatchPart { Calendar = TurnManager.World });
            var payer = Sponsor(y);
            var quote = y.Board.Quote("watch", Yard.Slot, y.Worker, y.Area, y.Hours, 0, 24, 4, Share(payer, 6, y.Hours));
            Assert.True(Hire(quote));
            Assert.AreEqual(4, y.Board.Find("watch").Journey.Checkpoint);
            return post;
        }

        internal static Zone Leave(Yard y, bool map)
        {
            var away = new Zone(map ? WorldMap.WorldMapZoneID : WorldMap.GetAdjacentZoneID(y.F.Zone.ZoneID, 0, 1));
            Assert.True(y.F.Zone.TryTransferEntityTo(y.F.Player, away, 2, 2));
            TurnManager.Active.LeaveActiveZone(y.Worker);
            y.F.Manager.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            return away;
        }

        internal static void Resume(Yard y, int shiftStart = 20)
        {
            string home = y.F.Zone.ZoneID;
            var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("border", "seam", y.F.Manager,
                TurnManager.Active, y.F.Player, world: TurnManager.World));
            y.F.Player = state.Player;
            y.F.Manager = state.ZoneManager;
            y.F.Zone = state.ZoneManager.CachedZones[home];
            y.F.Actor = y.Board.Scheduled(shiftStart).Funding.Worker;
            TurnManager.World = state.World;
            SettlementRuntime.ActiveZone = y.F.Manager.ActiveZone;
        }

        [TestCase("tick")]
        [TestCase("rest")]
        [TestCase("map")]
        [TestCase("present")]
        [TestCase("depart")]
        [TestCase("save")]
        [TestCase("same-band")]
        public void OneCheckedShiftAndPhysicalReleaseUnderEachClockPartition(string mode)
        {
            using var y = new Yard(false);
            var post = BookSeam(y);
            var turns = TurnManager.Active;
            if (mode == "depart" || mode == "present") turns.EnterActiveZone(y.Worker, y.F.Zone);
            if (mode == "depart") turns.AdvanceClock(3);
            var here = mode == "present" ? y.F.Zone : Leave(y, mode == "map");
            if (mode == "tick") for (int i = 0; i < 60; i++) turns.Tick();
            else if (mode == "map")
            {
                y.F.Player.AddPart(new WorldMapTravelCostPart { WorldMapStepTurns = 10 });
                for (int i = 0; i < 6; i++) Assert.True(MovementSystem.TryMoveChecked(y.F.Player, here, 1, 0, () => true));
            }
            else if (mode == "rest") Assert.True(RestSystem.TryRest(y.F.Player, here, "wayhouse", out string why), why);
            else if (mode == "same-band") turns.AdvanceClock(WorldClock.DayLengthTicks + 60);
            else
            {
                turns.AdvanceClock(27 - turns.TickCount);
                Assert.AreSame(post, y.Worker.SpatialZone);
                Assert.AreEqual(750, y.Worker.GetPart<JourneyPart>().RemainingEnergy);
                Assert.True(y.Board.Find("watch").Serving);
                if (mode == "save")
                {
                    Resume(y);
                    turns = TurnManager.Active;
                    Assert.AreEqual(27, turns.TickCount);
                    Assert.AreEqual(750, y.Worker.GetPart<JourneyPart>().RemainingEnergy);
                }
                turns.AdvanceClock(33);
            }
            var opening = y.Board.Find("watch");
            Assert.AreEqual(20, opening.CheckedInAt);
            Assert.AreEqual(16, opening.ServiceTicks);
            Assert.AreEqual(6, opening.Funding.Earned);
            Assert.AreEqual(6, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(4, TradeSystem.GetDrams(opening.Funding.Payer));
            Assert.AreSame(y.F.Zone, y.Worker.SpatialZone);
            Assert.AreEqual((Zone.Width - 1, 10), y.F.Zone.GetEntityPosition(y.Worker));
            Assert.True(opening.Journey.Returned);
            Assert.False(y.Worker.HasPart<JourneyPart>());
            Assert.False(WorkerCalendarPart.Holds(y.Worker, "watch", "yard"));
            Assert.IsEmpty(TurnManager.World.GetPart<JourneySchedulePart>().Workers);
        }

        [Test]
        public void BlockedLandingMissesCheckInRefundsAndCannotReleaseAtTheBorder()
        {
            using var y = new Yard(false);
            var post = BookSeam(y);
            Leave(y, false);
            TurnManager.Active.AdvanceClock(1);
            var path = y.Board.Find("watch").Journey.Path;
            var landing = path.First(p => p.ZoneID == post.ZoneID);
            var block = new Entity { BlueprintName = "Crate", ID = "boulder" };
            block.AddPart(new PhysicsPart { Solid = true });
            Assert.True(post.AddEntity(block, landing.X, landing.Y));
            TurnManager.Active.AdvanceClock(36);
            var opening = y.Board.Find("watch");
            Assert.True(opening.Funding.Closed);
            Assert.AreEqual(-1, opening.CheckedInAt);
            Assert.AreEqual(0, opening.ServiceTicks);
            Assert.AreEqual(0, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(10, TradeSystem.GetDrams(opening.Funding.Payer));
            Assert.AreSame(y.F.Zone, y.Worker.SpatialZone);
            Assert.True(WorkerCalendarPart.Holds(y.Worker, "watch", "yard"));
            Assert.True(post.RemoveEntity(block));
            TurnManager.Active.AdvanceClock(80);
            Assert.True(opening.Journey.Returned);
            Assert.False(WorkerCalendarPart.Holds(y.Worker, "watch", "yard"));
        }

        [TestCase("accepted")]
        [TestCase("revoked")]
        [TestCase("changed")]
        public void ContinueReviewsOnlyExplicitDailyAuthority(string result)
        {
            using var y = new Yard(false);
            var customer = Sponsor(y);
            var desk = RoadWardenDeskTests.Desk(y, customer);
            TurnManager.World = new Entity { ID = "calendar", BlueprintName = "World" };
            TurnManager.World.AddPart(new JourneySchedulePart());
            y.Board.ParentEntity.AddPart(new WatchDispatchPart { Calendar = TurnManager.World });
            var tx = new InventoryTransaction();
            Assert.True(desk.Sign(desk.Propose(customer, false, true), customer, tx));
            tx.Commit();
            Leave(y, false);
            TurnManager.Active.AdvanceClock(270);
            Assert.True(y.Board.Scheduled(100).Journey.Returned);
            Resume(y, 100);
            var first = y.Board.Scheduled(100);
            customer = first.Funding.Payer;
            Assert.AreEqual(6, first.Funding.Earned);
            Assert.AreEqual(8, TradeSystem.GetDrams(customer));
            if (result == "revoked") customer.GetPart<WatchRenewalPart>().Grant.Revoked = true;
            if (result == "changed") y.Board.ParentEntity.GetPart<WatchDeskPart>().Wage++;
            TurnManager.Active.AdvanceClock(12000);
            bool accepted = result == "accepted";
            Assert.AreEqual(accepted, y.Board.Scheduled(12100) != null);
            Assert.AreEqual(accepted ? 12 : 6, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(accepted ? 2 : 8, TradeSystem.GetDrams(customer));
            Assert.IsEmpty(TurnManager.World.GetPart<JourneySchedulePart>().Workers);
        }

        [Test]
        public void OffscreenPatrolWalksTheAssignedSectionThenRejoinsForRest()
        {
            using var y = new Yard(false);
            var post = BookSeam(y, true);
            Leave(y, false);
            TurnManager.Active.AdvanceClock(20);
            Assert.AreSame(y.Area.Visit(post, 1), post.GetEntityCell(y.Worker));
            Assert.True(y.Board.Find("watch").Serving);
            TurnManager.Active.AdvanceClock(60);
            Assert.AreEqual(16, y.Board.Find("watch").ServiceTicks);
            Assert.True(y.Board.Find("watch").Journey.Returned);
        }
    }
}
