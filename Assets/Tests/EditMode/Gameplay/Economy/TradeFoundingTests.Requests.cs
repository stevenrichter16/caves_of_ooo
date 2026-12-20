using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        MarketSupplyPart Supply => world.Parts.OfType<MarketSupplyPart>().Single(s => s.Goods == "DriedMeat");
        string SupplyAction(string verb) => InventorySystem.GetActions(player, Supply.Buyer)
            .SingleOrDefault(a => a.Command.StartsWith("MarketRequest|") && a.Command.Contains("|" + verb + "|"))?.Command;
        bool Respond(string command) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(Supply.Buyer, command), player, Supply.Buyer.SpatialZone).Success;

        MarketRequestPart Request()
        {
            Open(64, networkRounds: 3);
            var before = Money();
            var board = Supply.Buyer.GetPart<MarketRequestPart>();
            Assert.NotNull(board);
            clock.AdvanceClock(Supply.NextTick - WorldClock.BandLengthTicks);
            Assert.AreEqual(before, Money());
            Assert.NotNull(board.RequestID, Report());
            Assert.AreEqual(Supply.Price, WorkEscrowPart.Find(Supply.Buyer, board.RequestID).Amount);
            Assert.AreEqual(5, board.Price);
            Assert.IsNull(board.ProviderID);
            return board;
        }

        [TestCase(false)] [TestCase(true)]
        public void SupplyRequestReturnsUnusedPrincipalBeforeTheCurerSellsOnTime(bool accepted)
        {
            var board = Request();
            var funds = Money();
            string key = board.RequestID;
            int until = board.Due;
            if (accepted)
            {
                var away = player.SpatialZone;
                Meet(Supply.Buyer);
                Assert.True(Respond(SupplyAction("accept")));
                Assert.AreEqual(player.ID, board.ProviderID);
                Assert.IsNull(SupplyAction("deliver"));
                Assert.True(Supply.Buyer.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
                map.SetActiveZone(away); SettlementRuntime.ActiveZone = away;
            }
            int purse = TradeSystem.GetDrams(Supply.Seller);
            Reload();
            clock.AdvanceClock(until - clock.TickCount);
            Assert.AreEqual(1, Supply.Sold);
            Assert.AreEqual(5 + purse, TradeSystem.GetDrams(Supply.Seller));
            Assert.AreEqual(funds, Money());
            Assert.IsNull(WorkEscrowPart.Find(Supply.Buyer, key));
            Assert.IsNull(Supply.Buyer.GetPart<MarketRequestPart>().RequestID);
        }

        [TestCase(1)] [TestCase(3)]
        public void SupplyRequestPaysOnlyForOneRealServingAfterContinue(int units)
        {
            var board = Request();
            var funds = Money();
            string key = board.RequestID;
            var meat = scope.Factory.CreateEntity("DriedMeat");
            meat.GetPart<StackerPart>().StackCount = units;
            Assert.True(player.GetPart<InventoryPart>().AddObject(meat));
            int supplier = TradeSystem.GetDrams(Supply.Seller);
            int cash = TradeSystem.GetDrams(player);
            int original = CommercialStock.Read(Supply.Buyer, board.Goods).Ordinary;
            Meet(Supply.Buyer);
            var accept = SupplyAction("accept");
            Assert.NotNull(accept);
            StringAssert.Contains("5 drams net", InventorySystem.GetActions(player, Supply.Buyer).Single(a => a.Command == accept).Display);
            Assert.True(Respond(accept));
            Assert.False(Respond(accept));
            Assert.False(BusinessAction.Try(t => Supply.TrySell(clock.TickCount, t)));
            Assert.AreEqual(cash, TradeSystem.GetDrams(player));
            Reload();
            Meet(Supply.Buyer);
            board = Supply.Buyer.GetPart<MarketRequestPart>();
            Assert.AreEqual(player.ID, board.ProviderID);
            var command = SupplyAction("deliver");
            Assert.NotNull(command);
            var item = player.GetPart<InventoryPart>().Objects.Single(i => i.ID == meat.ID);
            item.SetTag("Quest");
            Assert.False(Respond(command));
            Assert.AreEqual(cash, TradeSystem.GetDrams(player));
            Assert.AreEqual(key, board.RequestID);
            item.Tags.Remove("Quest");
            command = SupplyAction("deliver");
            Assert.True(Respond(command));
            Assert.False(Respond(command));
            Assert.AreEqual(cash + 5, TradeSystem.GetDrams(player));
            Assert.AreEqual(units - 1, player.GetPart<InventoryPart>().Objects.Where(i => i.ID == meat.ID).Sum(BarterDeal.Units));
            Assert.AreEqual(original + 1, CommercialStock.Read(Supply.Buyer, board.Goods).Ordinary);
            Assert.AreEqual(player.ID, board.LastProviderID);
            Assert.IsNull(WorkEscrowPart.Find(Supply.Buyer, key));
            Assert.AreEqual(funds, Money());
            Reload();
            clock.AdvanceClock(Supply.NextTick - clock.TickCount);
            Assert.AreEqual(1, Supply.Sold);
            Assert.AreEqual(supplier, TradeSystem.GetDrams(Supply.Seller));
            Assert.AreEqual(cash + 5, TradeSystem.GetDrams(player));
            Assert.AreEqual(funds, Money());
        }
    }
}
