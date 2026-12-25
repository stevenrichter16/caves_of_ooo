using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The two ways quenching stock reaches the workshop -- sold over the counter, or sent
    /// from a fitting by the porter -- filling one finite commission. The fixture is the
    /// played Cinderhold arrangement: Brinna, her porter, and an installed camp box.
    /// </summary>
    public sealed class WorkshopQuenchIntakeTests
    {
        const string Book = "MerchantPickupBook|", Pay = "MerchantPickupPay|", Cancel = "MerchantPickupCancel|";
        Zone zone;
        Entity seller, buyer, worker, box;
        MerchantPickupPart order;
        TurnManager previousClock;
        SettlementManager previousSettlements;
        CavesOfOoo.Data.EntityFactory factory, oldTrader, oldRestock;

        Entity moss, spare;

        [SetUp]
        public void SetUp()
        {
            factory = CinderholdCompositionTests.Factory();
            oldTrader = TraderPart.Factory; oldRestock = TraderRestockSystem.Factory;
            previousClock = TurnManager.Active;
            previousSettlements = SettlementManager.Current;
            _ = new TurnManager();
            zone = new Zone("MerchantQuenchIntakeTest");
            seller = CinderholdCompositionTests.Player();
            seller.ID = "quench-seller";
            seller.AddPart(new PhysicsPart { Solid = true, Takeable = false });
            buyer = factory.CreateEntity("Weaponsmith");
            worker = factory.CreateEntity("CinderholdWorkshopPorter");
            box = factory.CreateEntity("CampBox");
            moss = factory.CreateEntity("FireMoss");
            spare = factory.CreateEntity("SalvagedTimber");
            moss.GetPart<StackerPart>().StackCount = 3;
            Assert.IsTrue(zone.AddEntity(seller, 9, 10));
            Assert.IsTrue(zone.AddEntity(buyer, 10, 10));
            Assert.IsTrue(zone.AddEntity(worker, 12, 10));
            Assert.IsTrue(zone.AddEntity(box, 17, 10));
            order = new MerchantPickupPart
            {
                Worker = worker, MaterialBlueprint = "FireMoss",
                MaterialBlueprintsRaw = WorkshopQuenchStock.AcceptedRaw,
                MaterialName = WorkshopQuenchStock.AcceptedNames,
                MaxUnits = WorkshopQuenchStock.Commission,
            };
            buyer.AddPart(order);
            worker.AddPart(new MerchantPickupCarrierPart { Buyer = buyer });
            if (box.GetPart<InstallablePart>() is not { } installation) box.AddPart(installation = new InstallablePart());
            installation.State = InstallablePart.Installed;
            installation.Mode = InstallablePart.Portable;
            if (box.GetPart<InstallationMarkerPart>() is not { } marker) box.AddPart(marker = new InstallationMarkerPart());
            marker.Origin = CavesOfOoo.Core.HeldFixtureActions.PlayerOrigin;
            marker.InstallationId = "player:" + box.ID;
            box.GetPart<PackableFixturePart>().SetTick = 0;
            box.GetPart<PhysicsPart>().Solid = true;
            box.GetPart<PhysicsPart>().Takeable = false;
            Assert.IsTrue(box.GetPart<ContainerPart>().AddItem(moss));
            Assert.IsTrue(box.GetPart<ContainerPart>().AddItem(spare));
            TradeSystem.SetDrams(seller, 4);
            TradeSystem.SetDrams(buyer, 25);
            TradeSystem.SetDrams(worker, 0);
            foreach (var cell in new[] { zone.GetEntityCell(buyer), zone.GetEntityCell(worker) })
            { cell.IsVisible = true; cell.Explored = true; }
        }

        [TearDown]
        public void TearDown()
        {
            typeof(SettlementManager).GetProperty(nameof(SettlementManager.Current)).SetValue(null, previousSettlements);
            TraderPart.Factory = oldTrader; TraderRestockSystem.Factory = oldRestock;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
        }

        /// <summary>Take the fixture's fire-moss back out, for a test about the other material.</summary>
        void ClearMoss() => Assert.IsTrue(box.GetPart<ContainerPart>().RemoveItem(moss));

        Entity InBox(string blueprint, int units = 1)
        {
            var item = factory.CreateEntity(blueprint);
            if (units > 1) item.GetPart<StackerPart>().StackCount = units;
            Assert.IsTrue(box.GetPart<ContainerPart>().AddItem(item));
            return item;
        }
        Entity Carried(string blueprint, int units = 1)
        {
            seller.GetPart<InventoryPart>().MaxWeight = 1000;
            var item = factory.CreateEntity(blueprint);
            if (units > 1) item.GetPart<StackerPart>().StackCount = units;
            Assert.IsTrue(seller.GetPart<InventoryPart>().AddObject(item));
            return item;
        }
        InventoryAction[] Rows(Entity target, string prefix) =>
            CavesOfOoo.Core.WorldInteractionSystem.GatherCellActions(target, zone.GetEntityCell(target), seller)
                .Where(row => row.Command?.StartsWith(prefix, StringComparison.Ordinal) == true).ToArray();
        InventoryAction Row(Entity target, string prefix) => Rows(target, prefix).Single();
        string lastRefusal = "";
        bool Act(Entity target, string command)
        {
            var result = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(target, command), seller, zone);
            lastRefusal = result.Success ? "" : $"{result.ErrorCode}/{result.FailurePhase}: {result.ErrorMessage}";
            return result.Success;
        }
        void Do(Entity target, string command) => Assert.IsTrue(Act(target, command), lastRefusal);
        void WalkUntil(MerchantPickupPhase phase, int maxActions = 48)
        {
            for (int step = 0; order.Phase != phase && step < maxActions; step++) AIBoredEvent.Check(worker);
            Assert.That(order.Phase, Is.EqualTo(phase));
        }
        void ReloadZone()
        {
            var world = OverworldZoneManager.CreateDetached(factory, 65);
            world.ReplaceLoadedState(new Dictionary<string, Zone> { [zone.ZoneID] = zone }, zone.ZoneID,
                new Dictionary<string, List<ZoneConnection>>());
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            SaveGraphSerializer.SaveOverworldZoneManager(world, writer);
            writer.WriteQueuedEntityBodies();
            stream.Position = 0;
            var reader = new SaveReader(stream, factory);
            zone = SaveGraphSerializer.LoadOverworldZoneManager(reader).ActiveZone;
            reader.ReadEntityBodies();
            zone.RebuildEntityCellsFromCells();
            var entities = zone.GetAllEntities().ToDictionary(e => e.ID);
            seller = entities[seller.ID];
            buyer = entities[buyer.ID];
            worker = entities[worker.ID];
            box = entities[box.ID];
            order = buyer.GetPart<MerchantPickupPart>();
            Assert.AreSame(worker, order.Worker);
            Assert.AreSame(buyer, worker.GetPart<MerchantPickupCarrierPart>().Buyer);
        }

        static int Units(Entity holder, string blueprint) =>
            holder.GetPart<InventoryPart>().Objects.Where(x => x?.BlueprintName == blueprint).Sum(BarterDeal.Units);
        /// <summary>The reason a blocked row gives, by its disabled code.</summary>
        string Blocked(string code) =>
            CavesOfOoo.Core.WorldInteractionSystem.GatherCellActions(buyer, zone.GetEntityCell(buyer), seller)
                .FirstOrDefault(row => row.DisabledCode == code)?.DisabledReason ?? "";

        // ══════════════════ the fitting takes the second material ══════════════════

        [TestCase(65)]
        [TestCase(499089555)]
        public void AskForPickupFromTheActualLoadingVerge(int seed)
        {
            var manager = OverworldZoneManager.CreateDetached(factory, seed, true);
            var town = manager.GetZone(CinderholdCompositionTests.Id);
            manager.SetActiveZone(town);
            var shop = town.GetReadOnlyEntities().Single(e => e.BlueprintName == "Weaponsmith");
            var pickup = shop.GetPart<MerchantPickupPart>();
            var person = CinderholdCompositionTests.Player();
            person.ID = "workshop-visitor";
            person.AddPart(new PhysicsPart { Solid = true, Takeable = false });
            var crate = factory.CreateEntity("CampBox");
            var stock = factory.CreateEntity("FireMoss");
            Assert.True(crate.GetPart<ContainerPart>().AddItem(stock));
            Assert.True(person.GetPart<InventoryPart>().AddObject(crate));
            var stand = TradePosts.Stances(shop).First(p => LocalPorterPart.ClearStep(person, town, town.GetCell(p.X, p.Y)));
            Assert.True(town.AddEntity(person, stand.X, stand.Y));
            var counter = town.GetEntityCell(shop);
            counter.IsVisible = counter.Explored = true;
            var target = CinderholdLoadingVerge.CellIn(town);
            Assert.True(CinderholdLoadingVerge.IsMarked(target));
            InventoryAction[] Offers() => WorldInteractionSystem.GatherCellActions(shop, counter, person).ToArray();
            string Why() => Offers().FirstOrDefault(x => x.DisabledCode == "merchant-pickup-not-ready")?.DisabledReason;
            var porter = pickup.Worker;
            Assert.That(Why(), Does.Contain("Set down").And.Contain("southwest corner"));
            Assert.That(pickup.QuenchPickupGreeting(town), Does.Contain("southwest corner"));
            Assert.False(Offers().Any(r => r.Command?.StartsWith(Book) == true));
            Assert.True(person.GetPart<InventoryPart>().RemoveObject(crate));
            Assert.True(town.AddEntity(crate, stand.X, stand.Y));
            Assert.That(Why(), Does.Contain("Set down").And.Contain("southwest corner"));
            var cover = factory.CreateEntity("SandstoneWall");
            Assert.True(town.AddEntity(cover, target.X, target.Y));
            Assert.False(CinderholdLoadingVerge.IsMarked(target));
            Assert.That(Why(), Does.Not.Contain("southwest corner"));
            Assert.That(pickup.QuenchPickupGreeting(town), Does.Not.Contain("southwest corner"));
            town.RemoveEntity(cover);
            Assert.False(Offers().Any(r => r.Command?.StartsWith(Book) == true));
            town.RemoveEntity(crate);
            Assert.True(person.GetPart<InventoryPart>().AddObject(crate));
            Assert.True(town.MoveEntity(person, 34, 14));
            target.IsVisible = target.Explored = true;
            var grass = target.Objects.Single(e => e.BlueprintName == "Grass");
            var row = WorldInteractionSystem.GatherCellActions(grass, target, person)
                .Single(r => r.Name == "SetDownFixture" && r.Via == crate);
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(crate, row.Command), person, town).Success);
            Assert.True(town.MoveEntity(person, stand.X, stand.Y));
            var request = Offers().FirstOrDefault(r => r.Command?.StartsWith(Book) == true);
            Assert.NotNull(request, Why());
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(shop, request.Command), person, town).Success);
            Assert.AreSame(stock, pickup.Cargo);
            for (int n = 0; n < 96 && pickup.Phase != MerchantPickupPhase.Delivered; n++)
                AIBoredEvent.Check(porter);
            Assert.AreEqual(MerchantPickupPhase.Delivered, pickup.Phase);
            Assert.AreSame(shop, stock.GetPart<PhysicsPart>().InInventory);
            int pay = pickup.Payout;
            int before = TradeSystem.GetDrams(person);
            Assert.Greater(pay, 0);
            var collect = Offers().Single(r => r.Command?.StartsWith(Pay) == true);
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(shop, collect.Command), person, town).Success);
            Assert.AreEqual(before + pay, TradeSystem.GetDrams(person));
            Assert.False(Offers().Any(r => r.Command?.StartsWith(Pay) == true));
        }

        [Test]
        public void ABoxAlreadySetDownNeedsStockOrAccess()
        {
            const string reason = "merchant-pickup-not-ready";
            ClearMoss();
            var store = box.GetPart<ContainerPart>();
            Assert.That(Blocked(reason), Does.Contain("stack").And.Not.Contain("Set down"));
            store.Locked = true;
            Assert.That(Blocked(reason), Does.Contain("access").And.Not.Contain("Set down"));
            store.Locked = false;
            Assert.True(store.AddItem(moss));
            Assert.NotNull(Row(buyer, Book));
        }

        [Test]
        public void NoPorterOrNoFundsAreDifferentFromAnEmptyBox()
        {
            const string reason = "merchant-pickup-not-ready";
            Assert.NotNull(Row(buyer, Book));

            TradeSystem.SetDrams(buyer, 0);
            Assert.That(Blocked(reason), Does.Contain("fare").And.Not.Contain("Set down"));
            TradeSystem.SetDrams(buyer, 25);
            Assert.NotNull(Row(buyer, Book));

            var next = new Zone("other");
            Assert.True(zone.TryTransferEntityTo(worker, next, 12, 10));
            Assert.That(Blocked(reason), Does.Contain("porter").And.Contain("same area"));
            Assert.AreEqual("", order.QuenchPickupGreeting(zone));
            Assert.True(next.TryTransferEntityTo(worker, zone, 12, 10));

            Assert.True(zone.TryTransferEntityTo(box, next, 17, 10));
            Assert.That(Blocked(reason), Does.Contain("Set down").And.Contain("this area")
                .And.Not.Contain("southwest corner"));
            Assert.IsEmpty(Rows(buyer, Book));
            Assert.That(Blocked(reason), Does.Contain("3 units"));
            Assert.True(TradeSystem.SellToTrader(seller, buyer, Carried("SparkRoot")));
            Assert.That(Blocked(reason), Does.Contain("2 units"));
            Assert.True(TradeSystem.SellToTrader(seller, buyer, Carried("SparkRoot")));
            Assert.That(Blocked(reason), Does.Contain("1 unit").And.Not.Contain("1 units"));
        }

        [Test]
        public void TheWorkshopDirectsOreToTheCounterAndReservesOnlyTheBoxedQuench()
        {
            var ore = InBox("ChoirIron");
            ClearMoss();
            Assert.That(Blocked("merchant-pickup-not-ready"), Does.Contain("choir-iron ore").And.Contain("counter"));
            Assert.IsEmpty(Rows(buyer, "MerchantPickupBook|"));
            Assert.AreEqual(0, order.Escrow);

            InBox("FrostLichen");
            Do(buyer, Row(buyer, "MerchantPickupBook|").Command);
            Assert.AreEqual("FrostLichen", order.Cargo.BlueprintName);
            Assert.Contains(ore, box.GetPart<ContainerPart>().Contents);
            Assert.IsFalse(LocalPorterReservationPart.Blocks(ore));
        }

        [TestCase(null)]
        [TestCase("FireMoss,FrostLichen")]
        public void ExistingWorkshopBooksNewMaterialsWithoutRegeneratingTown(string savedMaterials)
        {
            order.MaterialBlueprintsRaw = savedMaterials;
            order.MaterialName = "fire-moss";
            ClearMoss();
            InBox("SparkRoot");
            ReloadZone();
            Assert.AreEqual(WorkshopQuenchStock.AcceptedNames, order.MaterialName);
            var offer = Row(buyer, Book);
            Assert.That(offer.Display, Does.Contain("spark-root"));
            Do(buyer, offer.Command);
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.AreEqual(1, Units(buyer, "SparkRoot"));
        }

        [Test]
        public void FrostLichenGoesFromTheBoxToTheShelfTheSameWayFireMossDoes()
        {
            ClearMoss();
            InBox("FrostLichen", 2);
            var quote = Row(buyer, Book);
            Assert.That(quote.Display, Does.Contain("2 frost lichen"));
            Do(buyer, quote.Command);
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.AreEqual(2, Units(buyer, "FrostLichen"));
            Assert.AreEqual(2, WorkshopQuenchStock.Held(buyer));
            Do(buyer, Row(buyer, Pay).Command);
            Assert.That(TradeSystem.GetDrams(seller), Is.GreaterThan(4));
        }

        [Test]
        public void CargoIsCountedByItsUnitsWhenSheReceivesIt()
        {
            ClearMoss();
            InBox("FrostLichen", 3);
            Do(buyer, Row(buyer, Book).Command);
            Assert.AreEqual(3, WorkshopQuenchStock.InTransit(buyer),
                "a lot already on the road was not counted against the commission");
            Assert.Zero(WorkshopQuenchStock.Room(buyer));
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.AreEqual(3, WorkshopQuenchStock.Held(buyer));
            Assert.Zero(WorkshopQuenchStock.InTransit(buyer));
            Assert.Zero(WorkshopQuenchStock.Room(buyer));
        }

        [Test]
        public void EitherMaterialFillsTheSameFiniteOrder()
        {
            ClearMoss();
            Assert.IsTrue(TradeSystem.SellToTrader(seller, buyer, Carried("FireMoss", 2)));
            Assert.AreEqual(1, WorkshopQuenchStock.Room(buyer));
            InBox("FrostLichen", 1);
            Do(buyer, Row(buyer, Book).Command);
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.AreEqual(3, WorkshopQuenchStock.Held(buyer));
            Assert.AreEqual(2, Units(buyer, "FireMoss"));
            Assert.AreEqual(1, Units(buyer, "FrostLichen"));
        }

        [Test]
        public void ABookingBeyondWhatSheCanUseIsRefusedAndSaysWhy()
        {
            ClearMoss();
            Assert.IsTrue(TradeSystem.SellToTrader(seller, buyer, Carried("FireMoss", 3)));
            Assert.Zero(WorkshopQuenchStock.Room(buyer));
            InBox("FrostLichen", 1);
            Assert.IsEmpty(Rows(buyer, Book));
            Assert.That(Blocked("merchant-pickup-full"), Does.Contain("3 units").And.Contain("sell at the counter"));
        }

        [TestCase(false)] [TestCase(true)]
        public void UnusableShelfStockLeavesRoomForARealCommission(bool noTrade)
        {
            var spoiled = factory.CreateEntity("FrostLichen");
            spoiled.GetPart<StackerPart>().StackCount = 3;
            if (noTrade) spoiled.SetTag("NoTrade");
            else spoiled.GetPart<ReagentPart>().PropertiesRaw = "cold:2, heat:2";
            Assert.True(buyer.GetPart<InventoryPart>().AddObject(spoiled));
            Assert.Zero(WorkshopQuenchStock.Held(buyer));
            Assert.AreEqual(WorkshopQuenchStock.Commission, WorkshopQuenchStock.Room(buyer));
            Do(buyer, Row(buyer, Book).Command);
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.AreEqual(3, WorkshopQuenchStock.Held(buyer));
            Assert.AreEqual(3, Units(buyer, "FrostLichen"), "unsuitable stock remains on the shelf");
        }

        [Test]
        public void AChangedReagentCannotBookTheOldQuenchQuoteOrHideAGoodLot()
        {
            ClearMoss();
            var spoiled = InBox("FrostLichen", 1);
            string quote = Row(buyer, Book).Command;
            int purse = TradeSystem.GetDrams(buyer);
            spoiled.GetPart<ReagentPart>().PropertiesRaw = "cold:2, heat:2";
            Assert.False(Act(buyer, quote));
            Assert.IsEmpty(Rows(buyer, Book));
            Assert.AreEqual(purse, TradeSystem.GetDrams(buyer));
            Assert.AreEqual(MerchantPickupPhase.Ready, order.Phase);
            var sound = InBox("FrostLichen", 2);
            Assert.AreNotSame(sound, spoiled);
            Assert.Zero(spoiled.GetPart<StackerPart>().MergeFrom(sound), "moving a good unit must preserve both reagents");
            Do(buyer, Row(buyer, Book).Command);
            Assert.AreSame(sound, order.Cargo);
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.True(box.GetPart<ContainerPart>().Contents.Contains(spoiled));
            Assert.AreEqual(2, WorkshopQuenchStock.Held(buyer));
        }

        [Test]
        public void OrdinaryReagentsStillStackWhenTheirPropertiesAndHintsAgree()
        {
            ClearMoss();
            var first = InBox("FrostLichen", 1);
            InBox("FrostLichen", 2);
            Assert.AreEqual(3, BarterDeal.Units(first));
            var split = first.GetPart<StackerPart>().SplitStack(1);
            Assert.NotNull(split);
            Assert.AreEqual(WorkshopQuenchStock.MaterialOf(first), WorkshopQuenchStock.MaterialOf(split));
            Assert.AreEqual(1, first.GetPart<StackerPart>().MergeFrom(split));
        }

        [Test]
        public void BoxOfferHonorsFreeCarryWeightAndRejectsAChangedRemainder()
        {
            var pack = worker.GetPart<InventoryPart>();
            pack.MaxWeight = pack.GetCarriedWeight() + HandlingService.GetWeight(moss);
            var first = Row(buyer, Book);
            Assert.That(first.Display, Does.Contain("1 fire-moss").And.Contain("leave 2"));
            moss.GetPart<StackerPart>().StackCount = 5;
            Assert.IsFalse(Act(buyer, first.Command));
            Assert.Zero(order.Escrow);
            var updated = Row(buyer, Book);
            Assert.That(updated.Display, Does.Contain("1 fire-moss").And.Contain("leave 4"));
            Do(buyer, updated.Command);
            WalkUntil(MerchantPickupPhase.Carrying);
            Assert.AreEqual(1, Units(worker, "FireMoss"));
            Assert.AreEqual(4, BarterDeal.Units(moss));
        }

        [TestCase("deliver")]
        [TestCase("cancel")]
        [TestCase("daily")]
        public void PorterTakesOnlyTheAgreedShareOfAFullBox(string outcome)
        {
            Assert.IsTrue(TradeSystem.SellToTrader(seller, buyer, Carried("FireMoss", 2)));
            box.GetPart<ContainerPart>().MaxItems = box.GetPart<ContainerPart>().Contents.Count;
            if (outcome == "daily")
            {
                Do(buyer, Row(buyer, "MerchantPickupSchedule|").Command);
                TurnManager.Active.AdvanceClock(order.NextCollectionTick - WorldClock.CurrentTick);
                AIBoredEvent.Check(worker);
            }
            else
            {
                var offer = Row(buyer, Book);
                Assert.That(offer.Display, Does.Contain("1 fire-moss").And.Contain("leave 2"));
                Do(buyer, offer.Command);
            }
            Assert.AreEqual(MerchantPickupPhase.Collecting, order.Phase);
            Assert.AreEqual(1, order.Units);
            Assert.AreEqual(3, BarterDeal.Units(moss), "nothing leaves before the porter arrives");
            int price = order.Price;
            ReloadZone();
            var stock = box.GetPart<ContainerPart>().Contents.Single(item => item.BlueprintName == "FireMoss");
            if (outcome == "cancel")
            {
                Do(buyer, Row(buyer, Cancel).Command);
                Assert.AreEqual(3, BarterDeal.Units(stock));
                Assert.IsFalse(LocalPorterReservationPart.Blocks(stock));
                Assert.Zero(order.Escrow);
                Assert.Zero(order.Payout);
                return;
            }
            WalkUntil(MerchantPickupPhase.Carrying);
            Assert.AreEqual(2, BarterDeal.Units(stock));
            Assert.That(box.GetPart<ContainerPart>().Contents, Does.Contain(stock));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(stock));
            Assert.AreEqual(1, Units(worker, "FireMoss"));
            ReloadZone();
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.AreEqual(3, Units(buyer, "FireMoss"));
            Assert.Zero(Units(worker, "FireMoss"));
            int before = TradeSystem.GetDrams(seller);
            var pay = Row(buyer, Pay).Command;
            Do(buyer, pay);
            Assert.AreEqual(before + price, TradeSystem.GetDrams(seller));
            Assert.IsFalse(Act(buyer, pay));
        }

        [Test]
        public void ABookingWithinWhatIsLeftIsStillTaken()
        {
            ClearMoss();
            Assert.IsTrue(TradeSystem.SellToTrader(seller, buyer, Carried("FireMoss", 2)));
            InBox("FrostLichen", 1);
            Do(buyer, Row(buyer, Book).Command);
            Assert.AreEqual(MerchantPickupPhase.Collecting, order.Phase);
        }

        [Test]
        public void PlayerChoosesThePhysicalLotInAMixedWorkshopBox()
        {
            var frost = InBox("FrostLichen", 1);
            var offers = Rows(buyer, Book);
            Assert.That(offers.Length, Is.EqualTo(2));
            var frostOffer = offers.Single(offer => offer.Display.Contains("frost lichen"));
            var fireOffer = offers.Single(offer => offer.Display.Contains("fire-moss"));
            Do(buyer, frostOffer.Command);
            Assert.IsFalse(Act(buyer, fireOffer.Command));
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.That(buyer.GetPart<InventoryPart>().Objects, Does.Contain(frost));
            CollectionAssert.Contains(box.GetPart<ContainerPart>().Contents, moss);
            CollectionAssert.Contains(box.GetPart<ContainerPart>().Contents, spare);
            Assert.AreEqual(3, BarterDeal.Units(moss));
        }

        [Test]
        public void DailyWorkshopOrderWaitsForTheAgreedMaterialAfterContinue()
        {
            var frost = InBox("FrostLichen", 1);
            var offers = Rows(buyer, "MerchantPickupSchedule|");
            var frostOffer = offers.Single(offer => offer.Display.Contains("frost lichen"));
            Do(buyer, frostOffer.Command);
            Assert.IsTrue(box.GetPart<ContainerPart>().RemoveItem(frost));
            ReloadZone();
            TurnManager.Active.AdvanceClock(order.NextCollectionTick - WorldClock.CurrentTick);
            AIBoredEvent.Check(worker);
            Assert.AreEqual(MerchantPickupPhase.Ready, order.Phase);
            Assert.That(order.ScheduleNote, Does.Contain("frost lichen"));
            Assert.Zero(order.Escrow);
            var newFrost = InBox("FrostLichen");
            TurnManager.Active.AdvanceClock(order.NextScheduleCheck - WorldClock.CurrentTick);
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.That(buyer.GetPart<InventoryPart>().Objects, Does.Contain(newFrost));
            Assert.Zero(Units(buyer, "FireMoss"));
        }

        // ══════════════════ a lot already on the road ══════════════════

        [Test]
        public void AnAgreedFareIsStillPaidWhenTheSellerFillsTheOrderByHand()
        {
            ClearMoss();
            TradeSystem.SetDrams(buyer, 400);
            InBox("FrostLichen", 2);
            Do(buyer, Row(buyer, Book).Command);
            int agreed = order.Price + order.Fare;
            Assert.AreEqual(agreed, order.Escrow);
            // The traveller walks back to the shop and sells her three by hand while the
            // porter is still on the road with the lot she already agreed to buy.
            Assert.IsTrue(TradeSystem.SellToTrader(seller, buyer, Carried("FireMoss", 3)));
            Assert.Zero(WorkshopQuenchStock.Room(buyer));
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.AreEqual(2, Units(buyer, "FrostLichen"), "the agreed lot was refused at the door");
            Assert.AreEqual(5, WorkshopQuenchStock.Held(buyer));
            int before = TradeSystem.GetDrams(seller);
            Do(buyer, Row(buyer, Pay).Command);
            Assert.That(TradeSystem.GetDrams(seller), Is.GreaterThan(before),
                "the fare and price she had already agreed to were not honoured");
            Assert.Zero(order.Escrow);
        }

        [Test]
        public void AnInterruptedDeliveryLeavesTheCommissionExactlyWhereItWas()
        {
            ClearMoss();
            var lichen = InBox("FrostLichen", 3);
            Do(buyer, Row(buyer, Book).Command);
            Assert.Zero(WorkshopQuenchStock.Room(buyer));
            Do(buyer, Row(buyer, Cancel).Command);
            Assert.Zero(WorkshopQuenchStock.Held(buyer));
            Assert.Zero(WorkshopQuenchStock.InTransit(buyer));
            Assert.AreEqual(3, WorkshopQuenchStock.Room(buyer));
            Assert.Zero(order.Escrow);
            Assert.AreEqual(3, BarterDeal.Units(lichen));
            Assert.IsFalse(LocalPorterReservationPart.Blocks(lichen));
            // And the refused trip can simply be booked again.
            Do(buyer, Row(buyer, Book).Command);
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.AreEqual(3, WorkshopQuenchStock.Held(buyer));
        }

        [Test]
        public void CargoInTransitStillCountsOnceAfterContinue()
        {
            ClearMoss();
            InBox("FrostLichen", 2);
            Do(buyer, Row(buyer, Book).Command);
            WalkUntil(MerchantPickupPhase.Carrying);
            Assert.AreEqual(2, WorkshopQuenchStock.InTransit(buyer));
            string cargoID = order.Cargo.ID;
            var originalWorker = worker;
            int payout = order.Price;
            ReloadZone();
            Assert.AreNotSame(originalWorker, worker);
            Assert.AreEqual(MerchantPickupPhase.Carrying, order.Phase);
            Assert.AreEqual(cargoID, order.Cargo.ID);
            Assert.AreEqual(2, WorkshopQuenchStock.InTransit(buyer));
            Assert.AreEqual(2, Units(worker, "FrostLichen"));
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.Zero(Units(worker, "FrostLichen"));
            Assert.AreEqual(2, Units(buyer, "FrostLichen"));
            Assert.Zero(WorkshopQuenchStock.InTransit(buyer));
            int beforePay = TradeSystem.GetDrams(seller);
            var pay = Row(buyer, Pay).Command;
            Do(buyer, pay);
            Assert.AreEqual(beforePay + payout, TradeSystem.GetDrams(seller));
            Assert.IsFalse(Act(buyer, pay));
            Assert.AreEqual(beforePay + payout, TradeSystem.GetDrams(seller));
        }

        // ══════════════════ the whole trip, to the blade ══════════════════

        [TestCase(false)]
        [TestCase(true)]
        public void StandingOrderMakesADueBladeBeforeRecheckingTheBox(bool shopOpen)
        {
            zone.ZoneID = "Overworld.14.9.0";
            TraderRestockSystem.Factory = factory;
            Assert.IsTrue(MerchantStockService.Reconcile(buyer, zone, WorldClock.CurrentTick));
            var state = buyer.GetPart<MerchantStockPart>();
            int previous = state.Generation;
            var lichen = factory.CreateEntity("FrostLichen");
            lichen.GetPart<StackerPart>().StackCount = WorkshopQuenchStock.Commission;
            Assert.IsTrue(buyer.GetPart<InventoryPart>().AddObject(lichen));
            Do(buyer, Row(buyer, "MerchantPickupSchedule|").Command);
            TurnManager.Active.AdvanceClock(order.NextCollectionTick - WorldClock.CurrentTick);

            using (shopOpen ? MerchantStockService.BeginView(buyer) : null)
                AIBoredEvent.Check(worker);
            if (shopOpen)
            {
                Assert.AreEqual(previous, state.Generation);
                Assert.AreEqual(3, Units(buyer, "FrostLichen"));
                Assert.AreEqual(MerchantPickupPhase.Ready, order.Phase);
                TurnManager.Active.AdvanceClock(order.NextScheduleCheck - WorldClock.CurrentTick);
                AIBoredEvent.Check(worker);
            }

            Assert.AreEqual(previous + 1, state.Generation, "The loaded workshop can finish its daily blade without a trade visit.");
            Assert.That(state.Specials.Single(i => i.HasPart<WeaponTemperPart>()).GetDisplayName(), Does.Contain("frost-quenched"));
            Assert.AreEqual(2, Units(buyer, "FrostLichen"));
            Assert.AreEqual(1, order.Units, "Book only the room opened by this one blade.");
            WalkUntil(MerchantPickupPhase.Delivered);
            Assert.AreEqual(2, moss.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(3, WorkshopQuenchStock.Held(buyer));
            Assert.AreEqual(previous + 1, state.Generation);
            Assert.Greater(order.Payout, 0);
        }

        [Test]
        public void ADeliveredLichenBecomesTheNextLotsFrostQuenchedSword()
        {
            string id = zone.ZoneID;
            zone.ZoneID = "Overworld.14.9.0";
            TraderPart.Factory = null; TraderRestockSystem.Factory = factory;
            try
            {
                Assert.IsTrue(MerchantStockService.Reconcile(buyer, zone, 10));
                ClearMoss();
                InBox("FrostLichen", 1);
                Do(buyer, Row(buyer, Book).Command);
                WalkUntil(MerchantPickupPhase.Delivered);
                Do(buyer, Row(buyer, Pay).Command);
                Assert.That(MerchantStockService.Describe(buyer), Does.Contain("frost lichen"));
                Assert.IsTrue(MerchantStockService.Reconcile(buyer, zone, 10 + WorldClock.DayLengthTicks));
                var sword = buyer.GetPart<MerchantStockPart>().Specials.Single(x => x.HasPart<WeaponTemperPart>());
                Assert.That(sword.GetDisplayName(), Does.Contain("frost-quenched"));
                Assert.That(sword.GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Frozen,"));
                Assert.Zero(Units(buyer, "FrostLichen"));
                Assert.AreEqual(3, WorkshopQuenchStock.Room(buyer));
            }
            finally { zone.ZoneID = id; }
        }
    }
}
