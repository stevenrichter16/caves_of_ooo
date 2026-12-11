using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>Purchase real merchandise, leave the native shelf low, and revisit
    /// after the existing interval. Authored stock must opt these two Stillcord
    /// merchants in without changing who qualifies elsewhere.</summary>
    public sealed class MorrowfastMerchantRestockTests
    {
        private EntityFactory factory, previousTraderFactory, previousRestockFactory;
        private System.Random previousRng;
        // One hatchet joined the shelf on 2026-12-11: every timber source in the region
        // refuses an ordinary chop without a cutting tool, and the only one he sold was a
        // pair of daggers bought as one lot for 58 drams, more than a starting purse.
        private static readonly string[] MenderItems = { "Torch", "Dagger", "Spear", "LeatherArmor", "Tepuibone", "FireClay", "Hatchet", "SalvagedTimber", "KnotflaxCord", "QuarryToothTrinket", "TonguelessBellTrinket" };
        private static readonly int[] MenderCounts = { 4, 2, 1, 1, 3, 4, 1, 4, 3, 1, 1 };
        private static readonly string[] FoodItems = { "Mushroom", "DriedMeat", "HealingTonic", "BurnSalve", "WaterTonic", "Waterskin", "LiquidFlask", "TonicFlask", "KnotflaxSeed", "HearthbulbSeed", "SeamleafSeed", "InertSludge", "FieldSatchel" };
        private static readonly int[] FoodCounts = { 8, 4, 2, 2, 3, 1, 1, 2, 2, 2, 2, 2, 1 };

        [SetUp] public void SetUp()
        {
            previousTraderFactory = TraderPart.Factory;
            previousRestockFactory = TraderRestockSystem.Factory;
            previousRng = TraderPart.Rng;
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            LootTableRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot"), "*.json").OrderBy(p => p).Select(File.ReadAllText));
            TraderPart.Factory = factory; TraderRestockSystem.Factory = factory; TraderPart.Rng = new System.Random(64);
        }

        [TearDown] public void TearDown()
        {
            TraderPart.Factory = previousTraderFactory; TraderRestockSystem.Factory = previousRestockFactory;
            TraderPart.Rng = previousRng; LootTableRegistry.ResetForTests();
        }

        [TestCase(false)] [TestCase(true)]
        public void ActualMerchantDeclaresItsOwnRealNonemptyStockTable(bool food)
        {
            var merchant = Make(food); var trader = merchant.GetPart<TraderPart>();
            Assert.AreEqual("Stillcord", merchant.GetTag("Faction"));
            Assert.NotNull(trader); Assert.IsNotEmpty(trader.StockTable);
            Assert.AreEqual(food ? "MorrowfastProvisionerStock" : "MorrowfastMenderStock", trader.StockTable);
            Assert.AreEqual(trader.StockTable, merchant.GetProperty(TraderRestockSystem.ShopStockTableProp));
            Assert.NotNull(LootTableRegistry.Get(trader.StockTable));
            CollectionAssert.AreEquivalent(ExpectedUnits(food), LootTableRegistry.Roll(trader.StockTable, new System.Random(1729)));
        }

        // A connected factory must not roll the new table AND append the old
        // manual stock. Headless callers still need the same starting goods.
        [TestCase(false, false)] [TestCase(false, true)]
        [TestCase(true, false)] [TestCase(true, true)]
        public void InitialStockKeepsExactExistingQuantitiesWithOrWithoutTraderFactory(bool food, bool wired)
        {
            TraderPart.Factory = wired ? factory : null;
            var merchant = Make(food);
            AssertStock(merchant, food, !food && wired ? 2 : 0);
            Assert.AreEqual(food ? 200 : 300, TradeSystem.GetDrams(merchant));
            foreach (var item in merchant.GetPart<InventoryPart>().Objects)
            { Assert.AreSame(merchant, item.GetPart<PhysicsPart>().InInventory); Assert.NotNull(item.GetPart<CommercePart>()); }
        }

        [Test]
        public void FreshOrritSellsOneAffordableMendedTrapWithOrdinaryFixtureParts()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            var merchant = MorrowfastSceneRuntime.FindOwner(zone, "southwest-craftsperson");
            var items = merchant.GetPart<InventoryPart>().Objects;
            var kits = items.Where(item => item.BlueprintName == "CampFishTrap").ToArray();
            Assert.That(kits, Has.Length.EqualTo(1));
            var kit = kits[0];
            var kitParts = kit.GetPart<PackableFixturePart>();
            var catchState = kit.GetPart<FishTrapPart>();
            Assert.AreEqual("mended fish trap", kit.GetDisplayName());
            Assert.AreEqual(CampKinds.FishTrap, kitParts.Kind);
            Assert.AreEqual(-1, kitParts.SetTick);
            Assert.That(catchState.Held, Is.Zero);
            Assert.That(catchState.Progress, Is.Zero);
            Assert.AreEqual(-1, catchState.LastTick);
            Assert.IsNull(kit.GetPart<InstallablePart>());
            Assert.IsNull(kit.GetPart<StackerPart>());
            Assert.AreSame(merchant, kit.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(14, kit.GetPart<PhysicsPart>().Weight);
            Assert.That(items.Where(item => item.BlueprintName == "CoarseGrit")
                .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1), Is.EqualTo(2));

            var buyer = factory.CreateEntity("Player");
            var performance = TradeSystem.GetTradePerformance(buyer);
            int price = TradeSystem.GetBuyPrice(kit, performance, merchant);
            Assert.That(price, Is.InRange(1, TradeSystem.GetDrams(buyer)));
            Assert.That(TradeSystem.GetSellPrice(kit, performance, merchant), Is.LessThan(price));
            int drams = TradeSystem.GetDrams(buyer);
            Assert.IsTrue(TradeSystem.BuyFromTrader(buyer, merchant, kit));
            Assert.AreEqual(drams - price, TradeSystem.GetDrams(buyer));
            Assert.Contains(kit, buyer.GetPart<InventoryPart>().Objects);
            Assert.That(items.Any(item => item.BlueprintName == "CampFishTrap"), Is.False);

            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(buyer)
                .GetPart<InventoryPart>().Objects.Single(item => item.ID == kit.ID);
            Assert.AreEqual(kit.GetDisplayName(), loaded.GetDisplayName());
            Assert.AreEqual(kit.GetPart<CommercePart>().Value, loaded.GetPart<CommercePart>().Value);
            Assert.AreEqual(55, factory.CreateEntity("CampFishTrap").GetPart<CommercePart>().Value);

            manager.UnloadZone(zone.ZoneID);
            Assert.AreSame(zone, manager.GetZone(zone.ZoneID));
            foreach (var item in items.ToArray()) merchant.GetPart<InventoryPart>().RemoveObject(item);
            TraderRestockSystem.RestockZone(zone, 1800);
            Assert.That(items, Is.Not.Empty);
            Assert.That(items.Any(item => item.BlueprintName == "CampFishTrap"), Is.False);
        }

        private (OverworldZoneManager manager, Zone zone, Entity merchant) FreshOrrit()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            return (manager, zone, MorrowfastSceneRuntime.FindOwner(zone, "southwest-craftsperson"));
        }

        [TestCase(false, 1)]
        [TestCase(true, 1)]
        [TestCase(true, 2)]
        public void SellaWalksOnePaidPerchToTheSecondBowlStove(bool hindered, int sold)
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            var merchant = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
            var seller = factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(seller, 48, hindered ? 20 : 21));
            var sellerPack = seller.GetPart<InventoryPart>();
            var stock = merchant.GetPart<InventoryPart>();
            var perch = factory.CreateEntity("LakePerch");
            perch.GetPart<StackerPart>().StackCount = sold;
            Assert.True(sellerPack.AddObject(perch));
            int before = TradeSystem.GetDrams(seller);
            int price = TradeSystem.GetSellPrice(perch, TradeSystem.GetTradePerformance(seller), merchant, sold);
            Assert.Greater(price, 0);
            Assert.True(TradeSystem.SellToTrader(seller, merchant, perch));
            Assert.That(stock.Objects, Does.Contain(perch));
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(before + price));

            if (hindered)
            {
                AIBoredEvent.Check(merchant);
                Assert.That(zone.GetEntityPosition(merchant), Is.EqualTo((47, 20)));
                Assert.That(stock.Objects, Does.Contain(perch));
                Assert.That(stock.Objects.Any(item => item.BlueprintName == "RoastedLakePerch"), Is.False);
                Assert.True(MovementSystem.TryMove(seller, zone, 0, 1));
            }
            Assert.False(AIBoredEvent.Check(merchant), "The cook spends the idle action walking to the stove.");
            Assert.That(zone.GetEntityPosition(merchant), Is.EqualTo((48, 20)));
            Assert.That(stock.Objects, Does.Contain(perch));
            var old = MaterialReactionResolver.Factory;
            try
            {
                MaterialReactionResolver.Factory = factory;
                Assert.False(AIBoredEvent.Check(merchant));
                if (sold > 1)
                {
                    Assert.That(stock.Objects, Does.Contain(perch));
                    Assert.That(perch.GetPart<StackerPart>().StackCount, Is.EqualTo(sold - 1));
                }
                else Assert.That(stock.Objects, Has.No.Member(perch));
                Assert.That(stock.Objects.Count(item => item.BlueprintName == "RoastedLakePerch"), Is.EqualTo(1));
                Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(before + price));
                Assert.True(AIBoredEvent.Check(merchant), "The normal home goal can return her to the counter.");
            }
            finally { MaterialReactionResolver.Factory = old; }
        }

        [TestCase("clear")]
        [TestCase("blocked")]
        [TestCase("unfunded")]
        [TestCase("other duty")]
        [TestCase("cancel")]
        [TestCase("three")]
        public void WestBridgeHandoffCarriesExactPerchForSella(string situation)
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            var post = zone.GetCell(26, 15).Objects.SingleOrDefault(item => item.ID == "morrowfast-west-bridge-loading-point");
            Assert.That(post, Is.Not.Null, "The west bridge needs its public loading point.");
            var courier = zone.GetReadOnlyEntities().Single(item => item.ID == WestBankProduceCourierPart.CourierId);
            var buyer = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
            var player = factory.CreateEntity("Player");
            var perch = factory.CreateEntity("LakePerch");
            int lotSize = situation == "three" ? 3 : 1;
            perch.GetPart<StackerPart>().StackCount = lotSize;
            Assert.That(zone.AddEntity(player, 26, 16), Is.True);
            Assert.That(player.GetPart<InventoryPart>().AddObject(perch), Is.True);

            InventoryAction[] Actions(Entity source, string command) =>
                WorldInteractionSystem.GatherCellActions(source, zone.GetEntityCell(source), player)
                    .Where(row => row.Command?.StartsWith(command, StringComparison.Ordinal) == true).ToArray();
            bool Act(Entity source, string command) => InventorySystem.ExecuteCommand(
                new PerformInventoryActionCommand(source, command), player, zone).Success;

            Assert.That(Actions(post, "MerchantHandoff|"), Has.Length.EqualTo(1), "The exact carried fish needs a delivery quote.");
            var term = Actions(post, "MerchantHandoff|").Single();
            Assert.That(term.Hint, Does.Contain("steps to pickup").And.Contain("loaded")
                .And.Contain("Buyer pays").And.Contain("from the buyer after delivery"));
            // Sella's authored stock holds no fish, so the kitchen has run out and the
            // quote is the lot's own worth (5 a perch) rather than the haggled counter
            // rate of 1. Put a perch on her shelf and the same lot quotes the 1 dram it
            // used to: the premium is the shortage, not the route.
            if (lotSize == 1)
            {
                Assert.That(term.Display, Does.Contain("(5 drams)"), "a kitchen with nothing to cook pays the fish's worth");
                var shelved = factory.CreateEntity("LakePerch");
                Assert.That(buyer.GetPart<InventoryPart>().AddObject(shelved), Is.True);
                Assert.That(Actions(post, "MerchantHandoff|").Single().Display, Does.Contain("(1 dram)"),
                    "with fish in hand the kitchen is back to its counter rate");
                Assert.That(buyer.GetPart<InventoryPart>().RemoveObject(shelved), Is.True);
                term = Actions(post, "MerchantHandoff|").Single();
                Assert.That(term.Display, Does.Contain("(5 drams)"));
            }
            var order = buyer.GetPart<MerchantPickupPart>();
            int purse = TradeSystem.GetDrams(player);
            int funds = TradeSystem.GetDrams(buyer);
            if (situation is "unfunded" or "other duty")
            {
                if (situation == "unfunded") TradeSystem.SetDrams(buyer, 0);
                else zone.GetReadOnlyEntities().Single(item => item.ID == WestBankProduceOrderPart.PostID)
                    .GetPart<WestBankProduceOrderPart>().KitchenRunner = courier;
                Assert.That(Act(post, term.Command), Is.False);
                Assert.That(Actions(post, "MerchantHandoff|"), Is.Empty);
                Assert.That(perch.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
                Assert.That(order.Escrow, Is.Zero);
                return;
            }
            Assert.That(Act(post, term.Command), Is.True);
            Assert.That(Act(post, term.Command), Is.False);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Collecting));
            Assert.That(perch.GetPart<PhysicsPart>().InInventory, Is.SameAs(post));
            Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(funds - order.Price - order.Fare));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(purse));

            if (situation == "cancel")
            {
                var cancellation = Actions(post, "MerchantPickupCancel|").Single();
                Assert.That(Act(post, cancellation.Command), Is.True);
                Assert.That(Act(post, cancellation.Command), Is.False);
                Assert.That(zone.GetEntityCell(perch), Is.SameAs(zone.GetEntityCell(post)));
                Assert.That(perch.GetPart<PhysicsPart>().InInventory, Is.Null);
                Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(funds));
                Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Released));
                return;
            }
            if (situation == "blocked")
            {
                var north = factory.CreateEntity("TepuiStone");
                var south = factory.CreateEntity("TepuiStone");
                north.GetPart<PhysicsPart>().Solid = south.GetPart<PhysicsPart>().Solid = true;
                Assert.That(zone.AddEntity(north, 24, 13), Is.True);
                Assert.That(zone.AddEntity(south, 24, 14), Is.True);
                for (int turn = 0; turn < 18; turn++) AIBoredEvent.Check(courier);
                Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Collecting));
                Assert.That(perch.GetPart<PhysicsPart>().InInventory, Is.SameAs(post));
                Assert.That(order.Payout, Is.Zero);
                zone.RemoveEntity(north);
                for (int turn = 0; turn < 20 && zone.GetEntityPosition(courier).x < 24; turn++) AIBoredEvent.Check(courier);
                Assert.That(zone.GetEntityPosition(courier), Is.EqualTo((24, 13)));
                zone.RemoveEntity(south);
            }
            for (int turn = 0; turn < 24 && order.Phase != MerchantPickupPhase.Carrying; turn++) AIBoredEvent.Check(courier);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Carrying));
            Assert.That(perch.GetPart<PhysicsPart>().InInventory, Is.SameAs(courier));
            Assert.That(order.Payout, Is.Zero);
            for (int turn = 0; turn < 40 && order.Phase != MerchantPickupPhase.Delivered; turn++) AIBoredEvent.Check(courier);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Delivered));
            Assert.That(perch.GetPart<PhysicsPart>().InInventory, Is.SameAs(buyer));
            Assert.That(perch.GetPart<StackerPart>().StackCount, Is.EqualTo(lotSize));
            Assert.That(order.Payout, Is.EqualTo(order.Price));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(purse));
            for (int turn = 0; turn < 48; turn++) AIBoredEvent.Check(courier);
            Assert.That(zone.GetEntityPosition(courier), Is.EqualTo((WestBankProduceCourierPart.CourierHomeX, WestBankProduceCourierPart.CourierHomeY)));
            Assert.That(zone.MoveEntity(player, 48, 19), Is.True);
            var payment = Actions(buyer, "MerchantPickupPay|").Single();
            Assert.That(Act(buyer, payment.Command), Is.True);
            Assert.That(Act(buyer, payment.Command), Is.False);
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(purse + order.Price));
        }

        [Test]
        public void WestBridgeVergePermitsAnOrdinaryBoxWithoutOpeningTheStreetToOtherFittings()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            var box = factory.CreateEntity("CampBox");
            var hearth = factory.CreateEntity("CampHearth");

            PlacementResult At(Entity kit, int x, int y) => PlacementCheck.Evaluate(manager, zone, x, y,
                PackableFixtureRegistry.Get(kit.GetPart<PackableFixturePart>().Kind).Spec, kit);

            Assert.That(At(box, 26, 17).Ok, Is.True);
            Assert.That(At(hearth, 26, 17).Reasons, Does.Contain(PlacementCheck.PoiZone));
            Assert.That(At(box, 26, 18).Reasons, Does.Contain(PlacementCheck.PoiZone));
            Assert.That(At(box, 24, 14).Reasons, Does.Contain(PlacementCheck.PoiZone));
            var order = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor").GetPart<MerchantPickupPart>();
            var post = order.LoadingPost;
            order.LoadingPost = null;
            Assert.That(At(box, 26, 17).Reasons, Does.Contain(PlacementCheck.PoiZone));
            order.LoadingPost = post;
            var obstruction = factory.CreateEntity("TepuiStone");
            obstruction.GetPart<PhysicsPart>().Solid = true;
            Assert.That(zone.AddEntity(obstruction, 26, 17), Is.True);
            Assert.That(At(box, 26, 17).Ok, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SellaUsesOneOrderForBoxedPerchAndHonorsMirasOtherDuty(bool cancel)
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            var buyer = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
            var order = buyer.GetPart<MerchantPickupPart>();
            var courier = order.Worker;
            var westBank = zone.GetReadOnlyEntities().Single(item => item.ID == WestBankProduceOrderPart.PostID)
                .GetPart<WestBankProduceOrderPart>();
            var seller = factory.CreateEntity("Player");
            var box = factory.CreateEntity("CampBox");
            var fish = factory.CreateEntity("LakePerch");
            Assert.That(zone.AddEntity(seller, 26, 16), Is.True);
            Assert.That(seller.GetPart<InventoryPart>().AddObject(box), Is.True);
            Assert.That(seller.GetPart<InventoryPart>().AddObject(fish), Is.True);

            bool Act(Entity owner, string command) => InventorySystem.ExecuteCommand(
                new PerformInventoryActionCommand(owner, command), seller, zone).Success;
            InventoryAction[] Actions(Entity owner, string prefix) =>
                WorldInteractionSystem.GatherCellActions(owner, zone.GetEntityCell(owner), seller)
                    .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();

            var target = zone.GetCell(26, 17);
            target.IsVisible = target.Explored = true;
            var ground = target.Objects.Single(item => item.HasTag(MorrowfastSceneRuntime.TerrainTag));
            var placement = WorldInteractionSystem.GatherCellActions(ground, target, seller)
                .SingleOrDefault(row => row.Name == "SetDownFixture" && row.Via == box);
            Assert.That(placement, Is.Not.Null, "The ordinary C menu must be able to place the box.");
            Assert.That(Act(box, placement.Command), Is.True);
            Assert.That(InventorySystem.ExecuteCommand(new PutInContainerCommand(box, fish), seller, zone).Success, Is.True);
            Assert.That(zone.MoveEntity(seller, 48, 19), Is.True);
            var withNorthApproachBlocked = Actions(buyer, "MerchantPickupBook|").Single();
            Assert.That(fish.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(order.Escrow, Is.Zero);
            Assert.That(zone.MoveEntity(seller, 48, 20), Is.True);

            var booking = Actions(buyer, "MerchantPickupBook|").Single();
            Assert.That(withNorthApproachBlocked.Command, Is.Not.EqualTo(booking.Command));
            Assert.That(WorldInteractionSystem.GatherCellActions(buyer, zone.GetEntityCell(buyer), seller)
                .Any(row => row.DisabledCode == "merchant-pickup-not-ready"), Is.False);
            if (cancel)
            {
                var north = factory.CreateEntity("TepuiStone");
                var south = factory.CreateEntity("TepuiStone");
                north.GetPart<PhysicsPart>().Solid = south.GetPart<PhysicsPart>().Solid = true;
                Assert.That(zone.AddEntity(north, 24, 13), Is.True);
                Assert.That(zone.AddEntity(south, 24, 14), Is.True);
                var refusal = WorldInteractionSystem.GatherCellActions(buyer, zone.GetEntityCell(buyer), seller)
                    .Single(row => row.DisabledCode == "merchant-pickup-not-ready");
                Assert.That(refusal.DisabledReason, Is.EqualTo("The porter needs a clear walk to the box."));
                Assert.That(Act(buyer, booking.Command), Is.False);
                Assert.That(fish.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
                Assert.That(order.Escrow, Is.Zero);
                zone.RemoveEntity(north);
                zone.RemoveEntity(south);
            }
            Assert.That(Actions(buyer, "MerchantPickupSchedule|"), Is.Empty);
            var post = order.LoadingPost;
            order.LoadingPost = null;
            Assert.That(Actions(buyer, "MerchantPickupBook|"), Is.Empty);
            Assert.That(Actions(buyer, "MerchantPickupSchedule|"), Is.Empty);
            Assert.That(Act(buyer, booking.Command), Is.False);
            order.LoadingPost = post;

            var courierRole = courier.GetPart<WestBankProduceCourierPart>();
            var counter = courierRole.Counter;
            courierRole.Counter = null;
            Assert.That(Actions(buyer, "MerchantPickupBook|"), Is.Empty);
            Assert.That(Act(buyer, booking.Command), Is.False);
            courierRole.Counter = counter;

            westBank.KitchenRunner = courier;
            Assert.That(Actions(buyer, "MerchantPickupBook|"), Is.Empty);
            Assert.That(Act(buyer, booking.Command), Is.False);
            Assert.That(order.Escrow, Is.Zero);
            westBank.KitchenRunner = null;
            int funds = TradeSystem.GetDrams(buyer);
            Assert.That(Act(buyer, booking.Command), Is.True);
            Assert.That(order.Box, Is.SameAs(box));
            Assert.That(order.Cargo, Is.SameAs(fish));

            var cancellation = Actions(buyer, "MerchantPickupCancel|").Single();
            Assert.That(zone.MoveEntity(seller, 26, 16), Is.True);
            Assert.That(Actions(order.LoadingPost, "MerchantPickupCancel|"), Is.Empty);
            Assert.That(Act(order.LoadingPost, cancellation.Command), Is.False);
            Assert.That(zone.MoveEntity(seller, 48, 20), Is.True);
            if (cancel)
            {
                Assert.That(Act(buyer, cancellation.Command), Is.True);
                Assert.That(fish.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
                Assert.That(order.Escrow, Is.Zero);
                Assert.That(TradeSystem.GetDrams(buyer), Is.EqualTo(funds));
                return;
            }

            Assert.That(zone.MoveEntity(seller, 48, 21), Is.True);
            order.LoadingPost = null;
            for (int turn = 0; turn < 64 && order.Phase != MerchantPickupPhase.Delivered; turn++)
                AIBoredEvent.Check(courier);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Delivered));
            Assert.That(fish.GetPart<PhysicsPart>().InInventory, Is.SameAs(buyer));
            Assert.That(order.Payout, Is.EqualTo(order.Price));
            Assert.That(post.GetPart<InventoryPart>().Objects, Is.Empty);
        }

        [Test]
        public void WestBankBoxAndPellsOrderCarrySeparateGoodsAcrossTheSameBridge()
        {
            var manager = new OverworldZoneManager(factory, 65);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            var cook = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
            var fishOrder = cook.GetPart<MerchantPickupPart>();
            var counter = zone.GetCell(22, 14).Objects.Single(item => item.ID == WestBankProduceOrderPart.PostID);
            var bulbOrder = counter.GetPart<WestBankProduceOrderPart>();
            var mira = fishOrder.Worker;
            var seller = factory.CreateEntity("Player");
            var box = factory.CreateEntity("CampBox");
            var fish = factory.CreateEntity("LakePerch");
            var bulb = factory.CreateEntity("Hearthbulb");
            Assert.That(zone.AddEntity(seller, 20, 15), Is.True);
            foreach (var item in new[] { box, fish, bulb })
                Assert.That(seller.GetPart<InventoryPart>().AddObject(item), Is.True);

            InventoryAction[] Actions(Entity owner, string prefix) => WorldInteractionSystem
                .GatherCellActions(owner, zone.GetEntityCell(owner), seller)
                .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();
            bool Act(Entity owner, string command) => InventorySystem.ExecuteCommand(
                new PerformInventoryActionCommand(owner, command), seller, zone).Success;
            Entity Block(Cell cell)
            {
                var wall = factory.CreateEntity("TepuiStone");
                wall.GetPart<PhysicsPart>().Solid = true;
                Assert.That(zone.AddEntity(wall, cell.X, cell.Y), Is.True);
                return wall;
            }

            var verge = zone.GetCell(21, 15);
            verge.IsVisible = verge.Explored = true;
            var ground = verge.Objects.Single(item => item.HasTag(MorrowfastSceneRuntime.TerrainTag));
            var place = WorldInteractionSystem.GatherCellActions(ground, verge, seller)
                .SingleOrDefault(row => row.Name == "SetDownFixture" && row.Via == box);
            Assert.That(place, Is.Not.Null, "A traveler should be able to set a camp box off the west approach.");
            Assert.That(Act(box, place.Command), Is.True);
            Assert.That(InventorySystem.ExecuteCommand(new PutInContainerCommand(box, fish), seller, zone).Success, Is.True);
            Assert.That(zone.MoveEntity(seller, 48, 20), Is.True);

            var north = Block(zone.GetCell(24, 13));
            var south = Block(zone.GetCell(24, 14));
            Assert.That(Actions(cook, "MerchantPickupBook|"), Is.Empty);
            Assert.That(fish.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(fishOrder.Escrow, Is.Zero);
            Assert.That(bulbOrder.Budget, Is.EqualTo(8));
            zone.RemoveEntity(south);

            var offer = Actions(cook, "MerchantPickupBook|").Single();
            int purse = TradeSystem.GetDrams(seller);
            int buyerFunds = TradeSystem.GetDrams(cook);
            Assert.That(Act(cook, offer.Command), Is.True, "Try a legal adjacent stance when the nearest one cannot complete both legs.");
            Assert.That((fishOrder.LandingX, fishOrder.LandingY), Is.EqualTo((21, 14)));
            Assert.That(zone.MoveEntity(seller, 48, 21), Is.True);
            bool perchOverBridge = false;
            for (int i = 0; i < 64 && fishOrder.Phase != MerchantPickupPhase.Delivered; i++)
            {
                AIBoredEvent.Check(mira);
                perchOverBridge |= zone.GetEntityPosition(mira) == (24, 14) && fish.GetPart<PhysicsPart>().InInventory == mira;
            }
            Assert.That(perchOverBridge, Is.True);
            Assert.That(fishOrder.Phase, Is.EqualTo(MerchantPickupPhase.Delivered));
            Assert.That(fish.GetPart<PhysicsPart>().InInventory, Is.SameAs(cook));
            Assert.That(TradeSystem.GetDrams(cook), Is.EqualTo(buyerFunds - fishOrder.Price - fishOrder.Fare));

            InventoryAction[] produce = Array.Empty<InventoryAction>();
            for (int i = 0; i < 12 && produce.Length == 0; i++)
            {
                var at = zone.GetEntityCell(mira);
                var nearby = zone.GetCell(at.X + 1, at.Y);
                if (!nearby.BlocksMovement() && zone.MoveEntity(seller, nearby.X, nearby.Y))
                    produce = Actions(mira, "WestBankProduceSend:");
                if (produce.Length == 0) AIBoredEvent.Check(mira);
            }
            Assert.That(produce, Has.Length.EqualTo(1));
            Assert.That(zone.GetEntityPosition(mira).x, Is.GreaterThan(25));
            Assert.That(Act(mira, produce.Single().Command), Is.True);
            Assert.That(bulbOrder.PendingCrop, Is.SameAs(bulb));
            Assert.That(zone.MoveEntity(seller, 48, 21), Is.True);
            bool bulbOverBridge = false;
            for (int i = 0; i < 48 && bulbOrder.PendingCrop != null; i++)
            {
                AIBoredEvent.Check(mira);
                bulbOverBridge |= zone.GetEntityPosition(mira) == (24, 14) && bulb.GetPart<PhysicsPart>().InInventory == mira;
            }
            Assert.That(zone.GetEntityCell(north), Is.SameAs(zone.GetCell(24, 13)));
            Assert.That(bulbOverBridge, Is.True);
            Assert.That(bulbOrder.ReceivedCrop, Is.SameAs(bulb));
            Assert.That(bulb.GetPart<PhysicsPart>().InInventory, Is.SameAs(counter));
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(purse + 8));
            Assert.That(zone.MoveEntity(seller, 48, 20), Is.True);
            var payment = Actions(cook, "MerchantPickupPay|").Single();
            Assert.That(Act(cook, payment.Command), Is.True);
            Assert.That(Act(cook, payment.Command), Is.False);
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(purse + 8 + fishOrder.Price));
        }

        [Test]
        public void ExistingSaveGainsLoadingPointWithActorAndLooseItemAlreadyThere()
        {
            var manager = new OverworldZoneManager(factory, 64);
            var zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            var cell = zone.GetCell(26, 15);
            var buyer = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
            var old = buyer.GetPart<MerchantPickupPart>();
            Assert.That(old, Is.Not.Null);
            Assert.That(zone.RemoveEntity(old.LoadingPost), Is.True);
            old.Worker.RemovePart(old.Worker.GetPart<MerchantPickupCarrierPart>());
            buyer.RemovePart(old);
            var timber = factory.CreateEntity("SalvagedTimber");
            var player = factory.CreateEntity("Player");
            Assert.That(zone.AddEntity(timber, cell.X, cell.Y), Is.True);
            Assert.That(zone.AddEntity(player, cell.X, cell.Y), Is.True);

            Assert.That(MorrowfastSceneRuntime.UpgradeCachedZone(zone, factory), Is.True);
            var order = buyer.GetPart<MerchantPickupPart>();
            Assert.That(order.Worker, Is.SameAs(old.Worker));
            Assert.That(zone.GetEntityCell(order.LoadingPost), Is.SameAs(cell));
            CollectionAssert.IsSubsetOf(new[] { timber, player }, cell.Objects);
            Assert.That(MorrowfastSceneRuntime.UpgradeCachedZone(zone, factory), Is.True);
            Assert.That(buyer.GetPart<MerchantPickupPart>(), Is.SameAs(order));
        }

        [Test]
        public void FreshOrritOffersOneSoundHandSieveThatTradesAndScreensNormally()
        {
            var (_, zone, merchant) = FreshOrrit();
            AssertStock(merchant, false, 2, "CampFishTrap", "HandSieve");
            var sieve = TradeSystem.GetTraderStock(merchant).Single(item => item.BlueprintName == "HandSieve");
            var physics = sieve.GetPart<PhysicsPart>();
            Assert.AreEqual(4, physics.Weight);
            Assert.AreEqual(12, sieve.GetPart<CommercePart>().Value);
            Assert.IsTrue(physics.Takeable);
            Assert.IsFalse(physics.Solid);
            Assert.AreSame(merchant, physics.InInventory);
            Assert.IsNull(sieve.GetPart<StackerPart>());
            Assert.AreSame(sieve, sieve.GetPart<ScreeningToolPart>()?.ParentEntity);
            var provisioner = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
            Assert.False(TradeSystem.GetTraderStock(provisioner).Any(item => item.BlueprintName == "HandSieve"));

            var buyer = MorrowfastTestWorld.Actor(factory, zone);
            var pack = buyer.GetPart<InventoryPart>();
            int packLimit = pack.MaxWeight;
            int funds = TradeSystem.GetDrams(buyer);
            int purse = TradeSystem.GetDrams(merchant);
            var performance = TradeSystem.GetTradePerformance(buyer);
            int price = TradeSystem.GetBuyPrice(sieve, performance, merchant);
            Assert.That(price, Is.InRange(1, funds));
            Assert.That(TradeSystem.GetSellPrice(sieve, performance, merchant), Is.LessThan(price));

            TradeSystem.SetDrams(buyer, price - 1);
            Assert.False(TradeSystem.BuyFromTrader(buyer, merchant, sieve));
            Assert.AreEqual(price - 1, TradeSystem.GetDrams(buyer));
            TradeSystem.SetDrams(buyer, funds);
            pack.MaxWeight = pack.GetCarriedWeight() + 3;
            Assert.False(TradeSystem.BuyFromTrader(buyer, merchant, sieve));
            Assert.AreEqual(funds, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(purse, TradeSystem.GetDrams(merchant));
            Assert.AreSame(merchant, physics.InInventory);
            Assert.AreSame(sieve, TradeSystem.GetTraderStock(merchant).Single(item => item.BlueprintName == "HandSieve"));

            pack.MaxWeight = packLimit;
            Assert.True(TradeSystem.BuyFromTrader(buyer, merchant, sieve));
            Assert.AreEqual(funds - price, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(purse + price, TradeSystem.GetDrams(merchant));
            Assert.AreSame(buyer, physics.InInventory);
            Assert.Contains(sieve, pack.Objects);
            Assert.False(TradeSystem.GetTraderStock(merchant).Any(item => item.BlueprintName == "HandSieve"));
            Assert.True(TradeSystem.GetTraderStock(merchant).Any(item => item.BlueprintName == "CampFishTrap"));

            var oldForge = ForgePart.Factory;
            try
            {
                ForgePart.Factory = factory;
                var packet = factory.CreateEntity("QuarrySweepings");
                Assert.True(pack.AddObject(packet));
                var row = InventorySystem.GetActions(buyer, packet).Single(action => !action.IsDisabled
                    && action.Command.StartsWith("MaterialProcess|screen_quarry_sweepings|", StringComparison.Ordinal));
                Assert.True(InventorySystem.PerformAction(buyer, packet, row.Command, zone));
                Assert.Contains(sieve, pack.Objects);
                Assert.False(pack.Objects.Contains(packet));
                Assert.True(pack.Objects.Any(item => item.BlueprintName == "PaleSalt"));
                Assert.True(pack.Objects.Any(item => item.BlueprintName == "SilverSand"));
            }
            finally { ForgePart.Factory = oldForge; }

            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(buyer);
            var savedSieve = loaded.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "HandSieve");
            Assert.AreEqual(sieve.ID, savedSieve.ID);
            Assert.AreSame(loaded, savedSieve.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(savedSieve, savedSieve.GetPart<ScreeningToolPart>()?.ParentEntity);
        }

        [Test]
        public void BuyingTheSieveThenRevisitingAndRestockingNeverMakesAnother()
        {
            var (manager, zone, merchant) = FreshOrrit();
            var shelf = merchant.GetPart<InventoryPart>();
            var sieve = shelf.Objects.Single(item => item.BlueprintName == "HandSieve");
            Assert.True(TradeSystem.BuyFromTrader(Buyer(), merchant, sieve));
            Assert.False(TradeSystem.BuyFromTrader(Buyer(), merchant, sieve));
            var saved = PartRoundTripHelper.RoundTripEntityViaTokenGraph(merchant);
            AssertStock(saved, false, 2, "CampFishTrap");
            manager.UnloadZone(zone.ZoneID);
            Assert.AreSame(zone, manager.GetZone(zone.ZoneID));
            Assert.AreSame(merchant, MorrowfastSceneRuntime.FindOwner(zone, "southwest-craftsperson"));
            AssertStock(merchant, false, 2, "CampFishTrap");

            foreach (var item in shelf.Objects.ToArray()) Assert.True(shelf.RemoveObject(item));
            TraderRestockSystem.RestockZone(zone, 1800);
            AssertStock(merchant, false);
            TraderRestockSystem.RestockZone(zone, 3600);
            AssertStock(merchant, false);
        }

        [TestCase("missing")] [TestCase("weight")] [TestCase("capability")] [TestCase("destroyed")]
        public void AnUnqualifiedSieveIsSkippedWithoutChangingTheMendedTrapOrOrdinaryGoods(string fault)
        {
            var template = factory.Blueprints["HandSieve"];
            if (fault == "missing") Assert.True(factory.Blueprints.Remove("HandSieve"));
            if (fault == "weight") template.Parts["Physics"]["Weight"] = "5";
            if (fault == "capability") Assert.True(template.Parts.Remove("ScreeningTool"));
            if (fault == "destroyed") template.Parts["Destructible"] = new Dictionary<string, string> { ["HP"] = "0" };

            var (_, zone, merchant) = FreshOrrit();
            AssertStock(merchant, false, 2, "CampFishTrap");
            if (fault != "missing") return;

            factory.Blueprints["HandSieve"] = template;
            Assert.True(MorrowfastSceneRuntime.UpgradeCachedZone(zone, factory));
            Assert.AreSame(merchant, MorrowfastSceneRuntime.FindOwner(zone, "southwest-craftsperson"));
            AssertStock(merchant, false, 2, "CampFishTrap");
        }

        [TestCase(false)] [TestCase(true)]
        public void KeepingAnOlderMorrowfastGraphOrAnInvalidTrapTemplateDoesNotGrantOne(bool malformed)
        {
            var legacy = new Zone(MorrowfastSceneRuntime.ZoneID);
            Assert.IsTrue(MorrowfastSceneRuntime.UpgradeCachedZone(legacy, factory));
            AssertStock(MorrowfastSceneRuntime.FindOwner(legacy, "southwest-craftsperson"), false, 2);
            if (malformed)
                factory.Blueprints["CampFishTrap"].Parts["FishTrap"]["Held"] = "1";
            else
                Assert.IsTrue(factory.Blueprints.Remove("CampFishTrap"));
            var zone = new OverworldZoneManager(factory, 64).GetZone(MorrowfastSceneRuntime.ZoneID);
            AssertStock(MorrowfastSceneRuntime.FindOwner(zone, "southwest-craftsperson"), false, 2, "HandSieve");
        }

        [TestCase(false)] [TestCase(true)]
        public void BuyingOutThenRevisitingAfterTheIntervalRefillsTheSameLivingMerchant(bool food)
        {
            var merchant = Make(food); var zone = Put(merchant); var buyer = Buyer();
            BuyEverything(merchant, buyer);
            Assert.IsEmpty(merchant.GetPart<InventoryPart>().Objects);
            TradeSystem.SetDrams(merchant, 0); merchant.SetIntProperty(TraderRestockSystem.LastRestockProp, 100);
            string id = merchant.ID;
            TraderRestockSystem.RestockZone(zone, 401);
            Assert.AreEqual(id, merchant.ID); Assert.AreSame(merchant, zone.GetCell(20, 12).Objects.Single());
            Assert.AreEqual(TraderRestockSystem.DramsFloor, TradeSystem.GetDrams(merchant));
            AssertStock(merchant, food); Assert.AreEqual(401, merchant.GetIntProperty(TraderRestockSystem.LastRestockProp));
            MorrowfastContent.EnsureRegistered(); TraderRestockSystem.RestockZone(zone, 401);
            AssertStock(merchant, food);
        }

        [TestCase(false)] [TestCase(true)]
        public void ExactIntervalDoesNotRefillButNextTurnDoes(bool food)
        {
            var merchant = Make(food); var zone = Put(merchant); BuyEverything(merchant, Buyer());
            merchant.SetIntProperty(TraderRestockSystem.LastRestockProp, 100); TradeSystem.SetDrams(merchant, 0);
            TraderRestockSystem.RestockZone(zone, 400);
            Assert.IsEmpty(merchant.GetPart<InventoryPart>().Objects); Assert.AreEqual(0, TradeSystem.GetDrams(merchant));
            Assert.AreEqual(100, merchant.GetIntProperty(TraderRestockSystem.LastRestockProp));
            TraderRestockSystem.RestockZone(zone, 401); AssertStock(merchant, food);
        }

        [TestCase(false)] [TestCase(true)]
        public void StockAboveTheLowWaterMarkAndRichPurseArePreserved(bool food)
        {
            var merchant = Make(food); var zone = Put(merchant);
            var before = merchant.GetPart<InventoryPart>().Objects.ToArray();
            Assert.GreaterOrEqual(before.Length, TraderRestockSystem.ShelfLowWaterMark);
            TradeSystem.SetDrams(merchant, 700); TraderRestockSystem.RestockZone(zone, 401);
            CollectionAssert.AreEqual(before, merchant.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(700, TradeSystem.GetDrams(merchant));
        }

        [TestCase(false)] [TestCase(true)]
        public void CurrentSaveGraphRetainsDeclarationAndRemainingStockWithoutRefillingOnLoad(bool food)
        {
            var original = Make(food); BuyEverything(original, Buyer());
            original.SetIntProperty(TraderRestockSystem.LastRestockProp, 200); TradeSystem.SetDrams(original, 0);
            var loaded = PartRoundTripHelper.RoundTripEntity(original);
            Assert.IsEmpty(loaded.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(original.GetPart<TraderPart>().StockTable, loaded.GetPart<TraderPart>().StockTable);
            var zone = Put(loaded); TraderRestockSystem.RestockZone(zone, 500);
            Assert.IsEmpty(loaded.GetPart<InventoryPart>().Objects);
            TraderRestockSystem.RestockZone(zone, 501); AssertStock(loaded, food);
        }

        [TestCase(false)] [TestCase(true)]
        public void OrdinaryStillcordAndForgedStockPropertyDoNotBecomeRestockingMerchants(bool forged)
        {
            var person = MorrowfastContent.CreateResident("east-robed-resident", factory);
            Assert.IsNull(person.GetPart<TraderPart>());
            TradeSystem.SetDrams(person, 0);
            if (forged) person.Properties[TraderRestockSystem.ShopStockTableProp] = "MorrowfastProvisionerStock";
            TraderRestockSystem.RestockZone(Put(person), 1000);
            Assert.AreEqual(0, TradeSystem.GetDrams(person)); Assert.IsEmpty(person.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(-1, person.GetIntProperty(TraderRestockSystem.LastRestockProp, -1));
        }

        [Test]
        public void NonVillageTraderWithEmptyDeclarationStillDoesNotQualify()
        {
            var person = factory.CreateEntity("Creature"); person.Tags["Faction"] = "Stillcord";
            person.AddPart(new TraderPart { StockTable = "" }); TradeSystem.SetDrams(person, 0);
            person.Properties[TraderRestockSystem.ShopStockTableProp] = "MorrowfastMenderStock";
            TraderRestockSystem.RestockZone(Put(person), 1000);
            Assert.AreEqual(0, TradeSystem.GetDrams(person)); Assert.IsEmpty(person.GetPart<InventoryPart>().Objects);
        }

        [Test]
        public void LegacyVillagePurseAndExistingDeclaredChoirMerchantRetainTheirEligibility()
        {
            var villager = factory.CreateEntity("Villager");
            // The shipped Villager now inherits Trader. Remove it only in this
            // counterfixture to isolate the retained legacy faction/purse route.
            var declared = villager.GetPart<TraderPart>(); if (declared != null) villager.RemovePart(declared);
            Assert.IsNull(villager.GetPart<TraderPart>());
            TradeSystem.SetDrams(villager, 0); TraderRestockSystem.RestockZone(Put(villager), 1000);
            Assert.AreEqual(TraderRestockSystem.DramsFloor, TradeSystem.GetDrams(villager));
            var choir = factory.CreateEntity("ChoirTendril"); Assert.IsNotEmpty(choir.GetPart<TraderPart>().StockTable);
            foreach (var item in choir.GetPart<InventoryPart>().Objects.ToArray()) choir.GetPart<InventoryPart>().RemoveObject(item);
            TradeSystem.SetDrams(choir, 0); TraderRestockSystem.RestockZone(Put(choir), 1000);
            Assert.AreEqual(TraderRestockSystem.DramsFloor, TradeSystem.GetDrams(choir));
            Assert.IsNotEmpty(choir.GetPart<InventoryPart>().Objects);
        }

        private Entity Make(bool food) => MorrowfastContent.CreateResident(food ? "southern-food-vendor" : "southwest-craftsperson", factory);
        private static Zone Put(Entity person) { var zone = new Zone("Overworld.3.6.0"); Assert.IsTrue(zone.AddEntity(person, 20, 12)); return zone; }
        private Entity Buyer() { var buyer = factory.CreateEntity("Player"); buyer.GetPart<InventoryPart>().MaxWeight = -1; TradeSystem.SetDrams(buyer, 100000); return buyer; }
        private static void BuyEverything(Entity merchant, Entity buyer)
        {
            foreach (var item in merchant.GetPart<InventoryPart>().Objects.ToArray())
                Assert.IsTrue(TradeSystem.BuyFromTrader(buyer, merchant, item), item.BlueprintName);
        }
        private static string[] ExpectedUnits(bool food)
        {
            var names = food ? FoodItems : MenderItems; var counts = food ? FoodCounts : MenderCounts;
            var units = new List<string>(); for (int i = 0; i < names.Length; i++) for (int j = 0; j < counts[i]; j++) units.Add(names[i]);
            return units.ToArray();
        }
        private static void AssertStock(Entity merchant, bool food, int openingGrit = 0, params string[] openingItems)
        {
            var units = new List<string>();
            foreach (var item in merchant.GetPart<InventoryPart>().Objects)
                for (int i = 0, n = item.GetPart<StackerPart>()?.StackCount ?? 1; i < n; i++) units.Add(item.BlueprintName);
            CollectionAssert.AreEquivalent(ExpectedUnits(food).Concat(Enumerable.Repeat("CoarseGrit", openingGrit)).Concat(openingItems), units);
        }
    }
}
