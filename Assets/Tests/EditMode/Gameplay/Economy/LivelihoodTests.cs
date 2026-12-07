using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class LivelihoodTests : FiftyWorldFixture
    {
        const int Day = WorldClock.DayLengthTicks;
        EntityFactory oldTrader, oldRestock;
        Entity inn, merchant;

        [SetUp] public void SetUpTrade()
        {
            oldTrader = TraderPart.Factory; oldRestock = TraderRestockSystem.Factory;
            TraderPart.Factory = null; TraderRestockSystem.Factory = Factory;
            FactionManager.Initialize(); PlayerReputation.Reset();
            CinderholdCompositionTests.LoadLoot();
            ConversationLoader.Reset(); ConversationLoader.LoadAll();
            foreach (var item in Pack.Objects.ToArray()) Pack.RemoveObject(item);
            inn = Trader("Innkeeper", 11); merchant = Trader("Merchant", 13);
            SetEgo(16); // 35% performance
        }
        [TearDown] public void TearDownTrade()
        {
            ConversationManager.EndConversation(); ConversationManager.PendingTradePartner = null; ConversationLoader.Reset();
            TraderPart.Factory = oldTrader; TraderRestockSystem.Factory = oldRestock;
            FactionManager.Reset(); PlayerReputation.Reset(); LootTableRegistry.ResetForTests(); MessageLog.Clear();
        }

        Entity Trader(string blueprint, int x)
        {
            var trader = Factory.CreateEntity(blueprint); Assert.That(Zone.AddEntity(trader, x, 10), Is.True);
            foreach (var item in trader.GetPart<InventoryPart>().Objects.ToArray()) trader.GetPart<InventoryPart>().RemoveObject(item);
            TradeSystem.SetDrams(trader, 500);
            return trader;
        }
        void SetEgo(int value) { var ego = Actor.GetStat("Ego"); ego.BaseValue = value; ego.Bonus = ego.Penalty = 0; }
        Entity Give(Entity holder, string blueprint, int count)
        {
            var pack = holder.GetPart<InventoryPart>();
            var item = Factory.CreateEntity(blueprint); item.GetPart<StackerPart>().StackCount = count;
            Assert.That(pack.AddObject(item), Is.True);
            return pack.Objects.Last(i => i.BlueprintName == blueprint);
        }
        static int Units(Entity holder, string blueprint)
            => holder.GetPart<InventoryPart>().Objects.Where(i => i.BlueprintName == blueprint).Sum(BarterDeal.Units);
        double Perf => TradeSystem.GetTradePerformance(Actor);
        int Sell(Entity trader, Entity item, int count)
        {
            int before = TradeSystem.GetDrams(Actor);
            var deal = new BarterDeal(Actor, trader); Assert.That(deal.SetGive(item, count), Is.True);
            Assert.That(Barter.TryDeal(deal, out string why), Is.True, why);
            return TradeSystem.GetDrams(Actor) - before;
        }

        [Test] public void FourPerchAreWorthNearlyDoubleToAnInnkeeperAndTheFifthIsNot()
        {
            var perch = Give(Actor, "LakePerch", 8);
            Assert.That(TradeSystem.GetSellPrice(perch, Perf, merchant, 4), Is.EqualTo(7));
            Assert.That(TradeSystem.GetSellPrice(perch, Perf, inn, 1), Is.EqualTo(3));
            Assert.That(TradeSystem.GetSellPrice(perch, Perf, inn, 4), Is.EqualTo(14));
            Assert.That(TradeSystem.GetSellPrice(perch, Perf, inn, 6), Is.EqualTo(17));
            Assert.That(Sell(inn, perch, 4), Is.EqualTo(14));
            Assert.That(Units(inn, "LakePerch"), Is.EqualTo(4));
            Assert.That(TradeSystem.GetSellPrice(perch, Perf, inn, 4), Is.EqualTo(7), "The larder is full.");
        }

        [Test] public void OtherGoodsAndOtherTradersKeepTheOrdinaryPrice()
        {
            var moss = Give(Actor, "FireMoss", 3); var perch = Give(Actor, "LakePerch", 1);
            Assert.That(TradeSystem.GetSellPrice(moss, Perf, inn, 3), Is.EqualTo(6));
            Assert.That(TradeSystem.GetSellPrice(moss, Perf, Trader("Weaponsmith", 15), 3), Is.EqualTo(10));
            Assert.That(TradeSystem.GetSellPrice(perch, Perf, merchant, 1), Is.EqualTo(1));
        }

        [TestCase("Innkeeper", "LakePerch")] [TestCase("Innkeeper", "RawMeat")] [TestCase("Weaponsmith", "FireMoss")]
        [TestCase("Weaponsmith", "SalvagedTimber")] [TestCase("Scribe", "SootrootPulp")]
        public void EachTradePaysMoreThanAMerchantForItsOwnGoods(string trade, string good)
        {
            var item = Give(Actor, good, 3);
            Assert.That(TradeSystem.GetSellPrice(item, Perf, Trader(trade, 15), 3), Is.GreaterThan(TradeSystem.GetSellPrice(item, Perf, merchant, 3)));
        }

        [Test] public void SplittingNeverBeatsSellingTogetherAndTheWholeShopSaleAgrees(
            [Values(16, 20, 24, 28, 34)] int ego, [Values("LakePerch", "RawMeat")] string good)
        {
            SetEgo(ego);
            var other = Trader("Innkeeper", 15);
            int whole = Sell(inn, Give(Actor, good, 6), 6), split = 0;
            var stack = Give(Actor, good, 6);
            for (int i = 0; i < 6; i++) split += Sell(other, Pack.Objects.First(o => o.BlueprintName == good), 1);
            Assert.That(split, Is.LessThanOrEqualTo(whole));
            var third = Trader("Innkeeper", 17); int before = TradeSystem.GetDrams(Actor);
            Assert.That(TradeSystem.SellToTrader(Actor, third, Give(Actor, good, 6)), Is.True);
            Assert.That(TradeSystem.GetDrams(Actor) - before, Is.EqualTo(whole));
        }

        [Test] public void OneDealCannotUseTheSameNeedTwiceAndMarkingOrderDoesNotMatter()
        {
            var perch = Give(Actor, "LakePerch", 4); var meat = Give(Actor, "RawMeat", 4);
            var first = new BarterDeal(Actor, inn); first.SetGive(perch, 4); first.SetGive(meat, 4);
            var second = new BarterDeal(Actor, inn); second.SetGive(meat, 4); second.SetGive(perch, 4);
            Assert.That(first.GiveValue, Is.EqualTo(14 + 4));
            Assert.That(second.GiveValue, Is.EqualTo(first.GiveValue));
            Assert.That(second.GiveValueOf(meat), Is.EqualTo(4));
            int before = TradeSystem.GetDrams(Actor), purse = TradeSystem.GetDrams(inn);
            Assert.That(Barter.TryDeal(second, out _), Is.True);
            Assert.That(TradeSystem.GetDrams(Actor) - before, Is.EqualTo(18));
            Assert.That(purse - TradeSystem.GetDrams(inn), Is.EqualTo(18), "No drams appear or vanish.");
        }

        [Test] public void APurseTooSmallChangesNothing()
        {
            TradeSystem.SetDrams(inn, 11); var perch = Give(Actor, "LakePerch", 4); int drams = TradeSystem.GetDrams(Actor);
            Assert.That(TradeSystem.SellToTrader(Actor, inn, perch), Is.False);
            Assert.That((Units(Actor, "LakePerch"), Units(inn, "LakePerch"), TradeSystem.GetDrams(Actor), TradeSystem.GetDrams(inn)),
                Is.EqualTo((4, 0, drams, 11)));
        }

        [Test] public void NoNeedPaysMoreThanTheCheapestShelfAndNeverLessThanBefore()
        {
            var need = Livelihoods.All.SelectMany(r => r.Needs).OrderByDescending(n => n.Extra).First();
            for (int mod = -4; mod <= 12; mod++)
            {
                double perf = Math.Max(.05, Math.Min(.95, .35 + .07 * mod));
                foreach (double faction in new[] { .85 * .9, .85, .95, 1, 1.1 })
                {
                    double ordinary = perf / faction, rate = Livelihoods.Rate(need, perf, ordinary);
                    Assert.That(rate, Is.GreaterThanOrEqualTo(ordinary));
                    if (rate > ordinary) Assert.That(rate, Is.LessThanOrEqualTo(Math.Min(1, Livelihoods.CheapestShelf / perf) + 1e-9));
                }
            }
            foreach (var place in PlaceConditionCatalog.All.Where(c => c.Price > 0 && c.Price < 1).GroupBy(c => c.Place))
                Assert.That(place.Aggregate(1.0, (p, c) => p * c.Price), Is.GreaterThanOrEqualTo(.90), place.Key + " sells below the assumed cheapest shelf.");
        }

        [Test] public void TheKitchenUsesItsStockByTheDayAndForgivesALongAbsence()
        {
            Livelihoods.UseStock(inn, 100); Give(inn, "LakePerch", 4); Give(inn, "FireMoss", 2);
            Livelihoods.UseStock(inn, 100 + Day - 1); Assert.That(Units(inn, "LakePerch"), Is.EqualTo(4));
            Livelihoods.UseStock(inn, 100 + Day); Livelihoods.UseStock(inn, 100 + Day); Assert.That(Units(inn, "LakePerch"), Is.EqualTo(2));
            Give(inn, "LakePerch", 18);
            Livelihoods.UseStock(inn, 100 + Day * 50);
            Assert.That(Units(inn, "LakePerch"), Is.EqualTo(20 - 2 * Livelihoods.MaxCatchUpDays));
            Livelihoods.UseStock(inn, 100 + Day * 50 + Day - 1);
            Assert.That(Units(inn, "LakePerch"), Is.EqualTo(20 - 2 * Livelihoods.MaxCatchUpDays), "The forgiven days stay forgiven.");
            Assert.That(Units(inn, "FireMoss"), Is.EqualTo(2));
        }

        [Test] public void DailyUseLeavesTheSmithsRepairTimberAndTheCooksLastFish()
        {
            var smith = Trader("Weaponsmith", 15);
            Livelihoods.UseStock(smith, 0); Give(smith, "SalvagedTimber", 3);
            Livelihoods.UseStock(smith, Day); Assert.That(Units(smith, "SalvagedTimber"), Is.EqualTo(2));
            Livelihoods.UseStock(smith, Day * 9); Assert.That(Units(smith, "SalvagedTimber"), Is.EqualTo(1));
            Assert.That(Livelihoods.All.Single(r => r.Id == "SecondBowl").Needs.Single().KeepBack, Is.EqualTo(1));
        }

        [TestCase("LakePerch")] [TestCase("RawMeat")] [TestCase("Mushroom")]
        public void EvenOneWantedUnitVisiblyBeatsTheUsualPrice(string good)
        {
            var item = Give(Actor, good, 1);
            Assert.That(TradeSystem.GetSellPrice(item, Perf, inn, 1), Is.GreaterThan(TradeSystem.GetOrdinarySellPrice(item, Perf, inn, 1)));
            SetEgo(8);
            Assert.That(Livelihoods.DescribeSale(inn, Give(Actor, "RawMeat", 1), Perf, 1), Does.StartWith("Wanted"));
        }

        [Test] public void QuotesAndTalkChangeNothing()
        {
            Livelihoods.UseStock(inn, 0); var perch = Give(Actor, "LakePerch", 3); Give(inn, "LakePerch", 2);
            int last = inn.GetPart<LivelihoodPart>().LastUseTick;
            for (int i = 0; i < 5; i++)
            {
                TradeSystem.GetSellPrice(perch, Perf, inn, 3); Livelihoods.Describe(inn);
                Livelihoods.DescribeSale(inn, perch, Perf, 3);
            }
            Assert.That((Units(inn, "LakePerch"), Units(Actor, "LakePerch"), inn.GetPart<LivelihoodPart>().LastUseTick), Is.EqualTo((2, 3, last)));
            Assert.That(Livelihoods.DescribeSale(inn, perch, Perf, 3), Is.EqualTo("2 of 3 at the better rate. Usual price: 5."));
            Assert.That(Livelihoods.DescribeSale(merchant, perch, Perf, 3), Is.Null);
        }

        [Test] public void ThePackMarksAGoodOnlyAfterSomeoneHasSaidTheyWantIt()
        {
            var perch = Give(Actor, "LakePerch", 2); var dagger = Give(Actor, "Dagger", 1);
            Assert.That(Livelihoods.HeardWanters(Actor, perch), Is.Null, "Nobody has said so yet.");
            Assert.That(InventoryDecisionDetails.Item(Actor, perch), Does.Not.Contain("pay more"));
            Livelihoods.Learn(Actor, merchant);
            Assert.That(Livelihoods.HeardWanters(Actor, perch), Is.Null, "An ordinary merchant has nothing to teach.");
            Livelihoods.Learn(Actor, inn);
            Assert.That(Livelihoods.HeardWanters(Actor, perch), Is.EqualTo("Innkeepers"));
            Assert.That(Livelihoods.HeardWanters(Actor, dagger), Is.Null);
            Assert.That(InventoryDecisionDetails.Item(Actor, perch), Does.Contain("Innkeepers pay more for this when they are short."));
            Assert.That(InventoryDecisionDetails.Item(Actor, dagger), Does.Not.Contain("pay more"));
            Livelihoods.Learn(Actor, Trader("Scribe", 15));
            Assert.That(Livelihoods.HeardWanters(Actor, perch), Is.EqualTo("Innkeepers"), "A scribe's wants are not a cook's.");
            Assert.That(Livelihoods.HeardWanters(inn, perch), Is.Null, "Knowledge is the listener's own.");
        }

        [Test] public void GoodsAreNamedInThePluralWhenCounted()
        {
            var need = Livelihoods.NeedsOf(inn).Single();
            Assert.That(Livelihoods.GoodName(need, "Mushroom", "mushroom", 4), Is.EqualTo("mushrooms"));
            Assert.That(Livelihoods.GoodName(need, "Mushroom", "mushroom", 1), Is.EqualTo("mushroom"));
            Assert.That(Livelihoods.GoodName(need, "LakePerch", "lake perch", 4), Is.EqualTo("lake perch"));
        }

        [Test] public void AShortageAddedToNarrationIsSpoken()
        {
            Assert.That(Livelihoods.Spoken("He straightens up. 'Nothing here.'", "I could use wax."), Is.EqualTo("'I could use wax.'"));
            Assert.That(Livelihoods.Spoken("Warm hearth, dry beds.", "I could use fish."), Is.EqualTo("I could use fish."));
        }

        [Test] public void SavedStockAndDayKeepTheSameDemand()
        {
            Livelihoods.UseStock(inn, 700); Give(inn, "LakePerch", 3);
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream); SaveGraphSerializer.SaveEntityBody(inn, writer); stream.Position = 0;
            var loaded = new Entity(); SaveGraphSerializer.LoadEntityBody(loaded, new SaveReader(stream, Factory));
            Assert.That(loaded.GetPart<LivelihoodPart>().LastUseTick, Is.EqualTo(700));
            Assert.That(loaded.GetPart<LivelihoodPart>().Id, Is.EqualTo("Innkeeper"));
        }

        [Test] public void ATraderFromAnOlderSaveGainsTheirWorkWithoutLosingStock()
        {
            inn.RemovePart(inn.GetPart<LivelihoodPart>()); Give(inn, "LakePerch", 1); int drams = TradeSystem.GetDrams(inn);
            Livelihoods.UpgradeExistingTrader(inn, Factory); Livelihoods.UpgradeExistingTrader(inn, Factory);
            Livelihoods.UpgradeExistingTrader(merchant, Factory);
            Assert.That(inn.Parts.Count(p => p is LivelihoodPart), Is.EqualTo(1));
            Assert.That((Units(inn, "LakePerch"), TradeSystem.GetDrams(inn)), Is.EqualTo((1, drams)));
            Assert.That(merchant.HasPart<LivelihoodPart>(), Is.False);
        }

        [Test] public void AnInnkeeperSaysWhatTheyAreShortOfAndStopsWhenSupplied()
        {
            Assert.That(ConversationManager.StartConversation(inn, Actor), Is.True);
            Assert.That(ConversationManager.CurrentText, Does.Contain("for the kitchen"));
            int ask = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text == "What are you short of?");
            Assert.That(ask, Is.GreaterThanOrEqualTo(0));
            ConversationManager.SelectChoice(ask);
            Assert.That(ConversationManager.CurrentText, Does.Contain("Four more would do").And.Contain("4 lake perch: 14 drams (usually 7)"));
            ConversationManager.EndConversation();
            Sell(inn, Give(Actor, "LakePerch", 4), 4);
            Assert.That(MessageLog.GetRecent(5).Any(m => m.Contains("fills the larder")), Is.True);
            Assert.That(ConversationManager.StartConversation(inn, Actor), Is.True);
            Assert.That(ConversationManager.CurrentText, Does.Not.Contain("for the kitchen"));
            ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text == "What are you short of?"));
            Assert.That(ConversationManager.CurrentText, Does.Contain("has all it needs"));
            ConversationManager.EndConversation();
            ConversationManager.StartConversation(merchant, Actor);
            Assert.That(ConversationManager.VisibleChoices.Any(c => c.Text == "What are you short of?"), Is.False);
        }

        [Test] public void EveryNeedNamesRealGoodsItsOwnerDoesNotAlreadyStock()
        {
            Assert.That(Livelihoods.All.Count(), Is.GreaterThanOrEqualTo(4));
            foreach (var need in Livelihoods.All.SelectMany(r => r.Needs))
            {
                Assert.That(need.Target, Is.InRange(1, 6)); Assert.That(need.Extra, Is.InRange(.05, .5));
                Assert.That(need.Short, Does.Contain("{n}"));
                foreach (string good in need.Goods)
                {
                    Assert.That(Factory.CreateEntity(good)?.GetPart<CommercePart>()?.Value, Is.GreaterThan(0), good);
                    Assert.That(Factory.CreateEntity(good).HasTag(RegionalValue.SaltTag), Is.False, "Regional prices would open a loop.");
                }
            }
            foreach (var pair in new[] { ("Innkeeper", "InnkeeperStock"), ("Weaponsmith", "WeaponsmithStock"), ("Scribe", "ScribeStock"), ("SecondBowl", "MorrowfastProvisionerStock") })
            {
                var stock = LootTableRegistry.Get(pair.Item2).Entries.Select(e => e.Blueprint).ToArray();
                foreach (string good in Livelihoods.All.Single(r => r.Id == pair.Item1).Needs.SelectMany(n => n.Goods))
                    Assert.That(stock, Does.Not.Contain(good), pair.Item1);
            }
        }

        [Test] public void ABookedPickupCountsTowardTheNeed()
        {
            inn.AddPart(new MerchantPickupPart { MaterialBlueprint = "LakePerch", Units = 3, Phase = MerchantPickupPhase.Carrying });
            var perch = Give(Actor, "LakePerch", 4);
            Assert.That(Livelihoods.Wanted(inn, perch, 4), Is.EqualTo(1));
            inn.GetPart<MerchantPickupPart>().Phase = MerchantPickupPhase.Delivered;
            Assert.That(Livelihoods.Wanted(inn, perch, 4), Is.EqualTo(4));
        }
    }
}
