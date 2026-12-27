using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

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

        void WithPad(Action<Action<GamepadButton, bool>> check)
        {
            var inputs = new InputTestFixture();
            inputs.Setup();
            try
            {
                var pad = InputSystem.AddDevice<Gamepad>();
                pad.MakeCurrent();
                void Frame(GamepadState state)
                {
                    InputSystem.QueueStateEvent(pad, state);
                    InputSystem.Update();
                    NativeGamepadInput.ObserveHintDevice();
                    if (trade.IsOpen) trade.HandleInput();
                }
                Frame(default);
                NativeGamepadInput.SetContext(GamepadInputContext.Trade);
                Frame(default);
                trade.Open(merchant);
                check((button, modifier) =>
                {
                    Frame(new GamepadState { leftTrigger = modifier ? 1 : 0 }.WithButton(button));
                    Frame(default);
                });
            }
            finally
            {
                NativeGamepadInput.SetContext(GamepadInputContext.Menu);
                inputs.TearDown();
            }
        }

        [Test] public void TradePadMatchesTheLabelsAndRequiresASeparateConfirmation()
        {
            var sap = Stock("BogSap", "bog sap", 4);
            var salt = Carry("PaleSalt");
            salt.GetPart<StackerPart>().StackCount = 20;
            int receipts = 0;
            trade.OpenReceipts = () => receipts++;
            string Screen() => TradeLedgerTestReader.VisibleText(trade);
            WithPad(press =>
            {
                Assert.That(Screen(), Does.Contain("Receipts").And.Contain("[LT+Y]").And.Contain("[A] Buy")
                    .And.Not.Contain("[Enter]").And.Not.Contain("[Tab]"));
                press(GamepadButton.RightStick, false);
                Assert.AreEqual(1, receipts);
                press(GamepadButton.North, true);
                Assert.True(trade.IsDealMode);
                Assert.That(Screen(), Does.Contain("[LT+A] All").And.Contain("[LT+X] Balance with salt").And.Contain("[A] Add one"));
                press(GamepadButton.South, false);
                Assert.AreEqual(1, trade.Deal.Taking(sap));
                Assert.That(Screen(), Does.Contain("Discard   [LT+Y]").And.Contain("[X] Offer"));
                press(GamepadButton.South, true);
                Assert.AreEqual(4, trade.Deal.Taking(sap));
                press(GamepadButton.DpadLeft, false);
                Assert.AreEqual(3, trade.Deal.Taking(sap));
                Assert.That(Screen(), Does.Contain("Value   Yours 0   Theirs " + trade.Deal.TakeValue));
                press(GamepadButton.West, true);
                Assert.Greater(trade.Deal.Giving(salt), 0);
                Assert.That(Screen(), Does.Not.Contain("Offer this deal").And.Contain("[X] Offer"));
                press(GamepadButton.West, false);
                Assert.That(Screen(), Does.Contain("Offer this deal").And.Contain("Yes, confirm   [A]").And.Not.Contain("confirm   [Y]"));
                Assert.That(Screen(), Does.Contain($"Value   Yours {trade.Deal.GiveValue}   Theirs {trade.Deal.TakeValue}")
                    .And.Contain("You get").And.Contain("You give"));
                press(GamepadButton.West, false);
                Assert.True(merchant.GetPart<InventoryPart>().Objects.Contains(sap));
                Assert.AreEqual(4, BarterDeal.Units(sap));
                press(GamepadButton.East, false);
                Assert.AreEqual(3, trade.Deal.Taking(sap));
                press(GamepadButton.West, false);
                press(GamepadButton.South, false);
                Assert.AreEqual(1, BarterDeal.Units(sap));
            });
        }

        [Test] public void CashPickerCanSelectTheAffordableQuantityAndCancelBeforeBuyingOnPad()
        {
            var sap = Stock("BogSap", "bog sap", 4);
            int cash = TradeSystem.GetBuyPrice(sap, TradeSystem.GetTradePerformance(Actor), merchant, 2);
            TradeSystem.SetDrams(Actor, cash);
            string Screen() => TradeLedgerTestReader.VisibleText(trade);
            WithPad(press =>
            {
                press(GamepadButton.South, false);
                Assert.That(Screen(), Does.Contain("Max 2 [X]").And.Contain("All [LT+A]").And.Contain("Examine   [LT+RT]"));
                press(GamepadButton.South, true);
                Assert.That(Screen(), Does.Contain("Buy 4 / 4").And.Contain("Payment unavailable"));
                press(GamepadButton.West, false);
                Assert.That(Screen(), Does.Contain("Buy 2 / 4").And.Contain("Yes, confirm   [A]"));
                press(GamepadButton.DpadUp, false);
                Assert.That(Screen(), Does.Contain("No, cancel   [A / B]").And.Not.Contain("confirm   [A]"));
                press(GamepadButton.South, false);
                Assert.AreEqual(4, BarterDeal.Units(sap));
                Assert.AreEqual(cash, TradeSystem.GetDrams(Actor));
                press(GamepadButton.South, false);
                press(GamepadButton.DpadRight, false);
                press(GamepadButton.South, false);
                Assert.AreEqual(2, BarterDeal.Units(sap));
                Assert.AreEqual(0, TradeSystem.GetDrams(Actor));
            });
        }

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
        public void SelectingTheFinishedBladeShowsItsQuenchBesideItsNameInShopAndDeal()
        {
            var oldStock = TraderRestockSystem.Factory;
            var oldTrader = TraderPart.Factory;
            try
            {
                TraderRestockSystem.Factory = Factory;
                TraderPart.Factory = null;
                Zone.ZoneID = "Overworld.6.6.0";
                var smith = Place("Weaponsmith", 10, 11);
                smith.GetPart<InventoryPart>().MaxWeight = 1000;
                Assert.True(smith.GetPart<InventoryPart>().AddObject(Factory.CreateEntity("FireMoss")));
                Assert.True(MerchantStockService.Reconcile(smith, Zone, 10));
                var blade = smith.GetPart<MerchantStockPart>().Specials.Single(i => i.HasPart<WeaponTemperPart>());
                trade.Open(smith);
                int index = TradeSystem.GetTraderStock(smith).ToList().IndexOf(blade);
                Assert.GreaterOrEqual(index, 0);
                typeof(TradeUI).GetMethod("SetCursor", Private).Invoke(trade, new object[] { index });
                typeof(TradeUI).GetMethod("Render", Private).Invoke(trade, null);
                string cue = "Quenched with fire-moss";
                Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Contain(cue));
                Assert.True(trade.DealKey(KeyCode.D));
                Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Contain(cue));
                Assert.True(trade.Deal.IsEmpty);
                Assert.AreSame(smith, blade.GetPart<PhysicsPart>().InInventory);
            }
            finally
            {
                TraderRestockSystem.Factory = oldStock;
                TraderPart.Factory = oldTrader;
            }
        }

        [TestCase(11, 18, "Nearby salt pans lower its value here")]
        [TestCase(10, 10, "Distance from the salt pans raises its value here")]
        public void TheSaltCueBelongsToTheSelectedQuoteOnEitherSide(int x, int y, string reason)
        {
            var market = new Zone(WorldMap.ToZoneID(x, y, 0));
            Assert.True(Zone.TryTransferEntityTo(Actor, market, 10, 10));
            Assert.True(Zone.TryTransferEntityTo(merchant, market, 11, 10));
            trade.CurrentZone = SettlementRuntime.ActiveZone = market;
            var salt = Stock("PaleSalt", "pale-salt", 3);
            Stock("GlacierSalt", "glacier salt");
            var packSalt = Carry("PaleSalt");
            var before = TradeSystem.GetBuyPrice(salt, TradeSystem.GetTradePerformance(Actor), merchant);
            trade.Open(merchant);

            void Select(int side, int index)
            {
                typeof(TradeUI).GetField("_panel", Private).SetValue(trade, side);
                typeof(TradeUI).GetMethod("SetCursor", Private).Invoke(trade, new object[] { index });
                typeof(TradeUI).GetMethod("Render", Private).Invoke(trade, null);
            }

            Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Contain(reason));
            Assert.That(trade.SelectedDecisionDetails(), Does.Contain(reason));
            Select(0, 1);
            Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Not.Contain(reason));
            Assert.That(trade.SelectedDecisionDetails(), Does.Contain("glacier salt").IgnoreCase.And.Not.Contain(reason));
            Select(1, 0);
            Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Contain(reason));
            Assert.That(trade.SelectedDecisionDetails(), Does.Contain(reason));
            if (Tender.For(merchant) == TenderKind.Drams) Assert.True(trade.DealKey(KeyCode.D));
            Assert.True(trade.DealKey(KeyCode.Return));
            Assert.AreEqual(1, trade.Deal.Giving(packSalt));
            Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Contain(reason));
            Assert.That(trade.SelectedDecisionDetails(), Does.Contain(reason));
            Assert.AreEqual(before, TradeSystem.GetBuyPrice(salt, TradeSystem.GetTradePerformance(Actor), merchant));
            Assert.AreEqual(3, BarterDeal.Units(salt));
            Assert.AreEqual(137, TradeSystem.GetDrams(Actor));
        }

        [Test]
        public void NoSaltPanClaimForAnOffMapShop()
        {
            Stock("PaleSalt", "pale-salt");
            trade.Open(merchant);
            Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Contain("pale-salt").And.Not.Contain("salt pans"));
            Assert.That(trade.SelectedDecisionDetails(), Does.Not.Contain("salt pans"));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void MarkedWeightFollowsTheQuantityOnBothShelves(int side)
        {
            var salt = side == 0 ? Stock("PaleSalt", "pale-salt", 17) : Carry("PaleSalt");
            salt.GetPart<StackerPart>().StackCount = 17;
            trade.Open(merchant);
            Assert.True(trade.DealKey(KeyCode.D));
            typeof(TradeUI).GetField("_panel", Private).SetValue(trade, side);
            for (int i = 0; i < 3; ++i) Assert.True(trade.DealKey(KeyCode.RightArrow));

            Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Contain("3 / 17 in offer").And.Contain("3 lb marked").And.Not.Contain("17 lb total"));
            Assert.That(trade.SelectedDecisionDetails(), Does.Contain("3 lb marked"));
            Assert.True(trade.DealKey(KeyCode.LeftArrow));
            Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Contain("2 lb marked").And.Not.Contain("3 lb marked"));
            Assert.AreEqual(17, BarterDeal.Units(salt));
            Assert.AreEqual(137, TradeSystem.GetDrams(Actor));
        }

        [Test]
        public void ShelfNamesStackTotalsAndOffersQuantityOnlyWherePossible()
        {
            var stack = Stock("BogSap", "bog sap", 3);
            var timber = Carry("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 4;
            double performance = TradeSystem.GetTradePerformance(Actor);
            int buy = TradeSystem.GetBuyPrice(stack, performance, merchant);
            int sell = TradeSystem.GetSellPrice(timber, performance, merchant);
            trade.Open(merchant);
            string text = TradeLedgerTestReader.VisibleText(trade);
            Assert.That(text, Does.Contain($"{buy} total").And.Contain($"{sell} total"));
            Assert.That(text, Does.Contain("choose quantity").And.Contain("for all 3"));

            stack.Properties[CavesOfOoo.Concerns.ConcernItems.CargoProperty] = "consignment";
            Assert.False(stack.GetPart<StackerPart>().CanSplit());
            typeof(TradeUI).GetMethod("Render", Private).Invoke(trade, null);
            text = TradeLedgerTestReader.VisibleText(trade);
            Assert.That(text, Does.Contain("whole stack only").And.Not.Contain("choose quantity"));
            Assert.AreEqual(3, stack.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void DealViewCountsSelectedUnitsWithoutTurningADealIntoABarterOnlyShop()
        {
            var item = Stock("HealingTonic", "Field remedy", 5);
            trade.Open(merchant);
            Assert.False(trade.IsDealMode);
            Assert.True(trade.DealKey(KeyCode.D));
            StringAssert.Contains(trade.Deal.QuoteLine(item, true, 1) + " for 1", TradeLedgerTestReader.VisibleText(trade));
            Assert.True(trade.DealKey(KeyCode.Return));
            Assert.True(trade.DealKey(KeyCode.RightArrow));

            Assert.AreEqual(2, trade.Deal.Taking(item));
            string text = TradeLedgerTestReader.VisibleText(trade);
            StringAssert.Contains(trade.Deal.QuoteLine(item, true, 2) + " total", text);
            Assert.That(text, Does.Match(@"(?i)\b2\s*(?:/|of)\s*5\s+in offer\b"));
            Assert.That(text, Does.Contain($"{2 * HandlingService.GetWeight(item)} lb marked"));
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
            StringAssert.Contains($"{3 * HandlingService.GetWeight(timber)} lb selected", trade.SelectedDecisionDetails());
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
            StringAssert.Contains($"{2 * HandlingService.GetWeight(lot)} lb selected", trade.SelectedDecisionDetails());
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
