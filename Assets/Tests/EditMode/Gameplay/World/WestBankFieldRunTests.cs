using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class WestBankFieldRunTests
    {
        private const string FieldCourierId = "morrowfast-owner:allotment-courier";
        private const BindingFlags StaticMethods = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private EntityFactory factory;
        private OverworldZoneManager manager;
        private TurnManager turns;
        private Zone field, town, previousZone;
        private Entity player, runner, bulb;
        private WestBankProduceOrderPart order;

        [SetUp]
        public void GenerateWorld()
        {
            previousZone = SettlementRuntime.ActiveZone;
            factory = MorrowfastTestWorld.Factory();
            manager = OverworldZoneManager.CreateDetached(factory, 65, true);
            town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            field = manager.GetZone(RepairCultivationSite.ZoneID);
            manager.SetActiveZone(field);
            SettlementRuntime.ActiveZone = field;
            order = town.GetReadOnlyEntities().Single(e => e.ID == WestBankProduceOrderPart.PostID)
                .GetPart<WestBankProduceOrderPart>();
            runner = field.GetReadOnlyEntities().SingleOrDefault(e => e.ID == FieldCourierId);
            Assert.That(runner, Is.Not.Null, "The native western allotment should have its own carrier.");
            Assert.That(ReferenceField(order, "FieldCourier"), Is.SameAs(runner));
            Assert.That(runner, Is.Not.SameAs(order.Courier));
        }

        [TearDown]
        public void RestoreActiveZone() => SettlementRuntime.ActiveZone = previousZone;

        private static Entity ReferenceField(Part part, string name)
        {
            var member = part.GetType().GetField(name);
            Assert.That(member, Is.Not.Null, $"The order must preserve its {name}.");
            return (Entity)member.GetValue(part);
        }

        private static bool Ready(Entity courier)
        {
            var role = courier.GetPart<WestBankProduceCourierPart>();
            var member = role.GetType().GetField("ReadyToCross");
            Assert.That(member, Is.Not.Null, "The carrier should arm an exact crossing on an ordinary turn.");
            return (bool)member.GetValue(role);
        }

        private Cell BookAndReadyAtTheEdge()
        {
            var at = field.GetEntityPosition(runner);
            Assert.That(field.GetReadOnlyEntities().Any(e => e.GetProperty(RepairCultivationSite.RoleKey) == "notice"), Is.True);
            var approach = MorrowfastTestWorld.Cardinal.Select(delta => field.GetCell(at.x + delta.x, at.y + delta.y))
                .First(cell => cell != null && !cell.BlocksMovement() && !cell.Occupants.Any(e => e.HasTag("Creature")));
            player = MorrowfastTestWorld.Actor(factory, field, approach.X, approach.Y);
            var runnerCell = field.GetEntityCell(runner);
            runnerCell.IsVisible = runnerCell.Explored = true;
            TradeSystem.SetDrams(player, 50);
            bulb = factory.CreateEntity("Hearthbulb");
            Assert.That(player.GetPart<InventoryPart>().AddObject(bulb), Is.True);
            var send = WorldInteractionSystem.GatherCellActions(runner, runnerCell, player)
                .SingleOrDefault(row => row.Name == "WestBankSendHearthbulb" && !row.IsDisabled);
            Assert.That(send, Is.Not.Null, "A real carried raw bulb should have a send offer at the field carrier.");
            var booked = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(send.Via ?? runner, send.Command), player, field);
            Assert.That(booked.Success, Is.True, booked.ErrorMessage);
            Assert.That(order.PendingCrop, Is.SameAs(bulb));
            Assert.That(order.PendingSeller, Is.SameAs(player));
            Assert.That(ReferenceField(order, "PendingCarrier"), Is.SameAs(runner));
            Assert.That(bulb.GetPart<PhysicsPart>().InInventory, Is.SameAs(runner));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));

            // Stage the already-loaded actor at the surveyed edge. Its ordinary turn must arm the crossing.
            Assert.That(field.GetCell(79, 21).BlocksMovement(runner), Is.False);
            Assert.That(field.MoveEntity(runner, 79, 21), Is.True);
            Assert.That(field.MoveEntity(player, 79, 22), Is.True);
            turns = new TurnManager();
            turns.AddEntity(player);
            turns.AddEntity(runner);
            Assert.That(Ready(runner), Is.False);
            AIBoredEvent.Check(runner);
            Assert.That(Ready(runner), Is.True);
            turns.ProcessUntilPlayerTurn();
            Assert.That(turns.CurrentActor, Is.SameAs(player));
            Assert.That(field.GetEntityPosition(runner), Is.EqualTo((79, 21)));
            return field.GetEntityCell(player);
        }

        private ZoneTransitionResult CrossPlayer(Cell departure)
        {
            var result = ZoneTransitionSystem.TransitionPlayer(player, field, TransitionDirection.East,
                departure.X, departure.Y, manager, manager.WorldMap);
            Assert.That(result.Success, Is.True, result.ErrorReason);
            Assert.That(result.NewZone, Is.SameAs(town));
            Assert.That(town.GetEntityPosition(player), Is.EqualTo((0, 22)));
            Assert.That(manager.ActiveZone, Is.SameAs(field));
            return result;
        }

        private bool TryCrossRunner(Cell departure, TransitionDirection direction, ZoneTransitionResult result)
        {
            var method = typeof(WestBankProduceOrderPart).Assembly.GetType("CavesOfOoo.Core.WestBankFieldRun")
                ?.GetMethod("TryCross", StaticMethods);
            Assert.That(method, Is.Not.Null, "The ordinary player transition needs an exact carrier crossing seam.");
            return (bool)method.Invoke(null, new object[] { player, field, departure, direction, result, turns });
        }

        private void AssertStillUnpaid()
        {
            Assert.That(order.Budget, Is.EqualTo(8));
            Assert.That(order.PaidSeller, Is.Null);
            Assert.That(order.ReceivedCrop, Is.Null);
            Assert.That(order.PendingCrop, Is.SameAs(bulb));
            Assert.That(ReferenceField(order, "PendingCarrier"), Is.SameAs(runner));
            Assert.That(bulb.GetPart<PhysicsPart>().InInventory, Is.SameAs(runner));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(50));
        }

        [Test]
        public void BlockedExactLandingKeepsTheBookedCourierAndBulbInTheField()
        {
            var before = TurnManager.Active;
            try
            {
                var departure = BookAndReadyAtTheEdge();
                var wall = factory.CreateEntity("Wall");
                Assert.That(town.AddEntity(wall, 0, 21), Is.True);
                Assert.That(town.GetCell(0, 21).BlocksMovement(runner), Is.True);
                var result = CrossPlayer(departure);

                Assert.That(TryCrossRunner(departure, TransitionDirection.East, result), Is.False);
                Assert.That(field.GetEntityPosition(runner), Is.EqualTo((79, 21)));
                Assert.That(town.GetEntityCell(runner), Is.Null);
                Assert.That(runner.GetPart<BrainPart>().CurrentZone, Is.SameAs(field));
                Assert.That(Ready(runner), Is.True);
                AssertStillUnpaid();
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, before); }
        }

        [Test]
        public void ExactCrossingPreservesCarrierCargoAndTurnRegistrationAcrossARealSessionRoundTrip()
        {
            using var native = new HotbarSaveFixture(true, false);
            var departure = BookAndReadyAtTheEdge();
            var result = CrossPlayer(departure);
            Assert.That(TryCrossRunner(departure, TransitionDirection.North, result), Is.False);
            Assert.That(field.GetEntityPosition(runner), Is.EqualTo((79, 21)));
            AssertStillUnpaid();
            Assert.That(TryCrossRunner(departure, TransitionDirection.East, result), Is.True);
            Assert.That(TryCrossRunner(departure, TransitionDirection.East, result), Is.False);
            Assert.That(field.GetEntityCell(runner), Is.Null);
            Assert.That(town.GetEntityPosition(runner), Is.EqualTo((0, 21)));
            Assert.That(runner.GetPart<BrainPart>().CurrentZone, Is.SameAs(town));
            Assert.That(Ready(runner), Is.False);
            Assert.That(manager.ActiveZone, Is.SameAs(field));
            AssertStillUnpaid();

            var state = GameSessionState.Capture("west-field-test", "west-field-test", manager, turns, player);
            native.BindOld(state);
            typeof(InputHandler).GetMethod("CompleteZoneTransition", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(native.Input, new object[] { result, false });
            Assert.That(manager.ActiveZone, Is.SameAs(town));
            Assert.That(turns.Entities.Count(actor => actor == runner), Is.EqualTo(1));

            using var stream = new MemoryStream();
            state = GameSessionState.Capture("west-field-test", "west-field-test", manager, turns, player);
            state.Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, factory));
            var restoredTown = loaded.ZoneManager.ActiveZone;
            var restoredField = loaded.ZoneManager.CachedZones[field.ZoneID];
            var restoredRunner = restoredTown.GetReadOnlyEntities().Single(e => e.ID == FieldCourierId);
            var restoredOrder = restoredTown.GetReadOnlyEntities().Single(e => e.ID == WestBankProduceOrderPart.PostID)
                .GetPart<WestBankProduceOrderPart>();
            Assert.That(restoredField.GetReadOnlyEntities().Any(e => e.ID == FieldCourierId), Is.False);
            Assert.That(restoredTown.GetEntityPosition(restoredRunner), Is.EqualTo((0, 21)));
            Assert.That(restoredTown.GetEntityPosition(loaded.Player), Is.EqualTo((0, 22)));
            Assert.That(restoredRunner.GetPart<BrainPart>().CurrentZone, Is.SameAs(restoredTown));
            Assert.That(loaded.TurnManager.Entities.Count(actor => actor == restoredRunner), Is.EqualTo(1));
            Assert.That(ReferenceField(restoredOrder, "FieldCourier"), Is.SameAs(restoredRunner));
            Assert.That(ReferenceField(restoredOrder, "PendingCarrier"), Is.SameAs(restoredRunner));
            Assert.That(restoredOrder.PendingSeller, Is.SameAs(loaded.Player));
            Assert.That(restoredOrder.PendingCrop.ID, Is.EqualTo(bulb.ID));
            Assert.That(restoredRunner.GetPart<InventoryPart>().Objects.Single(item => item.ID == bulb.ID),
                Is.SameAs(restoredOrder.PendingCrop));
            Assert.That(TradeSystem.GetDrams(loaded.Player), Is.EqualTo(50));
        }
    }
}
