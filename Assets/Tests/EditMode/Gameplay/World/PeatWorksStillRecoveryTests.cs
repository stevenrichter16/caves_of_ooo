using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class PeatWorksStillRecoveryTests
    {
        const string CaseBlueprint = "PeatWorksStillCase";
        const string Spike = "IronSpikeComponent";
        const string Cord = "KnotflaxCord";
        const string WorksId = SoddenDistrictPlan.WorksZoneID;
        HaulingContentScope scope;
        EntityFactory previousStillFactory;
        OverworldZoneManager manager;
        Zone works, previousActive;
        Entity player;
        InventoryPart Pack => player.GetPart<InventoryPart>();

        [SetUp]
        public void Setup()
        {
            previousActive = SettlementRuntime.ActiveZone;
            RepairRecipeRegistry.ResetForTests();
            scope = new HaulingContentScope();
            previousStillFactory = AlchemyStillPart.Factory;
            AlchemyStillPart.Factory = scope.Factory;
            scope.Seed(64);
            manager = OverworldZoneManager.CreateDetached(scope.Factory, 64, enableExploration: true);
        }

        [TearDown]
        public void Cleanup()
        {
            scope?.Dispose();
            AlchemyStillPart.Factory = previousStillFactory;
            RepairRecipeRegistry.ResetForTests();
            SettlementRuntime.ActiveZone = previousActive;
        }

        private Entity ApproachTheCase()
        {
            manager.SetActiveZone(WorksId);
            works = manager.ActiveZone;
            Assert.NotNull(works);
            SettlementRuntime.ActiveZone = works;
            player = scope.Factory.CreateEntity("Player");
            Assert.True(works.AddEntity(player, 63, 7));
            Pack.MaxWeight = 200;
            foreach (var item in Pack.Objects.Where(item => item.BlueprintName == Spike || item.BlueprintName == Cord).ToArray())
                Assert.True(Pack.RemoveObject(item));
            var cell = works.GetCell(63, 6);
            cell.IsVisible = cell.Explored = true;
            var cases = works.GetReadOnlyEntities().Where(entity => entity.BlueprintName == CaseBlueprint).ToArray();
            Assert.That(cases, Has.Length.EqualTo(1));
            Assert.AreSame(cell, works.GetEntityCell(cases[0]));
            return cases[0];
        }

        private Entity Carry(string blueprint)
        {
            var item = scope.Factory.CreateEntity(blueprint);
            Assert.NotNull(item);
            Assert.True(Pack.AddObject(item));
            return item;
        }

        private List<InventoryAction> Menu(Entity owner)
        {
            var cell = works.GetEntityCell(owner);
            return WorldInteractionSystem.GatherCellActions(owner, cell, player);
        }

        private static Entity StillIn(Entity container) => container.GetPart<ContainerPart>().Contents.Single();

        [Test]
        public void RessaExplainsWhyDirectRepairClosesThePickup()
        {
            ApproachTheCase();
            var cutter = works.GetReadOnlyEntities().Single(e => e.HasPart<PeatWorksCutterPart>());
            var rig = cutter.GetPart<PeatWorksCutterPart>().Rig;
            Assert.True(works.MoveEntity(player, 55, 4));
            works.GetEntityCell(cutter).IsVisible = works.GetEntityCell(cutter).Explored = true;
            works.GetEntityCell(rig).IsVisible = works.GetEntityCell(rig).Explored = true;
            string Greeting()
            {
                Assert.True(ConversationManager.StartConversation(cutter, player));
                string greeting = ConversationManager.CurrentText;
                ConversationManager.EndConversation();
                return greeting;
            }
            try
            {
                ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                    "Resources/Content/Conversations/FriendlyNPCs.json")));
                Assert.That(Greeting(), Does.Contain("16 drams").And.Contain("camp still"));
                Assert.True(Menu(cutter).Any(row => row.Name == "BookPeatClay"));
                Carry("FireClay").GetPart<StackerPart>().StackCount = 2;
                Assert.True(InventorySystem.PerformAction(player, rig, RepairablePart.RepairCommand, works));
                Assert.That(Greeting(), Does.Contain("working again").And.Contain("don't need any more clay").And.Not.Contain("16 drams"));
                Assert.False(Menu(cutter).Any(row => row.Name == "BookPeatClay"));
                Assert.IsNull(PeatWorksClayOrderPart.At(works));
                Assert.True(works.RemoveEntity(rig));
                Assert.That(Greeting(), Does.Contain("mud trench").And.Not.Contain("working again"));
            }
            finally
            {
                ConversationManager.EndConversation();
                ConversationLoader.Reset();
            }
        }

        [Test]
        public void FreshWorksHasOneVisitingCutterNextToTheExistingRig()
        {
            ApproachTheCase();
            var cutter = works.GetReadOnlyEntities().SingleOrDefault(entity => entity.HasPart("PeatWorksCutter"));
            Assert.That(cutter, Is.Not.Null, "The fresh Peat Works needs the visiting cutter.");
            Assert.That(cutter.BlueprintName, Is.EqualTo("PeatCutter"));
            Assert.That(works.GetEntityPosition(cutter), Is.EqualTo((55, 5)));
            Assert.That(works.GetCell(56, 5).Objects.Single(entity => entity.BlueprintName == "AbandonedFieldWorkRig")
                .GetPart<RepairablePart>().Repaired, Is.False);
            Assert.That(cutter.GetPart<BrainPart>().Passive, Is.True);
            Assert.That(cutter.GetPart<BrainPart>().Staying, Is.True);
            Assert.That(cutter.GetDisplayName(), Does.Contain("Ressa"));
            Assert.That(manager.GetZone(WorksId).GetReadOnlyEntities().Count(entity => entity.HasPart("PeatWorksCutter")), Is.EqualTo(1));
        }

        [Test]
        public void CutterRouteUsesExactEndpointsAndRefusesABlockedLanding()
        {
            ApproachTheCase();
            var box = scope.Factory.CreateEntity("CampBox");
            Assert.True(works.AddEntity(box, 40, 3));
            var loading = works.GetCell(41, 3);
            var cutter = works.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
            var home = works.GetEntityCell(cutter);
            var role = cutter.GetPart<PeatWorksCutterPart>();
            var finder = typeof(LocalPorterPart).GetMethod("RouteToCell", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(finder);
            List<Cell> Route(Entity target, Cell stop, Cell start = null) => (List<Cell>)finder.Invoke(null,
                new object[] { cutter, works.GetEntityCell(target), works, new Func<Cell, bool>(cell => cell == stop), start, Type.Missing });
            Assert.True(works.MoveEntity(player, loading.X, loading.Y));
            Assert.IsNull(Route(box, loading));
            Assert.True(works.MoveEntity(player, 42, 2));
            Assert.AreSame(loading, Route(box, loading).Last());
            Assert.AreSame(home, Route(role.Rig, home, loading).Last());
            Assert.AreSame(home, works.GetEntityCell(cutter));
            Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);

            var blockingWall = scope.Factory.CreateEntity("StoneWall");
            Assert.True(works.AddEntity(blockingWall, loading.X, loading.Y));
            Assert.IsNull(Route(box, loading));
        }

        [Test]
        public void CutterAndItsRigRemainExactAfterSaveAndLoad()
        {
            ApproachTheCase();
            var original = works.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
            var session = GameSessionState.Capture("peat-cutter", "traveler", manager, null, player);
            using var archive = new MemoryStream();
            session.Save(new SaveWriter(archive));
            archive.Position = 0;
            var resumed = GameSessionState.Load(new SaveReader(archive, scope.Factory));
            var site = resumed.ZoneManager.GetZone(WorksId);
            var cutter = site.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
            Assert.AreEqual(original.ID, cutter.ID);
            Assert.AreSame(site.GetCell(56, 5).Objects.Single(entity => entity.BlueprintName == "AbandonedFieldWorkRig"),
                cutter.GetPart<PeatWorksCutterPart>().Rig);
            Assert.AreEqual((55, 5), site.GetEntityPosition(cutter));
        }

        (Entity buyer, Entity door, Entity box, Entity clay) AtBank()
        {
            var (buyer, _, box, clay) = PrepareClaySale(bank: true);
            Entity door = null;
            for (int x = 56; x <= 59; x++)
                for (int y = 12; y <= 15; y++)
                {
                    if (x != 56 && x != 59 && y != 12 && y != 15) continue;
                    bool entry = x == 57 && y == 12;
                    var part = scope.Factory.CreateEntity(entry ? "HingedTimberDoor" : "TimberWallPanel");
                    part.AddPart(new InstallationMarkerPart { Origin = "Player", InstallationId = "player:" + part.ID });
                    part.AddPart(new InstallablePart());
                    part.GetPart<PackableFixturePart>().PlacementSerial = 1;
                    part.GetPart<PhysicsPart>().Takeable = false;
                    part.GetPart<PhysicsPart>().Solid = !entry;
                    if (entry)
                    {
                        door = part;
                        part.AddPart(new DoorPart { IsOpen = false });
                    }
                    else part.SetTag("Wall");
                    Assert.True(works.AddEntity(part, x, y));
                }
            return (buyer, door, box, clay);
        }

        InventoryAction DoorOffer(Entity buyer)
        {
            var offer = Menu(buyer).Single(a => a.Name == "BookPeatClay");
            Assert.False(offer.IsDisabled, offer.DisabledReason);
            StringAssert.Contains("door", offer.Display);
            StringAssert.Contains("Ressa", offer.Display);
            return offer;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PickupPermissionAppliesOnlyToOneDoorAndLeavesTheRoomPrivate(bool shutBehind)
        {
            var (buyer, door, box, clay) = AtBank();
            var gate = door.GetPart<DoorPart>();
            var offer = DoorOffer(buyer);
            Assert.False(gate.IsOpen);
            Assert.True(InventorySystem.PerformAction(player, buyer, offer.Command, works));
            Assert.False(gate.IsOpen);
            var order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            for (int i = 0; i < 30 && !gate.IsOpen; i++) AIBoredEvent.Check(buyer);
            Assert.True(gate.IsOpen);
            Assert.AreSame(works.GetCell(57, 11), works.GetEntityCell(buyer));
            for (int i = 0; i < 6 && order.Phase == PeatClayOrderPhase.AwaitingPickup; i++) AIBoredEvent.Check(buyer);
            Assert.AreEqual(PeatClayOrderPhase.Returning, order.Phase);
            Assert.AreSame(works.GetCell(57, 13), works.GetEntityCell(buyer));
            if (shutBehind) gate.IsOpen = false;
            for (int i = 0; i < 50; i++) AIBoredEvent.Check(buyer);
            Assert.AreEqual(PeatClayOrderPhase.Delivered, order.Phase);
            Assert.AreEqual(16, order.Payout);
            Assert.AreSame(clay, order.Cargo);
            Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
            Assert.False(gate.IsOpen);
            Assert.False(gate.CanOperate(buyer, works));
        }

        [TestCase("moved")]
        [TestCase("opened")]
        [TestCase("rotated")]
        [TestCase("handed")]
        public void StaleDoorConsentCannotStartAnOrder(string change)
        {
            var (buyer, door, box, clay) = AtBank();
            var offer = DoorOffer(buyer);
            if (change == "moved") door.GetPart<PackableFixturePart>().PlacementSerial++;
            if (change == "opened") door.GetPart<DoorPart>().IsOpen = true;
            if (change == "rotated") door.GetPart<DoorPart>().QuarterTurns++;
            if (change == "handed") door.GetPart<InstallationMarkerPart>().Origin = "Town";
            Assert.False(InventorySystem.PerformAction(player, buyer, offer.Command, works));
            Assert.IsEmpty(works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>());
            Assert.AreSame(clay, box.GetPart<ContainerPart>().Contents.Single());
        }

        PeatWorksClayOrderPart ReachBank(Entity buyer, bool collect)
        {
            Assert.True(InventorySystem.PerformAction(player, buyer, DoorOffer(buyer).Command, works));
            var order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            for (int i = 0; i < 30 && works.GetEntityCell(buyer) != works.GetCell(57, 13); i++) AIBoredEvent.Check(buyer);
            Assert.AreSame(works.GetCell(57, 13), works.GetEntityCell(buyer));
            if (collect) AIBoredEvent.Check(buyer);
            Assert.AreEqual(collect ? PeatClayOrderPhase.Returning : PeatClayOrderPhase.AwaitingPickup, order.Phase);
            return order;
        }

        [TestCase("cancel")]
        [TestCase("expired")]
        [TestCase("loaded")]
        public void OnlyTheWayOutSurvivesClosingAndReloadingInside(string interruption)
        {
            var (buyer, door, box, clay) = AtBank();
            var order = ReachBank(buyer, interruption == "loaded");
            door.GetPart<DoorPart>().IsOpen = false;
            if (interruption == "cancel")
            {
                Assert.True(works.MoveEntity(player, 58, 14));
                string cancel = Menu(buyer).Single(row => row.Name == "CancelPeatClay").Command;
                Assert.True(InventorySystem.PerformAction(player, buyer, cancel, works));
            }
            if (interruption == "expired")
            {
                order.ExpiresAt = 0;
                AIBoredEvent.Check(buyer);
            }
            var id = door.ID;
            using var archive = new MemoryStream();
            GameSessionState.Capture("inside-workshop", "traveler", manager, null, player).Save(new SaveWriter(archive));
            archive.Position = 0;
            var resumed = GameSessionState.Load(new SaveReader(archive, scope.Factory));
            works = resumed.ZoneManager.ActiveZone;
            SettlementRuntime.ActiveZone = works;
            player = resumed.Player;
            order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            var gate = works.GetReadOnlyEntities().Single(e => e.ID == id).GetPart<DoorPart>();
            Assert.False(gate.IsOpen);
            for (int i = 0; i < 40; i++) AIBoredEvent.Check(order.Buyer);
            Assert.Less(works.GetEntityCell(order.Buyer).Y, 12);
            Assert.False(gate.IsOpen);
            Assert.AreEqual(interruption == "loaded" ? 16 : 0, order.Payout);
            Assert.AreEqual(interruption == "loaded" ? 0 : 16, order.Budget);
            Assert.AreEqual(interruption == "loaded" ? PeatClayOrderPhase.Delivered : PeatClayOrderPhase.Open, order.Phase);
            var store = works.GetReadOnlyEntities().Single(e => e.ID == box.ID);
            Assert.False(LocalPorterReservationPart.Blocks(store));
            Assert.AreEqual(interruption != "loaded", store.GetPart<ContainerPart>().Contents.Any(item => item.ID == clay.ID));
        }

        [TestCase("braced")]
        [TestCase("other")]
        [TestCase("locked")]
        [TestCase("unknown")]
        [TestCase("obstacle")]
        public void OnlyARealUsableDoorCanBeOffered(string problem)
        {
            var (buyer, door, _, _) = AtBank();
            if (problem == "braced")
            {
                var spike = scope.Factory.CreateEntity(Spike);
                spike.AddPart(new LodgedSpikePart { Door = door });
                spike.GetPart<PhysicsPart>().Takeable = false;
                Assert.True(works.AddEntity(spike, 57, 12));
            }
            if (problem == "other") door.GetPart<DoorPart>().OwnerId = "another";
            if (problem == "locked") door.AddPart(new LockPart { IsLocked = true });
            if (problem == "unknown") works.GetCell(57, 12).Explored = works.GetCell(57, 12).IsVisible = false;
            if (problem == "obstacle")
            {
                var obstacle = scope.Factory.CreateEntity(Spike);
                obstacle.GetPart<PhysicsPart>().Solid = true;
                Assert.True(works.AddEntity(obstacle, 57, 12));
            }
            Assert.False(Menu(buyer).Any(a => a.Name == "BookPeatClay" && !a.IsDisabled));
            Assert.False(door.GetPart<DoorPart>().IsOpen);
        }

        [Test]
        public void DoorAlreadyOpenAtQuoteCarriesNoConsentToReopenIt()
        {
            var (buyer, door, _, _) = AtBank();
            var gate = door.GetPart<DoorPart>();
            gate.IsOpen = true;
            var quote = Menu(buyer).Single(a => a.Name == "BookPeatClay" && !a.IsDisabled);
            StringAssert.Contains("standard route", quote.Display);
            Assert.True(InventorySystem.PerformAction(player, buyer, quote.Command, works));
            gate.IsOpen = false;
            for (int i = 0; i < 35; i++) AIBoredEvent.Check(buyer);
            Assert.False(gate.IsOpen);
            Assert.AreEqual(16, works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>().Escrow);
        }

        [TestCase("manual")]
        [TestCase("dropped")]
        [TestCase("heavy")]
        [TestCase("replaced")]
        public void PermissionCannotTakeControlOfOtherPeopleOrTheirThings(string problem)
        {
            var (buyer, door, box, _) = AtBank();
            var gate = door.GetPart<DoorPart>();
            var inventory = buyer.GetPart<InventoryPart>();
            var other = scope.Factory.CreateEntity(Spike);
            if (problem == "manual")
            {
                Assert.True(InventorySystem.PerformAction(player, buyer, DoorOffer(buyer).Command, works));
                gate.IsOpen = true;
            }
            else
            {
                var order = ReachBank(buyer, true);
                if (problem == "dropped") Assert.True(works.AddEntity(other, 57, 12));
                if (problem == "heavy")
                {
                    int limit = inventory.MaxWeight;
                    inventory.MaxWeight = 0;
                    AIBoredEvent.Check(buyer);
                    Assert.AreSame(works.GetCell(57, 13), works.GetEntityCell(buyer));
                    inventory.MaxWeight = limit;
                }
                if (problem == "replaced")
                {
                    gate.IsOpen = false;
                    door.GetPart<PackableFixturePart>().PlacementSerial++;
                    for (int i = 0; i < 4; i++) AIBoredEvent.Check(buyer);
                    Assert.False(gate.IsOpen);
                    Assert.AreSame(works.GetCell(57, 13), works.GetEntityCell(buyer));
                    gate.IsOpen = true;
                }
                Assert.AreEqual(16, order.Payout);
            }
            for (int i = 0; i < 48; i++) AIBoredEvent.Check(buyer);
            Assert.AreSame(works.GetCell(55, 5), works.GetEntityCell(buyer));
            Assert.AreEqual(problem != "heavy", gate.IsOpen);
            if (problem == "dropped") Assert.AreSame(works.GetCell(57, 12), works.GetEntityCell(other));
            Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
        }

        [Test]
        public void DoorVisitAdviceUsesOnlyVisibleObstacles()
        {
            var (buyer, door, _, _) = AtBank();
            Assert.True(InventorySystem.PerformAction(player, buyer, DoorOffer(buyer).Command, works));
            var order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            var context = new DescribeContext { Zone = works, Viewer = player, Owner = buyer };
            string original = order.DescribeState(context);
            StringAssert.Contains("pickup only", original);
            var obstacle = scope.Factory.CreateEntity(Spike);
            obstacle.GetPart<PhysicsPart>().Solid = true;
            var render = obstacle.GetPart<RenderPart>();
            render.Visible = false;
            Assert.True(works.AddEntity(obstacle, 57, 11));
            Assert.AreEqual(original, order.DescribeState(context));
            render.Visible = true;
            works.GetCell(57, 11).IsVisible = false;
            Assert.AreEqual(original, order.DescribeState(context));
            works.GetCell(57, 11).IsVisible = true;
            StringAssert.Contains("outside", order.DescribeState(context));
            works.GetCell(57, 12).IsVisible = false;
            Assert.AreEqual(original, order.DescribeState(context));
            for (int i = 0; i < 20; i++) AIBoredEvent.Check(buyer);
            Assert.False(door.GetPart<DoorPart>().IsOpen);
            Assert.AreEqual(16, order.Escrow);
        }

        [Test]
        public void OneVisitLeavesUnrelatedStockInPlaceAndLosingCargoDoesNotTakeAwayTheExit()
        {
            var (buyer, door, box, clay) = AtBank();
            Assert.True(works.MoveEntity(player, 57, 13));
            var spike = Carry(Spike);
            Assert.True(InventorySystem.PutInContainer(player, box, spike));
            Assert.True(works.MoveEntity(player, 55, 4));
            var order = ReachBank(buyer, true);
            Assert.True(buyer.GetPart<InventoryPart>().RemoveObject(clay));
            door.GetPart<DoorPart>().IsOpen = false;
            for (int i = 0; i < 20; i++) AIBoredEvent.Check(buyer);
            Assert.AreEqual(PeatClayOrderPhase.Lost, order.Phase);
            Assert.AreEqual(16, order.Payout);
            Assert.Less(works.GetEntityCell(buyer).Y, 12);
            Assert.False(door.GetPart<DoorPart>().IsOpen);
            Assert.AreSame(spike, box.GetPart<ContainerPart>().Contents.Single());
        }

        private (Entity Cutter, Entity Still, Entity Box, Entity Clay) PrepareClaySale(string clayBlueprint = "FireClay", bool stockBox = true, bool bank = false)
        {
            ApproachTheCase();
            var cutter = works.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
            foreach (var threat in works.GetReadOnlyEntities().Where(entity => entity.HasTag("Creature")
                && entity != player && entity != cutter).ToArray())
                Assert.True(works.RemoveEntity(threat));
            foreach (var (x, y) in new[] { (41, 3), (41, 4), (40, 3), (55, 4), (55, 5), (56, 5) })
                works.GetCell(x, y).IsVisible = works.GetCell(x, y).Explored = true;
            if (bank)
                for (int x = 56; x <= 59; x++)
                    for (int y = 11; y <= 15; y++)
                        works.GetCell(x, y).IsVisible = works.GetCell(x, y).Explored = true;
            Assert.True(works.MoveEntity(player, bank ? 57 : 41, bank ? 13 : 3));

            Entity Install(string blueprint, string direction)
            {
                var kit = Carry(blueprint);
                var row = InventorySystem.GetActions(player, kit).Single(action => action.Name == "SetDownFixture"
                    && !action.IsDisabled && action.Display == "set down " + direction);
                Assert.True(InventorySystem.PerformAction(player, kit, row.Command, works));
                return kit;
            }

            var still = Install("CampStill", "south");
            var box = Install("CampBox", bank ? "east" : "west");
            var plan = Menu(still).Single(row => row.Name == "PlanFieldPickup" && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, still, plan.Command, works));
            if (!stockBox) return (cutter, still, box, null);
            var clay = Carry(clayBlueprint);
            Assert.True(InventorySystem.PutInContainer(player, box, clay));
            Assert.True(works.MoveEntity(player, 55, 4));
            return (cutter, still, box, clay);
        }

        [TestCase("paid")]
        [TestCase("locked")]
        [TestCase("full")]
        [TestCase("replanned")]
        [TestCase("destroyed")]
        public void BakeIntoLinkedBoxUsesExactInputsAndLeavesPickupIndependent(string situation)
        {
            var (cutter, still, box, _) = PrepareClaySale(stockBox: false);
            var flask = Carry("LiquidFlask").GetPart<LiquidVesselPart>();
            flask.LiquidId = "bog-mire";
            flask.Volume = 12;
            var coals = scope.Factory.CreateEntity("SpreadCookingCoals");
            Assert.True(works.AddEntity(coals, 42, 4));
            var fuel = coals.GetPart<FuelPart>();
            fuel.FuelMass = 25;
            coals.GetPart<ThermalPart>().Temperature = 500;
            var store = box.GetPart<ContainerPart>();
            var timber = scope.Factory.CreateEntity("SalvagedTimber");
            Assert.True(store.AddItem(timber));
            Pack.MaxWeight = Pack.GetCarriedWeight();

            var stillCell = works.GetEntityCell(still);
            var top = WorldMenuLayout.Target(still, stillCell, player);
            Assert.That(top.Select(row => WorldInteractionSystem.ToolGroupHeading(row.Command)),
                Does.Contain(WorldMenuLayout.Process).And.Contain(WorldMenuLayout.PickupPlan));
            Assert.False(top.Any(row => row.Name == "BakeClayToPickupBox" || row.Name == "BakeClay"));
            var processing = WorldMenuLayout.Children(stillCell, player, WorldMenuLayout.Process, still, false);
            var bakeRow = processing.Single(row => row.Name == "BakeClay");
            Assert.That(bakeRow.WorldMenuOptions.Select(option => option.Label), Is.EqualTo(new[] { "Pack", "Linked camp box" }));
            StringAssert.Contains("bake 8 of the 12 mire to 1 fire clay", bakeRow.Display);
            StringAssert.Contains("bake 8 of the 12 mire to 1 fire clay", bakeRow.WorldMenuOptions[0].Action.Display);
            var bake = bakeRow.WorldMenuOptions[1].Action;
            Assert.NotNull(bake, "A nearby linked box can receive a new measure even when the pack is full.");
            Assert.That(bake.IsDisabled, Is.False);
            Assert.That(bakeRow.WorldMenuOptions[0].Action.IsDisabled, Is.True);
            if (situation != "paid") Pack.MaxWeight = 200;
            if (situation == "locked") store.Locked = true;
            if (situation == "full") store.MaxItems = store.Contents.Count;
            if (situation == "replanned") still.GetPart<FieldPickupPlanPart>().Revision++;
            if (situation == "destroyed")
                player.AddPart(new DestroyClayBoxAfterAction { Box = box, Zone = works });

            Assert.That(InventorySystem.PerformAction(player, still, bake.Command, works), Is.EqualTo(situation == "paid"));
            Assert.That(Pack.Objects.Any(item => item.BlueprintName == "FireClay"), Is.False);
            if (situation != "paid")
            {
                Assert.That((flask.Volume, flask.LiquidId, fuel.FuelMass), Is.EqualTo((12, "bog-mire", 25f)));
                Assert.That(store.Contents.Any(item => item.BlueprintName == "FireClay"), Is.False);
                Assert.That(works.GetReadOnlyEntities().Any(item => item.BlueprintName == "FireClay"), Is.False);
                if (situation == "destroyed") Assert.That(works.GetEntityCell(timber), Is.Not.Null);
                else Assert.That(store.Contents, Is.EqualTo(new[] { timber }));
                return;
            }

            Assert.That((flask.Volume, flask.LiquidId, fuel.FuelMass), Is.EqualTo((4, "bog-mire", 15f)));
            var clay = store.Contents.Single(item => item.BlueprintName == "FireClay");
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.False(LocalPorterReservationPart.Blocks(box));
            Assert.True(works.MoveEntity(player, 55, 4));
            var book = Menu(cutter).Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, cutter, book.Command, works));
            Assert.True(works.MoveEntity(player, 44, 1));
            var order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            Assert.That(order.Cargo, Is.SameAs(clay));
            for (int turn = 0; turn < 80 && order.Phase != PeatClayOrderPhase.Delivered; turn++) AIBoredEvent.Check(cutter);
            Assert.That((order.Phase, order.Payout), Is.EqualTo((PeatClayOrderPhase.Delivered, 16)));
            Assert.That(order.Cargo, Is.SameAs(clay));
            Assert.That(store.Contents, Is.EqualTo(new[] { timber }));
        }

        private sealed class DestroyClayBoxAfterAction : Part
        {
            public Entity Box;
            public Zone Zone;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command")?.StartsWith("BakeClay|", StringComparison.Ordinal) == true)
                    DestructionSystem.Destroy(Box, ParentEntity, Zone, "interrupted bake");
                return true;
            }
        }

        private RecordedRoute RecordPickupWalk(Entity cutter, Entity box)
        {
            var finder = typeof(LocalPorterPart).GetMethod("RouteToCell", BindingFlags.Static | BindingFlags.NonPublic);
            var steps = (List<Cell>)finder.Invoke(null, new object[] { cutter, works.GetEntityCell(box), works,
                new Func<Cell, bool>(cell => (cell.X, cell.Y) == (41, 3)), null, Type.Missing });
            Assert.That(steps, Has.Count.GreaterThan(4));
            var first = steps[0];
            Assert.True(works.MoveEntity(player, first.X, first.Y));
            Assert.True(RouteRecording.Start(player, works));
            foreach (var next in steps.Skip(1))
            {
                var here = works.GetEntityCell(player);
                Assert.True(MovementSystem.TryMove(player, works, next.X - here.X, next.Y - here.Y));
                if (next == steps[3]) Assert.True(RouteRecording.MarkRequired(player, works));
            }
            Assert.True(RouteRecording.Save(player, works, "ridge"));
            Assert.True(works.MoveEntity(player, 55, 4));
            return RouteRecording.Get(player).Saved.Single();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ClayQuotesAccountForDisclosedFootingOnBothLegs(bool visible)
        {
            var (cutter, _, box, _) = PrepareClaySale();
            var recorded = RecordPickupWalk(cutter, box);
            Assert.That(cutter.GetStatValue("Speed"), Is.EqualTo(TurnManager.DefaultSpeed));
            var landing = works.GetCell(41, 3);
            var home = works.GetEntityCell(cutter);
            var finder = typeof(LocalPorterPart).GetMethod("RouteToCell", BindingFlags.Static | BindingFlags.NonPublic);
            List<Cell> Route(Cell target, Cell finish, Cell start = null) => (List<Cell>)finder.Invoke(null,
                new object[] { cutter, target, works, new Func<Cell, bool>(cell => cell == finish), start, Type.Missing });
            var outward = Route(works.GetEntityCell(box), landing);
            var inward = Route(works.GetCell(56, 5), home, landing);
            var savedFinder = typeof(BookedFreightWalk).GetMethod("FromLocalToLanding", BindingFlags.Static | BindingFlags.NonPublic);
            var arguments = new object[] { recorded, cutter, works, landing, null };
            Assert.That(savedFinder.Invoke(null, arguments), Is.Not.Null);
            var saved = (List<Cell>)arguments[4];
            var soft = outward.Intersect(inward).Intersect(saved).First(cell => cell.Objects.Any(item => item.HasTag("Terrain")));
            soft.Objects.First(item => item.HasTag("Terrain")).AddPart(new WalkingFootingPart { ExtraStepEnergy = 500 });
            soft.Explored = true;
            soft.IsVisible = visible;

            var rows = Menu(cutter);
            var standard = rows.Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            var walked = rows.Single(row => row.Name == "BookPeatClayViaWalk" && !row.IsDisabled);
            int added = visible ? 1 : 0;
            Assert.That(standard.WorldMenuAside, Is.EqualTo($"≈{outward.Count + added}/{inward.Count + added} turns"));
            Assert.That(walked.WorldMenuAside, Is.EqualTo($"≈{saved.Count + added}/{inward.Count + added} turns"));
            Assert.That(standard.Display, Does.Contain("16 drams"));
            Assert.That(walked.Display, Does.Contain("16 drams"));
            Assert.That(walked.Hint, Does.Contain($"{saved.Count} steps to pickup (saved route), {inward.Count} loaded to rig"));
            Assert.That(standard.Hint, Does.Not.Contain("(saved route)"));
            Assert.False(LocalPorterReservationPart.Blocks(box));
        }

        [Test]
        public void OccupyingTheClayWalkStartExplainsWhyTheSavedOfferCannotBeBooked()
        {
            var (cutter, _, box, clay) = PrepareClaySale();
            var walk = RecordPickupWalk(cutter, box);
            var original = Menu(cutter).Single(row => row.Name == "BookPeatClayViaWalk");
            var first = walk.Points[0];
            Assert.True(works.MoveEntity(player, first.X, first.Y));
            var rows = Menu(cutter);
            Assert.True(rows.Any(row => row.Name == "BookPeatClay" && !row.IsDisabled));
            var held = rows.Single(row => row.IsDisabled && row.Display.Contains(walk.Name));
            Assert.That(held.DisabledReason, Does.Contain("first square").And.Contain("Step aside"));
            Assert.False(InventorySystem.PerformAction(player, cutter, held.Command, works));
            Assert.False(InventorySystem.PerformAction(player, cutter, original.Command, works));
            Assert.False(LocalPorterReservationPart.Blocks(box));
            Assert.AreSame(clay, box.GetPart<ContainerPart>().Contents.Single());

            var bend = walk.Points.Single(point => point.Required);
            var wall = scope.Factory.CreateEntity("StoneWall");
            Assert.True(works.AddEntity(wall, bend.X, bend.Y));
            Assert.That(Menu(cutter).Single(row => row.IsDisabled && row.Display.Contains(walk.Name)).DisabledReason,
                Is.EqualTo(held.DisabledReason));
            Assert.True(works.MoveEntity(player, 55, 4));
            Assert.False(Menu(cutter).Any(row => row.Display.Contains(walk.Name)));
            Assert.True(works.RemoveEntity(wall));
            Assert.That(Menu(cutter).Single(row => row.Display.Contains(walk.Name)).Command, Is.EqualTo(original.Command));
        }

        [Test]
        public void SavedPickupWalkWaitsForARequiredVisitAndKeepsThePaidClayOrder()
        {
            var (cutter, _, box, clay) = PrepareClaySale();
            var recorded = RecordPickupWalk(cutter, box);
            var rows = Menu(cutter);
            var standard = rows.Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.That(standard.Display, Does.Contain("standard route"));
            var quote = rows.SingleOrDefault(row => row.Name == "BookPeatClayViaWalk" && !row.IsDisabled);
            Assert.NotNull(quote);
            Assert.That(quote.Display, Does.Contain("saved route: ridge").And.Contain("16 drams"));
            var required = recorded.Points.Single(point => point.Required);
            required.Required = false;
            Assert.False(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            Assert.False(LocalPorterReservationPart.Blocks(box));
            required.Required = true;
            Assert.True(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            Assert.True(RouteRecording.Delete(player, recorded));
            var wall = scope.Factory.CreateEntity("StoneWall");
            Assert.True(works.AddEntity(wall, required.X, required.Y));
            for (int i = 0; i < 40; i++) AIBoredEvent.Check(cutter);
            var order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            Assert.That((order.Phase, order.Escrow, order.Payout), Is.EqualTo((PeatClayOrderPhase.AwaitingPickup, 16, 0)));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));

            using var archive = new MemoryStream();
            GameSessionState.Capture("saved-peat-pickup", "traveler", manager, null, player).Save(new SaveWriter(archive));
            archive.Position = 0;
            var resumed = GameSessionState.Load(new SaveReader(archive, scope.Factory));
            works = resumed.ZoneManager.ActiveZone;
            SettlementRuntime.ActiveZone = works;
            player = resumed.Player;
            var restored = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            Assert.That(restored.PickupWalk.Route.Name, Is.EqualTo("ridge"));
            Assert.That(restored.PickupWalk.Route.Points.Single(point => point.Required).X, Is.EqualTo(required.X));
            Assert.True(works.RemoveEntity(works.GetReadOnlyEntities().Single(entity => entity.ID == wall.ID)));
            for (int i = 0; i < 80; i++) AIBoredEvent.Check(restored.Buyer);
            Assert.That((restored.Phase, restored.Escrow, restored.Payout), Is.EqualTo((PeatClayOrderPhase.Delivered, 0, 16)));
            Assert.That(restored.Cargo.ID, Is.EqualTo(clay.ID));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MovingABookedLandingKeepsTheExactCargoEscrowAndDeadline(bool savedApproach)
        {
            var (cutter, still, box, clay) = PrepareClaySale();
            if (savedApproach) RecordPickupWalk(cutter, box);
            var quote = Menu(cutter).Single(row => row.Name == (savedApproach ? "BookPeatClayViaWalk" : "BookPeatClay") && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            var order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            var mark = box.GetPart<LocalPorterReservationPart>();
            var originalWalk = order.PickupWalk;
            string orderId = order.OrderID;
            int deadline = order.ExpiresAt;
            var wall = scope.Factory.CreateEntity("StoneWall");
            Assert.True(works.AddEntity(wall, 41, 3));

            foreach (var existing in works.GetCell(40, 4).Objects.ToArray()) Assert.True(works.RemoveEntity(existing));
            var ground = scope.Factory.CreateEntity("StoneFloor");
            Assert.True(works.AddEntity(ground, 40, 4));
            works.GetCell(40, 4).IsVisible = works.GetCell(40, 4).Explored = true;
            Assert.True(works.MoveEntity(player, 40, 4));
            var retarget = Menu(still).Single(row => row.Name == "MoveBookedPickup" && !row.IsDisabled);
            Assert.That(retarget.Hint, Does.Contain("same clay and payment"));
            if (savedApproach) Assert.That(retarget.Hint, Does.Contain("usual route"));
            Assert.True(Menu(still).Single(row => row.Name == "ClearFieldPickup").IsDisabled);
            var observer = new MoveDuringFitting { PositionChanged = () => works.MoveEntity(player, 44, 1) };
            player.AddPart(observer);
            Assert.False(InventorySystem.PerformAction(player, still, retarget.Command, works));
            Assert.That((order.LoadingX, order.LoadingY, order.Escrow), Is.EqualTo((41, 3, 16)));
            Assert.That(order.PickupWalk, Is.SameAs(originalWalk));
            Assert.That(still.GetPart<FieldPickupPlanPart>().LoadingY, Is.EqualTo(3));
            Assert.True(player.RemovePart(observer));
            Assert.True(works.MoveEntity(player, 40, 4));
            Assert.True(InventorySystem.PerformAction(player, still, retarget.Command, works));
            Assert.False(InventorySystem.PerformAction(player, still, retarget.Command, works));
            Assert.That(order.OrderID, Is.EqualTo(orderId));
            Assert.That(order.ExpiresAt, Is.EqualTo(deadline));
            Assert.That((order.LoadingX, order.LoadingY), Is.EqualTo((40, 4)));
            Assert.That(order.LoadingGround, Is.SameAs(ground));
            Assert.That(order.Escrow, Is.EqualTo(16));
            Assert.That(order.Payout, Is.Zero);
            Assert.That(order.PickupWalk, Is.Null);
            Assert.That(box.GetPart<LocalPorterReservationPart>(), Is.SameAs(mark));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));

            using var archive = new MemoryStream();
            GameSessionState.Capture("moved-booked-landing", "traveler", manager, null, player).Save(new SaveWriter(archive));
            archive.Position = 0;
            var resumed = GameSessionState.Load(new SaveReader(archive, scope.Factory));
            works = resumed.ZoneManager.ActiveZone;
            SettlementRuntime.ActiveZone = works;
            player = resumed.Player;
            var restored = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            Assert.That((restored.OrderID, restored.ExpiresAt, restored.LoadingX, restored.LoadingY), Is.EqualTo((orderId, deadline, 40, 4)));
            Assert.That(restored.Escrow, Is.EqualTo(16));
            Assert.True(works.MoveEntity(player, 44, 1));
            for (int i = 0; i < 80; i++) AIBoredEvent.Check(restored.Buyer);
            Assert.That(restored.Phase, Is.EqualTo(PeatClayOrderPhase.Delivered));
            Assert.That(restored.Cargo.ID, Is.EqualTo(clay.ID));
            Assert.That(restored.Payout, Is.EqualTo(16));
            Assert.False(LocalPorterReservationPart.Blocks(restored.Box));
        }

        [Test]
        public void RequiredLoadingGuardHoldsTheSamePaidOrderAcrossReloadUntilRestored()
        {
            var (cutter, still, box, clay) = PrepareClaySale();
            var priorQuote = Menu(cutter).Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.True(works.MoveEntity(player, 41, 3));
            var require = Menu(still).Single(row => row.Name == "SetPickupGuard" && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, still, require.Command, works));
            Assert.False(InventorySystem.PerformAction(player, still, require.Command, works));
            Assert.True(works.MoveEntity(player, 55, 4));
            Assert.False(InventorySystem.PerformAction(player, cutter, priorQuote.Command, works));
            Assert.That(Menu(cutter).Single(row => row.Name == "BookPeatClay").DisabledReason, Does.Contain("guard"));
            Assert.False(LocalPorterReservationPart.Blocks(box));

            Assert.True(works.MoveEntity(player, 41, 3));
            var (_, farFrame) = PrepareLoadingFrames();
            Carry("SalvagedTimber");
            var assign = Menu(box).Single(row => row.Name == "AssignFieldGuard" && row.Display.Contains("2 east"));
            Assert.That(assign.Hint, Does.Contain("Reaches the planned loading square."));
            works.GetCell(41, 3).IsVisible = false;
            var uncertain = Menu(box).Single(row => row.Name == "AssignFieldGuard" && row.Display.Contains("2 east"));
            Assert.That(uncertain.Hint, Does.Contain("Loading square is out of sight."));
            Assert.That(uncertain.Hint, Does.Not.Contain("Reaches the planned loading square."));
            works.GetCell(41, 3).IsVisible = true;
            Assert.True(InventorySystem.PerformAction(player, box, assign.Command, works));
            Assert.True(works.MoveEntity(player, 55, 4));
            var quote = Menu(cutter).Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            string hint = string.Join(" ", WorldActionMenuUI.WrapHint(quote.Hint, 44, 3));
            Assert.That(hint, Does.Contain("Guard must reach pickup").And.Contain("Pay ready at pickup")
                .And.Contain("Ressa or cutters' notice").And.Not.Contain("~"));
            Assert.True(InventorySystem.PerformAction(player, cutter, quote.Command, works));

            Assert.True(works.MoveEntity(player, 41, 3));
            var release = Menu(box).Single(row => row.Name == "ReleaseFieldGuard");
            Assert.That(release.Hint, Does.Contain("Pauses the booked pickup."));
            Assert.That(release.Hint, Does.Contain("clay and payment stay reserved"));
            Assert.True(InventorySystem.PerformAction(player, box, release.Command, works));
            Assert.True(works.MoveEntity(player, 44, 1));
            for (int i = 0; i < 5; i++) AIBoredEvent.Check(cutter);
            Assert.That(works.GetEntityPosition(cutter), Is.EqualTo((55, 5)));
            Assert.True(LocalPorterReservationPart.Blocks(box));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            var order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            Assert.That((order.Phase, order.Escrow, order.Payout), Is.EqualTo((PeatClayOrderPhase.AwaitingPickup, 16, 0)));

            using var archive = new MemoryStream();
            GameSessionState.Capture("guarded-pickup-hold", "traveler", manager, null, player).Save(new SaveWriter(archive));
            archive.Position = 0;
            var resumed = GameSessionState.Load(new SaveReader(archive, scope.Factory));
            works = resumed.ZoneManager.ActiveZone;
            SettlementRuntime.ActiveZone = works;
            player = resumed.Player;
            var restoredCutter = works.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
            var restoredBox = works.GetReadOnlyEntities().Single(e => e.ID == box.ID);
            var restoredStill = works.GetReadOnlyEntities().Single(e => e.ID == still.ID);
            for (int i = 0; i < 5; i++) AIBoredEvent.Check(restoredCutter);
            Assert.True(LocalPorterReservationPart.Blocks(restoredBox));
            var restoredOrder = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            Assert.That(restoredOrder.OrderID, Is.EqualTo(order.OrderID));
            Assert.That((restoredOrder.Phase, restoredOrder.Escrow, restoredOrder.Payout), Is.EqualTo((PeatClayOrderPhase.AwaitingPickup, 16, 0)));
            Assert.True(works.MoveEntity(player, 41, 3));
            Assert.That(Menu(restoredStill).Single(row => row.Name == "SetPickupGuard").DisabledReason, Does.Contain("cancel"));
            var restore = Menu(restoredBox).Single(row => row.Name == "AssignFieldGuard" && row.Display.Contains("2 south"));
            Assert.That(restore.Hint, Does.Contain("Cannot reach the planned loading square."));
            Assert.True(InventorySystem.PerformAction(player, restoredBox, restore.Command, works));
            Assert.True(works.MoveEntity(player, 41, 4));
            var restoredFrame = works.GetReadOnlyEntities().Single(e => e.ID == farFrame.ID);
            var spar = Menu(restoredFrame).Single(row => row.Name == "FitFieldGuardSpar" && !row.IsDisabled);
            Assert.That(spar.Hint, Does.Contain("With the spar, this frame reaches the planned loading square."));
            Assert.True(InventorySystem.PerformAction(player, restoredFrame, spar.Command, works));
            Assert.True(works.MoveEntity(player, 44, 1));
            for (int i = 0; i < 80; i++) AIBoredEvent.Check(restoredCutter);
            Assert.False(LocalPorterReservationPart.Blocks(restoredBox));
            Assert.That(restoredCutter.GetPart<InventoryPart>().Objects.Any(item => item.ID == clay.ID), Is.True);
            Assert.True(works.MoveEntity(player, 55, 4));
            var pay = Menu(restoredCutter).Single(row => row.Name == "CollectPeatClay");
            Assert.True(InventorySystem.PerformAction(player, restoredCutter, pay.Command, works));
            Assert.False(InventorySystem.PerformAction(player, restoredCutter, pay.Command, works));
        }

        private (Entity Close, Entity Far) PrepareLoadingFrames()
        {
            foreach (var (x, y) in new[] { (42, 3), (42, 2), (42, 4), (43, 3), (41, 5), (40, 5), (42, 5), (41, 6) })
            {
                foreach (var owner in works.GetCell(x, y).Objects.ToArray())
                    Assert.True(works.RemoveEntity(owner));
                Assert.True(works.AddEntity(scope.Factory.CreateEntity("StoneFloor"), x, y));
                works.GetCell(x, y).IsVisible = works.GetCell(x, y).Explored = true;
            }
            Entity SetFrame(string direction)
            {
                var frame = Carry("CampGuard");
                var placements = InventorySystem.GetActions(player, frame);
                var place = placements.FirstOrDefault(row => row.Name == "SetDownFixture" && !row.IsDisabled
                    && row.Display == "set down " + direction);
                Assert.NotNull(place, string.Join(", ", placements.Select(row => row.Display + " " + row.DisabledReason)));
                Assert.True(InventorySystem.PerformAction(player, frame, place.Command, works));
                return frame;
            }

            var closeFrame = SetFrame("east");
            Assert.True(works.MoveEntity(player, 41, 4));
            var farFrame = SetFrame("south");
            Assert.True(works.MoveEntity(player, 41, 3));
            return (closeFrame, farFrame);
        }

        [Test]
        public void AReplacementMustReachTheExactGuardedBookingBeforeItCanTakeOver()
        {
            var (cutter, still, box, clay) = PrepareClaySale();
            Assert.True(works.MoveEntity(player, 41, 3));
            Assert.True(InventorySystem.PerformAction(player, still, Menu(still).Single(row => row.Name == "SetPickupGuard").Command, works));
            var (first, spare) = PrepareLoadingFrames();
            var assign = Menu(box).Single(row => row.Name == "AssignFieldGuard" && row.Display.Contains("2 east"));
            Assert.True(InventorySystem.PerformAction(player, box, assign.Command, works));
            Assert.True(works.MoveEntity(player, 55, 4));
            var quote = Menu(cutter).Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            var order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            var booking = (order.OrderID, order.ExpiresAt, order.DraftRevision);
            var reservation = box.GetPart<LocalPorterReservationPart>();
            Assert.True(works.MoveEntity(player, 41, 3));
            var refused = Menu(box).SingleOrDefault(row => row.Name == "SwapFieldGuard");
            Assert.NotNull(refused, "The menu shows why the spare cannot take over yet.");
            Assert.That(refused.DisabledReason, Does.Contain("booked loading square"));
            Assert.That(box.GetPart<FieldSitePart>().Defense, Is.SameAs(first));

            Carry("SalvagedTimber");
            Assert.True(works.MoveEntity(player, 41, 4));
            Assert.True(InventorySystem.PerformAction(player, spare, Menu(spare).Single(row => row.Name == "FitFieldGuardSpar").Command, works));
            Assert.True(works.MoveEntity(player, 41, 3));
            var swap = Menu(box).Single(row => row.Name == "SwapFieldGuard" && !row.IsDisabled);
            var midpoint = works.GetCell(41, 4);
            midpoint.IsVisible = false;
            Assert.True(Menu(box).Single(row => row.Name == "SwapFieldGuard").IsDisabled);
            Assert.False(InventorySystem.PerformAction(player, box, swap.Command, works));
            midpoint.IsVisible = true;
            Assert.True(InventorySystem.PerformAction(player, box, swap.Command, works));
            Assert.That(box.GetPart<FieldSitePart>().Defense, Is.SameAs(spare));
            Assert.That(box.GetPart<LocalPorterReservationPart>(), Is.SameAs(reservation));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            Assert.That((order.OrderID, order.ExpiresAt, order.DraftRevision), Is.EqualTo(booking));
            Assert.That((order.Phase, order.Escrow, order.Payout), Is.EqualTo((PeatClayOrderPhase.AwaitingPickup, 16, 0)));
            Assert.True(works.MoveEntity(player, 44, 1));
            for (int i = 0; i < 80; i++) AIBoredEvent.Check(cutter);
            Assert.That((order.Phase, order.Escrow, order.Payout), Is.EqualTo((PeatClayOrderPhase.Delivered, 0, 16)));
        }

        [TestCase("FireClay")]
        [TestCase("PreparedLiningClay")]
        public void PeatClaySaleWaitsForTheExactLandingAndPaysOnlyOnce(string clayBlueprint)
        {
            var (cutter, _, box, cargo) = PrepareClaySale(clayBlueprint);
            int before = TradeSystem.GetDrams(player);
            var quote = Menu(cutter).SingleOrDefault(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.That(quote, Is.Not.Null, "The cutter quotes one exact compatible measure in the planned box.");
            string[] key = quote.Command.Split('|');
            Assert.That(quote.Display, Does.Contain("16 drams"));
            Assert.That(quote.Hint, Does.Contain($"{key[9]} steps to pickup, {key[10]} loaded to rig")
                .And.Contain("Pay ready at pickup").And.Contain("Ressa or cutters' notice"));
            Assert.True(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            Assert.False(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(before));
            Assert.True(LocalPorterReservationPart.Blocks(box));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
            Assert.That(Menu(cutter).Any(row => row.Name == "CollectPeatClay"), Is.False);
            var notice = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single();
            string ReadPickup(Entity target, Entity viewer)
            {
                var rows = new System.Collections.Generic.List<string>();
                StateReader.Collect(target, true, works, works.GetEntityCell(target), viewer, rows);
                return string.Join("\n", rows);
            }
            Assert.That(ReadPickup(box, player), Does.Contain("reserved in this box").And.Contain("Payment held: 16 drams")
                .And.Contain("Ready when Ressa picks up"));
            Assert.That(ReadPickup(notice, player), Does.Contain("Payment held: 16 drams"));
            Assert.That(ReadPickup(box, cutter), Does.Not.Contain("Payment held"));
            var stock = cutter.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "FireClay");
            Assert.False(TradeSystem.CanBeTraded(stock, player, cutter, "Buy"));
            CollectionAssert.DoesNotContain(TradeSystem.GetTraderStock(cutter), stock);

            Assert.True(works.MoveEntity(player, 41, 3));
            Assert.False(InventorySystem.TakeFromContainer(player, box, cargo));
            for (int i = 0; i < 4; i++) Assert.False(AIBoredEvent.Check(cutter));
            Assert.That(works.GetEntityPosition(cutter), Is.EqualTo((55, 5)));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
            Assert.That(ReadPickup(box, player), Does.Contain("Step off the loading square").And.Contain("Payment held: 16 drams"));
            Assert.True(works.MoveEntity(player, 44, 1));
            var order = notice.GetPart<PeatWorksClayOrderPart>();
            for (int i = 0; i < 40 && order.Phase != PeatClayOrderPhase.Returning; i++) AIBoredEvent.Check(cutter);
            Assert.That(order.Phase, Is.EqualTo(PeatClayOrderPhase.Returning));
            Assert.That(ReadPickup(box, player), Does.Contain("Ressa has the clay").And.Contain("Payment ready: 16 drams")
                .And.Contain("cutters' notice"));
            for (int i = 0; i < 40; i++) AIBoredEvent.Check(cutter);
            Assert.That(works.GetEntityPosition(cutter), Is.EqualTo((55, 5)));
            Assert.That(works.GetEntityPosition(box), Is.EqualTo((40, 3)));
            Assert.False(LocalPorterReservationPart.Blocks(box));
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(cutter));
            Assert.False(TradeSystem.CanBeTraded(cargo, player, cutter, "Buy"));

            Assert.True(works.MoveEntity(player, 55, 4));
            string pay = Menu(cutter).Single(row => row.Name == "CollectPeatClay").Command;
            Assert.True(InventorySystem.PerformAction(player, cutter, pay, works));
            Assert.False(InventorySystem.PerformAction(player, cutter, pay, works));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(before + 16));
            Assert.That(ReadPickup(notice, player), Does.Contain("Payment collected"));
            string take = Menu(cutter).Single(row => row.Name == "TakePeatWorkClay").Command;
            Assert.True(InventorySystem.PerformAction(player, cutter, take, works));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
            CollectionAssert.Contains(Pack.Objects, cargo);
            Assert.False(InventorySystem.PerformAction(player, cutter, take, works));
            var rig = cutter.GetPart<PeatWorksCutterPart>().Rig;
            Assert.True(InventorySystem.PerformAction(player, rig, RepairablePart.RepairCommand, works));
            Assert.True(rig.GetPart<RepairablePart>().Repaired);
            CollectionAssert.DoesNotContain(Pack.Objects, cargo);
        }

        private InventoryAction BoxPayment(Entity box, Entity actor = null) =>
            WorldMenuLayout.Target(box, works.GetEntityCell(box), actor ?? player)
                .SingleOrDefault(row => row.Name == "CollectPeatClay" && !row.IsDisabled);

        private PeatWorksClayOrderPart BookPickupForBox()
        {
            var cutter = works.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
            var quote = Menu(cutter).Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            return works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SellerCanCollectTheSingleEarnedPaymentAtTheSourceBox(bool legacySave)
        {
            var (cutter, still, box, clay) = PrepareClaySale();
            int before = TradeSystem.GetDrams(player);
            var order = BookPickupForBox();
            Assert.True(works.MoveEntity(player, 41, 3));
            Assert.That((order.Escrow, order.Payout), Is.EqualTo((16, 0)));
            Assert.AreSame(clay, box.GetPart<ContainerPart>().Contents.Single());
            Assert.IsNull(BoxPayment(box), "Reserved money cannot be collected while the clay is still in the box.");

            Assert.True(works.MoveEntity(player, 44, 1));
            for (int i = 0; i < 40 && order.Phase == PeatClayOrderPhase.AwaitingPickup; i++) AIBoredEvent.Check(cutter);
            Assert.That((order.Phase, order.Escrow, order.Payout), Is.EqualTo((PeatClayOrderPhase.Returning, 0, 16)));
            Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
            Assert.AreSame(cutter, clay.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(before, TradeSystem.GetDrams(player));

            if (legacySave)
            {
                // Older earned accounts have the booked plan but no separate payout placement field.
                typeof(PeatWorksClayOrderPart).GetField("PayoutBoxPlacement")?.SetValue(order, null);
                using var archive = new MemoryStream();
                GameSessionState.Capture("legacy-peat-pickup-pay", "traveler", manager, null, player).Save(new SaveWriter(archive));
                archive.Position = 0;
                var resumed = GameSessionState.Load(new SaveReader(archive, scope.Factory));
                works = resumed.ZoneManager.ActiveZone;
                SettlementRuntime.ActiveZone = works;
                player = resumed.Player;
                order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
                Assert.AreEqual(box.ID, order.Box.ID);
                box = order.Box;
                cutter = order.Buyer;
                clay = order.Cargo;
            }
            else still.GetPart<FieldPickupPlanPart>().Revision++;

            Assert.True(works.MoveEntity(player, 40, 2));
            var sourceCell = works.GetEntityCell(box);
            sourceCell.IsVisible = sourceCell.Explored = true;
            var claim = BoxPayment(box);
            Assert.NotNull(claim, "The actual C menu on the source box should offer the same earned payment.");
            Assert.That(claim.Display, Does.Contain("16 drams"));
            Assert.AreEqual(ActionTime.Free, claim.Time);
            Assert.True(InventorySystem.PerformAction(player, claim.Via ?? box, claim.Command, works));
            Assert.AreEqual(before + 16, TradeSystem.GetDrams(player));
            Assert.AreEqual(0, order.Payout);
            Assert.AreSame(cutter, clay.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(BoxPayment(box));
            Assert.False(InventorySystem.PerformAction(player, claim.Via ?? box, claim.Command, works));

            Assert.True(works.MoveEntity(player, 44, 1));
            for (int i = 0; i < 40 && order.Phase == PeatClayOrderPhase.Returning; i++) AIBoredEvent.Check(cutter);
            Assert.AreEqual(PeatClayOrderPhase.Delivered, order.Phase);
            Assert.True(works.MoveEntity(player, 55, 4));
            Assert.False(Menu(cutter).Any(row => row.Name == "CollectPeatClay"));
            Assert.True(works.MoveEntity(player, 8, 10));
            works.GetCell(8, 11).IsVisible = works.GetCell(8, 11).Explored = true;
            Assert.False(Menu(order.ParentEntity).Any(row => row.Name == "CollectPeatClay"));
            Assert.AreEqual(before + 16, TradeSystem.GetDrams(player));
        }

        [Test]
        public void BoxPaymentRefusesAChangedPlacementAReplacementAnOutsiderAndRemoteRedemption()
        {
            var (cutter, _, box, _) = PrepareClaySale();
            int before = TradeSystem.GetDrams(player);
            var order = BookPickupForBox();
            Assert.True(works.MoveEntity(player, 44, 1));
            for (int i = 0; i < 80 && order.Phase != PeatClayOrderPhase.Delivered; i++) AIBoredEvent.Check(cutter);
            Assert.AreEqual(PeatClayOrderPhase.Delivered, order.Phase);
            Assert.True(works.MoveEntity(player, 41, 3));
            var claim = BoxPayment(box);
            Assert.NotNull(claim);

            var sourceCell = works.GetEntityCell(box);
            var render = box.GetPart<RenderPart>();
            string QuickBoxState()
            {
                var lines = new List<string>();
                StateReader.Collect(box, false, works, sourceCell, player, lines);
                return string.Join("\n", lines);
            }
            Assert.True(sourceCell.IsVisible && sourceCell.Explored && render.Visible);
            Assert.That(QuickBoxState(), Does.Contain("16 drams"));
            render.Visible = false;
            Assert.True(sourceCell.IsVisible && sourceCell.Explored);
            Assert.IsNull(BoxPayment(box));
            Assert.That(QuickBoxState(), Does.Not.Contain("16 drams").And.Not.Contain("Payment ready"));
            Assert.False(InventorySystem.PerformAction(player, claim.Via ?? box, claim.Command, works));
            Assert.AreEqual(16, order.Payout);
            Assert.AreEqual(before, TradeSystem.GetDrams(player));
            render.Visible = true;
            Assert.NotNull(BoxPayment(box));

            var outsider = scope.Factory.CreateEntity("Player");
            Assert.True(works.AddEntity(outsider, 40, 2));
            Assert.IsNull(BoxPayment(box, outsider));
            Assert.False(InventorySystem.PerformAction(outsider, claim.Via ?? box, claim.Command, works));
            Assert.True(works.RemoveEntity(outsider));

            Assert.True(works.MoveEntity(player, 44, 1));
            Assert.IsNull(BoxPayment(box));
            Assert.False(InventorySystem.PerformAction(player, claim.Via ?? box, claim.Command, works));
            Assert.True(works.MoveEntity(player, 41, 3));
            Assert.True(Menu(box).Any(row => row.Name == "MoveFixture" && !row.IsDisabled));
            var destination = new[] { (40, 4), (40, 2), (41, 2), (42, 3), (42, 4) }
                .First(cell => HeldFixtureActions.CanMoveTo(player, box, works, cell.Item1, cell.Item2, out _));
            string movement = HeldFixtureActions.MoveCommand(works, box, destination.Item1, destination.Item2);
            Assert.True(InventorySystem.PerformAction(player, box, movement, works));
            Assert.That(works.GetEntityPosition(box), Is.Not.EqualTo((40, 3)));
            var at = works.GetEntityCell(box);
            at.IsVisible = at.Explored = true;
            Assert.IsNull(BoxPayment(box));
            Assert.False(InventorySystem.PerformAction(player, claim.Via ?? box, claim.Command, works));

            // A solid box moved next to its former square can block another box's placement.
            var takeUp = Menu(box).Single(row => row.Name == "TakeUpFixture" && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, box, takeUp.Command, works));
            Assert.Contains(box, Pack.Objects);
            var otherBox = Carry("CampBox");
            var setDown = InventorySystem.GetActions(player, otherBox)
                .Single(row => row.Name == "SetDownFixture" && !row.IsDisabled && row.TargetCells?.Contains((40, 3)) == true);
            Assert.True(InventorySystem.PerformAction(player, otherBox, setDown.Command, works));
            Assert.That(works.GetEntityPosition(otherBox), Is.EqualTo((40, 3)));
            Assert.IsNull(BoxPayment(otherBox));
            Assert.False(InventorySystem.PerformAction(player, otherBox, claim.Command, works));
            Assert.AreEqual(16, order.Payout);
            Assert.AreEqual(before, TradeSystem.GetDrams(player));

            Assert.True(works.MoveEntity(player, 55, 4));
            var fallback = Menu(cutter).Single(row => row.Name == "CollectPeatClay" && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, cutter, fallback.Command, works));
            Assert.AreEqual(before + 16, TradeSystem.GetDrams(player));
        }

        [Test]
        public void RessaWearsSuppliedArmorOnTheSameBlockedAndResumedPickup()
        {
            var (cutter, _, box, cargo) = PrepareClaySale();
            var armor = Carry("LeatherArmor");
            var spare = Carry("LeatherCap");
            int oldArmor = CombatSystem.GetAV(cutter);
            int oldWeight = cutter.GetPart<InventoryPart>().GetCarriedWeight();
            var gift = Menu(cutter).Single(row => row.Name == "OutfitLocalCarrier" && row.Display.Contains("leather armor"));
            Assert.That(gift.Hint, Does.Contain("cargo"));
            Assert.That(gift.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.True(InventorySystem.PerformAction(player, cutter, gift.Command, works));
            Assert.False(InventorySystem.PerformAction(player, cutter, gift.Command, works));
            Assert.That(armor.GetPart<PhysicsPart>().Equipped, Is.SameAs(cutter));
            CollectionAssert.Contains(cutter.GetPart<InventoryPart>().EquippedItems.Values, armor);
            CollectionAssert.DoesNotContain(Pack.Objects, armor);
            Assert.That(CombatSystem.GetAV(cutter), Is.GreaterThan(oldArmor));
            Assert.That(cutter.GetPart<InventoryPart>().GetCarriedWeight(), Is.EqualTo(oldWeight + InventoryPart.GetItemWeight(armor)));

            var landing = works.GetCell(41, 3);
            var obstruction = scope.Factory.CreateEntity("StoneWall");
            Assert.True(works.AddEntity(obstruction, landing.X, landing.Y));
            var held = Menu(cutter).Single(row => row.Name == "BookPeatClay");
            Assert.True(held.IsDisabled);
            Assert.That(held.DisabledReason, Does.Contain("clear loading square"));
            Assert.True(works.RemoveEntity(obstruction));
            var quote = Menu(cutter).Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            Assert.That(Menu(cutter).Any(row => row.Name == "OutfitLocalCarrier" && !row.IsDisabled), Is.False);
            CollectionAssert.Contains(Pack.Objects, spare);
            Assert.True(works.MoveEntity(player, landing.X, landing.Y));
            for (int i = 0; i < 4; i++) Assert.False(AIBoredEvent.Check(cutter));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));

            using var archive = new MemoryStream();
            GameSessionState.Capture("peat-outfitted-cutter", "traveler", manager, null, player).Save(new SaveWriter(archive));
            archive.Position = 0;
            var resumed = GameSessionState.Load(new SaveReader(archive, scope.Factory));
            var site = resumed.ZoneManager.GetZone(WorksId);
            SettlementRuntime.ActiveZone = site;
            var returnedCutter = site.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
            var returnedArmor = returnedCutter.GetPart<InventoryPart>().EquippedItems.Values.Single(item => item.ID == armor.ID);
            Assert.That(returnedArmor.GetPart<PhysicsPart>().Equipped, Is.SameAs(returnedCutter));
            Assert.That(CombatSystem.GetAV(returnedCutter), Is.GreaterThan(oldArmor));
            Assert.True(site.MoveEntity(resumed.Player, 44, 1));
            for (int i = 0; i < 80; i++) AIBoredEvent.Check(returnedCutter);
            Assert.That(site.GetEntityPosition(returnedCutter), Is.EqualTo((55, 5)));
            Assert.That(returnedCutter.GetPart<InventoryPart>().Objects.Any(item => item.ID == cargo.ID), Is.True);
            Assert.That(returnedArmor.GetPart<PhysicsPart>().Equipped, Is.SameAs(returnedCutter));
        }

        [Test]
        public void AStaleOrInterruptedFittingLeavesTheExactArmorWithThePlayer()
        {
            var (cutter, _, _, _) = PrepareClaySale();
            var armor = Carry("LeatherArmor");
            var quote = Menu(cutter).Single(row => row.Name == "OutfitLocalCarrier" && !row.IsDisabled);
            var workerPack = cutter.GetPart<InventoryPart>();
            int priorLimit = workerPack.MaxWeight;
            workerPack.MaxWeight = workerPack.GetCarriedWeight();
            Assert.False(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            Assert.That(Menu(cutter).Single(row => row.Name == "OutfitLocalCarrier").DisabledReason, Does.Contain("cargo space"));
            workerPack.MaxWeight = priorLimit;

            int previousArmor = CombatSystem.GetAV(cutter);
            player.AddPart(new MoveDuringFitting { PositionChanged = () => works.MoveEntity(player, 55, 2) });
            Assert.False(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            Assert.That(works.GetEntityPosition(player), Is.EqualTo((55, 2)), "The unrelated move survives rollback.");
            CollectionAssert.Contains(Pack.Objects, armor);
            CollectionAssert.DoesNotContain(workerPack.Objects, armor);
            CollectionAssert.DoesNotContain(workerPack.EquippedItems.Values, armor);
            Assert.That(armor.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
            Assert.That(CombatSystem.GetAV(cutter), Is.EqualTo(previousArmor));
        }

        private sealed class MoveDuringFitting : Part
        {
            public System.Action PositionChanged;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") PositionChanged();
                return true;
            }
        }

        [Test]
        public void PeatClaySaleCancellationReleasesTheBoxWithoutIssuingASecondStockMeasure()
        {
            var (cutter, _, box, cargo) = PrepareClaySale();
            int before = TradeSystem.GetDrams(player);
            var quote = Menu(cutter).SingleOrDefault(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.That(quote, Is.Not.Null);
            Assert.True(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            var stock = cutter.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "FireClay");
            string cancel = Menu(cutter).Single(row => row.Name == "CancelPeatClay").Command;
            Assert.True(InventorySystem.PerformAction(player, cutter, cancel, works));
            Assert.False(InventorySystem.PerformAction(player, cutter, cancel, works));
            Assert.False(LocalPorterReservationPart.Blocks(box));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(before));

            var fresh = Menu(cutter).Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.That(fresh.Command, Is.Not.EqualTo(quote.Command));
            Assert.True(InventorySystem.PerformAction(player, cutter, fresh.Command, works));
            Assert.That(cutter.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "FireClay"), Is.SameAs(stock));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(before));
        }

        [Test]
        public void PeatClaySaleUsesTheOrderForCompatibleClayAndKeepsOrdinaryGoodsTradable()
        {
            ApproachTheCase();
            var cutter = works.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
            var dagger = cutter.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "Dagger");
            Assert.True(TradeSystem.CanBeTraded(dagger, player, cutter, "Buy"));
            Assert.False(TradeSystem.CanBeTraded(Carry("FireClay"), player, cutter, "Sell"));
            Assert.False(TradeSystem.CanBeTraded(Carry("PreparedLiningClay"), player, cutter, "Sell"));
        }

        [Test]
        public void PeatClaySalePaysAfterADirectRepairAndReturnsItsUnneededStockToTrade()
        {
            var (cutter, _, box, cargo) = PrepareClaySale();
            int before = TradeSystem.GetDrams(player);
            var quote = Menu(cutter).Single(row => row.Name == "BookPeatClay" && !row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(player, cutter, quote.Command, works));
            Assert.True(works.MoveEntity(player, 44, 1));
            var notice = works.GetCell(8, 11).Objects.Single(entity => entity.BlueprintName == "SoddenRouteNotice");
            var order = notice.GetPart<PeatWorksClayOrderPart>();
            for (int i = 0; i < 40 && order.Phase == PeatClayOrderPhase.AwaitingPickup; i++) AIBoredEvent.Check(cutter);
            Assert.That(order.Phase, Is.EqualTo(PeatClayOrderPhase.Returning));
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(order.Payout, Is.EqualTo(16));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(cutter));

            Assert.True(works.MoveEntity(player, 55, 4));
            var direct = Carry("FireClay");
            direct.GetPart<StackerPart>().StackCount = 2;
            Assert.True(InventorySystem.PerformAction(player, order.Rig, RepairablePart.RepairCommand, works));
            Assert.True(works.MoveEntity(player, 44, 1));
            for (int i = 0; i < 40 && order.Phase == PeatClayOrderPhase.Returning; i++) AIBoredEvent.Check(cutter);
            Assert.That(works.GetEntityPosition(cutter), Is.EqualTo((55, 5)));
            Assert.True(TradeSystem.CanBeTraded(cargo, player, cutter, "Buy"), "The arrived order no longer needs to hide its clay.");
            Assert.True(works.MoveEntity(player, 55, 4));
            Assert.False(Menu(cutter).Any(row => row.Name == "TakePeatWorkClay"));
            string claim = Menu(cutter).Single(row => row.Name == "CollectPeatClay").Command;
            Assert.True(InventorySystem.PerformAction(player, cutter, claim, works));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(before + 16));
            Assert.False(InventorySystem.PerformAction(player, cutter, claim, works));
        }

        [Test]
        public void FreshWorksKeepsTheOldLockerAndOnePackedStillInASeparateCase()
        {
            var owner = ApproachTheCase();
            var oldLocker = works.GetCell(61, 6).Objects.Single(entity => entity.BlueprintName == "SoddenWorksLocker");
            string[] oldGoods = oldLocker.GetPart<ContainerPart>().Contents.SelectMany(item =>
                Enumerable.Repeat(item.BlueprintName, item.GetPart<StackerPart>()?.StackCount ?? 1)).ToArray();
            CollectionAssert.AreEquivalent(new[] { "LeatherBoots", "Buckler", Cord, Cord, "PeatMalletHeadComponent",
                "GroundwireScreen", "OakHaftComponent", "LeatherBindingComponent", "FilterHood", "AcidworkerApron" }, oldGoods);

            var still = StillIn(owner);
            Assert.AreEqual("CampStill", still.BlueprintName);
            Assert.AreEqual(18, still.GetPart<PhysicsPart>().Weight);
            Assert.AreSame(owner, still.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(works.GetEntityCell(still));
            Assert.True(PackableFixturePart.IsInertKit(still));
            Assert.AreEqual("field-case-catch", owner.GetPart<RepairablePart>().RecipeId);
            Assert.False(owner.GetPart<RepairablePart>().Repaired);
            Assert.AreSame(works, manager.GetZone(WorksId));
            Assert.AreSame(still, StillIn(owner));
        }

        [Test]
        public void JammedCaseRefusesOrdinaryOpenTakePutAndRepairWithoutPayment()
        {
            var owner = ApproachTheCase();
            var still = StillIn(owner);
            var other = Carry("FireClay");
            Assert.False(Menu(owner).Any(row => row.Command == "OpenContainer" && !row.IsDisabled));
            Assert.False(InventorySystem.TakeFromContainer(player, owner, still));
            Assert.AreEqual(0, InventorySystem.TakeAllFromContainer(player, owner));
            Assert.False(InventorySystem.PutInContainer(player, owner, other));
            Assert.False(InventorySystem.PerformAction(player, owner, RepairablePart.RepairCommand, works));
            Assert.False(owner.GetPart<RepairablePart>().Repaired);
            Assert.AreSame(still, StillIn(owner));
            Assert.AreSame(owner, still.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(player, other.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(Spike)]
        [TestCase(Cord)]
        public void EitherPaidRepairReleasesTheSameStillOnceAndKeepsCustodyOnContinue(string material)
        {
            var owner = ApproachTheCase();
            var still = StillIn(owner);
            var payment = Carry(material);
            var row = Menu(owner).Single(action => !action.IsDisabled && action.Command == RepairablePart.RepairCommand);
            Assert.True(InventorySystem.PerformAction(player, owner, row.Command, works));
            Assert.False(Pack.Objects.Contains(payment));
            Assert.True(owner.GetPart<RepairablePart>().Repaired);
            Assert.True(Menu(owner).Any(action => action.Command == "OpenContainer" && !action.IsDisabled));
            Assert.AreSame(still, StillIn(owner));
            Assert.True(works.MoveEntity(player, 63, 8));
            Assert.False(InventorySystem.TakeFromContainer(player, owner, still));
            Assert.AreSame(still, StillIn(owner));
            Assert.True(works.MoveEntity(player, 63, 7));
            var duplicate = Carry("FireClay");
            duplicate.ID = still.ID;
            Assert.False(InventorySystem.TakeFromContainer(player, owner, still));
            Assert.AreSame(still, StillIn(owner));
            Assert.True(Pack.RemoveObject(duplicate));

            var imitation = scope.Factory.CreateEntity("CampStill");
            imitation.ID = still.ID;
            imitation.GetPart<PhysicsPart>().InInventory = owner;
            Assert.False(InventorySystem.TakeFromContainer(player, owner, imitation));
            Assert.AreSame(still, StillIn(owner));
            Assert.False(Pack.Objects.Contains(imitation));

            int capacity = Pack.MaxWeight;
            Pack.MaxWeight = Pack.GetCarriedWeight() + 17;
            Assert.False(InventorySystem.TakeFromContainer(player, owner, still));
            Assert.AreSame(still, StillIn(owner));
            Assert.AreSame(owner, still.GetPart<PhysicsPart>().InInventory);
            Pack.MaxWeight = capacity;
            Assert.True(InventorySystem.TakeFromContainer(player, owner, still));
            Assert.AreSame(player, still.GetPart<PhysicsPart>().InInventory);
            Assert.IsEmpty(owner.GetPart<ContainerPart>().Contents);
            Assert.False(InventorySystem.PerformAction(player, owner, row.Command, works));
            Assert.False(InventorySystem.TakeFromContainer(player, owner, still));

            manager.UnloadZone(WorksId);
            Assert.AreSame(works, manager.GetZone(WorksId));
            using var bytes = new MemoryStream();
            GameSessionState.Capture("peat-works-still", "test", manager, null, player).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(bytes, scope.Factory));
            var loadedCase = loaded.ZoneManager.GetZone(WorksId).GetReadOnlyEntities().Single(entity => entity.BlueprintName == CaseBlueprint);
            Assert.AreEqual(owner.ID, loadedCase.ID);
            Assert.True(loadedCase.GetPart<RepairablePart>().Repaired);
            Assert.IsEmpty(loadedCase.GetPart<ContainerPart>().Contents);
            var loadedStill = loaded.Player.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "CampStill");
            Assert.AreEqual(still.ID, loadedStill.ID);
            Assert.AreSame(loaded.Player, loadedStill.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void APreviouslyCachedWorksIsNeverGivenANewCase()
        {
            var old = new Zone(WorksId);
            var marker = scope.Factory.CreateEntity("SoddenRouteNotice");
            Assert.True(old.AddEntity(marker, 8, 11));
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { WorksId, old } }, WorksId, null);
            Assert.AreSame(old, manager.GetZone(WorksId));
            CollectionAssert.AreEquivalent(new[] { marker }, old.GetReadOnlyEntities());
        }
    }
}
