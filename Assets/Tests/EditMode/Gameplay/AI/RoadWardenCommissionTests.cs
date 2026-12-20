using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAppointmentTests;
using static CavesOfOoo.Tests.RoadWardenHiringTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenCommissionTests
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

        static WatchCommissionPart Coordinator(Yard y, Entity customer)
        {
            var desk = RoadWardenDeskTests.Desk(y, customer);
            var calendar = TurnManager.World = new Entity { ID = "calendar", BlueprintName = "World" };
            calendar.AddPart(new JourneySchedulePart());
            desk.ParentEntity.AddPart(new WatchDispatchPart { Calendar = calendar });
            var review = new WatchCommissionPart { Desk = desk.ParentEntity, ID = "yard", Next = 0 };
            review.Roster.Add(y.Worker);
            calendar.AddPart(review);
            Assert.True(y.F.Zone.RemoveEntity(y.F.Player));
            var away = new Zone("Overworld.0.1.0");
            y.F.Manager.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            return review;
        }

        static WatchSupportPart Demand(WatchCommissionPart review, Entity purse, int share, Entity signer = null)
        {
            var support = new WatchSupportPart { Desk = review.Desk, Signer = signer ?? purse, GrantID = "approval",
                Maximum = share, NextBest = share, Expected = 140, Frequency = WorldClock.DayLengthTicks, KnownUntil = 24000 };
            purse.AddPart(support);
            return support;
        }

        [Test]
        public void TwoPrivateBidsCanRequestOnlyTheMissingFundsFromTown()
        {
            using var y = new Yard(false);
            var a = Sponsor(y);
            var b = Sponsor(y, 18);
            var review = Coordinator(y, a);
            Demand(review, a, 2);
            Demand(review, b, 2);
            review.Review(0);
            Assert.AreEqual(WatchDecision.Shortfall, review.Decision);
            Assert.AreEqual(2, review.Shortfall);
            Assert.IsNull(y.Board.Scheduled(100));
            Assert.AreEqual(14, TradeSystem.GetDrams(a));
            Assert.AreEqual(10, TradeSystem.GetDrams(b));
            var town = Sponsor(y, 19);
            var mayor = Sponsor(y, 23);
            town.AddPart(new TownAccountPart { TownID = "ford" });
            town.AddPart(new TownSignerPart { Signer = mayor, GrantID = "approval" });
            Demand(review, town, 6, mayor);
            TurnManager.Active.AdvanceClock(12000);
            Assert.AreEqual(WatchDecision.Booked, review.Decision);
            Assert.AreEqual(1, review.Bookings);
            var opening = y.Board.Scheduled(12100);
            Assert.AreEqual(6, opening.Funding.Wage);
            foreach (var source in new[] { a, b, town }) Assert.AreEqual(2, opening.Funding.Pool.FindSource(source).Amount);
            Assert.AreEqual(10, TradeSystem.GetDrams(mayor));
            TurnManager.Active.AdvanceClock(300);
            Assert.AreEqual(6, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(2, town.GetPart<WorkGrantPart>().Used);
        }

        [TestCase("income")]
        [TestCase("revoked")]
        [TestCase("alternative")]
        [TestCase("traffic")]
        [TestCase("stale")]
        public void RenewalDependsOnCurrentTermsEvidenceAndActualFunds(string reason)
        {
            using var y = new Yard(false);
            var owner = Sponsor(y, limit: 12);
            var review = Coordinator(y, owner);
            var offer = Demand(review, owner, 6);
            if (reason == "income") TradeSystem.SetDrams(owner, 1);
            if (reason == "stale")
            {
                var rival = Sponsor(y, 17 + 1);
                rival.AddPart(new RenderPart { Visible = true });
                Assert.True(y.F.Zone.MoveEntity(rival, 17, 11));
                Assert.True(WayReportsPart.TryObserve(owner, new TravelPoint(y.F.Zone.ZoneID, 17, 11),
                    WayFinding.Seen, rival, out _));
                offer.Concern = rival.ID;
            }
            review.Review(0);
            Assert.AreEqual(reason == "income" ? WatchDecision.Shortfall : WatchDecision.Booked, review.Decision);
            TurnManager.Active.AdvanceClock(300);
            if (reason == "income") TradeSystem.SetDrams(owner, 8);
            if (reason == "revoked") owner.GetPart<WorkGrantPart>().Revoked = true;
            if (reason == "alternative") offer.NextBest = 1;
            if (reason == "traffic") offer.Expected = 300;
            TurnManager.Active.AdvanceClock(11700);
            Assert.AreEqual(reason == "income", y.Board.Scheduled(12100) != null);
            Assert.AreEqual(1, review.Bookings);
            Assert.AreEqual(6, owner.GetPart<WorkGrantPart>().Used);
            Assert.AreEqual(reason == "income" ? 2 : 8, TradeSystem.GetDrams(owner));
        }

        [TestCase("loss")]
        [TestCase("missed")]
        [TestCase("delayed")]
        public void ANewShiftMayHireReliefButNeverDuplicatesTheOriginal(string reason)
        {
            using var y = new Yard(false);
            var payer = Sponsor(y, limit: 12);
            var review = Coordinator(y, payer);
            Demand(review, payer, 6);
            review.Review(0);
            var first = y.Board.Scheduled(100);
            Assert.AreSame(y.Worker, first.Funding.Worker);
            var relief = Sponsor(y, 26, 0);
            relief.AddPart(new GuardDutyPart());
            relief.Statistics["Speed"] = new Stat { Name = "Speed", Owner = relief, BaseValue = 100, Max = 1000 };
            review.Roster.Add(relief);
            int interruption = reason == "loss" ? 140 : reason == "missed" ? 0 : 20;
            if (interruption > 0) TurnManager.Active.AdvanceClock(interruption);
            var resume = y.F.Zone.GetEntityCell(y.Worker);
            if (reason == "loss") CombatSystem.HandleDeath(y.Worker, null, y.F.Zone);
            else Assert.True(y.F.Zone.MoveEntity(y.Worker, 5, 10));
            TurnManager.Active.AdvanceClock(300 - interruption);
            Assert.True(first.Closed && first.Funding.Closed);
            Assert.AreEqual(reason == "loss" ? 40 : 0, first.ServiceTicks);
            Assert.AreEqual(1, review.Bookings);
            TurnManager.Active.AdvanceClock(11700);
            var second = y.Board.Scheduled(12100);
            Assert.NotNull(second, review.Decision.ToString());
            Assert.AreSame(relief, second.Funding.Worker);
            Assert.AreEqual(2, review.Bookings);
            review.Review(12000);
            Assert.AreEqual(2, review.Bookings);
            if (reason == "delayed")
            {
                Assert.True(WorkerCalendarPart.Holds(y.Worker, first.ID, "yard"));
                TurnManager.Active.AdvanceClock(100);
                Assert.True(second.Serving);
                Assert.False(y.Area.Contains(resume));
                Assert.True(y.F.Zone.MoveEntity(y.Worker, resume.X, resume.Y));
            }
            TurnManager.Active.AdvanceClock(400);
            var traveling = relief.GetPart<JourneyPart>();
            Assert.True(second.Journey.Returned, $"New {y.F.Zone.GetEntityPosition(relief)}, step {traveling?.Cursor}, "
                + $"last {traveling?.LastStep.Outcome}, rest {second.Journey.RestingSince}, serving {second.Serving}, "
                + $"closed {second.Closed}, former {y.F.Zone.GetEntityPosition(y.Worker)} at {y.Worker.GetPart<JourneyPart>()?.Cursor}");
            Assert.AreEqual(6, TradeSystem.GetDrams(relief));
            if (reason == "delayed") Assert.True(first.Journey.Returned);
        }
    }
}
