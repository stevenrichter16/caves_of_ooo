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
        private EntityFactory factory;
        private OverworldZoneManager manager;
        private Zone zone, previousZone;
        private Entity player, previousPlayer;
        private StoryletPart previousStorylets;
        [SetUp] public void Setup()
        {
            previousZone = SettlementRuntime.ActiveZone; previousPlayer = StoryletPart.LocalPlayer; previousStorylets = StoryletPart.Current;
            factory = MorrowfastTestWorld.Factory(); manager = new OverworldZoneManager(factory, 64); zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            player = MorrowfastTestWorld.Actor(factory, zone);
            SettlementRuntime.ActiveZone = zone; StoryletPart.LocalPlayer = player; StoryletPart.Current = new StoryletPart();
            MorrowfastTestWorld.OpenAllDoors(zone, player);
        }
        [TearDown] public void TearDown()
        { SettlementRuntime.ActiveZone = previousZone; StoryletPart.LocalPlayer = previousPlayer; StoryletPart.Current = previousStorylets; ConversationManager.EndConversation(); }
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
