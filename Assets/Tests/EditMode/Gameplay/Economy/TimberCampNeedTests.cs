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
    /// The Drowned Ledger's quartermaster and salvaged timber, after the sale.
    ///
    /// Before 2026-12-12 the camp paid the full worth of any amount of timber for as long
    /// as the survey line was out, and the timber then sat on her shelf: a premium with
    /// no end and goods with no use. The camp now needs six lengths, says so, pays the
    /// premium for exactly those, takes them off the shelf, and stakes the line with them
    /// through the settlement's ordinary patch. The patch fails in the peat as any patch
    /// does, which is what makes the next delivery wanted.
    ///
    /// The zone, the trader, the site record and every sale are the real ones (seed 64).
    /// Controlled, and marked where it happens: the player's timber is created in the
    /// pack, and the clock is moved by hand to reach a relapse.
    /// </summary>
    public sealed class TimberCampNeedTests
    {
        private const int LedgerX = 17, LedgerY = 5, Need = 6, Holds = 2 * WorldClock.DayLengthTicks;
        private EntityFactory factory, previousTrader, previousRestock;
        private System.Random previousRng;
        private TurnManager previousClock;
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

        private sealed class Camp
        {
            public Zone Zone; public Entity Player, Dremma, Innkeeper; public PlaceDemandPart Demand;
            public RepairableSiteState Line => SettlementManager.Current.GetSite(Zone.ZoneID, "SurveyLine");
            public string Read() => Demand.DescribeState(new DescribeContext { Viewer = Player, Zone = Zone, Cell = Zone.GetEntityCell(Dremma) });
            public int Shelf => Dremma.GetPart<InventoryPart>().Objects.Where(item => item.BlueprintName == "SalvagedTimber")
                .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
            public int Pack => Player.GetPart<InventoryPart>().Objects.Where(item => item.BlueprintName == "SalvagedTimber")
                .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
        }

        /// <summary>
        /// Found in play on 2026-12-12: the line named oak and willow and nothing else,
        /// and the quartermaster took about 190 steps to find. The broken line now says
        /// who is buying for it; a patched or mended line does not.
        /// </summary>
        [Test]
        public void TheBrokenLineSaysWhoBuysForIt()
        {
            var camp = Arrive();
            var line = camp.Zone.GetAllEntities().First(item => item.BlueprintName == "SurveyLine").GetPart<PlaceSiteObjectPart>();
            string Reads() => line.DescribeState(new DescribeContext { Viewer = camp.Player, Zone = camp.Zone, Cell = camp.Zone.GetEntityCell(line.ParentEntity), Full = true });
            TestContext.WriteLine("out: " + Reads());
            Assert.That(Reads(), Does.Contain("quartermaster buys salvaged timber"));
            // The examine panel drops this part's state reader while the repair bill shows,
            // so the bill itself has to carry it. Found in play: it did not.
            string bill = (string)typeof(PlaceSiteObjectPart).GetMethod("ExamineRepairRequirements",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(line, null);
            TestContext.WriteLine("bill: " + bill);
            Assert.That(bill, Does.Contain("quartermaster buys salvaged timber"));
            Sell(camp, Timber(camp, Need));
            TestContext.WriteLine("staked: " + Reads());
            Assert.That(Reads(), Does.Not.Contain("quartermaster buys"), "a holding line asks for nothing");
            Assert.AreEqual("", PlaceDemands.PointerFor("Gantry", "GuestPole"), "a place with nobody buying for it says nothing");
            Assert.AreEqual("", PlaceDemands.PointerFor(null, "SurveyLine"));
        }

        /// <summary>
        /// Hypothesis: timber stacks at twenty, so a traveller with twenty-six lengths
        /// carries two stacks, and a deal with six marked on each prices each line as
        /// if the whole need were still open: twice the premium for one need.
        /// </summary>
        [Test]
        public void Adversarial_TwoStacksInOneDealShareTheOneNeed()
        {
            var camp = Arrive();
            Timber(camp, 20); Timber(camp, 6);
            var stacks = camp.Player.GetPart<InventoryPart>().Objects.Where(item => item.BlueprintName == "SalvagedTimber").ToList();
            Assert.AreEqual(2, stacks.Count, "twenty-six lengths are two stacks");
            double perf = TradeSystem.GetTradePerformance(camp.Player);
            int sixAtPremium = TradeSystem.GetSellPrice(stacks[0], perf, camp.Dremma, Need);
            int twelveInOne = TradeSystem.GetSellPrice(stacks[0], perf, camp.Dremma, 2 * Need);

            var deal = new BarterDeal(camp.Player, camp.Dremma);
            Assert.IsTrue(deal.SetGive(stacks[0], Need));
            Assert.IsTrue(deal.SetGive(stacks[1], Need));
            TestContext.WriteLine($"six at the premium {sixAtPremium}; twelve in one line {twelveInOne}; six and six on two lines {deal.GiveValue}");
            Assert.Less(deal.GiveValue, 2 * sixAtPremium, "the second line is not paid the premium again");
            Assert.That(deal.GiveValue, Is.InRange(twelveInOne - 1, twelveInOne + 1), "two lines pay what one line of the same units pays");

            int purse = TradeSystem.GetDrams(camp.Player);
            int quoted = deal.GiveValue;
            Assert.IsTrue(Barter.TryDeal(deal, out string why), why);
            Assert.AreEqual(quoted, TradeSystem.GetDrams(camp.Player) - purse, "paid what was quoted");
            Assert.AreEqual((1, Need), (camp.Demand.Lots, camp.Demand.TotalUnits), "one lot, six units under the premium");
            Assert.IsTrue(camp.Demand.Staked);
        }

        [Test]
        public void TheSurveyCrewCanDriveRoughHaftsAlongsideTimberAndKeepsOnlySix()
        {
            var camp = Arrive();
            var pack = camp.Player.GetPart<InventoryPart>();
            var shelf = camp.Dremma.GetPart<InventoryPart>();
            int Hafts(InventoryPart inventory) => inventory.Objects.Where(item => item.BlueprintName == "FieldHaftComponent").Sum(BarterDeal.Units);
            int originalHafts = Hafts(shelf);
            int originalTimber = camp.Shelf;
            var timber = Timber(camp, 4);
            for (int i = 0; i < 3; i++)
                Assert.IsTrue(pack.AddObject(factory.CreateEntity("FieldHaftComponent")));
            string preview = camp.Read();
            Assert.That(preview, Does.Contain("salvaged timber ×4").And.Contain("rough field haft ×3"));
            var deal = new BarterDeal(camp.Player, camp.Dremma);
            Assert.IsTrue(deal.SetGive(timber, 4));
            foreach (var haft in pack.Objects.Where(item => item.BlueprintName == "FieldHaftComponent"))
            {
                Assert.That(camp.Demand.Wanted(haft), Is.True);
                Assert.IsTrue(deal.SetGive(haft, BarterDeal.Units(haft)));
            }
            int quote = deal.GiveValue, purse = TradeSystem.GetDrams(camp.Player);
            Assert.IsTrue(Barter.TryDeal(deal, out string why), why);
            Assert.AreEqual(quote, TradeSystem.GetDrams(camp.Player) - purse);
            Assert.AreEqual((1, 6, 1), (camp.Demand.Lots, camp.Demand.TotalUnits, camp.Demand.Rounds));
            Assert.AreEqual(RepairStage.TemporarilyPurified, camp.Line.Stage);
            Assert.AreEqual(originalTimber, camp.Shelf);
            Assert.AreEqual(originalHafts + 1, Hafts(shelf), "the seventh piece stays ordinary sale stock");
            Assert.AreEqual(0, camp.Pack + Hafts(pack));
        }

        [TestCase(false)] [TestCase(true)]
        public void ARepairUsesTheDeliveredWoodAndLeavesProtectedShelfStockAlone(bool useBasket)
        {
            var camp = Arrive();
            var shelf = camp.Dremma.GetPart<InventoryPart>();
            var reserved = factory.CreateEntity("SalvagedTimber");
            reserved.SetTag("NoTrade");
            reserved.GetPart<StackerPart>().StackCount = 3;
            Assert.True(shelf.AddObject(reserved));
            var cargo = Timber(camp, 8);
            if (useBasket)
            {
                var deal = new BarterDeal(camp.Player, camp.Dremma);
                Assert.True(deal.SetGive(cargo, 7));
                Assert.True(Barter.TryDeal(deal, out string reason), reason);
            }
            else Assert.True(TradeSystem.SellToTrader(camp.Player, camp.Dremma, cargo));
            Assert.True(shelf.Objects.Contains(reserved), "a sale cannot spend a different owner's protected supplies");
            Assert.AreEqual(3, BarterDeal.Units(reserved));
            Assert.AreEqual(useBasket ? 1 : 0, camp.Pack);
            Assert.AreEqual(useBasket ? 1 : 2, shelf.Objects.Where(item => item.BlueprintName == "SalvagedTimber" && item != reserved).Sum(BarterDeal.Units));
            Assert.AreEqual((1, Need, 1), (camp.Demand.Lots, camp.Demand.TotalUnits, camp.Demand.Rounds));
        }

        [Test]
        public void SplittingAnArrivalAcrossTwoShelfStacksSetsAsideOnlyTheIncrease()
        {
            var camp = Arrive();
            var shelf = camp.Dremma.GetPart<InventoryPart>();
            var old = factory.CreateEntity("SalvagedTimber");
            old.GetPart<StackerPart>().StackCount = old.GetPart<StackerPart>().MaxStack - 2;
            int before = BarterDeal.Units(old);
            Assert.True(shelf.AddObject(old));
            Sell(camp, Timber(camp, 6));
            Assert.True(shelf.Objects.Contains(old));
            Assert.AreEqual(before, BarterDeal.Units(old));
            Assert.AreEqual(before, camp.Shelf);
            Assert.AreEqual(Need, camp.Demand.TotalUnits);
        }

        [Test]
        public void AFailedBarterReturnsTheReservedTimberAndPaysForNoRepair()
        {
            var camp = Arrive();
            var wood = Timber(camp, Need);
            var pack = camp.Player.GetPart<InventoryPart>();
            var shelf = camp.Dremma.GetPart<InventoryPart>();
            var heavy = factory.CreateEntity("Hatchet");
            heavy.GetPart<RenderPart>().DisplayName = "heavy hatchet";
            Assert.True(shelf.AddObject(heavy));
            heavy.GetPart<PhysicsPart>().Weight = 200;
            pack.MaxWeight = 20;
            TradeSystem.SetDrams(camp.Player, 1000);
            var deal = new BarterDeal(camp.Player, camp.Dremma);
            Assert.True(deal.SetGive(wood, Need));
            Assert.True(deal.SetTake(heavy, 1));
            int purse = TradeSystem.GetDrams(camp.Player);
            Assert.False(Barter.TryDeal(deal, out _));
            Assert.AreEqual(purse, TradeSystem.GetDrams(camp.Player));
            Assert.True(pack.Objects.Contains(wood));
            Assert.AreEqual(Need, camp.Pack);
            Assert.True(shelf.Objects.Contains(heavy));
            Assert.AreEqual((0, 0, 0), (camp.Demand.Lots, camp.Demand.TotalUnits, camp.Demand.Rounds));
            Assert.Less((int)camp.Line.Stage, (int)RepairStage.TemporarilyPurified);
        }

        /// <summary>
        /// Found in play on 2026-12-12: his chat said nothing about timber, so the need
        /// could only be read off him. He now says it while he is short, and stops when
        /// the line is staked. A keeper with no authored ask says nothing.
        /// </summary>
        [Test]
        public void TheKeeperSaysWhatHeIsShortOfWhenYouTalkToHim()
        {
            var camp = Arrive();
            string Greeting(Entity who, string node = "Start") => PlaceDemandPart.AppendText("Live and drink.", who, node);
            TestContext.WriteLine("quartermaster: " + Greeting(camp.Dremma));
            Assert.That(Greeting(camp.Dremma), Does.StartWith("Live and drink.").And.Contain("rough field hafts").And.Contain("6 more for the survey line"));
            Assert.AreEqual("Live and drink.", Greeting(camp.Dremma, "Rack"), "only the greeting node");

            // the Ledger's own innkeeper carries no need of her own, so she says nothing
            Assert.AreEqual("Live and drink.", Greeting(camp.Innkeeper));

            Sell(camp, Timber(camp, Need));
            Assert.IsTrue(camp.Demand.Staked);
            Assert.AreEqual("Live and drink.", Greeting(camp.Dremma), "a staked line asks for nothing");

            Assert.AreEqual("Live and drink.", PlaceDemandPart.AppendText("Live and drink.", null, "Start"));

            // A brace in authored content must not throw inside the conversation's text.
            PlaceDemands.ResetForTests();
            PlaceDemands.InitializeFromJson("{\"Demands\":[{\"Place\":\"the Drowned Ledger\",\"SiteId\":\"SurveyLine\","
                + "\"StockTable\":\"QuartermasterStock\",\"Wants\":\"SalvagedTimber\",\"WantsName\":\"salvaged timber\","
                + "\"Reason\":\"r\",\"Supplied\":\"s\",\"Need\":6,\"Holds\":2400,\"Use\":\"u\",\"Fulfilled\":\"f\","
                + "\"Standing\":\"st\",\"Asks\":\"Timber {0}, say {not a slot}.\"}]}");
            var braces = Arrive();
            Assert.DoesNotThrow(() => Greeting(braces.Dremma));
            TestContext.WriteLine("braces: " + Greeting(braces.Dremma));
            Assert.That(Greeting(braces.Dremma), Does.Contain("Timber 6, say {not a slot}."));
            PlaceDemands.ResetForTests();

            // Tine's shortage is standing, not finite: she asks without a count
            var manager = new OverworldZoneManager(factory, 64);
            var tine = manager.GetZone(WorldMap.ToZoneID(13, 7, 0));
            manager.SetActiveZone(tine); SettlementRuntime.ActiveZone = tine;
            TraderRestockSystem.RestockZone(tine, 1);
            var inn = tine.GetAllEntities().First(item => item?.GetPart<TraderPart>()?.StockTable == "InnkeeperStock");
            TestContext.WriteLine("Tine's innkeeper: " + Greeting(inn));
            Assert.That(Greeting(inn), Does.Contain("perch").And.Not.Contain("2147483647").And.Not.Contain("{0}"));
        }

        /// <summary>
        /// Which broken places could carry a demand of their own: what is out, what its
        /// patch takes, and which counters are standing in the zone to ask for it.
        /// Evidence for choosing the next regional material, not an assertion about one.
        /// </summary>
        [Test]
        public void Receipts_WhichBrokenPlacesCouldCarryADemand()
        {
            var manager = new OverworldZoneManager(factory, 64);
            foreach (var place in new[] { "Tine", "Gantry", "Wellmeet", "the Drowned Ledger", "Cinderhold" })
            {
                string id = null;
                for (int x = 0; x < 20 && id == null; x++)
                    for (int y = 0; y < 20 && id == null; y++)
                        if (PlaceSiteCatalog.PlaceAt(WorldMap.ToZoneID(x, y, 0)) == place) id = WorldMap.ToZoneID(x, y, 0);
                if (id == null) { TestContext.WriteLine(place + ": no zone"); continue; }
                var zone = manager.GetZone(id);
                manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
                TraderRestockSystem.RestockZone(zone, 1);
                var counters = zone.GetAllEntities().Where(e => e?.GetPart<TraderPart>() != null)
                    .Select(e => e.GetPart<TraderPart>().StockTable + " (" + e.GetDisplayName() + ")").Distinct().OrderBy(s => s);
                var site = zone.GetAllEntities().Select(e => e.GetPart<PlaceSiteObjectPart>()).FirstOrDefault(s => s != null);
                var state = site == null ? null : SettlementManager.Current.GetSite(id, site.SiteId);
                var demand = zone.GetAllEntities().Select(e => e.GetPart<PlaceDemandPart>()).FirstOrDefault(d => d != null);
                TestContext.WriteLine($"{place} ({id}) site={site?.SiteId ?? "-"} stage={state?.Stage.ToString() ?? "-"} "
                    + $"demand={(demand == null ? "none" : "yes")}");
                TestContext.WriteLine("    counters: " + string.Join(", ", counters));
            }
        }

        /// <summary>
        /// A courier booking and a finite need must not sit on the same counter. The
        /// pickup path prices a lot through <c>GetSellPrice</c>, which reads the premium,
        /// but it pays through its own deferred credit and never calls
        /// <see cref="PlaceDemandPart.Credit(Entity, string, int)"/> -- and it must not,
        /// because the courier can die on the road and the buyer is refunded. So a
        /// counter that both books couriers and carries a finite need would pay the
        /// premium for a lot that never counts against the allowance, every day,
        /// for ever.
        ///
        /// Nothing ships in that shape today: the two pickup buyers take lake perch at
        /// Morrowfast and fire-moss at Cinderhold, and neither place states a need. This
        /// pins that, so whoever first gives a quartermaster a courier has to decide
        /// where the units are counted -- at the handoff or at the delivery -- instead of
        /// finding out from a purse.
        /// </summary>
        [Test]
        public void ACounterNeverBothBooksACourierAndCarriesAFiniteNeed()
        {
            var manager = new OverworldZoneManager(factory, 64);
            int seen = 0;
            for (int x = 0; x < 20; x++)
                for (int y = 0; y < 20; y++)
                {
                    string id = WorldMap.ToZoneID(x, y, 0);
                    if (string.IsNullOrEmpty(PlaceSiteCatalog.PlaceAt(id))) continue;
                    var zone = manager.GetZone(id);
                    manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
                    TraderRestockSystem.RestockZone(zone, 1);
                    foreach (var person in zone.GetAllEntities())
                    {
                        var need = person?.GetPart<PlaceDemandPart>();
                        if (need == null) continue;
                        seen++;
                        // A standing shortage has no allowance to leak: its Remaining never falls.
                        if (need.Remaining != int.MaxValue)
                            Assert.IsFalse(person.HasPart<MerchantPickupPart>(),
                                $"{person.GetDisplayName()} at {need.Place} both books a courier and holds a finite need; "
                                + "the courier path does not count units against the allowance");
                    }
                }
            Assert.Greater(seen, 0, "the scan found no needs at all, so it proved nothing");
            TestContext.WriteLine($"counters carrying a need, across the authored places: {seen}");
        }

        private Camp Arrive()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(WorldMap.ToZoneID(LedgerX, LedgerY, 0));
            manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
            TraderRestockSystem.RestockZone(zone, 1);
            SettlementManager.Current.SetCurrentTurnProvider(() => turn);
            var people = zone.GetAllEntities().Where(item => item?.GetPart<TraderPart>() != null).ToList();
            var camp = new Camp
            {
                Zone = zone, Player = factory.CreateEntity("Player"),
                Dremma = people.First(item => item.GetPart<TraderPart>().StockTable == "QuartermasterStock"),
                Innkeeper = people.First(item => item.GetPart<TraderPart>().StockTable == "InnkeeperStock"),
            };
            camp.Demand = camp.Dremma.GetPart<PlaceDemandPart>();
            Assert.IsNotNull(camp.Demand, "the quartermaster carries the camp's need");
            camp.Player.GetPart<InventoryPart>().MaxWeight = 4000;
            bool placed = false;
            for (int x = 1; x < Zone.Width - 1 && !placed; x++)
                for (int y = 1; y < Zone.Height - 1 && !placed; y++)
                    if (zone.GetCell(x, y) is { } cell && !cell.IsWall() && !cell.IsInterior
                        && !cell.Occupants.Any(item => item.GetPart<PhysicsPart>() is { Solid: true }))
                        placed = zone.AddEntity(camp.Player, x, y);
            Assert.IsTrue(placed);
            Assert.Less((int)camp.Line.Stage, (int)RepairStage.TemporarilyPurified, "as generated, the line is out");
            Assert.AreEqual(0, camp.Shelf, "precondition: she stocks no timber of her own, so the shelf count is the traveller's");
            return camp;
        }

        /// <summary>Controlled: the timber is created in the pack; gathering it is TimberArtisanExpeditionTests' business.</summary>
        private Entity Timber(Camp camp, int units)
        {
            var timber = factory.CreateEntity("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = units;
            Assert.IsTrue(camp.Player.GetPart<InventoryPart>().AddObject(timber));
            return camp.Player.GetPart<InventoryPart>().Objects.First(item => item.BlueprintName == "SalvagedTimber");
        }

        /// <summary>
        /// Both ways of selling say the same thing. In play the whole stack said
        /// "You sell salvaged timber (x8) for 20 drams" while the quantity picker said
        /// "You sell 2 salvaged timber for 6 drams".
        /// </summary>
        [Test]
        public void BothWaysOfSellingReadTheSame()
        {
            var camp = Arrive();
            MessageLog.Clear();
            Sell(camp, Timber(camp, 8));
            string whole = MessageLog.GetRecent(3).FirstOrDefault(line => line.StartsWith("You sell"));
            TestContext.WriteLine("whole stack: " + whole);
            Assert.That(whole, Does.Contain("You sell 8 salvaged timber for ").And.Not.Contain("(x8)"));

            var one = Timber(camp, 1);
            MessageLog.Clear();
            Sell(camp, one);
            string single = MessageLog.GetRecent(3).FirstOrDefault(line => line.StartsWith("You sell"));
            TestContext.WriteLine("one length: " + single);
            Assert.That(single, Does.Contain("You sell salvaged timber for ").And.Not.Contain("1 salvaged"));
        }

        private int Sell(Camp camp, Entity timber)
        {
            int before = TradeSystem.GetDrams(camp.Player);
            Assert.IsTrue(TradeSystem.SellToTrader(camp.Player, camp.Dremma, timber, out string refusal), refusal);
            return TradeSystem.GetDrams(camp.Player) - before;
        }

        private int Worth(Camp camp, Entity timber, int units) => (int)(TradeSystem.GetItemValue(timber, units) * RegionalValue.Modifier(timber, camp.Dremma));
        private int Counter(Camp camp, Entity timber, int units) => TradeSystem.GetSellPrice(timber, TradeSystem.GetTradePerformance(camp.Player), camp.Innkeeper, units);

        // ════════════════════════════════════════════════════════════════════
        // the four questions a player must be able to answer in the game
        // ════════════════════════════════════════════════════════════════════

        /// <summary>1. How much timber does the camp need, and why? Read from her, before any sale.</summary>
        [Test]
        public void Receipts_SheSaysHowMuchAndWhy()
        {
            var camp = Arrive();
            string text = camp.Read();
            TestContext.WriteLine("empty-handed: " + text);
            Assert.That(text, Does.Contain("stakes keep bending in the peat")
                .And.Contain("Wants 6 more lengths of wood (6 in all) to stake the worst of the line")
                .And.Contain("any past that fetches the counter rate"));
            Assert.That(text, Does.Not.Contain("You carry"), "nothing is quoted for goods the viewer does not hold");
            Assert.AreEqual(Need, camp.Demand.Remaining);
        }

        /// <summary>2. What does she accept at the premium if I bring less, exactly enough, or more?</summary>
        [TestCase(4)] [TestCase(6)] [TestCase(9)]
        public void Receipts_SheQuotesTheStackInHandSplitAtTheNeed(int carried)
        {
            var camp = Arrive();
            var timber = Timber(camp, carried);
            int premium = Math.Min(carried, Need), rest = carried - premium;
            int quote = TradeSystem.GetSellPrice(timber, TradeSystem.GetTradePerformance(camp.Player), camp.Dremma, carried);
            int worth = Worth(camp, timber, premium), counterAll = Counter(camp, timber, carried);
            string text = camp.Read();
            TestContext.WriteLine($"carrying {carried}: {text}");
            TestContext.WriteLine($"  worth of {premium} = {worth}; counter rate for all {carried} = {counterAll}; quote = {quote}");
            if (rest == 0)
                Assert.That(text, Does.Contain($"You carry {carried}: {quote} drams for the lot, "
                    + (carried == Need ? "which is all it wants." : $"and it would still want {Need - carried}.")));
            else
                Assert.That(text, Does.Contain($"You carry {carried}: {premium} at the camp's price and {rest} at the counter rate, {quote} drams in all."));
            Assert.AreEqual(worth + (rest == 0 ? 0 : counterAll * rest / carried), quote, "full worth for the needed units, the counter rate for the rest");
            Assert.Greater(quote, counterAll, "bringing it here beats an ordinary counter");
            if (rest > 0) Assert.Less(quote, Worth(camp, timber, carried), "but the surplus is not paid at the premium");

            int paid = Sell(camp, timber);
            Assert.AreEqual(quote, paid, "the quote is the payment");
            Assert.AreEqual(premium, camp.Demand.Units, "the needed units are set aside");
            Assert.AreEqual(1, camp.Demand.Lots, "one sale, one lot");
            Assert.AreEqual(premium, camp.Demand.TotalUnits, "and its units, counted apart from the lot");
            Assert.AreEqual(rest, camp.Shelf, "only the surplus goes on her shelf; the needed lengths are for the line");
        }

        /// <summary>3. Where did my timber go, and what can I see afterwards?</summary>
        [Test]
        public void Receipts_SixLengthsBecomeStakesInTheLine()
        {
            var camp = Arrive();
            var siteObject = camp.Zone.GetAllEntities().FirstOrDefault(item => item.GetPart<PlaceSiteObjectPart>() is { SiteId: "SurveyLine" });
            Assert.IsNotNull(siteObject, "the survey line stands in the camp as a thing to look at");
            var look = new DescribeContext { Viewer = camp.Player, Zone = camp.Zone, Cell = camp.Zone.GetEntityCell(siteObject) };
            string before = siteObject.GetPart<PlaceSiteObjectPart>().DescribeState(look);
            TestContext.WriteLine("the line, before: " + before);

            int paid = Sell(camp, Timber(camp, Need));
            string after = siteObject.GetPart<PlaceSiteObjectPart>().DescribeState(look);
            TestContext.WriteLine($"sold {Need} for {paid}");
            TestContext.WriteLine("announced: " + string.Join(" | ", MessageLog.GetRecent(3)));
            TestContext.WriteLine("the line, after: " + after);
            TestContext.WriteLine("she says: " + camp.Read());

            Assert.AreEqual(RepairStage.TemporarilyPurified, camp.Line.Stage, "the camp patched its own line");
            Assert.AreEqual(RepairMethodId.PatchedRepair, camp.Line.ResolvedByMethod);
            Assert.AreEqual(Holds, camp.Line.RelapseAtTurn - turn, "for the two days the demand row gives travellers' stakes");
            Assert.AreNotEqual(before, after, "and the line itself reads differently");
            Assert.That(after, Does.Contain("Patched for now"));
            Assert.That(string.Join(" ", MessageLog.GetRecent(3)), Does.Contain("The camp has its six lengths"));
            Assert.AreEqual(0, camp.Shelf, "the six lengths are in the line, not for sale");
            Assert.IsTrue(camp.Demand.Staked); Assert.AreEqual(1, camp.Demand.Rounds);
            Assert.That(camp.Read(), Does.Contain("Six stakes cut from travellers' timber are holding the survey line for about 2 more days")
                .And.Contain("When they give, the Drowned Ledger will want 6 more lengths of wood")
                .And.Contain("Travellers have supplied this repair 1 time."));
            var fulfilled = DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "DemandFulfilled", Limit = 4 });
            Assert.AreEqual(1, fulfilled.Records.Count, "the diag stream says the work was done, once");
        }

        /// <summary>4. What creates a genuine need for another delivery? The patch failing, and nothing else.</summary>
        [Test]
        public void Receipts_TheNeedReturnsWhenTheStakesGiveAndNotBefore()
        {
            var camp = Arrive();
            Sell(camp, Timber(camp, Need));
            var more = Timber(camp, 3);
            int counter = Counter(camp, more, 3);
            Assert.AreEqual(0, camp.Demand.Remaining, "the need is met");
            Assert.AreEqual(counter, TradeSystem.GetSellPrice(more, TradeSystem.GetTradePerformance(camp.Player), camp.Dremma, 3),
                "so more timber fetches the counter rate");

            // None of these may reopen it.
            TradeSystem.SetDrams(camp.Dremma, 5000);
            TraderRestockSystem.RestockZone(camp.Zone, 99);
            for (int i = 0; i < 5; i++) camp.Read();
            var restored = PartRoundTripHelper.RoundTripEntity(camp.Dremma).GetPart<PlaceDemandPart>();
            Assert.AreEqual(Need, restored.Units); Assert.IsTrue(restored.Staked); Assert.AreEqual(1, restored.Rounds);
            turn = Holds - 1; SettlementManager.Current.AdvanceSettlement(camp.Zone.ZoneID, turn);
            Assert.AreEqual(0, camp.Demand.Remaining, "a fresh purse, a restock, a reopened reader, a reload and a day and more restore nothing");
            Assert.AreEqual(counter, TradeSystem.GetSellPrice(more, TradeSystem.GetTradePerformance(camp.Player), camp.Dremma, 3));
            Assert.AreEqual(Sell(camp, more), counter, "an ordinary sale is still available, at the ordinary price");
            Assert.AreEqual(1, camp.Demand.Lots, "and is not counted as a lot under the premium");
            Assert.AreEqual(3, camp.Shelf, "ordinary timber goes on the shelf");

            // Controlled: the clock is moved to the relapse turn.
            turn = Holds; SettlementManager.Current.AdvanceSettlement(camp.Zone.ZoneID, turn);
            TestContext.WriteLine("at the relapse: " + string.Join(" | ", MessageLog.GetRecent(2)));
            Assert.Less((int)camp.Line.Stage, (int)RepairStage.TemporarilyPurified, "the stakes have bent");
            Assert.AreEqual(Need, camp.Demand.Remaining, "and the camp wants six more");
            Assert.AreEqual(0, camp.Demand.Units); Assert.IsFalse(camp.Demand.Staked);
            TestContext.WriteLine("she says: " + camp.Read());
            Assert.That(camp.Read(), Does.Contain("Wants 6 more lengths of wood").And.Contain("supplied this repair 1 time."));
            int again = Sell(camp, Timber(camp, Need));
            Assert.AreEqual(2, camp.Demand.Rounds);
            Assert.AreEqual(RepairStage.TemporarilyPurified, camp.Line.Stage);
            Assert.AreEqual(2 * Holds, camp.Line.RelapseAtTurn);
            TestContext.WriteLine($"second delivery paid {again}; rounds {camp.Demand.Rounds}; lots {camp.Demand.Lots}; units ever {camp.Demand.TotalUnits}");
        }

        [TestCase(false, false, false)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(true, true, true)]
        public void HandPatchAfterPaidRelapseUsesCurrentRepairAndKeepsOnlyPaidHistory(
            bool readBuyerWhileBroken, bool continueBeforeReading, bool legacyCompletedBatch)
        {
            var camp = Arrive();
            Assert.Greater(Sell(camp, Timber(camp, Need)), 0);
            Assert.AreEqual((Need, 1, Need, true, 1),
                (camp.Demand.Units, camp.Demand.Rounds, camp.Demand.TotalUnits, camp.Demand.Staked, camp.Demand.Lots));

            turn = camp.Line.RelapseAtTurn.Value;
            Assert.True(SettlementManager.Current.AdvanceSettlement(camp.Zone.ZoneID, turn));
            Assert.AreEqual(RepairStage.Fouled, camp.Line.Stage);
            if (readBuyerWhileBroken) Assert.That(camp.Read(), Does.Contain("Wants 6 more lengths of wood"));

            var line = camp.Zone.GetAllEntities().Single(owner => owner.BlueprintName == "SurveyLine");
            var site = camp.Zone.GetEntityCell(line);
            var approach = new[] { (site.X - 1, site.Y), (site.X + 1, site.Y), (site.X, site.Y - 1), (site.X, site.Y + 1) }
                .Select(at => camp.Zone.GetCell(at.Item1, at.Item2)).First(cell => cell != null && !cell.BlocksMovement(camp.Player));
            Assert.True(camp.Zone.MoveEntity(camp.Player, approach.X, approach.Y));
            site.IsVisible = site.Explored = approach.IsVisible = approach.Explored = true;
            var pack = camp.Player.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(factory.CreateEntity("WillowHaftComponent")));
            Assert.True(pack.AddObject(factory.CreateEntity("WillowHaftComponent")));
            var patch = WorldInteractionSystem.GatherCellActions(line, site, camp.Player).Single(row =>
                !row.IsDisabled && row.Command == "PlaceSiteRepair|Patch");
            int purse = TradeSystem.GetDrams(camp.Player);
            Assert.True(InventorySystem.PerformAction(camp.Player, patch.Via ?? line, patch.Command, camp.Zone));
            Assert.False(pack.Objects.Any(item => item.BlueprintName == "WillowHaftComponent"));
            Assert.AreEqual(RepairStage.TemporarilyPurified, camp.Line.Stage);
            Assert.AreEqual(turn + WorldClock.DayLengthTicks * 14 / 24, camp.Line.RelapseAtTurn);
            Assert.AreEqual(purse, TradeSystem.GetDrams(camp.Player));

            if (legacyCompletedBatch)
            {
                // An older save could retain completed-batch fields through a hand patch.
                camp.Demand.Staked = true;
                camp.Demand.Units = Need;
            }
            if (continueBeforeReading) ContinueCamp(camp);
            string current = camp.Read();
            Assert.That(current, Does.Contain("The patch on the survey line is holding")
                .And.Contain("supplied this repair 1 time").And.Not.Contain("Six stakes cut from travellers' timber")
                .And.Not.Contain("6 of 6"));
            Assert.That(current, Does.Contain("less than a day").Or.Contain("14 hours"));
            Assert.AreEqual((1, Need, 1, 0, 0),
                (camp.Demand.Rounds, camp.Demand.TotalUnits, camp.Demand.Lots, camp.Demand.Remaining, camp.Shelf));
            var nextDelivery = Timber(camp, Need);
            Assert.AreEqual(Counter(camp, nextDelivery, Need),
                TradeSystem.GetSellPrice(nextDelivery, TradeSystem.GetTradePerformance(camp.Player), camp.Dremma, Need));

            turn = camp.Line.RelapseAtTurn.Value - 1;
            Assert.False(SettlementManager.Current.AdvanceSettlement(camp.Zone.ZoneID, turn));
            Assert.AreEqual(0, camp.Demand.Remaining);
            turn++;
            Assert.True(SettlementManager.Current.AdvanceSettlement(camp.Zone.ZoneID, turn));
            Assert.That(camp.Read(), Does.Contain("Wants 6 more lengths of wood").And.Contain("supplied this repair 1 time"));
            Assert.AreEqual(Need, camp.Demand.Remaining);
            Assert.AreEqual(0, camp.Demand.Units);
            Assert.Greater(Sell(camp, nextDelivery), 0);
            Assert.AreEqual((Need, 2, 2 * Need, true, 2),
                (camp.Demand.Units, camp.Demand.Rounds, camp.Demand.TotalUnits, camp.Demand.Staked, camp.Demand.Lots));
            Assert.AreEqual(0, camp.Shelf);
        }

        [Test]
        public void PaidPatchReaderRequiresBothOriginalRepairTermsAfterContinueAndRollback()
        {
            var camp = Arrive();
            Assert.That(camp.Read(), Does.Contain("Wants 6 more lengths of wood"));
            int Quote(Entity wood, int units) => TradeSystem.GetSellPrice(wood,
                TradeSystem.GetTradePerformance(camp.Player), camp.Dremma, units);
            var first = Timber(camp, 2);
            int firstQuote = Quote(first, 2);
            Assert.AreEqual(Worth(camp, first, 2), firstQuote);
            Assert.AreEqual(firstQuote, Sell(camp, first));
            Assert.That(camp.Read(), Does.Contain("Wants 4 more lengths of wood (2 of 6 set aside)"));
            var rest = Timber(camp, 4);
            int restQuote = Quote(rest, 4);
            Assert.AreEqual(restQuote, Sell(camp, rest));
            string funded = camp.Read();
            Assert.That(funded, Does.Contain("Six stakes cut from travellers' timber")
                .And.Contain("supplied this repair 1 time").And.Contain("Has taken 2 lots"));

            ContinueCamp(camp);
            Assert.AreEqual(funded, camp.Read(), "the live repair terms and buyer receipt survive binary Continue");
            var settlements = SettlementManager.Current;
            string zone = camp.Zone.ZoneID;
            var original = settlements.SnapshotSite(zone, "SurveyLine");

            void AssertUnfunded()
            {
                Assert.That(camp.Read(), Does.Contain("The patch on the survey line is holding")
                    .And.Not.Contain("Six stakes cut from travellers' timber").And.Not.Contain("6 of 6")
                    .And.Contain("supplied this repair 1 time").And.Contain("Has taken 2 lots"));
                Assert.AreEqual(0, camp.Demand.Remaining);
            }

            camp.Line.ResolvedAtTurn = original.ResolvedAtTurn + 1;
            AssertUnfunded();
            settlements.RestoreSite(zone, original);
            Assert.AreEqual(funded, camp.Read());

            camp.Line.RelapseAtTurn = original.RelapseAtTurn.Value - 1;
            AssertUnfunded();
            settlements.RestoreSite(zone, original);
            Assert.AreEqual(funded, camp.Read());

            var next = Timber(camp, Need);
            Assert.AreEqual(Counter(camp, next, Need), Quote(next, Need));
            Assert.AreEqual((1, Need, 2, 0),
                (camp.Demand.Rounds, camp.Demand.TotalUnits, camp.Demand.Lots, camp.Shelf));
            turn = original.RelapseAtTurn.Value;
            Assert.True(settlements.AdvanceSettlement(zone, turn));
            Assert.AreEqual(Need, camp.Demand.Remaining);
            Assert.AreEqual(Worth(camp, next, Need), Quote(next, Need));
        }

        void ContinueCamp(Camp camp)
        {
            var manager = WorldLocationContext.For(camp.Zone);
            using var stream = new MemoryStream();
            GameSessionState.Capture("timber-need", "native", manager, null, camp.Player).Save(new SaveWriter(stream));
            stream.Position = 0;
            var saved = GameSessionState.Load(new SaveReader(stream, factory));
            saved.ZoneManager.SetTurnProvider(() => turn);
            camp.Zone = saved.ZoneManager.ActiveZone;
            SettlementRuntime.ActiveZone = camp.Zone;
            camp.Player = saved.Player;
            camp.Dremma = camp.Zone.GetAllEntities().Single(owner => owner.ID == camp.Dremma.ID);
            camp.Innkeeper = camp.Zone.GetAllEntities().Single(owner => owner.ID == camp.Innkeeper.ID);
            camp.Demand = camp.Dremma.GetPart<PlaceDemandPart>();
        }

        // ════════════════════════════════════════════════════════════════════
        // every completed trade counts once; anything else counts nothing
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// A whole stack, part of a stack through the quantity picker's path, and a mixed
        /// barter each move the tally by one lot and by their own units. Before this, only
        /// the whole-stack counter sale wrote the tally: the other two were paid the
        /// premium and left no trace.
        /// </summary>
        [Test]
        public void Receipts_AWholeStackAPartStackAndAMixedBarterEachCountOnce()
        {
            var camp = Arrive();
            // whole stack of 1
            int paidWhole = Sell(camp, Timber(camp, 1));
            Assert.AreEqual((1, 1), (camp.Demand.Lots, camp.Demand.Units), "whole stack");

            // part of a stack: exactly what TradeUI.ConfirmTrade does for a count below the stack
            var stack = Timber(camp, 5);
            int purse = TradeSystem.GetDrams(camp.Player);
            var part = new BarterDeal(camp.Player, camp.Dremma);
            Assert.IsTrue(part.SetGive(stack, 2));
            int partQuote = part.GiveValue;
            MessageLog.Clear();
            Assert.IsTrue(Barter.TryDeal(part, out string why), why);
            // A part of a stack sold for drams reads as a sale. It said "You trade 2 salvaged timber (x4) for nothing. You receive 6 drams."
            Assert.That(string.Join(" | ", MessageLog.GetRecent(3)), Does.Contain("You sell 2 salvaged timber for 6 drams.").And.Not.Contain("for nothing"));
            Assert.AreEqual((2, 3), (camp.Demand.Lots, camp.Demand.Units), "part stack");
            Assert.AreEqual(partQuote, TradeSystem.GetDrams(camp.Player) - purse, "paid what the picker quoted");
            Assert.AreEqual(Worth(camp, stack, 2), partQuote, "at the premium");
            Assert.AreEqual(3, camp.Pack, "the rest of the stack stayed in the pack");

            // mixed barter: two timber and a tonic for something off her shelf
            var tonic = factory.CreateEntity("HealingTonic");
            Assert.IsTrue(camp.Player.GetPart<InventoryPart>().AddObject(tonic));
            var ware = camp.Dremma.GetPart<InventoryPart>().Objects.Where(item => item.BlueprintName != "SalvagedTimber")
                .OrderBy(item => TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(camp.Player), camp.Dremma)).First();
            var mixed = new BarterDeal(camp.Player, camp.Dremma);
            Assert.IsTrue(mixed.SetGive(camp.Player.GetPart<InventoryPart>().Objects.First(item => item.BlueprintName == "SalvagedTimber"), 2));
            Assert.IsTrue(mixed.SetGive(tonic, 1));
            Assert.IsTrue(mixed.SetTake(ware, 1));
            Assert.IsTrue(Barter.TryDeal(mixed, out why), why);
            Assert.AreEqual((3, 5), (camp.Demand.Lots, camp.Demand.Units), "mixed barter: one lot, two units, the tonic is not timber");
            Assert.AreEqual(5, camp.Demand.TotalUnits);
            Assert.AreEqual(1, camp.Demand.Remaining);
            Assert.AreEqual(0, camp.Shelf, "none of the needed lengths reached the shelf by any of the three routes");
            TestContext.WriteLine($"whole 1 paid {paidWhole}; part 2 paid {partQuote}; mixed 2 + tonic for {ware.GetDisplayName()};"
                + $" tally {camp.Demand.Lots} lots, {camp.Demand.Units} of {Need} units. She says: {camp.Read()}");
            Assert.That(camp.Read(), Does.Contain("Wants 1 more length of wood (5 of 6 set aside)").And.Contain("Has taken 3 lots from travellers."));

            var bartered = DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "Bartered", Limit = 8 });
            Assert.That(bartered.Records.Last().PayloadJson.Replace(" ", ""), Does.Contain("\"shortage\":true").And.Contain("\"premiumUnits\":2"));
        }

        /// <summary>Declining, reopening, quoting and failing move the tally by nothing.</summary>
        [Test]
        public void ATradeThatDoesNotCompleteCountsNothing()
        {
            var camp = Arrive();
            var stack = Timber(camp, 4);
            // composing a deal and abandoning it (declined), many times; reading quotes; reopening the reader
            for (int i = 0; i < 6; i++)
            {
                var deal = new BarterDeal(camp.Player, camp.Dremma);
                Assert.IsTrue(deal.SetGive(stack, 1 + i % 4));
                _ = deal.GiveValue; _ = camp.Read();
                _ = TradeSystem.GetSellPrice(stack, TradeSystem.GetTradePerformance(camp.Player), camp.Dremma, 4);
            }
            // a deal that fails: she is asked for more than the goods cover, and the player cannot pay the difference
            TradeSystem.SetDrams(camp.Player, 0);
            var dear = camp.Dremma.GetPart<InventoryPart>().Objects.Where(item => item.BlueprintName != "SalvagedTimber")
                .OrderByDescending(item => TradeSystem.GetBuyPrice(item, TradeSystem.GetTradePerformance(camp.Player), camp.Dremma)).First();
            var failing = new BarterDeal(camp.Player, camp.Dremma);
            Assert.IsTrue(failing.SetGive(stack, 1)); Assert.IsTrue(failing.SetTake(dear, 1));
            Assert.IsFalse(Barter.TryDeal(failing, out string reason), "the deal must fail for the test to mean anything");
            // a counter sale that fails: her purse cannot cover even the counter price
            TradeSystem.SetDrams(camp.Dremma, 0);
            Assert.IsFalse(TradeSystem.SellToTrader(camp.Player, camp.Dremma, stack, out string refusal));
            TestContext.WriteLine($"barter refused: {reason}; sale refused: {refusal}");

            Assert.AreEqual((0, 0, 0), (camp.Demand.Lots, camp.Demand.Units, camp.Demand.TotalUnits));
            Assert.AreEqual(Need, camp.Demand.Remaining);
            Assert.AreEqual(4, camp.Pack); Assert.AreEqual(0, camp.Shelf);
            Assert.Less((int)camp.Line.Stage, (int)RepairStage.TemporarilyPurified);
        }

        // ════════════════════════════════════════════════════════════════════
        // the allowance holds
        // ════════════════════════════════════════════════════════════════════

        /// <summary>A part-used allowance survives a save, a restock and a refilled purse, and is not refilled by any of them.</summary>
        [Test]
        public void ThePartUsedAllowanceSurvivesEverythingThatIsNotARelapse()
        {
            var camp = Arrive();
            Sell(camp, Timber(camp, 4));
            Assert.AreEqual(2, camp.Demand.Remaining);
            TradeSystem.SetDrams(camp.Dremma, 9000);
            TraderRestockSystem.RestockZone(camp.Zone, 50);
            Assert.AreEqual(2, camp.Demand.Remaining, "a fresh purse and a restock");
            var copy = PartRoundTripHelper.RoundTripEntity(camp.Dremma).GetPart<PlaceDemandPart>();
            Assert.AreEqual((1, 4, 4, false, 0), (copy.Lots, copy.Units, copy.TotalUnits, copy.Staked, copy.Rounds), "the save graph");
            var five = Timber(camp, 5);
            int quote = TradeSystem.GetSellPrice(five, TradeSystem.GetTradePerformance(camp.Player), camp.Dremma, 5);
            Assert.AreEqual(Worth(camp, five, 2) + Counter(camp, five, 5) * 3 / 5, quote, "two at the premium, three at the counter rate");
            Assert.AreEqual(quote, Sell(camp, five));
            Assert.AreEqual(3, camp.Shelf);
            Assert.AreEqual(RepairStage.TemporarilyPurified, camp.Line.Stage, "4 + 2 made the six");
        }

        /// <summary>
        /// Direct work keeps its own value. A patch the player makes by hand pauses the
        /// camp's buying without spending what it has set aside; a lasting repair ends the
        /// need for good; and deliveries can never produce or overwrite a lasting repair.
        /// </summary>
        [Test]
        public void WorkDoneByHandOnTheLineIsNeverReplacedByADelivery()
        {
            var camp = Arrive();
            Sell(camp, Timber(camp, 2));
            // the player's own willow patch (the stage a hand patch sets)
            camp.Line.Stage = RepairStage.TemporarilyPurified; camp.Line.ResolvedByMethod = RepairMethodId.PatchedRepair;
            camp.Line.ResolvedAtTurn = 0; camp.Line.RelapseAtTurn = 700;
            Assert.AreEqual(0, camp.Demand.Remaining, "a line patched by hand needs no stakes today");
            TestContext.WriteLine("hand-patched: " + camp.Read());
            Assert.That(camp.Read(), Does.Contain("The patch on the survey line is holding").And.Contain("2 of 6 are already set aside"));
            Assert.IsFalse(camp.Demand.Staked);
            Assert.AreEqual(2, camp.Demand.Units, "what she set aside is still set aside");
            int counter = Counter(camp, Timber(camp, 4), 4);
            Assert.AreEqual(counter, Sell(camp, camp.Player.GetPart<InventoryPart>().Objects.First(item => item.BlueprintName == "SalvagedTimber")));
            Assert.AreEqual(1, camp.Demand.Lots);

            turn = 700; SettlementManager.Current.AdvanceSettlement(camp.Zone.ZoneID, turn);
            Assert.AreEqual(4, camp.Demand.Remaining, "when the hand patch gives, the camp wants the rest of its six");

            // a lasting repair by hand
            camp.Line.Stage = RepairStage.StableRepair; camp.Line.ResolvedByMethod = RepairMethodId.ManualRepair; camp.Line.RelapseAtTurn = null;
            Assert.AreEqual(0, camp.Demand.Remaining);
            Assert.IsFalse(SettlementManager.Current.PatchPlaceSiteFromSupply(camp.Zone.ZoneID, "SurveyLine", "x"), "supply never touches a lasting repair");
            Sell(camp, Timber(camp, 6));
            Assert.AreEqual(RepairStage.StableRepair, camp.Line.Stage);
            Assert.AreEqual(RepairMethodId.ManualRepair, camp.Line.ResolvedByMethod);
            Assert.AreEqual(0, camp.Demand.Rounds, "and a sale after it stakes nothing");
            Assert.That(camp.Read(), Does.Contain("Oak driven down to the firm holds the line now"));
        }

        /// <summary>The smallest sale cannot finish the work: five lengths leave the line out.</summary>
        [Test]
        public void FiveLengthsDoNotStakeTheLine()
        {
            var camp = Arrive();
            for (int i = 0; i < 5; i++) Sell(camp, Timber(camp, 1));
            Assert.Less((int)camp.Line.Stage, (int)RepairStage.TemporarilyPurified);
            Assert.AreEqual((5, 5, 0), (camp.Demand.Lots, camp.Demand.Units, camp.Demand.Rounds));
            Assert.IsEmpty(DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "DemandFulfilled", Limit = 4 }).Records);
            Sell(camp, Timber(camp, 1));
            Assert.AreEqual(RepairStage.TemporarilyPurified, camp.Line.Stage, "the sixth does");
        }

        /// <summary>The premium is still bounded by her purse, and a thin purse still sets the lengths aside.</summary>
        [Test]
        public void AThinPurseBoundsThePriceNotTheCount()
        {
            var camp = Arrive();
            var timber = Timber(camp, Need);
            int worth = Worth(camp, timber, Need), counter = Counter(camp, timber, Need);
            TradeSystem.SetDrams(camp.Dremma, counter + 1);
            int paid = Sell(camp, timber);
            TestContext.WriteLine($"worth {worth}, counter {counter}, purse {counter + 1}, paid {paid}");
            Assert.AreEqual(counter + 1, paid, "she pays what she has, never more");
            Assert.Less(paid, worth);
            Assert.AreEqual(Need, camp.Demand.TotalUnits);
            Assert.AreEqual(RepairStage.TemporarilyPurified, camp.Line.Stage);
        }

        /// <summary>
        /// The premium is a gate, and a gate that refuses says why. Selling the wanted
        /// goods to the right counter after the allowance is spent is the one case a
        /// player comes back confused about -- "my lengths paid four" -- and before this
        /// the only trace was the price itself. A sale of something the camp never wanted
        /// stays silent, so the record means what it says.
        /// </summary>
        [Test]
        public void Adversarial_ASaleThatMissesASpentAllowanceSaysSo()
        {
            var camp = Arrive();
            Sell(camp, Timber(camp, Need));
            Assert.AreEqual(0, camp.Demand.Remaining, "the allowance is spent");
            Diag.ResetAll();

            Sell(camp, Timber(camp, 2));
            var spent = DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "DemandAllowanceSpent", Limit = 10 }).Records;
            Assert.AreEqual(1, spent.Count, "the sale that missed the premium is on the record");
            TestContext.WriteLine("the record: " + spent[0].PayloadJson);
            Assert.That(spent[0].PayloadJson, Does.Contain("SalvagedTimber").And.Contain("SurveyLine"));
            Assert.AreEqual(0, DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "DemandSetAside", Limit = 10 }).Records.Count,
                "and nothing was set aside");

            // Counter-check: goods this counter never wanted say nothing either way.
            var cord = factory.CreateEntity("KnotflaxCord");
            Assert.IsTrue(camp.Player.GetPart<InventoryPart>().AddObject(cord));
            TradeSystem.SellToTrader(camp.Player, camp.Dremma, cord, out _);
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "DemandAllowanceSpent", Limit = 10 }).Records.Count,
                "an ordinary sale of goods with no need behind them is not a missed premium");
        }

        /// <summary>
        /// Tine is unchanged, on purpose: its inn has no stated need because its fish have
        /// no destination beyond the shelf, and repairing the weir must stay the way to
        /// end its shortage. A standing shortage has no allowance and sets nothing aside.
        /// </summary>
        [Test]
        public void TinesStandingShortageIsNotFinite()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(WorldMap.ToZoneID(13, 7, 0));
            manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
            TraderRestockSystem.RestockZone(zone, 1);
            var inn = zone.GetAllEntities().First(item => item?.GetPart<TraderPart>()?.StockTable == "InnkeeperStock");
            var demand = inn.GetPart<PlaceDemandPart>();
            var player = factory.CreateEntity("Player");
            Assert.IsTrue(zone.AddEntity(player, 1, 1) || zone.AddEntity(player, 2, 2) || zone.AddEntity(player, 3, 3));
            Assert.AreEqual(int.MaxValue, demand.Remaining);
            int shelfBefore = inn.GetPart<InventoryPart>().Objects.Where(i => i.BlueprintName == "LakePerch").Sum(i => i.GetPart<StackerPart>()?.StackCount ?? 1);
            for (int sale = 0; sale < 3; sale++)
            {
                var perch = factory.CreateEntity("LakePerch"); perch.GetPart<StackerPart>().StackCount = 4;
                Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(perch));
                int worth = (int)(TradeSystem.GetItemValue(perch, 4) * RegionalValue.Modifier(perch, inn));
                int before = TradeSystem.GetDrams(player), hers = TradeSystem.GetDrams(inn);
                Assert.IsTrue(TradeSystem.SellToTrader(player, inn, perch, out string refusal), refusal);
                TestContext.WriteLine($"sale {sale + 1}: 4 lake perch to {inn.GetDisplayName()} at Tine, weir gapped, her purse {hers}: worth {worth}, paid {TradeSystem.GetDrams(player) - before}");
            }
            Assert.AreEqual((3, 12, 0), (demand.Lots, demand.TotalUnits, demand.Units));
            Assert.AreEqual(shelfBefore + 12, inn.GetPart<InventoryPart>().Objects.Where(i => i.BlueprintName == "LakePerch").Sum(i => i.GetPart<StackerPart>()?.StackCount ?? 1),
                "the inn's fish stay on its shelf");
            Assert.AreEqual(int.MaxValue, demand.Remaining);
        }
    }
}
