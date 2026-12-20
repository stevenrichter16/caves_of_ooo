using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CommercialOrderTests
    {
        [TestCase("shop")] [TestCase("competitor")] [TestCase("shutdown")]
        [TestCase("decline")] [TestCase("refusal")] [TestCase("repost")]
        public void RoadsideRunnerRepairCompetition(string choice)
        {
            var duty = Yard(true, true);
            duty.RepairFee = choice == "competitor" ? 4 : 8;
            TradeSystem.SetDrams(Actor, 10);
            var hit = new Damage(6);
            hit.AddAttribute("Bludgeoning");
            DestructionSystem.RouteDamage(sled, hit, seller, Zone);
            Assert.True(sled.GetPart<CargoFittingsPart>().RunnerFault);
            var pack = worker.GetPart<InventoryPart>();
            foreach (string kind in new[] { Timber, "KnotflaxCord", "Hatchet" })
                if (kind != "Hatchet" || choice != "decline") Assert.True(pack.AddRetrievedObject(Factory.CreateEntity(kind)));
            Assert.True(sled.GetPart<CargoPermitPart>().Assign(seller, worker, CargoUse.Haul | CargoUse.Repair, int.MaxValue));
            var away = Actor.SpatialZone;
            Assert.True(away.TryTransferEntityTo(Actor, Zone, 77, 9));
            yard.SetActiveZone(Zone); SettlementRuntime.ActiveZone = Zone;
            var box = RoadsideTests.Fixture(yard, Zone, Actor, "CampBox", 76, 9);
            var bench = RoadsideTests.Fixture(yard, Zone, Actor, "CampBench", 75, 9);
            foreach (string material in new[] { Timber, "KnotflaxCord" })
                Assert.True(box.GetPart<ContainerPart>().AddItem(Factory.CreateEntity(material)));
            RoadsideTests.Post(Actor, box, "Runners", 3);
            Clock.AdvanceClock(1);
            var job = worker.GetPart<CargoRepairDutyPart>();
            if (choice == "decline")
            {
                Assert.IsNull(job);
                Assert.AreEqual(ServiceHold.Refused, duty.Hold);
                Assert.AreEqual(100, TradeSystem.GetDrams(seller));
                Assert.False(WorkerCalendarPart.Booked(worker));
                return;
            }
            Assert.NotNull(job);
            Assert.AreEqual(choice == "competitor" ? null : box, job.Workshop);
            int cost = choice == "competitor" ? 4 : 5;
            Assert.AreEqual(100 - cost, TradeSystem.GetDrams(seller));
            if (choice == "shutdown") bench.GetPart<InstallablePart>().State = InstallablePart.Loose;
            if (choice == "repost")
            {
                RoadsideTests.Post(Actor, box, "Runners", -1);
                RoadsideTests.Post(Actor, box, "Runners", 3);
            }
            if (choice == "refusal")
            {
                var tx = new InventoryTransaction();
                Assert.True(((IJourneyVisit)job).TryVisit(worker.GetPart<JourneyPart>(), 0, tx));
                tx.DeferCurrencyDebit(seller, 200);
                Assert.Throws<InvalidOperationException>(() => tx.Commit());
                tx.Rollback();
                Assert.AreEqual(2, box.GetPart<ContainerPart>().Contents.Count);
                Assert.True(box.HasPart<RoadsideOfferPart>());
                Assert.AreEqual(10, TradeSystem.GetDrams(Actor));
                Assert.True(sled.GetPart<CargoFittingsPart>().RunnerFault);
                Assert.IsFalse(seller.HasPart<CargoRepairReceiptPart>());
            }
            Assert.True(Zone.TryTransferEntityTo(Actor, away, 2, 2));
            yard.SetActiveZone(away); SettlementRuntime.ActiveZone = away;
            duty = ResumeYard();
            Clock.AdvanceClock(300);
            box = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "CampBox");
            var receipt = seller.GetPart<CargoRepairReceiptPart>();
            Assert.NotNull(receipt, YardState(duty));
            bool success = choice != "shutdown" && choice != "repost";
            bool workshop = success && choice != "competitor";
            Assert.AreEqual(success, receipt.Repaired);
            Assert.AreEqual(!success, sled.GetPart<CargoFittingsPart>().RunnerFault);
            Assert.AreEqual(success ? 100 - cost : 100, TradeSystem.GetDrams(seller));
            Assert.AreEqual(workshop ? 13 : 10, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(workshop ? 2 : success ? 4 : 0, TradeSystem.GetDrams(worker));
            Assert.IsNull(WorkEscrowPart.Find(seller, receipt.ID));
            Assert.False(WorkerCalendarPart.Booked(worker));
            Assert.AreEqual(workshop ? 0 : 2, box.GetPart<ContainerPart>().Contents.Count);
            Assert.AreEqual(choice != "competitor", worker.GetPart<InventoryPart>().Objects.Any(item => item.BlueprintName == Timber));
            if (workshop)
            {
                Assert.AreSame(Actor, receipt.WorkshopHost);
                StringAssert.Contains("3 drams", box.GetProperty("RoadsideReceipt"));
                box.GetPart<ContainerPart>().Locked = true;
                Clock.AdvanceClock(WorldClock.DayLengthTicks);
                Assert.AreEqual(1, duty.Departures, YardState(duty));
                Assert.AreEqual(13, TradeSystem.GetDrams(Actor));
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void RoadsideDrainageChangesACarryingPortersWalkOnlyWhileTheCutIsOpen(bool reflood)
        {
            var duty = Yard(false);
            Assert.True(Zone.MoveEntity(worker, 70, 10));
            Assert.True(Zone.MoveEntity(seller, 70, 11));
            worker.AddPart(new RoadsideVisitorPart());
            // Keep the border opening fixed on both plans.
            for (int y = 0; y < Zone.Height; y++)
                if (y != 10) Assert.True(Zone.AddEntity(Factory.CreateEntity("Wall"), Zone.Width - 1, y));
            for (int y = 8; y <= 10; y++)
            {
                var at = Zone.GetCell(74, y);
                at.Explored = at.IsVisible = true;
                Assert.True(Zone.AddEntity(Factory.CreateEntity("Grass"), 74, y));
            }
            var wet = Factory.CreateEntity("PouredLiquidPool");
            var water = wet.GetPart<LiquidPoolPart>();
            water.LiquidId = "bog-mire";
            water.Volume = 12;
            water.Initialize();
            Assert.True(Zone.AddEntity(wet, 74, 10));
            Clock.AdvanceClock(12);
            var trip = worker.GetPart<JourneyPart>();
            var stages = worker.GetPart<FreightStopsPart>();
            Assert.NotNull(stages, YardState(duty));
            Assert.AreEqual(FreightStopStage.Outbound, stages.Stage);
            stages.AllowDiversion = true;
            var load = buyer.GetPart<CommercialOrderPart>().Cargo;
            Assert.AreSame(worker, load.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(20, BarterDeal.Units(load));
            var crossing = new TravelPoint(Zone.ZoneID,74,10);
            int previous = stages.Counter;
            Assert.False(trip.Steps.Take(previous).Contains(crossing));
            var away = Actor.SpatialZone;
            Assert.True(away.TryTransferEntityTo(Actor, Zone, 74, 9));
            yard.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            var pump = Carry("HandPump");
            bool Stroke(Entity from, int toY)
            {
                var row = InventorySystem.GetActions(Actor, pump)
                    .Single(a => a.Command?.StartsWith($"PumpLiquid|{from.ID}|74|{toY}|") == true);
                return InventorySystem.PerformAction(Actor, pump, row.Command, Zone);
            }
            Assert.True(Stroke(wet, 8));
            Assert.True(LocalPorterPart.ClearStep(worker, Zone, Zone.GetCell(74,10)));
            Assert.AreEqual(crossing, worker.GetPart<WayReportsPart>().Latest(WayFinding.Open).At);
            var outlet = Zone.GetCell(74,8).Objects.Single(e => e.HasPart<LiquidPoolPart>());
            Assert.AreEqual(12, outlet.GetPart<LiquidPoolPart>().Volume);
            if (reflood)
            {
                Assert.True(Stroke(outlet, 10));
                Assert.False(LocalPorterPart.ClearStep(worker, Zone, Zone.GetCell(74,10)));
            }
            Assert.True(Zone.TryTransferEntityTo(Actor, away, 2, 2));
            yard.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            Clock.AdvanceClock(10);
            var walk = string.Join(" ", trip.Steps.Take(stages.Counter).Select(p => $"({p.X},{p.Y})"));
            Assert.AreEqual(reflood ? WalkResponse.None : WalkResponse.Shortcut, stages.Response,
                $"here {trip.Cursor}, checked {stages.LastOpening}, tick {Clock.TickCount}, {walk}");
            Assert.AreEqual(reflood ? previous : previous - 2, stages.Counter);
            Assert.AreEqual(!reflood, trip.Steps.Take(stages.Counter).Contains(crossing));
            Assert.AreSame(worker, load.GetPart<PhysicsPart>().InInventory);
            Clock.AdvanceClock(600);
            Assert.AreEqual(CommercialPhase.Accepted, buyer.GetPart<CommercialOrderPart>().Phase, YardState(duty));
            Assert.AreEqual(2, TradeSystem.GetDrams(worker));
        }
    }
}
