using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The dedicated adversarial sweep CLAUDE.md requires for a new system that touches
    /// state atomicity, a data parser, cross-actor trade, anti-exploit gates, save/load
    /// reach and zone transition. Every probe here is a bug class the per-feature tests
    /// cannot see, grouped by that class. Nothing in this file asserts the premium works;
    /// PlaceDemandTests does that.
    ///
    /// Honesty bound: a clean sweep does not prove the system correct. It proves the bug
    /// classes below are covered, and leaves a regression target for each.
    /// </summary>
    public sealed class PlaceDemandAdversarialTests : FiftyWorldFixture
    {
        [SetUp]
        public void SetUpDemands()
        {
            MessageLog.Clear();
            Diag.ResetAll();
            PlaceDemands.ResetForTests();
        }

        [TearDown]
        public void TearDownDemands() => PlaceDemands.ResetForTests();

        // ── fixtures ────────────────────────────────────────────────────────

        private const string TineZone = "Overworld.13.7.0";

        private Zone home;

        private Entity Counter(string zoneId = TineZone, string table = "InnkeeperStock", int purse = 250)
        {
            home = new Zone(zoneId);
            var inn = Factory.CreateEntity("Innkeeper");
            inn.GetPart<TraderPart>().StockTable = table;
            Assert.IsTrue(home.AddEntity(inn, 20, 12));
            TradeSystem.SetDrams(inn, purse);
            PlaceDemands.Ensure(inn, home);
            return inn;
        }

        private Entity Perch(int units)
        {
            var perch = Factory.CreateEntity("LakePerch");
            perch.GetPart<StackerPart>().StackCount = units;
            return perch;
        }

        private SettlementState Settlement(string zoneId = TineZone, string place = "Tine")
        {
            // The public constructor activates itself, which is how the other consignment
            // benches get a live registry without a loaded map.
            var manager = SettlementManager.Current ?? new SettlementManager();
            return manager.GetOrCreateSettlement(zoneId, new PointOfInterest(POIType.Village, place, "Villagers", 2));
        }

        // ── null and boundary inputs ────────────────────────────────────────

        [Test]
        public void Adversarial_EveryPublicEntryTakesNullsWithoutThrowing()
        {
            Settlement();
            var inn = Counter();
            var demand = inn.GetPart<PlaceDemandPart>();
            Assert.IsNotNull(demand, "the fixture must have installed a demand to probe");

            Assert.AreEqual(5, demand.Offer(null, 1, 5), "no cargo is the ordinary price");
            Assert.AreEqual(5, demand.Offer(Perch(1), 0, 5), "no units is the ordinary price");
            Assert.AreEqual(5, demand.Offer(Perch(1), -3, 5), "and so is a negative lot");
            Assert.AreEqual(5, PlaceDemandPart.OfferFrom(null, Perch(1), 1, 5));
            Assert.AreEqual(5, PlaceDemandPart.OfferFrom(inn, null, 1, 5));
            Assert.AreEqual(5, PlaceDemandPart.OfferFrom(inn, Perch(1), 0, 5));
            Assert.DoesNotThrow(() => demand.DescribeState(new DescribeContext()));
            Assert.DoesNotThrow(() => PlaceDemands.Ensure(null, null));
            Assert.DoesNotThrow(() => PlaceDemands.Ensure(inn, null));
            Assert.IsNull(PlaceDemands.For(null, "InnkeeperStock"));
            Assert.IsNull(PlaceDemands.For(TineZone, null));
            Assert.IsNull(PlaceDemands.For("", ""));
            Assert.IsFalse(PlaceDemands.Unmet(null, TineZone));
        }

        [Test]
        public void Adversarial_AnOrdinaryPriceOfZeroOrBelowIsNeverTurnedIntoAPremiumForTheWrongGoods()
        {
            Settlement();
            var demand = Counter().GetPart<PlaceDemandPart>();
            var cord = Factory.CreateEntity("KnotflaxCord");
            Assert.AreEqual(0, demand.Offer(cord, 3, 0), "goods it does not want keep their price, zero included");
            Assert.AreEqual(-1, demand.Offer(cord, 3, -1), "and a nonsense price is handed straight back");
        }

        // ── the parser, and a catalogue that fails closed ───────────────────

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("[]")]
        [TestCase("{\"Demands\":null}")]
        [TestCase("{\"Demands\":[]}")]
        [TestCase("{\"Demands\":[null]}")]
        [TestCase("{\"Demands\":[{\"Place\":\"Tine\",\"SiteId\":\"Weir\",\"StockTable\":\"InnkeeperStock\",\"Wants\":\"\",\"WantsName\":\"x\",\"Reason\":\"r\",\"Supplied\":\"s\"}]}")]
        [TestCase("{\"Demands\":[{\"Place\":\"Nowhere\",\"SiteId\":\"Weir\",\"StockTable\":\"InnkeeperStock\",\"Wants\":\"LakePerch\",\"WantsName\":\"x\",\"Reason\":\"r\",\"Supplied\":\"s\"}]}")]
        public void Adversarial_AMalformedOrUnplaceableCatalogueGivesNobodyAPremium(string json)
        {
            Assert.DoesNotThrow(() => PlaceDemands.InitializeFromJson(json));
            Settlement();
            var inn = Counter();
            var demand = inn.GetPart<PlaceDemandPart>();
            if (demand != null) Assert.AreEqual(7, demand.Offer(Perch(4), 4, 7), "an unusable row must move no price");
        }

        // ── anti-exploit gates ──────────────────────────────────────────────

        [Test]
        public void Adversarial_ADemandCannotBeMovedToAnotherCounterByHand()
        {
            Settlement();
            var inn = Counter();
            var stolen = inn.GetPart<PlaceDemandPart>();
            var villager = Factory.CreateEntity("Innkeeper");
            villager.GetPart<TraderPart>().StockTable = "VillagerStock";
            Assert.IsTrue(home.AddEntity(villager, 21, 12));
            TradeSystem.SetDrams(villager, 100);

            Assert.AreEqual(7, PlaceDemandPart.OfferFrom(villager, Perch(4), 4, 7),
                "a counter without the part gets nothing");
            villager.AddPart(stolen);
            Assert.AreEqual(7, PlaceDemandPart.OfferFrom(villager, Perch(4), 4, 7),
                "and a part re-parented by hand still pays nothing extra: the premium is "
                + "resolved from the authored row for this counter's own stock table, which "
                + "a villager's table does not match");
        }

        [Test]
        public void Adversarial_APartWhoseFieldsWereEditedAwayFromTheAuthoredRowPaysNothingExtra()
        {
            Settlement().GetSite("Weir").Stage = RepairStage.Fouled;
            var inn = Counter();
            var demand = inn.GetPart<PlaceDemandPart>();
            int honest = demand.Offer(Perch(4), 4, 7);
            Assert.Greater(honest, 7, "the fixture must start from a real premium");

            demand.Wants = "GoldCoin";
            Assert.AreEqual(7, demand.Offer(Perch(4), 4, 7), "a tampered want is not the authored one");
            demand.Wants = "LakePerch";
            demand.SiteId = "GuestPole";
            Assert.AreEqual(7, demand.Offer(Perch(4), 4, 7), "nor a tampered site");
            demand.SiteId = "Weir";
            Assert.AreEqual(honest, demand.Offer(Perch(4), 4, 7), "and restoring them restores the authored premium");
        }

        [Test]
        public void Adversarial_TheCounterCannotBeDrainedBelowItsPurseByRepeatedLots()
        {
            Settlement().GetSite("Weir").Stage = RepairStage.Fouled;
            var inn = Counter(purse: 9);
            var demand = inn.GetPart<PlaceDemandPart>();
            for (int attempt = 0; attempt < 5; attempt++)
                Assert.LessOrEqual(demand.Offer(Perch(10), 10, 3), TradeSystem.GetDrams(inn),
                    "no offer may exceed what the counter holds");
        }

        // ── stale quotes and mid-flight repair ──────────────────────────────

        [Test]
        public void Adversarial_AQuoteTakenWhileShortIsNotHonouredAfterTheSiteIsMended()
        {
            var site = Settlement().GetSite("Weir");
            site.Stage = RepairStage.Fouled;
            var inn = Counter();
            var demand = inn.GetPart<PlaceDemandPart>();
            int shortQuote = demand.Offer(Perch(4), 4, 7);
            Assert.AreEqual(20, shortQuote);

            site.Stage = RepairStage.StableRepair;
            Assert.AreEqual(7, demand.Offer(Perch(4), 4, 7), "a stale quote cannot be cashed after the mend");
            site.Stage = RepairStage.ImprovedWithCaretaker;
            Assert.AreEqual(7, demand.Offer(Perch(4), 4, 7), "nor after a better one");
            // Changed deliberately on 2026-12-12, when Tine's quartermaster began buying
            // timber to stake the weir: a patched weir is catching, so the inn is not short
            // of fish while it holds. Before that date a patch left the premium standing,
            // which would have made staking the weir pay the supplier and change nothing
            // else in the town. When the stakes give, the relapse brings the premium back.
            site.Stage = RepairStage.TemporarilyPurified;
            Assert.AreEqual(7, demand.Offer(Perch(4), 4, 7), "a patched weir catches, so the inn pays the counter rate while it holds");
            site.Stage = RepairStage.Fouled;
            Assert.AreEqual(20, demand.Offer(Perch(4), 4, 7), "and is short again the moment it gaps");
        }

        [Test]
        public void Adversarial_ACounterInAPlacelessZoneIsNeverGivenADemandAtAll()
        {
            Settlement();
            var inn = Counter("Overworld.40.40.0");
            Assert.IsNull(inn.GetPart<PlaceDemandPart>(),
                "a zone the catalogue knows no settlement for has no standing need to install");
            Assert.AreEqual(7, PlaceDemandPart.OfferFrom(inn, Perch(4), 4, 7));
        }

        [Test]
        public void Adversarial_WithNoSiteRecordForThatSettlementNobodyPaysAPremium()
        {
            Settlement();
            var inn = Counter();
            var demand = inn.GetPart<PlaceDemandPart>();
            Assert.IsNotNull(demand);
            demand.SiteId = "NeverBuilt";
            Assert.IsFalse(demand.IsShort(), "an unknown installation is not a known shortage");
            Assert.AreEqual(7, demand.Offer(Perch(4), 4, 7));
            Assert.DoesNotThrow(() => demand.DescribeState(new DescribeContext { Zone = home }));
        }



        // ── zone transition and duplicate installation ──────────────────────

        [Test]
        public void Adversarial_EnsureIsIdempotentAndLeavesExactlyOnePart()
        {
            Settlement();
            var zone = new Zone(TineZone);
            var inn = Factory.CreateEntity("Innkeeper");
            inn.GetPart<TraderPart>().StockTable = "InnkeeperStock";
            Assert.IsTrue(zone.AddEntity(inn, 20, 12));
            for (int pass = 0; pass < 4; pass++) PlaceDemands.Ensure(inn, zone);
            Assert.AreEqual(1, inn.Parts.Count(p => p is PlaceDemandPart), "a zone entered four times installs one demand");
        }

        [Test]
        public void Adversarial_ADemandDoesNotTravelWithACounterToAnotherPlace()
        {
            Settlement().GetSite("Weir").Stage = RepairStage.Fouled;
            var inn = Counter();
            var demand = inn.GetPart<PlaceDemandPart>();
            Assert.AreEqual(20, demand.Offer(Perch(4), 4, 7), "short at home");

            var elsewhere = new Zone("Overworld.10.10.0");
            home.RemoveEntity(inn);
            Assert.IsTrue(elsewhere.AddEntity(inn, 20, 12));
            Assert.IsFalse(demand.IsShort(), "the demand is its settlement's, not the trader's");
            Assert.AreEqual(7, demand.Offer(Perch(4), 4, 7));
            Assert.IsNull(demand.DescribeState(new DescribeContext { Zone = elsewhere }),
                "and it says nothing about a weir somewhere else");
        }

        [Test]
        public void Adversarial_AStaleLotsCountSurvivesButNeverBecomesMoney()
        {
            Settlement().GetSite("Weir").Stage = RepairStage.Fouled;
            var inn = Counter();
            var demand = inn.GetPart<PlaceDemandPart>();
            demand.Lots = 9999;
            Assert.AreEqual(20, demand.Offer(Perch(4), 4, 7), "the tally is a memory, not a multiplier");
            var restored = PartRoundTripHelper.RoundTripEntity(inn).GetPart<PlaceDemandPart>();
            Assert.AreEqual(9999, restored.Lots, "and it survives a reload as what the counter owes the traveller");
        }

        // ── the reader ──────────────────────────────────────────────────────

        [Test]
        public void Adversarial_TheReaderSaysNothingFromTheWrongZoneOrWithNoZoneAtAll()
        {
            Settlement().GetSite("Weir").Stage = RepairStage.Fouled;
            var inn = Counter();
            var demand = inn.GetPart<PlaceDemandPart>();
            Assert.IsNotNull(demand.DescribeState(new DescribeContext { Zone = home }), "at home it speaks");
            Assert.IsNull(demand.DescribeState(new DescribeContext()), "with no zone it says nothing");
            Assert.IsNull(demand.DescribeState(new DescribeContext { Zone = new Zone("Overworld.10.10.0") }),
                "and nothing about another zone's counter");
        }
    }
}
