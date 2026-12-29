using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [TestCase(0), TestCase(2)]
        public void FreightRecoverySellsFinishedOilAfterTheSharedPorterWitnessesDeath(int day)
        {
            Open(64, true, 50, true, renewable: true);
            if (day > 0) clock.AdvanceClock(day * RenewalDay - 1);
            var maker = service.Home.GetPart<LocalSupplyPart>();
            int batches = maker.BatchesMade;
            var worker = maker.Worker;
            worker.GetStat("Hitpoints").BaseValue = 0;
            CombatSystem.HandleDeath(worker, null, worker.SpatialZone);
            Assert.True(CombatSystem.IsDeathHandled(worker));
            Assert.AreSame(service.Worker, Line(TradeFounding.OilRoad).Worker);
            Assert.AreEqual(day == 0, service.Worker.HasPart<JourneyPart>());
            Assert.True(service.Worker.HasEffect<WitnessedEffect>());
            if (day == 0)
            {
                int cursor = service.Worker.GetPart<JourneyPart>().Cursor;
                clock.AdvanceClock(50);
                Assert.AreEqual(cursor, service.Worker.GetPart<JourneyPart>().Cursor);
                Assert.That(service.Worker.GetEffect<WitnessedEffect>().Duration, Is.InRange(1, 19));
                Reload();
            }

            // Wait until the opening stock has actually been exported.
            clock.AdvanceClock(6 * RenewalDay - 1 - clock.TickCount);
            Assert.False(service.Worker.HasEffect<WitnessedEffect>());
            Assert.False(service.Worker.GetPart<BrainPart>().HasGoal<WanderDurationGoal>());
            Assert.Zero(CommercialStock.Read(service.Home, "LampOil").Available, Report());
            var roads = new[] { service, Line(TradeFounding.OilRoad) };
            int Received(TradeServicePart line) =>
                (CommercialHistoryPart.Ledger(line.Away, line.ServiceID, false)?.Count ?? 0)
                + line.Away.Parts.OfType<CommercialOrderPart>()
                    .Count(o => o.Purpose == line.Use && o.Phase == CommercialPhase.Accepted);
            var previous = roads.ToDictionary(line => line, Received);
            var origin = player.SpatialZone;
            Meet(service.Home);
            for (int i = 0; i < 2; i++)
            {
                var oil = scope.Factory.CreateEntity("LampOil");
                Assert.True(player.GetPart<InventoryPart>().AddObject(oil));
                Assert.True(TradeSystem.SellToTrader(player, service.Home, oil, out var error), error);
            }
            Assert.AreEqual(2, CommercialStock.Read(service.Home, "LampOil").Available);
            player.SpatialZone.RemoveEntity(player);
            map.SetActiveZone(origin);
            SettlementRuntime.ActiveZone = origin;
            Assert.True(origin.AddEntity(player, 2, 2));
            clock.AdvanceClock(2 * RenewalDay);
            foreach (var line in roads)
                Assert.AreEqual(previous[line] + 1, Received(line), Report());
            Assert.Zero(CommercialStock.Read(service.Home, "LampOil").Available);
            Assert.AreEqual(batches, service.Home.GetPart<LocalSupplyPart>().BatchesMade);
        }

        [Test]
        public void FreightRecoveryWitnessesAtTradePostsStayInPlaceDuringActiveTurns()
        {
            Open(64, true, 50, true, renewable: true);
            var shift = world.Parts.OfType<GatheringShiftPart>().Single(s => s.Goods == "FrogOil");
            var frog = shift.Source.GetPart<TendedPenPart>().Stock().First();
            foreach (var witness in new[] { service.Worker, service.Home, shift.Worker, frog })
            {
                var zone = witness.SpatialZone;
                var at = zone.GetEntityCell(witness);
                var brain = witness.GetPart<BrainPart>();
                brain.CurrentZone = zone;
                witness.ApplyEffect(new WitnessedEffect());
                witness.FireEventAndRelease(GameEvent.New("TakeTurn"));
                Assert.AreEqual("shaken", brain.LastThought, witness.BlueprintName);
                Assert.AreSame(at, zone.GetEntityCell(witness), witness.BlueprintName);
                Assert.False(brain.HasGoal<WanderRandomlyGoal>(), witness.BlueprintName);
            }
        }
    }
}
