using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Tine's inn while its weir is gapped: a second specialized buyer, authored as data
    /// and bounded by the settlement's own repair state. The premium exists because the
    /// weir that used to supply the inn is broken, it ends when the weir is mended, and it
    /// never exceeds the lot's worth or the innkeeper's purse.
    /// </summary>
    public sealed class PlaceDemandTests
    {
        private const int TineX = 13, TineY = 7;
        private const int LedgerX = 17, LedgerY = 5;
        private EntityFactory factory, previousTrader, previousRestock;
        private System.Random previousRng;
        private TurnManager previousClock;

        [SetUp]
        public void SetUp()
        {
            previousTrader = TraderPart.Factory;
            previousRestock = TraderRestockSystem.Factory;
            previousRng = TraderPart.Rng;
            previousClock = TurnManager.Active;
            _ = new TurnManager();
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            LootTableRegistry.InitializeFromJsonSources(Directory
                .GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot"), "*.json")
                .OrderBy(path => path).Select(File.ReadAllText));
            TraderPart.Factory = factory;
            TraderRestockSystem.Factory = factory;
            TraderPart.Rng = new System.Random(64);
            FactionManager.Initialize();
            PlaceDemands.ResetForTests();
            MessageLog.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            TraderPart.Factory = previousTrader;
            TraderRestockSystem.Factory = previousRestock;
            TraderPart.Rng = previousRng;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
            LootTableRegistry.ResetForTests();
            PlaceDemands.ResetForTests();
            SettlementRuntime.ActiveZone = null;
            FactionManager.Reset();
        }

        private (Zone zone, Entity player, Entity innkeeper) Tine(int seed = 64)
        {
            var manager = new OverworldZoneManager(factory, seed);
            var zone = manager.GetZone(WorldMap.ToZoneID(TineX, TineY, 0));
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            TraderRestockSystem.RestockZone(zone, 1);
            var innkeeper = zone.GetAllEntities()
                .FirstOrDefault(item => item?.GetPart<TraderPart>()?.StockTable == "InnkeeperStock");
            Assert.IsNotNull(innkeeper, "Tine must have an innkeeper, or the authored demand has no counter");
            var player = factory.CreateEntity("Player");
            Assert.IsTrue(Place(zone, player), "the player must be able to stand in Tine");
            return (zone, player, innkeeper);
        }

        private static bool Place(Zone zone, Entity player)
        {
            for (int x = 1; x < Zone.Width - 1; x++)
                for (int y = 1; y < Zone.Height - 1; y++)
                    if (zone.GetCell(x, y) is { } cell && !cell.IsWall() && !cell.IsInterior
                        && !cell.Occupants.Any(item => item.GetPart<PhysicsPart>() is { Solid: true })
                        && zone.AddEntity(player, x, y))
                        return true;
            return false;
        }

        private Entity Perch(Entity holder, int units)
        {
            var perch = factory.CreateEntity("LakePerch");
            perch.GetPart<StackerPart>().StackCount = units;
            Assert.IsTrue(holder.GetPart<InventoryPart>().AddObject(perch));
            return perch;
        }

        private static RepairableSiteState Weir(Zone zone) => SettlementManager.Current?.GetSite(zone.ZoneID, "Weir");

        [Test]
        public void ContinueInAnOlderTownRestoresItsBuyersWithTheirShelfPurseAndTallyIntact()
        {
            var (zone, player, inn) = Tine();
            inn.RemovePart(PlaceDemandPart.Of(inn));
            var other = zone.GetAllEntities().First(e => e.GetPart<TraderPart>()?.StockTable == "QuartermasterStock");
            var outstanding = PlaceDemandPart.Of(other);
            outstanding.Units = 2;
            outstanding.Lots = 1;
            var pack = inn.GetPart<InventoryPart>();
            var shelf = pack.Objects.ToArray();
            int purse = TradeSystem.GetDrams(inn);
            var state = new GameSessionState { Player = player, ZoneManager = WorldLocationContext.For(zone) };
            SaveGraphSerializer.RebuildLoadedWorld(state);
            Assert.NotNull(PlaceDemandPart.Of(inn));
            Assert.That(PlaceDemandPart.AppendText("", inn, "Start"), Does.Contain("perch"));
            SaveGraphSerializer.RebuildLoadedWorld(state);
            Assert.AreEqual(1, inn.Parts.Count(part => part is PlaceDemandPart));
            Assert.AreSame(outstanding, PlaceDemandPart.Of(other));
            Assert.AreEqual(2, outstanding.Units);
            Assert.AreEqual(1, outstanding.Lots);
            CollectionAssert.AreEqual(shelf, pack.Objects);
            Assert.AreEqual(purse, TradeSystem.GetDrams(inn));
        }

        [Test]
        public void OnlyAnIcedCatchPromptsDirectionsToThePublicOvenWithoutVisitingIt()
        {
            var (zone, player, inn) = Tine();
            var world = WorldLocationContext.For(zone);
            string Ask() => PlaceDemandPart.AppendText("", inn, "Start", player);
            Perch(player, 1);
            Assert.That(Ask(), Does.Not.Contain("public oven"));
            var blade = factory.CreateEntity(FishBladeActions.Blade);
            Assert.True(player.GetPart<InventoryPart>().AddObject(blade));
            var words = Ask();
            Assert.That(words, Does.Contain("public oven").And.Contain("1 west, 4 south").And.Contain("lake perch"));
            Assert.That(Ask(), Is.EqualTo(words));
            Assert.False(world.CachedZones.ContainsKey(KitchenBatchPart.KitchenZoneID));
            Assert.True(player.GetPart<InventoryPart>().Objects.Contains(blade));
            Assert.True(zone.RemoveEntity(player));
            Assert.That(Ask(), Does.Not.Contain("public oven"));
        }

        [Test]
        public void TinesInnBuysBothFreshPerchInOneLotAndLeavesTheFrozenBladeToItsOwner()
        {
            var (zone, player, inn) = Tine();
            var ordinary = Perch(player, 2);
            var cutlass = factory.CreateEntity("CutlassPerch");
            cutlass.GetPart<StackerPart>().StackCount = 3;
            var blade = factory.CreateEntity("FrozenCutlassPerch");
            Assert.True(player.GetPart<InventoryPart>().AddObject(cutlass));
            Assert.True(player.GetPart<InventoryPart>().AddObject(blade));
            var demand = PlaceDemandPart.Of(inn);
            Assert.True(demand.Wanted(cutlass));
            Assert.False(demand.Wanted(blade));
            Assert.False(demand.Wanted(factory.CreateEntity("RoastedCutlassPerch")));
            var deal = new BarterDeal(player, inn);
            Assert.True(deal.SetGive(ordinary, 2));
            Assert.True(deal.SetGive(cutlass, 2));
            int price = TradeSystem.GetItemValue(ordinary, 2) + TradeSystem.GetItemValue(cutlass, 2);
            int purse = TradeSystem.GetDrams(player);
            Assert.True(Barter.TryDeal(deal, out var refusal), refusal);
            Assert.AreEqual(price, TradeSystem.GetDrams(player) - purse);
            Assert.AreEqual(1, demand.Lots);
            Assert.AreEqual(4, demand.TotalUnits);
            Assert.True(player.GetPart<InventoryPart>().Objects.Contains(blade));
            Assert.AreEqual(1, BarterDeal.Units(cutlass));
            Weir(zone).Stage = RepairStage.StableRepair;
            Assert.False(demand.Wanted(cutlass));
        }

        private (OverworldZoneManager manager, Zone zone, Entity buyer, Entity seller) WellmeetMarket()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(WellmeetCompositionPlan.ZoneID);
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            TraderRestockSystem.RestockZone(zone, 1);
            var buyer = zone.GetAllEntities().Single(entity => PlaceDemandPart.Of(entity)?.SiteId == "Scales");
            var seller = factory.CreateEntity("Player");
            Assert.True(Place(zone, seller));
            return (manager, zone, buyer, seller);
        }

        private Entity CarryGoods(Entity seller, string blueprint, int units)
        {
            var item = factory.CreateEntity(blueprint);
            item.GetPart<StackerPart>().StackCount = units;
            Assert.True(seller.GetPart<InventoryPart>().AddObject(item));
            return item;
        }

        [Test]
        public void WellmeetsQuartermasterCanBuyMixedBallastAndRestoreTheWorkingMarketRate()
        {
            var (manager, zone, buyer, seller) = WellmeetMarket();
            var offer = PlaceDemandPart.Of(buyer);
            string greeting = PlaceDemandPart.AppendText("", buyer, "Start", seller);
            Assert.That(greeting, Does.Contain("buys silver sand or coarse grit").And.Contain("4 more").And.Contain("patch")
                .And.Contain("pan scales are").And.Not.Contain("pan scales is"));
            Assert.That(buyer.GetPart<TraderPart>().StockTable, Is.EqualTo("QuartermasterStock").Or.EqualTo("MerchantStock"));
            Assert.That(offer.Remaining, Is.EqualTo(4));
            Assert.That(PlaceConsequences.PriceModifier(buyer), Is.EqualTo(1.0));
            var reader = new DescribeContext { Viewer = seller, Zone = zone, Cell = zone.GetEntityCell(buyer) };
            var sand = CarryGoods(seller, "SilverSand", 2);
            Assert.That(offer.DescribeState(reader), Does.Contain("in barter").And.Not.Contain("drams"));
            var grit = CarryGoods(seller, "CoarseGrit", 3);
            Assert.That(offer.DescribeState(reader), Does.Contain("silver sand ×2").And.Contain("coarse grit ×3")
                .And.Contain("Choose goods").And.Not.Contain("drams"));
            Assert.False(offer.Wanted(factory.CreateEntity("FireClay")));
            Assert.That(Tender.For(buyer), Is.EqualTo(TenderKind.Barter));
            TradeSystem.SetDrams(buyer, 0);
            int sellerBefore = TradeSystem.GetDrams(seller);
            var salt = buyer.GetPart<InventoryPart>().Objects.First(item => item.BlueprintName == "PaleSalt");
            int saltBefore = BarterDeal.Units(salt);
            var deal = new BarterDeal(seller, buyer);
            Assert.True(deal.SetTake(salt, 1));
            Assert.True(deal.SetGive(sand, 2));
            Assert.True(deal.SetGive(grit, 1));
            Assert.That(deal.GiveValue, Is.LessThan(deal.TakeValue));
            Assert.False(Barter.TryDeal(deal, out var error), "Three measures cannot buy the posted reward.");
            Assert.That(offer.Remaining, Is.EqualTo(4));
            Assert.That(BarterDeal.Units(grit), Is.EqualTo(3));
            Assert.True(deal.SetGive(grit, 2));
            Assert.That(deal.GiveValue, Is.EqualTo(deal.TakeValue), "Four measures must buy one real shelf unit.");
            Assert.That(deal.DramsToPlayer, Is.Zero);
            Assert.That(PlaceDemandPart.AppendText("", buyer, "Start"), Does.Contain("pale-salt"));
            Assert.True(Barter.TryDeal(deal, out error), error);
            Assert.That(BarterDeal.Units(salt), Is.EqualTo(saltBefore - 1));
            Assert.That(seller.GetPart<InventoryPart>().Objects.Any(item => item.BlueprintName == "PaleSalt"), Is.True);
            var site = manager.SettlementManager.GetSite(zone.ZoneID, "Scales");
            Assert.That(site.Stage, Is.EqualTo(RepairStage.TemporarilyPurified));
            Assert.That(site.RelapseAtTurn - site.ResolvedAtTurn, Is.EqualTo(WorldClock.DayLengthTicks * 3 / 2));
            Assert.That(offer.Wanted(grit), Is.False);
            Assert.That(BarterDeal.Units(grit), Is.EqualTo(1));
            Assert.That(PlaceConsequences.PriceModifier(buyer), Is.EqualTo(0.97).Within(0.0001));
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(sellerBefore));
            Assert.That(TradeSystem.GetDrams(buyer), Is.Zero);
        }

        [Test]
        public void ExaminingOneBallastLineShowsItsActualShareOfTheMixedOffer()
        {
            var (_, zone, buyer, seller) = WellmeetMarket();
            var sand = CarryGoods(seller, "SilverSand", 3);
            var grit = CarryGoods(seller, "CoarseGrit", 1);
            var host = new GameObject("Wellmeet barter");
            try
            {
                var screen = host.AddComponent<CavesOfOoo.Rendering.TradeUI>();
                screen.PlayerEntity = seller;
                screen.CurrentZone = zone;
                screen.Open(buyer);
                Assert.True(screen.Deal.SetGive(sand, 3));
                int sandValue = screen.Deal.GiveValue;
                Assert.True(screen.Deal.SetGive(grit, 1));
                int gritValue = screen.Deal.GiveValue - sandValue;
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                typeof(CavesOfOoo.Rendering.TradeUI).GetField("_panel", flags).SetValue(screen, 1);
                var goods = seller.GetPart<InventoryPart>().Objects.Where(item => item.HasPart<CommercePart>()
                    && TradeSystem.CanBeTraded(item, seller, buyer, "Sell")).ToList();
                typeof(CavesOfOoo.Rendering.TradeUI).GetField("_rightCursor", flags).SetValue(screen, goods.IndexOf(grit));
                Assert.That(screen.SelectedDecisionDetails(), Does.Contain($"Marked line: {gritValue} value."));
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [Test]
        public void APartialBarterUsesOnlyItsShareAndAnEmptyShelfCannotPromiseSalt()
        {
            var (_, _, buyer, seller) = WellmeetMarket();
            var demand = PlaceDemandPart.Of(buyer);
            var salt = buyer.GetPart<InventoryPart>().Objects.First(item => item.BlueprintName == "PaleSalt");
            var grit = CarryGoods(seller, "CoarseGrit", 5);
            double performance = TradeSystem.GetTradePerformance(seller);
            int price = TradeSystem.GetBuyPrice(salt, performance, buyer, 1);
            var first = new BarterDeal(seller, buyer);
            Assert.True(first.SetGive(grit, 1));
            int firstValue = first.GiveValue;
            Assert.True(Barter.TryDeal(first, out var error), error);
            Assert.That(demand.Remaining, Is.EqualTo(3));

            var next = new BarterDeal(seller, buyer);
            Assert.True(next.SetGive(grit, 3));
            Assert.That(firstValue + next.GiveValue, Is.EqualTo(price));
            Assert.That(TradeSystem.GetSellPrice(grit, .65, buyer, 3),
                Is.EqualTo(TradeSystem.GetBuyPrice(salt, .65, buyer, 1)
                    - TradeSystem.GetBuyPrice(salt, .65, buyer, 1) / 4));
            Assert.True(buyer.GetPart<InventoryPart>().RemoveObject(salt));
            Assert.That(next.GiveValue, Is.EqualTo(6), "Without shelf stock, three wanted grit get their local commodity value.");
            Assert.That(PlaceDemandPart.AppendText("", buyer, "Start"), Does.Not.Contain("pale-salt"));
            Assert.That(demand.Remaining, Is.EqualTo(3));
        }

        // ── the authored catalogue ──────────────────────────────────────────

        [Test]
        public void TheShippedCatalogueIsExactlyTheAuthoredDemands()
        {
            PlaceDemands.ResetForTests();
            Assert.AreEqual(4, PlaceDemands.Count, "each demand is deliberate; a new one needs its own slice");
            foreach (var (zoneId, table, site, wants) in new[]
            {
                (WorldMap.ToZoneID(TineX, TineY, 0), "InnkeeperStock", "Weir", "LakePerch"),
                (WorldMap.ToZoneID(TineX, TineY, 0), "QuartermasterStock", "Weir", "SalvagedTimber"),
                (WorldMap.ToZoneID(LedgerX, LedgerY, 0), "QuartermasterStock", "SurveyLine", "SalvagedTimber"),
                (WellmeetCompositionPlan.ZoneID, "QuartermasterStock", "Scales", "SilverSand"),
            })
            {
                var demand = PlaceDemands.For(zoneId, table);
                Assert.IsNotNull(demand, table + " at " + zoneId);
                Assert.AreEqual(site, demand.SiteId);
                Assert.AreEqual(wants, demand.Wants);
                Assert.IsTrue(factory.Blueprints.ContainsKey(demand.Wants), "a demand for goods that do not exist is a typo");
                Assert.IsNotNull(PlaceSiteCatalog.Get(demand.Place, demand.SiteId), "and so is a demand on a site that does not exist");
                TestContext.WriteLine($"{demand.Place}: {demand.StockTable} wants {demand.WantsName} while {demand.SiteId} is out");
            }
        }

        [TestCase("{not json")]
        [TestCase("{}")]
        [TestCase("{\"Demands\":[{\"Place\":\"Tine\"}]}")]
        [TestCase("{\"Demands\":[{\"Place\":\"Tine\",\"SiteId\":\"Weir\",\"StockTable\":\"InnkeeperStock\",\"Wants\":\"LakePerch\",\"WantsName\":\"x\",\"Reason\":\"r\",\"Supplied\":\"s\"},{\"Place\":\"Tine\",\"SiteId\":\"Weir\",\"StockTable\":\"InnkeeperStock\",\"Wants\":\"LakePerch\",\"WantsName\":\"x\",\"Reason\":\"r\",\"Supplied\":\"s\"}]}")]
        public void AMalformedCatalogueInstallsNoPremiumAtAll(string json)
        {
            PlaceDemands.InitializeFromJson(json);
            Assert.AreEqual(0, PlaceDemands.Count, "a content mistake must not be able to invent a price");
        }

        // ── the premium, at the counter ─────────────────────────────────────

        [Test]
        public void Receipts_TheInnPaysTheLotsWorthWhileTheWeirIsGapped()
        {
            var (zone, player, innkeeper) = Tine();
            var site = Weir(zone);
            Assert.IsNotNull(site, "Tine's weir must have a settlement record");
            Assert.Less((int)site.Stage, (int)RepairStage.StableRepair, "as generated, the weir is out of order");

            var demand = innkeeper.GetPart<PlaceDemandPart>();
            Assert.IsNotNull(demand, "the ordinary trader pass must have given the innkeeper the demand");
            double performance = TradeSystem.GetTradePerformance(player);
            var reader = new DescribeContext { Viewer = player, Zone = zone, Cell = zone.GetEntityCell(innkeeper) };
            TestContext.WriteLine($"{innkeeper.GetDisplayName()} at Tine, purse {TradeSystem.GetDrams(innkeeper)},"
                + $" performance {performance:0.##}. Weir: {site.Stage}.");
            TestContext.WriteLine($"reader: {demand.DescribeState(reader)}");
            TestContext.WriteLine("");
            TestContext.WriteLine("lot  worth  ordinary counter  Tine's inn  paid");

            for (int units = 1; units <= 4; units++)
            {
                var perch = Perch(player, units);
                int worth = TradeSystem.GetItemValue(perch, units);
                int ordinary = (int)(worth * performance);
                int quoted = TradeSystem.GetSellPrice(perch, performance, innkeeper, units);
                int before = TradeSystem.GetDrams(player);
                Assert.IsTrue(TradeSystem.SellToTrader(player, innkeeper, perch, out string refusal), refusal);
                int paid = TradeSystem.GetDrams(player) - before;
                TestContext.WriteLine($"{units,3} {worth,6} {ordinary,17} {quoted,11} {paid,5}");
                Assert.AreEqual(quoted, paid, "the quote is the payment");
                Assert.AreEqual(worth, paid, "a short inn pays the lot its full worth");
            }
            Assert.Greater(TradeSystem.GetDrams(innkeeper), 0, "and it is still solvent");
        }

        [Test]
        public void MendingTheWeirEndsThePremiumByItself()
        {
            var (zone, player, innkeeper) = Tine();
            var perch = Perch(player, 3);
            double performance = TradeSystem.GetTradePerformance(player);
            int shortQuote = TradeSystem.GetSellPrice(perch, performance, innkeeper, 3);

            var site = Weir(zone);
            site.Stage = RepairStage.StableRepair;
            site.ResolvedByMethod = RepairMethodId.ManualRepair;
            int mendedQuote = TradeSystem.GetSellPrice(perch, performance, innkeeper, 3);

            var reader = new DescribeContext { Viewer = player, Zone = zone, Cell = zone.GetEntityCell(innkeeper) };
            TestContext.WriteLine($"short {shortQuote}, mended {mendedQuote}");
            TestContext.WriteLine($"reader after mending: {innkeeper.GetPart<PlaceDemandPart>().DescribeState(reader)}");
            Assert.Less(mendedQuote, shortQuote, "the settlement supplies itself again");
            Assert.AreEqual((int)(TradeSystem.GetItemValue(perch, 3) * performance), mendedQuote,
                "and the counter is back to its ordinary haggled rate");
            Assert.IsFalse(innkeeper.GetPart<PlaceDemandPart>().IsShort());
        }

        /// <summary>
        /// The premium is capped at the counter's purse, so it can never add anything a
        /// thin counter cannot pay. Where the ordinary haggled price already exceeds the
        /// purse, that is the trade system's own affair and this demand changes nothing:
        /// the quote is exactly what it would have been without the demand.
        /// </summary>
        [Test]
        public void ThePremiumAddsNothingACounterCannotPay()
        {
            var (zone, player, innkeeper) = Tine();
            var perch = Perch(player, 4);
            double performance = TradeSystem.GetTradePerformance(player);
            int worth = TradeSystem.GetItemValue(perch, 4);
            int ordinary = (int)(worth * performance);

            TradeSystem.SetDrams(innkeeper, 4);
            int thin = TradeSystem.GetSellPrice(perch, performance, innkeeper, 4);
            TradeSystem.SetDrams(innkeeper, worth - 1);
            int almost = TradeSystem.GetSellPrice(perch, performance, innkeeper, 4);
            TradeSystem.SetDrams(innkeeper, worth * 10);
            int rich = TradeSystem.GetSellPrice(perch, performance, innkeeper, 4);

            TestContext.WriteLine($"a {worth}-dram lot: ordinary {ordinary}; purse 4 -> {thin},"
                + $" purse {worth - 1} -> {almost}, purse {worth * 10} -> {rich}");
            Assert.AreEqual(ordinary, thin, "below the ordinary price the demand adds nothing at all");
            Assert.AreEqual(worth - 1, almost, "between the two it pays what it holds");
            Assert.AreEqual(worth, rich, "and never more than the lot is worth, however deep the purse");
        }

        /// <summary>What the ordinary sale actually does at a counter too thin to pay the
        /// quote — recorded rather than assumed, because the demand does not change it.</summary>
        [Test]
        public void WhatAThinCounterDoesWithAnOrdinarySale()
        {
            var (zone, player, innkeeper) = Tine();
            var perch = Perch(player, 4);
            TradeSystem.SetDrams(innkeeper, 2);
            int before = TradeSystem.GetDrams(player);
            bool sold = TradeSystem.SellToTrader(player, innkeeper, perch, out string refusal);
            TestContext.WriteLine($"counter holding 2 asked for a 20-dram lot: sold={sold}"
                + $" paid={TradeSystem.GetDrams(player) - before} purse={TradeSystem.GetDrams(innkeeper)}"
                + $" refusal={refusal ?? "none"}");
            Assert.GreaterOrEqual(TradeSystem.GetDrams(innkeeper), 0, "a counter is never left in debt");
            if (!sold) Assert.AreEqual(before, TradeSystem.GetDrams(player), "a refused sale moves nothing");
        }

        [Test]
        public void BuyingFromTheShortInnAndSellingItBackNeverPays()
        {
            var (zone, player, innkeeper) = Tine();
            double performance = TradeSystem.GetTradePerformance(player);
            var perch = factory.CreateEntity("LakePerch");
            perch.GetPart<StackerPart>().StackCount = 1;
            Assert.IsTrue(innkeeper.GetPart<InventoryPart>().AddObject(perch));
            int buy = TradeSystem.GetBuyPrice(perch, performance, innkeeper, 1);
            int sell = TradeSystem.GetSellPrice(perch, performance, innkeeper, 1);
            TestContext.WriteLine($"buy {buy}, sell back {sell}");
            Assert.LessOrEqual(sell, buy, "a premium that beat the shop's own price would print drams");
        }

        [Test]
        public void TheDemandIgnoresEverythingTheInnDoesNotNeed()
        {
            var (zone, player, innkeeper) = Tine();
            double performance = TradeSystem.GetTradePerformance(player);
            foreach (string blueprint in new[] { "DriedMeat", "KnotflaxCord", "SalvagedTimber", "RoastedLakePerch" })
            {
                var goods = factory.CreateEntity(blueprint);
                int units = goods.GetPart<StackerPart>() is { } stack ? stack.StackCount : 1;
                int worth = TradeSystem.GetItemValue(goods, units);
                int quoted = TradeSystem.GetSellPrice(goods, performance, innkeeper, units);
                TestContext.WriteLine($"{blueprint,-18} worth {worth,3} quoted {quoted,3}");
                Assert.Less(quoted, worth, $"{blueprint} is not what the weir used to supply");
            }
        }

        [Test]
        public void OtherSettlementsInnsPayTheOrdinaryRate()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(WorldMap.ToZoneID(13, 7, 0));
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            TraderRestockSystem.RestockZone(zone, 1);
            int withDemand = zone.GetAllEntities().Count(item => item?.GetPart<PlaceDemandPart>() != null);
            int traders = zone.GetAllEntities().Count(item => item?.GetPart<TraderPart>() != null);
            TestContext.WriteLine($"Tine: {withDemand} of {traders} counters carry a demand");
            Assert.AreEqual(2, withDemand, "exactly the authored counters, and no others: the inn for fish, the quartermaster for timber");
            Assert.AreEqual(1, zone.GetAllEntities().Count(item => item?.GetPart<PlaceDemandPart>()?.Wants == "LakePerch"));
            Assert.AreEqual(1, zone.GetAllEntities().Count(item => item?.GetPart<PlaceDemandPart>()?.Wants == "SalvagedTimber"));

            var elsewhere = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(elsewhere);
            SettlementRuntime.ActiveZone = elsewhere;
            TraderRestockSystem.RestockZone(elsewhere, 1);
            Assert.IsEmpty(elsewhere.GetAllEntities().Where(item => item?.GetPart<PlaceDemandPart>() != null),
                "a demand authored for Tine must not follow the player to Morrowfast");
        }

        [Test]
        public void TheDemandSurvivesASaveAndLoad()
        {
            var (zone, player, innkeeper) = Tine();
            innkeeper.GetPart<PlaceDemandPart>().Lots = 3;
            var demand = PartRoundTripHelper.RoundTripEntity(innkeeper).GetPart<PlaceDemandPart>();
            Assert.IsNotNull(demand, "the demand has to survive the save graph");
            Assert.AreEqual("Weir", demand.SiteId);
            Assert.AreEqual("LakePerch", demand.Wants);
            Assert.AreEqual(3, demand.Lots, "and so does what the traveller has brought in");
        }

        // ── the second counter: a survey camp with no sound timber ──────────

        private (Zone zone, Entity player, Entity quartermaster, Entity innkeeper) Ledger(int seed = 64)
        {
            var manager = new OverworldZoneManager(factory, seed);
            var zone = manager.GetZone(WorldMap.ToZoneID(LedgerX, LedgerY, 0));
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            TraderRestockSystem.RestockZone(zone, 1);
            var people = zone.GetAllEntities().Where(item => item?.GetPart<TraderPart>() != null).ToList();
            var quartermaster = people.FirstOrDefault(item => item.GetPart<TraderPart>().StockTable == "QuartermasterStock");
            var innkeeper = people.FirstOrDefault(item => item.GetPart<TraderPart>().StockTable == "InnkeeperStock");
            Assert.IsNotNull(quartermaster, "the Ledger must have a quartermaster, or the authored demand has no counter");
            Assert.IsNotNull(innkeeper, "and an innkeeper to compare against");
            var player = factory.CreateEntity("Player");
            Assert.IsTrue(Place(zone, player), "the player must be able to stand at the Ledger");
            return (zone, player, quartermaster, innkeeper);
        }

        private Entity Timber(Entity holder, int units)
        {
            var timber = factory.CreateEntity("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = units;
            Assert.IsTrue(holder.GetPart<InventoryPart>().AddObject(timber));
            return timber;
        }

        /// <summary>
        /// §10's regional relationship, the other way round from Tine's: the Sodden has no
        /// sound timber and the Spread has 66 trees in a single zone, so carrying timber
        /// into the mire is worth the walk while the camp's stakes keep bending. Measured
        /// against an ordinary counter in the same settlement.
        /// </summary>
        [Test]
        public void Receipts_TheSurveyCampPaysForSoundTimberWhileTheLineIsOut()
        {
            var (zone, player, quartermaster, innkeeper) = Ledger();
            var site = SettlementManager.Current?.GetSite(zone.ZoneID, "SurveyLine");
            Assert.IsNotNull(site, "the Ledger's survey line must have a settlement record");
            Assert.Less((int)site.Stage, (int)RepairStage.StableRepair, "as generated, the line is out");
            var demand = quartermaster.GetPart<PlaceDemandPart>();
            Assert.IsNotNull(demand, "the ordinary trader pass must have given the quartermaster the demand");
            Assert.IsNull(innkeeper.GetPart<PlaceDemandPart>(), "and nobody else in the camp");

            double performance = TradeSystem.GetTradePerformance(player);
            var reader = new DescribeContext { Viewer = player, Zone = zone, Cell = zone.GetEntityCell(quartermaster) };
            TestContext.WriteLine($"{quartermaster.GetDisplayName()} at the Drowned Ledger,"
                + $" purse {TradeSystem.GetDrams(quartermaster)}, performance {performance:0.##}."
                + $" Survey line: {site.Stage}.");
            TestContext.WriteLine($"reader: {demand.DescribeState(reader)}");
            TestContext.WriteLine("");
            TestContext.WriteLine("lot  worth  ordinary counter  the camp  paid");

            // 1 + 2 + 3 is the camp's whole need of six (TimberCampNeedTests covers the edges).
            for (int units = 1; units <= 3; units++)
            {
                var timber = Timber(player, units);
                int worth = TradeSystem.GetItemValue(timber, units);
                int ordinary = TradeSystem.GetSellPrice(timber, performance, innkeeper, units);
                int quoted = TradeSystem.GetSellPrice(timber, performance, quartermaster, units);
                int before = TradeSystem.GetDrams(player);
                Assert.IsTrue(TradeSystem.SellToTrader(player, quartermaster, timber, out string refusal), refusal);
                int paid = TradeSystem.GetDrams(player) - before;
                TestContext.WriteLine($"{units,3} {worth,6} {ordinary,17} {quoted,9} {paid,5}");
                Assert.AreEqual(quoted, paid, "the quote is the payment");
                Assert.AreEqual(worth, paid, "a camp short of timber pays the lot its full worth");
                Assert.Greater(paid, ordinary, "which is more than its innkeeper would give");
            }
            Assert.Greater(TradeSystem.GetDrams(quartermaster), 0, "and it is still solvent");
        }

        /// <summary>
        /// Cold-eye Q3: the Tine demand has a save/load counter-check and the second one
        /// must have its own, because a demand is attached by stock table at restock and
        /// nothing would notice if only the first survived.
        /// </summary>
        [Test]
        public void TheCampsDemandSurvivesASaveAndLoadToo()
        {
            var (_, _, quartermaster, _) = Ledger();
            quartermaster.GetPart<PlaceDemandPart>().Lots = 2;
            var demand = PartRoundTripHelper.RoundTripEntity(quartermaster).GetPart<PlaceDemandPart>();
            Assert.IsNotNull(demand, "the demand has to survive the save graph");
            Assert.AreEqual("SurveyLine", demand.SiteId);
            Assert.AreEqual("SalvagedTimber", demand.Wants);
            Assert.AreEqual(2, demand.Lots, "and so does what the traveller has carried in");
        }

        [Test]
        public void MendingTheSurveyLineEndsTheTimberPremium()
        {
            var (zone, player, quartermaster, _) = Ledger();
            var timber = Timber(player, 4);
            double performance = TradeSystem.GetTradePerformance(player);
            int shortQuote = TradeSystem.GetSellPrice(timber, performance, quartermaster, 4);

            var site = SettlementManager.Current.GetSite(zone.ZoneID, "SurveyLine");
            site.Stage = RepairStage.StableRepair;
            site.ResolvedByMethod = RepairMethodId.ManualRepair;
            int mendedQuote = TradeSystem.GetSellPrice(timber, performance, quartermaster, 4);

            var reader = new DescribeContext { Viewer = player, Zone = zone, Cell = zone.GetEntityCell(quartermaster) };
            TestContext.WriteLine($"short {shortQuote}, mended {mendedQuote}");
            TestContext.WriteLine($"reader after mending: {quartermaster.GetPart<PlaceDemandPart>().DescribeState(reader)}");
            Assert.Less(mendedQuote, shortQuote, "the camp supplies itself again");
            Assert.IsFalse(quartermaster.GetPart<PlaceDemandPart>().IsShort());
        }

        /// <summary>
        /// Neither premium can be farmed by buying the same goods back: a demand pays at
        /// most the lot's worth, and buying costs worth divided by trade performance, so
        /// the round trip is a loss at every lot size and at both counters.
        /// </summary>
        [Test]
        public void NeitherPremiumCanBeFarmedByBuyingTheGoodsBack()
        {
            var (zone, player, quartermaster, _) = Ledger();
            double performance = TradeSystem.GetTradePerformance(player);
            for (int units = 1; units <= 4; units++)
            {
                var timber = Timber(player, units);
                int sells = TradeSystem.GetSellPrice(timber, performance, quartermaster, units);
                int buys = TradeSystem.GetBuyPrice(timber, performance, quartermaster, units);
                TestContext.WriteLine($"{units} timber: the camp pays {sells}, and asks {buys} for the same lot");
                Assert.Less(sells, buys, "a round trip at the short counter must always lose");
            }
        }

        // ── the tally, which nothing used to write ──────────────────────────

        /// <summary>
        /// Found by asking what writes the field: the reader's "Has taken N lots from
        /// travellers" could never appear, because no production code ever incremented
        /// Lots. A completed sale under the premium now counts, and nothing else does.
        /// </summary>
        [Test]
        public void Receipts_TheCounterCountsTheLotsItTookFromTravellers()
        {
            var (zone, player, innkeeper) = Tine();
            var demand = innkeeper.GetPart<PlaceDemandPart>();
            var reader = new DescribeContext { Viewer = player, Zone = zone, Cell = zone.GetEntityCell(innkeeper) };
            Assert.AreEqual(0, demand.Lots, "a counter nobody has supplied owes nothing");
            Assert.That(demand.DescribeState(reader), Does.Not.Contain("Has taken"),
                "and says nothing about lots taken");

            for (int sale = 1; sale <= 3; sale++)
            {
                var perch = Perch(player, 2);
                Assert.IsTrue(TradeSystem.SellToTrader(player, innkeeper, perch, out string refusal), refusal);
                Assert.AreEqual(sale, demand.Lots, "each completed lot is counted once");
            }
            TestContext.WriteLine($"after three lots: {demand.DescribeState(reader)}");
            Assert.That(demand.DescribeState(reader), Does.Contain("Has taken 3 lots from travellers."));

            // Goods it does not want are not lots, and neither is anything sold after the mend.
            var cord = factory.CreateEntity("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 3;
            Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(cord));
            TradeSystem.SellToTrader(player, innkeeper, cord, out _);
            Assert.AreEqual(3, demand.Lots, "cord is not what the inn is short of");

            var site = Weir(zone);
            site.Stage = RepairStage.StableRepair;
            site.ResolvedByMethod = RepairMethodId.ManualRepair;
            var after = Perch(player, 2);
            Assert.IsTrue(TradeSystem.SellToTrader(player, innkeeper, after, out string why), why);
            Assert.AreEqual(3, demand.Lots, "a mended weir buys fish at the counter rate, not as a lot owed");
            TestContext.WriteLine($"after mending: {demand.DescribeState(reader)}");
            Assert.That(demand.DescribeState(reader), Does.Contain("Has taken 3 lots from travellers."),
                "and what the counter already owes the traveller is not forgotten");
        }

        /// <summary>
        /// CLAUDE.md's observability rule: the record of a sale must say whether a
        /// settlement shortage moved the price, or "why did this counter pay 20 and not 7?"
        /// cannot be answered from the diag stream.
        /// </summary>
        [Test]
        public void ASaleUnderThePremiumIsMarkedInTheTradeRecord()
        {
            var (zone, player, innkeeper) = Tine();
            Diag.ResetAll();
            var perch = Perch(player, 2);
            Assert.IsTrue(TradeSystem.SellToTrader(player, innkeeper, perch, out string refusal), refusal);
            var sold = DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "Sold", Limit = 8 });
            Assert.IsNotEmpty(sold.Records, "a completed sale is recorded");
            string payload = sold.Records[sold.Records.Count - 1].PayloadJson ?? "";
            TestContext.WriteLine($"the record: {payload}");
            StringAssert.Contains("\"shortage\":true", payload.Replace(" ", ""));

            Weir(zone).Stage = RepairStage.StableRepair;
            Diag.ResetAll();
            var ordinary = Perch(player, 2);
            Assert.IsTrue(TradeSystem.SellToTrader(player, innkeeper, ordinary, out string why), why);
            var plain = DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "Sold", Limit = 8 });
            Assert.IsNotEmpty(plain.Records);
            StringAssert.Contains("\"shortage\":false",
                (plain.Records[plain.Records.Count - 1].PayloadJson ?? "").Replace(" ", ""));
        }
    }
}
