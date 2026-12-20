using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAppointmentTests;
using static CavesOfOoo.Tests.RoadWardenDispatchTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenEncounterTests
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

        static Entity Person(Yard y, Zone zone, int x, string id)
        {
            var person = y.F.Manager.Factory.CreateEntity("Creature");
            person.ID = id;
            person.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", Owner = person, BaseValue = 100, Max = 100 };
            person.GetPart<BrainPart>().CurrentZone = zone;
            Assert.True(zone.AddEntity(person, x, 10));
            return person;
        }

        [Test] public void AGuardSpendsOneActionOnTheSamePermittedEncounterWithOrWithoutAnObserver()
        {
            int seen = Contact(true, false);
            Assert.Less(seen, 100);
            Assert.AreEqual(seen, Contact(false, false));
            Assert.AreEqual(seen, Contact(false, true));
        }

        static int Contact(bool nearby, bool save)
        {
            using var y = new Yard(false);
            y.Worker.SetTag("Faction", "Watch");
            var post = BookSeam(y, extent: 3);
            var actor = y.Worker;
            actor.Statistics["Agility"] = new Stat { Owner = actor, Name = "Agility", BaseValue = 60, Max = 100 };
            actor.Statistics["Strength"] = new Stat { Owner = actor, Name = "Strength", BaseValue = 30, Max = 100 };
            if (!actor.HasPart<InventoryPart>()) actor.AddPart(new InventoryPart());
            var blade = y.F.Manager.Factory.CreateEntity("Dagger");
            Assert.True(actor.GetPart<InventoryPart>().AddObject(blade));
            Assert.True(actor.GetPart<InventoryPart>().Equip(blade, "watch-kit"));
            if (nearby)
            {
                Assert.True(y.F.Zone.TryTransferEntityTo(y.F.Player, post, 3, 13));
                y.F.Manager.SetActiveZone(post);
                SettlementRuntime.ActiveZone = post;
            }
            else Leave(y, false);
            TurnManager.Active.AdvanceClock(19);
            var enemy = Person(y, post, 2, "raider");
            var passerby = Person(y, post, 3, "visitor");
            passerby.GetPart<BrainPart>().SetPersonallyHostile(enemy, false);
            actor.GetPart<BrainPart>().SetPersonallyHostile(enemy, false);
            actor.GetPart<BrainPart>().Target = null; // Prior grievance, no current pursuit at check-in.
            MessageLog.Clear();
            TurnManager.Active.AdvanceClock(1);
            var visit = actor.GetPart<WatchVisitPart>();
            Assert.AreEqual(1, visit.Attempts);
            Assert.AreEqual("raider", visit.ObservedThreat);
            Assert.AreEqual("visitor", visit.ObservedBeneficiary);
            Assert.AreEqual(20, visit.ObservedAt);
            Assert.AreEqual((1, 10), post.GetEntityPosition(actor));
            if (!nearby) Assert.AreEqual(0, MessageLog.Count);
            if (save)
            {
                Resume(y);
                actor = y.Worker;
                visit = actor.GetPart<WatchVisitPart>();
                Assert.AreEqual(1, visit.Attempts);
                Assert.AreEqual(20, visit.ObservedAt);
                Assert.AreEqual((2, 10), (visit.ObservedX, visit.ObservedY));
                enemy = actor.SpatialZone.GetAllEntities().Single(e => e.ID == "raider");
            }
            Assert.AreEqual(blade.ID, actor.GetPart<InventoryPart>().EquippedItems["watch-kit"].ID);
            int hp = enemy.GetStatValue("Hitpoints");
            Assert.True(enemy.ApplyEffect(new UnderTheClothEffect()));
            TurnManager.Active.AdvanceClock(16);
            Assert.AreEqual(1, visit.Attempts);
            Assert.AreEqual(hp, enemy.GetStatValue("Hitpoints"));
            Assert.True(actor.GetPart<BrainPart>().IsPersonallyHostileTo(enemy));
            Assert.AreEqual(6, y.Board.Find("watch").Funding.Earned);
            return hp;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DistantUnsupportedThreatHoldsWithoutUnseenAttackOrPay(bool save)
        {
            using var y = new Yard(false);
            var post = BookSeam(y, extent: 3);
            Leave(y, false);
            TurnManager.Active.AdvanceClock(19);
            var enemy = Person(y, post, 3, "raider");
            y.F.Brain.SetPersonallyHostile(enemy, false);
            y.F.Brain.Target = null;
            TurnManager.Active.AdvanceClock(4);
            Assert.True(y.Worker.GetPart<WatchVisitPart>().Unresolved);
            if (save)
            {
                Resume(y);
                post = y.Worker.SpatialZone;
                enemy = post.GetAllEntities().Single(e => e.ID == "raider");
            }
            TurnManager.Active.AdvanceClock(5);
            var visit = y.Worker.GetPart<WatchVisitPart>();
            Assert.True(visit.Unresolved);
            Assert.AreEqual(0, visit.Attempts);
            Assert.AreEqual(100, enemy.GetStatValue("Hitpoints"));
            Assert.AreEqual((1, 10), post.GetEntityPosition(y.Worker));
            Assert.AreEqual(0, y.Board.Find("watch").ServiceTicks);
            Assert.True(post.RemoveEntity(enemy));
            y.Board.ObserveLocal(post);
            Assert.False(visit.Unresolved);
            Assert.AreEqual("raider", visit.ObservedThreat);
            TurnManager.Active.AdvanceClock(8);
            Assert.AreEqual(8, y.Board.Find("watch").ServiceTicks);
            Assert.AreEqual(3, y.Board.Find("watch").Funding.Earned);
        }

        [Test] public void UnseenCasualtyLeavesARealGapUntilTheBookedDeadline()
        {
            using var y = new Yard(false);
            var post = BookSeam(y);
            Leave(y, false);
            TurnManager.Active.AdvanceClock(28);
            var booking = y.Board.Find("watch");
            Assert.True(booking.Serving);
            CombatSystem.HandleDeath(y.Worker, null, post);
            Assert.False(booking.Serving);
            Assert.AreSame(booking, y.Board.Scheduled(29));
            Assert.AreEqual(4, TradeSystem.GetDrams(booking.Funding.Payer));
            Resume(y);
            booking = y.Board.Find("watch");
            Assert.True(CombatSystem.IsDeathHandled(booking.Funding.Worker));
            TurnManager.Active.AdvanceClock(8);
            Assert.AreEqual(8, booking.ServiceTicks);
            Assert.AreEqual(3, booking.Funding.WageDue);
            Assert.AreEqual(7, TradeSystem.GetDrams(booking.Funding.Payer));
            Assert.IsNull(y.Board.Scheduled(36));
        }

        [Test]
        public void AllyAlertIsNotPersonalAggressionAndARealSightingTravelsOnlyByReport()
        {
            using var y = new Yard(false);
            var guard = y.Worker;
            guard.SetTag("Faction", "Watch");
            guard.GetPart<BrainPart>().Passive = false;
            guard.AddPart(new CombatTacticsPart { AssistAllies = true });
            guard.AddPart(new WayReportsPart());
            var post = BookSeam(y);
            Leave(y, false);
            TurnManager.Active.AdvanceClock(20);
            var duty = guard.GetPart<GuardDutyPart>();
            var visit = guard.GetPart<WatchVisitPart>();
            var caller = Person(y, post, 3, "caller");
            Assert.True(post.MoveEntity(caller, 1, 11));
            caller.SetTag("Faction", "Watch");
            caller.AddPart(new CombatTacticsPart { AssistAllies = true });
            var rival = Person(y, post, 2, "rival");
            rival.SetTag("Faction", "Strangers");
            if (!rival.HasPart<RenderPart>()) rival.AddPart(new RenderPart());
            rival.GetPart<RenderPart>().Visible = true;
            caller.GetPart<BrainPart>().SetPersonallyHostile(rival);
            Assert.False(guard.GetPart<BrainPart>().IsPersonallyHostileTo(rival));
            Assert.False(GuardResponsePolicy.CanIntervene(duty, rival, post, out _));
            TurnManager.Active.AdvanceClock(4);
            Assert.AreEqual(0, visit.Attempts);
            Assert.IsNull(visit.ReportID);
            rival.GetPart<BrainPart>().SetPersonallyHostile(guard, false);
            CombatSystem.ApplyDamage(guard, 1, rival, post);
            Assert.AreEqual(24, visit.AttackedAt);
            Assert.True(GuardResponsePolicy.CanIntervene(duty, rival, post, out _));
            TurnManager.Active.AdvanceClock(4);
            Assert.AreEqual(1, visit.Attempts);
            Assert.NotNull(visit.ReportID);
            Assert.IsNull(caller.GetPart<WayReportsPart>()?.Latest(WayFinding.Seen, rival.ID));
            Assert.True(WayReportsPart.TryShare(guard, caller, visit.ReportID));
            var report = caller.GetPart<WayReportsPart>().Latest(WayFinding.Seen, rival.ID);
            Assert.AreEqual(guard.ID, report.SourceID);
            Assert.AreEqual(28, report.Observed);
            Assert.False(guard.GetPart<BrainPart>().IsPersonallyHostileTo(rival));
            Assert.True(rival.ApplyEffect(new UnderTheClothEffect()));
            TurnManager.Active.AdvanceClock(8);
            Assert.AreEqual(1, visit.Attempts);
            Assert.False(visit.DirectAggression(duty, rival));
            Assert.False(guard.GetPart<BrainPart>().IsPersonallyHostileTo(rival));
        }

        [TestCase("served")]
        [TestCase("revoked")]
        [TestCase("expired")]
        [TestCase("removed")]
        [TestCase("refused")]
        public void IndependentRoadsideMealCanDisappearWithoutCancelingTheGuardContract(string mode)
        {
            using var y = new Yard(false);
            y.Worker.AddPart(new TravelMemoryPart());
            y.Worker.AddPart(new RoadsideVisitorPart { AllowedService = "Meal" });
            BookSeam(y);
            TradeSystem.SetDrams(y.F.Player, 5);
            TradeSystem.SetDrams(y.Worker, mode == "refused" ? 0 : 2);
            TurnManager.Active.AdvanceClock(1);
            var zone = y.F.Zone;
            var at = zone.GetEntityCell(y.Worker);
            Assert.True(zone.MoveEntity(y.F.Player, at.X - 1, at.Y));
            var box = RoadsideTests.Fixture(y.F.Manager, zone, y.F.Player, "CampBox", at.X - 1, at.Y - 1);
            var meat = y.F.Manager.Factory.CreateEntity("DriedMeat");
            Assert.True(box.GetPart<ContainerPart>().AddItem(meat));
            RoadsideTests.Post(y.F.Player, box, "Meal", 1);
            if (mode == "expired") box.GetPart<RoadsideOfferPart>().Until = 2;
            if (mode == "removed") Assert.True(zone.RemoveEntity(box));
            if (mode == "revoked") RoadsideTests.Post(y.F.Player, box, "Meal", -1);
            y.Worker.GetStat("Hitpoints").BaseValue = 70;
            Leave(y, false);
            TurnManager.Active.AdvanceClock(3);
            Resume(y);
            var visitor = y.Worker.GetPart<RoadsideVisitorPart>();
            Assert.AreEqual(mode == "served" ? 1 : 0, visitor.Purchases);
            Assert.AreEqual(mode == "served" ? 1 : 0, visitor.Paid);
            Assert.AreEqual(mode == "served" ? 6 : 5, TradeSystem.GetDrams(y.F.Player));
            Assert.AreEqual(mode == "served" ? 1 : 0, y.Worker.GetPart<TravelMemoryPart>().Events.Count);
            TurnManager.Active.AdvanceClock(60);
            Assert.True(y.Board.Find("watch").Journey.Returned);
            Assert.AreEqual(6, y.Board.Find("watch").Funding.Earned);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AssignedApproachRetainsTheActualMealFeeAndServingAcrossContinue(bool healthy)
        {
            using var y = new Yard(false);
            y.Worker.AddPart(new TravelCarePart());
            y.Worker.AddPart(new TravelMemoryPart());
            BookSeam(y);
            TradeSystem.SetDrams(y.F.Player, 5);
            TradeSystem.SetDrams(y.Worker, 2);
            TurnManager.Active.AdvanceClock(1);
            var box = TravelCareTests.Offer(y.F.Manager, y.F.Zone, y.F.Player, y.Worker, 1);
            if (!healthy) y.Worker.GetStat("Hitpoints").BaseValue = 70;
            Leave(y, false);
            TurnManager.Active.AdvanceClock(3);
            Resume(y);
            var care = y.Worker.GetPart<TravelCarePart>();
            box = y.F.Zone.GetAllEntities().Single(e => e.ID == box.ID);
            var memories = y.Worker.GetPart<TravelMemoryPart>();
            Assert.AreEqual(healthy ? 0 : 1, memories.Events.Count);
            if (!healthy)
            {
                var meal = memories.Latest(TravelAct.Meal, y.F.Player.ID);
                Assert.AreEqual(1, meal.Fee);
                Assert.AreEqual(y.F.Zone.GetEntityCell(box), y.F.Zone.GetCell(meal.At.X, meal.At.Y));
            }
            Assert.AreEqual(healthy ? 0 : 1, care.Meals);
            Assert.AreEqual(healthy ? 0 : 1, care.Paid);
            Assert.AreEqual(healthy ? 5 : 6, TradeSystem.GetDrams(y.F.Player));
            Assert.AreEqual(healthy ? 2 : 1, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(healthy ? 2 : 1, BarterDeal.Units(box.GetPart<ContainerPart>().Contents.Single()));
            TurnManager.Active.AdvanceClock(60);
            Assert.True(y.Board.Find("watch").Journey.Returned);
            Assert.AreEqual(6, y.Board.Find("watch").Funding.Earned);
        }

        [Test]
        public void AnsweringOneCasualtyIsWorkButLeavesTwoTravelersWithoutImmediateHelp()
        {
            using var y = new Yard(false);
            y.Worker.AddPart(new TravelMemoryPart());
            var zone = BookSeam(y, true);
            Leave(y, false);
            TurnManager.Active.AdvanceClock(19);
            var casualty = Person(y, zone, 2, "injured");
            if (!casualty.HasPart<RenderPart>()) casualty.AddPart(new RenderPart());
            casualty.GetPart<RenderPart>().Visible = true;
            var request = new WatchAidRequestPart { Requested = true };
            casualty.AddPart(request);
            casualty.GetStat("Hitpoints").BaseValue = 20;
            TurnManager.Active.AdvanceClock(1);
            Assert.True(request.Answered);
            Assert.AreEqual(request.ReportID, y.Worker.GetPart<TravelMemoryPart>()
                .Latest(TravelAct.AnsweredCall, casualty.ID).EvidenceID);
            var visit = y.Worker.GetPart<WatchVisitPart>();
            Assert.AreEqual(casualty.ID, visit.Aiding);
            Assert.AreEqual(20, casualty.GetStatValue("Hitpoints"));
            Assert.True(y.Board.Find("watch").Serving);
            var one = Person(y, zone, 4, "one");
            var two = Person(y, zone, 5, "two");
            var threat = Person(y, zone, 0, "raider");
            y.F.Brain.SetPersonallyHostile(threat, false);
            y.F.Brain.Target = null;
            var duty = y.Worker.GetPart<GuardDutyPart>();
            Assert.True(GuardResponsePolicy.CanIntervene(duty, threat, zone, out _));
            foreach (var arrival in new[] { one, two })
            {
                arrival.GetPart<BrainPart>().SetPersonallyHostile(threat, false);
                Assert.False(GuardCoverageRules.AbleToHelp(duty, threat, zone));
            }
            TurnManager.Active.AdvanceClock(4);
            Assert.IsNull(visit.Aiding);
            Assert.AreEqual(1, visit.Attempts);
            Assert.False(GuardCoverageRules.AbleToHelp(duty, threat, zone));
            Assert.AreEqual(4, y.Board.Find("watch").ServiceTicks);
        }

        [Test] public void AReliefWorkerCanReceiveTheSightingWithoutRememberingTheOriginalResponse()
        {
            using var y = new Yard(false);
            y.Worker.AddPart(new TravelMemoryPart());
            var zone = BookSeam(y, true);
            Leave(y, false);
            TurnManager.Active.AdvanceClock(19);
            var casualty = Person(y, zone, 2, "injured");
            if (!casualty.HasPart<RenderPart>()) casualty.AddPart(new RenderPart());
            casualty.GetPart<RenderPart>().Visible = true;
            var request = new WatchAidRequestPart { Requested = true };
            casualty.AddPart(request);
            casualty.GetStat("Hitpoints").BaseValue = 20;
            TurnManager.Active.AdvanceClock(1);
            Assert.True(request.Answered);
            var relief = Person(y, zone, 0, "relief");
            relief.AddPart(new TravelMemoryPart());
            Assert.IsNull(relief.GetPart<WayReportsPart>());
            Assert.True(WayReportsPart.TryShare(y.Worker, relief, request.ReportID));
            Resume(y);
            relief = y.Worker.SpatialZone.GetAllEntities().Single(e => e.ID == "relief");
            Assert.IsEmpty(relief.GetPart<TravelMemoryPart>().Events);
            var report = relief.GetPart<WayReportsPart>().Find(request.ReportID);
            Assert.AreEqual(y.Worker.ID, report.SourceID);
            Assert.AreEqual(casualty.ID, report.SubjectID);
            Assert.AreEqual(report.ID, y.Worker.GetPart<TravelMemoryPart>().Events.Single().EvidenceID);
            Assert.False(WayReportsPart.TryShare(y.Worker, relief, report.ID));
        }
    }
}
