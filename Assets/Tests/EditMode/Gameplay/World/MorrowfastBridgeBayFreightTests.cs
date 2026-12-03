using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class MorrowfastBridgeBayFreightTests : FiftyWorldFixture
    {
        Entity Owner(string component) => MorrowfastSceneRuntime.FindOwner(Zone, component);

        InventoryAction[] Offers(Entity target, string prefix) => WorldInteractionSystem
            .GatherCellActions(target, Zone.GetEntityCell(target), Actor)
            .Where(row => !row.IsDisabled && row.Command.StartsWith(prefix, System.StringComparison.Ordinal)).ToArray();

        bool Act(Entity target, string command) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(target, command), Actor, Zone).Success;

        [Test]
        public void RelayingTheSavedBayCompletesTheSameFishOrderAndPaysEachWorkerOnce()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            var town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            Assert.That(Zone.TryTransferEntityTo(Actor, town, 20, 15), Is.True);
            Zone = town;
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            var campBox = Factory.CreateEntity("CampBox");
            var fish = Factory.CreateEntity("LakePerch");
            Assert.That(Pack.AddObject(campBox) && Pack.AddObject(fish), Is.True);
            var verge = town.GetCell(21, 15);
            verge.Explored = verge.IsVisible = true;
            var ground = verge.Objects.Single(e => e.HasTag(MorrowfastSceneRuntime.TerrainTag));
            var place = WorldInteractionSystem.GatherCellActions(ground, verge, Actor)
                .Single(a => a.Name == "SetDownFixture" && a.Via == campBox);
            Assert.That(Act(campBox, place.Command), Is.True);
            Assert.That(InventorySystem.ExecuteCommand(new PutInContainerCommand(campBox, fish), Actor, town).Success, Is.True);
            var buyer = Owner("southern-food-vendor");
            var order = buyer.GetPart<MerchantPickupPart>();
            Assert.That(town.MoveEntity(Actor, 48, 20), Is.True);
            Assert.That(Act(buyer, Offers(buyer, "MerchantPickupBook|").Single().Command), Is.True);
            var orderId = order.OrderID;
            int escrow = order.Escrow, fare = order.Fare, price = order.Price;
            int startingWages = TradeSystem.GetDrams(order.Worker), purse = TradeSystem.GetDrams(Actor);
            Assert.That(town.MoveEntity(Actor, 48, 21), Is.True);
            for (int i = 0; i < 40 && order.Phase != MerchantPickupPhase.Carrying; i++) AIBoredEvent.Check(order.Worker);
            Assert.That(order.Cargo, Is.SameAs(fish));
            Assert.That(fish.GetPart<PhysicsPart>().InInventory, Is.SameAs(order.Worker));
            Assert.That(town.GetEntityPosition(order.Worker).x, Is.LessThan(24));
            var deck = Owner("western-footbridge");
            Assert.That(town.MoveEntity(Actor, 23, 13), Is.True);
            town.GetEntityCell(deck).IsVisible = town.GetEntityCell(deck).Explored = true;
            Assert.That(Act(deck, Offers(deck, MorrowfastBridgeBay.LiftCommand).Single().Command), Is.True);
            Assert.That(town.MoveEntity(Actor, 48, 21), Is.True);
            for (int i = 0; i < 80; i++) AIBoredEvent.Check(order.Worker);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Carrying));
            Assert.That(order.Escrow, Is.EqualTo(escrow));
            Assert.That(order.Payout, Is.Zero);
            Assert.That(TradeSystem.GetDrams(order.Worker), Is.EqualTo(startingWages));
            Clock.AddEntity(Actor);
            using var stream = new MemoryStream();
            GameSessionState.Capture("west-bridge-order", "test", manager, Clock, Actor).Save(new SaveWriter(stream));
            stream.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(stream, Factory));
            Zone = restored.ZoneManager.ActiveZone;
            SettlementRuntime.ActiveZone = Zone;
            Actor = restored.Player;
            deck = Owner("western-footbridge");
            buyer = Owner("southern-food-vendor");
            order = buyer.GetPart<MerchantPickupPart>();
            Assert.That(order.OrderID, Is.EqualTo(orderId));
            Assert.That(order.Cargo.ID, Is.EqualTo(fish.ID));
            Assert.That(order.Cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(order.Worker));
            Assert.That(deck.GetPart<MorrowfastPropPart>().MiddleBayLifted, Is.True);
            Assert.That(Zone.MoveEntity(Actor, 25, 13), Is.True);
            Zone.GetEntityCell(deck).IsVisible = Zone.GetEntityCell(deck).Explored = true;
            Assert.That(Act(deck, Offers(deck, MorrowfastBridgeBay.RelayCommand).Single().Command), Is.True);
            Assert.That(Zone.MoveEntity(Actor, 48, 21), Is.True);
            for (int i = 0; i < 80 && order.Phase != MerchantPickupPhase.Delivered; i++) AIBoredEvent.Check(order.Worker);
            Assert.That(order.Phase, Is.EqualTo(MerchantPickupPhase.Delivered));
            Assert.That(order.Cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(buyer));
            Assert.That(order.Escrow, Is.Zero);
            Assert.That(TradeSystem.GetDrams(order.Worker), Is.EqualTo(startingWages + fare));
            Assert.That(order.Payout, Is.EqualTo(price));
            Assert.That(Zone.MoveEntity(Actor, 48, 20), Is.True);
            var payment = Offers(buyer, "MerchantPickupPay|").Single().Command;
            Assert.That(Act(buyer, payment), Is.True);
            Assert.That(Act(buyer, payment), Is.False);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(purse + price));
        }
    }
}
