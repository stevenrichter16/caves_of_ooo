using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Prices follow the shelf, the shelf recovers, and neither can be milked at one counter.</summary>
    public sealed class ShelfPriceTests : UsefulTraderRestockFixture
    {
        const int Day = WorldClock.DayLengthTicks;
        Zone zone; Entity merchant, player;
        void Open()
        {
            zone = new Zone("shelf"); merchant = Merchant(zone); TradeSystem.SetDrams(merchant, 100000);
            player = new Entity { ID = "shelf-player", BlueprintName = "Player" }; player.AddPart(new InventoryPart { MaxWeight = -1 }); TradeSystem.SetDrams(player, 100000);
        }
        int Buy(string bp, int count, double perf = 0.5) => TradeSystem.GetBuyPrice(merchant.GetPart<InventoryPart>().Objects.First(i => i.BlueprintName == bp), perf, merchant, count);
        int Sell(string bp, int count, double perf = 0.5)
        { var lot = Factory.CreateEntity(bp); lot.GetPart<StackerPart>().StackCount = count; return TradeSystem.GetSellPrice(lot, perf, merchant, count); }
        static int Worth(EntityFactory factory, string bp) => factory.CreateEntity(bp).GetPart<CommercePart>().Value;

        [TestCase(1)] [TestCase(3)] [TestCase(8)]
        public void AnOrdinaryShelfKeepsTheOrdinaryPrice(int held)
        {
            Open(); Add(merchant, "DriedMeat", held); int worth = Worth(Factory, "DriedMeat");
            Assert.AreEqual(worth * held * 2, Buy("DriedMeat", held));
            Assert.Null(ShelfPrice.Describe(merchant, merchant.GetPart<InventoryPart>().Objects[0], 1, true));
        }

        [Test] public void AFloodedShelfPaysLessAndSellsCheaper()
        {
            Open(); int before = Sell("RecoveredIronBlank", 1);
            Add(merchant, "RecoveredIronBlank", 20);
            Assert.Less(Sell("RecoveredIronBlank", 1), before);
            Assert.Less(Buy("RecoveredIronBlank", 1), Worth(Factory, "RecoveredIronBlank") * 2);
            StringAssert.Contains("plenty", ShelfPrice.Describe(merchant, merchant.GetPart<InventoryPart>().Objects[0], 1, true));
            // It never falls through the floor, however much is dumped.
            Add(merchant, "RecoveredIronBlank", 20); Add(merchant, "RecoveredIronBlank", 20);
            Assert.AreEqual((int)System.Math.Ceiling(Worth(Factory, "RecoveredIronBlank") * 2 * ShelfPrice.Cheapest), Buy("RecoveredIronBlank", 1));
            // Other goods, and gear, are untouched.
            Assert.AreEqual(1.0, ShelfPrice.Modifier(merchant, Factory.CreateEntity("SalvagedTimber"), 1, false));
            for (int n = 0; n < 12; n++) Add(merchant, "Dagger");
            Assert.AreEqual(1.0, ShelfPrice.Modifier(merchant, Factory.CreateEntity("Dagger"), 1, false));
        }

        [Test] public void TheLastOfAStapleCostsMoreButNeverSellsAboveItsWorth()
        {
            Assert.AreEqual(1.2, ShelfPrice.At(1, 4, 8), 1e-9); Assert.AreEqual(1.1, ShelfPrice.At(2, 4, 8), 1e-9);
            Assert.AreEqual(1.0, ShelfPrice.At(3, 4, 8)); Assert.AreEqual(1.0, ShelfPrice.At(8, 4, 8));
            Assert.AreEqual(1.0, ShelfPrice.At(1, 0, 8), "A shop with no usual stock of it charges no scarcity price.");
            Assert.AreEqual(1.0, ShelfPrice.At(0, 4, 8), "Nothing on the shelf is no quote.");
        }

        [TestCase(0.35)] [TestCase(0.95)]
        public void NoRoundTripAtOneCounterPays(double perf)
        {
            Open(); Add(merchant, "RecoveredIronBlank", 30);
            for (int count = 1; count <= 30; count++)
            {
                int paid = Buy("RecoveredIronBlank", count, perf);
                merchant.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "RecoveredIronBlank").GetPart<StackerPart>().StackCount = 30 - count;
                Assert.LessOrEqual(Sell("RecoveredIronBlank", count, perf), paid, "bought and sold back " + count);
                merchant.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == "RecoveredIronBlank").GetPart<StackerPart>().StackCount = 30;
            }
        }

        [TestCase("Bone", 1)] [TestCase("CoarseGrit", 2)] [TestCase("SalvagedTimber", 3)]
        public void CheapGoodsCannotBeMilkedFromAGlut(string good, int value)
        {
            Open(); Add(merchant, good, 20); Add(merchant, good, 20); Assert.AreEqual(value, Worth(Factory, good));
            var shelf = merchant.GetPart<InventoryPart>().Objects.First(i => i.BlueprintName == good);
            foreach (int lot in new[] { 1, 3, 10, 20 })
                Assert.GreaterOrEqual(TradeSystem.GetBuyPrice(shelf, 0.95, merchant, lot), Sell(good, lot, 0.95), lot + " " + good);
            // However it is split, a lot of cheap goods pays the same as it always did: at least a dram a unit.
            Assert.AreEqual(Math.Max(10, Sell(good, 10, 0.5)), Sell(good, 10, 0.5));
        }

        [Test] public void SplittingADealAcrossStacksDoesNotChangeItsPrice()
        {
            Open();
            var first = Factory.CreateEntity("RecoveredIronBlank"); first.GetPart<StackerPart>().StackCount = 12;
            var second = Factory.CreateEntity("RecoveredIronBlank"); second.GetPart<StackerPart>().StackCount = 12;
            int together = Sell("RecoveredIronBlank", 24);
            long split = BarterDeal.GivesValue(new[] { new BarterDeal.Line(first, 12), new BarterDeal.Line(second, 12) }, 0.5, merchant);
            Assert.That(split, Is.InRange(together - 1, together + 1));
            Assert.Less(split, 2 * Sell("RecoveredIronBlank", 12), "The second stack meets the first one's glut.");
        }

        [Test] public void TownsfolkBuyTheSurplusDownToPlentyAndNoFurther()
        {
            Open(); Add(merchant, "RecoveredIronBlank", 20); Add(merchant, "RecoveredIronBlank", 20); Add(merchant, "DriedMeat", 5);
            int drams = TradeSystem.GetDrams(merchant);
            TraderRestockSystem.RestockZone(zone, 1000); Assert.AreEqual(40, Units(merchant, "RecoveredIronBlank"), "the first visit only starts the clock");
            TraderRestockSystem.RestockZone(zone, 1000 + Day / 2); Assert.AreEqual(34, Units(merchant, "RecoveredIronBlank"));
            TraderRestockSystem.RestockZone(zone, 1000 + Day / 2); Assert.AreEqual(34, Units(merchant, "RecoveredIronBlank"), "standing in the doorway sells nothing");
            TraderRestockSystem.RestockZone(zone, 1000 + 10 * Day); Assert.AreEqual(8, Units(merchant, "RecoveredIronBlank"));
            TraderRestockSystem.RestockZone(zone, 1000 + 20 * Day); Assert.AreEqual(8, Units(merchant, "RecoveredIronBlank"));
            Assert.AreEqual(5, Units(merchant)); Assert.AreEqual(drams, TradeSystem.GetDrams(merchant));
        }

        [Test] public void ShortVisitsAddUpToTheSameSales()
        {
            Open(); Add(merchant, "RecoveredIronBlank", 20); Add(merchant, "DriedMeat", 5);
            for (int turn = 1000; turn <= 1000 + Day / 2; turn += Day / 100) TraderRestockSystem.RestockZone(zone, turn);
            Assert.That(Units(merchant, "RecoveredIronBlank"), Is.InRange(14, 15));
        }

        [Test] public void AShopGetsInWhatItRanOutOfWithinADayAndNotWhatItHas()
        {
            Table("{\"Blueprint\":\"DriedMeat\",\"MinCount\":5,\"MaxCount\":5},{\"Blueprint\":\"Torch\",\"MinCount\":2,\"MaxCount\":2}");
            Open(); Add(merchant, "DriedMeat", 5);
            TraderRestockSystem.RestockZone(zone, 1000); Assert.Zero(Units(merchant, "Torch"));
            TraderRestockSystem.RestockZone(zone, 1000 + Day / 2); Assert.Zero(Units(merchant, "Torch"));
            TraderRestockSystem.RestockZone(zone, 1000 + Day); Assert.AreEqual(2, Units(merchant, "Torch")); Assert.AreEqual(5, Units(merchant));
            TraderRestockSystem.RestockZone(zone, 1000 + 3 * Day); Assert.AreEqual(2, Units(merchant, "Torch")); Assert.AreEqual(5, Units(merchant));
        }
    }
}
