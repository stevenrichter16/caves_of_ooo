using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// §9's lasting benefit for helping a community, at the one place where tonight's work
    /// made helping it cost money. Tine's inn pays a premium for travellers' fish because
    /// its weir is gapped; mending the weir ends that premium, so without something on the
    /// other side the repair is a pure loss. Mended, the inn has its own perch again and a
    /// roast one joins each new consignment — a benefit in kind, not a refund.
    /// </summary>
    public sealed class TineWeirBenefitTests : FiftyWorldFixture
    {
        const string Town = "Overworld.13.7.0";
        EntityFactory oldTrader, oldRestock;

        [SetUp] public void SetupInn()
        {
            oldTrader = TraderPart.Factory; oldRestock = TraderRestockSystem.Factory;
            TraderPart.Factory = null; TraderRestockSystem.Factory = Factory; Zone.ZoneID = Town;
            Pack.MaxWeight = 1000; TradeSystem.SetDrams(Actor, 1000);
        }

        [TearDown] public void RestoreInn()
        { TraderPart.Factory = oldTrader; TraderRestockSystem.Factory = oldRestock; }

        SettlementState Local(string zone = Town)
        {
            var manager = SettlementManager.Current ?? new SettlementManager();
            return manager.GetOrCreateSettlement(zone, new PointOfInterest(POIType.Village, "Tine", "Villagers", 2));
        }

        Entity Inn()
        {
            var inn = Place("Innkeeper");
            inn.ID = "tine-weir-inn";
            inn.GetPart<InventoryPart>().MaxWeight = 1000;
            TradeSystem.SetDrams(inn, 1000);
            return inn;
        }

        MerchantStockPart Start(Entity inn, int tick = 10)
        {
            Assert.IsTrue(MerchantStockService.Reconcile(inn, Zone, tick), "the inn must take a consignment at all");
            return inn.GetPart<MerchantStockPart>();
        }

        static int Perch(MerchantStockPart state) => state.Specials.Count(i => i.BlueprintName == "RoastedLakePerch");

        [Test]
        public void Receipts_MendingTheWeirPutsTheInnsOwnPerchOnTheShelfForGood()
        {
            var inn = Inn();
            var state = Start(inn);
            TestContext.WriteLine($"weir out: {MerchantStockService.ProjectBenefit(inn)}");
            Assert.AreEqual(0, Perch(state), "a gapped weir gives the inn no fish of its own");
            Assert.IsFalse(state.BonusApplied);

            var site = Local().GetSite("Weir");
            Assert.IsNotNull(site, "Tine's weir must have a settlement record");
            site.Stage = RepairStage.StableRepair;
            MerchantStockService.Reconcile(inn, Zone, 11);
            TestContext.WriteLine($"just mended: {MerchantStockService.ProjectBenefit(inn)}");
            Assert.IsFalse(state.BonusApplied, "the lot already on the shelf is not retrofitted");

            Assert.IsTrue(MerchantStockService.Reconcile(inn, Zone, 10 + WorldClock.DayLengthTicks), "the next lot is due");
            TestContext.WriteLine($"next consignment: {MerchantStockService.ProjectBenefit(inn)}");
            TestContext.WriteLine($"the inn's consignment now holds: "
                + string.Join(", ", state.Specials.Select(i => i.GetDisplayName())));
            Assert.IsTrue(state.BonusApplied);
            Assert.AreEqual(1, Perch(state), "and exactly one, every new lot");
        }

        [TestCase(RepairStage.TemporarilyPurified)]
        [TestCase(RepairStage.Fouled)]
        public void AWeirWithNoLiveRepairSuppliesNoPerch(RepairStage stage)
        {
            Local().GetSite("Weir").Stage = stage;
            var inn = Inn();
            var state = Start(inn);
            Assert.IsFalse(state.BonusApplied, "a temporary patch needs a recorded expiry");
            Assert.AreEqual(0, Perch(state));
            StringAssert.Contains("weir", MerchantStockService.ProjectBenefit(inn));
        }

        [TestCase(9 + WorldClock.DayLengthTicks, 0)]
        [TestCase(10 + WorldClock.DayLengthTicks, 0)]
        [TestCase(11 + WorldClock.DayLengthTicks, 1)]
        public void InnUsesTheTemporaryCatchOnlyWhenTheWeirStillHoldsAtDelivery(int expiry, int meals)
        {
            var inn = Inn();
            var site = Local().GetSite("Weir");
            var state = Start(inn);
            site.Stage = RepairStage.TemporarilyPurified;
            site.RelapseAtTurn = expiry;
            Assert.True(MerchantStockService.Reconcile(inn, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.AreEqual(meals, Perch(state));
            if (meals == 1)
            {
                site.Stage = RepairStage.Fouled;
                StringAssert.Contains("last lot", MerchantStockService.ProjectBenefit(inn));
                StringAssert.Contains("gapped", MerchantStockService.ProjectBenefit(inn));
                Assert.AreEqual(1, Perch(state), "the gap does not remove the fish already cooked");
            }
            Assert.True(MerchantStockService.Reconcile(inn, Zone, 10 + 2 * WorldClock.DayLengthTicks));
            Assert.AreEqual(0, Perch(state));
        }

        [Test]
        public void AnInnSomewhereElseGetsNothingFromTinesWeir()
        {
            Local();
            Local().GetSite("Weir").Stage = RepairStage.StableRepair;
            Zone.ZoneID = "Overworld.10.10.0";          // Sill, which has an inn and no weir
            var elsewhere = Inn();
            elsewhere.ID = "sill-inn";
            Assert.AreEqual("", MerchantStockService.ProjectBenefit(elsewhere),
                "an inn outside Tine has no project at all");
            Assert.IsFalse(MerchantStockService.Reconcile(elsewhere, Zone, 10),
                "and takes no scheduled consignment, exactly as before tonight");
        }

        [Test]
        public void TheMendedInnStillOnlyEverCarriesOneExtraPerch()
        {
            Local().GetSite("Weir").Stage = RepairStage.StableRepair;
            var inn = Inn();
            var state = Start(inn);
            Assert.AreEqual(1, Perch(state));
            for (int lot = 1; lot <= 3; lot++)
                MerchantStockService.Reconcile(inn, Zone, 10 + lot * WorldClock.DayLengthTicks);
            Assert.AreEqual(1, Perch(state), "a lasting benefit is one perch a lot, not a growing pile");
            Assert.LessOrEqual(state.Specials.Count, 3);
        }
    }
}
