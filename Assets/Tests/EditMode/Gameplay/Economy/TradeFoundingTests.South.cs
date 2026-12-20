using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        TradeServicePart Line(string id) => world.Parts.OfType<TradeServicePart>().Single(s => s.ServiceID == id);

        [Test] public void PaidPreservationUsesReturnedSaltAndReopensAllThreeLines()
        {
            Open(64);
            TradeFounding.StartSouth(map, world, 3);
            var issues = string.Join(", ", world.Properties.Select(p=>p.Key + " " + p.Value));
            Assert.NotNull(world.GetPart<PreservationPart>(), issues);
            Assert.AreEqual(2, world.Parts.OfType<MarketSupplyPart>().Count(), issues);
            for (int i = 1; i <= 3; i++)
            {
                clock.AdvanceClock(2 * WorldClock.DayLengthTicks);
                var food = Line(TradeFounding.RationRoad);
                var barter = world.GetPart<BarterCircuitPart>();
                var salt = Line(TradeFounding.IntakeRoad);
                var job = world.GetPart<PreservationPart>();
                var state = $"day {2*i} {food.Departures} {food.Hold}, {barter.Departures} {barter.Hold}, " +
                    $"{salt.Departures} {salt.Hold}, batches {job.Batches}, markets " +
                    string.Join("/", world.Parts.OfType<MarketSupplyPart>().Select(p => p.Goods + "=" + p.Sold));
                Assert.AreEqual(i, job.Batches, state);
                var buyer = job.Customer.GetPart<InventoryPart>();
                Assert.AreEqual(i, buyer.Objects.Count(p => p.BlueprintName == "DriedMeat"));
                Assert.AreEqual(14 * (3 - i), TradeSystem.GetDrams(job.Customer));
                var last = FreightStopsPart.Order(salt.Away, salt.LastOrderID);
                Assert.AreSame(food.Away.GetPart<ForwardStockPart>().Returned, last.Cargo);
                Assert.AreEqual(i, barter.Away.GetPart<BarterDemandPart>().Consumed, state);
                Assert.AreEqual(i * 4, TradeSystem.GetDrams(barter.Worker));
                if (i == 1) Reload();
            }
        }

        TradeServicePart South()
        {
            Open(64);
            var intake = TradeFounding.StartRations(map, world);
            Assert.NotNull(intake, world.GetProperty("RoadHold:" + TradeFounding.RationRoad));
            Assert.GreaterOrEqual(CommercialStock.Read(intake.Home,"DriedMeat").Ordinary, 3);
            Assert.True(intake.Away.GetPart<InventoryPart>().AddRetrievedObject(scope.Factory.CreateEntity("DriedMeat")));
            return intake;
        }

        [Test] public void TallyForwardsOnlyTheActualReceiptAndKeepsOneOpening()
        {
            var intake = South();
            clock.AdvanceClock(WorldClock.DayLengthTicks);
            Assert.AreEqual(1, intake.Departures, intake.Hold.ToString());
            var flow = intake.Away.GetPart<ForwardStockPart>();
            var shipment = flow.Waiting;
            Assert.NotNull(shipment, $"{intake.Worker.SpatialZone.ZoneID} {intake.Worker.GetPart<JourneyPart>()?.LastStep.Outcome}");
            var ration = shipment.Cargo;
            Assert.AreSame(intake.Away, ration.GetPart<PhysicsPart>().InInventory);
            Assert.True(intake.Away.GetPart<InventoryPart>().RemoveObject(ration));
            Assert.True(intake.Home.GetPart<InventoryPart>().AddRetrievedObject(scope.Factory.CreateEntity("DriedMeat")));
            Reload();
            intake = Line(TradeFounding.RationRoad);
            Assert.Greater(CommercialStock.Read(intake.Away, "DriedMeat").Ordinary, 0);
            clock.AdvanceClock(5 * WorldClock.DayLengthTicks);
            Assert.AreEqual(1, intake.Departures);
            Assert.AreEqual(ServiceHold.NoDemand, intake.Hold);
            Assert.AreEqual(ration.ID, intake.Away.GetPart<ForwardStockPart>().Waiting.LotID);
        }

        [Test] public void RetailSaltCannotReplaceThePanCrewsContractedExport()
        {
            var food = South();
            var line = TradeFounding.StartSalt(map, world, food.Away);
            var market = line.Away.GetPart<BarterDemandPart>();
            var pack = line.Away.GetPart<InventoryPart>();
            Assert.True(pack.RemoveObject(market.Export));
            Assert.True(pack.AddRetrievedObject(scope.Factory.CreateEntity("PaleSalt")));
            Assert.GreaterOrEqual(CommercialStock.Read(line.Away, "PaleSalt").Ordinary, 2);
            clock.AdvanceClock(line.NextTick);
            Assert.AreEqual(ServiceHold.NoSurplus, line.Hold);
            Assert.AreEqual(0, line.Departures);
        }

        [TestCase("return")] [TestCase("cancel")] [TestCase("loss")] [TestCase("recover")]
        public void OneRealSwapHasSeparateCustodyAndAHomeOnlyWage(string mode)
        {
            var intake = South();
            var swap = TradeFounding.StartSalt(map, world, intake.Away);
            Assert.NotNull(swap, world.GetProperty("RoadHold:" + TradeFounding.SaltRoad, "no barter post"));
            int salt = CommercialStock.Read(swap.Away, "PaleSalt").Ordinary;
            Assert.GreaterOrEqual(salt, 2);
            clock.AdvanceClock(swap.NextTick);
            Assert.AreEqual(1, swap.Departures, $"{swap.Hold} after {intake.Hold} {intake.Departures} {intake.Worker.GetPart<JourneyPart>()?.Cursor}");
            var duty = swap.Worker.GetPart<ExchangeDutyPart>();
            var source = swap.Home.GetPart<ForwardStockPart>().Waiting;
            Assert.AreSame(source.Cargo, duty.Given);
            Assert.AreEqual(salt - 1, CommercialStock.Read(swap.Away, "PaleSalt").Ordinary);
            int balance = TradeSystem.GetDrams(swap.Home);
            if (mode == "cancel")
            {
                Assert.True(duty.Cancel());
                Assert.AreEqual(balance + 2, TradeSystem.GetDrams(swap.Home));
                Assert.AreEqual(salt, CommercialStock.Read(swap.Away, "PaleSalt").Ordinary);
                Assert.IsNull(source.Cargo.GetPart<CommercialLotPart>());
                return;
            }
            while (duty.Stage != ExchangeStage.Swapped && clock.TickCount < 16500) clock.AdvanceClock(10);
            Assert.AreEqual(ExchangeStage.Swapped, duty.Stage, $"{swap.Worker.GetPart<JourneyPart>()?.LastStep.Outcome}");
            Assert.AreSame(swap.Away, duty.Given.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(swap.Worker, duty.Taken.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(0, TradeSystem.GetDrams(swap.Worker));
            Assert.AreEqual(-1, source.UsedAt);
            Reload();
            swap = world.GetPart<BarterCircuitPart>();
            duty = swap.Worker.GetPart<ExchangeDutyPart>();
            if (mode is "loss" or "recover")
            {
                CombatSystem.HandleDeath(swap.Worker, null, swap.Worker.SpatialZone);
                Assert.AreSame(swap.Away.SpatialZone, duty.Taken.SpatialZone);
                Assert.NotNull(duty.Taken.GetPart<CommercialLotPart>());
                if (mode == "recover")
                {
                    var actual = duty.Taken;
                    actual.SpatialZone.RemoveEntity(actual);
                    Assert.True(player.GetPart<InventoryPart>().AddRetrievedObject(actual));
                    Reload();
                    swap = world.GetPart<BarterCircuitPart>();
                    Meet(swap.Home);
                    var account = swap.Home.GetPart<ForwardStockPart>();
                    var action = account.ReturnsFrom(player, map.ActiveZone).Single();
                    int start = TradeSystem.GetDrams(player);
                    Assert.True(BusinessAction.Try(tx => RouteWorkMenu.Stage(swap.Home, player, map.ActiveZone, action, tx)));
                    Assert.False(action.Before());
                    Assert.AreEqual(1, account.Returns);
                    Assert.AreEqual(actual.ID, account.Returned.ID);
                    Assert.AreEqual(start + 2, TradeSystem.GetDrams(player));
                    Assert.AreEqual(0, TradeSystem.GetDrams(swap.Worker));
                    Assert.IsNull(account.Waiting);
                    return;
                }
            }
            clock.AdvanceClock(10000);
            Assert.AreEqual(balance, TradeSystem.GetDrams(swap.Home));
            Assert.AreEqual(mode == "loss" ? 0 : 2, TradeSystem.GetDrams(swap.Worker));
            var transfer = swap.Home.GetPart<ForwardStockPart>();
            Assert.AreEqual(mode == "loss" ? 0 : 1, transfer.Returns);
            Assert.AreEqual(mode == "loss", transfer.Waiting != null);
            Assert.AreSame(swap.Away, duty.Given.GetPart<PhysicsPart>().InInventory);
            if (mode == "return") Assert.AreSame(duty.Taken, transfer.Returned);
        }
    }
}
