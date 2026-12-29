using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabEquipPreparationTests : FiftyWorldFixture
    {
        [SetUp] public void Prepare() { ThrowCloneFaultPart.Callback = null; }
        [TearDown] public void Clear() { ThrowCloneFaultPart.Callback = null; }

        Entity Stack(out int unrelated)
        {
            var source = Carry("Dagger");
            source.GetPart<StackerPart>().StackCount = 3;
            Actor.GetStat("Speed").Penalty += 7;
            unrelated = Actor.GetStat("Speed").Penalty;
            source.GetPart<HandlingPart>().CarryMovePenalty = 4;
            Pack.RefreshHandlingCarryPenalty();
            Assert.AreEqual(unrelated + 12, Actor.GetStat("Speed").Penalty);
            return source;
        }

        void CheckSettledQuantity(int quantity, int equipped, int unrelated)
        {
            var carried = Pack.Objects.Where(e => e.BlueprintName == "Dagger").ToArray();
            var worn = Pack.GetAllEquipped().Where(e => e.BlueprintName == "Dagger").ToArray();
            Assert.AreEqual(equipped, worn.Length);
            Assert.AreEqual(quantity, carried.Concat(worn).Sum(e => e.GetPart<StackerPart>().StackCount));
            Assert.AreEqual(unrelated + (quantity - equipped) * 4, Actor.GetStat("Speed").Penalty);
            foreach (var item in carried)
            {
                Assert.AreSame(Actor, item.GetPart<PhysicsPart>().InInventory);
                Assert.Null(item.GetPart<PhysicsPart>().Equipped);
            }
            foreach (var item in worn)
            {
                Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
                Assert.AreSame(Actor, item.GetPart<PhysicsPart>().Equipped);
                Assert.Null(item.GetPart<PhysicsPart>().InInventory);
            }
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "Dagger"));
        }

        [TestCase(2, true)] [TestCase(-2, true)]
        [TestCase(2, false)] [TestCase(-2, false)]
        public void RefusedPreparationKeepsIndependentQuantityAndRefreshesItsCarryCost(int delta, bool throws)
        {
            var source = Stack(out int unrelated);
            source.AddPart(new ThrowCloneFaultPart());
            bool called = false;
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                called = true;
                source.GetPart<StackerPart>().StackCount += delta;
                if (throws) throw new InvalidOperationException("Independent quantity changed during equip preparation");
                Assert.True(clone.RemovePart(clone.GetPart<StackerPart>()));
            };
            var result = InventorySystem.ExecuteCommand(new EquipCommand(source), Actor, Zone);
            Assert.True(called);
            Assert.False(result.Success);
            Assert.AreEqual(3 + delta, source.GetPart<StackerPart>().StackCount);
            CheckSettledQuantity(3 + delta, 0, unrelated);
            Assert.True(InventorySystem.Equip(Actor, source), "A refused preparation releases its claim for a normal retry.");
            CheckSettledQuantity(3 + delta, 1, unrelated);
        }

        [TestCase(false)] [TestCase(true)]
        public void OrdinarySplitEquipPreservesQuantityAndOtherPenalty(bool withInitializer)
        {
            var source = Stack(out int unrelated);
            if (withInitializer) source.AddPart(new ThrowCloneFaultPart());
            Assert.True(InventorySystem.Equip(Actor, source));
            Assert.AreEqual(2, source.GetPart<StackerPart>().StackCount);
            CheckSettledQuantity(3, 1, unrelated);
        }

        [Test]
        public void IndependentTorchDropSurvivesAnEquipCloneFailure()
        {
            var source = Stack(out int unrelated);
            var torch = Carry("Torch");
            source.AddPart(new ThrowCloneFaultPart());
            bool called = false;
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                called = true;
                Assert.True(InventorySystem.Drop(Actor, torch, Zone));
                throw new InvalidOperationException("After independent torch drop");
            };
            Assert.False(InventorySystem.ExecuteCommand(new EquipCommand(source), Actor, Zone).Success);
            Assert.True(called);
            Assert.False(Pack.Contains(torch));
            Assert.Null(torch.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(Zone.GetEntityCell(Actor), Zone.GetEntityCell(torch));
            CheckSettledQuantity(3, 0, unrelated);
        }
    }
}
