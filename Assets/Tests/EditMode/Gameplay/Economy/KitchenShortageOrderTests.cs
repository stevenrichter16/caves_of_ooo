using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// A kitchen that has run out pays the delivered lot's own worth instead of its
    /// counter rate, for one delivery, and goes back to the counter rate the moment it
    /// has fish again. Answers the December 6 audit's Priority 1 (a specialized buyer
    /// with a real use and finite demand) on the Second Bowl's existing west-bridge
    /// route, rather than with a parallel premium economy.
    /// </summary>
    public class KitchenShortageOrderTests
    {
        private const string Book = "MerchantPickupBook|", Pay = "MerchantPickupPay|";
        private Zone zone;
        private Entity seller, cook, worker, box, perch;
        private MerchantPickupPart order;
        private MerchantKitchenPart kitchen;
        private EntityFactory factory;
        private TurnManager previousClock;

        [SetUp]
        public void SetUp()
        {
            factory = CinderholdCompositionTests.Factory();
            FactionManager.Initialize();
            PlayerReputation.Reset();
            previousClock = TurnManager.Active;
            _ = new TurnManager();
            zone = new Zone("KitchenShortageTest");
            seller = CinderholdCompositionTests.Player();
            seller.ID = "shortage-seller";
            seller.AddPart(new PhysicsPart { Solid = true, Takeable = false });
            cook = factory.CreateEntity("Weaponsmith");
            worker = factory.CreateEntity("CinderholdWorkshopPorter");
            box = factory.CreateEntity("CampBox");
            perch = factory.CreateEntity("LakePerch");
            perch.GetPart<StackerPart>().StackCount = 3;
            Assert.IsTrue(zone.AddEntity(seller, 9, 10));
            Assert.IsTrue(zone.AddEntity(cook, 10, 10));
            Assert.IsTrue(zone.AddEntity(worker, 12, 10));
            Assert.IsTrue(zone.AddEntity(box, 17, 10));
            order = new MerchantPickupPart
            { Worker = worker, MaterialBlueprint = "LakePerch", MaterialName = "lake perch", MaxUnits = 3 };
            cook.AddPart(order);
            kitchen = new MerchantKitchenPart
            {
                WorkX = 11, WorkY = 10,
                Ingredient = "LakePerch", Product = "RoastedLakePerch",
                IngredientName = "lake perch", ProductName = "roasted lake perch"
            };
            cook.AddPart(kitchen);
            worker.AddPart(new MerchantPickupCarrierPart { Buyer = cook });
            if (box.GetPart<InstallablePart>() is not { } installation)
                box.AddPart(installation = new InstallablePart());
            installation.State = InstallablePart.Installed;
            installation.Mode = InstallablePart.Portable;
            if (box.GetPart<InstallationMarkerPart>() is not { } marker)
                box.AddPart(marker = new InstallationMarkerPart());
            marker.Origin = HeldFixtureActions.PlayerOrigin;
            marker.InstallationId = "player:" + box.ID;
            box.GetPart<PackableFixturePart>().SetTick = 0;
            box.GetPart<PhysicsPart>().Solid = true;
            box.GetPart<PhysicsPart>().Takeable = false;
            Assert.IsTrue(box.GetPart<ContainerPart>().AddItem(perch));
            TradeSystem.SetDrams(seller, 0);
            TradeSystem.SetDrams(cook, 60);
            TradeSystem.SetDrams(worker, 0);
            foreach (var cell in new[] { zone.GetEntityCell(cook), zone.GetEntityCell(worker) })
            {
                cell.IsVisible = true;
                cell.Explored = true;
            }
        }

        [TearDown]
        public void TearDown()
        {
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
            PlayerReputation.Reset();
            FactionManager.Reset();
        }

        private int CounterRate() =>
            TradeSystem.GetSellPrice(perch, TradeSystem.GetTradePerformance(seller), cook);

        // ════════════════════════════════════════════════════════════════════
        // When the shortage is open
        // ════════════════════════════════════════════════════════════════════

        [Test]
        public void AKitchenWithNothingCookedAndNothingToCookIsOutOfStock()
        {
            Assert.IsTrue(kitchen.IsOutOfStock(), "no serving and no raw fish");

            var raw = factory.CreateEntity("LakePerch");
            Assert.IsTrue(cook.GetPart<InventoryPart>().AddObject(raw));
            Assert.IsFalse(kitchen.IsOutOfStock(), "a raw fish on the shelf is something to cook");

            Assert.IsTrue(cook.GetPart<InventoryPart>().RemoveObject(raw));
            var serving = factory.CreateEntity("RoastedLakePerch");
            Assert.IsTrue(cook.GetPart<InventoryPart>().AddObject(serving));
            Assert.IsFalse(kitchen.IsOutOfStock(), "a serving on the shelf is still stock");
        }

        [Test]
        public void TheDeliveryQuoteForAnEmptyKitchenPaysTheLotsFullWorth()
        {
            int counter = CounterRate();
            var quote = Row(cook, Book);

            Assert.AreEqual(15, TradeSystem.GetItemValue(perch), "three lake perch are worth 15 drams");
            Assert.AreEqual(5, counter, "the counter haggles the same three down to 5");
            Assert.That(quote.Display, Does.Contain("3 lake perch").And.Contain("15 drams"),
                "the row names the quantity and the payment before anything is committed");
        }

        [Test]
        public void TheKitchenPaysExactlyWhatItsQuoteShowed()
        {
            var quote = Row(cook, Book);
            int cookBefore = TradeSystem.GetDrams(cook);
            Assert.IsTrue(Act(cook, quote.Command), "booking the delivery");
            Assert.AreEqual(15, order.Price, "the booked price is the quoted one");
            Assert.AreEqual(order.Price + order.Fare, order.Escrow, "payment and fare are set aside at once");
            Assert.AreEqual(cookBefore - order.Escrow, TradeSystem.GetDrams(cook));

            WalkUntil(MerchantPickupPhase.Delivered, 64);
            Assert.AreSame(cook, perch.GetPart<PhysicsPart>().InInventory, "the fish reached the kitchen");
            Assert.AreEqual(15, order.Payout);

            Assert.IsTrue(Act(cook, Row(cook, Pay).Command), "collecting the payment");
            Assert.AreEqual(15, TradeSystem.GetDrams(seller), "the seller is paid the quoted 15 drams");
            Assert.AreEqual(0, order.Payout);
        }

        // ════════════════════════════════════════════════════════════════════
        // When it is not
        // ════════════════════════════════════════════════════════════════════

        [Test]
        public void OnceTheKitchenHasFishTheQuoteFallsBackToTheCounterRate()
        {
            Assert.IsTrue(cook.GetPart<InventoryPart>().AddObject(factory.CreateEntity("LakePerch")));
            Assert.IsFalse(kitchen.IsOutOfStock());

            var quote = Row(cook, Book);
            Assert.AreEqual(5, CounterRate());
            Assert.That(quote.Display, Does.Contain("5 drams").And.Not.Contain("15 drams"));
        }

        /// <summary>
        /// The delivery itself closes the shortage, so one batch is all the premium ever
        /// covers. It reopens only once the settlement has eaten through the stock.
        /// </summary>
        [Test]
        public void OneDeliveryClosesTheShortageUntilTheStockIsUsedUp()
        {
            Assert.IsTrue(Act(cook, Row(cook, Book).Command));
            WalkUntil(MerchantPickupPhase.Delivered, 64);
            Assert.IsTrue(Act(cook, Row(cook, Pay).Command));
            Assert.IsFalse(kitchen.IsOutOfStock(), "three fish are on the shelf now");

            var shelf = cook.GetPart<InventoryPart>();
            var delivered = shelf.Objects.First(item => item.BlueprintName == "LakePerch");
            Assert.IsTrue(shelf.RemoveObject(delivered), "the kitchen works through what it was sent");
            Assert.IsTrue(kitchen.IsOutOfStock(), "and needs another delivery");
        }

        [Test]
        public void GoodsTheKitchenDoesNotCookKeepTheCounterRate()
        {
            var timber = factory.CreateEntity("SalvagedTimber");
            int ordinary = TradeSystem.GetSellPrice(timber, TradeSystem.GetTradePerformance(seller), cook);
            Assert.AreEqual(ordinary,
                MerchantKitchenPart.ShortageOffer(cook, timber, ordinary, budget: 1000),
                "a cook short of fish does not pay over the odds for planks");
        }

        [Test]
        public void AMerchantWithNoKitchenKeepsTheCounterRate()
        {
            cook.RemovePart(kitchen);
            Assert.AreEqual(CounterRate(),
                MerchantKitchenPart.ShortageOffer(cook, perch, CounterRate(), budget: 1000));
        }

        // ════════════════════════════════════════════════════════════════════
        // Bounds
        // ════════════════════════════════════════════════════════════════════

        [TestCase(1000, 15)]
        [TestCase(15, 15)]
        [TestCase(9, 9)]
        [TestCase(5, 5)]
        [TestCase(0, 5)]
        public void TheOfferStopsAtTheKitchensPurseAndNeverFallsBelowTheCounterRate(int budget, int expected)
        {
            Assert.AreEqual(expected, MerchantKitchenPart.ShortageOffer(cook, perch, CounterRate(), budget));
        }

        /// <summary>
        /// The shortage price is still a price the shop would charge, so a delivery can
        /// never be resold to the same kitchen at a profit.
        /// </summary>
        [Test]
        public void TheShortageOfferNeverExceedsWhatTheKitchenChargesForTheSameLot()
        {
            for (int ego = 8; ego <= 40; ego += 2)
            {
                seller.Statistics["Ego"] = new Stat { Owner = seller, Name = "Ego", BaseValue = ego, Min = 1, Max = 50 };
                double perf = TradeSystem.GetTradePerformance(seller);
                int offer = MerchantKitchenPart.ShortageOffer(cook, perch, TradeSystem.GetSellPrice(perch, perf, cook), 1000);
                int charged = TradeSystem.GetBuyPrice(perch, perf, cook);
                Assert.LessOrEqual(offer, charged,
                    $"ego {ego} (perf {perf:0.00}): the kitchen offered {offer} for a lot it sells at {charged}");
            }
        }

        [Test]
        public void TheReaderSaysTheKitchenIsOutAndWhatADeliveryEarns()
        {
            var context = new DescribeContext { Viewer = seller, Zone = zone, Cell = zone.GetEntityCell(cook) };
            Assert.That(kitchen.DescribeState(context),
                Does.Contain("has none").And.Contain("full worth").And.Contain("lake perch"));

            Assert.IsTrue(cook.GetPart<InventoryPart>().AddObject(factory.CreateEntity("LakePerch")));
            Assert.That(kitchen.DescribeState(context), Does.Contain("Has lake perch to cook").And.Not.Contain("full worth"));
        }

        private InventoryAction[] Rows(Entity target, string prefix) =>
            WorldInteractionSystem.GatherCellActions(target, zone.GetEntityCell(target), seller)
                .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();
        private InventoryAction Row(Entity target, string prefix) => Rows(target, prefix).Single();
        private bool Act(Entity target, string command) =>
            InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command), seller, zone).Success;
        private void WalkUntil(MerchantPickupPhase phase, int maxActions = 32)
        {
            for (int step = 0; order.Phase != phase && step < maxActions; step++) AIBoredEvent.Check(worker);
            Assert.That(order.Phase, Is.EqualTo(phase));
        }
    }
}
