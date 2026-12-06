using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class MorrowfastContentWorldTests
    {
        private const string WestBankPostId = "morrowfast-west-bank-produce";
        private const string WestBankSale = "WestBankSellHearthbulb";
        private const string WestBankCourierId = "morrowfast-owner:west-bank-courier";
        private EntityFactory factory;
        private OverworldZoneManager manager;
        private Zone zone, previousZone;
        private Entity player, previousPlayer;
        private StoryletPart previousStorylets;
        private TurnManager previousClock;
        [SetUp] public void Setup()
        {
            previousZone = SettlementRuntime.ActiveZone; previousPlayer = StoryletPart.LocalPlayer; previousStorylets = StoryletPart.Current;
            previousClock = TurnManager.Active;
            factory = MorrowfastTestWorld.Factory(); manager = new OverworldZoneManager(factory, 64); zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            player = MorrowfastTestWorld.Actor(factory, zone);
            SettlementRuntime.ActiveZone = zone; StoryletPart.LocalPlayer = player; StoryletPart.Current = new StoryletPart();
            MorrowfastTestWorld.OpenAllDoors(zone, player);
        }
        [TearDown] public void TearDown()
        {
            SettlementRuntime.ActiveZone = previousZone; StoryletPart.LocalPlayer = previousPlayer; StoryletPart.Current = previousStorylets;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock);
            ConversationManager.EndConversation();
        }
        private Entity Approach(string id)
        {
            var target = MorrowfastSceneRuntime.FindOwner(zone, id); var p = MorrowfastTestWorld.Approach(zone, player, target);
            Assert.IsTrue(zone.MoveEntity(player, p.x, p.y)); return target;
        }
        private bool Talk(string id, string action) => MorrowfastQuests.TryConversation(Approach(id), player, action);
        private bool Act(string id, string action, out int energy) => MorrowfastQuests.TryWorldAction(Approach(id), player, zone, action, out energy);
        private int Units(string bp) => player.GetPart<InventoryPart>().Objects.Where(i => i.BlueprintName == bp).Sum(i => i.GetPart<StackerPart>()?.StackCount ?? 1);

        private Entity ApproachWestBankPost()
        {
            manager.SetActiveZone(zone);
            var receiver = zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == WestBankPostId);
            Assert.That(receiver, Is.Not.Null, "The authored west-bank buying post should exist in ordinary Morrowfast.");
            Assert.That(zone.GetEntityPosition(receiver), Is.EqualTo((22, 14)));
            var stance = zone.GetCell(21, 14);
            Assert.That(stance.BlocksMovement(player), Is.False);
            Assert.IsTrue(zone.MoveEntity(player, stance.X, stance.Y));
            var post = zone.GetEntityCell(receiver);
            post.IsVisible = post.Explored = true;
            return receiver;
        }

        private InventoryAction WestBankOffer(Entity receiver) => WorldInteractionSystem
            .GatherCellActions(receiver, zone.GetEntityCell(receiver), player)
            .SingleOrDefault(row => row.Name == WestBankSale && !row.IsDisabled);

        private Entity ApproachWestBankCourier()
        {
            var courier = zone.GetReadOnlyEntities().SingleOrDefault(e => e.ID == WestBankCourierId);
            Assert.That(courier, Is.Not.Null, "Ordinary Morrowfast should contain the west-bank courier.");
            Assert.That(zone.GetEntityPosition(courier), Is.EqualTo((16, 14)));
            Assert.That(zone.MoveEntity(player, 15, 14), Is.True);
            var cell = zone.GetEntityCell(courier);
            cell.Explored = cell.IsVisible = true;
            return courier;
        }

        private InventoryAction CourierOffer(Entity courier, bool reclaim = false) => WorldInteractionSystem
            .GatherCellActions(courier, zone.GetEntityCell(courier), player)
            .SingleOrDefault(row => !row.IsDisabled && (reclaim ? row.Name == "WestBankReclaimHearthbulb"
                : row.Name == "WestBankSendHearthbulb" || row.Command?.StartsWith("WestBankProduceSend:", StringComparison.Ordinal) == true));

        private bool ChooseAt(Entity target, InventoryAction action) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(action.Via ?? target, action.Command), player, zone).Success;

        private Entity CarryWestBankCrop(string blueprint, int quantity = 1)
        {
            var crop = factory.CreateEntity(blueprint);
            if (quantity > 1) crop.GetPart<StackerPart>().StackCount = quantity;
            Assert.That(player.GetPart<InventoryPart>().AddObject(crop), Is.True);
            return crop;
        }

        private static Entity CourierBulb(Entity courier) => courier.GetPart<InventoryPart>().Objects
            .SingleOrDefault(item => item.BlueprintName == "Hearthbulb");

        private sealed class WestBankReceiptObserver : Part
        {
            public string Command;
            public Action Observe;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command") == Command) Observe();
                return true;
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void WestBankSalePaysOnceAndKeepsOnePhysicalRawHearthbulb(int quantity)
        {
            var receiver = ApproachWestBankPost();
            var pack = player.GetPart<InventoryPart>();
            var raw = factory.CreateEntity("Hearthbulb");
            raw.GetPart<StackerPart>().StackCount = quantity;
            Assert.IsTrue(pack.AddObject(raw));
            TradeSystem.SetDrams(player, 50);

            var offer = WestBankOffer(receiver);
            Assert.That(offer, Is.Not.Null);
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));
            Assert.That(Units("Hearthbulb"), Is.EqualTo(quantity));
            bool noticedCommittedSale = false;
            player.AddPart(new WestBankReceiptObserver
            {
                Command = offer.Command,
                Observe = () => noticedCommittedSale = TradeSystem.GetDrams(player) == 58
                    && receiver.GetPart<InventoryPart>().Objects.Count == 1 && Units("Hearthbulb") == quantity - 1
            });
            var sale = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(receiver, offer.Command), player, zone);
            Assert.IsTrue(sale.Success, sale.ErrorMessage);

            Assert.True(noticedCommittedSale, "Inventory observers should see the finished payment and receipt.");
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(58));
            Assert.That(Units("Hearthbulb"), Is.EqualTo(quantity - 1));
            var receiverPack = receiver.GetPart<InventoryPart>();
            Assert.That(receiverPack, Is.Not.Null);
            var purchased = receiverPack.Objects.Single();
            Assert.That(purchased.BlueprintName, Is.EqualTo("Hearthbulb"));
            Assert.That(purchased.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(purchased.GetPart<PhysicsPart>().InInventory, Is.SameAs(receiver));
            Assert.That(zone.GetEntityCell(purchased), Is.Null);
            Assert.That(pack.Objects.Any(item => item.ID == purchased.ID), Is.False);
            if (quantity == 1) Assert.That(purchased, Is.SameAs(raw));

            Assert.That(WestBankOffer(receiver), Is.Null);
            Assert.IsFalse(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(receiver, offer.Command), player, zone).Success);
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(58));
            Assert.That(Units("Hearthbulb"), Is.EqualTo(quantity - 1));
            Assert.That(receiverPack.Objects.Single(), Is.SameAs(purchased));

            Assert.IsTrue(MorrowfastSceneRuntime.UpgradeCachedZone(zone, factory));
            Assert.That(zone.GetReadOnlyEntities().Single(e => e.ID == WestBankPostId), Is.SameAs(receiver));
            Assert.That(receiver.GetPart<InventoryPart>().Objects.Single(), Is.SameAs(purchased));
            Assert.That(WestBankOffer(receiver), Is.Null);
        }

        [TestCase("CandyCarrot")]
        [TestCase("RoastedHearthbulb")]
        [TestCase("HearthbulbSeed")]
        public void WestBankSaleRefusesOtherProduceCookedBulbsAndSeed(string blueprint)
        {
            var receiver = ApproachWestBankPost();
            var pack = player.GetPart<InventoryPart>();
            var raw = factory.CreateEntity("Hearthbulb");
            Assert.IsTrue(pack.AddObject(raw));
            TradeSystem.SetDrams(player, 50);
            var offer = WestBankOffer(receiver);
            Assert.That(offer, Is.Not.Null);

            Assert.IsTrue(pack.RemoveObject(raw));
            var incompatible = factory.CreateEntity(blueprint);
            Assert.IsTrue(pack.AddObject(incompatible));
            Assert.That(WestBankOffer(receiver), Is.Null);
            Assert.IsFalse(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(receiver, offer.Command), player, zone).Success);

            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));
            Assert.That(Units(blueprint), Is.EqualTo(1));
            Assert.That(incompatible.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
            Assert.That(receiver.GetPart<InventoryPart>()?.Objects.Count ?? 0, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WestBankCourierKeepsOneExactBulbWhenArrivalIsBlockedAndPaysOnceOnArrival(bool reload)
        {
            var receiver = ApproachWestBankPost();
            var raw = CarryWestBankCrop("Hearthbulb", 2);
            var seed = CarryWestBankCrop("HearthbulbSeed");
            TradeSystem.SetDrams(player, 50);
            var directSale = WestBankOffer(receiver);
            Assert.That(directSale, Is.Not.Null);
            var courier = ApproachWestBankCourier();
            var booking = CourierOffer(courier);
            Assert.That(booking, Is.Not.Null);
            Assert.That(booking.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(ChooseAt(courier, booking), Is.True);
            Assert.That(ChooseAt(courier, booking), Is.False);
            var cargo = CourierBulb(courier);
            Assert.That(cargo, Is.Not.Null.And.Not.SameAs(raw));
            Assert.That(cargo.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(courier));
            Assert.That(Units("Hearthbulb"), Is.EqualTo(1));
            Assert.That(seed.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));

            AIBoredEvent.Check(courier);
            Assert.That(zone.GetEntityPosition(courier), Is.Not.EqualTo((16, 14)));
            Assert.That(zone.GetEntityPosition(courier), Is.Not.EqualTo((21, 14)));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));
            if (reload)
            {
                var midstep = zone.GetEntityPosition(courier);
                string cargoId = cargo.ID;
                var loaded = MorrowfastTestWorld.RoundTrip(manager, player, factory);
                manager = loaded.ZoneManager;
                zone = manager.ActiveZone;
                player = loaded.Player;
                SettlementRuntime.ActiveZone = zone;
                StoryletPart.LocalPlayer = player;
                receiver = zone.GetReadOnlyEntities().Single(e => e.ID == WestBankPostId);
                courier = zone.GetReadOnlyEntities().Single(e => e.ID == WestBankCourierId);
                var restoredCargo = CourierBulb(courier);
                Assert.That(restoredCargo, Is.Not.Null.And.Not.SameAs(cargo));
                Assert.That(restoredCargo.ID, Is.EqualTo(cargoId));
                Assert.That(restoredCargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(courier));
                Assert.That(zone.GetEntityPosition(courier), Is.EqualTo(midstep));
                cargo = restoredCargo;
            }

            Assert.That(ApproachWestBankPost(), Is.SameAs(receiver));
            Assert.That(WestBankOffer(receiver), Is.Null);
            Assert.That(ChooseAt(receiver, directSale), Is.False);
            for (int i = 0; i < 8; i++) AIBoredEvent.Check(courier);
            Assert.That(zone.GetEntityPosition(courier), Is.Not.EqualTo((21, 14)));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));
            Assert.That(CourierBulb(courier), Is.SameAs(cargo));
            Assert.That(receiver.GetPart<InventoryPart>().Objects, Is.Empty);

            Assert.That(zone.MoveEntity(player, 22, 13), Is.True);
            for (int i = 0; i < 12 && TradeSystem.GetDrams(player) == 50; i++) AIBoredEvent.Check(courier);
            Assert.That(zone.GetEntityPosition(courier), Is.EqualTo((21, 14)));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(58));
            Assert.That(CourierBulb(courier), Is.Null);
            Assert.That(receiver.GetPart<InventoryPart>().Objects.Single(), Is.SameAs(cargo));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(receiver));
            Assert.That(receiver.GetPart<WestBankProduceOrderPart>().PaidSeller, Is.SameAs(player));
            Assert.That(receiver.GetPart<WestBankProduceOrderPart>().ReceivedCrop, Is.SameAs(cargo));
            Assert.That(WestBankOffer(receiver), Is.Null);
            Assert.That(ChooseAt(receiver, directSale), Is.False);
            for (int i = 0; i < 8; i++) AIBoredEvent.Check(courier);
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(58));
            Assert.That(Units("Hearthbulb"), Is.EqualTo(1));
            Assert.That(Units("HearthbulbSeed"), Is.EqualTo(1));
            Assert.That(receiver.GetPart<InventoryPart>().Objects.Single(), Is.SameAs(cargo));
        }

        [Test]
        public void WestBankCourierReclaimsTheExactBulbThroughItsMenuAndReleasesTheOrderWithoutPaying()
        {
            var receiver = ApproachWestBankPost();
            var cargo = CarryWestBankCrop("Hearthbulb");
            TradeSystem.SetDrams(player, 50);
            var courier = ApproachWestBankCourier();
            var booking = CourierOffer(courier);
            Assert.That(booking, Is.Not.Null);
            Assert.That(ChooseAt(courier, booking), Is.True);
            Assert.That(CourierBulb(courier), Is.SameAs(cargo));
            Assert.That(Units("Hearthbulb"), Is.Zero);

            var reclaim = CourierOffer(courier, reclaim: true);
            Assert.That(reclaim, Is.Not.Null);
            Assert.That(reclaim.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(ChooseAt(courier, reclaim), Is.True);
            Assert.That(ChooseAt(courier, reclaim), Is.False);
            Assert.That(CourierBulb(courier), Is.Null);
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
            Assert.That(player.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "Hearthbulb"), Is.SameAs(cargo));

            Assert.That(ApproachWestBankPost(), Is.SameAs(receiver));
            Assert.That(WestBankOffer(receiver), Is.Not.Null);
            for (int i = 0; i < 8; i++) AIBoredEvent.Check(courier);
            Assert.That(receiver.GetPart<InventoryPart>().Objects, Is.Empty);
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));
        }

        [Test]
        public void WestBankCourierReservationSurvivesAZoneTransferAndTheSameCourierCanReturnTheBulb()
        {
            var receiver = ApproachWestBankPost();
            var cargo = CarryWestBankCrop("Hearthbulb");
            TradeSystem.SetDrams(player, 50);
            Assert.That(WestBankOffer(receiver), Is.Not.Null);
            var courier = ApproachWestBankCourier();
            var booking = CourierOffer(courier);
            Assert.That(booking, Is.Not.Null);
            Assert.That(ChooseAt(courier, booking), Is.True);
            var order = receiver.GetPart<WestBankProduceOrderPart>();
            var spare = CarryWestBankCrop("Hearthbulb");

            var otherZone = new Zone("Overworld.4.6.0");
            Assert.That(zone.TryTransferEntityTo(courier, otherZone, 16, 14), Is.True);
            AIBoredEvent.Check(courier);
            Assert.That(ApproachWestBankPost(), Is.SameAs(receiver));
            Assert.That(WestBankOffer(receiver), Is.Null);
            Assert.That(MorrowfastSceneRuntime.UpgradeCachedZone(zone, factory), Is.True);
            Assert.That(zone.GetReadOnlyEntities().Any(owner => owner.ID == WestBankCourierId), Is.False);
            Assert.That(order.Courier, Is.SameAs(courier));
            Assert.That(order.PendingSeller, Is.SameAs(player));
            Assert.That(order.PendingCrop, Is.SameAs(cargo));
            Assert.That(CourierBulb(courier), Is.SameAs(cargo));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));

            Assert.That(otherZone.TryTransferEntityTo(courier, zone, 16, 14), Is.True);
            Assert.That(ApproachWestBankCourier(), Is.SameAs(courier));
            Assert.That(player.GetPart<InventoryPart>().RemoveObject(spare), Is.True);
            var reclaim = CourierOffer(courier, reclaim: true);
            Assert.That(reclaim, Is.Not.Null);
            Assert.That(ChooseAt(courier, reclaim), Is.True);
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
            Assert.That(order.PendingCrop, Is.Null);
            Assert.That(order.PendingSeller, Is.Null);
            Assert.That(order.Budget, Is.EqualTo(8));
        }

        [Test]
        public void WestBankCourierDeathDropsTheExactBulbWithoutPayingOrReplacingTheCourier()
        {
            var receiver = ApproachWestBankPost();
            var cargo = CarryWestBankCrop("Hearthbulb");
            TradeSystem.SetDrams(player, 50);
            var courier = ApproachWestBankCourier();
            var booking = CourierOffer(courier);
            Assert.That(booking, Is.Not.Null);
            Assert.That(ChooseAt(courier, booking), Is.True);
            Assert.That(CourierBulb(courier), Is.SameAs(cargo));
            AIBoredEvent.Check(courier);
            var deathCell = zone.GetEntityCell(courier);
            Assert.That((deathCell.X, deathCell.Y), Is.Not.EqualTo((21, 14)));

            CombatSystem.HandleDeath(courier, null, zone);
            Assert.That(zone.GetEntityCell(courier), Is.Null);
            Assert.That(zone.GetEntityCell(cargo), Is.SameAs(deathCell));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.That(CourierBulb(courier), Is.Null);

            Assert.That(MorrowfastSceneRuntime.UpgradeCachedZone(zone, factory), Is.True);
            Assert.That(zone.GetReadOnlyEntities().Any(owner => owner.ID == WestBankCourierId), Is.False);
            Assert.That(zone.GetReadOnlyEntities().Single(item => item.ID == cargo.ID), Is.SameAs(cargo));
            var order = receiver.GetPart<WestBankProduceOrderPart>();
            Assert.That(order.Courier, Is.SameAs(courier));
            Assert.That(order.PendingCrop, Is.Null);
            Assert.That(order.PendingSeller, Is.Null);
            Assert.That(order.Budget, Is.EqualTo(8));
            Assert.That(order.PaidSeller, Is.Null);
            Assert.That(order.ReceivedCrop, Is.Null);
            Assert.That(receiver.GetPart<InventoryPart>().Objects, Is.Empty);
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));
        }

        [TestCase("FireClay")]
        [TestCase("PreparedLiningClay")]
        public void BellRequiresTheRealCordThenConsumesExactlyOneClayAndResolvesOnlyOnce(string material)
        {
            Assert.IsTrue(Talk("north-guard-west", "accept-bell"));
            var inv = player.GetPart<InventoryPart>(); inv.AddObject(factory.CreateEntity(material)); inv.AddObject(factory.CreateEntity(material));
            Assert.IsFalse(Act("north-oath-arch", MorrowfastQuests.RepairBellCommand, out int denied)); Assert.AreEqual(0, denied); Assert.AreEqual(2, Units(material));
            Assert.IsTrue(Act("rope-reserve-coil", MorrowfastQuests.InspectCordCommand, out int inspect)); Assert.AreEqual(1000, inspect);
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RepairBellCommand, out int labor)); Assert.AreEqual(1000, labor); Assert.AreEqual(1, Units(material));
            var arch = MorrowfastSceneRuntime.FindOwner(zone, "north-oath-arch"); Assert.AreEqual("quiet", arch.GetProperty("MorrowfastBellMode"));
            Assert.IsFalse(Act("north-oath-arch", MorrowfastQuests.RepairBellCommand, out denied)); Assert.AreEqual(0, denied); Assert.AreEqual(1, Units(material));
            Assert.AreEqual(1, StoryletPart.Current.GetQuestState(MorrowfastQuests.BellQuestId).CurrentStageIndex);
            Assert.IsTrue(Talk("north-guard-west", "report-bell")); Assert.IsTrue(StoryletPart.Current.IsQuestCompleted(MorrowfastQuests.BellQuestId));
            Assert.IsFalse(Talk("north-guard-west", "report-bell"));
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.LoudBellCommand, out labor)); Assert.AreEqual("loud", arch.GetProperty("MorrowfastBellMode"));
            Assert.AreEqual(1, Units(material)); Assert.IsTrue(StoryletPart.Current.IsQuestCompleted(MorrowfastQuests.BellQuestId));
        }
        [Test] public void BareClapperOffersAMaterialFreeResolutionAndMissingClayDoesNotAdvance()
        {
            Assert.IsTrue(Talk("north-guard-west", "accept-bell")); Assert.IsTrue(Act("rope-reserve-coil", MorrowfastQuests.InspectCordCommand, out _));
            int drams = TradeSystem.GetDrams(player);
            Assert.IsFalse(Act("north-oath-arch", MorrowfastQuests.RepairBellCommand, out int failed)); Assert.AreEqual(0, failed);
            Assert.AreEqual(0, player.GetIntProperty(MorrowfastQuests.BellWorked));
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.LoudBellCommand, out int labor)); Assert.AreEqual(1000, labor);
            Assert.AreEqual(drams, TradeSystem.GetDrams(player)); Assert.IsTrue(Talk("north-guard-west", "report-bell"));
        }

        [TestCase("grade")]
        [TestCase("payload")]
        [TestCase("custody")]
        public void QuietBellRefusesUnusablePreparedStock(string failure)
        {
            Assert.IsTrue(Talk("north-guard-west", "accept-bell"));
            Assert.IsTrue(Act("rope-reserve-coil", MorrowfastQuests.InspectCordCommand, out _));
            var clay = factory.CreateEntity("PreparedLiningClay");
            var inv = player.GetPart<InventoryPart>();
            Assert.IsTrue(inv.AddObject(clay));
            if (failure == "grade") clay.GetPart<RepairMaterialPart>().Grade = "silt";
            if (failure == "payload") clay.SetIntProperty("UnrepresentedClayState", 1);
            if (failure == "custody") clay.GetPart<PhysicsPart>().InInventory = null;

            Assert.IsFalse(Act("north-oath-arch", MorrowfastQuests.RepairBellCommand, out int energy));
            Assert.AreEqual(0, energy);
            Assert.Contains(clay, inv.Objects);
            Assert.AreEqual(1, Units("PreparedLiningClay"));
            Assert.AreEqual(0, player.GetIntProperty(MorrowfastQuests.BellWorked));
        }

        [Test]
        public void QuietBellPrefersOrdinaryClayWhenBothMaterialsAreCarried()
        {
            Assert.IsTrue(Talk("north-guard-west", "accept-bell"));
            Assert.IsTrue(Act("rope-reserve-coil", MorrowfastQuests.InspectCordCommand, out _));
            var inv = player.GetPart<InventoryPart>();
            Assert.IsTrue(inv.AddObject(factory.CreateEntity("PreparedLiningClay")));
            Assert.IsTrue(inv.AddObject(factory.CreateEntity("FireClay")));

            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RepairBellCommand, out _));
            Assert.AreEqual(0, Units("FireClay"));
            Assert.AreEqual(1, Units("PreparedLiningClay"));
        }
        [Test] public void RingingQuietAndLoudBellsChangesAwarenessOnTheActualLivingResidents()
        {
            Assert.IsTrue(Talk("north-guard-west", "accept-bell")); Assert.IsTrue(Act("rope-reserve-coil", MorrowfastQuests.InspectCordCommand, out _));
            player.GetPart<InventoryPart>().AddObject(factory.CreateEntity("FireClay")); Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RepairBellCommand, out _));
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RingBellCommand, out _));
            Assert.GreaterOrEqual(MorrowfastSceneRuntime.FindOwner(zone, "north-guard-east").GetPart<MorrowfastResidentPart>().LastBellTurn, 0);
            Assert.AreEqual(-1, MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor").GetPart<MorrowfastResidentPart>().LastBellTurn);
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.LoudBellCommand, out _)); Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RingBellCommand, out _));
            Assert.GreaterOrEqual(MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor").GetPart<MorrowfastResidentPart>().LastBellTurn, 0);
        }

        private static int BellQuestionIndex() => ConversationManager.VisibleChoices.ToList()
            .FindIndex(choice => choice.GetAction("AskMorrowfastHeardBell") != null);

        private int OpenBellGreeting(string resident)
        {
            ConversationManager.EndConversation();
            Assert.IsTrue(ConversationManager.StartConversation(Approach(resident), player));
            return BellQuestionIndex();
        }

        private string AskAboutBell(string resident)
        {
            int question = OpenBellGreeting(resident);
            Assert.That(question, Is.GreaterThanOrEqualTo(0), resident);
            var topics = ConversationManager.VisibleChoices.Select(c => c.Text).ToArray();
            Assert.IsTrue(ConversationManager.SelectChoice(question));
            Assert.AreEqual("HeardWatchBell", ConversationManager.CurrentNode.ID);
            string response = ConversationManager.CurrentText;
            int back = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == "Start");
            Assert.That(back, Is.GreaterThanOrEqualTo(0));
            Assert.IsTrue(ConversationManager.SelectChoice(back));
            CollectionAssert.AreEqual(topics, ConversationManager.VisibleChoices.Select(c => c.Text).ToArray());
            ConversationManager.EndConversation();
            return response;
        }

        [Test] public void SavedHearersRecallTheirOwnLastRingEvenAfterTheClapperChanges()
        {
            manager.SetActiveZone(zone);
            Assert.AreEqual(-1, OpenBellGreeting("farra-sprig"));
            ConversationManager.EndConversation();
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RingBellCommand, out _));
            string farra = AskAboutBell("farra-sprig"), hesta = AskAboutBell("north-guard-east");
            Assert.That(farra, Does.Contain("clear ring").And.Contain("supper"));
            Assert.That(hesta, Does.Contain("ringing note").And.Contain("slate"));
            Assert.IsFalse(StoryletPart.Current.IsQuestActive(MorrowfastQuests.BellQuestId));

            Assert.IsTrue(Talk("north-guard-west", "accept-bell"));
            Assert.IsTrue(Act("rope-reserve-coil", MorrowfastQuests.InspectCordCommand, out _));
            Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(factory.CreateEntity("FireClay")));
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RepairBellCommand, out _));
            Assert.AreEqual(hesta, AskAboutBell("north-guard-east"));
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RingBellCommand, out _));
            Assert.That(MessageLog.GetLast(), Does.Contain("two watchkeepers"));
            int offer = OpenBellGreeting("north-guard-west");
            Assert.That(offer, Is.GreaterThan(3));
            Assert.AreEqual("report-bell", ConversationManager.VisibleChoices[3].GetAction("MorrowfastAction"));
            ConversationManager.EndConversation();

            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.LoudBellCommand, out _));
            var saved = MorrowfastTestWorld.RoundTrip(manager, player, factory);
            zone = SettlementRuntime.ActiveZone = saved.ZoneManager.ActiveZone;
            player = StoryletPart.LocalPlayer = saved.Player;
            Assert.That(AskAboutBell("north-guard-east"), Does.Contain("soft tap").And.Contain("slate"));
            Assert.That(AskAboutBell("north-guard-west"), Does.Contain("low note").And.Contain("frogs"));
            Assert.AreEqual(farra, AskAboutBell("farra-sprig"));
            Assert.AreEqual(0, Units("FireClay"));
            Assert.AreEqual(0, player.GetIntProperty(MorrowfastQuests.EddenConsent));
        }

        [Test] public void TimestampOnlyHearingHasAnUnspecifiedSoundAndRequiresTheLivingSpeaker()
        {
            const string resident = "north-guard-east";
            var hesta = Approach(resident);
            // Legacy records have the hearing tick alone. The arch's setting cannot supply the missing note.
            hesta.GetPart<MorrowfastResidentPart>().LastBellTurn = 0;
            MorrowfastSceneRuntime.FindOwner(zone, "north-oath-arch").Properties["MorrowfastBellMode"] = "quiet";
            Assert.That(AskAboutBell(resident), Does.Contain("I remember hearing").And.Not.Contain("soft"));
            int stale = OpenBellGreeting(resident);
            Assert.That(stale, Is.GreaterThanOrEqualTo(0));
            Assert.IsTrue(zone.RemoveEntity(hesta));
            Assert.IsTrue(ConversationManager.SelectChoice(stale));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, BellQuestionIndex());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void QuietRingWithAMissingWatchkeeperReportsSoundAndOnlyThePresentHearerRemembers(bool eastAlive)
        {
            Assert.IsTrue(Talk("north-guard-west", "accept-bell"));
            Assert.IsTrue(Act("rope-reserve-coil", MorrowfastQuests.InspectCordCommand, out _));
            Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(factory.CreateEntity("FireClay")));
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RepairBellCommand, out _));
            var west = MorrowfastSceneRuntime.FindOwner(zone, "north-guard-west");
            var east = MorrowfastSceneRuntime.FindOwner(zone, "north-guard-east");
            Assert.IsTrue(zone.RemoveEntity(west));
            if (!eastAlive) east.GetStat("Hitpoints").BaseValue = 0;
            Assert.IsTrue(Act("north-oath-arch", MorrowfastQuests.RingBellCommand, out _));
            Assert.That(MessageLog.GetLast(), Is.EqualTo("A low bell note sounds beneath the arch."));
            Assert.AreEqual(-1, west.GetPart<MorrowfastResidentPart>().LastBellTurn);
            Assert.AreEqual(eastAlive, east.GetPart<MorrowfastResidentPart>().LastBellTurn >= 0);
            Assert.AreEqual(-1, OpenBellGreeting("farra-sprig"));
        }
        [Test] public void SupperQuestMovesTheRealStoolWithinItsRoomAndCannotBeRepeated()
        {
            Assert.IsTrue(Talk("farra-sprig", "accept-supper")); Assert.IsFalse(Talk("farra-sprig", "report-supper"));
            var stool = Approach("guest-stool-south"); var before = zone.GetEntityPosition(stool);
            Assert.IsTrue(MorrowfastQuests.TryWorldAction(stool, player, zone, MorrowfastQuests.MoveStoolCommand, out int labor)); Assert.AreEqual(1000, labor);
            var after = zone.GetEntityPosition(stool); Assert.AreNotEqual(before, after);
            Assert.AreEqual("dry-hem-guesthouse", MorrowfastSceneDefinition.Load().RoomAt(after.x, after.y));
            Assert.IsFalse(zone.GetCell(before.x, before.y).BlocksMovement(player), "The actual old collision must be released.");
            Assert.IsTrue(Talk("farra-sprig", "report-supper")); Assert.IsTrue(StoryletPart.Current.IsQuestCompleted(MorrowfastQuests.SupperQuestId));
            Assert.IsFalse(Act("guest-stool-south", MorrowfastQuests.MoveStoolCommand, out labor)); Assert.AreEqual(0, labor);
        }
        [TestCase("guest-stool-east")]
        [TestCase("guest-stool-west")]
        [TestCase("guest-stool-south")]
        public void AGuestCanTakeASupperStoolAndReleaseItByStandingOrWalking(string id)
        {
            var stool = Approach(id);
            var seat = stool.GetPart<ChairPart>();
            var from = zone.GetEntityPosition(player);
            var to = zone.GetEntityPosition(stool);
            Assert.IsFalse(InventorySystem.PerformAction(player, stool, PlayerSeatService.SitCommand, zone));
            Assert.IsTrue(MovementSystem.TryMoveDetailed(player, zone, to.x - from.x, to.y - from.y).Moved);
            var seatCell = zone.GetEntityCell(player);
            Assert.AreSame(stool, WorldInteractionSystem.ResolveTarget(seatCell, player));
            Assert.IsTrue(WorldInteractionSystem.GatherCellActions(stool, seatCell, player)
                .Any(row => row.Command == PlayerSeatService.SitCommand && !row.IsDisabled));
            Assert.IsTrue(InventorySystem.PerformAction(player, stool, PlayerSeatService.SitCommand, zone));
            Assert.AreSame(player, seat.Occupant);
            Assert.AreSame(stool, player.GetEffect<SittingEffect>().Furniture);
            Assert.IsFalse(InventorySystem.PerformAction(player, stool, MorrowfastPropPart.ClearCommand, zone));
            Assert.IsFalse(MorrowfastSceneRuntime.TryMoveFurniture(player, zone, id, from.x, from.y));

            Assert.IsTrue(InventorySystem.PerformAction(player, stool, PlayerSeatService.StandCommand, zone));
            Assert.IsFalse(seat.Occupied);
            Assert.IsTrue(InventorySystem.PerformAction(player, stool, PlayerSeatService.SitCommand, zone));
            Assert.IsTrue(MovementSystem.TryMoveDetailed(player, zone, from.x - to.x, from.y - to.y).Moved);
            Assert.IsNull(seat.Occupant);
            Assert.IsFalse(seat.Occupied);
            Assert.IsNull(player.GetEffect<SittingEffect>());
        }

        [Test]
        public void SpareStoolOffersTheMoveOnlyForFarrasUnfinishedWork()
        {
            var stool = Approach("guest-stool-south");
            InventoryAction Work() => WorldInteractionSystem.GatherCellActions(stool, zone.GetEntityCell(stool), player)
                .SingleOrDefault(row => row.Name == "MoveSupperStool");
            Assert.IsNull(Work());
            Assert.IsTrue(Talk("farra-sprig", "accept-supper"));
            Approach("guest-stool-south");
            Assert.AreEqual(MorrowfastQuests.MoveStoolCommand, Work()?.Command);
            var resident = MorrowfastSceneRuntime.FindOwner(zone, "north-guard-east");
            resident.SetTag("AllowIdleBehavior");
            var reserved = IdleQueryEvent.QueryOffer(stool, resident);
            Assert.IsNotNull(reserved);
            Assert.AreEqual("supper-stool-in-use", Work()?.DisabledCode);
            Assert.IsFalse(MorrowfastQuests.TryWorldAction(stool, player, zone, MorrowfastQuests.MoveStoolCommand, out int cost));
            Assert.Zero(cost);
            reserved.Cleanup(null);
            Assert.IsTrue(MorrowfastQuests.TryWorldAction(stool, player, zone, MorrowfastQuests.MoveStoolCommand, out cost));
            Assert.AreEqual(1000, cost);
            Approach("guest-stool-south");
            Assert.IsNull(Work());
            Assert.IsTrue(Talk("farra-sprig", "report-supper"));
            Approach("guest-stool-south");
            Assert.IsNull(Work());
        }

        [Test]
        public void ContinueReleasesAnOrphanedStoolAndKeepsActualPlayerAndResidentSeats()
        {
            manager.SetActiveZone(zone);
            var spare = MorrowfastSceneRuntime.FindOwner(zone, "guest-stool-south");
            var east = MorrowfastSceneRuntime.FindOwner(zone, "guest-stool-east");
            var west = MorrowfastSceneRuntime.FindOwner(zone, "guest-stool-west");
            Assert.IsTrue(zone.MoveEntity(player, 30, 11));
            Assert.IsTrue(InventorySystem.PerformAction(player, east, PlayerSeatService.SitCommand, zone));
            var resident = MorrowfastSceneRuntime.FindOwner(zone, "north-guard-east");
            resident.SetTag("AllowIdleBehavior");
            Assert.IsTrue(zone.MoveEntity(resident, 28, 11));
            var offer = IdleQueryEvent.QueryOffer(west, resident);
            Assert.IsNotNull(offer);
            new DelegateGoal(offer.Action) { ParentBrain = resident.GetPart<BrainPart>() }.TakeAction();
            Assert.AreSame(west, resident.GetEffect<SittingEffect>()?.Furniture);
            spare.GetPart<ChairPart>().Occupied = true;
            Assert.IsTrue(MorrowfastSceneRuntime.UpgradeCachedZone(zone, factory));
            Assert.IsTrue(spare.GetPart<ChairPart>().Occupied, "Revisiting a live zone cannot cancel a reservation.");

            var loaded = MorrowfastTestWorld.RoundTrip(manager, player, factory);
            var room = loaded.ZoneManager.ActiveZone;
            var free = MorrowfastSceneRuntime.FindOwner(room, "guest-stool-south");
            var playerSeat = MorrowfastSceneRuntime.FindOwner(room, "guest-stool-east");
            var residentSeat = MorrowfastSceneRuntime.FindOwner(room, "guest-stool-west");
            Assert.IsFalse(free.GetPart<ChairPart>().Occupied);
            Assert.AreSame(loaded.Player, playerSeat.GetPart<ChairPart>().Occupant);
            Assert.AreSame(playerSeat, loaded.Player.GetEffect<SittingEffect>()?.Furniture);
            Assert.IsTrue(residentSeat.GetPart<ChairPart>().Occupied);
            Assert.AreSame(residentSeat, MorrowfastSceneRuntime.FindOwner(room, "north-guard-east").GetEffect<SittingEffect>()?.Furniture);
            Assert.IsTrue(MovementSystem.TryMoveDetailed(loaded.Player, room, 1, 0).Moved);
            Assert.IsTrue(InventorySystem.PerformAction(loaded.Player, free, PlayerSeatService.SitCommand, room));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ContinueKeepsAPossibleIdleClaimDuringTheWalkOrAtArrival(bool arrived)
        {
            manager.SetActiveZone(zone);
            var stool = MorrowfastSceneRuntime.FindOwner(zone, "guest-stool-south");
            var resident = MorrowfastSceneRuntime.FindOwner(zone, "north-guard-east");
            resident.SetTag("AllowIdleBehavior");
            var offer = IdleQueryEvent.QueryOffer(stool, resident);
            Assert.IsNotNull(offer);
            var brain = resident.GetPart<BrainPart>();
            brain.PushGoal(new DelegateGoal(offer.Action, offer.Cleanup, offer.TargetX, offer.TargetY));
            if (arrived) Assert.IsTrue(zone.MoveEntity(resident, offer.TargetX, offer.TargetY));
            else brain.PushGoal(new MoveToGoal(offer.TargetX, offer.TargetY, 50));

            var loaded = MorrowfastTestWorld.RoundTrip(manager, player, factory);
            var room = loaded.ZoneManager.ActiveZone;
            Assert.IsTrue(MorrowfastSceneRuntime.FindOwner(room, "guest-stool-south").GetPart<ChairPart>().Occupied);
        }

        [Test]
        public void ContinueKeepsAStoolReferencedByALaterSittingEffect()
        {
            manager.SetActiveZone(zone);
            var resident = MorrowfastSceneRuntime.FindOwner(zone, "north-guard-east");
            var spare = MorrowfastSceneRuntime.FindOwner(zone, "guest-stool-south");
            var west = MorrowfastSceneRuntime.FindOwner(zone, "guest-stool-west");
            resident.SetTag("AllowIdleBehavior");
            foreach (var seat in new[] { west, spare })
            {
                var offer = IdleQueryEvent.QueryOffer(seat, resident);
                Assert.NotNull(offer);
                new DelegateGoal(offer.Action) { ParentBrain = resident.GetPart<BrainPart>() }.TakeAction();
            }
            Assert.AreSame(west, resident.GetEffect<SittingEffect>().Furniture);
            Assert.AreNotSame(zone.GetEntityCell(spare), zone.GetEntityCell(resident));

            var room = MorrowfastTestWorld.RoundTrip(manager, player, factory).ZoneManager.ActiveZone;
            var restored = MorrowfastSceneRuntime.FindOwner(room, "guest-stool-south");
            var effects = MorrowfastSceneRuntime.FindOwner(room, "north-guard-east").GetPart<StatusEffectsPart>().GetAllEffects();
            Assert.True(effects.OfType<SittingEffect>().Any(s => s.Furniture == restored));
            Assert.True(restored.GetPart<ChairPart>().Occupied);
        }

        [Test]
        public void LoadingAnOldMovedSupperStoolPreservesItsPlaceAndOpensItForSitting()
        {
            manager.SetActiveZone(zone);
            var stool = Approach("guest-stool-south");
            Assert.IsTrue(MorrowfastSceneRuntime.TryMoveFurniture(player, zone, "guest-stool-south", 30, 10));
            stool.GetPart<PhysicsPart>().Solid = true; // The stored body from before stools could be entered.
            var removed = Approach("guest-stool-west");
            Assert.IsTrue(removed.GetPart<MorrowfastPropPart>().TryRemove(player, zone));

            var loaded = MorrowfastTestWorld.RoundTrip(manager, player, factory);
            var room = loaded.ZoneManager.ActiveZone;
            var guest = loaded.Player;
            var restored = MorrowfastSceneRuntime.FindOwner(room, "guest-stool-south");
            Assert.That(room.GetEntityPosition(restored), Is.EqualTo((30, 10)));
            Assert.That(room.GetReadOnlyEntities().Count(e => e.ID == stool.ID), Is.EqualTo(1));
            Assert.IsNull(MorrowfastSceneRuntime.FindOwner(room, "guest-stool-west"));
            Assert.IsFalse(room.GetCell(30, 11).BlocksMovement(guest), "The eastern place is still available.");
            Assert.IsTrue(room.MoveEntity(guest, 30, 11));
            Assert.IsTrue(MovementSystem.TryMoveDetailed(guest, room, 0, -1).Moved);
            Assert.IsTrue(InventorySystem.PerformAction(guest, restored, PlayerSeatService.SitCommand, room));
            Assert.AreSame(guest, restored.GetPart<ChairPart>().Occupant);
        }

        [Test] public void GuestRestUsesNativeHealingAndHostileRefusalWithoutChargingMoney()
        {
            var previousClock = TurnManager.Active;
            var clock = new TurnManager();
            try
            {
                clock.AddEntity(player);
                clock.ProcessUntilPlayerTurn();
                int start = clock.TickCount;
                var bed = Approach("guest-bed-west"); int drams = TradeSystem.GetDrams(player); var hp = player.GetStat("Hitpoints");
                hp.BaseValue = Math.Max(1, hp.Max - 5); int before = hp.Value;
                var hostile = factory.CreateEntity("MarlbackScrabbler"); hostile.GetPart<BrainPart>().SetPersonallyHostile(player);
                var pc = zone.GetEntityCell(player); zone.AddEntity(hostile, pc.X, pc.Y);
                Assert.IsFalse(MorrowfastQuests.TryWorldAction(bed, player, zone, MorrowfastQuests.RestCommand, out int energy));
                Assert.AreEqual(0, energy); Assert.AreEqual(before, hp.Value); Assert.AreEqual(start, clock.TickCount);
                StringAssert.Contains(hostile.GetDisplayName() + " is nearby", MessageLog.GetRecent(1).Single());
                zone.RemoveEntity(hostile);
                Assert.IsTrue(MorrowfastQuests.TryWorldAction(bed, player, zone, MorrowfastQuests.RestCommand, out energy));
                Assert.AreEqual(0, energy); Assert.AreEqual(start + 60, clock.TickCount);
                Assert.AreEqual(hp.Max, hp.Value); Assert.AreEqual(drams, TradeSystem.GetDrams(player));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousClock); }
        }
        [Test] public void ADetachedOrForgedWorldOwnerCannotConsumeClayOrSetBellState()
        {
            Assert.IsTrue(Talk("north-guard-west", "accept-bell")); Assert.IsTrue(Act("rope-reserve-coil", MorrowfastQuests.InspectCordCommand, out _));
            player.GetPart<InventoryPart>().AddObject(factory.CreateEntity("FireClay")); var arch = Approach("north-oath-arch");
            var fake = factory.CreateEntity("PhysicalObject"); fake.ID = "morrowfast-owner:north-oath-arch"; MorrowfastQuests.AttachProp(fake, "north-oath-arch");
            var pc = zone.GetEntityCell(player); zone.AddEntity(fake, pc.X, pc.Y);
            Assert.IsFalse(MorrowfastQuests.TryWorldAction(fake, player, zone, MorrowfastQuests.RepairBellCommand, out int energy)); Assert.AreEqual(0, energy); Assert.AreEqual(1, Units("FireClay"));
            zone.RemoveEntity(fake); zone.RemoveEntity(arch);
            Assert.IsFalse(MorrowfastQuests.TryWorldAction(arch, player, zone, MorrowfastQuests.RepairBellCommand, out energy)); Assert.AreEqual(1, Units("FireClay"));
        }
        [Test] public void SupperWorkFromTheRealDoorApproachPreservesAccessToBothBedsAndTheWholeRoom()
        {
            Assert.IsTrue(Talk("farra-sprig", "accept-supper"));
            var stool = MorrowfastSceneRuntime.FindOwner(zone, "guest-stool-south");
            Assert.IsTrue(zone.MoveEntity(player, 31, 12));
            var before = MorrowfastTestWorld.Flood(zone, player);
            Assert.IsTrue(MorrowfastQuests.TryWorldAction(stool, player, zone, MorrowfastQuests.MoveStoolCommand, out int energy));
            Assert.AreEqual(1000, energy); var after = MorrowfastTestWorld.Flood(zone, player); var moved = zone.GetEntityPosition(stool);
            var room = MorrowfastSceneDefinition.Load().buildings.First(b => b.id == "dry-hem-guesthouse");
            foreach (var c in room.interior)
                if ((c.x, c.y) != moved && before.Contains((c.x, c.y)))
                    Assert.IsTrue(after.Contains((c.x, c.y)), "A formerly reachable guesthouse cell was sealed: " + (c.x, c.y));
            foreach (var owner in MorrowfastSceneDefinition.Load().owners.Where(o => o.roomId == room.id))
                MorrowfastTestWorld.Approach(zone, player, MorrowfastSceneRuntime.FindOwner(zone, owner.id));
            Assert.AreNotEqual((32, 11), moved, "The narrow north-room route must remain free.");
        }
        [Test] public void DirectStoolPlacementRejectsTheDoorwayChokePointWithoutChangingPositionOrQuest()
        {
            Assert.IsTrue(Talk("farra-sprig", "accept-supper")); zone.MoveEntity(player, 31, 12);
            var stool = MorrowfastSceneRuntime.FindOwner(zone, "guest-stool-south"); var before = zone.GetEntityPosition(stool);
            Assert.IsFalse(MorrowfastSceneRuntime.TryMoveFurniture(player, zone, "guest-stool-south", 32, 11));
            Assert.AreEqual(before, zone.GetEntityPosition(stool)); Assert.AreEqual(0, player.GetIntProperty(MorrowfastQuests.SupperMoved));
            Assert.IsTrue(StoryletPart.Current.IsQuestActive(MorrowfastQuests.SupperQuestId));
            Assert.IsTrue(MorrowfastSceneRuntime.TryMoveFurniture(player, zone, "guest-stool-south", 30, 10));
            Assert.AreEqual((30, 10), zone.GetEntityPosition(stool));
            MorrowfastTestWorld.Approach(zone, player, MorrowfastSceneRuntime.FindOwner(zone, "guest-bed-west"));
            MorrowfastTestWorld.Approach(zone, player, MorrowfastSceneRuntime.FindOwner(zone, "guest-bed-east"));
        }
    }
}
