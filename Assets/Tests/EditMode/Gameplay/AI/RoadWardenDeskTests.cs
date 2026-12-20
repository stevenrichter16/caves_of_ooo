using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;
using static CavesOfOoo.Tests.RoadWardenAppointmentTests;
using static CavesOfOoo.Tests.RoadWardenHiringTests;
using static CavesOfOoo.Tests.RoadWardenSettlementTests;

namespace CavesOfOoo.Tests
{
    [TestFixture]
    public sealed class RoadWardenDeskTests
    {
        TurnManager old;
        Entity world;
        [SetUp] public void Start()
        {
            old = TurnManager.Active;
            world = TurnManager.World;
            TurnManager.World = null;
            FactionManager.Initialize();
        }
        [TearDown] public void Stop()
        {
            FactionManager.Reset();
            TurnManager.World = world;
            typeof(TurnManager).GetProperty("Active").SetValue(null, old);
        }

        internal static WatchDeskPart Desk(Yard y, Entity customer, Entity partner = null)
        {
            var board = y.Board.ParentEntity;
            board.AddPart(new PhysicsPart());
            board.AddPart(new RenderPart { Visible = true });
            board.AddPart(new ShiftSchedulePart { FirstStart = 100, Duration = 100, StopBefore = 24000 });
            var desk = new WatchDeskPart { Worker = y.Worker, Slot = Yard.Slot, Area = y.Area,
                Wage = 6, Grace = 10, Lead = 100, Rest = 20, MaxShifts = 2 };
            board.AddPart(desk);
            if (partner != null) board.AddPart(new WatchPartnerPart
                { Signer = partner, Payer = partner, GrantID = "approval", Share = 2 });
            var cell = y.F.Zone.GetEntityCell(board);
            cell.Explored = cell.IsVisible = true;
            if (!customer.HasPart<InventoryPart>()) customer.AddPart(new InventoryPart());
            Assert.True(y.F.Zone.MoveEntity(customer, 16, 11));
            TradeSystem.SetDrams(customer, 14);
            return desk;
        }

        static bool Choose(Yard y, Entity actor, InventoryAction row) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(y.Board.ParentEntity, row.Command), actor, y.F.Zone).Success;

        static InventoryAction Pick(Yard y, Entity actor, string prefix, string contains)
            => InventorySystem.GetActions(actor, y.Board.ParentEntity).Single(row =>
                row.Display.StartsWith(prefix, StringComparison.Ordinal) && row.Display.Contains(contains));

