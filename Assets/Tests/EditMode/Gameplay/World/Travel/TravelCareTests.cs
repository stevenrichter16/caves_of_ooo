using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class TravelCareTests
    {
        TurnManager oldClock;
        Entity oldWorld;
        Zone oldZone;

        [SetUp] public void Start()
        {
            oldClock = TurnManager.Active; oldWorld = TurnManager.World; oldZone = SettlementRuntime.ActiveZone;
            FactionManager.Initialize();
        }
        [TearDown] public void After()
        {
            FactionManager.Reset(); TurnManager.World = oldWorld; SettlementRuntime.ActiveZone = oldZone;
            typeof(TurnManager).GetProperty("Active").SetValue(null, oldClock);
        }

        internal static Entity Offer(OverworldZoneManager map, Zone zone, Entity player, Entity worker, int fee)
        {
            var at = zone.GetEntityCell(worker);
            Assert.True(zone.MoveEntity(player, at.X - 1, at.Y));
            var box = map.Factory.CreateEntity("CampBox");
            Assert.True(zone.AddEntity(box, at.X - 1, at.Y - 1));
            box.AddPart(new InstallablePart { State = InstallablePart.Installed, Mode = InstallablePart.Portable });
            box.AddPart(new InstallationMarkerPart { Origin = HeldFixtureActions.PlayerOrigin, InstallationId = "player:" + box.ID });
            box.GetPart<PackableFixturePart>().SetTick = 0;
            box.GetPart<PhysicsPart>().Solid = true;
            box.GetPart<PhysicsPart>().Takeable = false;
            at.IsVisible = at.Explored = true;
            zone.GetEntityCell(box).IsVisible = zone.GetEntityCell(box).Explored = true;
            var meal = map.Factory.CreateEntity("DriedMeat");
            meal.GetPart<StackerPart>().StackCount = 2;
            Assert.True(box.GetPart<ContainerPart>().AddItem(meal));
            var list = new InventoryActionList();
            PorterMealCache.AddActions(player, box, zone, list);
            var row = list.Actions.Single(r => r.Command.StartsWith("RoadMeal|") && r.Command.EndsWith("|" + fee));
            var sale = list.Actions.Single(r => r.Command.StartsWith("RoadMeal|") && r.Command.EndsWith("|1"));
            if (WorkEscrowPart.Spendable(worker) < 1)
            {
                StringAssert.Contains("can't pay now", sale.Hint);
                StringAssert.Contains("free", sale.Hint);
                Assert.True(zone.MoveEntity(player, at.X - 2, at.Y));
                var distant = new InventoryActionList();
                PorterMealCache.AddActions(player, box, zone, distant);
                var other = distant.Actions.Single(r => r.Command == sale.Command);
                StringAssert.DoesNotContain("can't pay now", other.Hint);
                Assert.True(zone.MoveEntity(player, at.X - 1, at.Y));
            }
            else StringAssert.DoesNotContain("can't pay now", sale.Hint);
            StringAssert.Contains("beside", row.Hint);
            if (fee == 0)
            {
                StringAssert.Contains("free", row.Hint);
                StringAssert.DoesNotContain("Payment", row.Hint);
            }
            else StringAssert.Contains("only if", row.Hint);
            Assert.True(BusinessAction.Try(tx => PorterMealCache.TryAct(player, box, zone, row.Command, tx)));
            return box;
        }

        [TestCase("visitor")]
        [TestCase("traveler")]
        [TestCase("restricted")]
        [TestCase("suspended")]
        [TestCase("not enrolled")]
        public void AVoluntaryMealIsSeparateFromServiceFeesAndTheJourney(string role)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            var guest = f.Actor;
            var host = f.Player;
            host.AddPart(new InventoryPart());
            var zone = f.Zone;
            if (role == "traveler") guest.AddPart(new TravelCarePart());
            else guest.AddPart(new RoadsideVisitorPart { AllowedService = role == "restricted" ? "Dressing" : "Meal" });
            JourneyBindingTests.Bind(f, new[] { new TravelPoint(zone.ZoneID, 20, 10), new TravelPoint(zone.ZoneID, 21, 10) });
            var trip = guest.GetPart<JourneyPart>();
            var schedule = new JourneySchedulePart();
            TurnManager.World = new Entity { ID = "world", BlueprintName = "World" };
            TurnManager.World.AddPart(schedule);
            if (role != "not enrolled") Assert.True(BusinessAction.Try(tx => schedule.TryEnroll(guest, tx)));
            if (role == "suspended") trip.Suspended = true;
            var at = zone.GetEntityCell(guest);
            at.IsVisible = at.Explored = true;
            Assert.True(zone.MoveEntity(host, at.X - 1, at.Y));
            var food = f.Manager.Factory.CreateEntity("DriedMeat");
            Assert.True(host.GetPart<InventoryPart>().AddObject(food));
            var hp = guest.GetStat("Hitpoints");
            hp.BaseValue = 1;
            var actions = new InventoryActionList();
            CompanionCareActions.AddActions(host, food, zone, actions);
            var row = actions.Actions.SingleOrDefault(a => a.VisibleWorldTarget == guest);
            if (role != "traveler" && role != "visitor")
            {
                Assert.Null(row);
                return;
            }
            var purse = TradeSystem.GetDrams(guest);
            var point = trip.Current;
            Assert.NotNull(row);
            Assert.True(InventorySystem.PerformAction(host, food, row.Command, zone));
            Assert.AreEqual(purse, TradeSystem.GetDrams(guest));
            Assert.Greater(hp.Value, 1);
            Assert.AreEqual(point, trip.Current);
            Assert.Zero(guest.GetPart<TravelCarePart>()?.Meals ?? 0);
            Assert.Zero(guest.GetPart<RoadsideVisitorPart>()?.Purchases ?? 0);
        }

        [TestCase(0, false)] [TestCase(1, false)] [TestCase(1, true)]
        public void OnlyInjurySpendsTheServingAndPaymentAfterContinue(int fee, bool healthy)
        {
            using var f = new FirstHourAmbushSaveTests.Fixture("Creature", false);
            JourneyBindingTests.Prepare(f);
            var turns = TurnManager.Active;
            var worker = f.Actor;
            worker.AddPart(new TravelCarePart());
            var player = f.Player;
            int purse = fee == 0 ? 0 : 2;
            TradeSystem.SetDrams(player, 5); TradeSystem.SetDrams(worker, purse);
            turns.RestoreSavedState(0, true, player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = player, Energy = 1000 } });
            JourneyBindingTests.Bind(f, new[] { new TravelPoint(f.Zone.ZoneID,20,10), new TravelPoint(f.Zone.ZoneID,21,10) });
            var schedule = new JourneySchedulePart();
            TurnManager.World = new Entity { ID = "world", BlueprintName = "World" };
            TurnManager.World.AddPart(schedule);
            Assert.True(BusinessAction.Try(tx => schedule.TryEnroll(worker, tx)));
            var box = Offer(f.Manager, f.Zone, player, worker, fee);
            Assert.AreEqual(purse, TradeSystem.GetDrams(worker));
            var food = box.GetPart<ContainerPart>().Contents.Single();
            if (!healthy)
            {
                worker.GetStat("Hitpoints").BaseValue = 1;
                var tx = new InventoryTransaction();
                Assert.True(PorterMealCache.StageRoadMeal(worker, box, f.Zone, tx));
                tx.DeferCurrencyDebit(worker, 3);
                Assert.Throws<InvalidOperationException>(() => tx.Commit());
                tx.Rollback();
                Assert.AreEqual(1, worker.GetStatValue("Hitpoints"));
                Assert.AreEqual(2, BarterDeal.Units(food));
                Assert.NotNull(box.GetProperty("PorterMealPermit"));
                Assert.IsNull(box.GetProperty("PorterMealSlip"));
            }
            var away = new Zone("Overworld.1.0.0");
            Assert.True(f.Zone.TryTransferEntityTo(player, away, 2, 2));
            f.Manager.SetActiveZone(away); SettlementRuntime.ActiveZone = away;
            MessageLog.Clear();
            var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("meal", "care", f.Manager, turns, player, world: TurnManager.World));
            TurnManager.World = state.World; SettlementRuntime.ActiveZone = state.ZoneManager.ActiveZone;
            worker = state.World.GetPart<JourneySchedulePart>().Workers.Single();
            box = worker.SpatialZone.GetReadOnlyEntities().Single(e => e.BlueprintName == "CampBox");
            state.TurnManager.AdvanceClock(10);
            Assert.AreEqual(healthy ? 1 : 0, worker.GetPart<JourneyPart>().Cursor);
            Assert.AreEqual(healthy ? 0 : 1, worker.GetPart<TravelCarePart>().Meals);
            Assert.AreEqual(healthy ? 2 : 1, BarterDeal.Units(box.GetPart<ContainerPart>().Contents.Single()));
            Assert.AreEqual(5 + (healthy ? 0 : fee), TradeSystem.GetDrams(state.Player));
            Assert.AreEqual(purse - (healthy ? 0 : fee), TradeSystem.GetDrams(worker));
            Assert.AreEqual(healthy, box.HasPart<TravelMealGrantPart>());
            Assert.Greater(worker.GetStatValue("Hitpoints"), 1);
            Assert.AreEqual(0, MessageLog.Count);
        }
    }
}
