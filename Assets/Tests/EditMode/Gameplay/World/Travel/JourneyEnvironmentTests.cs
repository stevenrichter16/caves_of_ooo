using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class JourneyEnvironmentTests
    {
        TurnManager oldManager;
        Entity oldWorld;
        Zone oldZone;

        [SetUp] public void Setup()
        {
            oldManager = TurnManager.Active;
            oldWorld = TurnManager.World;
            oldZone = SettlementRuntime.ActiveZone;
            TurnManager.World = null;
            FactionManager.Initialize();
            GasRegistry.Initialize(@"{ ""Gases"":[
              { ""Id"":""test-vapor"", ""DisplayName"":""poison vapor"", ""GasType"":""Poison"",
                ""DefaultDensity"":100, ""DefaultLevel"":1, ""BehaviorKind"":""Poison"" },
              { ""Id"":""test-cold"", ""GasType"":""Cryo"", ""BehaviorKind"":""Cryo"" } ] }");
        }

        [TearDown] public void Cleanup()
        {
            GasRegistry.ResetForTests();
            GasSystem.SetRngForTests(null);
            GasPoisonPart.TestRng = null;
            FactionManager.Reset();
            TurnManager.World = oldWorld;
            SettlementRuntime.ActiveZone = oldZone;
            typeof(TurnManager).GetProperty("Active").SetValue(null, oldManager);
        }

        // Keep both bodies still and expose them to the very same square.
        static Entity Pair(FirstHourAmbushSaveTests.Fixture f, bool here, bool reverse = false)
        {
            JourneyBindingTests.Prepare(f);
            var turns = TurnManager.Active;
            turns.RestoreSavedState(0, true, f.Player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = f.Player, Energy = 1000 } });
            var path = new[] { new TravelPoint(f.Zone.ZoneID, 20, 10) };
            JourneyBindingTests.Bind(f, path);
            var other = f.Manager.Factory.CreateEntity("Creature");
            Assert.True(f.Zone.AddEntity(other, 20, 10));
            var brain = other.GetPart<BrainPart>();
            brain.CurrentZone = f.Zone;
            brain.Passive = true;
            brain.ClearGoals();
            other.Statistics["Hitpoints"] = new Stat { Owner = other, Name = "Hitpoints", BaseValue = 100, Max = 100 };
            var tx = new InventoryTransaction();
            Assert.True(WorkerCalendarPart.TryReserve(other, "second", "owner", 0, int.MaxValue, tx));
            Assert.True(JourneyPart.TryBind(other, "second", "owner", path, 1, null, tx));
            var schedule = new JourneySchedulePart();
            TurnManager.World = new Entity { ID = "environment", BlueprintName = "World" };
            TurnManager.World.AddPart(new GasSystemPart());
            TurnManager.World.AddPart(schedule);
            Assert.True(schedule.TryEnroll(reverse ? other : f.Actor, tx));
            Assert.True(schedule.TryEnroll(reverse ? f.Actor : other, tx));
            tx.Commit();
            if (!here)
            {
                var away = new Zone("Overworld.1.0.0");
                Assert.True(f.Zone.TryTransferEntityTo(f.Player, away, 2, 2));
                f.Manager.SetActiveZone(away);
            }
            else
            {
                turns.EnterActiveZone(f.Actor, f.Zone);
                turns.EnterActiveZone(other, f.Zone);
            }
            SettlementRuntime.ActiveZone = f.Manager.ActiveZone;
            Assert.True(f.Actor.ApplyEffect(new BleedingEffect(100, "1d2"), null, f.Zone));
            MessageLog.Clear();
            return other;
        }

        static int Hp(Entity e) => e.GetStatValue("Hitpoints");
        static int Density(Zone z) => z.GetReadOnlyEntitiesWithPart<GasPoolPart>().Sum(e => e.GetPart<GasPoolPart>().Density);
        static void PlayerEnds(Entity player)
        {
            var end = GameEvent.New("TickEnd");
            end.SetParameter("Actor", (object)player);
            TurnManager.World.FireEventAndRelease(end);
        }

        [TestCase(true)] [TestCase(false)]
        public void TwoWaitersShareOneRoundAndDoNotRedoseOnPlayerHandoff(bool here)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            var other = Pair(f, here);
            var zone = f.Zone;
            var turns = TurnManager.Active;
            Assert.NotNull(GasFactory.SpawnGas(zone, 20, 10, "test-vapor", density: 100));
            var cell = zone.GetCell(20, 10);
            cell.IsVisible = !here; // stale offscreen visibility must not leak
            cell.Explored = false;
            turns.AdvanceClock(9);
            Assert.AreEqual(100, Density(zone));
            Assert.AreEqual(100, Hp(f.Actor));
            turns.AdvanceClock(1);
            Assert.That(Density(zone), Is.InRange(97, 99));
            Assert.AreEqual(95, Hp(other), "Exactly one immediate poison dose.");
            Assert.That(Hp(f.Actor), Is.InRange(93, 94));
            Assert.AreEqual(99, f.Actor.GetEffect<BleedingEffect>().SaveTarget);
            Assert.AreEqual(1, f.Actor.GetPart<JourneyPart>().LastStep.Sequence);
            Assert.AreEqual(1, other.GetPart<JourneyPart>().LastStep.Sequence);
            Assert.False(cell.Explored);
            Assert.AreEqual(0, MessageLog.Count);
            Assert.False(MessageLog.HasPendingAnnouncement);
            int density = Density(zone);
            JourneyEnvironment.Advance(f.Manager, 10, true);
            if (!here)
            {
                Assert.True(f.Manager.ActiveZone.TryTransferEntityTo(f.Player, zone, 2, 2));
                f.Manager.SetActiveZone(zone);
                SettlementRuntime.ActiveZone = zone;
                turns.EnterActiveZone(f.Actor, zone);
                turns.EnterActiveZone(other, zone);
            }
            var saved = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("journey", "status", f.Manager,
                turns, f.Player, world: TurnManager.World));
            TurnManager.World = saved.World;
            SettlementRuntime.ActiveZone = zone = saved.ZoneManager.ActiveZone;
            Assert.AreEqual(0, MessageLog.Count);
            Assert.False(MessageLog.HasPendingAnnouncement);
            Assert.False(zone.GetCell(20, 10).Explored);
            Assert.False(saved.ZoneManager.WorldMap.Visited.Cast<bool>().Any(seen => seen));
            PlayerEnds(saved.Player);
            Assert.AreEqual(density, Density(zone), "No extra pass at the same elapsed round.");
            PlayerEnds(saved.Player);
            Assert.Less(Density(zone), density, "Ordinary active owner resumes.");
        }

        [Test] public void ElapsedTicksPartitionReversedOrderAndContinueProduceSameStatusAndClouds()
        {
            string Sample(string mode)
            {
                using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
                var other = Pair(f, false, mode == "save");
                var actor = f.Actor;
                var manager = f.Manager;
                var turns = TurnManager.Active;
                GasFactory.SpawnGas(f.Zone, 20, 10, "test-vapor", density: 300);
                var dice = new Random(52);
                var poison = new Random(76);
                GasSystem.SetRngForTests(dice);
                GasPoisonPart.TestRng = poison;
                if (mode == "save")
                {
                    turns.AdvanceClock(27);
                    var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("journey", "split",
                        manager, turns, f.Player, world: TurnManager.World));
                    manager = state.ZoneManager;
                    turns = state.TurnManager;
                    TurnManager.World = state.World;
                    SettlementRuntime.ActiveZone = manager.ActiveZone;
                    var workers = state.World.GetPart<JourneySchedulePart>().Workers;
                    actor = workers.Single(e => e.GetPart<JourneyPart>().WorkID == "work");
                    other = workers.Single(e => e != actor);
                    turns.AdvanceClock(53);
                }
                else if (mode == "ticks")
                {
                    for (int i = 0; i < 80; i++) turns.Tick();
                }
                else turns.AdvanceClock(80);
                Assert.AreEqual(92, actor.GetEffect<BleedingEffect>().SaveTarget);
                Assert.AreEqual(8, actor.GetPart<JourneyPart>().LastStep.Sequence);
                Assert.AreEqual(8, other.GetPart<JourneyPart>().LastStep.Sequence);
                Assert.AreEqual(0, MessageLog.Count);
                Assert.AreEqual(new Random(52).Next(), dice.Next());
                Assert.AreEqual(new Random(76).Next(), poison.Next());
                var zone = actor.SpatialZone;
                var cells = zone.GetReadOnlyEntitiesWithPart<GasPoolPart>()
                    .Select(e => $"{zone.GetEntityPosition(e)}={e.GetPart<GasPoolPart>().Density}")
                    .OrderBy(s => s, StringComparer.Ordinal);
                return $"{Hp(actor)}:{actor.GetEffect<PoisonedByGasEffect>()?.Duration}/"
                    + $"{Hp(other)}:{other.GetEffect<PoisonedByGasEffect>()?.Duration}/" + string.Join(" ", cells);
            }
            var expected = Sample("whole");
            Assert.AreEqual(expected, Sample("ticks"));
            Assert.AreEqual(expected, Sample("save"));
        }

        [Test] public void ABlockedOpportunityStillBleedsAndExpiresItsNormalStun()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Pair(f, false);
            Assert.True(f.Actor.ApplyEffect(new StunnedEffect(1), null, f.Zone));
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(99, f.Actor.GetEffect<BleedingEffect>().SaveTarget);
            Assert.False(f.Actor.HasEffect<StunnedEffect>());
            Assert.AreEqual(0, f.Actor.GetPart<JourneyPart>().LastStep.Sequence);
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(98, f.Actor.GetEffect<BleedingEffect>().SaveTarget);
            Assert.AreEqual(1, f.Actor.GetPart<JourneyPart>().LastStep.Sequence);
        }

        [Test] public void UnsupportedCloudHoldsTheEncounterWithoutGrantingEnergyOrDispersingIt()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Pair(f, false);
            var gas = GasFactory.SpawnGas(f.Zone, 20, 10, "test-cold", density: 100);
            Assert.NotNull(gas.GetPart<GasCryoPart>());
            TurnManager.Active.AdvanceClock(19);
            var trip = f.Actor.GetPart<JourneyPart>();
            Assert.AreEqual(0, trip.LastStep.Sequence);
            Assert.AreEqual(0, trip.RemainingEnergy);
            Assert.AreEqual(100, Hp(f.Actor));
            Assert.AreEqual(100, Density(f.Zone));
            f.Zone.RemoveEntity(gas);
            TurnManager.Active.AdvanceClock(10);
            Assert.AreEqual(1, trip.LastStep.Sequence);
        }

        [Test] public void NestedUnseenActionsRestoreTheObserverEvenWhenAnActionThrows()
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            Pair(f, true);
            var cell = f.Zone.GetEntityCell(f.Actor);
            cell.IsVisible = false;
            Assert.Throws<InvalidOperationException>(() =>
            {
                using var hidden = JourneyEnvironment.Observe(f.Actor, f.Manager);
                using var nested = MessageLog.WithoutObserver();
                MessageLog.Add("hidden");
                MessageLog.AddAnnouncement("hidden announcement");
                throw new InvalidOperationException();
            });
            Assert.AreEqual(0, MessageLog.Count);
            Assert.False(MessageLog.HasPendingAnnouncement);
            cell.IsVisible = true;
            using var visible = JourneyEnvironment.Observe(f.Actor, f.Manager);
            MessageLog.Add("seen");
            Assert.AreEqual(1, MessageLog.Count);
        }
    }
}