        [TestCase(true, false)]
        [TestCase(true, true)]
        [TestCase(false, false)]
        [TestCase(false, true)]
        public void SameOneOffActionAndReceiptWithoutAutomaticEnrollment(bool player, bool pool)
        {
            using var y = new Yard(false);
            var customer = player ? y.F.Player : Sponsor(y, 18);
            if (!player) Assert.True(y.F.Zone.RemoveEntity(y.F.Player));
            Assert.False(customer.HasPart<WatchRenewalPart>());
            Assert.False(y.Board.ParentEntity.HasPart<WatchDeskPart>());
            var partner = Sponsor(y);
            var desk = Desk(y, customer, partner);
            var view = new DescribeContext { Viewer = customer, Zone = y.F.Zone, Owner = y.Board.ParentEntity };
            StringAssert.Contains("Vacant", desk.DescribeState(view));
            string label = pool ? "Join" : "Hire";
            var action = Pick(y, customer, label, "once");
            StringAssert.Contains("time on watch", action.Hint);
            Assert.AreEqual(14, WorkEscrowPart.Spendable(customer));
            Assert.IsNull(y.Board.Scheduled(100));
            Assert.True(Choose(y, customer, action));
            Assert.False(Choose(y, customer, action));
            Assert.AreEqual(pool ? 10 : 8, TradeSystem.GetDrams(customer));
            Assert.AreEqual(pool ? 8 : 10, TradeSystem.GetDrams(partner));
            Assert.False(customer.HasPart<WatchRenewalPart>());
            Assert.IsNull(y.F.Brain.PartyLeader);
            string id = y.Board.Scheduled(100).ID;
            Serve(y, id: id);
            var post = y.F.Zone.GetEntityCell(y.Worker);
            post.IsVisible = false;
            StringAssert.DoesNotContain("can see", desk.DescribeState(view));
            if (!y.Worker.HasPart<RenderPart>()) y.Worker.AddPart(new RenderPart());
            y.Worker.GetPart<RenderPart>().Visible = true;
            post.Explored = post.IsVisible = true;
            StringAssert.Contains("can see", desk.DescribeState(view));
            post.IsVisible = false;
            Through(y, 150);
            var tx = new InventoryTransaction();
            Assert.True(y.Board.TryCancel(id, tx));
            tx.Commit();
            var lines = new List<string>();
            desk.AppendMenuStatus(view, lines);
            StringAssert.Contains(pool ? "cost 2 drams" : "cost 3 drams", string.Join(" ", lines));
            Assert.AreEqual(3, TradeSystem.GetDrams(y.Worker));
            Assert.AreEqual(pool ? 12 : 11, TradeSystem.GetDrams(customer));
            Assert.True(y.F.Zone.MoveEntity(customer, 2, 9));
            Assert.IsNull(desk.DescribeState(view));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExplicitDailyApprovalSurvivesContinueAndStopsOnlyFutureOffers(bool cancel)
        {
            using var y = new Yard(false);
            var player = y.F.Player;
            var desk = Desk(y, player);
            var daily = Pick(y, player, "Hire", "daily");
            StringAssert.Contains("Total cap 12 drams", daily.Hint);
            Assert.True(Choose(y, player, daily));
            Assert.AreEqual(8, TradeSystem.GetDrams(player));
            y.F.RoundTrip();
            player = y.F.Player;
            var order = player.GetPart<WatchRenewalPart>();
            desk = y.Board.ParentEntity.GetPart<WatchDeskPart>();
            Assert.True(order.Active);
            Assert.AreEqual(12100, order.Next);
            Assert.AreEqual(6, order.Grant.Used);
            var cell = y.F.Zone.GetEntityCell(y.Board.ParentEntity);
            cell.Explored = cell.IsVisible = true;
            if (cancel)
            {
                Assert.True(Choose(y, player, Pick(y, player, "Stop", "watch")));
                Assert.False(order.Active);
                Assert.True(order.Grant.Revoked);
                Assert.NotNull(y.Board.Scheduled(100));
                Assert.AreEqual(8, TradeSystem.GetDrams(player));
            }
            var first = y.Board.Scheduled(100).ID;
            Serve(y, id: first);
            Through(y, 200);
            var settlement = new InventoryTransaction();
            Assert.True(y.Board.TrySettle(first, settlement));
            settlement.Commit();
            y.Act(220); y.Act(230); y.Act(240); y.Act(250); y.Act(260);
            var release = new InventoryTransaction();
            Assert.True(y.Board.TryReleaseReturned(first, y.Worker, release));
            release.Commit();
            Through(y, 12000);
            var offer = desk.Propose(player, false, false, order);
            if (cancel) { Assert.IsNull(offer); return; }
            Assert.NotNull(offer);
            var tx = new InventoryTransaction();
            Assert.True(desk.Sign(offer, player, tx));
            tx.Commit();
            Assert.AreEqual(2, TradeSystem.GetDrams(player));
            Assert.NotNull(y.Board.Scheduled(12100));
            Assert.AreEqual(12, order.Grant.Used);
            Assert.False(order.Active);
        }

        [Test]
        public void PrivateSponsorCanRenewPooledTermsWithNoPlayerPresent()
        {
            using var y = new Yard(false);
            Assert.True(y.F.Zone.RemoveEntity(y.F.Player));
            var partner = Sponsor(y, 17);
            var customer = Sponsor(y, 18);
            var desk = Desk(y, customer, partner);
            Assert.True(Choose(y, customer, Pick(y, customer, "Join", "daily")));
            var order = customer.GetPart<WatchRenewalPart>();
            Assert.AreEqual(8, order.Grant.Limit);
            Assert.AreEqual(4, order.Grant.Used);
            Assert.AreEqual(2, partner.GetPart<WorkGrantPart>().Used);
            var first = y.Board.Scheduled(100).ID;
            Through(y, 200);
            var tx = new InventoryTransaction();
            Assert.True(y.Board.TrySettle(first, tx));
            tx.Commit();
            Assert.AreEqual(0, order.Grant.Used);
            Assert.AreEqual(0, partner.GetPart<WorkGrantPart>().Used);
            Through(y, 12000);
            var terms = desk.Propose(customer, true, false, order);
            Assert.NotNull(terms);
            tx = new InventoryTransaction();
            Assert.True(desk.Sign(terms, customer, tx));
            tx.Commit();
            Assert.NotNull(y.Board.Scheduled(12100));
            Assert.AreEqual(10, TradeSystem.GetDrams(customer));
            Assert.AreEqual(8, TradeSystem.GetDrams(partner));
            Assert.False(order.Active);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RevocationOrChangedTermsRefuseBeforeCommit(bool partner)
        {
            using var y = new Yard(false);
            var backer = Sponsor(y);
            var payer = y.F.Player;
            var desk = Desk(y, payer, backer);
            var quote = desk.Propose(payer, true, true);
            var tx = new InventoryTransaction();
            Assert.True(desk.Sign(quote, payer, tx));
            if (partner) backer.GetPart<WorkGrantPart>().Revoked = true;
            else desk.Wage++;
            Assert.Throws<InvalidOperationException>(() => tx.Commit());
            tx.Rollback();
            Assert.AreEqual(14, TradeSystem.GetDrams(payer));
            Assert.AreEqual(10, TradeSystem.GetDrams(backer));
            Assert.False(payer.HasPart<WorkGrantPart>());
            Assert.False(payer.HasPart<WatchRenewalPart>());
            Assert.False(y.Worker.HasPart<WorkerCalendarPart>());
            Assert.IsNull(y.Board.Scheduled(100));
        }
    }
}
