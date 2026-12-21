using System;
using System.Collections.Generic;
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
    /// Tine's gapped weir, and the choice it puts on a length of salvaged timber.
    ///
    /// Tine's inn has paid the full worth of lake perch since 2026-12-11, because the weir
    /// is gapped and the inn has no fish of its own. The weir's own repair takes salvaged
    /// timber -- the same material the Drowned Ledger's survey line wants, fifteen world
    /// steps away. From 2026-12-12 Tine's quartermaster buys four lengths to drive stakes
    /// across the gap, and when they go in the weir catches again: the inn stops paying
    /// the premium for fish until the stakes give.
    ///
    /// So the same four lengths are worth something at either end of the map, and selling
    /// them here ends the fishing premium here. That is the point: a real choice with a
    /// visible consequence, not two counters that both just pay.
    ///
    /// The zone, the traders, the site record and every sale are the real ones (seed 64).
    /// Controlled, and marked where it happens: the goods are created in the pack, and the
    /// clock is moved by hand to reach a relapse.
    /// </summary>
    public sealed class TineWeirNeedTests
    {
        private const int TineX = 13, TineY = 7, LedgerX = 17, LedgerY = 5, Need = 4;
        private EntityFactory factory, previousTrader, previousRestock;
        private System.Random previousRng;
        private TurnManager previousClock;
        private OverworldZoneManager manager;
        private int turn;

        [SetUp]
        public void SetUp()
        {
            previousTrader = TraderPart.Factory; previousRestock = TraderRestockSystem.Factory;
            previousRng = TraderPart.Rng; previousClock = TurnManager.Active;
            _ = new TurnManager();
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            LootTableRegistry.InitializeFromJsonSources(Directory
                .GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot"), "*.json")
                .OrderBy(path => path).Select(File.ReadAllText));
            TraderPart.Factory = factory; TraderRestockSystem.Factory = factory;
            TraderPart.Rng = new System.Random(64);
            FactionManager.Initialize(); PlaceDemands.ResetForTests(); MessageLog.Clear(); Diag.ResetAll();
            manager = new OverworldZoneManager(factory, 64);
            turn = 0;
        }

        [TearDown]
        public void TearDown()
        {
            TraderPart.Factory = previousTrader; TraderRestockSystem.Factory = previousRestock;
            TraderPart.Rng = previousRng;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
            LootTableRegistry.ResetForTests(); PlaceDemands.ResetForTests();
            SettlementRuntime.ActiveZone = null; FactionManager.Reset();
        }

        private sealed class Town
        {
            public Zone Zone; public Entity Player, Quartermaster, Innkeeper;
            public PlaceDemandPart Timber, Fish;
            public RepairableSiteState Site(string id) => SettlementManager.Current.GetSite(Zone.ZoneID, id);
        }

        private Town Arrive(int x, int y)
        {
            var zone = manager.GetZone(WorldMap.ToZoneID(x, y, 0));
            manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
            TraderRestockSystem.RestockZone(zone, 1);
            SettlementManager.Current.SetCurrentTurnProvider(() => turn);
            var people = zone.GetAllEntities().Where(item => item?.GetPart<TraderPart>() != null).ToList();
            var town = new Town
            {
                Zone = zone, Player = factory.CreateEntity("Player"),
                Quartermaster = people.First(item => item.GetPart<TraderPart>().StockTable == "QuartermasterStock"),
                Innkeeper = people.First(item => item.GetPart<TraderPart>().StockTable == "InnkeeperStock"),
            };
            town.Timber = town.Quartermaster.GetPart<PlaceDemandPart>();
            town.Fish = town.Innkeeper.GetPart<PlaceDemandPart>();
            town.Player.GetPart<InventoryPart>().MaxWeight = 4000;
            bool placed = false;
            for (int px = 1; px < Zone.Width - 1 && !placed; px++)
                for (int py = 1; py < Zone.Height - 1 && !placed; py++)
                    if (zone.GetCell(px, py) is { } cell && !cell.IsWall() && !cell.IsInterior
                        && !cell.Occupants.Any(item => item.GetPart<PhysicsPart>() is { Solid: true }))
                        placed = zone.AddEntity(town.Player, px, py);
            Assert.IsTrue(placed, "the player stands in the town");
            return town;
        }

        private Entity Carry(Town town, string blueprint, int units)
        {
            var goods = factory.CreateEntity(blueprint);
            goods.GetPart<StackerPart>().StackCount = units;
            Assert.IsTrue(town.Player.GetPart<InventoryPart>().AddObject(goods));
            return town.Player.GetPart<InventoryPart>().Objects.First(item => item.BlueprintName == blueprint);
        }

        private int Sell(Town town, Entity goods, Entity to)
        {
            int before = TradeSystem.GetDrams(town.Player);
            Assert.IsTrue(TradeSystem.SellToTrader(town.Player, to, goods, out string refusal), refusal);
            return TradeSystem.GetDrams(town.Player) - before;
        }

        private static string Read(Town town, Entity keeper)
            => keeper.GetPart<PlaceDemandPart>()?.DescribeState(new DescribeContext
            { Viewer = town.Player, Zone = town.Zone, Cell = town.Zone.GetEntityCell(keeper) }) ?? "";

        private static string WeirDetails(Town tine)
        {
            var weir = tine.Zone.GetAllEntities().Single(item => item.BlueprintName == "FishingWeir");
            var cell = tine.Zone.GetEntityCell(weir);
            cell.IsVisible = cell.Explored = true;
            var document = ExamineDocumentBuilder.BuildWorld(weir, tine.Zone, cell, tine.Player);
            Assert.NotNull(document);
            return string.Join("\n", document.Sections.Select(section => section.Text));
        }

        // ════════════════════════════════════════════════════════════════════════
        //  What the quartermaster wants, and says
        // ════════════════════════════════════════════════════════════════════════

        [Test]
        public void TheQuartermasterWantsFourLengthsForTheGapAndSaysSoWhenYouTalk()
        {
            var tine = Arrive(TineX, TineY);
            Assert.IsNotNull(tine.Timber, "Tine's quartermaster carries the weir's need");
            Assert.Less((int)tine.Site("Weir").Stage, (int)RepairStage.TemporarilyPurified, "as generated, the weir is gapped");
            Assert.AreEqual(Need, tine.Timber.Remaining);

            string reader = Read(tine, tine.Quartermaster);
            TestContext.WriteLine("reader: " + reader);
            Assert.That(reader, Does.Contain("Wants 4 more salvaged timber").And.Contain("stakes across the gap at the waterline"));

            string said = PlaceDemandPart.AppendText("Well met.", tine.Quartermaster, "Start");
            TestContext.WriteLine("said: " + said);
            Assert.That(said, Does.Contain("4 more lengths and the weir gets its stakes back"));
        }

        [Test]
        public void TimberQuoteNamesTheDurationBeforeTheLastLengthChangesHands()
        {
            var tine = Arrive(TineX, TineY);
            Sell(tine, Carry(tine, "SalvagedTimber", Need - 1), tine.Quartermaster);
            var last = Carry(tine, "SalvagedTimber", 1);
            var definition = tine.Timber.Definition();
            Assert.AreEqual(2 * WorldClock.DayLengthTicks, definition.Holds);
            string duration = WorldClock.DescribeDuration(definition.Holds);
            string greeting = PlaceDemandPart.AppendText("", tine.Quartermaster, "Start", tine.Player);
            Assert.That(greeting, Does.Contain(duration).And.Contain("1 more length").And.Not.Contain("1 more lengths"));
            Assert.That(Read(tine, tine.Quartermaster), Does.Contain(duration).And.Contain("3 of 4 set aside"));
            Assert.AreEqual(1, tine.Timber.Remaining);
            Assert.True(tine.Fish.IsShort());
            Sell(tine, last, tine.Quartermaster);
            Assert.AreEqual(turn + definition.Holds, tine.Site("Weir").RelapseAtTurn);
            Assert.False(tine.Fish.IsShort());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TimberDirectionsFollowTheOpenOrderWithoutVisitingTheDistrict(bool atWeir)
        {
            var tine = Arrive(TineX, TineY);
            string Directions() => atWeir ? WeirDetails(tine)
                : PlaceDemandPart.AppendText("", tine.Quartermaster, "Start", tine.Player);
            var cached = manager.CachedZones.Keys.ToArray();
            void CheckLead()
            {
                var text = Directions().ToLowerInvariant();
                Assert.That(text, Does.Contain("sella").And.Contain("shelter").And.Contain("two stretches east")
                    .And.Contain("peat works").And.Contain("sound hatchet"));
                Assert.AreEqual(text.IndexOf("peat works", StringComparison.Ordinal), text.LastIndexOf("peat works", StringComparison.Ordinal));
            }

            CheckLead();
            Sell(tine, Carry(tine, "SalvagedTimber", Need - 1), tine.Quartermaster);
            CheckLead();
            Assert.AreEqual(1, tine.Timber.Remaining);
            Sell(tine, Carry(tine, "SalvagedTimber", 1), tine.Quartermaster);
            StringAssert.DoesNotContain("Sella", Directions());
            turn = tine.Site("Weir").RelapseAtTurn.Value;
            SettlementManager.Current.AdvanceSettlement(tine.Zone.ZoneID, turn);
            CheckLead();
            BookConcord(tine);
            StringAssert.DoesNotContain("Sella", Directions());
            CollectionAssert.AreEquivalent(cached, manager.CachedZones.Keys);
        }

        [TestCase(null)]
        [TestCase(SoddenDistrictPlan.StopZoneID)]
        [TestCase(SoddenDistrictPlan.CrossingZoneID)]
        [TestCase(SoddenDistrictPlan.WorksZoneID)]
        public void AWorldWithoutTheRouteStillNamesTheLocalTimberBuyer(string absent)
        {
            var tine = Arrive(TineX, TineY);
            if (absent == null) manager.Exploration = SpreadExplorationPlan.Legacy(manager);
            else
            {
                var site = WorldMap.FromZoneID(absent);
                manager.WorldMap.Tiles[site.x, site.y] = BiomeType.Spread;
            }
            Assert.That(WeirDetails(tine), Does.Contain("salvaged timber").And.Not.Contain("Sella"));
            Assert.That(PlaceDemandPart.AppendText("", tine.Quartermaster, "Start", tine.Player),
                Does.Contain("4 more lengths").And.Not.Contain("Sella"));
        }

        [Test]
        public void TimberDirectionsStayOffTheShortMenuAndTheFishOrder()
        {
            var tine = Arrive(TineX, TineY);
            var weir = tine.Zone.GetAllEntities().Single(item => item.BlueprintName == "FishingWeir");
            var lines = new List<string>();
            weir.GetPart<PlaceSiteObjectPart>().AppendMenuStatus(new DescribeContext
            { Viewer = tine.Player, Zone = tine.Zone, Cell = tine.Zone.GetEntityCell(weir) }, lines);
            Assert.That(string.Join(" ", lines), Does.Contain("salvaged timber").And.Not.Contain("Sella"));
            StringAssert.DoesNotContain("Sella", PlaceDemandPart.AppendText("", tine.Innkeeper, "Start", tine.Player));
            Assert.True(tine.Zone.RemoveEntity(tine.Quartermaster));
            Assert.That(WeirDetails(tine), Does.Contain("buying lake perch").And.Not.Contain("Sella"));
        }

        private static void BookConcord(Town tine)
        {
            TradeSystem.SetDrams(tine.Player, 100);
            Assert.NotNull(tine.Site("Weir"));
            Assert.IsNull(SettlementManager.Current.BookWeirContract(tine.Zone.ZoneID, "Weir", tine.Player, 45));
        }

        [TestCase(0)]
        [TestCase(3)]
        public void BookedWeirLeavesOrdinaryTimberOnTheShelfAndFishInDemand(int supplied)
        {
            var tine = Arrive(TineX, TineY);
            if (supplied > 0) Sell(tine, Carry(tine, "SalvagedTimber", supplied), tine.Quartermaster);
            var timber = Carry(tine, "SalvagedTimber", Need - supplied);
            int Shelf() => tine.Quartermaster.GetPart<InventoryPart>().Objects
                .Where(item => item.BlueprintName == "SalvagedTimber").Sum(item => item.GetPart<StackerPart>().StackCount);
            int before = Shelf();
            int premium = TradeSystem.GetSellPrice(timber, TradeSystem.GetTradePerformance(tine.Player), tine.Quartermaster);
            BookConcord(tine);
            int paid = Sell(tine, timber, tine.Quartermaster);
            Assert.AreEqual(before + Need - supplied, Shelf(), "The booked crew cannot use these lengths.");
            Assert.Less(paid, premium);
            Assert.AreEqual(supplied, tine.Timber.Units);
            Assert.AreEqual(supplied, tine.Timber.TotalUnits);
            Assert.Zero(tine.Timber.Rounds);
            Assert.AreEqual(RepairStage.Fouled, tine.Site("Weir").Stage);
            Assert.AreEqual(20, Sell(tine, Carry(tine, "LakePerch", 4), tine.Innkeeper));
            turn += WorldClock.DayLengthTicks;
            SettlementManager.Current.AdvanceSettlement(tine.Zone.ZoneID, turn);
            Assert.AreEqual(RepairMethodId.Contracted, tine.Site("Weir").ResolvedByMethod);
            Assert.False(tine.Fish.IsShort());
            Assert.Zero(tine.Timber.Remaining);
        }

        [Test]
        public void BookedWeirClosesBothTheTimberCounterAndIncomingOrders()
        {
            var tine = Arrive(TineX, TineY);
            var timber = Carry(tine, "SalvagedTimber", Need);
            int Open() => CommercialNeed.Room(tine.Quartermaster, "site.Weir", timber, turn);
            Assert.AreEqual(Need, Open());
            BookConcord(tine);
            Assert.Zero(Open());
            Assert.False(PlaceDemands.Unmet(tine.Timber.Definition(), tine.Zone.ZoneID));
            Assert.True(PlaceDemands.Unmet(tine.Fish.Definition(), tine.Zone.ZoneID));
            Assert.Zero(PlaceDemandPart.PremiumUnits(tine.Quartermaster, timber, Need));
            Assert.False(tine.Timber.Wanted(timber));
        }

        [Test]
        public void BookedWeirBuyerExplainsTheOrdinaryPriceWithoutClaimingTheWeirIsFixed()
        {
            var tine = Arrive(TineX, TineY);
            BookConcord(tine);
            foreach (string text in new[] { Read(tine, tine.Quartermaster),
                PlaceDemandPart.AppendText("", tine.Quartermaster, "Start", tine.Player) })
                Assert.That(text, Does.Contain("Concord").And.Contain("counter rate").And.Not.Contain("more lengths")
                    .And.Not.Contain("Wants").And.Not.Contain("holding"));
            Assert.That(PlaceDemandPart.AppendText("", tine.Innkeeper, "Start", tine.Player), Does.Contain("pay extra"));
            Assert.That(PlaceDemandPart.AppendText("Rumor.", tine.Quartermaster, "Rumors", tine.Player), Is.EqualTo("Rumor."));
        }

        [Test]
        public void WeirStandsOutOnStoneAndBothBuyersKnowWhereTheWorkIs()
        {
            var tine = Arrive(TineX, TineY);
            var weir = tine.Zone.GetAllEntities().Single(item => item.BlueprintName == "FishingWeir");
            string Hue()
            {
                weir.FireEventAndRelease(GameEvent.New("Render"));
                return weir.GetPart<RenderPart>().ColorString;
            }
            Assert.AreEqual("&C", Hue(), "Gray on Tine's stone was almost invisible.");
            foreach (var owner in new[] { tine.Quartermaster, tine.Innkeeper })
                StringAssert.Contains("The fishing weir is ", PlaceDemandPart.AppendText("", owner, "Start", tine.Player));
            Sell(tine, Carry(tine, "SalvagedTimber", Need), tine.Quartermaster);
            Assert.AreEqual("&W", Hue());
            Assert.True(tine.Zone.RemoveEntity(weir));
            StringAssert.DoesNotContain("The fishing weir is ", PlaceDemandPart.AppendText("", tine.Innkeeper, "Start", tine.Player));
        }

        [Test]
        public void TheGappedWeirSaysWhoBuysTimberForIt()
        {
            var tine = Arrive(TineX, TineY);
            string pointer = PlaceDemands.PointerFor("Tine", "Weir", "SalvagedTimber");
            TestContext.WriteLine("pointer: " + pointer);
            Assert.That(pointer, Does.Contain("Tine's quartermaster").And.Contain("salvaged timber"));

            // The interact menu is the first thing a player reads at the weir, and in play
            // on 2026-12-12 it was the one surface that did not carry the pointer.
            var weir = tine.Zone.GetAllEntities().First(item => item.GetPart<PlaceSiteObjectPart>()?.SiteId == "Weir");
            var menu = new List<string>();
            weir.GetPart<PlaceSiteObjectPart>().AppendMenuStatus(new DescribeContext
            { Viewer = tine.Player, Zone = tine.Zone, Cell = tine.Zone.GetEntityCell(weir) }, menu);
            TestContext.WriteLine("menu:\n  " + string.Join("\n  ", menu));
            Assert.That(string.Join(" ", menu), Does.Contain(pointer), "the menu says who buys for it");

            // Which way to walk. In play the pointer named the quartermaster and a quarter
            // of an hour of walking did not find him.
            var where = tine.Zone.GetEntityCell(tine.Quartermaster);
            var at = tine.Zone.GetEntityCell(tine.Player);
            string expected = where.Y < at.Y - 2 ? "north" : where.Y > at.Y + 2 ? "south" : "";
            expected += where.X < at.X - 2 ? (expected.Length > 0 ? "-" : "") + "west"
                : where.X > at.X + 2 ? (expected.Length > 0 ? "-" : "") + "east" : "";
            TestContext.WriteLine($"player {at.X},{at.Y} quartermaster {where.X},{where.Y} -> {expected}");
            Assert.That(string.Join(" ", menu), expected == ""
                ? (NUnit.Framework.Constraints.IResolveConstraint)Does.Contain("close by")
                : Does.Contain("somewhere " + expected + " of here"));

            // The same broken thing also says the inn is buying the fish it is not
            // catching: one installation, two livings, both readable where it stands.
            Assert.That(string.Join(" ", menu), Does.Contain("The inn is buying lake perch and cutlass perch while it is gapped."));

            Sell(tine, Carry(tine, "SalvagedTimber", Need), tine.Quartermaster);
            var staked = new List<string>();
            weir.GetPart<PlaceSiteObjectPart>().AppendMenuStatus(new DescribeContext
            { Viewer = tine.Player, Zone = tine.Zone, Cell = tine.Zone.GetEntityCell(weir) }, staked);
            TestContext.WriteLine("staked:\n  " + string.Join("\n  ", staked));
            Assert.That(string.Join(" ", staked), Does.Not.Contain(pointer), "a weir that is holding asks for nothing");
            Assert.That(string.Join(" ", staked), Does.Not.Contain("buying lake perch"), "nor for fish: it is catching them");
        }

        // ════════════════════════════════════════════════════════════════════════
        //  The consequence: a staked weir catches, so the inn stops paying for fish
        // ════════════════════════════════════════════════════════════════════════

        [Test]
        public void TineInnkeeperDescribesTheUnsoldRoastWhenTheStakesGive()
        {
            var tine = Arrive(TineX, TineY);
            var keeper = tine.Innkeeper;
            var pack = keeper.GetPart<InventoryPart>();
            var stock = keeper.GetPart<MerchantStockPart>();
            Assert.NotNull(stock);
            string Greet() => PlaceDemandPart.AppendText("Warm hearth.", keeper, "Start").ToLowerInvariant();
            Assert.True(tine.Fish.IsShort());
            Sell(tine, Carry(tine, "SalvagedTimber", Need), tine.Quartermaster);
            Assert.False(tine.Fish.IsShort());
            Assert.False(pack.Objects.Any(item => item.BlueprintName == "RoastedLakePerch"),
                "The patch changes prices before it brings in a new meal.");
            string patched = Greet();

            // The crew patch lasts through the next regular consignment.
            int expiry = tine.Site("Weir").RelapseAtTurn.Value;
            turn = stock.LastSpecialTick + WorldClock.DayLengthTicks;
            Assert.Less(turn, expiry);
            Assert.True(MerchantStockService.Reconcile(keeper, tine.Zone, turn));
            var roast = pack.Objects.Single(item => item.BlueprintName == "RoastedLakePerch");
            Assert.True(MerchantStockService.IsSpecial(keeper, roast));
            string supplied = Greet();

            // Let the patch fail before a new lot replaces the one on the counter.
            turn = expiry;
            SettlementManager.Current.AdvanceSettlement(tine.Zone.ZoneID, turn);
            Assert.True(tine.Fish.IsShort());
            string retained = Greet();
            Assert.AreEqual(retained, Greet());
            Assert.That(retained, Does.Contain("weir").And.Contain("perch"));
            Assert.That(retained.Replace('’', '\''), Does.Not.Contain("pot's empty"));
            Assert.That(retained, Does.Match(@"\b(one|1)\b.{0,24}\broast(ed)?\b|\broast(ed)?\b.{0,24}\b(one|1)\b"),
                "The catch has stopped, but one cooked perch is still here.");
            Assert.That(patched, Does.Contain("weir"));
            Assert.AreNotEqual(patched, supplied, "The innkeeper noticed the new meal.");
            Assert.AreNotEqual(supplied, retained, "The weir changed independently of the shelf.");
            Assert.AreSame(keeper, roast.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual("Other", PlaceDemandPart.AppendText("Other", keeper, "Rumors"));

            TradeSystem.SetDrams(tine.Player, 1000);
            Assert.True(TradeSystem.BuyFromTrader(tine.Player, keeper, roast, out string reason), reason);
            Assert.False(pack.Objects.Contains(roast));
            Assert.AreNotEqual(retained, Greet(), "A sale changes what can be offered, even in the same lot.");
        }

        [Test]
        public void TineInnkeeperDoesNotCallThePotEmptyAfterBuyingFreshPerch()
        {
            var tine = Arrive(TineX, TineY);
            Sell(tine, Carry(tine, "LakePerch", 1), tine.Innkeeper);
            Assert.True(tine.Fish.IsShort());
            Assert.True(tine.Innkeeper.GetPart<InventoryPart>().Objects.Any(item => item.BlueprintName == "LakePerch"));
            string greeting = PlaceDemandPart.AppendText("", tine.Innkeeper, "Start").ToLowerInvariant();
            Assert.That(greeting, Does.Contain("perch"));
            Assert.That(greeting.Replace('’', '\''), Does.Not.Contain("pot's empty"));
        }

        [Test]
        public void StakingTheWeirStopsTheInnPayingTheFishPremiumUntilItGives()
        {
            var tine = Arrive(TineX, TineY);
            var perch = Carry(tine, "LakePerch", 4);
            int before = TradeSystem.GetSellPrice(perch, TradeSystem.GetTradePerformance(tine.Player), tine.Innkeeper, 4);
            TestContext.WriteLine("four perch at the inn, weir gapped: " + before);
            Assert.AreEqual(20, before, "the gapped weir pays the full worth of a lot of perch");

            string Greeting() => PlaceDemandPart.AppendText("", tine.Innkeeper, "Start", tine.Player);
            Assert.That(Greeting(), Does.Contain(before + " drams"));
            int paid = Sell(tine, Carry(tine, "SalvagedTimber", Need), tine.Quartermaster);
            TestContext.WriteLine("four lengths to the quartermaster: " + paid);
            Assert.AreEqual(RepairStage.TemporarilyPurified, tine.Site("Weir").Stage, "the stakes go in");

            int after = TradeSystem.GetSellPrice(perch, TradeSystem.GetTradePerformance(tine.Player), tine.Innkeeper, 4);
            TestContext.WriteLine("four perch at the inn, weir staked: " + after);
            Assert.Less(after, before, "the weir is catching, so the inn is no longer short of fish");
            Assert.That(Greeting(), Does.Contain(after + " drams"));
            string inn = Read(tine, tine.Innkeeper);
            TestContext.WriteLine("inn: " + inn);
            Assert.That(inn, Does.Contain("catching again"));

            // Controlled: the clock is moved to the relapse turn, as travel would.
            turn = (tine.Site("Weir").RelapseAtTurn ?? 0) + 1;
            SettlementManager.Current.AdvanceSettlement(tine.Zone.ZoneID, turn);
            TestContext.WriteLine("at the relapse: " + string.Join(" | ", MessageLog.GetRecent(2)));
            Assert.AreEqual(before, TradeSystem.GetSellPrice(perch, TradeSystem.GetTradePerformance(tine.Player), tine.Innkeeper, 4),
                "when the stakes give, the perch go round again and the inn pays again");
            Assert.AreEqual(Need, tine.Timber.Remaining, "and the quartermaster wants his four lengths again");
        }

        /// <summary>Counter-check: fish sold to the inn feed the inn. They do not stake the weir.</summary>
        [Test]
        public void SellingPerchToTheInnLeavesTheWeirGapped()
        {
            var tine = Arrive(TineX, TineY);
            Sell(tine, Carry(tine, "LakePerch", 4), tine.Innkeeper);
            Assert.Less((int)tine.Site("Weir").Stage, (int)RepairStage.TemporarilyPurified, "fish do not mend a weir");
            Assert.AreEqual(Need, tine.Timber.Remaining);
        }

        /// <summary>Counter-check: the premium is four lengths' worth, not every length.</summary>
        [Test]
        public void TheFifthLengthFetchesTheCounterRate()
        {
            var tine = Arrive(TineX, TineY);
            var timber = Carry(tine, "SalvagedTimber", 8);
            var perf = TradeSystem.GetTradePerformance(tine.Player);
            int four = TradeSystem.GetSellPrice(timber, perf, tine.Quartermaster, 4);
            int eight = TradeSystem.GetSellPrice(timber, perf, tine.Quartermaster, 8);
            TestContext.WriteLine($"four {four} / eight {eight}");
            Assert.Less(eight - four, four, "what is past the need fetches the ordinary counter rate");
        }

        // ════════════════════════════════════════════════════════════════════════
        //  The choice
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Which counters Tine and the Drowned Ledger are actually generated with, over
        /// ten worlds. A demand that names one stock table is only as reliable as the
        /// generator's willingness to place that keeper, and in the world I played Tine
        /// had no quartermaster at all.
        /// </summary>
        [Test]
        public void Receipts_WhichCountersTheseTownsAreGeneratedWith()
        {
            foreach (var (name, x, y) in new[] { ("Tine", TineX, TineY), ("the Drowned Ledger", LedgerX, LedgerY) })
            {
                var counts = new Dictionary<string, int>();
                for (int seed = 60; seed < 70; seed++)
                {
                    TraderPart.Rng = new System.Random(seed);
                    var world = new OverworldZoneManager(factory, seed);
                    var zone = world.GetZone(WorldMap.ToZoneID(x, y, 0));
                    world.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
                    TraderRestockSystem.RestockZone(zone, 1);
                    foreach (var table in zone.GetAllEntities().Select(item => item?.GetPart<TraderPart>()?.StockTable)
                        .Where(table => !string.IsNullOrEmpty(table)).Distinct())
                        counts[table] = counts.GetValueOrDefault(table) + 1;
                }
                TestContext.WriteLine(name + ", counters present in 10 worlds:");
                foreach (var pair in counts.OrderByDescending(pair => pair.Value))
                    TestContext.WriteLine($"    {pair.Value,2}/10  {pair.Key}");
            }
        }

        /// <summary>
        /// Found in play on 2026-12-12: the Tine of that world had no quartermaster at
        /// all -- an innkeeper, a merchant, a tinker, an elder, a warden and villagers,
        /// and nobody to state the weir's need. A demand names its counters best first
        /// and goes to the best one the settlement actually has.
        /// </summary>
        [Test]
        public void ATownWithoutAQuartermasterStillHasSomebodyWhoBuysForTheWeir()
        {
            var tine = Arrive(TineX, TineY);
            var quartermaster = tine.Quartermaster;
            var merchant = tine.Zone.GetAllEntities().First(item => item.GetPart<TraderPart>()?.StockTable == "MerchantStock");
            Assert.IsNotNull(quartermaster.GetPart<PlaceDemandPart>(), "the quartermaster outranks the merchant and carries it");
            Assert.IsNull(merchant.GetPart<PlaceDemandPart>(), "and the merchant does not, while he is there");

            // The quartermaster leaves town; the merchant is what the weir has left.
            tine.Zone.RemoveEntity(quartermaster);
            TraderRestockSystem.RestockZone(tine.Zone, 2);
            var carried = merchant.GetPart<PlaceDemandPart>();
            Assert.IsNotNull(carried, "somebody in the town states the need");
            TestContext.WriteLine("without a quartermaster: " + Read(tine, merchant));
            Assert.That(Read(tine, merchant), Does.Contain("Wants 4 more salvaged timber"));
            Assert.AreEqual(1, tine.Zone.GetAllEntities()
                .Count(item => item?.GetPart<PlaceDemandPart>()?.Wants == "SalvagedTimber"), "and only one of them");
        }

        // ════════════════════════════════════════════════════════════════════════
        //  Hypothesis-driven pass over tonight's own code (2026-12-12)
        // ════════════════════════════════════════════════════════════════════════

        /// <summary>Reading the broken thing must not be what does the work.</summary>
        [Test]
        public void Adversarial_ReadingTheWeirDoesNotStakeIt()
        {
            var tine = Arrive(TineX, TineY);
            var weir = tine.Zone.GetAllEntities().First(item => item.GetPart<PlaceSiteObjectPart>()?.SiteId == "Weir");
            Sell(tine, Carry(tine, "SalvagedTimber", Need - 1), tine.Quartermaster);
            Assert.AreEqual(Need - 1, tine.Timber.Units, "three of four are set aside");
            Assert.AreEqual(RepairStage.Fouled, tine.Site("Weir").Stage);
            for (int look = 0; look < 5; look++)
            {
                var menu = new List<string>();
                weir.GetPart<PlaceSiteObjectPart>().AppendMenuStatus(new DescribeContext
                { Viewer = tine.Player, Zone = tine.Zone, Cell = tine.Zone.GetEntityCell(weir) }, menu);
                Read(tine, tine.Quartermaster);
            }
            Assert.AreEqual(RepairStage.Fouled, tine.Site("Weir").Stage, "looking is not staking");
            Assert.AreEqual(1, tine.Timber.Remaining);
            Assert.AreEqual(0, tine.Timber.Rounds);
        }

        /// <summary>A dead keeper buys nothing, and the weir stops naming them.</summary>
        [Test]
        public void Adversarial_AKeeperWhoIsGoneIsNotStillAdvertisedByTheWeir()
        {
            var tine = Arrive(TineX, TineY);
            var weir = tine.Zone.GetAllEntities().First(item => item.GetPart<PlaceSiteObjectPart>()?.SiteId == "Weir");
            string Lines()
            {
                var menu = new List<string>();
                weir.GetPart<PlaceSiteObjectPart>().AppendMenuStatus(new DescribeContext
                { Viewer = tine.Player, Zone = tine.Zone, Cell = tine.Zone.GetEntityCell(weir) }, menu);
                return string.Join(" ", menu);
            }
            Assert.That(Lines(), Does.Contain("quartermaster buys salvaged timber").And.Contain("buying lake perch"));
            tine.Zone.RemoveEntity(tine.Quartermaster);
            tine.Zone.RemoveEntity(tine.Innkeeper);
            TestContext.WriteLine("with both gone: " + Lines());
            Assert.That(Lines(), Does.Not.Contain("quartermaster buys salvaged timber"));
            Assert.That(Lines(), Does.Not.Contain("buying lake perch"));
        }

        /// <summary>Two counters carrying the same need must not say the same line twice.</summary>
        [Test]
        public void Adversarial_TwoCountersWithTheSameNeedSayItOnce()
        {
            var tine = Arrive(TineX, TineY);
            var weir = tine.Zone.GetAllEntities().First(item => item.GetPart<PlaceSiteObjectPart>()?.SiteId == "Weir");
            var merchant = tine.Zone.GetAllEntities().First(item => item.GetPart<TraderPart>()?.StockTable == "MerchantStock");
            // A part left over from an older save, on a counter Ensure would not choose.
            merchant.AddPart(new PlaceDemandPart { Place = "Tine", SiteId = "Weir", Wants = "SalvagedTimber" });
            var menu = new List<string>();
            weir.GetPart<PlaceSiteObjectPart>().AppendMenuStatus(new DescribeContext
            { Viewer = tine.Player, Zone = tine.Zone, Cell = tine.Zone.GetEntityCell(weir) }, menu);
            TestContext.WriteLine("menu:\n  " + string.Join("\n  ", menu));
            Assert.AreEqual(1, menu.Count(line => line.StartsWith("Tine's quartermaster buys")),
                "one need, one line, however many counters are carrying it");
        }

        /// <summary>A standing shortage has no number to put in its ask.</summary>
        [Test]
        public void Adversarial_TheInnsAskHasNoCountToName()
        {
            var tine = Arrive(TineX, TineY);
            Assert.AreEqual(int.MaxValue, tine.Fish.Remaining, "the inn's shortage has no stated end");
            string said = PlaceDemandPart.AppendText("Warm hearth.", tine.Innkeeper, "Start");
            TestContext.WriteLine("said: " + said);
            Assert.That(said, Does.Contain("If you have perch").And.Not.Contain("{0}").And.Not.Contain("2147483647"));
        }

        /// <summary>
        /// What four lengths are worth at either end of the map, and what each one does
        /// to the place that takes it. Evidence for the choice, not an assertion about
        /// which is better.
        /// </summary>
        [Test]
        public void Receipts_TheSameFourLengthsAtTwoDestinations()
        {
            var tine = Arrive(TineX, TineY);
            var tinePerf = TradeSystem.GetTradePerformance(tine.Player);
            var tineTimber = Carry(tine, "SalvagedTimber", 4);
            TestContext.WriteLine("Tine, weir gapped:");
            TestContext.WriteLine("    quartermaster pays " + TradeSystem.GetSellPrice(tineTimber, tinePerf, tine.Quartermaster, 4)
                + " for four, counter rate " + TradeSystem.GetSellPrice(tineTimber, tinePerf, tine.Innkeeper, 4));
            TestContext.WriteLine("    " + PlaceDemands.PointerFor("Tine", "Weir", "SalvagedTimber"));
            TestContext.WriteLine("    and while they hold, four perch at the inn fall from "
                + TradeSystem.GetSellPrice(Carry(tine, "LakePerch", 4), tinePerf, tine.Innkeeper, 4) + " to the counter rate");

            var ledger = Arrive(LedgerX, LedgerY);
            var ledgerPerf = TradeSystem.GetTradePerformance(ledger.Player);
            var ledgerTimber = Carry(ledger, "SalvagedTimber", 4);
            TestContext.WriteLine("the Drowned Ledger, survey line out:");
            TestContext.WriteLine("    quartermaster pays " + TradeSystem.GetSellPrice(ledgerTimber, ledgerPerf, ledger.Quartermaster, 4)
                + " for four of six, counter rate " + TradeSystem.GetSellPrice(ledgerTimber, ledgerPerf, ledger.Innkeeper, 4));
            TestContext.WriteLine("    " + PlaceDemands.PointerFor("the Drowned Ledger", "SurveyLine"));
            Assert.AreEqual(6, ledger.Timber.Remaining, "the Ledger still wants its own six");
        }
    }
}
