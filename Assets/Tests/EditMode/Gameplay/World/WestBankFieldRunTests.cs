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
        private TurnManager turns, previousTurns;
        private Zone field, town, previousZone;
        private Entity player, runner, bulb;
        private WestBankProduceOrderPart order;

        [SetUp]
        public void GenerateWorld()
        {
            previousZone = SettlementRuntime.ActiveZone;
            previousTurns = TurnManager.Active;
            factory = MorrowfastTestWorld.Factory();
            OpenMarket(65);
        }

        private void OpenMarket(int seed)
        {
            manager = OverworldZoneManager.CreateDetached(factory, seed, true);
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
        public void RestoreActiveZone()
        {
            SettlementRuntime.ActiveZone = previousZone;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previousTurns);
        }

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

        private Cell DisplacedFieldCourier()
        {
            // The carrier paced away after witnessing a fight. At (58,6) even an
            // empty field needs 36 cardinal steps to reach her crossing at (79,21).
            OpenMarket(685662119);
            var home = field.GetEntityCell(runner);
            Assert.True(field.MoveEntity(runner, 58, 6));
            player = MorrowfastTestWorld.Actor(factory, field, 59, 5);
            bulb = factory.CreateEntity("Hearthbulb");
            Assert.True(player.GetPart<InventoryPart>().AddObject(bulb));
            return home;
        }

        private InventoryAction Delivery()
        {
            var here = field.GetEntityCell(runner);
            here.Explored = here.IsVisible = true;
            return WorldInteractionSystem.GatherCellActions(runner, here, player)
                .Single(row => row.Name == "WestBankSendHearthbulb");
        }

        [Test] public void DisplacedNellWalksBackAndCanBookTheSameBulb()
        {
            var home = DisplacedFieldCourier();
            var row = Delivery();
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason, Does.Contain("crossing").And.Contain("allotment").And.Not.Contain("room"));
            for (int i = 0; i < 12 && field.GetEntityCell(runner) != home; ++i)
            {
                var before = field.GetEntityCell(runner);
                AIBoredEvent.Check(runner);
                var after = field.GetEntityCell(runner);
                Assert.AreEqual(1, System.Math.Abs(before.X - after.X) + System.Math.Abs(before.Y - after.Y));
                Assert.IsNull(order.PendingCrop);
            }
            Assert.AreSame(home, field.GetEntityCell(runner));
            var approach = MorrowfastTestWorld.Cardinal.Select(d => field.GetCell(home.X + d.x, home.Y + d.y))
                .First(c => c != null && !c.BlocksMovement() && !c.Occupants.Any(e => e.HasTag("Creature")));
            Assert.True(field.MoveEntity(player, approach.X, approach.Y));
            var offer = Delivery();
            Assert.False(offer.IsDisabled, offer.DisabledReason);
            Assert.That(offer.Hint, Does.Contain("F4"));
            string directions = runner.GetPart<ExaminablePart>().BuildExamineLine();
            Assert.That(directions, Does.Contain("F4").And.Contain("[79,22]").And.Contain("[21,14]").And.Contain("unmarked"));
            Assert.That(order.Courier.GetPart<ExaminablePart>().BuildExamineLine(), Does.Not.Contain("[79,22]"));
            var send = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(offer.Via ?? runner, offer.Command), player, field);
            Assert.True(send.Success, send.ErrorMessage);
            Assert.AreSame(bulb, order.PendingCrop);
            Assert.AreSame(runner, bulb.GetPart<PhysicsPart>().InInventory);
            Assert.That(runner.GetPart<ExaminablePart>().BuildExamineLine(), Does.Not.Contain("[79,22]"));
            AIBoredEvent.Check(runner);
            Assert.AreNotSame(home, field.GetEntityCell(runner), "An active job takes precedence over going home.");
        }

        [Test] public void AFullPackIsNotAPathProblemAndABlockedPostIsNotForced()
        {
            var home = DisplacedFieldCourier();
            var pack = runner.GetPart<InventoryPart>();
            pack.MaxWeight = 0;
            Assert.That(Delivery().DisabledReason, Does.Contain("room").And.Not.Contain("path"));
            var start = field.GetEntityCell(runner);
            Assert.True(field.MoveEntity(player, home.X, home.Y));
            AIBoredEvent.Check(runner);
            Assert.AreSame(home, field.GetEntityCell(player));
            Assert.AreSame(start, field.GetEntityCell(runner));
            Assert.IsNull(order.PendingCrop);
            Assert.AreSame(player, bulb.GetPart<PhysicsPart>().InInventory);
        }

        [Test] public void AnOccupiedCourierKeepsControlUntilReadyToReturn()
        {
            DisplacedFieldCourier();
            var start = field.GetEntityCell(runner);
            var brain = runner.GetPart<BrainPart>();
            brain.PartyLeader = player;
            AIBoredEvent.Check(runner);
            Assert.AreSame(start, field.GetEntityCell(runner));
            Assert.That(Delivery().DisabledReason, Does.Not.Contain("room").And.Not.Contain("path"));
            brain.PartyLeader = null;
            AIBoredEvent.Check(runner);
            Assert.AreNotSame(start, field.GetEntityCell(runner));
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

        private string ChangeCrossingInstructions(string expected)
        {
            var cell = field.GetEntityCell(runner);
            cell.IsVisible = cell.Explored = true;
            var row = WorldInteractionSystem.GatherCellActions(runner, cell, player)
                .SingleOrDefault(action => action.Name == "WestBankCrossingInstructions" && !action.IsDisabled);
            Assert.That(row, Is.Not.Null, "The seller can give their booked field porter crossing instructions.");
            Assert.That(row.Display, Does.Contain(expected));
            var result = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(row.Via ?? runner, row.Command), player, field);
            Assert.That(result.Success, Is.True, result.ErrorMessage);
            return row.Command;
        }

        private void WaitInField()
        {
            turns.EndTurn(player, field);
            Assert.That(turns.ProcessUntilPlayerTurn(), Is.SameAs(player));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LeavingFirstKeepsTheCargoInTheFieldAndTheCounterCanExplainTheAgreement(bool ahead)
        {
            var departure = BookAndReadyAtTheEdge();
            if (ahead) ChangeCrossingInstructions("go ahead");
            Assert.True(field.MoveEntity(runner, 78, 21));
            runner.GetPart<WestBankProduceCourierPart>().ReadyToCross = false;
            var result = CrossPlayer(departure);
            Assert.False(TryCrossRunner(departure, TransitionDirection.East, result));
            manager.SetActiveZone(town);
            AssertStillUnpaid();
            string Read(Entity viewer) => order.DescribeState(new DescribeContext
                { Zone = town, Owner = order.ParentEntity, Viewer = viewer });
            string expected = ahead ? "wait in the field" : "one square south";
            StringAssert.Contains(expected, Read(player).ToLowerInvariant());
            StringAssert.DoesNotContain(expected, Read(null).ToLowerInvariant());
            Assert.AreEqual((78, 21), field.GetEntityPosition(runner));
            AssertStillUnpaid();
        }

        [Test]
        public void NellCanTakeTheBulbAheadAndContinueKeepsTheTwoActorsInDifferentZones()
        {
            BookAndReadyAtTheEdge();
            string previous = ChangeCrossingInstructions("go ahead");
            Assert.False(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(runner, previous), player, field).Success);
            Assert.That(field.MoveEntity(player, 77, 22), Is.True);
            WaitInField();
            Assert.That(field.GetEntityCell(runner), Is.Null);
            Assert.That(town.GetEntityPosition(runner), Is.EqualTo((0, 21)));
            Assert.That(runner.GetPart<BrainPart>().CurrentZone, Is.SameAs(town));
            Assert.False(turns.IsRegistered(runner));
            AssertStillUnpaid();
            WaitInField();
            Assert.That(town.GetEntityPosition(runner), Is.EqualTo((0, 21)));

            using var stream = new MemoryStream();
            GameSessionState.Capture("ahead", "ahead", manager, turns, player).Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, factory));
            var restoredTown = loaded.ZoneManager.CachedZones[town.ZoneID];
            var restored = restoredTown.GetReadOnlyEntities().Single(e => e.ID == FieldCourierId);
            Assert.That(loaded.ZoneManager.ActiveZone.ZoneID, Is.EqualTo(field.ZoneID));
            Assert.False(loaded.TurnManager.IsRegistered(restored));
            var receipt = restoredTown.GetReadOnlyEntities().Single(e => e.ID == WestBankProduceOrderPart.PostID)
                .GetPart<WestBankProduceOrderPart>();
            Assert.That(receipt.PendingCarrier, Is.SameAs(restored));
            Assert.That(receipt.PendingCrop, Is.SameAs(restored.GetPart<InventoryPart>().Objects.Single(item => item.ID == bulb.ID)));
            Assert.That(receipt.Budget, Is.EqualTo(8));
            Assert.That(TradeSystem.GetDrams(loaded.Player), Is.EqualTo(50));
        }

        [Test]
        public void ABlockedIndependentLandingKeepsNellAndHerGoodsInTheFieldAndTheSellerCanChangeTheirMind()
        {
            BookAndReadyAtTheEdge();
            ChangeCrossingInstructions("go ahead");
            var obstacle = factory.CreateEntity("Wall");
            Assert.True(town.AddEntity(obstacle, 0, 21));
            WaitInField();
            Assert.That(field.GetEntityPosition(runner), Is.EqualTo((79, 21)));
            Assert.True(turns.IsRegistered(runner));
            Assert.That(order.Note, Does.Contain("blocked"));
            AssertStillUnpaid();
            ChangeCrossingInstructions("wait for me");
            Assert.True(town.RemoveEntity(obstacle));
            WaitInField();
            Assert.That(field.GetEntityPosition(runner), Is.EqualTo((79, 21)));
            AssertStillUnpaid();
        }

        [TestCase(20, false)]
        [TestCase(1200, false)]
        [TestCase(1200, true)]
        public void EnteringTownAccountsForOneCarriersElapsedWalkAndStopsAtAnObstruction(int elapsed, bool blocked)
        {
            using var native = new HotbarSaveFixture(true, false);
            var departure = BookAndReadyAtTheEdge();
            ChangeCrossingInstructions("go ahead");
            WaitInField();
            Assert.That(town.GetEntityPosition(runner), Is.EqualTo((0, 21)));
            if (blocked)
            {
                Assert.True(town.AddEntity(factory.CreateEntity("Wall"), 0, 20));
                Assert.True(town.AddEntity(factory.CreateEntity("Wall"), 1, 21));
            }
            turns.AdvanceClock(elapsed);
            var state = GameSessionState.Capture("head-start", "head-start", manager, turns, player);
            native.BindOld(state);
            var result = CrossPlayer(departure);
            typeof(InputHandler).GetMethod("CompleteZoneTransition", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(native.Input, new object[] { result, false });
            var at = town.GetEntityPosition(runner);
            if (blocked)
                Assert.That(at, Is.EqualTo((0, 21)));
            else if (elapsed < 100)
                Assert.That(System.Math.Abs(at.x) + System.Math.Abs(at.y - 21), Is.InRange(2, 3));
            else
                Assert.That(at, Is.EqualTo((21, 14)));
            Assert.True(turns.IsRegistered(runner));
            AssertStillUnpaid();
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void IndependentReceiptPaysHereOrLeavesTheExactPaymentForItsSeller(bool atCounter, bool purseFull)
        {
            using var native = new HotbarSaveFixture(true, false);
            var departure = BookAndReadyAtTheEdge();
            ChangeCrossingInstructions("go ahead");
            WaitInField();
            turns.AdvanceClock(1200);
            native.BindOld(GameSessionState.Capture("payment", "payment", manager, turns, player));
            var arrival = CrossPlayer(departure);
            typeof(InputHandler).GetMethod("CompleteZoneTransition", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(native.Input, new object[] { arrival, false });
            if (atCounter) Assert.True(town.MoveEntity(player, 22, 15));
            if (purseFull) TradeSystem.SetDrams(player, int.MaxValue);
            AIBoredEvent.Check(runner);
            Assert.That(order.ReceivedCrop, Is.SameAs(bulb));
            Assert.That(order.Budget, Is.Zero);
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(purseFull ? int.MaxValue : atCounter ? 58 : 50));

            var loaded = MorrowfastTestWorld.RoundTrip(manager, player, factory);
            var zone = loaded.ZoneManager.ActiveZone;
            var counter = zone.GetReadOnlyEntities().Single(e => e.ID == WestBankProduceOrderPart.PostID);
            var cell = zone.GetEntityCell(counter);
            cell.Explored = cell.IsVisible = true;
            var seller = loaded.Player;
            if (!atCounter) Assert.True(zone.MoveEntity(seller, 22, 15));
            var rows = WorldInteractionSystem.GatherCellActions(counter, cell, seller);
            var offer = rows.SingleOrDefault(row => row.Name == "WestBankCollectPayment");
            if (atCounter && !purseFull)
            {
                Assert.That(offer, Is.Null, "Payment made on the spot cannot be collected again.");
                return;
            }
            Assert.That(offer, Is.Not.Null);
            Assert.That(offer.IsDisabled, Is.EqualTo(purseFull));
            if (purseFull) TradeSystem.SetDrams(seller, 50);
            string key = WorldInteractionSystem.GatherCellActions(counter, cell, seller)
                .Single(row => row.Name == "WestBankCollectPayment" && !row.IsDisabled).Command;
            bool Collect(Entity actor) => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(counter, key), actor, zone).Success;
            var stranger = MorrowfastTestWorld.Actor(factory, zone, 23, 14);
            Assert.False(Collect(stranger));
            Assert.True(zone.MoveEntity(seller, 27, 15));
            Assert.False(Collect(seller));
            Assert.True(zone.MoveEntity(seller, 22, 15));
            Assert.True(Collect(seller));
            Assert.False(Collect(seller));
            Assert.That(TradeSystem.GetDrams(seller), Is.EqualTo(58));
        }

        [Test]
        public void ASelectedWalkIsBookedWithOneBulbAndSurvivesJournalDeletionAndContinue()
        {
            var at = field.GetEntityPosition(runner);
            var neighbor = MorrowfastTestWorld.Cardinal.Select(delta => field.GetCell(at.x + delta.x, at.y + delta.y))
                .First(cell => cell != null && !cell.BlocksMovement() && !cell.Occupants.Any(e => e.HasTag("Creature")));
            player = MorrowfastTestWorld.Actor(factory, field, neighbor.X, neighbor.Y);
            var on = field.GetEntityCell(runner);
            on.IsVisible = on.Explored = true;
            TradeSystem.SetDrams(player, 50);
            bulb = factory.CreateEntity("Hearthbulb");
            bulb.GetPart<StackerPart>().StackCount = 2;
            Assert.That(player.GetPart<InventoryPart>().AddObject(bulb), Is.True);

            var trace = new RecordedRoute { Name = "west bank" };
            trace.Points.Add(new RecordedRoutePoint { ZoneId = field.ZoneID, X = at.x, Y = at.y, Kind = RouteFootfallKind.Start });
            void Leg(string zone, int x, int y, int endX, int endY)
            {
                while (x != endX || y != endY)
                {
                    x += System.Math.Sign(endX - x);
                    y += System.Math.Sign(endY - y);
                    trace.Points.Add(new RecordedRoutePoint { ZoneId = zone, X = x, Y = y, Kind = RouteFootfallKind.Walk });
                }
            }
            Leg(field.ZoneID, at.x, at.y, 79, 21);
            trace.Points[2].Required = true;
            Leg(field.ZoneID, 79, 21, 79, 22);
            trace.Points.Add(new RecordedRoutePoint { ZoneId = town.ZoneID, X = 0, Y = 22, Kind = RouteFootfallKind.Crossing });
            Leg(town.ZoneID, 0, 22, 21, 14);
            var journal = new RecordedRoutesPart();
            journal.Saved.Add(trace);
            player.AddPart(journal);

            var rows = WorldInteractionSystem.GatherCellActions(runner, on, player);
            var standard = rows.Single(row => row.Name == "WestBankSendHearthbulb" && !row.IsDisabled);
            Assert.That(standard.Display, Does.Contain("standard route"));
            var selected = rows.SingleOrDefault(row => row.Name == "WestBankSendHearthbulbByWalk" && !row.IsDisabled);
            Assert.That(selected, Is.Not.Null);
            Assert.That(selected.Display, Does.Contain("saved route: west bank"));
            string key = selected.Command;
            trace.Points[2].Required = false;
            Assert.That(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(runner, key), player, field).Success, Is.False);
            trace.Points[2].Required = true;
            Assert.That(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(runner, key), player, field).Success, Is.True);
            var member = typeof(WestBankProduceOrderPart).GetField("BookedWalk");
            Assert.That(member?.GetValue(order), Is.Not.Null);
            string cargoId = order.PendingCrop.ID;
            Assert.That(cargoId, Is.Not.EqualTo(bulb.ID));
            Assert.That(bulb.GetPart<StackerPart>().StackCount, Is.EqualTo(1));

            Assert.That(RouteRecording.Delete(player, trace), Is.True);
            var loaded = MorrowfastTestWorld.RoundTrip(manager, player, factory);
            var loadedTown = loaded.ZoneManager.CachedZones[town.ZoneID];
            var restored = loadedTown.GetReadOnlyEntities().Single(e => e.ID == WestBankProduceOrderPart.PostID)
                .GetPart<WestBankProduceOrderPart>();
            var savedPlan = member.GetValue(restored);
            Assert.That(savedPlan, Is.Not.Null);
            var route = (RecordedRoute)savedPlan.GetType().GetField("Route").GetValue(savedPlan);
            Assert.That(route.Name, Is.EqualTo("west bank"));
            Assert.That(route.Points[2].Required, Is.True);
            Assert.That(restored.PendingCrop.ID, Is.EqualTo(cargoId));
            Assert.That(restored.PendingCrop.GetPart<PhysicsPart>().InInventory, Is.SameAs(restored.FieldCourier));
            Assert.That(RouteRecording.Get(loaded.Player).Saved, Is.Empty);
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
