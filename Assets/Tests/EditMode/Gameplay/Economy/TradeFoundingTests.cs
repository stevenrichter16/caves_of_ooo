using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        EntityFactory previousFactory;
        Entity previousWorld, world, player;
        TurnManager previousClock, clock;
        Zone previousZone;
        DensityLootTestScope scope;
        OverworldZoneManager map;
        TradeServicePart service;

        [SetUp] public void Before()
        {
            previousWorld = TurnManager.World; previousClock = TurnManager.Active; previousZone = SettlementRuntime.ActiveZone;
            previousFactory = TraderRestockSystem.Factory;
            scope = new DensityLootTestScope();
            FactionManager.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Factions.json")));
            TraderRestockSystem.Factory = scope.Factory;
        }

        void Open(int seed, bool requireService = true, int networkRounds = 0, bool watches = false,
            System.Action beforeFounding = null, bool renewable = false, bool visitors = false)
        {
            scope.Seed(seed); TraderPart.Rng = null;
            clock = new TurnManager();
            TurnManager.World = world = new Entity { BlueprintName = "World", ID = "trade-world" };
            world.SetTag("WorldEntity");
            map = OverworldZoneManager.CreateDetached(scope.Factory, seed, true);
            map.SetTurnProvider(() => clock.TickCount);
            var underground = new Zone("Overworld.10.10.1");
            map.SetActiveZone(underground); SettlementRuntime.ActiveZone = underground;
            player = scope.Factory.CreateEntity("Player");
            Assert.True(underground.AddEntity(player, 2, 2));
            clock.RestoreSavedState(0, true, player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = player, Energy = 1000 } });
            beforeFounding?.Invoke();
            if (networkRounds > 0)
            {
                Assert.True(TradeFounding.Enroll(map, clock, world, watches, networkRounds, renewable, visitors));
                service = world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.RoadID == TradeFounding.FirstRoad);
            }
            else service = TradeFounding.Start(map, clock, world);
            if (requireService) Assert.NotNull(service, world.GetProperty("RoadHold:" + TradeFounding.FirstRoad, "no enrollment"));
        }

        [TearDown] public void After()
        {
            scope?.Dispose(); TraderRestockSystem.Factory = previousFactory;
            FactionManager.Reset(); TurnManager.World = previousWorld; SettlementRuntime.ActiveZone = previousZone;
            typeof(TurnManager).GetProperty("Active").SetValue(null, previousClock);
        }

        void Reload()
        {
            using var file = new MemoryStream();
            GameSessionState.Capture("road", "test", map, clock, player, world: world).Save(new SaveWriter(file));
            file.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(file, scope.Factory));
            player = restored.Player; map = restored.ZoneManager; clock = restored.TurnManager;
            TurnManager.World = world = restored.World; SettlementRuntime.ActiveZone = map.ActiveZone;
            service = world.GetPart<TradeServicePart>();
            Assert.AreSame(scope.Factory, map.Factory);
        }

        Cell Meet(Entity person, TravelPoint? stance = null)
        {
            player.SpatialZone.RemoveEntity(player);
            map.SetActiveZone(person.SpatialZone);
            SettlementRuntime.ActiveZone = map.ActiveZone;
            bool Clear(TravelPoint p) => LocalPorterPart.ClearStep(player, map.ActiveZone, map.ActiveZone.GetCell(p.X, p.Y));
            var space = stance ?? TradePosts.Stances(person).First(Clear);
            Assert.True(Clear(space));
            Assert.True(map.ActiveZone.AddEntity(player, space.X, space.Y));
            var at = person.SpatialZone.GetEntityCell(person);
            at.IsVisible = at.Explored = true;
            return at;
        }

        [Test] public void ExamineShowsThePortersActualLoadAndStopsClaimingItAfterADrop()
        {
            Open(64);
            var worker = service.Worker;
            var at = Meet(worker);
            var order = worker.GetPart<FreightStopsPart>().Outward;
            Assert.True(order.HoldsLot(worker));
            var trip = worker.GetPart<JourneyPart>();
            int step = trip.Cursor;
            string Examine() => worker.GetPart<ExaminablePart>().BuildWorldExamineLine(worker.SpatialZone, at, player);
            string loaded = Examine();
            Assert.That(loaded, Does.Contain("Quillhold"));
            Assert.That(loaded, Does.Contain("lamp oil").IgnoreCase);
            at.IsVisible = false;
            Assert.That(Examine(), Does.Not.Contain("Quillhold"));
            at.IsVisible = true;

            Assert.True(BusinessAction.Try(tx => order.TryDrop(worker, tx)));
            Assert.True(order.LooseBeside(worker));
            Assert.That(Examine(), Does.Not.Contain("lamp oil").IgnoreCase);
            Assert.That(RoadReadout.Inspect(player, worker, at) ?? "", Does.Not.Contain("Heading").IgnoreCase);
            Assert.AreEqual(step, trip.Cursor);
            Assert.True(order.LooseBeside(worker), "Examining the porter cannot recover the goods.");
        }

        [Test] public void DirectionsRequireTheWorkersCurrentDuty()
        {
            Open(64);
            var worker = service.Worker;
            var at = Meet(worker);
            var stops = worker.GetPart<FreightStopsPart>();
            Assert.AreEqual(worker.GetPart<JourneyPart>().WorkID, stops.DutyID);
            stops.DutyID = "other-delivery";
            Assert.IsNull(RoadReadout.Inspect(player, worker, at));
            Assert.That(worker.GetPart<ExaminablePart>().BuildWorldExamineLine(worker.SpatialZone, at, player),
                Does.Not.Contain("Quillhold"));
        }

        [Test] public void BetweenTripsOnlyTheReturningPorterRemembersTheOtherCounterAfterContinue()
        {
            Open(64);
            clock.AdvanceClock(WorldClock.DayLengthTicks);
            Reload();
            var worker = service.Worker;
            Assert.False(worker.HasPart<JourneyPart>());
            Assert.True(worker.GetPart<TravelMemoryPart>().Events.Any(e =>
                e.Act == TravelAct.Counter && e.At.ZoneID == TradeFounding.Quillhold));
            var at = Meet(worker);
            string read = worker.GetPart<ExaminablePart>().BuildWorldExamineLine(worker.SpatialZone, at, player);
            Assert.That(read, Does.Contain("Quillhold"));
            Assert.That(read, Does.Not.Contain("carrying").IgnoreCase);
            Assert.That(read, Does.Not.Contain("heading").IgnoreCase);

            var other = scope.Factory.CreateEntity("GleanersPorter");
            other.GetPart<RenderPart>().DisplayName = worker.GetPart<RenderPart>().DisplayName;
            var zone = worker.SpatialZone;
            Assert.True(zone.RemoveEntity(worker));
            Assert.True(zone.AddEntity(other, at.X, at.Y));
            Assert.That(other.GetPart<ExaminablePart>().BuildWorldExamineLine(zone, at, player),
                Does.Not.Contain("Quillhold"));
        }

        [Test] public void DirectionsRequireThePorterAndTheDatedReceiptStaysAtTheCounter()
        {
            Open(64);
            var porter = service.Worker;
            var cell = Meet(porter);
            StringAssert.Contains("Quillhold", RoadReadout.Inspect(player, porter, cell));
            cell.IsVisible = false;
            Assert.IsNull(RoadReadout.Inspect(player, porter, cell));
            player.SpatialZone.RemoveEntity(player);
            map.SetActiveZone(map.CachedZones["Overworld.10.10.1"]);
            SettlementRuntime.ActiveZone = map.ActiveZone;
            map.ActiveZone.AddEntity(player, 2, 2);
            clock.AdvanceClock(7 * WorldClock.DayLengthTicks);
            var counter = service.Away;
            var at = counter.SpatialZone.GetEntityCell(counter);
            at.IsVisible = at.Explored = true;
            Assert.IsNull(RoadReadout.Inspect(player, counter, at));
            at = Meet(counter);
            var record = RoadReadout.Inspect(player, counter, at);
            StringAssert.Contains("Day 7. ", record);
            StringAssert.Contains("Received 1", record);
            StringAssert.Contains("Used here", record);
        }

        [TestCase(true)] [TestCase(false)]
        public void RemovingEitherBenchStopsPaidReplacementsWithoutInventingNewInputs(bool oil)
        {
            Open(64);
            var shop = oil ? service.Home : service.Away;
            var maker = shop.GetPart<LocalSupplyPart>();
            shop.SpatialZone.RemoveEntity(maker.Station);
            clock.AdvanceClock(7 * WorldClock.DayLengthTicks);
            Assert.AreEqual(0, maker.BatchesMade);
            Assert.AreEqual(0, shop.GetPart<PaidCounterWorkPart>().Completed);
            Assert.AreEqual(1, service.Departures);
            Assert.AreEqual(oil ? ServiceHold.NoSurplus : ServiceHold.NoDemand, service.Hold);
            Assert.AreEqual(4, TradeSystem.GetDrams(service.Worker));
        }

        [TestCase(64)] [TestCase(2026)] [TestCase(938721)]
        public void RealOpeningStartsUnderwayAndKeepsTheSameDebitThroughContinue(int seed)
        {
            Open(seed);
            var oil = FreightStopsPart.Order(service.Away, service.LastOrderID);
            Assert.AreEqual(1, service.Departures, service.Hold.ToString());
            Assert.AreEqual(0, clock.TickCount);
            Assert.AreEqual(CommercialPhase.InTransit, oil.Phase);
            Assert.AreSame(service.Worker, oil.Cargo.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, service.Worker.GetPart<JourneyPart>().Cursor);
            int before = TradeSystem.GetDrams(service.Away);
            string id = service.LastOrderID;
            var step = service.Worker.GetPart<JourneyPart>().Current;
            int energy = service.Worker.GetPart<JourneyPart>().RemainingEnergy;
            Reload();
            Assert.IsNull(TradeFounding.Start(map, clock, world));
            Assert.False(clock.StartUnderway(service.Worker));
            Assert.AreEqual(1, service.Windows);
            Assert.AreEqual(before, TradeSystem.GetDrams(service.Away));
            Assert.AreEqual(step, service.Worker.GetPart<JourneyPart>().Current);
            Assert.AreEqual(energy, service.Worker.GetPart<JourneyPart>().RemainingEnergy);
            clock.AdvanceClock(WorldClock.DayLengthTicks);
            Assert.AreEqual(CommercialPhase.Accepted, FreightStopsPart.Order(service.Away, id).Phase);
            Assert.AreEqual(1, service.Departures);
            Assert.IsEmpty(world.GetPart<JourneySchedulePart>().Workers);
            clock.AdvanceClock(6 * WorldClock.DayLengthTicks);
            Assert.AreEqual(4, service.Departures, service.Hold.ToString());
            Assert.AreEqual(4, service.Home.GetPart<PaidCounterWorkPart>().Completed);
            Assert.AreEqual(4, service.Away.GetPart<PaidCounterWorkPart>().Completed);
        }
    }
}
