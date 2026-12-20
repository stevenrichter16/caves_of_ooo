using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FirstFreightCircuitTests
    {
        EntityFactory oldRestock;
        Entity oldWorld;
        TurnManager oldClock;
        Zone oldZone;
        DensityLootTestScope scope;
        OverworldZoneManager map;
        TurnManager clock;
        Entity worker, player, home, away;
        JourneySchedulePart schedule;
        TravelPoint[] outward, back;
        const string Trip = "sill-quillhold.0";
        const string Lighting = "copy-office.lighting", Records = "shop.records";

        [SetUp] public void Before()
        {
            oldWorld = TurnManager.World; oldClock = TurnManager.Active; oldZone = SettlementRuntime.ActiveZone;
            oldRestock = TraderRestockSystem.Factory;
            scope = new DensityLootTestScope();
            var data = Path.Combine(Application.dataPath, "Resources/Content/Data");
            FactionManager.Initialize(File.ReadAllText(Path.Combine(data, "Factions.json")));
            TraderRestockSystem.Factory = scope.Factory;
            scope.Seed(64);
            TraderPart.Rng = null;
            clock = new TurnManager();
            TurnManager.World = new Entity { ID = "trade-world" };
            TurnManager.World.SetTag("WorldEntity");
            schedule = new JourneySchedulePart(); TurnManager.World.AddPart(schedule);
            map = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            map.SetTurnProvider(() => clock.TickCount);
            var basement = new Zone("Overworld.10.10.1");
            map.SetActiveZone(basement); SettlementRuntime.ActiveZone = basement;
            player = scope.Factory.CreateEntity("Player");
            Assert.True(basement.AddEntity(player, 2, 2));
            clock.RestoreSavedState(0, true, player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = player, Energy = 1000 } });

            var sill = map.GetZone("Overworld.10.10.0");
            var quillhold = map.GetZone("Overworld.14.9.0");
            TraderRestockSystem.RestockZone(sill, 0); TraderRestockSystem.RestockZone(quillhold, 0);
            home = sill.GetEntitiesWithTag("Creature").Single(e => e.BlueprintName == "Provisioner");
            away = quillhold.GetEntitiesWithTag("Creature").Single(e => e.BlueprintName == "Scribe");
            Assert.True(OpeningStock.SillOil.Allocate(scope.Factory, home));
            worker = scope.Factory.CreateEntity("GleanersPorter");
            TradeSystem.SetDrams(worker, 0);
            away.AddPart(new ShopSupplyPart { Use = Lighting, Goods = "LampOil", LandedLimit = 8,
                Target = 1, Site = quillhold.ZoneID });
            home.AddPart(new ShopSupplyPart { Use = Records, Goods = "InkVial", LandedLimit = 12,
                Target = 1, Site = sill.ZoneID });
            var ids = new List<string> { sill.ZoneID, quillhold.ZoneID };
            foreach (int x in Enumerable.Range(11, 4))
            {
                string id = WorldMap.ToZoneID(x, 10);
                Assert.NotNull(map.GetZone(id)); ids.Add(id);
            }
            var there = TravelPlanner.Plan(map, worker, ids, TradePosts.Stances(home),
                TradePosts.Stances(away), new WalkRules { ExtraWeight = 1 });
            Assert.True(there.Success, there.Refusal.ToString());
            outward = there.Steps.ToArray();
            var returning = TravelPlanner.Plan(map, worker, ids, new[] { outward.Last() },
                new[] { outward.First() }, new WalkRules { ExtraWeight = 1 });
            Assert.True(returning.Success, returning.Refusal.ToString());
            back = returning.Steps.ToArray();
            Assert.True(sill.AddEntity(worker, outward[0].X, outward[0].Y));
            worker.GetPart<BrainPart>().CurrentZone = sill;
            worker.GetPart<BrainPart>().ClearGoals();
        }

        [TearDown] public void After()
        {
            scope?.Dispose(); TraderRestockSystem.Factory = oldRestock;
            FactionManager.Reset(); TurnManager.World = oldWorld; SettlementRuntime.ActiveZone = oldZone;
            typeof(TurnManager).GetProperty("Active").SetValue(null, oldClock);
        }

        FreightCircuit Quote(bool ink = true)
        {
            var q = ShopSupplyPart.Find(away, Lighting).Request(Trip, home, worker, 2, WorldClock.DayLengthTicks);
            Assert.NotNull(q, $"oil {CommercialStock.Read(home, "LampOil").Available}, buyer {TradeSystem.GetDrams(away)}, weight {worker.GetPart<InventoryPart>()?.GetMaxCarryWeight()}");
            return FreightCircuit.Inspect(q, map, outward, back, ink ? Records : null, 1);
        }

        [Test] public void RepeatedQuotesOwnNothingAndStaleRoadSpendsNothing()
        {
            var first = Quote();
            Assert.NotNull(first); Assert.NotNull(Quote());
            Assert.AreEqual(8, first.Outward.Cost);
            Assert.IsEmpty(schedule.Workers);
            Assert.IsNull(worker.GetPart<WorkerCalendarPart>());
            Assert.IsNull(away.GetPart<WorkEscrowPart>());
            var point = outward[2];
            Assert.True(map.GetZone(point.ZoneID).AddEntity(scope.Factory.CreateEntity("Wall"), point.X, point.Y));
            var tx = new InventoryTransaction();
            Assert.False(first.TryBook(map, schedule, tx)); tx.Rollback();
            Assert.AreEqual(1, CommercialStock.Read(home, "LampOil").Available);
            Assert.IsEmpty(schedule.Workers);
        }

        [TestCase(false, false)] [TestCase(true, false)] [TestCase(true, true)]
        public void RealWorkAndTenderFlowWithoutAnyPlayerVisit(bool ink, bool reload)
        {
            int sill = TradeSystem.GetDrams(home), library = TradeSystem.GetDrams(away);
            var cycle = Quote(ink);
            Assert.NotNull(cycle);
            var tx = new InventoryTransaction();
            Assert.True(cycle.TryBook(map, schedule, tx)); tx.Commit();
            Assert.AreEqual(library - 8, TradeSystem.GetDrams(away));
            Assert.AreEqual(3, CommercialStock.Read(home, "LampOil").Ordinary);
            if (reload) Continue();
            clock.AdvanceClock(10);
            var booking = FreightStopsPart.Order(away, Trip);
            Assert.AreEqual(CommercialPhase.InTransit, booking.Phase, State());
            Assert.AreSame(worker, booking.Cargo.GetPart<PhysicsPart>().InInventory);
            if (reload) Continue();
            clock.AdvanceClock(10500);
            Assert.IsEmpty(schedule.Workers, State());
            Assert.AreSame(player, clock.CurrentActor); Assert.True(clock.WaitingForInput);
            Assert.AreEqual("Overworld.10.10.1", player.SpatialZone.ZoneID);
            Assert.IsNull(worker.GetPart<JourneyPart>());
            var oil = FreightStopsPart.Order(away, Trip);
            Assert.AreEqual(CommercialPhase.Accepted, oil.Phase);
            Assert.AreSame(away, oil.Cargo.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(3, CommercialStock.Read(home, "LampOil").Ordinary);
            Assert.AreEqual(sill + (ink ? -6 : 6), TradeSystem.GetDrams(home));
            Assert.AreEqual(library + (ink ? 2 : -8), TradeSystem.GetDrams(away));
            Assert.AreEqual(ink ? 4 : 2, TradeSystem.GetDrams(worker));
            Assert.False(map.SettlementManager.HasExistingCondition(away.SpatialZone.ZoneID, "Quillhold.DesksLit"));
            Assert.False(oil.TryReceive(new InventoryTransaction()));
            if (ink)
            {
                var vial = FreightStopsPart.Order(home, Trip + ".home");
                Assert.AreEqual(CommercialPhase.Accepted, vial.Phase);
                Assert.Greater(vial.ReceivedAt, oil.ReceivedAt);
                Assert.AreSame(home, vial.Cargo.GetPart<PhysicsPart>().InInventory);
            }
        }

        [Test] public void CrossAndCancelTheSecondPurchaseAfterContinueWithoutSellingTheWorkerTwice()
        {
            int sill = TradeSystem.GetDrams(home), library = TradeSystem.GetDrams(away);
            var tx = new InventoryTransaction();
            Assert.True(Quote().TryBook(map, schedule, tx)); tx.Commit();
            while (worker.SpatialZone == home.SpatialZone && clock.TickCount < 4000) clock.AdvanceClock(10);
            Assert.AreNotSame(home.SpatialZone, worker.SpatialZone);
            Continue();
            while (worker.GetPart<FreightStopsPart>()?.Stage != FreightStopStage.Collecting && clock.TickCount < 8000)
                clock.AdvanceClock(10);
            Assert.AreEqual(FreightStopStage.Collecting, worker.GetPart<FreightStopsPart>()?.Stage, State());
            Continue();
            var second = FreightStopsPart.Order(home, Trip + ".home");
            tx = new InventoryTransaction();
            Assert.True(second.TryCancel(tx, expiredOnly: false)); tx.Commit();
            Continue();
            Assert.AreEqual(CommercialPhase.Canceled, FreightStopsPart.Order(home, Trip + ".home").Phase);
            Assert.False(WorkerCalendarPart.Available(worker, "other", home.ID, clock.TickCount, clock.TickCount + 1));
            clock.AdvanceClock(10500 - clock.TickCount);
            Assert.IsEmpty(schedule.Workers, State());
            Assert.AreSame(home.SpatialZone, worker.SpatialZone);
            Assert.AreEqual(CommercialPhase.Accepted, FreightStopsPart.Order(away, Trip).Phase);
            Assert.True(WorkerCalendarPart.Available(worker, "other", home.ID, clock.TickCount, clock.TickCount + 1));
            Assert.AreEqual(sill + 6, TradeSystem.GetDrams(home));
            Assert.AreEqual(library - 8, TradeSystem.GetDrams(away));
            Assert.AreEqual(2, TradeSystem.GetDrams(worker));
        }

        string State() => $"at {worker.SpatialZone?.ZoneID} stage {worker.GetPart<FreightStopsPart>()?.Stage} " +
            $"step {worker.GetPart<JourneyPart>()?.Cursor} outcome {worker.GetPart<JourneyPart>()?.LastStep.Outcome}";

        void Continue()
        {
            var restored = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("road", "test", map, clock, player, world: TurnManager.World));
            player = restored.Player; map = restored.ZoneManager; clock = restored.TurnManager;
            TurnManager.World = restored.World; SettlementRuntime.ActiveZone = map.ActiveZone;
            schedule = restored.World.GetPart<JourneySchedulePart>();
            worker = schedule.Workers.Single();
            home = worker.GetPart<FreightStopsPart>().Home;
            away = worker.GetPart<FreightStopsPart>().Away;
        }
    }
}
