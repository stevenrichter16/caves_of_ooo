using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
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

        // ── the authored catalogue ──────────────────────────────────────────

        [Test]
        public void TheShippedCatalogueIsExactlyTheAuthoredDemands()
        {
            PlaceDemands.ResetForTests();
            Assert.AreEqual(1, PlaceDemands.Count, "each demand is deliberate; a new one needs its own slice");
            var demand = PlaceDemands.For(WorldMap.ToZoneID(TineX, TineY, 0), "InnkeeperStock");
            Assert.IsNotNull(demand);
            Assert.AreEqual("Weir", demand.SiteId);
            Assert.AreEqual("LakePerch", demand.Wants);
            Assert.IsTrue(factory.Blueprints.ContainsKey(demand.Wants), "a demand for goods that do not exist is a typo");
            Assert.IsNotNull(PlaceSiteCatalog.Get(demand.Place, demand.SiteId), "and so is a demand on a site that does not exist");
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
            TestContext.WriteLine($"Tine: {withDemand} of {traders} counters carry the demand");
            Assert.AreEqual(1, withDemand, "exactly the authored counter, and no other");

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
    }
}
