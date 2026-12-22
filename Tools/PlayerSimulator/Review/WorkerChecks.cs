// Investigator tests only. Compiled into an isolated copy of Tools/EditModeRunner.
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [Test]
        public void PilotCompareDeliveryAgainstSigningAtTheSameVisit()
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            var unit = scope.Factory.CreateEntity("DriedMeat");
            Assert.True(player.GetPart<InventoryPart>().AddObject(unit));
            Meet(Supply.Buyer);
            Assert.True(Respond(SupplyAction("accept")));
            int start = clock.TickCount;
            string extra = Herd.YoungID;
            using var file = new MemoryStream();
            GameSessionState.Capture("control", "test", map, clock, player, world: world)
                .Save(new SaveWriter(file));

            foreach (bool deliver in new[] { false, true })
            {
                file.Position = 0;
                var state = GameSessionState.Load(new SaveReader(file, scope.Factory));
                player = state.Player;
                map = state.ZoneManager;
                clock = state.TurnManager;
                TurnManager.World = world = state.World;
                SettlementRuntime.ActiveZone = map.ActiveZone;
                Assert.AreEqual(start, clock.TickCount);
                var worker = RabbitShift.Worker;
                var trip = worker.GetPart<JourneyPart>();
                Assert.True(Rabbits.CanReach(worker));
                Assert.AreEqual(trip.RequiredVisits.Single(), trip.PendingVisit);
                Assert.AreEqual(extra, Rabbits.HarvestStock().Single().ID);
                Assert.True(RabbitShift.NeedsInput());
                var order = Supply.Buyer.GetPart<MarketRequestPart>();
                Assert.AreEqual(-1, order.Filled);
                if (deliver)
                {
                    Assert.True(Respond(SupplyAction("deliver")));
                    Assert.AreEqual(order.Due, order.Filled);
                    Assert.AreEqual(player.ID, order.LastProviderID);
                }
                Assert.AreEqual(deliver ? 1 : 0, Supply.Sold);
                Assert.AreEqual(!deliver, RabbitShift.NeedsInput());
                Assert.AreEqual(start, clock.TickCount);
                clock.AdvanceClock(10);
                Assert.Less(trip.PendingVisit, 0);
                Assert.AreEqual(deliver ? 0 : 1, Herd.Culled);
                Assert.AreEqual(deliver ? extra : null, Herd.YoungID);
                Assert.AreEqual(deliver ? 0 : 1, RabbitShift.Crop.Gathered);
                if (deliver) Assert.IsEmpty(CurerStock.Objects);
                else Assert.AreEqual("RawMeat", CurerStock.Objects.Single().BlueprintName);
                Assert.AreEqual(deliver ? 1 : 0, Supply.Sold);
            }
        }

        [Test]
        public void PilotUnscheduleJustTheRabbitJob()
        {
            Open(64, true, 50, true, renewable: true);
            var shift = RabbitShift;
            var herd = Herd;
            var pen = Rabbits;
            var worker = shift.Worker;
            string extra = herd.YoungID;
            int due = shift.NextTick;
            world.RemovePart(shift);
            Assert.False(world.Parts.OfType<GatheringShiftPart>().Any(s => s.Source == shift.Source));
            clock.AdvanceClock(RenewalDay - 1);
            Assert.Greater(clock.TickCount, due);
            Assert.AreEqual(due, shift.NextTick);
            Assert.AreSame(worker.SpatialZone.GetEntityCell(shift.Workplace),
                worker.SpatialZone.GetEntityCell(worker));
            Assert.False(worker.HasPart<JourneyPart>());
            Assert.AreEqual(extra, pen.HarvestStock().Single().ID);
            Assert.Zero(herd.Culled);
            Assert.Zero(Supply.Sold);
        }

        [Test]
        public void PilotBlockedRouteLeavesTheWorkerAvailableForTheNextRound()
        {
            Open(64, true, 50, true, renewable: true);
            var shift = RabbitShift;
            var worker = shift.Worker;
            var zone = worker.SpatialZone;
            var gate = zone.GetEntityCell(shift.Source);
            var approach = Rabbits.Approach(gate);
            var wall = scope.Factory.CreateEntity("Wall");
            Assert.True(zone.AddEntity(wall, approach.X, approach.Y));
            int due = shift.NextTick;
            clock.AdvanceClock(due);
            Assert.True(shift.NeedsInput());
            Assert.AreEqual(due + shift.Interval, shift.NextTick);
            Assert.AreSame(zone.GetEntityCell(shift.Workplace), zone.GetEntityCell(worker));
            Assert.False(worker.HasPart<JourneyPart>());
            Assert.False(Rabbits.CanReach(worker));
            clock.AdvanceClock(shift.NextTick - clock.TickCount - 1);
            Assert.AreSame(zone.GetCell(approach.X, approach.Y), zone.GetEntityCell(wall));
            Assert.Zero(Supply.Sold);
            Assert.Zero(Herd.Culled);
            Assert.Zero(shift.Crop.Gathered);
            Assert.True(zone.RemoveEntity(wall));
            AtRabbitGate();
            clock.AdvanceClock(10);
            Assert.AreEqual(1, Herd.Culled);
            Assert.AreEqual("RawMeat", CurerStock.Objects.Single().BlueprintName);
        }
    }
}
