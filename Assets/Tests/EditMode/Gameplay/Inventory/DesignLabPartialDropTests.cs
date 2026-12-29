using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabPartialDropTests : FiftyWorldFixture
    {
        [SetUp] public void Prepare() { ThrowCloneFaultPart.Callback = null; }
        [TearDown] public void Clear() { ThrowCloneFaultPart.Callback = null; MessageLog.OnMessage = null; }

        sealed class FailAfter : IInventoryCommand
        {
            readonly IInventoryCommand inner;
            internal FailAfter(IInventoryCommand inner) { this.inner = inner; }
            public string Name => "PartialDropOuterFailure";
            public InventoryValidationResult Validate(InventoryContext context) => inner.Validate(context);
            public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
            {
                var result = inner.Execute(context, transaction);
                return result.Success
                    ? InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "After partial drop")
                    : result;
            }
        }

        [TestCase("success")]
        [TestCase("clone_exception")]
        [TestCase("outer_failure")]
        public void IndependentDropDuringCloneKeepsItsSingleGroundOwner(string outcome)
        {
            var source = Carry("Dagger"); source.GetPart<StackerPart>().StackCount = 3;
            source.AddPart(new ThrowCloneFaultPart());
            var other = Carry("Torch");
            bool called = false;
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                called = true;
                Assert.True(InventorySystem.Drop(Actor, other, Zone));
                if (outcome == "clone_exception") throw new InvalidOperationException("After independent drop");
            };
            IInventoryCommand command = new DropPartialCommand(source, 1);
            if (outcome == "outer_failure") command = new FailAfter(command);
            var result = InventorySystem.ExecuteCommand(command, Actor, Zone);
            Assert.True(called);
            Assert.AreEqual(outcome == "success", result.Success);
            Assert.False(Pack.Contains(other), "A completed independent drop must not be reinserted by rollback.");
            Assert.Null(other.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(Zone.GetEntityCell(Actor), Zone.GetEntityCell(other));
            Assert.AreEqual(1, Zone.GetReadOnlyEntities().Count(e => e == other));
            Assert.AreEqual(outcome == "success" ? 2 : 3, source.GetPart<StackerPart>().StackCount);
            Assert.AreSame(Actor, source.GetPart<PhysicsPart>().InInventory);
            var ground = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Dagger").ToArray();
            Assert.AreEqual(outcome == "success" ? 1 : 0, ground.Length);
            if (ground.Length == 1) Assert.AreEqual(1, ground[0].GetPart<StackerPart>().StackCount);
            Assert.AreEqual(3, Pack.Objects.Where(e => e.BlueprintName == "Dagger").Sum(e => e.GetPart<StackerPart>().StackCount)
                + ground.Sum(e => e.GetPart<StackerPart>().StackCount));
        }

        [TestCase(2, true)] [TestCase(-2, true)]
        [TestCase(2, false)] [TestCase(-2, false)]
        public void PreparationPreservesCurrentSourceQuantityAndCarryCost(int delta, bool throws)
        {
            var source = Carry("Dagger"); source.GetPart<StackerPart>().StackCount = 3;
            source.AddPart(new ThrowCloneFaultPart());
            int unrelated = Actor.GetStat("Speed").Penalty;
            source.GetPart<HandlingPart>().CarryMovePenalty = 4;
            Pack.RefreshHandlingCarryPenalty();
            Assert.AreEqual(unrelated + 12, Actor.GetStat("Speed").Penalty);
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                source.GetPart<StackerPart>().StackCount += delta;
                if (throws) throw new InvalidOperationException("Independent quantity before debit");
            };
            var result = InventorySystem.ExecuteCommand(new DropPartialCommand(source, 1), Actor, Zone);
            bool succeeds = !throws && 3 + delta > 1;
            Assert.AreEqual(succeeds, result.Success);
            int remaining = 3 + delta - (succeeds ? 1 : 0);
            Assert.AreEqual(remaining, source.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(unrelated + remaining * 4, Actor.GetStat("Speed").Penalty);
            Assert.AreEqual(succeeds ? 1 : 0, Zone.GetReadOnlyEntities().Count(e => e.BlueprintName == "Dagger"));
        }

        [TestCase(false)] [TestCase(true)]
        public void ClayPartialDropConservesQuantityAndOriginalUnits(bool rollback)
        {
            var source = Carry("FireClay"); source.GetPart<StackerPart>().StackCount = 3;
            string key = Guid.NewGuid().ToString("N");
            source.AddPart(new ConnectedClayOriginPart { WorldKey = key, OwnerID = source.ID, Units = 3 });
            IInventoryCommand command = new DropPartialCommand(source, 1);
            if (rollback) command = new FailAfter(command);
            Assert.AreEqual(!rollback, InventorySystem.ExecuteCommand(command, Actor, Zone).Success);
            Assert.AreEqual(rollback ? 3 : 2, source.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(rollback ? 3 : 2, ConnectedClayProvenance.Mask(source, key));
            var ground = Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "FireClay").ToArray();
            Assert.AreEqual(rollback ? 0 : 1, ground.Length);
            if (ground.Length == 1)
            {
                Assert.AreEqual(1, ground[0].GetPart<StackerPart>().StackCount);
                Assert.AreEqual(1, ConnectedClayProvenance.Mask(ground[0], key));
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void GroundUnitCannotBePickedUpUntilItsDropTransactionSettles(bool rollback)
        {
            var source = Carry("Dagger"); source.GetPart<StackerPart>().StackCount = 3;
            var receiver = Place("Player");
            bool entered = false, nestedPickup = false;
            MessageLog.OnMessage = message =>
            {
                if (entered || !message.StartsWith("You drop ", StringComparison.Ordinal)) return;
                entered = true;
                var unit = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Dagger");
                nestedPickup = InventorySystem.Pickup(receiver, unit, Zone);
            };
            IInventoryCommand command = new DropPartialCommand(source, 1);
            if (rollback) command = new FailAfter(command);
            var result = InventorySystem.ExecuteCommand(command, Actor, Zone);
            MessageLog.OnMessage = null;
            Assert.True(entered);
            Assert.AreEqual(!rollback, result.Success);
            var receiverInventory = receiver.GetPart<InventoryPart>();
            Assert.AreEqual(3, Count("Dagger") + receiverInventory.Objects.Concat(receiverInventory.EquippedItems.Values)
                .Distinct().Where(e => e.BlueprintName == "Dagger").Sum(e => e.GetPart<StackerPart>().StackCount),
                "Rollback must not restore quantity already taken by another owner.");
            Assert.False(nestedPickup, "The newly split unit belongs to the pending drop transaction.");
            Assert.IsEmpty(receiver.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(rollback ? 3 : 2, source.GetPart<StackerPart>().StackCount);
            if (rollback) Assert.True(InventorySystem.DropPartial(Actor, source, 1, Zone), "Rollback releases claims for retry.");
            var ground = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Dagger");
            Assert.True(InventorySystem.Pickup(receiver, ground, Zone), "A settled drop permits ordinary pickup.");
            Assert.True(receiver.GetPart<InventoryPart>().Contains(ground));
            var physics = ground.GetPart<PhysicsPart>();
            Assert.AreSame(receiver, physics.InInventory ?? physics.Equipped);
            Assert.False(physics.InInventory != null && physics.Equipped != null);
            Assert.Null(Zone.GetEntityCell(ground));
        }
    }
}
