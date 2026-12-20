using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DryHemProduceTests
    {
        private const string StoveId = "guest-warming-stove";
        private const string SendToKitchen = "WestBankDeliverToDryHem";
        private const string TakeServing = "WestBankTakeGuestServing";
        private EntityFactory factory, oldCookingFactory;
        private OverworldZoneManager manager;
        private Zone town, oldActive;
        private Entity player, oldPlayer, courier, counter, raw;
        private TurnManager oldClock;
        private StoryletPart oldStorylets;
        private WestBankProduceOrderPart order;

        [SetUp]
        public void GenerateTown()
        {
            oldActive = SettlementRuntime.ActiveZone;
            oldPlayer = StoryletPart.LocalPlayer;
            oldStorylets = StoryletPart.Current;
            oldClock = TurnManager.Active;
            oldCookingFactory = MaterialReactionResolver.Factory;
            factory = MorrowfastTestWorld.Factory();
            MaterialReactionResolver.Factory = factory;
            manager = OverworldZoneManager.CreateDetached(factory, 65, true);
            town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            player = MorrowfastTestWorld.Actor(factory, town);
            StoryletPart.LocalPlayer = player;
            StoryletPart.Current = new StoryletPart();
            BindOrder();
        }

        [TearDown]
        public void RestoreRuntime()
        {
            SettlementRuntime.ActiveZone = oldActive;
            StoryletPart.LocalPlayer = oldPlayer;
            StoryletPart.Current = oldStorylets;
            MaterialReactionResolver.Factory = oldCookingFactory;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, oldClock);
        }

        private void BindOrder()
        {
            counter = town.GetReadOnlyEntities().Single(e => e.ID == WestBankProduceOrderPart.PostID);
            order = counter.GetPart<WestBankProduceOrderPart>();
            courier = town.GetReadOnlyEntities().Single(e => e.ID == "morrowfast-owner:west-bank-courier");
        }

        private Entity Owner(string id)
        {
            var owner = MorrowfastSceneRuntime.FindOwner(town, id);
            Assert.That(owner, Is.Not.Null, id);
            return owner;
        }

        private Entity OrderReference(string name)
        {
            var member = typeof(WestBankProduceOrderPart).GetField(name);
            Assert.That(member, Is.Not.Null, $"The receipt must track its {name}.");
            return (Entity)member.GetValue(order);
        }

        private InventoryAction Offer(Entity owner, string name, Entity actor = null)
        {
            var cell = town.GetEntityCell(owner);
            cell.IsVisible = cell.Explored = true;
            return WorldInteractionSystem.GatherCellActions(owner, cell, actor ?? player)
                .SingleOrDefault(row => !row.IsDisabled && (row.Name == name || row.Command == name));
        }

        private bool Choose(Entity owner, InventoryAction action, Entity actor = null) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(action.Via ?? owner, action.Command), actor ?? player, town).Success;

        private void MovePlayer(int x, int y)
        {
            Assert.That(town.GetCell(x, y).BlocksMovement(player), Is.False, $"Player frontage ({x},{y}).");
            Assert.That(town.MoveEntity(player, x, y), Is.True);
        }

        private void SetDoor(bool open)
        {
            var door = Owner("guesthouse-door");
            MovePlayer(32, 14);
            Assert.That(door.GetPart<MorrowfastDoorPart>().TrySetOpen(player, town, open), Is.True);
        }

        [Test]
        public void SpindleCarryAStoredBulbDownToPellsCounter()
        {
            Assert.True(town.HasProducePorch);
            TradeSystem.SetDrams(player, 50);
            var bulb = factory.CreateEntity("Hearthbulb");
            Assert.True(player.GetPart<InventoryPart>().AddObject(bulb));
            MovePlayer(15, 13);
            for (int n=0; n<3; n++) Assert.True(MovementSystem.TryMove(player,town,0,-1));
            var porch = town.GetEntityCell(player);
            Assert.AreEqual(WalkLevel.Upper,porch.Level);
            Assert.True(ShadePart.CoversFromAbove(town,porch));
            var slot = town.GetCell(15,9,WalkLevel.Upper);
            slot.IsVisible = slot.Explored = true;
            var box = slot.Objects.Single(e=>e.BlueprintName=="Crate");
            Assert.True(InventorySystem.ExecuteCommand(new PutInContainerCommand(box,bulb),player,town).Success);
            Assert.AreSame(bulb,box.GetPart<ContainerPart>().Contents.Single());
            Assert.IsNull(Offer(counter, "WestBankSellHearthbulb"));
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(box,bulb),player,town).Success);
            Assert.IsNull(Offer(counter, "WestBankSellHearthbulb"));
            for (int n=0; n<6; n++) Assert.True(MovementSystem.TryMove(player,town,1,0));
            for (int n=0; n<4; n++) Assert.True(MovementSystem.TryMove(player,town,0,1));
            Assert.AreSame(town.GetCell(21,14),town.GetEntityCell(player));
            var sale = Offer(counter, "WestBankSellHearthbulb");
            Assert.NotNull(sale);
            Assert.True(Choose(counter,sale));
            Assert.AreSame(bulb,order.ReceivedCrop);
            Assert.AreEqual(58,TradeSystem.GetDrams(player));
            Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
            Assert.IsNull(Offer(counter, "WestBankSellHearthbulb"));
        }

        private Entity SellFromTwo()
        {
            TradeSystem.SetDrams(player, 50);
            var retained = factory.CreateEntity("Hearthbulb");
            retained.GetPart<StackerPart>().StackCount = 2;
            Assert.That(player.GetPart<InventoryPart>().AddObject(retained), Is.True);
            MovePlayer(21, 14);
            var sale = Offer(counter, "WestBankSellHearthbulb");
            Assert.That(sale, Is.Not.Null);
            Assert.That(Choose(counter, sale), Is.True);
            raw = order.ReceivedCrop;
            Assert.That(raw, Is.Not.Null.And.Not.SameAs(retained));
            Assert.That(counter.GetPart<InventoryPart>().Objects.Single(), Is.SameAs(raw));
            Assert.That(raw.GetPart<PhysicsPart>().InInventory, Is.SameAs(counter));
            Assert.That(retained.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(58));
            return retained;
        }

        private void AskCourier()
        {
            MovePlayer(15, 14);
            var offer = Offer(courier, SendToKitchen);
            Assert.That(offer, Is.Not.Null);
            Assert.That(offer.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(Choose(courier, offer), Is.True);
            Assert.That(Choose(courier, offer), Is.False);
            Assert.That(OrderReference("KitchenRunner"), Is.SameAs(courier));
            Assert.That(OrderReference("KitchenDish"), Is.Null);
        }

        private void WorkUntil(System.Func<bool> reached, int limit = 60)
        {
            for (int turn = 0; turn < limit && !reached(); turn++) AIBoredEvent.Check(courier);
            Assert.That(reached(), Is.True, "The real courier should reach the indicated stage through ordinary turns.");
        }

        private Entity SetOutFarrasCloth()
        {
            var farra = Owner("farra-sprig");
            MovePlayer(36, 14);
            var field = manager.GetZone(MorrowfastExpedition.FieldZoneId);
            var basket = field.GetReadOnlyEntities().Single(e => e.ID == MorrowfastExpedition.CacheId);
            var cloth = basket.GetPart<ContainerPart>().Contents.Single(e => e.ID == MorrowfastExpedition.ParcelId);
            Assert.That(MorrowfastExpedition.TryConversation(farra, player, "accept"), Is.True);
            var at = field.GetEntityCell(basket);
            Assert.That(town.TryTransferEntityTo(player, field, at.X, at.Y), Is.True);
            Assert.That(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(basket, cloth), player, field).Success, Is.True);
            Assert.That(field.TryTransferEntityTo(player, town, 36, 14), Is.True);
            Assert.That(MorrowfastExpedition.TryConversation(farra, player, "deliver"), Is.True);
            Assert.That(StoryletPart.Current.IsQuestCompleted(MorrowfastExpedition.QuestId), Is.True);
            Assert.That(town.GetEntityCell(cloth), Is.SameAs(town.GetEntityCell(Owner("guest-supper-table"))));
            return cloth;
        }

        [Test]
        public void ExactPaidBulbWaitsAtTheShutDoorAndBecomesOnePrivateServingAfterContinue()
        {
            using var isolated = new HotbarSaveFixture(false, false);
            var cloth = SetOutFarrasCloth();
            var retained = SellFromTwo();
            SetDoor(true);
            AskCourier();
            SetDoor(false);
            MovePlayer(36, 14);
            WorkUntil(() => raw.GetPart<PhysicsPart>().InInventory == courier);
            Assert.That(town.GetEntityPosition(courier), Is.EqualTo((21, 14)));
            for (int i = 0; i < 25; i++) AIBoredEvent.Check(courier);
            Assert.That(OrderReference("KitchenDish"), Is.Null);
            Assert.That(raw.GetPart<PhysicsPart>().InInventory, Is.SameAs(courier));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(58));

            SetDoor(true);
            MovePlayer(36, 14);
            WorkUntil(() => OrderReference("KitchenDish") != null);
            var stove = Owner(StoveId);
            var cooked = OrderReference("KitchenDish");
            var work = town.GetEntityPosition(courier);
            Assert.That(System.Math.Abs(work.x - 33) + System.Math.Abs(work.y - 10), Is.EqualTo(1));
            Assert.That(cooked.BlueprintName, Is.EqualTo("RoastedHearthbulb"));
            Assert.That(stove.GetPart<InventoryPart>().Objects.Single(), Is.SameAs(cooked));
            Assert.That(cooked.GetPart<PhysicsPart>().InInventory, Is.SameAs(stove));
            Assert.That(courier.GetPart<InventoryPart>().Objects.Contains(raw), Is.False);
            Assert.That(counter.GetPart<InventoryPart>().Objects, Is.Empty);
            Assert.That(player.GetPart<InventoryPart>().Objects.Contains(retained), Is.True);
            Assert.That(town.GetEntityCell(cloth), Is.SameAs(town.GetEntityCell(Owner("guest-supper-table"))));
            Assert.That(StoryletPart.Current.IsQuestCompleted(MorrowfastExpedition.QuestId), Is.True);

            var loaded = MorrowfastTestWorld.RoundTrip(manager, player, factory);
            manager = loaded.ZoneManager;
            town = manager.ActiveZone;
            SettlementRuntime.ActiveZone = town;
            player = loaded.Player;
            StoryletPart.LocalPlayer = player;
            BindOrder();
            stove = Owner(StoveId);
            var dish = OrderReference("KitchenDish");
            Assert.That(dish.ID, Is.EqualTo(cooked.ID));
            Assert.That(stove.GetPart<InventoryPart>().Objects.Single(), Is.SameAs(dish));
            Assert.That(order.PaidSeller, Is.SameAs(player));
            Assert.That(town.GetReadOnlyEntities().Single(e => e.ID == cloth.ID).GetIntProperty("MorrowfastDryGoodsReturned"), Is.EqualTo(1));

            MovePlayer(32, 11);
            var serving = Offer(stove, TakeServing);
            Assert.That(serving, Is.Not.Null);
            var stranger = MorrowfastTestWorld.Actor(factory, town, 33, 9);
            Assert.That(Offer(stove, TakeServing, stranger), Is.Null);
            Assert.That(Choose(stove, serving, stranger), Is.False);
            var wrongStove = Owner("kitchen-masonry-hearth");
            MovePlayer(51, 17);
            Assert.That(Offer(wrongStove, TakeServing), Is.Null);
            Assert.That(Choose(wrongStove, serving), Is.False);
            MovePlayer(32, 11);
            Assert.That(Choose(stove, serving), Is.True);
            Assert.That(Choose(stove, serving), Is.False);
            for (int i = 0; i < 6; i++) AIBoredEvent.Check(courier);
            Assert.That(stove.GetPart<InventoryPart>().Objects, Is.Empty);
            Assert.That(player.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == "RoastedHearthbulb"), Is.SameAs(dish));
            Assert.That(player.GetPart<InventoryPart>().Objects.Single(e => e.ID == retained.ID).GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(58));
        }

        [Test]
        public void TheTravelerCanStandBesideTheStoveWhileTheCookUsesAnotherSide()
        {
            SellFromTwo();
            AskCourier();
            SetDoor(true);
            MovePlayer(33, 11);
            var west = factory.CreateEntity("Wall");
            Assert.True(town.AddEntity(west, 32, 10));
            Assert.True(town.AddEntity(factory.CreateEntity("Wall"), 33, 9));
            WorkUntil(() => raw.GetPart<PhysicsPart>().InInventory == courier);
            for (int i = 0; i < 40; i++) AIBoredEvent.Check(courier);
            Assert.That(order.KitchenDish, Is.Null);
            Assert.That(raw.GetPart<PhysicsPart>().InInventory, Is.SameAs(courier));
            Assert.True(town.RemoveEntity(west));
            WorkUntil(() => order.KitchenDish != null);
            var at = town.GetEntityCell(courier);
            Assert.That((at.X, at.Y), Is.EqualTo((32, 10)));
            Assert.That(town.GetEntityPosition(player), Is.EqualTo((33, 11)));
            Assert.That(Owner(StoveId).GetPart<InventoryPart>().Objects.Single(), Is.SameAs(order.KitchenDish));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(58));
        }

        [Test]
        public void RemovingTheExactStoveBeforePickupKeepsThePaidBulbInCounterStock()
        {
            SellFromTwo();
            SetDoor(true);
            AskCourier();
            var stove = Owner(StoveId);
            MovePlayer(32, 10);
            Assert.That(stove.GetPart<MorrowfastPropPart>().TryRemove(player, town), Is.True);
            MovePlayer(36, 14);
            for (int i = 0; i < 40; i++) AIBoredEvent.Check(courier);

            Assert.That(town.GetEntityCell(stove), Is.Null);
            Assert.That(OrderReference("KitchenDish"), Is.Null);
            Assert.That(counter.GetPart<InventoryPart>().Objects.Single(), Is.SameAs(raw));
            Assert.That(raw.GetPart<PhysicsPart>().InInventory, Is.SameAs(counter));
            Assert.That(courier.GetPart<InventoryPart>().Objects.Contains(raw), Is.False);
            Assert.That(order.PaidSeller, Is.SameAs(player));
            Assert.That(order.Budget, Is.Zero);
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(58));
        }
    }
}
