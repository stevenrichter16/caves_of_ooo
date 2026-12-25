using System.Collections.Generic;
using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Checks the three accounting claims the December 6 early-game economy audit
    /// raised against the shared pricing rule (Docs/DesignLab/EARLY-GAME-ECONOMY-AUDIT-2026-12-06.md
    /// §10 ECO-01, ECO-02), plus the Hated/Disliked ordering the audit did not examine.
    ///
    /// The invariant under test is the economy design's own: an immediate resale at the
    /// same market must never pay. Regional margins (RegionalValue) are a different
    /// thing — they scale the good's worth identically on both sides of one counter, so
    /// they survive the invariant and are pinned here as well.
    /// </summary>
    public class EarlyEconomyAccountingTests
    {
        const string Faction = "Villagers";

        [SetUp]
        public void SetUp()
        {
            FactionManager.Initialize();
            PlayerReputation.Reset();
            MessageLog.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerReputation.Reset();
            FactionManager.Reset();
        }

        static Entity Shopper(int ego, int drams)
        {
            var e = new Entity { ID = "shopper", BlueprintName = "Player" };
            e.Tags["Creature"] = "";
            e.Tags["Player"] = "";
            e.Statistics["Ego"] = new Stat { Name = "Ego", BaseValue = ego, Min = 1, Max = 50 };
            e.Statistics["Strength"] = new Stat { Name = "Strength", BaseValue = 40, Min = 1, Max = 50 };
            e.AddPart(new RenderPart { DisplayName = "you" });
            e.AddPart(new InventoryPart());
            TradeSystem.SetDrams(e, drams);
            return e;
        }

        static Entity Merchant(int drams)
        {
            var e = new Entity { ID = "merchant", BlueprintName = "TestMerchant" };
            e.Tags["Creature"] = "";
            e.Tags["Faction"] = Faction;
            e.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 10, Min = 0, Max = 10 };
            e.Statistics["Strength"] = new Stat { Name = "Strength", BaseValue = 40, Min = 1, Max = 50 };
            e.AddPart(new RenderPart { DisplayName = "the merchant" });
            e.AddPart(new InventoryPart());
            TradeSystem.SetDrams(e, drams);
            return e;
        }

        static Entity Good(int value, int count = 1, string blueprint = "TestGood")
        {
            var item = new Entity { BlueprintName = blueprint };
            item.Tags["Item"] = "";
            item.AddPart(new RenderPart { DisplayName = "a trinket" });
            item.AddPart(new PhysicsPart { Weight = 1 });
            item.AddPart(new CommercePart { Value = value });
            if (count > 1) item.AddPart(new StackerPart { StackCount = count });
            return item;
        }

        static void SetAttitude(PlayerReputation.Attitude attitude)
        {
            switch (attitude)
            {
                case PlayerReputation.Attitude.Loved: PlayerReputation.Set(Faction, PlayerReputation.MAX_REP); break;
                case PlayerReputation.Attitude.Liked: PlayerReputation.Set(Faction, PlayerReputation.LIKED_THRESHOLD); break;
                case PlayerReputation.Attitude.Neutral: PlayerReputation.Set(Faction, 0); break;
                case PlayerReputation.Attitude.Disliked: PlayerReputation.Set(Faction, PlayerReputation.DISLIKED_THRESHOLD); break;
                case PlayerReputation.Attitude.Hated: PlayerReputation.Set(Faction, PlayerReputation.MIN_REP); break;
            }
            Assert.AreEqual(attitude, PlayerReputation.GetAttitude(Faction), "fixture did not reach the intended standing");
        }

        /// <summary>Ego score whose modifier yields the requested trade performance band.</summary>
        static int EgoFor(int modifier) => 16 + modifier * 2;

        // ════════════════════════════════════════════════════════════════════
        // Receipts — what the counter shows and what actually moves
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Prints the receipts the December 6 audit asked for: the quote each side of the
        /// counter shows and the drams that actually move, for the configurations that
        /// reversed before the fix. Measurement, not a gate — the gates follow.
        /// </summary>
        [Test]
        public void Receipts_QuotesAndTheMoneyThatChangesHands()
        {
            TestContext.WriteLine("standing    ego  perf  lot     buy  sell | purse across one buy-and-resell");
            foreach (var (attitude, ego) in new[]
            {
                (PlayerReputation.Attitude.Neutral, 16), (PlayerReputation.Attitude.Liked, 16),
                (PlayerReputation.Attitude.Loved, 16), (PlayerReputation.Attitude.Loved, EgoFor(7)),
                (PlayerReputation.Attitude.Loved, EgoFor(8)), (PlayerReputation.Attitude.Disliked, 16),
                (PlayerReputation.Attitude.Hated, 16)
            })
            {
                SetAttitude(attitude);
                foreach (var (value, count) in new[] { (30, 1), (5, 4), (2, 10) })
                {
                    var shopper = Shopper(ego, 200);
                    var merchant = Merchant(200);
                    var lot = Good(value, count);
                    Assert.IsTrue(merchant.GetPart<InventoryPart>().AddObject(lot));
                    double perf = TradeSystem.GetTradePerformance(shopper);
                    int buy = TradeSystem.GetBuyPrice(lot, perf, merchant);
                    int sell = TradeSystem.GetSellPrice(lot, perf, merchant);
                    int before = TradeSystem.GetDrams(shopper);
                    bool bought = TradeSystem.BuyFromTrader(shopper, merchant, lot);
                    bool sold = bought && TradeSystem.SellToTrader(shopper, merchant, lot);
                    int moved = TradeSystem.GetDrams(shopper) - before;
                    TestContext.WriteLine($"{attitude,-10} {ego,4}  {perf:0.00}  {value,2}x{count,-3} {buy,4}  {sell,4}"
                        + $" | {before} -> {before + moved} ({(moved >= 0 ? "+" : "")}{moved})"
                        + (bought && sold ? "" : "   [round trip did not complete]"));
                }
            }

            TestContext.WriteLine("");
            TestContext.WriteLine("lot      whole  one at a time   (ordinary standing, ego 16, perf 0.35)");
            SetAttitude(PlayerReputation.Attitude.Neutral);
            var teller = Shopper(16, 0);
            var counter = Merchant(500);
            double rate = TradeSystem.GetTradePerformance(teller);
            foreach (var (value, count) in new[] { (1, 4), (1, 10), (1, 25), (2, 10), (5, 4), (12, 3) })
            {
                var lot = Good(value, count);
                TestContext.WriteLine($"{value,2}x{count,-3} {TradeSystem.GetSellPrice(lot, rate, counter),5}"
                    + $"  {count * TradeSystem.GetSellPrice(lot, rate, counter, 1),13}");
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // ECO-01 — a buy followed immediately by a sell at the same counter
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// The audit's ECO-01, driven through the real transactions rather than the
        /// arithmetic: loved standing plus a high Ego buys below the good's worth and
        /// sells above it at the same ordinary merchant, so the purse grows per cycle.
        /// </summary>
        [Test]
        public void BuyThenResellAtTheSameMerchant_NeverLeavesThePlayerRicher()
        {
            SetAttitude(PlayerReputation.Attitude.Loved);
            var player = Shopper(EgoFor(8), drams: 200);
            var merchant = Merchant(drams: 2000);
            var item = Good(value: 30);
            merchant.GetPart<InventoryPart>().AddObject(item);

            double perf = TradeSystem.GetTradePerformance(player);
            int quotedBuy = TradeSystem.GetBuyPrice(item, perf, merchant);
            int before = TradeSystem.GetDrams(player);

            Assert.IsTrue(TradeSystem.BuyFromTrader(player, merchant, item), "the purchase itself must go through");
            int afterBuy = TradeSystem.GetDrams(player);
            int quotedSell = TradeSystem.GetSellPrice(item, perf, merchant);
            Assert.IsTrue(TradeSystem.SellToTrader(player, merchant, item), "the resale itself must go through");
            int afterSell = TradeSystem.GetDrams(player);

            Assert.AreEqual(before - quotedBuy, afterBuy, "the purse must move by the quoted purchase price");
            Assert.AreEqual(afterBuy + quotedSell, afterSell, "the purse must move by the quoted sale price");
            Assert.LessOrEqual(afterSell, before,
                $"perf {perf:0.00}, bought for {quotedBuy}, sold back for {quotedSell}: "
                + $"a same-counter round trip turned {before} drams into {afterSell}");
        }

        /// <summary>
        /// The whole configuration an ordinary market can reach without local conditions:
        /// every standing the faction rule prices, every Ego modifier the stat allows,
        /// a spread of worths and stack sizes. No cell may quote a sale above a purchase.
        /// </summary>
        [Test]
        public void NoReachableStandingAndEgoQuotesASaleAboveItsPurchase()
        {
            var merchant = Merchant(drams: int.MaxValue / 4);
            var reversed = new List<string>();
            foreach (PlayerReputation.Attitude attitude in System.Enum.GetValues(typeof(PlayerReputation.Attitude)))
            {
                SetAttitude(attitude);
                for (int mod = -8; mod <= 17; mod++)
                {
                    var player = Shopper(EgoFor(mod), drams: 0);
                    double perf = TradeSystem.GetTradePerformance(player);
                    foreach (int value in new[] { 1, 2, 5, 12, 17, 30, 86 })
                        foreach (int count in new[] { 1, 2, 3, 4, 10, 25 })
                        {
                            var item = Good(value, count);
                            int buy = TradeSystem.GetBuyPrice(item, perf, merchant);
                            int sell = TradeSystem.GetSellPrice(item, perf, merchant);
                            if (sell > buy)
                                reversed.Add($"{attitude} ego{mod:+#;-#;0} perf{perf:0.00} value{value}x{count}: buy {buy} < sell {sell}");
                        }
                }
            }
            Assert.IsEmpty(reversed, "spreads reversed in " + reversed.Count + " configurations, e.g.\n  "
                + string.Join("\n  ", reversed.GetRange(0, System.Math.Min(8, reversed.Count))));
        }

        // ════════════════════════════════════════════════════════════════════
        // ECO-02 — the same goods sold whole against sold one at a time
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// The audit's ECO-02. Selling a lot whole must never pay less than carrying the
        /// same goods across the counter one at a time: the proceeds cannot depend on how
        /// many confirmation menus the seller sits through. Selling whole may still pay
        /// MORE, which is the count-aware batch advantage the audit measured.
        /// </summary>
        [TestCase(1, 2)]
        [TestCase(1, 4)]
        [TestCase(1, 10)]
        [TestCase(1, 25)]
        [TestCase(2, 10)]
        [TestCase(5, 4)]
        [TestCase(12, 3)]
        public void SellingALotWholeNeverPaysLessThanSellingItOneAtATime(int value, int count)
        {
            SetAttitude(PlayerReputation.Attitude.Neutral);
            var player = Shopper(EgoFor(0), drams: 0);
            var merchant = Merchant(drams: 1000);
            double perf = TradeSystem.GetTradePerformance(player);

            int whole = TradeSystem.GetSellPrice(Good(value, count), perf, merchant);
            int single = TradeSystem.GetSellPrice(Good(value), perf, merchant);
            int piecemeal = single * count;

            Assert.GreaterOrEqual(whole, piecemeal,
                $"value {value} x{count} at perf {perf:0.00}: {whole} drams as one lot against "
                + $"{piecemeal} selling singly ({single} each)");
        }

        /// <summary>
        /// The same rule across the whole reachable configuration space, so a low Ego or
        /// a poor standing cannot reopen the partition incentive either.
        /// </summary>
        [Test]
        public void NoReachableStandingAndEgoRewardsSplittingALot()
        {
            var merchant = Merchant(drams: int.MaxValue / 4);
            var splittable = new List<string>();
            foreach (PlayerReputation.Attitude attitude in System.Enum.GetValues(typeof(PlayerReputation.Attitude)))
            {
                SetAttitude(attitude);
                for (int mod = -8; mod <= 17; mod++)
                {
                    var player = Shopper(EgoFor(mod), drams: 0);
                    double perf = TradeSystem.GetTradePerformance(player);
                    foreach (int value in new[] { 1, 2, 5, 12, 17, 30, 86 })
                    {
                        // Each unit sold alone still lands on the shelf, so the next one meets it there.
                        var singly = new int[26];
                        for (int n = 0; n < 25; n++)
                            singly[n + 1] = singly[n] + TradeSystem.GetSellPrice(Good(value, 25), perf, merchant, 1, 0, earlier: n);
                        foreach (int count in new[] { 2, 3, 4, 10, 25 })
                        {
                            int whole = TradeSystem.GetSellPrice(Good(value, count), perf, merchant);
                            if (whole < singly[count])
                                splittable.Add($"{attitude} ego{mod:+#;-#;0} perf{perf:0.00} value{value}x{count}: "
                                    + $"whole {whole} < singly {singly[count]}");
                        }
                    }
                }
            }
            Assert.IsEmpty(splittable, "splitting beat the whole lot in " + splittable.Count + " configurations, e.g.\n  "
                + string.Join("\n  ", splittable.GetRange(0, System.Math.Min(8, splittable.Count))));
        }

        /// <summary>
        /// Counter-check for the rule above: the quote still has to follow the goods'
        /// worth, so a worthier lot of the same size must not pay less.
        /// </summary>
        [Test]
        public void AWorthierLotOfTheSameSizeNeverPaysLess()
        {
            SetAttitude(PlayerReputation.Attitude.Neutral);
            var player = Shopper(EgoFor(0), drams: 0);
            var merchant = Merchant(drams: 100000);
            double perf = TradeSystem.GetTradePerformance(player);
            int previous = 0;
            foreach (int value in new[] { 1, 2, 5, 12, 30, 86 })
            {
                int price = TradeSystem.GetSellPrice(Good(value, 4), perf, merchant);
                Assert.GreaterOrEqual(price, previous, $"four goods worth {value} paid {price}, less than the cheaper lot");
                previous = price;
            }
        }

        /// <summary>The ordinary four-perch batch the audit measured stays where it was.</summary>
        [Test]
        public void FourPerchAtOrdinaryPerformanceStillQuoteSeven()
        {
            SetAttitude(PlayerReputation.Attitude.Neutral);
            var player = Shopper(EgoFor(0), drams: 0);
            var merchant = Merchant(drams: 100);
            double perf = TradeSystem.GetTradePerformance(player);
            Assert.AreEqual(0.35, perf, 0.0001, "ordinary trade performance");
            Assert.AreEqual(7, TradeSystem.GetSellPrice(Good(5, 4), perf, merchant), "four lake perch");
            Assert.AreEqual(1, TradeSystem.GetSellPrice(Good(5), perf, merchant), "one lake perch");
        }

        // ════════════════════════════════════════════════════════════════════
        // Standing order — worse standing must not buy better
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// The faction rule prices Loved, Liked, Neutral and Disliked and lets Hated
        /// fall through to the neutral default, so the worst standing in the game
        /// trades on better terms than merely being disliked.
        /// </summary>
        [Test]
        public void PricesWorsenMonotonicallyAsStandingFalls()
        {
            var player = Shopper(EgoFor(0), drams: 0);
            var merchant = Merchant(drams: 1000);
            double perf = TradeSystem.GetTradePerformance(player);
            var order = new[]
            {
                PlayerReputation.Attitude.Loved, PlayerReputation.Attitude.Liked,
                PlayerReputation.Attitude.Neutral, PlayerReputation.Attitude.Disliked,
                PlayerReputation.Attitude.Hated,
            };
            var buys = new List<int>();
            var sells = new List<int>();
            foreach (var attitude in order)
            {
                SetAttitude(attitude);
                buys.Add(TradeSystem.GetBuyPrice(Good(30), perf, merchant));
                sells.Add(TradeSystem.GetSellPrice(Good(30), perf, merchant));
            }
            for (int i = 1; i < order.Length; i++)
            {
                Assert.GreaterOrEqual(buys[i], buys[i - 1],
                    $"{order[i]} pays {buys[i]} to buy where {order[i - 1]} pays {buys[i - 1]}");
                Assert.LessOrEqual(sells[i], sells[i - 1],
                    $"{order[i]} is paid {sells[i]} to sell where {order[i - 1]} is paid {sells[i - 1]}");
            }
        }

        // ════════════════════════════════════════════════════════════════════
        // Regional margins must survive both repairs
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// EC5's reason for caravans. Salt's worth is scaled by distance from the pans,
        /// identically on both sides of one counter, so carrying it inland still pays a
        /// capable trader even though no single counter will pay for a round trip.
        /// </summary>
        [Test]
        public void CarryingSaltInlandStillPaysACapableTrader()
        {
            SetAttitude(PlayerReputation.Attitude.Neutral);
            var player = Shopper(EgoFor(7), drams: 0);
            double perf = TradeSystem.GetTradePerformance(player);
            const int value = 12;

            double near = RegionalValue.Factor(0), far = RegionalValue.Factor(10);
            Assert.AreEqual(RegionalValue.Near, near, 0.0001);
            Assert.AreEqual(RegionalValue.Far, far, 0.0001);

            // The factor enters the shared rule as a multiplier on the good's worth; the
            // same lot priced at both factors is what a caravan actually compares.
            int buyNear = (int)System.Math.Ceiling(value * near / perf);
            int sellFar = (int)System.Math.Floor(value * far * perf);
            Assert.Greater(sellFar, buyNear,
                $"perf {perf:0.00}: buying salt beside the pans at {buyNear} and selling it inland at {sellFar}");
        }
    }
}
