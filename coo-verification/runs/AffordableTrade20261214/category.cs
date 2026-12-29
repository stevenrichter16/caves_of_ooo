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
            lot.SetProperty(CavesOfOoo.Concerns.ConcernItems.CargoProperty, "consignment");
            Assert.False(lot.GetPart<StackerPart>().CanSplit());
            Assert.AreEqual((two, 0, true), CashLimit(Actor, merchant, lot, buying));
            TradeSystem.SetDrams(buying ? merchant : Actor, 0);
            Assert.AreEqual(4, CashLimit(Actor, merchant, lot, buying).Units);
        }

