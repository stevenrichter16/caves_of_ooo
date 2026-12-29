using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        InventoryAction HireRow(Entity bench, Cell at) => WorldMenuLayout.Target(bench, at, player)
            .SingleOrDefault(a => a.Command?.StartsWith(ProductionBenchPart.HirePrefix) == true);

        bool HireFromMenu(Entity bench, Cell at, string command) =>
            InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(bench, command, at), player, at.ParentZone).Success;

        [TestCase(true), TestCase(false)]
        public void WorkshopHireRestoresScheduledGatheringAndProductionAcrossContinue(bool oil)
        {
            Open(64, true, 50, true, renewable: true);
            TradeSystem.SetDrams(player, 100);
            LocalSupplyPart Job() => (oil ? service.Home : service.Away).GetPart<LocalSupplyPart>();
            var original = Job().Worker.ID;
            CombatSystem.HandleDeath(Job().Worker, null, Job().Worker.SpatialZone);
            Reload();
            var job = Job();
            Assert.True(CombatSystem.IsDeathHandled(job.Worker));
            Assert.AreEqual(original, job.Worker.ID);
            var away = player.SpatialZone;
            var at = Meet(job.Station);
            var shop = job.ParentEntity;
            var station = job.Station;
            Assert.True(at.ParentZone.AddEntity(scope.Factory.CreateEntity("FrogOil"), at.X, at.Y));
            Assert.True(WorldInteractionSystem.IsPileCell(at, player));
            Assert.True(WorldInteractionSystem.BuildPileSummaryActions(at, player)
                .Any(a => a.Command == WorldInteractionSystem.PickCellCommand));
            Assert.True(WorldInteractionSystem.BuildTargetPickerActions(at, player)
                .Any(a => a.Command == WorldInteractionSystem.PickTargetCommandPrefix + station.ID));
            var row = HireRow(station, at);
            Assert.NotNull(row);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            var funds = Money();
            Assert.True(HireFromMenu(station, at, row.Command));
            var hired = job.Worker;
            Assert.AreNotEqual(original, hired.ID);
            Assert.AreEqual(job.Price, TradeSystem.GetDrams(hired));
            Assert.AreEqual(100 - job.Price, TradeSystem.GetDrams(player));
            Assert.AreEqual(funds, Money());
            Assert.True(clock.IsRegistered(hired));
            Assert.IsEmpty(hired.GetPart<InventoryPart>().Objects);
            Assert.True(hired.GetPart<LocalProducerPart>().Provisioned);
            Assert.False(HireFromMenu(station, at, row.Command));
            Assert.IsNull(HireRow(station, at));
            Assert.AreSame(hired, shop.GetPart<PaidCounterWorkPart>().Customer);
            if (oil)
            {
                var orders = world.Parts.OfType<LocalPurchasePart>().Where(p => p.Counter == shop);
                Assert.AreSame(hired, orders.Single(p => p.Goods == "CookedMeat").Client);
                Assert.AreNotSame(hired, orders.Single(p => p.Goods == "DriedMeat").Client);
            }
            clock.LeaveActiveZone(hired);
            Assert.True(at.ParentZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            Reload();
            job = Job();
            Assert.AreEqual(hired.ID, job.WorkerID);
            Assert.AreEqual(job.WorkerID, job.Worker.ID);
            var shifts = world.Parts.OfType<GatheringShiftPart>().Where(s => s.Workplace == job.Station).ToArray();
            Assert.AreEqual(oil ? 1 : 2, shifts.Length);
            Assert.True(shifts.All(s => s.Worker == job.Worker && s.Crop.Keeper == job.Worker && s.Crop.KeeperID == hired.ID));
            Assert.AreSame(job.Worker, world.Parts.OfType<CounterSchedulePart>().Single(c => c.Merchant == job.ParentEntity).Client);
            clock.AdvanceClock(6 * RenewalDay - 1);
            Assert.True(shifts.All(s => s.Crop.Gathered > 0), Report());
            Assert.Greater(job.BatchesMade, 1, Report());
            Assert.Greater(job.ParentEntity.GetPart<PaidCounterWorkPart>().Completed, 0, Report());
            if (oil)
            {
                foreach (var route in new[] { service, Line(TradeFounding.OilRoad) })
                    Assert.Greater(route.Departures, 1, Report());
            }
            Assert.AreEqual(funds, Money());
        }

        [Test]
        public void WorkshopHireRequiresRealVacancyAndPaymentAndCanFillASecondVacancy()
        {
            Open(64, true, 50, true, renewable: true);
            var job = service.Home.GetPart<LocalSupplyPart>();
            var bench = job.Station;
            var at = Meet(bench);
            var zone = at.ParentZone;
            var old = job.Worker;
            TradeSystem.SetDrams(player, 2 * job.Price);
            Assert.IsNull(HireRow(bench, at));
            zone.RemoveEntity(old);
            Assert.IsNull(HireRow(bench, at));
            Assert.True(zone.AddEntity(old, at.X, at.Y));
            CombatSystem.HandleDeath(old, null, zone);
            var quote = HireRow(bench, at).Command;
            TradeSystem.SetDrams(player, job.Price - 1);
            Assert.False(HireFromMenu(bench, at, quote));
            Assert.AreSame(old, job.Worker);
            Assert.IsNull(HireRow(bench, at));
            TradeSystem.SetDrams(player, 2 * job.Price);
            quote = HireRow(bench, at).Command;
            at.IsVisible = false;
            Assert.False(HireFromMenu(bench, at, quote));
            at.IsVisible = true;
            Assert.AreEqual(2 * job.Price, TradeSystem.GetDrams(player));
            Assert.True(HireFromMenu(bench, at, HireRow(bench, at).Command));
            var first = job.Worker;
            CombatSystem.HandleDeath(first, null, zone);
            Assert.False(HireFromMenu(bench, at, quote));
            Assert.True(HireFromMenu(bench, at, HireRow(bench, at).Command));
            Assert.AreNotSame(first, job.Worker);
            Assert.AreNotSame(old, job.Worker);
            Assert.False(clock.IsRegistered(first));
            Assert.Zero(TradeSystem.GetDrams(player));
            Assert.Zero(job.BatchesMade);
            Assert.IsEmpty(job.Worker.GetPart<InventoryPart>().Objects);
        }

        [Test]
        public void WorkshopHireAfterLossAtPenDoesNotInheritTripOrDuplicateHarvest()
        {
            Open(64, true, 50, true, renewable: true);
            TradeSystem.SetDrams(player, 100);
            var job = service.Home.GetPart<LocalSupplyPart>();
            var shift = world.Parts.OfType<GatheringShiftPart>().Single(s => s.Workplace == job.Station);
            var old = job.Worker;
            clock.AdvanceClock(shift.NextTick);
            for (int i = 0; i < 120 && shift.Crop.Gathered == 0; i++) clock.AdvanceClock(10);
            Assert.AreEqual(2, shift.Crop.Gathered);
            Assert.True(old.HasPart<JourneyPart>());
            int recovery = shift.Crop.RipeAt, due = shift.NextTick;
            var away = player.SpatialZone;
            CombatSystem.HandleDeath(old, null, old.SpatialZone);
            var at = Meet(job.Station);

            // Simulate a cancelled menu action after the work bindings were staged.
            var tx = new InventoryTransaction();
            var action = GameEvent.New("InventoryAction");
            action.SetParameter("Actor", (object)player);
            action.SetParameter("Item", (object)job.Station);
            action.SetParameter("Command", HireRow(job.Station, at).Command);
            action.SetParameter("InventoryTransaction", (object)tx);
            job.Station.FireEventAndRelease(action);
            var cancelled = job.Worker;
            tx.Rollback();
            Assert.AreNotSame(old, cancelled);
            Assert.IsNull(cancelled.SpatialZone);
            Assert.False(clock.IsRegistered(cancelled));
            Assert.AreSame(old, job.Worker);
            Assert.AreSame(old, shift.Crop.Keeper);
            Assert.AreSame(old, service.Home.GetPart<PaidCounterWorkPart>().Customer);
            Assert.AreEqual(100, TradeSystem.GetDrams(player));

            Assert.True(HireFromMenu(job.Station, at, HireRow(job.Station, at).Command));
            Assert.False(job.Worker.HasPart<JourneyPart>());
            Assert.False(WorkerCalendarPart.Booked(job.Worker));
            Assert.IsEmpty(job.Worker.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(recovery, shift.Crop.RipeAt);
            Assert.AreEqual(due, shift.NextTick);
            clock.LeaveActiveZone(job.Worker);
            Assert.True(at.ParentZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            clock.AdvanceClock(RenewalDay - 1 - clock.TickCount);
            Assert.Zero(job.BatchesMade);
            Assert.AreEqual(2, shift.Crop.Gathered);
            clock.AdvanceClock(2 * RenewalDay);
            Assert.Greater(shift.Crop.Gathered, 2);
            Assert.Greater(job.BatchesMade, 0);
        }
    }
}
