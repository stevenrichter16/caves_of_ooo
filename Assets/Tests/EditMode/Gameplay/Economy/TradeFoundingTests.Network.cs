using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        string Record(string id)
        {
            var line = world.Parts.OfType<TradeServicePart>().FirstOrDefault(l => l.RoadID == id);
            if (line == null && id == TradeFounding.SaltRoad && world.GetPart<BarterCircuitPart>() is { } swap)
                return $"{id} {swap.Departures}/{swap.Home.GetPart<ForwardStockPart>().Returns} {swap.Hold} {swap.Worker.GetPart<ExchangeDutyPart>()?.Stage}";
            if (line == null) return id + " held " + world.GetProperty("RoadHold:" + id, "missing");
            var receipts = line.Away.Parts.OfType<CommercialOrderPart>().Where(o=>o.Purpose == line.Use && o.Phase == CommercialPhase.Accepted).ToArray();
            int past = CommercialHistoryPart.Ledger(line.Away, line.ServiceID, false)?.Count ?? 0;
            return $"{id} {line.Departures}/{past+receipts.Length}/{past+receipts.Count(o=>o.UsedAt >= 0)} {line.Hold} " +
                $"{line.Worker.GetPart<JourneyPart>()?.Cursor} ({TradeSystem.GetDrams(line.Away)})";
        }

        string Report() => string.Join(" · ", TradeFounding.Lines.Select(l => Record(l.Name))) +
            " " + string.Join(" ", world.Properties.Where(k => k.Key.Contains("Hold:")).Select(k => k.Key + "=" + k.Value));

        long Money()
        {
            long total = 0;
            foreach (var z in map.CachedZones.Values)
            foreach (var e in z.GetReadOnlyEntities())
                if (e.HasTag("Creature")) total += WorkEscrowPart.RetailBalance(e);
            return total;
        }

        [Test]
        public void SillWellCourtKeepsTheThreeFreightRoutesOpen()
        {
            Open(64, networkRounds: 3);
            var town = map.GetZone(TradeFounding.Sill);
            var workers = town.GetEntitiesWithTag("Creature")
                .Where(e => (e.BlueprintName is "WellKeeper" or "Elder") && e.GetProperty("SettlementId") == town.ZoneID)
                .Select(e => CargoRoutePlanner.Point(town.GetEntityCell(e))).ToArray();
            Assert.AreEqual(2, workers.Length);
            var roads = world.GetPart<EstablishedRoadPart>();
            foreach (var id in new[] { TradeFounding.FirstRoad, TradeFounding.RationRoad, TradeFounding.OilRoad })
            {
                Assert.True(roads.TryGet(id, out var road), Report());
                Assert.IsEmpty(road.Outward.Concat(road.Home).Intersect(workers), id);
            }
            clock.AdvanceClock(2 * WorldClock.DayLengthTicks - 1);
            foreach (var id in new[] { TradeFounding.FirstRoad, TradeFounding.RationRoad, TradeFounding.OilRoad })
            {
                var line = Line(id);
                Assert.AreEqual(1, line.Departures, Report());
                Assert.AreEqual(CommercialPhase.Accepted, FreightStopsPart.Order(line.Away, line.LastOrderID).Phase, Report());
            }
        }

        [TestCase(3, false)] [TestCase(15, true)] [TestCase(50, false)]
        public void AllSixTradeAcrossTheSameCalendar(int rounds, bool reverse)
        {
            Open(64, networkRounds: rounds);
            TestContext.WriteLine(Report());
            Assert.AreEqual(6, world.GetPart<EstablishedRoadPart>().Count, Report());
            if (reverse) world.Parts.Reverse();
            var funds = Money();
            for (int i = 1; i <= rounds; i++)
            {
                clock.AdvanceClock(2 * WorldClock.DayLengthTicks - (i == 1 ? 1 : 0));
                string state = $"day {2*i} total {Money()} " + Report();
                if (i < 4 || i % 5 == 0 || i == rounds) TestContext.WriteLine(state);
                Assert.AreEqual(funds, Money(), state);
                Assert.IsEmpty(world.GetPart<JourneySchedulePart>().Workers, state);
                Assert.AreEqual(5, world.Parts.OfType<TradeServicePart>().Count());
                foreach (var line in world.Parts.OfType<TradeServicePart>())
                {
                    Assert.AreEqual(i, line.Departures, state);
                    var order = FreightStopsPart.Order(line.Away, line.LastOrderID);
                    Assert.AreEqual(CommercialPhase.Accepted, order.Phase, state);
                    Assert.GreaterOrEqual(order.UsedAt, order.ReceivedAt, state);
                    if (line.RoadID == TradeFounding.FirstRoad)
                        Assert.GreaterOrEqual(FreightStopsPart.Order(line.Home, line.LastOrderID + ".home").UsedAt, 0, state);
                }
                Assert.AreEqual(i, world.GetPart<BarterCircuitPart>().Home.GetPart<ForwardStockPart>().Returns, state);
                Assert.AreEqual(i, world.GetPart<PreservationPart>().Batches, state);
                var regular = world.GetPart<PreservationPart>().Counter.GetPart<RepeatCustomerPart>();
                Assert.AreEqual(i / 4, regular.Discounts, state);
                Assert.AreEqual(i / 4, regular.Saved, state);
                foreach (var line in world.Parts.OfType<TradeServicePart>())
                {
                    var book = CommercialHistoryPart.Ledger(line.Away, line.ServiceID, false);
                    int present = line.Away.Parts.OfType<CommercialOrderPart>().Count(r=>r.Purpose == line.Use);
                    Assert.AreEqual(i, book.Count + present, state);
                    Assert.LessOrEqual(present, CommercialHistoryPart.Recent+1, state);
                }
                Assert.AreEqual(i * 2, Line(TradeFounding.FirstRoad).Home.GetPart<LocalSupplyPart>().BatchesMade, state);
                if (i == 2) Reload();
            }
        }
    }
}
