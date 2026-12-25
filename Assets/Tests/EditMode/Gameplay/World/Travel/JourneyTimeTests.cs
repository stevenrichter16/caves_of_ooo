using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class JourneyTimeTests
    {
        TurnManager oldClock;
        Entity oldWorld;
        Zone oldZone;

        [SetUp] public void Before()
        {
            oldClock = TurnManager.Active;
            oldWorld = TurnManager.World;
            oldZone = SettlementRuntime.ActiveZone;
            TurnManager.World = null;
            FactionManager.Initialize();
        }

        [TearDown] public void After()
        {
            FactionManager.Reset();
            TurnManager.World = oldWorld;
            SettlementRuntime.ActiveZone = oldZone;
            typeof(TurnManager).GetProperty("Active").SetValue(null, oldClock);
        }

        [TestCase(false, 0, "open")]
        [TestCase(true, 0, "one lane")]
        [TestCase(false, 9, "one lane")]
        [TestCase(true, 9, "reload")]
        [TestCase(false, 0, "closed")]
        [TestCase(false, 0, "stopped")]
        public void TwoWalkersCannotKeepChoosingTheSameSidestep(bool eastFirst, int gap, string street)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            SettlementRuntime.ActiveZone = f.Zone;
            var west = f.Actor;
            var east = f.Manager.Factory.CreateEntity("Creature");
            Assert.True(f.Zone.AddEntity(east, 21, 10));
            string other = east.ID;
            TravelPoint Road(int x) => new TravelPoint(f.Zone.ZoneID, x, 10);
            void Start(Entity actor, int column, int direction)
            {
                actor.SetTag("Faction", "Villagers");
                var hp = actor.GetStat("Hitpoints");
                hp.Max = hp.BaseValue = 20;
                var brain = actor.GetPart<BrainPart>();
                brain.CurrentZone = f.Zone;
                brain.ClearGoals();
                brain.Passive = true;
                brain.Wanders = brain.WandersRandomly = false;
                var tripID = "visit." + column;
                actor.AddPart(new RoadTravelerPart {
                    WorkID = tripID, RoadID = tripID, Home = f.Zone.ZoneID,
                    Destination = f.Zone.ZoneID, Kind = RoadPurpose.Market, Started = 1
                });
                var path = Enumerable.Range(0, 7).Select(i => Road(column + i * direction)).ToArray();
                var tx = new InventoryTransaction();
                Assert.True(WorkerCalendarPart.TryReserve(actor, tripID, actor.ID, 0, int.MaxValue, tx));
                Assert.True(JourneyPart.TryBind(actor, tripID, actor.ID, path, 1, new[] { 6 }, tx));
                tx.Commit();
            }
            Start(west, 20, 1);
            Start(east, 21, -1);
            var shutters = new List<Entity>();
            if (street != "open")
                for (int x = 17; x <= 24; x++)
                {
                    Assert.True(f.Zone.AddEntity(f.Manager.Factory.CreateEntity("StoneWall"), x, 11));
                    if (street != "closed") continue;
                    var shutter = f.Manager.Factory.CreateEntity("StoneWall");
                    Assert.True(f.Zone.AddEntity(shutter, x, 9));
                    shutters.Add(shutter);
                }
            JourneyPart Trip(Entity e) => e.GetPart<JourneyPart>();
            void Act(Entity e, int now)
            {
                var trip = Trip(e);
                long before = trip.LastStep.Sequence;
                var turns = new TurnManager();
                turns.RestoreSavedState(now, false, null, new List<TurnManager.SavedTurnEntry> {
                    new TurnManager.SavedTurnEntry { Entity = e, Energy = TurnManager.ActionThreshold + 1 },
                    new TurnManager.SavedTurnEntry { Entity = f.Player, Energy = TurnManager.ActionThreshold }
                });
                Assert.AreSame(f.Player, turns.ProcessUntilPlayerTurn());
                Assert.AreEqual(before + 1, trip.LastStep.Sequence);
                Assert.AreEqual(trip.Current, trip.LastStep.Actual);
                Assert.AreNotEqual(Trip(west).Current, Trip(east).Current);
                Assert.GreaterOrEqual(trip.LastStep.Cost, TurnManager.ActionThreshold);
            }
            void Round(int now)
            {
                Act(eastFirst ? east : west, now);
                if (street == "reload" && now == 130)
                {
                    f.RoundTrip();
                    SettlementRuntime.ActiveZone = f.Zone;
                    west = f.Actor;
                    east = f.Zone.GetReadOnlyEntities().Single(e => e.ID == other);
                }
                Act(eastFirst ? west : east, now + gap);
            }
            Round(10);
            Assert.AreEqual(WalkResponse.Yield, west.GetPart<RoadTravelerPart>().Response);
            Assert.AreEqual(WalkResponse.Yield, east.GetPart<RoadTravelerPart>().Response);
            Round(130);
            Assert.AreEqual(Road(20), Trip(west).Current);
            Assert.AreEqual(Road(21), Trip(east).Current);
            int tick = 140;
            if (street == "closed")
            {
                for (; tick < 730; tick += 10) Round(tick);
                Assert.AreEqual(Road(20), Trip(west).Current);
                Assert.AreEqual(Road(21), Trip(east).Current);
                foreach (var wall in shutters) Assert.True(f.Zone.RemoveEntity(wall));
                Round(tick);
                tick += 10;
            }
            Assert.AreEqual(1, new[] { west, east }.Count(e => e.GetPart<RoadTravelerPart>().Response == WalkResponse.Reconnect),
                "One traveler committed to the detour. The other still has a clear straight route when the first steps aside.");
            if (street == "stopped")
            {
                // The first walker never takes the new step. Its old plan
                // cannot keep a healthy person waiting indefinitely.
                Act(east, 170);
                Assert.AreEqual(WalkResponse.Reconnect, east.GetPart<RoadTravelerPart>().Response);
                for (int now = 180; now <= 210; now += 10) Act(east, now);
            }
            else for (int i = 0; i < 4; i++, tick += 10) Round(tick);
            Assert.Greater(Trip(west).Current.X, Trip(east).Current.X);
            Assert.AreEqual(Road(26), Trip(west).Steps[Trip(west).RequiredVisits.Single()]);
            Assert.AreEqual(Road(15), Trip(east).Steps[Trip(east).RequiredVisits.Single()]);
            foreach (var e in new[] { west, east })
            {
                Assert.AreEqual(VisitResult.Outward, e.GetPart<RoadTravelerPart>().Result);
                Assert.AreEqual(-1, e.GetPart<RoadTravelerPart>().LastVisit);
                Assert.IsNull(e.GetPart<WayReportsPart>()?.Latest(WayFinding.Blocked));
            }
        }

        static JourneySchedulePart Enroll(Entity actor)
        {
            var clock = new JourneySchedulePart();
            TurnManager.World = new Entity { ID = "calendar", BlueprintName = "World" };
            TurnManager.World.AddPart(clock);
            var tx = new InventoryTransaction();
            Assert.True(clock.TryEnroll(actor, tx)); tx.Commit();
            Assert.False(clock.TryEnroll(actor, new InventoryTransaction()));
            return clock;
        }

        sealed class Delivery : Part, IJourneyVisit
        {
            internal Entity Parcel, Receiver;
            public bool TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx) =>
                CommercialExchange.Beside(ParentEntity, Receiver)
                && CommercialExchange.MoveExact(ParentEntity, Receiver, Parcel, tx);
        }

        [TestCase(false, false)] [TestCase(true, false)]
        [TestCase(false, true)] [TestCase(true, true)]
        public void PorterWaitsOutTheDiveAndRejoinsBeforeDelivery(bool diagonal, bool leave)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("GleanersPorter", false);
            var turns = new TurnManager();
            var zone = SettlementRuntime.ActiveZone = f.Zone;
            var worker = f.Actor;
            var player = f.Player;
            var bird = f.Manager.Factory.CreateEntity("SkySari");
            Assert.True(zone.AddEntity(bird, 26, 10));
            var brain = bird.GetPart<BrainPart>();
            brain.CurrentZone = zone;
            brain.FleeThreshold = 0;
            brain.Rng = new Random(1);
            brain.PushGoal(new KillGoal(worker));
            f.Brain.Passive = true;
            f.Brain.ClearGoals();
            var parcel = f.Manager.Factory.CreateEntity("DriedMeat");
            Assert.True(worker.GetPart<InventoryPart>().AddObject(parcel));
            Assert.True(zone.AddEntity(f.Manager.Factory.CreateEntity("Merchant"), 20, 11));
            var awning = f.Manager.Factory.CreateEntity("CampAwning");
            awning.AddPart(new InstallablePart { State = InstallablePart.Installed });
            Assert.True(zone.AddEntity(awning, diagonal ? 23 : 21, 8));
            TravelPoint P(int x, int y = 10) => new TravelPoint(zone.ZoneID, x, y);
            var trip = JourneyBindingTests.Bind(f, new[] { P(20), P(21), P(22) }, new[] { 1 });
            Enroll(worker);
            // A full round in the same order each time. The porter gets a
            // second action after dodging, just before the bird comes down.
            turns.RestoreSavedState(0, false, null, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = worker, Energy = 1002 },
                new TurnManager.SavedTurnEntry { Entity = bird, Energy = 1001 },
                new TurnManager.SavedTurnEntry { Entity = player, Energy = 1000 }
            });
            void Round()
            {
                turns.EndTurn(player, zone);
                Assert.AreSame(player, turns.ProcessUntilPlayerTurn());
            }
            Assert.AreSame(player, turns.ProcessUntilPlayerTurn());
            Assert.AreEqual(1, trip.PendingVisit);
            Assert.True(bird.GetPart<StoopPart>().Shadows(zone, 21, 10));
            int health = worker.GetStatValue("Hitpoints");
            Round();
            Assert.AreEqual(2, turns.GetEnergy(worker));
            var refuge = P(diagonal ? 22 : 21, 9);
            Assert.AreSame(zone.GetCell(refuge.X, refuge.Y), zone.GetEntityCell(worker));
            Assert.AreEqual(1, bird.GetPart<StoopPart>().Countdown);
            Assert.AreEqual(1, trip.LastStep.Sequence, "The dodge spent the action.");

            var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("flight", "porter",
                f.Manager, turns, player, world: TurnManager.World));
            TurnManager.World = state.World;
            zone = SettlementRuntime.ActiveZone = state.ZoneManager.ActiveZone;
            turns = state.TurnManager;
            player = state.Player;
            worker = state.World.GetPart<JourneySchedulePart>().Workers.Single();
            trip = worker.GetPart<JourneyPart>();
            bird = zone.GetReadOnlyEntitiesWithPart<StoopPart>().Single();
            Assert.AreSame(worker, bird.GetPart<StoopPart>().Quarry);
            string parcelID = parcel.ID;
            parcel = worker.GetPart<InventoryPart>().Objects.Single(item => item.ID == parcelID);
            var receiver = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Merchant");
            worker.AddPart(new Delivery { Receiver = receiver, Parcel = parcel });
            if (leave)
            {
                var away = new Zone("Overworld.1.0.0");
                Assert.True(zone.TryTransferEntityTo(player, away, 2, 2));
                turns.LeaveActiveZone(worker);
                turns.LeaveActiveZone(bird);
                state.ZoneManager.SetActiveZone(away);
                SettlementRuntime.ActiveZone = away;
            }
            else
            {
                Round();
                Assert.False(bird.GetPart<StoopPart>().IsAloft);
                Assert.AreEqual(refuge, trip.LastStep.Actual, "Wait under cover through the strike.");
                Assert.AreEqual(health, worker.GetStatValue("Hitpoints"));
                Assert.AreEqual(2, turns.GetEnergy(worker));
                turns.RemoveEntity(bird);
                Assert.True(zone.RemoveEntity(bird));
            }
            void Work()
            {
                if (leave) turns.AdvanceClock(10);
                else Round();
                Assert.AreEqual(2, leave ? trip.RemainingEnergy : turns.GetEnergy(worker));
            }
            if (diagonal)
            {
                Work();
                Assert.True(TravelPlanner.AreNeighbors(trip.LastStep.Actual.Value, P(21)), "One paid step around the corner.");
                Assert.AreEqual(1, trip.PendingVisit);
                Assert.AreSame(worker, parcel.GetPart<PhysicsPart>().InInventory);
            }
            Work();
            Assert.AreEqual(P(21), trip.LastStep.Actual);
            Assert.AreEqual(1, trip.PendingVisit);
            Assert.AreSame(worker, parcel.GetPart<PhysicsPart>().InInventory);
            Work();
            Assert.AreEqual(JourneyOutcome.Visited, trip.LastStep.Outcome);
            Assert.AreSame(receiver, parcel.GetPart<PhysicsPart>().InInventory);
            Work();
            Assert.True(trip.Arrived);
        }

        [TestCase("tick")] [TestCase("rest")] [TestCase("map")]
        [TestCase("partition")] [TestCase("save")] [TestCase("present")]
        public void WorkerKeepsSixOpportunitiesThroughDawnWithoutPlayerAutopilot(string mode)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            var turns = TurnManager.Active;
            int start = WorldClock.DayLengthTicks - 31;
            var player = f.Player;
            var actor = f.Actor;
            var manager = f.Manager;
            turns.RestoreSavedState(start, true, player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = player, Energy = 1000 } });
            var trip = JourneyBindingTests.Bind(f, Enumerable.Range(20, 10)
                .Select(x => new TravelPoint(f.Zone.ZoneID, x, 10)).ToArray());
            var schedule = Enroll(actor);
            turns.EnterActiveZone(actor, f.Zone);
            var here = f.Zone;
            if (mode != "present")
            {
                here = new Zone(mode == "map" ? WorldMap.WorldMapZoneID : "Overworld.1.0.0");
                Assert.True(f.Zone.TryTransferEntityTo(player, here, 2, 2));
                turns.LeaveActiveZone(actor);
                manager.SetActiveZone(here);
            }
            SettlementRuntime.ActiveZone = here;
            if (mode == "tick") for (int i = 0; i < 60; i++) turns.Tick();
            else if (mode == "map")
            {
                player.AddPart(new WorldMapTravelCostPart { WorldMapStepTurns = 10 });
                for (int i = 0; i < 6; i++)
                    Assert.True(MovementSystem.TryMoveChecked(player, here, 1, 0, () => true));
            }
            else if (mode == "rest")
                Assert.True(RestSystem.TryRest(player, here, "wayhouse", out string refusal), refusal);
            else if (mode == "save")
            {
                turns.AdvanceClock(29);
                var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("journey", "elapsed", manager,
                    turns, player, world: TurnManager.World));
                player = state.Player; manager = state.ZoneManager; turns = state.TurnManager;
                TurnManager.World = state.World;
                SettlementRuntime.ActiveZone = manager.ActiveZone;
                schedule = state.World.GetPart<JourneySchedulePart>();
                actor = schedule.Workers.Single();
                trip = actor.GetPart<JourneyPart>();
                Assert.AreEqual(900, trip.RemainingEnergy); Assert.AreEqual(2, trip.Cursor);
                turns.AdvanceClock(31);
            }
            else if (mode == "partition")
                foreach (int n in new[] { 1, 8, 4, 17, 1, 1, 28 }) turns.AdvanceClock(n);
            else turns.AdvanceClock(60);
            Assert.AreEqual(start + 60, turns.TickCount);
            Assert.AreSame(player, turns.CurrentActor); Assert.True(turns.WaitingForInput);
            Assert.AreEqual(mode == "tick" ? 7000 : 1000, turns.GetEnergy(player));
            Assert.AreEqual(6, trip.Cursor, trip.LastStep.Outcome.ToString());
            Assert.AreEqual(6, trip.LastStep.Sequence);
            Assert.AreEqual(26, actor.SpatialZone.GetEntityCell(actor).X);
            Assert.AreEqual(0, turns.IsRegistered(actor) ? turns.GetEnergy(actor) : trip.RemainingEnergy);
            Assert.AreEqual(mode == "present", turns.IsRegistered(actor));
        }

        [TestCase(false, false)] [TestCase(true, false)]
        [TestCase(false, true)] [TestCase(true, true)]
        public void SharedLandingHasOneWinnerIndependentOfRegistration(bool reverse, bool save)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            var rival = f.Manager.Factory.CreateEntity("Creature");
            Assert.True(f.Zone.AddEntity(rival, 22, 10));
            rival.Statistics["Hitpoints"] = new Stat { Owner = rival, Name = "Hitpoints", BaseValue = 100, Max = 100 };
            var brain = rival.GetPart<BrainPart>();
            brain.CurrentZone = f.Zone; brain.Passive = true; brain.ClearGoals();
            TravelPoint P(int x) => new TravelPoint(f.Zone.ZoneID, x, 10);
            JourneyBindingTests.Bind(f, new[] { P(20), P(21) });
            var book = new InventoryTransaction();
            Assert.True(WorkerCalendarPart.TryReserve(rival, "another", "owner", 0, int.MaxValue, book));
            Assert.True(JourneyPart.TryBind(rival, "another", "owner", new[] { P(22), P(21) }, 1, null, book));
            book.Commit();
            var clock = TurnManager.Active;
            var next = new Zone("Overworld.1.0.0");
            Assert.True(f.Zone.TryTransferEntityTo(f.Player, next, 2, 2));
            f.Manager.SetActiveZone(next);
            var list = Enroll(reverse ? rival : f.Actor);
            var add = new InventoryTransaction();
            Assert.True(list.TryEnroll(reverse ? f.Actor : rival, add)); add.Commit();
            clock.RestoreSavedState(0, true, f.Player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = f.Player, Energy = 1000 } });
            clock.AdvanceClock(9);
            if (save)
            {
                var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("two", "race", f.Manager,
                    clock, f.Player, world: TurnManager.World));
                TurnManager.World = state.World;
                list = state.World.GetPart<JourneySchedulePart>();
                clock = state.TurnManager;
            }
            clock.AdvanceClock(1);
            var winner = list.Workers.Single(w => w.GetPart<JourneyPart>().Cursor == 1);
            Assert.AreEqual("another", winner.GetPart<JourneyPart>().WorkID);
            foreach (var w in list.Workers)
            {
                var walk = w.GetPart<JourneyPart>();
                Assert.AreEqual(0, walk.RemainingEnergy);
                Assert.AreEqual(1, walk.LastStep.Sequence);
                Assert.AreEqual(w == winner ? 21 : 20, walk.Current.X);
            }
        }

        [Test] public void CrossIntoThePlayersZoneWithoutASecondGrant()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            var here = new Zone("Overworld.1.0.0");
            Assert.True(f.Zone.MoveEntity(f.Actor, Zone.Width - 1, 10));
            Assert.True(f.Zone.TryTransferEntityTo(f.Player, here, 2, 2));
            f.Manager.SetActiveZone(here);
            var trip = JourneyBindingTests.Bind(f, new[]
            {
                new TravelPoint(f.Zone.ZoneID, Zone.Width - 1, 10),
                new TravelPoint(here.ZoneID, 0, 10), new TravelPoint(here.ZoneID, 1, 10)
            });
            var turns = TurnManager.Active;
            Enroll(f.Actor);
            for (int i = 0; i < 10; i++) turns.Tick();
            Assert.AreSame(here, f.Actor.SpatialZone); Assert.True(turns.IsRegistered(f.Actor));
            Assert.AreEqual(1, trip.LastStep.Sequence);
            Assert.AreEqual(0, turns.GetEnergy(f.Actor)); Assert.False(trip.HasStoredEnergy);
            turns.AdvanceClock(10);
            Assert.AreEqual(2, trip.Cursor); Assert.AreEqual(0, turns.GetEnergy(f.Actor));
        }

        [Test] public void TimedRepairExpiresExactlyDuringAWaitingTravelersShift()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            var here = new Zone("Overworld.13.7.0");
            Assert.True(f.Zone.TryTransferEntityTo(f.Player, here, 2, 2));
            f.Manager.SetActiveZone(here);
            SettlementRuntime.ActiveZone = here;
            var town = f.Manager.SettlementManager.GetOrCreateSettlement(here.ZoneID,
                new PointOfInterest(POIType.Village, "Tine", "Palimpsest", 2));
            var site = town.GetSite("Weir");
            site.Stage = RepairStage.TemporarilyPurified; site.RelapseAtTurn = 11;
            var trip = JourneyBindingTests.Bind(f, new[] { new TravelPoint(f.Zone.ZoneID, 20, 10) });
            Enroll(f.Actor);
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(RepairStage.TemporarilyPurified, site.Stage);
            TurnManager.Active.AdvanceClock(1);
            Assert.AreEqual(RepairStage.Fouled, site.Stage);
            Assert.AreEqual(1, trip.LastStep.Sequence);
        }

        [Test] public void NestedElapsedTimeCannotChargeASecondTurn()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            var trip = JourneyBindingTests.Bind(f, new[]
            {
                new TravelPoint(f.Zone.ZoneID, 20, 10), new TravelPoint(f.Zone.ZoneID, 21, 10)
            });
            var turns = TurnManager.Active;
            turns.EnterActiveZone(f.Actor, f.Zone);
            var probe = new RecursiveTime();
            f.Actor.AddPart(probe);
            Enroll(f.Actor);
            turns.AdvanceClock(10);
            Assert.AreEqual(1, probe.Calls); Assert.AreEqual(10, turns.TickCount);
            Assert.AreEqual(1, trip.Cursor); Assert.AreEqual(0, turns.GetEnergy(f.Actor));
        }

        sealed class RecursiveTime : Part
        {
            internal int Calls;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeginTakeAction" && ++Calls == 1) TurnManager.Active.AdvanceClock(35);
                return true;
            }
        }
    }
}
