using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CommercialOrderTests
    {
        const string TimberJob = "yard.posts";
        const string Timber = "SalvagedTimber";
        OverworldZoneManager yard;
        Entity client, sled;

        BulkFreightPart Yard(bool equipment, bool upgraded = false, int tickets = 100, int size = 20)
        {
            yard = OverworldZoneManager.CreateDetached(Factory, 64);
            yard.SetActiveZone(Zone);
            var east = new Zone("Overworld.11.10.0");
            yard.SetActiveZone(east);
            Assert.True(Zone.MoveEntity(worker, 76, 10));
            Assert.True(Zone.MoveEntity(seller, 76, 11));
            Assert.True(Zone.TryTransferEntityTo(buyer, east, 4, 11));
            client = Factory.CreateEntity("GleanersPorter");
            Assert.True(east.AddEntity(client, 5, 11));
            TradeSystem.SetDrams(client, 600);
            TradeSystem.SetDrams(buyer, 150);
            TradeSystem.SetDrams(worker, 0);
            worker.GetPart<BrainPart>().CurrentZone = Zone;
            worker.GetPart<BrainPart>().ClearGoals();
            for (int i = 0; i < 5; i++)
            {
                var pile = Factory.CreateEntity(Timber);
                pile.GetPart<StackerPart>().StackCount = 20;
                Assert.True(Source.AddRetrievedObject(pile));
            }
            Assert.AreEqual(100, CommercialStock.Read(seller, Timber).Available);
            Assert.AreEqual(0, CommercialStock.Read(buyer, Timber).Available);
            buyer.AddPart(new ShopSupplyPart { Use = TimberJob, Goods = Timber, Target = 20,
                LandedLimit = 6, Site = east.ZoneID });
            buyer.AddPart(new PaidCounterWorkPart { Customer = client, Use = TimberJob, Tickets = tickets, Fee = 6 });
            var request = new BulkFreightPart
            {
                ID = "posts", Supplier = seller, Counter = buyer, Worker = worker, Customer = client, Purpose = TimberJob,
                StanceX = 4, StanceY = 10, ParkingX = 3, ParkingY = 10, Wage = 2, Batch = size,
                NextTick = 1, Corridor = new[] { Zone.ZoneID, east.ZoneID }
            };
            if (equipment)
            {
                request.Box = Box(true, x: 75, y: 10);
                sled = request.Box.GetPart<SledLoadPart>().Sled;


                Assert.True(CargoSledSupport.Paired(request.Box, sled));
                request.Box.GetPart<CargoPermitPart>().Assign(seller, worker,
                    CargoUse.Deposit | CargoUse.Withdraw | CargoUse.Haul, int.MaxValue);
                sled.GetPart<CargoPermitPart>().Assign(seller, worker, CargoUse.Haul, int.MaxValue);
                if (upgraded) sled.GetPart<CargoFittingsPart>().Frame = 1;
            }
            var home = new Zone("Overworld.10.10.1");
            Assert.True(Zone.TryTransferEntityTo(Actor, home, 2, 2));
            yard.SetActiveZone(home); SettlementRuntime.ActiveZone = home;
            Clock.RestoreSavedState(0, true, Actor, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = 1000 } });
            TurnManager.World = new Entity { ID = "trade-yard" };
            TurnManager.World.SetTag("WorldEntity");
            TurnManager.World.AddPart(new JourneySchedulePart());
            TurnManager.World.AddPart(request);
            return request;
        }

        string YardState(BulkFreightPart duty)
        {
            var journey = worker.GetPart<JourneyPart>();
            var order = buyer.GetPart<CommercialOrderPart>();
            return $"hold={duty.Hold} stage={worker.GetPart<FreightStopsPart>()?.Stage} phase={order?.Phase} "
                + $"step={journey?.Cursor} result={journey?.LastStep.Outcome} pos={worker.SpatialZone?.ZoneID}";
        }

        BulkFreightPart ResumeYard()
        {
            var state = GameSessionState.Capture("bulk", "test", yard, Clock, Actor, world: TurnManager.World);
            var restored = HotbarSaveFixture.RoundTrip(state);
            TurnManager.World = restored.World;
            Clock = restored.TurnManager; Actor = restored.Player; yard = restored.ZoneManager;
            SettlementRuntime.ActiveZone = yard.ActiveZone;
            var request = restored.World.GetPart<BulkFreightPart>();
            buyer = request.Counter; worker = request.Worker; client = request.Customer; seller = request.Supplier;
            Zone = seller.SpatialZone;
            sled = request.Box?.GetPart<SledLoadPart>()?.Sled;
            return request;
        }

        [TestCase(false, false)] [TestCase(false, true)] [TestCase(true, false)]
        public void AnActualBlowEitherHitsTheGuardOrRequiresAPaidRepair(bool guard, bool revoke)
        {
            var duty = Yard(true, true);
            duty.RepairFee = 8;
            var gear = sled.GetPart<CargoFittingsPart>();
            gear.Guard = guard ? 1 : 0;
            var hit = new Damage(6);
            hit.AddAttribute("Bludgeoning");
            DestructionSystem.RouteDamage(sled, hit, seller, Zone);
            Assert.AreEqual(!guard, gear.RunnerFault);
            var pack = worker.GetPart<InventoryPart>();
            foreach (var kind in new[] { Timber, "KnotflaxCord", "Hatchet" })
                Assert.True(pack.AddRetrievedObject(Factory.CreateEntity(kind)));
            var permit = sled.GetPart<CargoPermitPart>();
            Assert.True(permit.Assign(seller, worker, CargoUse.Haul | CargoUse.Repair, int.MaxValue));
            Clock.AdvanceClock(1);
            if (!guard)
            {
                Assert.AreEqual(0, duty.Departures);
                Assert.NotNull(worker.GetPart<CargoRepairDutyPart>(), YardState(duty));
                Assert.AreEqual(92, TradeSystem.GetDrams(seller));
                Assert.Zero(TradeSystem.GetDrams(worker));
                if (revoke) Assert.True(permit.Revoke(seller));
            }
            duty = ResumeYard();
            Clock.AdvanceClock(500);
            gear = sled.GetPart<CargoFittingsPart>();
            pack = worker.GetPart<InventoryPart>();
            Assert.AreEqual(revoke, gear.RunnerFault, YardState(duty));
            Assert.AreEqual(revoke || guard, pack.Objects.Any(e => e.BlueprintName == Timber));
            Assert.AreEqual(revoke || guard, pack.Objects.Any(e => e.BlueprintName == "KnotflaxCord"));
            Assert.True(pack.Objects.Any(e => e.BlueprintName == "Hatchet"));
            Assert.False(WorkerCalendarPart.Booked(worker));
            if (guard)
            {
                Assert.AreEqual(1, duty.Departures);
                Assert.False(seller.HasPart<CargoRepairReceiptPart>());
                Assert.AreEqual(2, TradeSystem.GetDrams(worker));
            }
            else
            {
                var receipt = seller.GetPart<CargoRepairReceiptPart>();
                Assert.NotNull(receipt);
                Assert.AreEqual(!revoke, receipt.Repaired);
                Assert.AreEqual(revoke ? 100 : 92, TradeSystem.GetDrams(seller));
                Assert.AreEqual(revoke ? 0 : 8, TradeSystem.GetDrams(worker));
                Assert.IsNull(WorkEscrowPart.Find(seller, receipt.ID));
                Assert.False(CargoRepairDutyPart.TryHire(receipt.ID, seller, worker, sled, 8));
                Clock.AdvanceClock(WorldClock.DayLengthTicks);
                Assert.AreEqual(revoke ? 0 : 1, duty.Departures, YardState(duty));
                Assert.AreEqual(revoke ? 0 : 10, TradeSystem.GetDrams(worker));
            }
        }

        [Test] public void AReturnedSurvivorOfTheBoxedLoadIsStoredAndTheSearchIsPaidOnlyOnce()
        {
            var duty = Yard(true, true);
            Clock.AdvanceClock(12);
            var order = buyer.GetPart<CommercialOrderPart>();
            var roads = new EstablishedRoadPart();
            TurnManager.World.AddPart(roads);
            var trip = worker.GetPart<JourneyPart>();
            int turn = worker.GetPart<FreightStopsPart>().Counter;
            Assert.True(roads.Add(new EstablishedRoad("yard", 64, WalkPlan.PolicyVersion,
                trip.Steps.Take(turn + 1).ToArray(), trip.Steps.Skip(turn).ToArray())));
            Assert.True(order.HoldsLot(duty.Box));
            Assert.True(WayReportsPart.TryObserve(seller, trip.Current, WayFinding.Seen, worker, out _));
            CombatSystem.HandleDeath(worker, null, Zone);
            Assert.True(order.HoldsLot(duty.Box));
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(duty.Box, seller, Zone, "impact"));
            var rescuer = Place("GleanersPorter", 75, 12);
            rescuer.GetPart<BrainPart>().CurrentZone = Zone; rescuer.GetPart<BrainPart>().ClearGoals();
            var search = SearchCommissionPart.Post(seller, order, "yard", 3, 1000);
            Assert.NotNull(search);
            Assert.True(search.Hire(rescuer));
            duty = ResumeYard();
            Clock.AdvanceClock(400);
            search = TurnManager.World.GetPart<SearchCommissionPart>();
            Assert.AreEqual(SearchOutcome.Returned, search.Outcome);
            Assert.AreEqual(SearchOutcome.Recovered, search.Finding);
            Assert.AreEqual(3, TradeSystem.GetDrams(search.Agent));
            Assert.AreEqual(97, TradeSystem.GetDrams(seller));
            Assert.AreEqual(0, TradeSystem.GetDrams(worker));
            order = search.Order;
            Assert.AreEqual(20, BarterDeal.Units(order.Cargo));
            Assert.AreSame(seller, order.StoredAt);
            Assert.AreEqual(80, CommercialStock.Read(seller, Timber).Available);
            Assert.AreEqual(62, WorkEscrowPart.Find(buyer, order.OrderID).Amount);
            Assert.AreEqual(CommercialPhase.InTransit, order.Phase);
            Assert.False(search.Hire(search.Agent));
        }

        [TestCase(false, 15)] [TestCase(true, 20)]
        public void PackCapacityCanRequireSeparateTripsAndAStrongerPorterRestoresTheOriginalOffer(bool stronger, int first)
        {
            var duty = Yard(false);
            worker.GetStat("Strength").BaseValue = stronger ? 16 : 2;
            var existing = Factory.CreateEntity(Timber);
            existing.GetPart<StackerPart>().StackCount = 15;
            Assert.True(worker.GetPart<InventoryPart>().AddRetrievedObject(existing));
            int capacity = worker.GetPart<InventoryPart>().GetMaxCarryWeight() - 15;
            duty.AllowSplit = true;
            Clock.AdvanceClock(500);
            var sale = buyer.GetPart<CommercialOrderPart>();
            Assert.NotNull(sale, YardState(duty));
            Assert.AreEqual(System.Math.Min(20, capacity), sale.Units);
            Assert.AreEqual(CommercialPhase.Accepted, sale.Phase);
            Assert.AreEqual(first, sale.Units);

        }

        [TestCase(false)] [TestCase(true)]
        public void TheSmallPurchaseDoesNotDependOnBorrowedEquipment(bool boxed)
        {
            var duty = Yard(boxed, boxed, 1, 1);
            Clock.AdvanceClock(WorldClock.DayLengthTicks + 10);
            Assert.AreEqual(1, duty.Departures, YardState(duty));
            var sale = buyer.GetPart<CommercialOrderPart>();
            Assert.AreEqual(1, sale.Units);
            Assert.AreEqual(3, sale.Price);
            Assert.AreEqual(2, sale.Wage);
            Assert.AreEqual(1, buyer.GetPart<PaidCounterWorkPart>().Completed);
            TestContext.WriteLine($"small order boxed={boxed} receipt ticks={sale.ReceivedAt - sale.CollectedAt}");
        }

        [TestCase("withdrawn")] [TestCase("noMoney")] [TestCase("overloaded")] [TestCase("closed")]
        public void EquipmentCannotManufactureWork(string reason)
        {
            var duty = Yard(true, reason != "overloaded");
            if (reason == "withdrawn") Assert.True(client.SpatialZone.RemoveEntity(client));
            if (reason == "noMoney") TradeSystem.SetDrams(client, 0);
            if (reason == "closed") Place("Wall", 79, 10);
            if (reason == "closed")
            {
                for (int y = 0; y < Zone.Height; y++) if (y != 10) Place("Wall", 79, y);
            }
            Clock.AdvanceClock(500);
            Assert.Zero(duty.Departures, YardState(duty));
            Assert.Zero(TradeSystem.GetDrams(worker));
            Assert.AreEqual(150, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(100, CommercialStock.Read(seller, Timber).Available);
            Assert.False(WorkerCalendarPart.Booked(worker));
            Assert.False(duty.Box.HasPart<CargoLeasePart>());
        }

        [TestCase(false, false, false, 20)]
        [TestCase(true, true, false, 20)]
        [TestCase(true, false, true, 20)]
        [TestCase(false, false, false, 10)]
        public void OneHundredDaysOfFiniteWorkWithoutAVisit(bool box, bool upgrade, bool split, int size)
        {
            var duty = Yard(box, upgrade, size: size);
            duty.AllowSplit = split;
            Clock.AdvanceClock(30);
            duty = ResumeYard();
            Clock.AdvanceClock(470);
            Assert.AreEqual(1, duty.Departures, YardState(duty));
            Assert.AreEqual(CommercialPhase.Accepted, buyer.GetPart<CommercialOrderPart>().Phase, YardState(duty));
            Assert.False(worker.HasPart<JourneyPart>(), YardState(duty));
            Assert.False(worker.HasPart<CargoAssignmentPart>());
            Assert.False(WorkerCalendarPart.Booked(worker));
            Clock.AdvanceClock(100 * WorldClock.DayLengthTicks + 1 - Clock.TickCount);
            var sold = buyer.Parts.OfType<CommercialOrderPart>().Where(o => o.Purpose == TimberJob).ToList();
            var counter = buyer.GetPart<PaidCounterWorkPart>();
            Assert.AreEqual(100, counter.Completed, YardState(duty));
            Assert.AreEqual(100, sold.Sum(o => o.Units));
            Assert.AreEqual(duty.Departures, sold.Count);
            Assert.True(sold.All(o => o.Phase == CommercialPhase.Accepted && o.ReceivedAt < o.Deadline));
            Assert.Zero(CommercialStock.Read(seller, Timber).Available);
            Assert.Zero(CommercialStock.Read(buyer, Timber).Available);
            Assert.AreEqual(0, TradeSystem.GetDrams(client));
            Assert.AreEqual(100 + sold.Sum(o => o.Price), TradeSystem.GetDrams(seller));
            Assert.AreEqual(150 + counter.Earned - sold.Sum(o => o.Cost), TradeSystem.GetDrams(buyer));
            Assert.AreEqual(2 * sold.Count, TradeSystem.GetDrams(worker));
            Assert.True(Clock.WaitingForInput); Assert.AreSame(Actor, Clock.CurrentActor);
            Assert.AreEqual("Overworld.10.10.1", Actor.SpatialZone.ZoneID);
            TestContext.WriteLine($"trips={sold.Count} receipt ticks={sold.Sum(o => o.ReceivedAt - o.CollectedAt)} "
                + $"units={sold.Sum(o => o.Units)} wages={sold.Sum(o => o.Wage)} price={sold.Sum(o => o.Price)} "
                + $"buyer net={TradeSystem.GetDrams(buyer) - 150}");
        }
    }
}
