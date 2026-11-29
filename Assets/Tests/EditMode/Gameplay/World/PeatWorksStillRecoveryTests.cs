using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class PeatWorksStillRecoveryTests
    {
        const string CaseBlueprint = "PeatWorksStillCase";
        const string Spike = "IronSpikeComponent";
        const string Cord = "KnotflaxCord";
        const string WorksId = SoddenDistrictPlan.WorksZoneID;
        HaulingContentScope scope;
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
            scope.Seed(64);
            manager = OverworldZoneManager.CreateDetached(scope.Factory, 64, enableExploration: true);
        }

        [TearDown]
        public void Cleanup()
        {
            scope?.Dispose();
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
                new object[] { cutter, works.GetEntityCell(target), works, new Func<Cell, bool>(cell => cell == stop), start });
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
