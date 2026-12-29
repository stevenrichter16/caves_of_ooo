using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabDispositionSaveTests : FiftyWorldFixture
    {
        [SetUp] public void Prepare() { ThrowCloneFaultPart.Callback = null; }
        [TearDown] public void Clear() { ThrowCloneFaultPart.Callback = null; AsciiFxBus.Clear(); }

        sealed class RefuseAfter : IInventoryCommand
        {
            readonly IInventoryCommand inner;
            internal RefuseAfter(IInventoryCommand inner) { this.inner = inner; }
            public string Name => "DispositionSaveRefusal";
            public InventoryValidationResult Validate(InventoryContext context) => inner.Validate(context);
            public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
            {
                var result = inner.Execute(context, transaction);
                return result.Success ? InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "Outer refusal") : result;
            }
        }

        void ReloadSession()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, false);
            manager.SetActiveZone(Zone);
            var state = GameSessionState.Capture("design-lab-disposition-save", "core-probe", manager, Clock, Actor);
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, Factory));
            Zone = loaded.ZoneManager.ActiveZone;
            Actor = loaded.Player;
            Clock = loaded.TurnManager;
            SettlementRuntime.ActiveZone = Zone;
        }

        Entity[] CheckOwners(Entity receiver)
        {
            var items = new List<Entity>();
            foreach (var owner in new[] { Actor, receiver })
            {
                var inventory = owner.GetPart<InventoryPart>();
                foreach (var item in inventory.Objects)
                {
                    Assert.AreSame(owner, item.GetPart<PhysicsPart>().InInventory);
                    Assert.Null(item.GetPart<PhysicsPart>().Equipped);
                    Assert.Null(item.SpatialZone);
                    items.Add(item);
                }
                foreach (var item in inventory.GetAllEquipped())
                {
                    Assert.AreSame(owner, item.GetPart<PhysicsPart>().Equipped);
                    Assert.Null(item.GetPart<PhysicsPart>().InInventory);
                    Assert.Null(item.SpatialZone);
                    items.Add(item);
                }
            }
            foreach (var item in Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Dagger" || e.BlueprintName == "Torch"))
            {
                Assert.AreSame(Zone, item.SpatialZone);
                Assert.Null(item.GetPart<PhysicsPart>().InInventory);
                Assert.Null(item.GetPart<PhysicsPart>().Equipped);
                items.Add(item);
            }
            Assert.AreEqual(items.Count, items.Distinct().Count(), "Each physical item has one authoritative owner.");
            Assert.AreEqual(items.Count, items.Select(e => e.ID).Distinct().Count(), "Physical item IDs are distinct.");
            Assert.AreEqual(3, items.Where(e => e.BlueprintName == "Dagger").Sum(e => e.GetPart<StackerPart>().StackCount));
            Assert.AreEqual(1, items.Where(e => e.BlueprintName == "Torch").Sum(e => e.GetPart<StackerPart>().StackCount));
            return items.ToArray();
        }

        [TestCase("clone_refusal")]
        [TestCase("outer_refusal")]
        [TestCase("ground")]
        [TestCase("equipped")]
        public void CompleteSessionKeepsSettledCustodyAndAllowsUsingTheRestoredUnit(string mode)
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.4.4.12");
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            SettlementRuntime.ActiveZone = Zone;
            Clock.RestoreSavedState(100, true, Actor, new List<TurnManager.SavedTurnEntry>
            { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = 1000 } });
            var receiver = Place("Player");
            receiver.GetStat("Strength").BaseValue = 16;
            string receiverId = receiver.ID;
            var source = Carry("Dagger"); source.GetPart<StackerPart>().StackCount = 3;
            string sourceId = source.ID;
            var other = Carry("Torch"); string torchId = other.ID;
            var probe = new ThrowCloneFaultPart(); source.AddPart(probe);
            bool called = false;
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                called = true;
                Assert.True(InventorySystem.Drop(Actor, other, Zone));
                if (mode == "clone_refusal") throw new InvalidOperationException("After independent torch drop");
            };
            IInventoryCommand command = new DropPartialCommand(source, 1);
            if (mode == "outer_refusal") command = new RefuseAfter(command);
            var result = InventorySystem.ExecuteCommand(command, Actor, Zone);
            Assert.True(called);
            bool succeeded = mode == "ground" || mode == "equipped";
            Assert.AreEqual(succeeded, result.Success);
            source.RemovePart(probe);
            if (mode == "equipped")
                Assert.True(InventorySystem.Pickup(receiver, Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Dagger"), Zone));
            var before = CheckOwners(receiver);
            var itemIds = before.Select(e => e.ID).OrderBy(id => id).ToArray();
            int sourceCount = succeeded ? 2 : 3;

            ReloadSession();
            receiver = Zone.GetReadOnlyEntities().Single(e => e.ID == receiverId);
            var after = CheckOwners(receiver);
            CollectionAssert.AreEqual(itemIds, after.Select(e => e.ID).OrderBy(id => id));
            source = Pack.Objects.Single(e => e.ID == sourceId);
            Assert.AreEqual(sourceCount, source.GetPart<StackerPart>().StackCount);
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Zone.GetReadOnlyEntities().Single(e => e.ID == torchId)));
            Assert.AreEqual(mode == "equipped" ? 1 : 0, receiver.GetPart<InventoryPart>().GetAllEquipped().Count());

            if (mode != "equipped")
            {
                if (!succeeded) Assert.True(InventorySystem.DropPartial(Actor, source, 1, Zone));
                Assert.True(InventorySystem.Pickup(receiver, Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Dagger"), Zone));
            }
            var unit = receiver.GetPart<InventoryPart>().GetAllEquipped().Single(e => e.BlueprintName == "Dagger");
            string unitId = unit.ID;
            var thrown = InventorySystem.ExecuteCommand(new ThrowItemCommand(unit, 14, 10), receiver, Zone);
            Assert.True(thrown.Success, thrown.ErrorMessage);
            Assert.True(thrown.ActionCommitted);
            Assert.AreEqual((14, 10), Zone.GetEntityPosition(unit));
            CheckOwners(receiver);

            ReloadSession();
            receiver = Zone.GetReadOnlyEntities().Single(e => e.ID == receiverId);
            CheckOwners(receiver);
            Assert.AreEqual((14, 10), Zone.GetEntityPosition(Zone.GetReadOnlyEntities().Single(e => e.ID == unitId)));
            Assert.AreEqual(2, Pack.Objects.Single(e => e.ID == sourceId).GetPart<StackerPart>().StackCount);
        }
    }
}
