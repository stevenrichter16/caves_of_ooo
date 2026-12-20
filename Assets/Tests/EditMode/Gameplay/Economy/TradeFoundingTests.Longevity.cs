using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [TestCase(938721, 8), TestCase(64, 9)]
        public void OldPaidShipmentsStayClosedAfterContinue(int seed, int version)
        {
            Open(seed);
            var book = new CommercialHistoryPart { Service = service.ServiceID, Purpose = service.Use };
            service.Away.AddPart(book);
            string first = service.LastOrderID;
            clock.AdvanceClock(24 * WorldClock.DayLengthTicks - 1);
            Assert.AreEqual(12, service.Departures, Report());
            Assert.AreEqual(3, book.Count, Report());
            Assert.True(book.Closed(first));
            Assert.False(book.Closed(first + ".home"));
            Assert.False(book.Closed(service.LastOrderID));
            Assert.IsNull(FreightStopsPart.Order(service.Away, first));
            long balance = Money();
            // Generated upper floors differ across runtimes. Install one
            // away from commerce to exercise the newer writer explicitly.
            if (version == SaveWriter.UpperFormatVersion && map.ActiveZone.UpperLayout == null)
            {
                var layout = new UpperLevelLayout();
                Assert.True(layout.TryAddSurface(4,10,UpperSupport.Solid));
                Assert.True(layout.TryAddStair(3,10,4,10));
                Assert.True(map.ActiveZone.TryInstallUpperLevel(layout));
            }
            using var bytes = new MemoryStream();
            var state = GameSessionState.Capture("receipt", "test", map, clock, player, world:world);
            state.Save(new SaveWriter(bytes));
            Assert.AreEqual(version, state.SaveVersion);
            Reload();
            book = service.Away.GetPart<CommercialHistoryPart>();
            Assert.True(book.Closed(first));
            var job = ShopSupplyPart.Find(service.Away, service.Use);
            Assert.Null(job.Request(first, service.Home, service.Worker, 2, service.NextTick + service.Interval));
            clock.AdvanceClock(2 * WorldClock.DayLengthTicks);
            Assert.AreEqual(13, service.Departures);
            Assert.AreEqual(4, book.Count);
            Assert.AreEqual(balance, Money());
        }

        [Test] public void RepeatWorkRequiresRecentPaidUseAndReserve()
        {
            Open(64, networkRounds: 6);
            clock.AdvanceClock(6 * WorldClock.DayLengthTicks - 1);
            var merchant = world.GetPart<PreservationPart>().Counter;
            var terms = merchant.GetPart<RepeatCustomerPart>();
            var job = merchant.GetPart<PaidCounterWorkPart>();
            Assert.AreEqual(3, terms.Streak);
            int due = clock.TickCount + 2 * WorldClock.DayLengthTicks;
            Assert.AreEqual(job.Fee - 1, terms.Price(job, due));
            int funds = TradeSystem.GetDrams(merchant);
            TradeSystem.SetDrams(merchant, terms.Reserve);
            Assert.AreEqual(job.Fee, terms.Price(job, due));
            TradeSystem.SetDrams(merchant, funds);
            Assert.AreEqual(job.Fee, terms.Price(job, due + terms.MaxGap));
            Assert.AreEqual(0, terms.Discounts);
            Reload();
            clock.AdvanceClock(2 * WorldClock.DayLengthTicks);
            terms = world.GetPart<PreservationPart>().Counter.GetPart<RepeatCustomerPart>();
            Assert.AreEqual(1, terms.Discounts);
            Assert.AreEqual(13, terms.LastPrice);
        }

        [Test] public void OrdinaryFreshStartKeepsPlayerPlacementAndGeneratesNoSecondOpening()
        {
            scope.Seed(64);
            clock = new TurnManager();
            TurnManager.World = world = new Entity { BlueprintName = "World" };
            world.SetTag("WorldEntity");
            map = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            map.SetTurnProvider(() => clock.TickCount);
            player = scope.Factory.CreateEntity("Player");
            Assert.True(FreshGameStart.TryPlace(map, player, "", out var zone));
            map.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            var here = zone.GetEntityCell(player);
            Assert.True(TradeFounding.Enroll(map, clock, world, true, 50));
            Assert.AreSame(here, zone.GetEntityCell(player));
            Assert.AreSame(zone, map.ActiveZone);
            Assert.AreEqual(0, clock.TickCount);
            Assert.AreEqual(1, Line(TradeFounding.FirstRoad).Departures);
            Assert.False(TradeFounding.Enroll(map, clock, world, true, 50));
            foreach (var actor in zone.GetEntitiesWithTag("Creature")) clock.AddEntity(actor);
            Reload();
            Assert.False(TradeFounding.Enroll(map, clock, world, true, 50));
            clock.AdvanceClock(7 * WorldClock.DayLengthTicks);
            Assert.AreEqual(5, world.Parts.OfType<TradeServicePart>().Count(s=>s.Departures>0), Report());
            Assert.Greater(world.GetPart<BarterCircuitPart>().Home.GetPart<ForwardStockPart>().Returns, 0);
        }
    }
}
