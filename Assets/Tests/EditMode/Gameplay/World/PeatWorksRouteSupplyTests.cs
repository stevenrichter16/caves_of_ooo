using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class PeatWorksRouteSupplyTests : FiftyWorldFixture
    {
        private HaulingContentScope scope;
        private Entity cutter, cargo, supply, flask, pool, southWall;
        private PeatWorksClayOrderPart order;

        [SetUp]
        public void BookTheNativeClayOrder()
        {
            RepairRecipeRegistry.ResetForTests();
            scope = new HaulingContentScope();
            scope.Seed(64);
            Factory = scope.Factory;
            var world = OverworldZoneManager.CreateDetached(Factory, 64, true);
            world.SetActiveZone(SoddenDistrictPlan.WorksZoneID);
            var works = world.ActiveZone;
            Assert.That(Zone.TryTransferEntityTo(Actor, works, 41, 3), Is.True);
            Zone = works;
            SettlementRuntime.ActiveZone = works;
            cutter = works.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
            foreach (var other in works.GetReadOnlyEntities().Where(e => e.HasTag("Creature") && e != Actor && e != cutter).ToArray())
                Assert.That(works.RemoveEntity(other), Is.True);
            foreach (var (x, y) in new[] { (40, 3), (41, 3), (41, 4), (55, 4), (55, 5), (56, 5) })
                Expose(x, y);
            var still = Install("CampStill", "south");
            var loadingBox = Install("CampBox", "west");
            Choose(still, Row(still, "PlanFieldPickup"));
            cargo = Carry("FireClay");
            Assert.That(InventorySystem.PutInContainer(Actor, loadingBox, cargo), Is.True);
            Assert.That(Zone.MoveEntity(Actor, 55, 4), Is.True);
            Choose(cutter, Row(cutter, "BookPeatClay"));
            order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            Assert.That(order.Phase, Is.EqualTo(PeatClayOrderPhase.AwaitingPickup));
        }

        private void PrepareStop()
        {
            Assert.That(Zone.MoveEntity(Actor, 63, 7), Is.True);
            for (int turn = 0; turn < 40 && order.Phase == PeatClayOrderPhase.AwaitingPickup; turn++)
                AIBoredEvent.Check(cutter);
            Assert.That(order.Phase, Is.EqualTo(PeatClayOrderPhase.Returning));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(cutter));

            // Use an empty part of the real shed to control the two return paths.
            // The buyer, order, loading placement, payout and home are all native.
            Assert.That(Zone.MoveEntity(Actor, 50, 6), Is.True);
            Expose(50, 5);
            supply = Install("CampBox", "north");
            flask = Carry("LiquidFlask");
            Assert.That(InventorySystem.PutInContainer(Actor, supply, flask), Is.True);
            pool = Factory.CreateEntity("PouredLiquidPool");
            var liquid = pool.GetPart<LiquidPoolPart>();
            liquid.LiquidId = "bog-mire";
            liquid.Volume = 12;
            liquid.Initialize();
            Assert.That(Zone.AddEntity(pool, 52, 5), Is.True);
            foreach (int y in new[] { 4, 6, 7, 8 }) Place("StoneWall", 52, y);
            var northernBypass = Zone.GetCell(52, 3);
            if (!northernBypass.BlocksMovement() && !northernBypass.Objects.Any(e => e.HasPart<LiquidPoolPart>()))
                Place("StoneWall", 52, 3);
            southWall = Zone.GetCell(52, 6).Objects.Single(e => e.BlueprintName == "StoneWall");
            Expose(52, 5);
            Expose(51, 5);
            Assert.That(Zone.MoveEntity(cutter, 51, 5), Is.True);
        }

        [TearDown]
        public void DisposeContent()
        {
            scope?.Dispose();
            RepairRecipeRegistry.ResetForTests();
        }

        private void Expose(int x, int y)
        {
            var cell = Zone.GetCell(x, y);
            cell.IsVisible = cell.Explored = true;
        }

        private Entity Install(string blueprint, string direction)
        {
            var item = Carry(blueprint);
            var row = InventorySystem.GetActions(Actor, item).Single(action => action.Name == "SetDownFixture"
                && !action.IsDisabled && action.Display == "set down " + direction);
            Choose(item, row);
            return item;
        }

        private InventoryAction Row(Entity target, string name) => WorldInteractionSystem
            .GatherCellActions(target, Zone.GetEntityCell(target), Actor)
            .SingleOrDefault(row => row.Name == name && !row.IsDisabled);

        private void Choose(Entity target, InventoryAction row)
        {
            Assert.That(row, Is.Not.Null);
            Assert.That(InventorySystem.PerformAction(Actor, row.Via ?? target, row.Command, Zone), Is.True);
        }

        private void Authorize()
        {
            var row = WorldInteractionSystem.GatherCellActions(supply, Zone.GetEntityCell(supply), Actor)
                .SingleOrDefault(action => action.Name == "AuthorizePeatRouteSupply" && !action.IsDisabled
                    && action.Command.StartsWith($"PeatRouteSupply|{supply.ID}|{flask.ID}|{pool.ID}|", StringComparison.Ordinal));
            Assert.That(row, Is.Not.Null, "The seller beside the exact installed supply box can authorize this visible shortcut.");
            Assert.That(row.Command, Does.StartWith("PeatRouteSupply|"));
            Choose(supply, row);
        }

        private void AssertCustody()
        {
            Assert.That(order.Cargo, Is.SameAs(cargo));
            Assert.That(order.Stock.GetPart<PhysicsPart>().InInventory, Is.SameAs(cutter));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(cutter));
            Assert.That(flask.GetPart<PhysicsPart>().InInventory, Is.SameAs(supply));
            Assert.That(supply.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(flask));
            Assert.That(order.Escrow, Is.Zero);
            Assert.That(order.Payout, Is.EqualTo(16));
        }

        [Test]
        public void RessaDrawsTheExactMireIntoTheInstalledFlaskThenWalksOnTheNextTurn()
        {
            PrepareStop();
            Authorize();
            int money = TradeSystem.GetDrams(Actor);
            AIBoredEvent.Check(cutter);

            Assert.That(Zone.GetEntityPosition(cutter), Is.EqualTo((51, 5)));
            Assert.That(Zone.GetEntityCell(pool), Is.Null);
            Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.Zero);
            Assert.That(Zone.TileState.HasCoating(52, 5, "bog-mire"), Is.False);
            var vessel = flask.GetPart<LiquidVesselPart>();
            Assert.That((vessel.Volume, vessel.LiquidId), Is.EqualTo((12, "bog-mire")));
            AssertCustody();

            AIBoredEvent.Check(cutter);
            Assert.That(Zone.GetEntityPosition(cutter), Is.EqualTo((52, 5)));
            for (int turn = 0; turn < 15 && order.Phase == PeatClayOrderPhase.Returning; turn++)
                AIBoredEvent.Check(cutter);
            Assert.That(order.Phase, Is.EqualTo(PeatClayOrderPhase.Delivered));
            Assert.That(vessel.Volume, Is.EqualTo(12));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(money));
            AssertCustody();
        }

        [Test]
        public void ContinueRetainsTheExactAuthorizedPoolFlaskAndLoadedOrderBeforeTheDrain()
        {
            PrepareStop();
            Authorize();
            string orderId = order.OrderID;
            string supplyId = supply.ID;
            string flaskId = flask.ID;
            string poolId = pool.ID;
            string cargoId = cargo.ID;
            int money = TradeSystem.GetDrams(Actor);

            using var archive = new MemoryStream();
            GameSessionState.Capture("peat-supply-reload", "test", WorldLocationContext.For(Zone), null, Actor)
                .Save(new SaveWriter(archive));
            archive.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(archive, Factory));
            Zone = loaded.ZoneManager.ActiveZone;
            SettlementRuntime.ActiveZone = Zone;
            Actor = loaded.Player;
            order = Zone.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            cutter = order.Buyer;
            cargo = order.Cargo;
            supply = Zone.GetReadOnlyEntities().Single(e => e.ID == supplyId);
            pool = Zone.GetReadOnlyEntities().Single(e => e.ID == poolId);
            flask = supply.GetPart<ContainerPart>().Contents.Single(e => e.ID == flaskId);
            Assert.That(order.OrderID, Is.EqualTo(orderId));
            Assert.That(cargo.ID, Is.EqualTo(cargoId));
            Assert.That(order.Seller, Is.SameAs(Actor));
            Assert.That(order.Phase, Is.EqualTo(PeatClayOrderPhase.Returning));
            Assert.That(Zone.GetEntityPosition(cutter), Is.EqualTo((51, 5)));
            Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(12));
            Assert.That(flask.GetPart<LiquidVesselPart>().Volume, Is.Zero);
            AssertCustody();

            AIBoredEvent.Check(cutter);
            Assert.That(Zone.GetEntityPosition(cutter), Is.EqualTo((51, 5)));
            Assert.That(Zone.GetEntityCell(pool), Is.Null);
            Assert.That(flask.GetPart<LiquidVesselPart>().Volume, Is.EqualTo(12));
            AIBoredEvent.Check(cutter);
            Assert.That(Zone.GetEntityPosition(cutter), Is.EqualTo((52, 5)));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(money));
            AssertCustody();
        }

        [TestCase("private")]
        [TestCase("moved")]
        [TestCase("reinstalled")]
        [TestCase("full")]
        [TestCase("too-small")]
        [TestCase("projected")]
        [TestCase("equal-route")]
        public void AChangedOrUselessSupplyStopLeavesThePoolAndTheFlaskAsTheyWere(string reason)
        {
            PrepareStop();
            if (reason != "private") Authorize();
            var vessel = flask.GetPart<LiquidVesselPart>();
            if (reason == "moved") Assert.That(Zone.MoveEntity(supply, 50, 4), Is.True);
            if (reason == "reinstalled") supply.GetPart<PackableFixturePart>().PlacementSerial++;
            if (reason == "full") { vessel.LiquidId = "water"; vessel.Volume = vessel.Capacity; }
            if (reason == "too-small") vessel.Capacity = 11;
            if (reason == "projected")
            {
                var film = Factory.CreateEntity("PouredLiquidPool");
                film.AddPart(new FiniteLiquidFilmPart { SourceActorId = Actor.ID, ThrowSerial = "route-supply-test" });
                film.GetPart<LiquidPoolPart>().LiquidId = "bog-mire";
                film.GetPart<LiquidPoolPart>().Volume = 2;
                Assert.That(Zone.AddEntity(film, 52, 5), Is.True);
            }
            if (reason == "equal-route")
            {
                Assert.That(Zone.RemoveEntity(southWall), Is.True);
                Assert.That(Zone.MoveEntity(cutter, 51, 6), Is.True);
            }
            var prior = (vessel.Volume, vessel.LiquidId);
            AIBoredEvent.Check(cutter);

            Assert.That(Zone.GetEntityPosition(pool), Is.EqualTo((52, 5)));
            Assert.That(pool.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(12));
            Assert.That((vessel.Volume, vessel.LiquidId), Is.EqualTo(prior));
            AssertCustody();
        }
    }
}
