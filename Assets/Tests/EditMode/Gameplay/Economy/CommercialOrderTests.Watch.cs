using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CommercialOrderTests
    {
        const string Joint = "yard.watch";

        [TestCase("absent")] [TestCase("staffed")]
        public void JointRoadWatchAnActualDefenseCanPreventTheSameAttemptedHit(string coverage)
        {
            var run = Yard(true, size: 6);
            var east = buyer.SpatialZone;
            var board = Patrol(east, coverage);
            var guard = board.Find(Joint)?.Funding.Worker;
            if (guard != null)
            {
                guard.GetStat("Strength").BaseValue = 40;
                guard.GetStat("Agility").BaseValue = 80;
                var blade = Factory.CreateEntity("Dagger");
                Assert.True(guard.GetPart<InventoryPart>().AddObject(blade));
                Assert.True(guard.GetPart<InventoryPart>().Equip(blade, "Hand"));
            }
            Clock.AdvanceClock(12);
            var latch = new LockPart { KeyId = "sealed" };
            run.Box.AddPart(latch);
            Clock.AdvanceClock(207);
            Assert.True(worker.GetPart<CargoRoutePart>().ParkedAtCounter);
            var attacker = Factory.CreateEntity("GleanersPorter");
            attacker.SetTag("Faction", "Robber");
            attacker.GetPart<BrainPart>().CurrentZone = east;
            attacker.GetStat("Hitpoints").BaseValue = 1;
            Assert.True(east.AddEntity(attacker, 3, 9));
            if (guard != null)
            {
                guard.GetPart<BrainPart>().SetPersonallyHostile(attacker, false);
                guard.GetPart<BrainPart>().Target = null;
            }
            MessageLog.Clear();
            Assert.True(CargoProtectionRules.CanStrikeRunners(sled, attacker, east));
            Clock.AdvanceClock(31);
            bool strike = !CombatSystem.IsDeathHandled(attacker)
                && CargoProtectionRules.CanStrikeRunners(sled, attacker, east);
            if (strike)
            {
                var hit = new Damage(6);
                hit.AddAttribute("Bludgeoning");
                DestructionSystem.RouteDamage(sled, hit, attacker, east);
            }
            Assert.AreEqual(guard == null, strike);
            if (guard != null) Assert.Greater(guard.GetPart<WatchVisitPart>().Attempts, 0);
            Assert.AreEqual(strike, sled.GetPart<CargoFittingsPart>().RunnerFault);
            Assert.True(latch.IsLocked);
            Assert.AreEqual(0, MessageLog.Count);
        }

        [Test] public void JointRoadWatchAddsNoCapacityAndCannotSpendOverweightFreight()
        {
            var run = Yard(true, size: 20);
            var desk = Patrol(buyer.SpatialZone, "staffed");
            Clock.AdvanceClock(12);
            Assert.AreEqual(0, run.Departures);
            Assert.AreEqual(ServiceHold.Passage, run.Hold);
            Assert.True(desk.Find(Joint).Funding != null);
            Assert.AreEqual(150, TradeSystem.GetDrams(buyer));
            Assert.False(sled.GetPart<CargoFittingsPart>().RunnerFault);
            Assert.False(WorkerCalendarPart.Booked(worker));
            Assert.False(run.Box.HasPart<CargoLeasePart>());
            Assert.IsEmpty(run.Box.GetPart<ContainerPart>().Contents);
        }

        GuardContractPart Patrol(Zone east, string coverage)
        {
            Entity Person(int x, int y)
            {
                var person = Factory.CreateEntity("GleanersPorter");
                Assert.True(east.AddEntity(person, x, y));
                person.GetPart<BrainPart>().CurrentZone = east;
                person.GetPart<BrainPart>().ClearGoals();
                TradeSystem.SetDrams(person, 0);
                return person;
            }

            var merchant = Person(7, 8);
            var town = Person(8, 8);
            var steward = Person(9, 8);
            town.AddPart(new TownAccountPart { TownID = "east" });
            town.AddPart(new TownSignerPart { Signer = steward, GrantID = "town" });
            var guard = Person(3, 9);
            guard.AddPart(new GuardDutyPart());
            guard.AddPart(new WayReportsPart());
            var board = new GuardContractPart();
            merchant.AddPart(board);
            merchant.AddPart(new WatchDispatchPart { Calendar = TurnManager.World });
            var window = new ShiftWindow(220, 300);

            WorkPledge Share(Entity purse, Entity signer, string id)
            {
                TradeSystem.SetDrams(purse, 10);
                var grant = new WorkGrantPart { GrantID = id, Purpose = GuardContractPart.Purpose,
                    Expires = 500, Limit = 3, PerJob = 3 };
                purse.AddPart(grant);
                return grant.Offer(signer, GuardContractPart.Purpose, window, 3);
            }

            var shares = new[] { Share(merchant, merchant, "merchant"), Share(town, steward, "town") };
            if (coverage == "absent") return board;
            Assert.True(PatrolArea.TryBind("east approach", 1, east, guard,
                new[] { east.GetCell(4, 9), east.GetCell(4, 10) }, east.GetCell(3, 9), east.GetCell(5, 9), out var area));
            var quote = board.Quote(Joint, "relief", guard, area, window, 200, 259, 10, 6, shares);
            Assert.NotNull(quote);
            Assert.True(BusinessAction.Try(tx => board.TryHire(quote, tx)));
            Assert.AreEqual(7, TradeSystem.GetDrams(town));
            Assert.AreEqual(7, TradeSystem.GetDrams(merchant));
            return board;
        }

        [TestCase("absent", false)]
        [TestCase("staffed", false)]
        [TestCase("late", false)]
        [TestCase("absent", true)]
        [TestCase("staffed", true)]
        [TestCase("late", true)]
        [TestCase("staffed", false, false)]
        [TestCase("staffed", false, true, false)]
        [TestCase("late", true, true, false)]
        public void JointRoadWatchProtectsANonpayerWithoutReceivingFreightAuthority(string coverage, bool fitted, bool permitted = true, bool resume = true)
        {
            var run = Yard(true, fitted, size: 6);
            var gear = sled.GetPart<CargoFittingsPart>();
            gear.Guard = fitted ? 1 : 0;
            var box = run.Box;
            var east = buyer.SpatialZone;
            var wall = Factory.CreateEntity("Wall");
            Assert.True(Zone.AddEntity(wall, 78, 10));
            var board = Patrol(east, coverage);
            var pack = worker.GetPart<InventoryPart>();
            foreach (string supply in new[] { Timber, "KnotflaxCord", "Hatchet", "IronKey" })
                Assert.True(pack.AddRetrievedObject(Factory.CreateEntity(supply)));
            var key = pack.Objects.Single(e => e.BlueprintName == "IronKey");
            if (!key.HasPart<KeyPart>()) key.AddPart(new KeyPart());
            key.GetPart<KeyPart>().KeyId = "sealed";
            // Authorize before departure. Neither a casualty report nor
            // the distant sponsor learns about the damage in real time.
            if (permitted)
            {
                Assert.True(sled.GetPart<CargoPermitPart>().Assign(seller, worker, CargoUse.Repair | CargoUse.Haul, 1000));
                Assert.True(box.GetPart<CargoPermitPart>().Assign(seller, worker,
                    CargoUse.Open | CargoUse.Deposit | CargoUse.Withdraw | CargoUse.Haul, 1000));
            }
            worker.AddPart(new CrewCargoCarePart { MayRepair = true, MayUnlock = true, NotBefore = 260 });
            worker.AddPart(new WatchAidRequestPart());

            Clock.AdvanceClock(1);
            Assert.AreEqual(1, run.Departures, YardState(run));
            var trip = worker.GetPart<JourneyPart>();
            Assert.True(trip.Steps.Any(p => p.Y != 10));
            Assert.False(trip.Steps.Contains(new TravelPoint(Zone.ZoneID, 78, 10)));
            var main = buyer.GetPart<CommercialOrderPart>();
            var second = Extra(box, worker, "extra", out var customer);
            Assert.NotNull(second);
            CommercialOrderPart other = null;
            Assert.True(BusinessAction.Try(t => CommercialOrderPart.TryBook(second, t, out other)));
            Assert.AreEqual(main.DutyID, other.DutyID);
            Assert.AreEqual(88, TradeSystem.GetDrams(customer));
            Assert.AreEqual(2, box.Parts.OfType<CargoSpacePart>().Count());
            Assert.False(WorkerCalendarPart.Available(worker, "relief", board.ParentEntity.ID, 200, 310));
            Clock.AdvanceClock(11);
            Assert.AreEqual(CommercialPhase.InTransit, main.Phase);
            Assert.True(BusinessAction.Try(tx => other.TryCancel(tx, false)));
            Assert.False(BusinessAction.Try(tx => other.TryCancel(tx, false)));
            Assert.AreEqual(100, TradeSystem.GetDrams(customer));
            Assert.AreEqual(main.OrderID, box.Parts.OfType<CargoSpacePart>().Single().OrderID);
            Assert.AreSame(main.Cargo, box.GetPart<ContainerPart>().Contents.Single());
            var latch = new LockPart { KeyId = "sealed" };
            box.AddPart(latch);
            while (Clock.TickCount < 200 && worker.GetPart<CargoRoutePart>()?.ParkedAtCounter == false)
                Clock.AdvanceClock(1);
            Assert.True(worker.GetPart<CargoRoutePart>()?.ParkedAtCounter, YardState(run));
            Assert.AreSame(east, worker.SpatialZone);
            Assert.AreEqual(CommercialPhase.InTransit, main.Phase);
            Assert.True(latch.IsLocked);
            var injury = worker.GetStat("Hitpoints");
            injury.BaseValue = injury.Max - 1;
            worker.GetPart<WatchAidRequestPart>().Requested = true;
            MessageLog.Clear();
            var strike = new Damage(6);
            strike.AddAttribute("Bludgeoning");
            using (MessageLog.WithoutObserver()) DestructionSystem.RouteDamage(sled, strike, null, east);
            Assert.AreEqual(!fitted, gear.RunnerFault);
            Assert.AreEqual(permitted, CargoPermitPart.Allows(sled, worker, CargoUse.Repair));
            Assert.AreEqual(permitted, CargoPermitPart.Allows(box, worker, CargoUse.Open));
            Clock.AdvanceClock(199 - Clock.TickCount);
            Assert.True(latch.IsLocked);
            Assert.AreEqual(-1, worker.GetPart<CrewCargoCarePart>().LastRepair);
            Assert.False(worker.GetPart<WatchAidRequestPart>().Answered);
            Assert.AreEqual(0, MessageLog.Count);
            string deskID = board.ParentEntity.ID;
            if (resume) run = ResumeYard();
            box = run.Box; east = buyer.SpatialZone;
            board = east.GetReadOnlyEntities().Single(e => e.ID == deskID).GetPart<GuardContractPart>();
            var call = worker.GetPart<WatchAidRequestPart>();
            var entry = board.Find(Joint);
            var barrier = Factory.CreateEntity("Wall");
            if (coverage == "late") Assert.True(east.AddEntity(barrier, 4, 9));
            Clock.AdvanceClock(32);
            if (coverage == "late")
            {
                Assert.False(call.Answered);
                Assert.True(east.RemoveEntity(barrier));
            }
            Clock.AdvanceClock(28);
            Assert.AreEqual(coverage != "absent", call.Answered);
            var receipt = worker.GetPart<CrewCargoCarePart>();
            Assert.True(box.GetPart<LockPart>().IsLocked);
            Assert.AreEqual(-1, receipt.LastRepair);
            Assert.AreEqual(-1, receipt.LastUnlock);
            if (entry != null)
            {
                var guard = entry.Funding.Worker;
                Assert.AreEqual(guard.ID, call.WitnessID);
                Assert.NotNull(guard.GetPart<WayReportsPart>().Find(call.ReportID));
                Assert.IsNull(seller.GetPart<WayReportsPart>()?.Find(call.ReportID));
                Assert.False(CargoPermitPart.Allows(box, guard, CargoUse.Open));
                Assert.False(CargoPermitPart.Allows(sled, guard, CargoUse.Repair));
                Assert.IsNull(KeyPart.FindAccessible(guard, "sealed", east));
            }
            Assert.AreEqual(0, MessageLog.Count);
            run.Paused = true;
            TurnManager.World.GetPart<JourneySchedulePart>().StopNewDepartures = true;
            Clock.AdvanceClock(400);
            if (!permitted)
            {
                Assert.True(sled.GetPart<CargoFittingsPart>().RunnerFault);
                Assert.True(box.GetPart<LockPart>().IsLocked);
                Assert.AreEqual(-1, receipt.LastRepair);
                Assert.AreEqual(-1, receipt.LastUnlock);
                Assert.AreEqual(CommercialPhase.InTransit, buyer.GetPart<CommercialOrderPart>().Phase);
                Assert.True(box.HasPart<CargoLeasePart>());
                Assert.True(WorkerCalendarPart.Booked(worker));
                Assert.AreEqual(0, TradeSystem.GetDrams(worker));
                Assert.True(entry.Journey.Returned);
                Assert.AreEqual(0, MessageLog.Count);
                return;
            }
            Assert.False(sled.GetPart<CargoFittingsPart>().RunnerFault);
            Assert.False(box.GetPart<LockPart>().IsLocked);
            Assert.AreEqual(!fitted, receipt.LastRepair >= 0);
            Assert.Greater(receipt.LastUnlock, receipt.LastRepair);
            Assert.True(worker.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == "Hatchet"));
            Assert.AreEqual(fitted, worker.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == "KnotflaxCord"));
            Assert.AreEqual(CommercialPhase.Accepted, buyer.GetPart<CommercialOrderPart>().Phase, YardState(run));
            Assert.False(WorkerCalendarPart.Booked(worker), YardState(run));
            Assert.AreSame(Zone, worker.SpatialZone);
            Assert.False(box.HasPart<CargoLeasePart>());
            Assert.AreEqual(2, TradeSystem.GetDrams(worker));
            Assert.AreEqual(1, run.Departures);
            if (entry != null)
            {
                TestContext.WriteLine($"{coverage} · fitted {fitted} · saved {resume} · served {entry.ServiceTicks} of 80 · earned {entry.Funding.Earned}");
                Assert.True(entry.Journey.Returned);
                Assert.True(entry.Funding.Closed);
                Assert.AreEqual(coverage == "staffed", entry.ServiceTicks == 80);
                Assert.AreEqual(6 * entry.ServiceTicks / 80, entry.Funding.Earned);
                Assert.AreEqual(entry.Funding.Earned, TradeSystem.GetDrams(entry.Funding.Worker));
                Assert.False(WorkerCalendarPart.Booked(entry.Funding.Worker));
            }
            Assert.AreEqual(0, MessageLog.Count);
        }
    }
}
