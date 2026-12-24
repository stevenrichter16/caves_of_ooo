using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CavesOfOoo.Tests
{
    internal static class TradeLedgerTestReader
    {
        internal static Text[] VisibleLabels(TradeUI trade) => trade.GetComponentsInChildren<Text>(false)
            .Where(label => label.isActiveAndEnabled && !string.IsNullOrWhiteSpace(label.text)).ToArray();

        internal static string VisibleText(TradeUI trade) => string.Join("\n", VisibleLabels(trade).Select(label => label.text));
    }

    public sealed class TradeLedgerPresentationTests : FiftyWorldFixture
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject host;
        TradeUI trade;
        Entity merchant;

        [SetUp]
        public void SetupTrade()
        {
            host = new GameObject("Trade ledger test host");
            trade = host.AddComponent<TradeUI>();
            trade.PlayerEntity = Actor;
            trade.CurrentZone = Zone;
            merchant = new Entity { ID = "ledger-merchant-test", BlueprintName = "TestMerchant" };
            merchant.AddPart(new RenderPart { DisplayName = "Tessa, test trader" });
            merchant.AddPart(new InventoryPart());
            merchant.AddPart(new PhysicsPart());
            Assert.True(Zone.AddEntity(merchant, 11, 10));
            TradeSystem.SetDrams(Actor, 137);
            TradeSystem.SetDrams(merchant, 283);
        }

        [TearDown]
        public void CleanupTrade()
        {
            trade?.Close();
            if (host != null) UnityEngine.Object.DestroyImmediate(host);
        }

        private Entity Stock(string blueprint, string name, int units = 1)
        {
            var item = Factory.CreateEntity(blueprint);
            item.GetPart<RenderPart>().DisplayName = name;
            if (units > 1) item.GetPart<StackerPart>().StackCount = units;
            Assert.True(merchant.GetPart<InventoryPart>().AddObject(item));
            return item;
        }

        private static string NormalizeLine(string text) => string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));

        [Test]
        public void TradeShowsLiveCanvasStockPursesAndActualSpecialsWithoutATilemap()
        {
            var staple = Stock("HealingTonic", "Field remedy");
            var special = Stock("LongSword", "Tessa's silver-edged sword");
            var stock = new MerchantStockPart();
            stock.Specials.Add(special);
            merchant.AddPart(stock);
            Assert.False(MerchantStockService.IsSpecial(merchant, staple));
            Assert.True(MerchantStockService.IsSpecial(merchant, special));

            trade.Open(merchant);

            Assert.True(trade.GetComponentsInChildren<RectTransform>(false).Any(rect => rect.name == "MerchantTrade"));
            var labels = TradeLedgerTestReader.VisibleLabels(trade);
            Assert.That(labels, Is.Not.Empty);
            Assert.True(labels.Any(label => label.text.Contains("Tessa, test trader") && label.font != null && label.font.dynamic));
            string text = TradeLedgerTestReader.VisibleText(trade);
            Assert.That(text, Does.Contain("137").And.Contain("283").And.Contain("Drams").IgnoreCase);
            Assert.That(text, Does.Contain("Field remedy").And.Contain("Tessa's silver-edged sword"));
            Assert.That(text, Does.Contain("Special stock").IgnoreCase);
            trade.Close();
            Assert.That(TradeLedgerTestReader.VisibleLabels(trade), Is.Empty);
        }

        [Test]
        public void DealViewCountsSelectedUnitsWithoutTurningADealIntoABarterOnlyShop()
        {
            var item = Stock("HealingTonic", "Field remedy", 5);
            trade.Open(merchant);
            Assert.False(trade.IsDealMode);
            Assert.True(trade.DealKey(KeyCode.D));
            Assert.True(trade.DealKey(KeyCode.Return));
            Assert.True(trade.DealKey(KeyCode.RightArrow));

            Assert.AreEqual(2, trade.Deal.Taking(item));
            string text = TradeLedgerTestReader.VisibleText(trade);
            Assert.That(text, Does.Match(@"(?i)\b2\s*(?:/|of)\s*5\s+in offer\b"));
            Assert.That(text, Does.Contain("drams").IgnoreCase);
            Assert.AreEqual(137, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(5, item.GetPart<StackerPart>().StackCount);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ConfirmationKeepsItsExactRowAndRejectsAChangedQuantity(bool changedQuantity)
        {
            var shown = Stock("HealingTonic", "Field remedy", 3);
            var other = Stock("Dagger", "Unrelated blade");
            trade.Open(merchant);
            typeof(TradeUI).GetMethod("ShowConfirmation", Private).Invoke(trade, null);

            typeof(TradeUI).GetMethod("SetTradeAmount", Private).Invoke(trade, new object[] { 3 });
            typeof(TradeUI).GetField("_leftCursor", Private).SetValue(trade, 1);
            if (changedQuantity) shown.GetPart<StackerPart>().StackCount = 2;
            typeof(TradeUI).GetMethod("ConfirmTrade", Private).Invoke(trade, null);

            Assert.True(merchant.GetPart<InventoryPart>().Contains(other));
            Assert.That(merchant.GetPart<InventoryPart>().Contains(shown), Is.EqualTo(changedQuantity));
            Assert.That(Actor.GetPart<InventoryPart>().Contains(shown), Is.EqualTo(!changedQuantity));
            if (changedQuantity)
            {
                Assert.AreEqual(137, TradeSystem.GetDrams(Actor));
                StringAssert.Contains("quantity or price changed", TradeLedgerTestReader.VisibleText(trade));
            }
        }

        [Test]
        public void CountedReaderShowsTheMarkedLinePriceAndRestoresTheOpenOffer()
        {
            var item = Stock("HealingTonic", "Field remedy", 5);
            trade.Open(merchant);
            trade.DealKey(KeyCode.D);
            trade.DealKey(KeyCode.Return);
            trade.DealKey(KeyCode.Return);
            var deal = trade.Deal;
            int price = TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(Actor), merchant, 2);
            string text = trade.SelectedDecisionDetails();
            StringAssert.Contains("In offer: 2 of 5", text);
            StringAssert.Contains("Marked line: " + price + " drams", text);
            trade.HideForDecisionReader();
            Assert.That(TradeLedgerTestReader.VisibleLabels(trade), Is.Empty);
            trade.RestoreAfterDecisionReader();
            Assert.That(trade.Deal, Is.SameAs(deal));
            Assert.AreEqual(2, deal.Taking(item));
            Assert.AreEqual(137, TradeSystem.GetDrams(Actor));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DirectSaleQuotesAndTransfersOnlyTheSelectedAmount(bool changedQuantity)
        {
            var timber = Carry("SalvagedTimber");
            var stack = timber.GetPart<StackerPart>();
            stack.StackCount = 10;
            trade.Open(merchant);
            typeof(TradeUI).GetField("_panel", Private).SetValue(trade, 1);
            typeof(TradeUI).GetMethod("ShowConfirmation", Private).Invoke(trade, null);
            typeof(TradeUI).GetMethod("SetTradeAmount", Private).Invoke(trade, new object[] { 3 });
            typeof(TradeUI).GetMethod("Render", Private).Invoke(trade, null);
            int price = TradeSystem.GetSellPrice(timber, TradeSystem.GetTradePerformance(Actor), merchant, 3);
            StringAssert.Contains("Sell 3 / 10 · " + price + " drams", TradeLedgerTestReader.VisibleText(trade));
            StringAssert.Contains("Sell 3 of 10", trade.SelectedDecisionDetails());
            if (changedQuantity) stack.StackCount = 9;

            typeof(TradeUI).GetMethod("ConfirmTrade", Private).Invoke(trade, null);
            Assert.AreEqual(changedQuantity ? 9 : 7, stack.StackCount);
            Assert.True(Pack.Contains(timber));
            Assert.AreEqual(137 + (changedQuantity ? 0 : price), TradeSystem.GetDrams(Actor));
            Assert.AreEqual(changedQuantity ? 0 : 3, merchant.GetPart<InventoryPart>().Objects
                .Where(item => item.BlueprintName == "SalvagedTimber").Sum(item => item.GetPart<StackerPart>().StackCount));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OrdinaryPurchaseLetsAPoorTravelerBuyTwoFromALargerLot(bool stale)
        {
            var lot = Stock("HealingTonic", "Field remedy", 8);
            int cash = TradeSystem.GetBuyPrice(lot, TradeSystem.GetTradePerformance(Actor), merchant, 2);
            TradeSystem.SetDrams(Actor, cash);
            trade.Open(merchant);
            typeof(TradeUI).GetMethod("ShowConfirmation", Private).Invoke(trade, null);
            StringAssert.Contains("Buy 1 / 8", TradeLedgerTestReader.VisibleText(trade));
            typeof(TradeUI).GetMethod("SetTradeAmount", Private).Invoke(trade, new object[] { 2 });
            StringAssert.Contains("Buy 2 of 8", trade.SelectedDecisionDetails());
            StringAssert.Contains("Drams after: 0", trade.SelectedDecisionDetails());
            if (stale) lot.GetPart<StackerPart>().StackCount = 7;
            typeof(TradeUI).GetMethod("ConfirmTrade", Private).Invoke(trade, null);
            Assert.AreEqual(stale ? 7 : 6, lot.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(stale ? 0 : 2, Pack.Objects.Where(item => item.GetPart<RenderPart>()?.DisplayName == "Field remedy")
                .Sum(item => item.GetPart<StackerPart>().StackCount));
            Assert.AreEqual(stale ? cash : 0, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(stale ? 283 : 283 + cash, TradeSystem.GetDrams(merchant));
        }

        private static (int Budget, int Units, bool ReceiverLimited) CashLimit(Entity traveler, Entity shop, Entity lot, bool buying)
        {
            var method = typeof(TradeSystem).GetMethod("GetCashLimit", BindingFlags.NonPublic | BindingFlags.Static);
            return ((int, int, bool))method.Invoke(null, new object[] { traveler, shop, lot, buying });
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CashLimitMatchesEveryLegalQuantityAcrossAuthoredShopStacks(bool buying)
        {
            var payer = buying ? Actor : merchant;
            var receiver = buying ? merchant : Actor;
            var names = new System.Collections.Generic.List<string>();
            foreach (var blueprint in Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("Stacker") && b.Parts.ContainsKey("Commerce")))
            {
                var item = Factory.CreateEntity(blueprint.Name);
                var stack = item.GetPart<StackerPart>();
                int count = Math.Min(7, stack.MaxStack);
                if (count < 2 || !TradeSystem.CanBeTraded(item, Actor, merchant, buying ? "Buy" : "Sell")) continue;
                stack.StackCount = count;
                double performance = TradeSystem.GetTradePerformance(Actor);
                int Price(int n) => buying ? TradeSystem.GetBuyPrice(item, performance, merchant, n)
                    : TradeSystem.GetSellPrice(item, performance, merchant, n);
                TradeSystem.SetDrams(receiver, 0);
                foreach (int funds in new[] { 0, Price(1), Price(2), Price(count) })
                {
                    TradeSystem.SetDrams(payer, funds);
                    int expected = 0;
                    for (int n = 1; n <= count; n++)
                        if ((n == count || stack.CanSplit()) && Price(n) <= funds) expected = n;
                    Assert.AreEqual(expected, CashLimit(Actor, merchant, item, buying).Units, blueprint.Name + " at " + funds);
                }
                Assert.AreEqual(count, stack.StackCount, blueprint.Name);
                names.Add(blueprint.Name);
            }
            Assert.Greater(names.Count, 30);
            TestContext.Out.WriteLine(names.Count + " eligible blueprints: " + string.Join(", ", names.OrderBy(n => n)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReceivingPurseAndIndivisibleLotsLimitAvailableCashQuantities(bool buying)
        {
            var lot = Stock("BogSap", "bog sap", 4);
            double performance = TradeSystem.GetTradePerformance(Actor);
            int two = buying ? TradeSystem.GetBuyPrice(lot, performance, merchant, 2) : TradeSystem.GetSellPrice(lot, performance, merchant, 2);
            TradeSystem.SetDrams(buying ? Actor : merchant, 250);
            TradeSystem.SetDrams(buying ? merchant : Actor, int.MaxValue - two);
            Assert.AreEqual((two, 2, true), CashLimit(Actor, merchant, lot, buying));
            lot.Properties[CavesOfOoo.Concerns.ConcernItems.CargoProperty] = "consignment";
            Assert.False(lot.GetPart<StackerPart>().CanSplit());
            Assert.AreEqual((two, 0, true), CashLimit(Actor, merchant, lot, buying));
            TradeSystem.SetDrams(buying ? merchant : Actor, 0);
            Assert.AreEqual(4, CashLimit(Actor, merchant, lot, buying).Units);
        }

        [TestCase(false)]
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
            string details = trade.SelectedDecisionDetails();
            StringAssert.Contains(buying ? "Need " : "The trader needs ", details);
            StringAssert.DoesNotContain("Pack weight after:", details);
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
            StringAssert.Contains("cannot afford this lot", text);
            StringAssert.DoesNotContain("Max 0", text);
            Assert.AreEqual(4, lot.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(137, TradeSystem.GetDrams(Actor));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LabeledCopyCanBeRecognizedAtBothSidesOfASale(bool colorOnly)
        {
            var copy = Carry("Codex04");
            string name = copy.GetDisplayName(includeStackCount: false);
            var mark = StorageLabels.Begin(Actor, copy);
            Assert.NotNull(mark);
            Assert.True(mark.Commit(colorOnly ? StorageLabelMode.ColorMark : StorageLabelMode.Text, 1, 0, "For the gardener"));
            string label = colorOnly ? "Amber mark" : "For the gardener";
            int price = TradeSystem.GetSellPrice(copy, TradeSystem.GetTradePerformance(Actor), merchant);
            Assert.Greater(price, 0);

            trade.Open(merchant);
            typeof(TradeUI).GetField("_panel", Private).SetValue(trade, 1);
            typeof(TradeUI).GetMethod("Render", Private).Invoke(trade, null);
            StringAssert.Contains(label, TradeLedgerTestReader.VisibleText(trade));
            StringAssert.Contains(label, trade.SelectedDecisionDetails());

            typeof(TradeUI).GetMethod("ShowConfirmation", Private).Invoke(trade, null);
            typeof(TradeUI).GetMethod("Render", Private).Invoke(trade, null);
            var labels = TradeLedgerTestReader.VisibleLabels(trade);
            Assert.True(labels.Any(t => t.text.Contains(name)));
            Assert.True(labels.Any(t => t.text == "Label: " + label));
            StringAssert.Contains(price + " drams", trade.SelectedDecisionDetails());
            typeof(TradeUI).GetMethod("ConfirmTrade", Private).Invoke(trade, null);
            Assert.True(merchant.GetPart<InventoryPart>().Contains(copy));
            Assert.AreEqual(137 + price, TradeSystem.GetDrams(Actor));
            Assert.NotNull(MarketReceipts.LastPrice(Actor, name, false));
            Assert.IsNull(InventoryDecisionDetails.Trade(Actor, merchant, copy, false));

            trade.Close();
            trade.Open(merchant);
            StringAssert.Contains(label, trade.SelectedDecisionDetails());
            StringAssert.Contains(label, TradeLedgerTestReader.VisibleText(trade));
            Assert.AreEqual(name, copy.GetDisplayName(includeStackCount: false));
        }

        [Test]
        public void TwoOtherwiseIdenticalBladesKeepDistinctLabelsAndUnchangedQuotes()
        {
            var first = Carry("Dagger");
            Assert.True(StorageLabels.Begin(Actor, first).Commit(StorageLabelMode.Text, 0, 0, "Hold"));
            // Otherwise adding a second plain dagger may merge the stacks.
            var second = Carry("Dagger");
            Assert.True(Pack.Contains(second));
            Assert.True(StorageLabels.Begin(Actor, second).Commit(StorageLabelMode.Text, 1, 0, "Sell"));
            double perf = TradeSystem.GetTradePerformance(Actor);
            Assert.AreEqual(TradeSystem.GetSellPrice(first, perf, merchant), TradeSystem.GetSellPrice(second, perf, merchant));
            trade.Open(merchant);
            var labels = TradeLedgerTestReader.VisibleLabels(trade);
            Assert.True(labels.Any(t => t.text.Contains("[Hold]")));
            Assert.True(labels.Any(t => t.text.Contains("[Sell]")));
            typeof(TradeUI).GetField("_panel", Private).SetValue(trade, 1);
            trade.DealKey(KeyCode.D);
            string details = trade.SelectedDecisionDetails();
            StringAssert.Contains("Label: Hold", details);
            StringAssert.DoesNotContain("Label: Sell", details);
        }

        [Test]
        public void WholeStackConfirmationShowsTheFullNameAndCanonicalPriceInSeparateLabels()
        {
            const string name = "A very long field remedy from the western edge of the peat works";
            var item = Stock("HealingTonic", name, 5);
            trade.Open(merchant);
            int price = TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(Actor), merchant);

            typeof(TradeUI).GetMethod("ShowConfirmation", Private).Invoke(trade, null);

            typeof(TradeUI).GetMethod("SetTradeAmount", Private).Invoke(trade, new object[] { 5 });
            typeof(TradeUI).GetMethod("Render", Private).Invoke(trade, null);
            var labels = TradeLedgerTestReader.VisibleLabels(trade);
            Assert.True(labels.Any(label => label.text.IndexOf("Buy item", StringComparison.OrdinalIgnoreCase) >= 0));
            var nameLabel = labels.FirstOrDefault(label => NormalizeLine(label.text).Contains(name));
            Assert.NotNull(nameLabel, "The complete item name must survive the confirmation layout.");
            var priceLabel = labels.FirstOrDefault(label => label.text.IndexOf(price + " drams", StringComparison.OrdinalIgnoreCase) >= 0
                && label.text.IndexOf("Buy 5 / 5", StringComparison.OrdinalIgnoreCase) >= 0);
            Assert.NotNull(priceLabel);
            Assert.AreNotSame(nameLabel, priceLabel);
            Assert.AreEqual(137, TradeSystem.GetDrams(Actor), "The preview takes no payment.");
        }
    }
}
