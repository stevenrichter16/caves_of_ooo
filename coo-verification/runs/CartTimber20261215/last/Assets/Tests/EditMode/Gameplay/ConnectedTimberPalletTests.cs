using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Real blueprint and ordinary inventory command coverage. Actor/source
    /// placement is fixture setup; actual travel and paid input are separate evidence.</summary>
    public sealed class ConnectedTimberPalletTests
    {
        DensityLootTestScope scope;
        EntityFactory oldFactory;
        Zone zone;
        Entity actor;
        const string Beam = "FallenBeam";
        const string Cart = "OverturnedCart";
        const string Pallet = "GleanersTimberPallet";
        const string Rig = "AbandonedFieldWorkRig";
        const string Product = "SalvagedTimber";
        const string ActionLabel = "dismantle for timber (2)";
        EntityFactory Factory => scope.Factory;
        InventoryPart Inventory => actor.GetPart<InventoryPart>();

        [SetUp] public void SetUp()
        {
            scope = new DensityLootTestScope();
            oldFactory = HarvestablePart.Factory;
            HarvestablePart.Factory = Factory;
            zone = new Zone("Overworld.11.10.1");
            actor = Factory.CreateEntity("Player");
            actor.Statistics["Strength"].BaseValue = 12;
            Assert.True(zone.AddEntity(actor, 10, 10));
        }
        [TearDown] public void TearDown()
        { HarvestablePart.Factory = oldFactory; scope?.Dispose(); }

        Entity Place(string blueprint = Pallet, int x = 11)
        {
            Assert.True(Factory.Blueprints.ContainsKey(blueprint), "Required authored finite source: " + blueprint);
            var owner = Factory.CreateEntity(blueprint);
            Assert.NotNull(owner);
            Assert.True(zone.AddEntity(owner, x, 10));
            return owner;
        }
        bool Harvest(Entity owner) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(owner, "Harvest"), actor, zone).Success;
        static int Units(IEnumerable<Entity> owners) => owners.Where(e => e.BlueprintName == Product)
            .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
        int Packed => Units(Inventory.Objects);
        int Ground => Units(zone.GetReadOnlyEntities());

        Entity Carry(string blueprint)
        {
            var item = Factory.CreateEntity(blueprint);
            Assert.True(Inventory.AddObject(item));
            return item;
        }

        [TestCase(Pallet, null)] [TestCase(Rig, null)]
        [TestCase("Tree", null)] [TestCase("Tree", "Hatchet")]
        [TestCase("DeadTree", null)] [TestCase("DeadTree", "Hatchet")]
        [TestCase("HollowLog", null)] [TestCase("HollowLog", "Hatchet")]
        [TestCase("RepairTimberPile", null)] [TestCase("SoddenWorksSalvage", null)]
        [TestCase(Pallet, "Dagger")] [TestCase(Pallet, "Battleaxe")]
        [TestCase(Pallet, "Hatchet")]
        public void TimberDismantlingShowsTheHatchetRequirementAndRefusesWithoutASoundOne(string blueprint, string tool)
        {
            var source = Place(blueprint);
            if (tool != null)
            {
                var item = Carry(tool);
                if (tool == "Hatchet") Assert.True(item.ApplyEffect(new BrokenEffect()));
            }
            var row = WorldInteractionSystem.GatherActions(source, actor).Single(a => a.Name == "Harvest");
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason, Does.Contain("hatchet"));
            Assert.That(source.GetPart<ExaminablePart>().BuildExamineLine(), Does.Contain("hatchet"));
            Assert.False(Harvest(source));
            Assert.AreSame(zone.GetCell(11, 10), zone.GetEntityCell(source));
            Assert.False(source.GetPart<HarvestablePart>().Harvested);
            Assert.Zero(Packed + Ground);
        }

        [TestCase(Pallet, true, 2)] [TestCase(Rig, false, 2)]
        [TestCase("RepairTimberPile", false, 4)] [TestCase("SoddenWorksSalvage", false, 4)]
        [TestCase("Tree", true, 3)]
        [TestCase("DeadTree", false, 2)]
        [TestCase("HollowLog", false, 1)]
        public void UsableHatchetIsKeptWhenDismantling(string blueprint, bool equipped, int timber)
        {
            var hatchet = Carry("Hatchet");
            if (equipped) Assert.True(InventorySystem.Equip(actor, hatchet));
            var source = Place(blueprint);
            Assert.False(WorldInteractionSystem.GatherActions(source, actor).Single(a => a.Command == "Harvest").IsDisabled);
            Assert.True(Harvest(source));
            Assert.AreSame(actor, equipped ? hatchet.GetPart<PhysicsPart>().Equipped : hatchet.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(timber, Packed);
            Assert.Null(zone.GetEntityCell(source));
        }

        [TestCase("RepairTimberPile")]
        [TestCase("SoddenWorksSalvage")]
        public void UnnamedTimberSalvageShowsTheSameYieldWithAndWithoutTheTool(string blueprint)
        {
            var source = Place(blueprint);
            var unavailable = WorldInteractionSystem.GatherActions(source, actor).Single(a => a.Name == "Harvest");
            Assert.True(unavailable.IsDisabled);
            Assert.AreEqual("dismantle for timber (4)", unavailable.Display);
            Carry("Hatchet");
            var ready = WorldInteractionSystem.GatherActions(source, actor).Single(a => a.Command == "Harvest");
            Assert.False(ready.IsDisabled);
            Assert.AreEqual(unavailable.Display, ready.Display);
        }

        [Test]
        public void AuthoredTimberSourcesAndWoodCuttersMatchTheAuditCases()
        {
            var sources = Factory.Blueprints.Values.Where(b => b.Parts.Values.Any(fields =>
                fields.TryGetValue("YieldBlueprint", out var yield) && yield == Product)).Select(b => b.Name);
            CollectionAssert.AreEquivalent(new[] { Pallet, Rig, "RepairTimberPile", "SoddenWorksSalvage",
                "Tree", "DeadTree", "HollowLog", "GleanersDryBranch", Beam, Cart }, sources);
            var cutters = Factory.Blueprints.Values.Where(b => b.Parts.TryGetValue("CuttingTool", out var tool)
                && tool.TryGetValue("WoodStock", out var wood) && string.Equals(wood, "true", StringComparison.OrdinalIgnoreCase))
                .Select(b => b.Name);
            CollectionAssert.AreEquivalent(new[] { "Hatchet" }, cutters);
        }

        [TestCase("Tree", 3)] [TestCase("DeadTree", 2)]
        public void ChoppingATreeClearsOnlyItsOwnObstacle(string blueprint, int yield)
        {
            var hatchet = Carry("Hatchet");
            var dagger = Carry("Dagger");
            Assert.True(InventorySystem.Equip(actor, dagger));
            var ground = Place("Grass");
            var tree = Place(blueprint);
            var cell = zone.GetEntityCell(tree);
            Assert.True(cell.BlocksMovement());
            Assert.AreSame(tree, WorldInteractionSystem.ResolveTarget(cell, actor));
            var row = WorldInteractionSystem.GatherCellActions(tree, cell, actor).Single(a => a.Command == "Harvest");
            StringAssert.Contains("chop", row.Display);
            Assert.True(Harvest(tree));
            Assert.False(cell.BlocksMovement());
            Assert.AreSame(cell, zone.GetEntityCell(ground));
            Assert.False(Harvest(tree));
            Assert.AreEqual(yield, Packed + Ground);
            Assert.Contains(hatchet, Inventory.Objects);
            Assert.AreSame(actor, dagger.GetPart<PhysicsPart>().Equipped);
        }

        InventoryAction[] TimberRows(Entity tool) => InventorySystem.GetActions(actor, tool)
            .Where(row => row.Command?.StartsWith("CutTimber|", StringComparison.Ordinal) == true).ToArray();

        Entity InSight(string blueprint, int x = 11)
        {
            var target = Place(blueprint, x);
            var cell = zone.GetEntityCell(target);
            cell.Explored = cell.IsVisible = true;
            return target;
        }

        [TestCase(Beam, 2)] [TestCase(Cart, 2)]
        [TestCase("Tree", 3)] [TestCase("DeadTree", 2)] [TestCase("HollowLog", 1)]
        [TestCase(Pallet, 2)] [TestCase(Rig, 2)] [TestCase("RepairTimberPile", 4)] [TestCase("SoddenWorksSalvage", 4)]
        public void ChosenWoodToolReachesTheSameTimberAsTheGround(string source, int count)
        {
            var tool = Carry("Hatchet");
            var stock = InSight(source);
            var row = TimberRows(tool).Single();
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            StringAssert.Contains("east", row.Display);
            StringAssert.Contains(stock.GetDisplayName(), row.Display);
            StringAssert.Contains(count.ToString(), row.Display);
            if (source == Rig) StringAssert.Contains("lose workshop", row.Hint);
            Assert.AreEqual(row.Command, TimberRows(tool).Single().Command);
            Assert.True(InventorySystem.PerformAction(actor, tool, row.Command, zone));
            Assert.AreEqual(count, Packed + Ground);
            Assert.True(stock.GetPart<HarvestablePart>().Harvested);
            Assert.IsNull(zone.GetEntityCell(stock));
            Assert.Contains(tool, Inventory.Objects);
            Assert.False(InventorySystem.PerformAction(actor, tool, row.Command, zone));
            Assert.AreEqual(count, Packed + Ground);
        }

        [TestCase(false)] [TestCase(true)]
        public void BeamKeepsItsHaulChoiceAndWarnsBeforeTheSingleCut(bool held)
        {
            var beam = InSight(Beam);
            var cell = zone.GetEntityCell(beam);
            InventoryAction Cut() => WorldInteractionSystem.GatherCellActions(beam, cell, actor).Single(a => a.Name == "Harvest");
            Assert.That(Cut().DisabledReason, Does.Contain("hatchet"));
            Assert.False(Harvest(beam));
            Assert.True(WorldInteractionSystem.GatherActions(beam, actor).Any(a => a.Command == HandlingPart.HaulCommand));
            var tool = Carry("Hatchet");
            string command = TimberRows(tool).Single().Command;
            Assert.That(TimberRows(tool).Single().Hint, Does.Contain("whole beam"));
            Assert.That(Cut().Hint, Does.Contain("whole beam"));
            Assert.That(Cut().Display, Does.Contain("2"));
            Assert.AreEqual(ActionTime.OneAction, Cut().Time);
            if (held)
            {
                Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(actor, beam, zone));
                int speed = actor.GetStatValue("Speed");
                Assert.That(Cut().DisabledReason, Does.Contain("Let go"));
                Assert.False(InventorySystem.PerformAction(actor, tool, command, zone));
                Assert.False(Harvest(beam));
                Assert.AreSame(beam, DragSystem.GetDragged(actor));
                Assert.AreEqual(speed, actor.GetStatValue("Speed"));
                DragSystem.Release(actor);
            }
            Assert.True(Harvest(beam));
            Assert.False(cell.BlocksMovement());
            Assert.False(Harvest(beam));
            Assert.AreEqual(2, Packed);
        }

        [TestCase(null)] [TestCase("Dagger")] [TestCase("Hatchet")]
        public void CartRequiresASoundHatchet(string name)
        {
            var cart = InSight(Cart);
            if (name != null)
            {
                var item = Carry(name);
                if (name == "Hatchet") Assert.True(item.ApplyEffect(new BrokenEffect()));
            }
            var row = WorldInteractionSystem.GatherActions(cart, actor).Single(a => a.Name == "Harvest");
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason, Does.Contain("hatchet"));
            Assert.False(Harvest(cart));
            Assert.Zero(Packed + Ground);
        }

        [TestCase("owned")] [TestCase("hidden")] [TestCase("storage")] [TestCase("yield")]
        [TestCase("burning")] [TestCase("broken")] [TestCase("dead")] [TestCase("material")]
        public void CartRechecksTheTargetAndToolOnBothPaths(string change)
        {
            var tool = Carry("Hatchet");
            var cart = InSight(Cart);
            var cell = zone.GetEntityCell(cart);
            var row = TimberRows(tool).Single();
            Assert.That(row.Hint, Does.Contain("whole cart").And.Not.Contain("strap"));
            switch (change)
            {
                case "owned": cart.Tags["Owned"] = "1"; break;
                case "hidden": cell.IsVisible = false; cell.Explored = false; break;
                case "storage": cart.AddPart(new ContainerPart()); break;
                case "yield": cart.GetPart<HarvestablePart>().YieldMin = 1; break;
                case "burning": Assert.True(cart.ApplyEffect(new BurningEffect(1f, actor), actor, zone)); break;
                case "broken": Assert.True(tool.ApplyEffect(new BrokenEffect())); break;
                case "dead": cart.GetPart<DestructiblePart>().HP = 0; break;
                case "material": cart.GetPart<MaterialPart>().MaterialID = "Stone"; break;
            }
            Assert.IsEmpty(TimberRows(tool));
            Assert.False(InventorySystem.PerformAction(actor, tool, row.Command, zone));
            Assert.False(Harvest(cart));
            Assert.AreSame(cell, zone.GetEntityCell(cart));
            Assert.Zero(Packed + Ground);
        }

        [TestCase("reservation")] [TestCase("owned")] [TestCase("storage")]
        [TestCase("sled")] [TestCase("hidden")] [TestCase("yield")] [TestCase("wall")]
        public void ChangedBeamCannotBeCutFromAnEarlierChoice(string change)
        {
            var tool = Carry("Hatchet");
            var beam = InSight(Beam);
            var cell = zone.GetEntityCell(beam);
            var command = TimberRows(tool).Single().Command;
            Entity sled = null;
            switch (change)
            {
                case "reservation": beam.AddPart(new LocalPorterReservationPart()); break;
                case "owned": beam.Tags["Owned"] = "1"; break;
                case "storage": beam.AddPart(new ContainerPart()); break;
                case "hidden": cell.IsVisible = false; cell.Explored = false; break;
                case "yield": beam.GetPart<HarvestablePart>().YieldMax = 10; break;
                case "wall": beam.Tags["Wall"] = "1"; break;
                case "sled":
                    sled = Carry("CargoSled");
                    var fit = InventorySystem.GetActions(actor, sled).Single(a => a.Command.StartsWith("FitCargoSled|"));
                    Assert.True(InventorySystem.PerformAction(actor, sled, fit.Command, zone));
                    Assert.That(WorldInteractionSystem.GatherActions(beam, actor).Single(a => a.Name == "Harvest").DisabledReason,
                        Does.Contain("cargo sled"));
                    break;
            }
            Assert.IsEmpty(TimberRows(tool));
            Assert.False(InventorySystem.PerformAction(actor, tool, command, zone));
            Assert.False(Harvest(beam));
            Assert.AreSame(cell, zone.GetEntityCell(beam));
            if (sled != null) Assert.AreSame(sled, beam.GetPart<SledLoadPart>().Sled);
            Assert.Zero(Packed + Ground);
        }

        [Test]
        public void LateClaimKeepsTheOriginalSourceWithoutOutput([Values(Beam, Cart)] string source, [Values] bool pack)
        {
            var tool = Carry("Hatchet");
            var stock = InSight(source);
            var command = TimberRows(tool).Single().Command;
            actor.AddPart(new RouteWorkAfterProbe { Run = () => stock.AddPart(new LocalPorterReservationPart()) });
            Assert.False(pack ? InventorySystem.PerformAction(actor, tool, command, zone) : Harvest(stock));
            Assert.True(stock.HasPart<LocalPorterReservationPart>());
            Assert.False(stock.GetPart<HarvestablePart>().Harvested);
            Assert.AreSame(zone.GetCell(11,10), zone.GetEntityCell(stock));
            Assert.Zero(Packed + Ground);
        }

        [Test]
        public void OlderStorageAndExplicitlyRemovedSalvageStayUntouched([Values(Beam, Cart)] string source, [Values] bool removed)
        {
            var stock = Factory.CreateEntity(source);
            Assert.True(stock.IntProperties.ContainsKey("ChopSalvageDefinitionSeen"));
            stock.RemovePart(stock.GetPart<HarvestablePart>());
            if (!removed)
            {
                stock.IntProperties.Remove("ChopSalvageDefinitionSeen");
                stock.AddPart(new ContainerPart());
            }
            Assert.False(PartRoundTripHelper.RoundTripEntityWithFactory(stock, Factory).HasPart<HarvestablePart>());
        }

        [TestCase(false)] [TestCase(true)]
        public void ChosenWoodToolCanKeepOrGiveUpTheLog(bool chooseLog)
        {
            var tool = Carry("Hatchet");
            Assert.True(InventorySystem.Equip(actor, tool));
            var log = InSight("HollowLog", 9);
            var tree = InSight("Tree");
            var stock = log.GetPart<ContainerPart>();
            var moss = Factory.CreateEntity("FireMoss");
            Assert.True(stock.AddItem(moss));
            var rows = TimberRows(tool);
            Assert.AreEqual(2, rows.Length);
            var west = rows.Single(a => a.Display.Contains("west"));
            Assert.That(west.Hint, Does.Contain("spill").And.Contain("destroy").And.Not.Contain("moss"));
            var east = rows.Single(a => a.Display.Contains("east"));
            Assert.False((east.Hint ?? "").Contains("spill"));
            Assert.True(InventorySystem.PerformAction(actor, tool, (chooseLog ? west : east).Command, zone));
            Assert.AreEqual(chooseLog ? 1 : 3, Packed + Ground);
            Assert.AreEqual(chooseLog, zone.GetEntityCell(log) == null);
            Assert.AreEqual(!chooseLog, zone.GetEntityCell(tree) == null);
            Assert.AreEqual(!chooseLog, stock.Contents.Contains(moss));
            Assert.AreSame(chooseLog ? zone.GetCell(9,10) : null, zone.GetEntityCell(moss));
            Assert.AreSame(actor, tool.GetPart<PhysicsPart>().Equipped);
        }

        [TestCase("BoatHookPost")] [TestCase("HitchingPost")]
        [TestCase("Reeds")] [TestCase("DryBrush")] [TestCase("Bush")] [TestCase("Grass")] [TestCase("WoodenBarrel")]
        public void ChosenWoodToolDoesNotTurnOrdinaryPlantsOrPropsIntoTimber(string source)
        {
            var tool = Carry("Hatchet");
            InSight(source);
            Assert.IsEmpty(TimberRows(tool));
        }

        [TestCase("hidden")] [TestCase("moved")] [TestCase("actor moved")] [TestCase("burning")]
        [TestCase("concealed")] [TestCase("dropped")]
        [TestCase("replaced")] [TestCase("yield")] [TestCase("broken")] [TestCase("late break")]
        public void ChosenWoodToolCannotSwitchToolOrSource(string change)
        {
            var first = Carry("Hatchet");
            Assert.True(InventorySystem.Equip(actor, first));
            var chosen = Carry("Hatchet");
            var log = InSight("HollowLog");
            var cell = zone.GetEntityCell(log);
            var moss = Factory.CreateEntity("FireMoss");
            Assert.True(log.GetPart<ContainerPart>().AddItem(moss));
            var row = TimberRows(chosen).Single();
            if (change == "hidden") cell.IsVisible = false;
            if (change == "moved") { zone.RemoveEntity(log); Assert.True(zone.AddEntity(log, 10, 11)); }
            if (change == "concealed") log.GetPart<RenderPart>().Visible = false;
            if (change == "dropped") Assert.True(InventorySystem.Drop(actor, chosen, zone));
            if (change == "actor moved") { zone.RemoveEntity(actor); Assert.True(zone.AddEntity(actor, 11, 11)); }
            if (change == "burning") Assert.True(log.ApplyEffect(new BurningEffect()));
            if (change == "replaced") { zone.RemoveEntity(log); InSight("HollowLog"); }
            if (change == "yield") log.GetPart<HarvestablePart>().YieldMax = 2;
            if (change == "broken") Assert.True(chosen.ApplyEffect(new BrokenEffect()));
            if (change == "late break") actor.AddPart(new BreakToolAfterAction { Tool = chosen });
            Assert.False(InventorySystem.PerformAction(actor, chosen, row.Command, zone));
            Assert.AreEqual(0, Packed + Ground);
            Assert.False(log.GetPart<HarvestablePart>().Harvested);
            Assert.Contains(moss, log.GetPart<ContainerPart>().Contents);
            Assert.IsNull(zone.GetEntityCell(moss));
            if (change is "late break" or "broken")
            {
                Assert.True(chosen.HasEffect<BrokenEffect>());
                Assert.AreSame(cell, zone.GetEntityCell(log));
                Assert.AreEqual(1, TimberRows(first).Length);
            }
        }

        sealed class BreakToolAfterAction : Part
        {
            public override string Name => "BreakToolAfterAction";
            public Entity Tool;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") Tool.ApplyEffect(new BrokenEffect());
                return true;
            }
        }

        [TestCase(Pallet)] [TestCase("HollowLog")] [TestCase("Tree")]
        public void ToolBrokenDuringDismantlingLeavesTheSourceAndItsContentsIntact(string blueprint)
        {
            var hatchet = Carry("Hatchet");
            var source = Place(blueprint);
            var container = source.GetPart<ContainerPart>();
            Entity[] items = container == null ? Array.Empty<Entity>() : new[]
                { Factory.CreateEntity("KnotflaxCord"), Factory.CreateEntity("Dagger") };
            foreach (var item in items) Assert.True(container.AddItem(item));
            actor.AddPart(new BreakToolAfterAction { Tool = hatchet });
            Assert.False(Harvest(source));
            Assert.True(hatchet.HasEffect<BrokenEffect>());
            Assert.AreSame(zone.GetCell(11, 10), zone.GetEntityCell(source));
            Assert.False(source.GetPart<HarvestablePart>().Harvested);
            if (container != null) CollectionAssert.AreEqual(items, container.Contents);
            foreach (var item in items)
            {
                Assert.AreSame(source, item.GetPart<PhysicsPart>().InInventory);
                Assert.IsNull(zone.GetEntityCell(item));
            }
            Assert.Zero(Packed + Ground);
        }

        [TestCase(Beam, 2)] [TestCase(Cart, 2)]
        [TestCase("Tree", 3)] [TestCase("DeadTree", 2)] [TestCase("HollowLog", 1)]
        public void ExistingSceneryInSavesGainsTheChopAction(string blueprint, int yield)
        {
            var oldSource = Factory.CreateEntity(blueprint);
            oldSource.RemovePart(oldSource.GetPart<HarvestablePart>());
            oldSource.IntProperties.Remove("ChopSalvageDefinitionSeen");
            var loaded = PartRoundTripHelper.RoundTripEntityWithFactory(oldSource, Factory);
            Assert.True(zone.AddEntity(loaded, 11, 10));
            zone.GetCell(11, 10).Explored = zone.GetCell(11, 10).IsVisible = true;
            Carry("Hatchet");
            Assert.True(Harvest(loaded));
            Assert.AreEqual(yield, Packed);
        }

        [Test]
        public void ChoppingAKnownLogPacksTimberAndDropsItsContentsForOrdinaryPickup()
        {
            Carry("Hatchet");
            var log = Place("HollowLog");
            var container = log.GetPart<ContainerPart>();
            var dagger = Factory.CreateEntity("Dagger");
            Assert.True(container.AddItem(dagger));
            var cell = zone.GetEntityCell(log);
            Assert.True(cell.BlocksMovement());
            var row = WorldInteractionSystem.GatherCellActions(log, cell, actor).Single(a => a.Command == "Harvest");
            Assert.AreEqual("chop for timber (1)", row.Display);
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(log, row.Command), actor, zone).Success);
            Assert.AreEqual(1, Packed);
            Assert.False(cell.BlocksMovement());
            Assert.IsEmpty(container.Contents);
            Assert.AreSame(cell, zone.GetEntityCell(dagger));
            CollectionAssert.DoesNotContain(Inventory.Objects, dagger);
        }

        [TestCase("WellmeetGuestLocker")] [TestCase("CounterStoreChest")]
        [TestCase("SoddenWorksLocker")] [TestCase("WoodenBarrel")]
        [TestCase("Chest")] [TestCase("BaseChest")] [TestCase("StillleafFileCabinet")]
        [TestCase("LockedChest")] [TestCase("Crate")] [TestCase("GantryExchangeCounter")]
        [TestCase("QuillholdArchiveShelf")] [TestCase("CampBox")]
        public void BreakingAnAuthoredContainerSpillsItsExactContents(string blueprint)
        {
            var owner = Place(blueprint);
            var cell = zone.GetEntityCell(owner);
            var container = owner.GetPart<ContainerPart>();
            var cord = Factory.CreateEntity("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 3;
            var contents = blueprint == "StillleafFileCabinet"
                ? new[] { cord } : new[] { cord, Factory.CreateEntity("Dagger") };
            foreach (var item in contents) Assert.True(container.AddItem(item));

            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Damage(owner, 100, actor, zone));

            Assert.Null(zone.GetEntityCell(owner));
            Assert.IsEmpty(container.Contents);
            Assert.AreEqual(3, cord.GetPart<StackerPart>().StackCount);
            Assert.True(MovementSystem.TryMoveTo(actor, zone, 11, 10));
            foreach (var item in contents)
            {
                Assert.AreSame(cell, zone.GetEntityCell(item));
                Assert.Null(item.GetPart<PhysicsPart>().InInventory);
                Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(item, autoEquip: false), actor, zone).Success);
                Assert.Contains(item, Inventory.Objects);
            }
        }

        [TestCase("PeatWorksStillCase")] [TestCase("CurationConservationCase")]
        public void ProtectedFieldCasesRetainTheirExactContents(string blueprint)
        {
            var owner = Place(blueprint);
            var container = owner.GetPart<ContainerPart>();
            var cord = Factory.CreateEntity("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 3;
            Assert.True(container.AddItem(cord));

            Assert.False(WorldInteractionSystem.GatherActions(owner, actor).Any(a => a.Name is "Harvest" or "Break"));
            Assert.AreEqual(DestroyVerdict.NotBreakable, DestructionSystem.Damage(owner, 100, actor, zone));
            Assert.AreSame(owner, cord.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(3, cord.GetPart<StackerPart>().StackCount);
            CollectionAssert.AreEqual(new[] { cord }, container.Contents);
        }

        [Test]
        public void RealPalletOffersOneExplicitDismantleAlongsideHaulingAndExistingHarvestStaysNamed()
        {
            var control = Place("RepairClayBank", 12);
            var oldAction = WorldInteractionSystem.GatherActions(control, actor).Single(a => a.Command == "Harvest");
            Assert.AreEqual("harvest", oldAction.Display);
            var pallet = Place();
            var physics = pallet.GetPart<PhysicsPart>();
            var handling = pallet.GetPart<HandlingPart>();
            var harvest = pallet.GetPart<HarvestablePart>();
            Assert.NotNull(physics); Assert.NotNull(handling); Assert.NotNull(harvest);
            Assert.True(physics.Solid); Assert.False(physics.Takeable);
            Assert.False(handling.Carryable); Assert.False(handling.Throwable);
            Assert.AreEqual(90, physics.Weight); Assert.AreEqual(90, handling.Weight);
            Assert.AreEqual("Heavy", handling.BulkClass);
            Assert.Null(pallet.GetPart<DestructiblePart>(), "Dismantling is the one authored consumption/yield path.");
            Assert.AreEqual(Product, harvest.YieldBlueprint);
            Assert.AreEqual(2, harvest.YieldMin); Assert.AreEqual(2, harvest.YieldMax);
            Assert.AreEqual(100, harvest.YieldChance); Assert.False(harvest.Harvested);
            Carry("Hatchet");
            var actions = WorldInteractionSystem.GatherActions(pallet, actor);
            var action = actions.Single(a => a.Command == "Harvest");
            Assert.AreEqual("Harvest", action.Name); Assert.AreEqual(ActionLabel, action.Display);
            Assert.AreEqual('h', action.Key); Assert.False(action.FireOnActor);
            Assert.True(actions.Any(a => a.Command == HandlingPart.HaulCommand));
        }

        [TestCase(11, false)] [TestCase(12, true)]
        public void HaulingHasAnHonestStrengthBoundaryButDismantlingDoesNot(int strength, bool canHaul)
        {
            actor.Statistics["Strength"].BaseValue = strength;
            Carry("Hatchet");
            var pallet = Place();
            Assert.AreEqual(canHaul, DragRules.CanDrag(actor, pallet) == DragVerdict.Ok);
            Assert.AreEqual(canHaul, WorldInteractionSystem.GatherActions(pallet, actor)
                .Any(a => a.Command == HandlingPart.HaulCommand));
            Assert.True(Harvest(pallet)); Assert.AreEqual(2, Packed);
            Assert.Null(zone.GetEntityCell(pallet)); Assert.True(pallet.GetPart<HarvestablePart>().Harvested);
            Assert.False(Harvest(pallet)); Assert.AreEqual(2, Packed);
            Assert.False(WorldInteractionSystem.GatherActions(pallet, actor).Any(a => a.Command == "Harvest"));
        }

        [Test]
        public void EveryTimberUnitIsPackedOrLeftAtTheConsumedSourceCell([Values(Pallet, Cart)] string source, [Values(0, 1, 2)] int freeWeight)
        {
            Carry("Hatchet");
            var stock = InSight(source);
            var unrelated = Factory.CreateEntity("Bone"); Assert.True(zone.AddEntity(unrelated, 11, 10));
            int initial = Packed;
            Inventory.MaxWeight = Inventory.GetCarriedWeight() + freeWeight;
            Assert.True(Harvest(stock));
            Assert.AreEqual(initial + freeWeight, Packed); Assert.AreEqual(2 - freeWeight, Ground);
            Assert.AreEqual(2, Packed - initial + Ground);
            Assert.Null(zone.GetEntityCell(stock));
            Assert.AreSame(zone.GetCell(11, 10), zone.GetEntityCell(unrelated));
            Assert.That(zone.GetCell(11, 10).Objects, Does.Contain(unrelated));
            foreach (var timber in zone.GetReadOnlyEntities().Where(e => e.BlueprintName == Product))
                Assert.AreEqual((11, 10), zone.GetEntityPosition(timber));
            Assert.False(Harvest(stock)); Assert.AreEqual(2, Packed - initial + Ground);
        }

        [TestCase(false)] [TestCase(true)]
        public void DismantlingHeldPalletReleasesGripAndNeverPullsConsumedOwnerBack(bool held)
        {
            Carry("Hatchet");
            var pallet = Place();
            int speed = actor.GetStatValue("Speed");
            if (held)
            {
                Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(actor, pallet, zone));
                Assert.Less(actor.GetStatValue("Speed"), speed);
                Assert.AreSame(pallet, DragSystem.GetDragged(actor));
            }
            Assert.True(Harvest(pallet));
            Assert.Null(actor.GetPart<DragPart>()); Assert.Null(pallet.GetPart<DraggedPart>());
            Assert.AreEqual(speed, actor.GetStatValue("Speed"));
            Assert.True(MovementSystem.TryMoveTo(actor, zone, 9, 10));
            Assert.Null(zone.GetEntityCell(pallet)); Assert.AreEqual(2, Packed);
            Assert.AreEqual(speed, actor.GetStatValue("Speed"));
        }

        [TestCase(Beam, 2)] [TestCase(Cart, 2)] [TestCase(Pallet, 2)] [TestCase("HollowLog", 1)]
        public void ChopAndExactGroundContentsPersistAcrossASessionReplacement(string blueprint, int timberCount)
        {
            Carry("Hatchet");
            var source = InSight(blueprint);
            string id = source.ID;
            var container = source.GetPart<ContainerPart>();
            var cord = container == null ? null : Factory.CreateEntity("KnotflaxCord");
            var dagger = container == null ? null : Factory.CreateEntity("Dagger");
            if (cord != null)
            {
                cord.GetPart<StackerPart>().StackCount = 3;
                Assert.True(container.AddItem(cord));
                Assert.True(container.AddItem(dagger));
            }
            Inventory.MaxWeight = 0;
            Assert.True(Harvest(source));
            Assert.AreEqual(timberCount, Ground);
            if (cord != null)
            {
                Assert.IsEmpty(container.Contents);
                Assert.AreEqual((11, 10), zone.GetEntityPosition(cord));
                Assert.Null(cord.GetPart<PhysicsPart>().InInventory);
                Assert.AreEqual(3, cord.GetPart<StackerPart>().StackCount);
            }
            var timberIds = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == Product)
                .Select(e => e.ID).ToArray();
            var manager = new OverworldZoneManager(null, 729490642);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { zone.ZoneID, zone } },
                zone.ZoneID, new Dictionary<string, List<ZoneConnection>>());
            var turns = new TurnManager();
            turns.RestoreSavedState(17, true, actor, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = actor, Energy = 1000 } });
            var loaded = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("pallet-save", "pallet", manager, turns, actor));
            var restored = loaded.ZoneManager.ActiveZone;
            Assert.AreNotSame(zone, restored);
            Assert.False(restored.GetReadOnlyEntities().Any(e => e.ID == id));
            Assert.AreEqual(timberCount, Units(restored.GetReadOnlyEntities()));
            CollectionAssert.AreEquivalent(timberIds, restored.GetReadOnlyEntities()
                .Where(e => e.BlueprintName == Product).Select(e => e.ID));
            foreach (var timber in restored.GetReadOnlyEntities().Where(e => e.BlueprintName == Product))
                Assert.AreEqual((11, 10), restored.GetEntityPosition(timber));
            if (cord != null)
            {
                var spilled = restored.GetReadOnlyEntities().Single(e => e.ID == cord.ID);
                Assert.AreEqual((11, 10), restored.GetEntityPosition(spilled));
                Assert.AreEqual(3, spilled.GetPart<StackerPart>().StackCount);
                Assert.Null(spilled.GetPart<PhysicsPart>().InInventory);
                var spilledDagger = restored.GetReadOnlyEntities().Single(e => e.ID == dagger.ID);
                Assert.AreEqual((11, 10), restored.GetEntityPosition(spilledDagger));
                Assert.Null(spilledDagger.GetPart<PhysicsPart>().InInventory);
            }
            var spent = PartRoundTripHelper.RoundTripEntity(source);
            Assert.True(restored.AddEntity(spent, 11, 10));
            Assert.False(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(spent, "Harvest"),
                loaded.Player, restored).Success, "Explicit stale-reference probe cannot mint new output.");
            Assert.AreEqual(timberCount, Units(restored.GetReadOnlyEntities()));
        }
    }
}
