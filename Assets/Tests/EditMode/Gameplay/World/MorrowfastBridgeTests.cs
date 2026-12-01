using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public sealed class MorrowfastBridgeTests
    {
        [Test] public void BridgeCanBeRemovedFromTheBankAndItsWaterSupportCloses()
        {
            var f=MorrowfastTestWorld.Factory();var z=new OverworldZoneManager(f,64).GetZone(MorrowfastSceneRuntime.ZoneID);var actor=MorrowfastTestWorld.Actor(f,z);
            var spec=MorrowfastSceneDefinition.Load().FindOwner("western-footbridge");var owner=MorrowfastSceneRuntime.FindOwner(z,spec.id);
            var reachable=MorrowfastTestWorld.Flood(z,actor);
            var bank=reachable.First(c=>!spec.bridgeSupport.Any(p=>p.x==c.x&&p.y==c.y)&&spec.bridgeSupport.Any(p=>Math.Abs(p.x-c.x)+Math.Abs(p.y-c.y)==1));
            z.MoveEntity(actor,bank.x,bank.y);
            Assert.IsTrue(owner.GetPart<MorrowfastPropPart>().TryRemove(actor,z),"The unoccupied crossing must be removable from either adjacent bank.");
            Assert.IsTrue(spec.bridgeSupport.All(c=>z.GetCell(c.x,c.y).BlocksMovement(actor)));
            Assert.IsFalse(z.GetCell(bank.x,bank.y).BlocksMovement(actor));
            Assert.IsFalse(owner.GetPart<MorrowfastPropPart>().TryRemove(actor,z));
        }
    }

    public sealed class MorrowfastBridgeFootingTests : FiftyWorldFixture
    {
        private const string BridgeId = "western-footbridge";
        private const BindingFlags PorterMethods = BindingFlags.Static | BindingFlags.NonPublic;

        private void EnterWestBank()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            var town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            Assert.That(MorrowfastSceneRuntime.IsActive(town), Is.True);
            Assert.That(Zone.TryTransferEntityTo(Actor, town, 22, 14), Is.True);
            Zone = town;
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
        }

        private (Entity worker, Entity box, Entity clay) LoadedPorter()
        {
            var worker = Place("GleanersPorter", 22, 13);
            var box = Factory.CreateEntity("LiningClayParcel");
            var clay = Factory.CreateEntity("PreparedLiningClay");
            clay.GetPart<StackerPart>().StackCount = 2;
            Assert.That(box.GetPart<ContainerPart>().AddItem(clay), Is.True);
            Assert.That(worker.GetPart<InventoryPart>().AddObject(box), Is.True);
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(worker));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(HandlingService.GetWeight(box), Is.EqualTo(5));
            return (worker, box, clay);
        }

        private (Cell tile, Entity owner, int volume)[] BridgePools()
        {
            var bridge = MorrowfastSceneDefinition.Load().FindOwner(BridgeId);
            Assert.That(bridge.bridgeSupport.Length, Is.EqualTo(6));
            return bridge.bridgeSupport.Select(p =>
            {
                var tile = Zone.GetCell(p.x, p.y);
                var owner = tile.Objects.Single(e => e.ID == $"morrowfast-terrain:{p.x}:{p.y}");
                var pool = owner.GetPart<LiquidPoolPart>();
                Assert.That(pool.LiquidId, Is.EqualTo("water"));
                Assert.That(pool.Volume, Is.GreaterThan(0));
                return (tile, owner, pool.Volume);
            }).ToArray();
        }

        private void AssertPoolsUnchanged((Cell tile, Entity owner, int volume)[] pools)
        {
            foreach (var (tile, owner, volume) in pools)
            {
                Assert.That(Zone.GetEntityCell(owner), Is.SameAs(tile));
                Assert.That(tile.Objects, Does.Contain(owner));
                Assert.That(owner.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(volume));
            }
        }

        private bool PorterCanStep(Entity worker, Cell tile) => (bool)typeof(LocalPorterPart)
            .GetMethod("ClearStep", PorterMethods).Invoke(null, new object[] { worker, Zone, tile });

        private bool? ObservePorterStep(Cell tile) => (bool?)typeof(LocalPorterPart)
            .GetMethod("ObserveApproachStep", PorterMethods).Invoke(null, new object[] { Zone, tile, Actor });

        [Test]
        public void VisibleDeckStepIsUnknownUntilTheRememberedBridgeAnchorIsVisible()
        {
            EnterWestBank();
            var (worker, _, _) = LoadedPorter();
            var deck = Zone.GetCell(23, 14);
            var anchor = Zone.GetEntityCell(MorrowfastSceneRuntime.FindOwner(Zone, BridgeId));
            Assert.That(anchor, Is.Not.SameAs(deck));
            deck.Explored = deck.IsVisible = true;
            anchor.Explored = true;
            anchor.IsVisible = false;

            Assert.That(PorterCanStep(worker, deck), Is.True);
            Assert.That(ObservePorterStep(deck), Is.Null);

            anchor.IsVisible = true;
            Assert.That(ObservePorterStep(deck), Is.True);
        }

        [Test]
        public void IndependentFiniteWaterFilmOnTheDeckBlocksFreightAndStillContactsOrdinaryFeet()
        {
            EnterWestBank();
            var (worker, _, _) = LoadedPorter();
            var deck = Zone.GetCell(23, 14);
            var pools = BridgePools();
            Assert.That(PorterCanStep(worker, deck), Is.True);

            var film = Factory.CreateEntity("PouredLiquidPool");
            var finite = new FiniteLiquidFilmPart { SourceActorId = Actor.ID, ThrowSerial = "bridge-film" };
            film.AddPart(finite);
            var water = film.GetPart<LiquidPoolPart>();
            water.LiquidId = "water";
            water.Volume = 2;
            Assert.That(Zone.AddEntity(film, deck.X, deck.Y), Is.True);
            Assert.That(Zone.TileState.Get(deck.X, deck.Y).Coatings.Count(c => c.Id == "water"), Is.EqualTo(2));

            Assert.That(PorterCanStep(worker, deck), Is.False);
            Assert.That(MovementSystem.TryMoveDetailed(Actor, Zone, 1, 0).Moved, Is.True);
            Assert.That(Zone.GetEntityCell(Actor), Is.SameAs(deck));
            Assert.That(Actor.HasEffect<LiquidCoveredEffect>(), Is.True);
            Assert.That(water.Volume, Is.EqualTo(1));
            Assert.That(finite.IsActive, Is.True);
            AssertPoolsUnchanged(pools);
        }

        [Test]
        public void LoadedPorterCanPlanAndWalkAllSixRealDeckTilesWithoutChangingTheirWaterOrCargo()
        {
            EnterWestBank();
            Assert.That(Zone.MoveEntity(Actor, 21, 14), Is.True);
            var (worker, box, clay) = LoadedPorter();
            Assert.That(Zone.MoveEntity(worker, 22, 14), Is.True);
            var pools = BridgePools();
            foreach (var (tile, _, _) in pools)
                Assert.That(PorterCanStep(worker, tile), Is.True, $"Deck step at ({tile.X},{tile.Y})");

            var routeToCell = typeof(LocalPorterPart).GetMethod("RouteToCell", PorterMethods);
            var eastBank = Zone.GetCell(26, 14);
            var route = (List<Cell>)routeToCell.Invoke(null, new object[]
                { worker, Zone.GetCell(27, 14), Zone, new Func<Cell, bool>(cell => cell == eastBank), null, Type.Missing });
            Assert.That(route, Is.Not.Null);
            Assert.That(route.Select(cell => (cell.X, cell.Y)).ToArray(),
                Is.EqualTo(new[] { (23, 14), (24, 14), (25, 14), (26, 14) }));

            foreach (var step in route.Concat(new[] { Zone.GetCell(26, 13), Zone.GetCell(25, 13),
                Zone.GetCell(24, 13), Zone.GetCell(23, 13), Zone.GetCell(22, 13) }))
            {
                var at = Zone.GetEntityCell(worker);
                Assert.That(PorterCanStep(worker, step), Is.True);
                Assert.That(MovementSystem.TryMoveDetailed(worker, Zone, step.X - at.X, step.Y - at.Y).Moved, Is.True);
                Assert.That(worker.HasEffect<WetEffect>(), Is.False);
                Assert.That(worker.HasEffect<LiquidCoveredEffect>(), Is.False);
            }
            Assert.That(worker.GetPart<InventoryPart>().Objects.Single(), Is.SameAs(box));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(worker));
            AssertPoolsUnchanged(pools);
        }

        [Test]
        public void OrdinaryStepsStayDryOnTheDeckAndStillTouchAnExposedBankPool()
        {
            EnterWestBank();
            var pools = BridgePools();
            Assert.That(MovementSystem.TryMoveDetailed(Actor, Zone, 1, 0).Moved, Is.True);
            Assert.That(Zone.GetEntityPosition(Actor), Is.EqualTo((23, 14)));
            Assert.That(Actor.HasEffect<WetEffect>(), Is.False);
            Assert.That(Actor.HasEffect<LiquidCoveredEffect>(), Is.False);

            var exposed = Zone.GetCell(22, 14);
            var bankPool = Pool(7, "water", exposed.X, exposed.Y);
            Assert.That(Zone.GetEntityCell(bankPool), Is.SameAs(exposed));
            Assert.That(MovementSystem.TryMoveDetailed(Actor, Zone, -1, 0).Moved, Is.True);
            Assert.That(Zone.GetEntityCell(Actor), Is.SameAs(exposed));
            Assert.That(Actor.HasEffect<WetEffect>(), Is.True);
            Assert.That(Actor.HasEffect<LiquidCoveredEffect>(), Is.True);
            AssertPoolsUnchanged(pools);
        }

        [Test]
        public void SessionRoundTripKeepsTheSixRiverPoolsAndTheDeckDry()
        {
            EnterWestBank();
            var manager = WorldLocationContext.For(Zone);
            var savedPools = BridgePools().Select(p => (p.tile.X, p.tile.Y, p.owner.ID, p.volume)).ToArray();
            Assert.That(MovementSystem.TryMoveDetailed(Actor, Zone, 1, 0).Moved, Is.True);
            Assert.That(Actor.HasEffect<LiquidCoveredEffect>(), Is.False);
            Clock.AddEntity(Actor);

            var saved = GameSessionState.Capture("bridge-test", "bridge-test", manager, Clock, Actor);
            var loaded = HotbarSaveFixture.RoundTrip(saved);
            Zone = loaded.ZoneManager.ActiveZone;
            SettlementRuntime.ActiveZone = Zone;
            Assert.That(MorrowfastSceneRuntime.IsActive(Zone), Is.True);
            Assert.That(loaded.Player, Is.Not.SameAs(Actor));
            Actor = loaded.Player;
            Assert.That(Zone.GetEntityPosition(Actor), Is.EqualTo((23, 14)));
            Assert.That(Actor.HasEffect<LiquidCoveredEffect>(), Is.False);
            Assert.That(BridgePools().Select(p => (p.tile.X, p.tile.Y, p.owner.ID, p.volume)).ToArray(),
                Is.EqualTo(savedPools));

            Assert.That(MovementSystem.TryMoveDetailed(Actor, Zone, 1, 0).Moved, Is.True);
            Assert.That(Zone.GetEntityPosition(Actor), Is.EqualTo((24, 14)));
            Assert.That(Actor.HasEffect<WetEffect>(), Is.False);
            Assert.That(Actor.HasEffect<LiquidCoveredEffect>(), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RemovingOrDisplacingTheExactBridgeClosesTheOldDeckWithoutRemovingWater(bool displaced)
        {
            EnterWestBank();
            var (worker, _, _) = LoadedPorter();
            var pools = BridgePools();
            var bridge = MorrowfastSceneRuntime.FindOwner(Zone, BridgeId);
            Assert.That(PorterCanStep(worker, Zone.GetCell(23, 14)), Is.True);
            if (displaced) Assert.That(Zone.MoveEntity(bridge, 28, 14), Is.True);
            else Assert.That(bridge.GetPart<MorrowfastPropPart>().TryRemove(Actor, Zone), Is.True);

            foreach (var (tile, _, _) in pools)
                Assert.That(PorterCanStep(worker, tile), Is.False);
            Assert.That(MovementSystem.TryMoveDetailed(Actor, Zone, 1, 0).Moved, Is.False);
            Assert.That(Zone.GetEntityPosition(Actor), Is.EqualTo((22, 14)));
            AssertPoolsUnchanged(pools);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AdditionalSpillOrSolidOnTheDeckStillVetoesLoadedFooting(bool spill)
        {
            EnterWestBank();
            var (worker, _, _) = LoadedPorter();
            var deck = Zone.GetCell(23, 14);
            var pools = BridgePools();
            Assert.That(PorterCanStep(worker, deck), Is.True);
            var added = spill ? Pool(7, "water", deck.X, deck.Y) : Place("Wall", deck.X, deck.Y);
            Assert.That(PorterCanStep(worker, deck), Is.False);
            Assert.That(MovementSystem.TryMoveDetailed(Actor, Zone, 1, 0).Moved, Is.EqualTo(spill));
            Assert.That(Actor.HasEffect<LiquidCoveredEffect>(), Is.EqualTo(spill));
            Assert.That(Zone.GetEntityCell(added), Is.SameAs(deck));
            if (spill) Assert.That(added.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(7));
            AssertPoolsUnchanged(pools);
        }
    }
}
