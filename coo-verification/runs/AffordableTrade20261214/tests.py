from pathlib import Path
p=Path('Assets/Tests/EditMode/Presentation/UI/TradeLedgerPresentationTests.cs');s=p.read_text();i=s.index('        [Test]\n        public void WholeStackConfirmation')
s=s[:i]+'''        [TestCase(false)]
        [TestCase(true)]
        public void AnUnaffordableCashLotKeepsThePickerAndOffersTheLargestFundedQuantity(bool buying)
        {
            var lot = buying ? Stock("BogSap", "bog sap", 4) : Carry("BogSap");
            lot.GetPart<StackerPart>().StackCount = 4;
            int Price(int count) => buying
                ? TradeSystem.GetBuyPrice(lot, TradeSystem.GetTradePerformance(Actor), merchant, count)
                : TradeSystem.GetSellPrice(lot, TradeSystem.GetTradePerformance(Actor), merchant, count);
            int cash = Price(2);
            Assert.Greater(Price(3), cash);
            TradeSystem.SetDrams(buying ? Actor : merchant, cash);
            trade.Open(merchant);
            typeof(TradeUI).GetField("_panel", Private).SetValue(trade, buying ? 0 : 1);
            typeof(TradeUI).GetMethod("ShowConfirmation", Private).Invoke(trade, null);
            string text = TradeLedgerTestReader.VisibleText(trade);
            StringAssert.Contains("can afford 2 of 4", text);
            StringAssert.Contains("Max 2 [M]", text);
            typeof(TradeUI).GetMethod("SetTradeAmount", Private).Invoke(trade, new object[] { 4 });
            typeof(TradeUI).GetMethod("ConfirmTrade", Private).Invoke(trade, null);
            text = TradeLedgerTestReader.VisibleText(trade);
            StringAssert.Contains(buying ? "Buy 4 / 4" : "Sell 4 / 4", text);
            StringAssert.Contains("Short by", text);
            StringAssert.DoesNotContain("After trade", text);
            Assert.AreEqual(cash, TradeSystem.GetDrams(buying ? Actor : merchant));
            Assert.AreEqual(4, lot.GetPart<StackerPart>().StackCount);

            typeof(TradeUI).GetMethod("SelectAffordableAmount", Private).Invoke(trade, null);
            text = TradeLedgerTestReader.VisibleText(trade);
            StringAssert.Contains(buying ? "Buy 2 / 4" : "Sell 2 / 4", text);
            Assert.AreEqual(4, lot.GetPart<StackerPart>().StackCount, "Choosing a quantity doesn't complete the trade");
            typeof(TradeUI).GetMethod("ConfirmTrade", Private).Invoke(trade, null);
            Assert.AreEqual(2, lot.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(0, TradeSystem.GetDrams(buying ? Actor : merchant));
        }

        [Test]
        public void CashLimitRechecksThePurseAndNeverSubstitutesASmallerSale()
        {
            var lot = Carry("BogSap");
            lot.GetPart<StackerPart>().StackCount = 4;
            trade.Open(merchant);
            typeof(TradeUI).GetField("_panel", Private).SetValue(trade, 1);
            typeof(TradeUI).GetMethod("ShowConfirmation", Private).Invoke(trade, null);
            typeof(TradeUI).GetMethod("SetTradeAmount", Private).Invoke(trade, new object[] { 3 });
            TradeSystem.SetDrams(merchant, 0);
            typeof(TradeUI).GetMethod("ConfirmTrade", Private).Invoke(trade, null);
            var text = TradeLedgerTestReader.VisibleText(trade);
            StringAssert.Contains("Sell 3 / 4", text);
            StringAssert.Contains("cannot afford one", text);
            StringAssert.DoesNotContain("Max 0", text);
            Assert.AreEqual(4, lot.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(137, TradeSystem.GetDrams(Actor));
        }

'''+s[i:];p.write_text(s)
