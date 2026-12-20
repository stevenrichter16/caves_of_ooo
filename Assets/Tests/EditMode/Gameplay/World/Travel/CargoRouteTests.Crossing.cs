using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CargoRouteTests
    {
        OverworldZoneManager map;
        Entity hauler, shell, support;
        Zone east;
        JourneyPart Trip => hauler.GetPart<JourneyPart>();
        CargoRoutePart Route => hauler.GetPart<CargoRoutePart>();
        JourneySchedulePart Schedule => TurnManager.World.GetPart<JourneySchedulePart>();

        void BeginHaul(bool sled, bool active = false)
        {
            map = OverworldZoneManager.CreateDetached(Factory, 64);
            east = new Zone("Overworld.1.0.0");
            map.SetActiveZone(east);
            Zone = new Zone("Overworld.0.0.0");
            map.SetActiveZone(Zone);
            hauler = Place("GleanersPorter", 79, 10);
            shell = Place("FreightBox", 78, 10);
            support = sled ? Link(shell, 78, 10) : null;
            var parcel = Factory.CreateEntity("KnotflaxCord");
            Assert.True(shell.GetPart<ContainerPart>().AddItem(parcel, hauler));
            var here = active ? Zone : new Zone("Overworld.0.0.1");
            Assert.True(Actor.SpatialZone.TryTransferEntityTo(Actor, here, 2, 2));
            map.SetActiveZone(here);
            SettlementRuntime.ActiveZone = here;
            Clock.RestoreSavedState(0, true, Actor, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = 1000 } });
            TurnManager.World = new Entity { ID = "cargo-world" };
            TurnManager.World.AddPart(new JourneySchedulePart());
            Enroll("a", hauler, shell, new CargoPose(P(81,10), P(80,10)));
            if (active) Clock.EnterActiveZone(hauler, Zone);
            NextAction();
            Assert.True(Route.Gripped);
            Assert.AreEqual(0, Trip.Cursor);
            NextAction();
            Assert.AreEqual(0, Route.EffortAt);
            Assert.AreEqual(0, Trip.Cursor);
            Assert.AreSame(Zone, hauler.SpatialZone);
        }

        void Enroll(string key, Entity worker, Entity box, CargoPose counter)
        {
            var source = worker.SpatialZone;
            worker.GetPart<BrainPart>().CurrentZone = source;
            worker.GetPart<BrainPart>().ClearGoals();
            var start = CargoRoutePlanner.Point(source.GetEntityCell(worker));
            var plan = CargoRoutePlanner.Plan(map, map.CachedZones.Keys, worker, box, start, counter);
            Assert.NotNull(plan);
            var tx = new InventoryTransaction();
            try
            {
                Assert.True(WorkerCalendarPart.TryReserve(worker, key, "local", WorldClock.CurrentTick, 20000, tx));
                Assert.True(JourneyPart.TryBind(worker, key, "local", plan.Steps, 1, null, tx));
                Assert.True(CargoRoutePart.Attach(worker, box, plan, tx));
                Assert.True(Schedule.TryEnroll(worker, tx));
                tx.Commit();
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }

        void NextAction()
        {
            var sequence = Trip.LastStep.Sequence;
            for (int i = 0; i < 150 && Trip.LastStep.Sequence == sequence; i++) Clock.AdvanceClock(1);
            Assert.AreEqual(sequence+1, Trip.LastStep.Sequence);
            Assert.AreSame(Actor, Clock.CurrentActor);
            Assert.True(Clock.WaitingForInput);
        }

        void ContinueHaul()
        {
            var snapshot = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("cargo", "effort", map,
                Clock, Actor, world: TurnManager.World));
            Clock = snapshot.TurnManager;
            TurnManager.World = snapshot.World;
            map = snapshot.ZoneManager;
            SettlementRuntime.ActiveZone = map.ActiveZone;
            Actor = snapshot.Player;
            Zone = map.CachedZones[Zone.ZoneID];
            east = map.CachedZones[east.ZoneID];
            hauler = Schedule.Workers.Single(w => w.GetPart<JourneyPart>().WorkID == "a");
            shell = Route.Box; support = Route.Support;
        }

        sealed class MotionProbe : Part
        {
            public int After, Entered;
            internal Func<bool> Before, Coherent;
            internal bool Broken;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeforeMove" && Before != null) return Before();
                if (e.ID == "AfterMove") After++;
                if (e.ID == "EntityEnteredCell") Entered++;
                if ((e.ID == "AfterMove" || e.ID == "EntityEnteredCell") && Coherent?.Invoke() == false) Broken = true;
                return true;
            }
        }

        [TestCase(false, false)] [TestCase(false, true)]
        [TestCase(true, false)] [TestCase(true, true)]
        public void TwoPaidEffortsCrossOnceAfterContinueAndReturnWithTheSameGoods(bool sled, bool active)
        {
            BeginHaul(sled, active);
            var energy = active ? Clock.GetEnergy(hauler) : Trip.RemainingEnergy;
            string itemID = shell.GetPart<ContainerPart>().Contents.Single().ID;
            ContinueHaul();
            Assert.AreEqual(energy, active ? Clock.GetEnergy(hauler) : Trip.RemainingEnergy);
            Assert.AreEqual(0, Route.EffortAt);
            Assert.True(Route.Gripped);
            Assert.AreSame(shell, DragSystem.GetDragged(hauler));
            var footing = Factory.CreateEntity("Grass");
            footing.AddPart(new WalkingFootingPart { ExtraStepEnergy = 300 });
            Assert.True(east.AddEntity(footing, 1, 10));
            bool Coherent() => east.GetEntityCell(hauler) == east.GetCell(1,10)
                && east.GetEntityCell(shell) == east.GetCell(0,10)
                && hauler.GetPart<BrainPart>().CurrentZone == east
                && DragSystem.GetDragged(hauler) == shell && DragSystem.GetDragger(shell) == hauler
                && Trip.Cursor == 2 && (!sled || CargoSledSupport.Paired(shell, support));
            MotionProbe Watch(Entity target)
            {
                var probe = new MotionProbe { Coherent = Coherent };
                target.AddPart(probe);
                return probe;
            }
            var probes = new[] { hauler, shell, support }.Where(e => e != null).Select(Watch).ToArray();
            var floor = Watch(footing);
            NextAction();
            Assert.AreEqual(2, Trip.Cursor, Trip.LastStep.Outcome.ToString());
            Assert.True(Coherent());
            Assert.AreEqual(1, floor.Entered);
            Assert.False(floor.Broken);
            foreach (var probe in probes) { Assert.AreEqual(1, probe.After); Assert.False(probe.Broken); }
            Assert.AreEqual(1300, Trip.LastStep.Cost);
            Assert.Less(Trip.RemainingEnergy, 0);
            Assert.False(Clock.IsRegistered(hauler));
            Assert.AreEqual(-1, Route.EffortAt);
            var balance = Trip.RemainingEnergy;
            var here = map.ActiveZone;
            Assert.True(here.TryTransferEntityTo(Actor, east, 2, 2));
            map.SetActiveZone(east);
            SettlementRuntime.ActiveZone = east;
            Clock.EnterActiveZone(hauler, east);
            Assert.AreEqual(balance, Clock.GetEnergy(hauler));
            NextAction();
            Assert.False(DragSystem.IsDragging(hauler));
            Assert.True(Route.ParkedAtCounter);
            Assert.AreEqual(1, floor.Entered);
            for (int i = 0; i < 32 && (!Trip.Arrived || Route.Gripped); i++) NextAction();
            Assert.True(Trip.Arrived, Trip.LastStep.Outcome.ToString());
            Assert.False(Route.Gripped);
            Assert.AreSame(Zone.GetCell(79,10), Zone.GetEntityCell(hauler));
            Assert.AreSame(Zone.GetCell(78,10), Zone.GetEntityCell(shell));
            var lot = shell.GetPart<ContainerPart>().Contents.Single();
            Assert.AreEqual(itemID, lot.ID);
            Assert.AreSame(shell, lot.GetPart<PhysicsPart>().InInventory);
            Assert.False(map.WorldMap.Visited.Cast<bool>().Any(v => v));
        }

        [TestCase("late-worker")] [TestCase("late-box")] [TestCase("sled-veto")]
        [TestCase("grip")] [TestCase("injury")] [TestCase("shove")]
        public void ARealInterruptionKeepsSpentEnergyWithoutPublishingAPartialGroup(string reason)
        {
            BeginHaul(true);
            var obstruction = Factory.CreateEntity("Villager");
            var hook = new MotionProbe { Before = () =>
            {
                if (reason == "sled-veto") return false;
                if (reason.StartsWith("late-")) east.AddEntity(obstruction, reason == "late-box" ? 0 : 1, 10);
                return true;
            }};
            support.AddPart(hook);
            if (reason == "grip") Assert.True(DragSystem.Release(hauler));
            if (reason == "injury") hauler.GetStat("Strength").Penalty = 15;
            if (reason == "shove") Assert.True(MovementSystem.ForceMoveTo(hauler, Zone, 79, 11));
            var actual = Zone.GetEntityCell(hauler);
            var cargo = Zone.GetEntityCell(shell);
            int published = hook.After;
            NextAction();
            Assert.AreEqual(3, Trip.LastStep.Sequence);
            Assert.AreEqual(0, Trip.Cursor);
            Assert.AreEqual(0, Route.EffortAt);
            Assert.AreEqual(1000, Trip.LastStep.Cost);
            Assert.AreSame(actual, Zone.GetEntityCell(hauler));
            Assert.AreSame(cargo, Zone.GetEntityCell(shell));
            Assert.AreSame(cargo, Zone.GetEntityCell(support));
            Assert.AreEqual(published, hook.After);
            Assert.Null(east.GetEntityCell(shell));
            if (reason.StartsWith("late-") || reason == "sled-veto")
            {
                hook.Before = null;
                if (reason.StartsWith("late-")) Assert.True(east.RemoveEntity(obstruction));
                NextAction();
                Assert.AreEqual(2, Trip.Cursor);
                Assert.True(CargoSledSupport.Paired(shell, support));
            }
        }

        [TestCase(false, false)] [TestCase(true, false)]
        [TestCase(false, true)] [TestCase(true, true)]
        public void ACompetingLocalHaulCannotTakeAnAlreadyClaimedArrival(bool reverse, bool save)
        {
            BeginHaul(false);
            var other = Factory.CreateEntity("GleanersPorter");
            var otherBox = Factory.CreateEntity("FreightBox");
            Assert.True(east.AddEntity(other, 2, 10));
            Assert.True(east.AddEntity(otherBox, 3, 10));
            Assert.True(otherBox.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("KnotflaxCord"), other));
            Enroll("b", other, otherBox, new CargoPose(P(81, 10), P(82, 10)));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(other, otherBox, east));
            other.GetPart<CargoRoutePart>().Gripped = true;
            var rival = other.GetPart<JourneyPart>();
            rival.HasStoredEnergy = true;
            rival.RemainingEnergy = Trip.RemainingEnergy;
            Assert.AreEqual(Clock.GetSpeed(hauler), Clock.GetSpeed(other));
            if (reverse) Schedule.Workers.Reverse();
            if (save)
            {
                ContinueHaul();
                other = Schedule.Workers.Single(e => e != hauler);
                rival = other.GetPart<JourneyPart>();
            }
            NextAction();
            Assert.AreSame(east.GetCell(1, 10), east.GetEntityCell(hauler));
            Assert.AreSame(east.GetCell(2, 10), east.GetEntityCell(other));
            Assert.AreEqual(2, Trip.Cursor);
            Assert.AreEqual(0, rival.Cursor);
            Assert.AreEqual(JourneyOutcome.Blocked, rival.LastStep.Outcome);
            Assert.AreEqual(Trip.RemainingEnergy, rival.RemainingEnergy);
        }
    }
}
