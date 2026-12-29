using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabThrowSplitRefundTests : FiftyWorldFixture
    {
        [SetUp] public void PrepareThrow()
        {
            ThrowCloneFaultPart.Callback = null;
            Actor.GetStat("Strength").BaseValue = 16;
            AsciiFxBus.Clear();
        }
        [TearDown] public void ClearThrow()
        {
            ThrowCloneFaultPart.Callback = null;
            AsciiFxBus.Clear();
        }

        Entity Source()
        {
            var item = Carry("Dagger");
            item.GetPart<StackerPart>().StackCount = 3;
            item.AddPart(new ThrowCloneFaultPart());
            return item;
        }

        void RefusedAndKept(Entity source, int expected)
        {
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(source, 14, 10), Actor, Zone);
            Assert.False(result.Success);
            Assert.False(result.ActionCommitted);
            Assert.AreEqual(expected, source.GetPart<StackerPart>().StackCount);
            Assert.AreSame(Actor, source.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, Pack.Objects.Count(e => e == source));
            Assert.IsEmpty(Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Dagger"));
            var effects = AsciiFxBus.Drain();
            try { Assert.False(effects.Any(e => e.Type == AsciiFxRequestType.Projectile)); }
            finally { foreach (var effect in effects) AsciiFxBus.Release(effect); }
        }

        [TestCase(2, false)] [TestCase(2, true)]
        [TestCase(-1, false)] [TestCase(-1, true)]
        [TestCase(-2, false)] [TestCase(-2, true)]
        public void RefusedSplitDoesNotEraseAnIndependentSourceQuantityChange(int delta, bool throws)
        {
            var source = Source();
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                source.GetPart<StackerPart>().StackCount += delta;
                if (throws) throw new InvalidOperationException("after independent source change");
            };
            RefusedAndKept(source, 3 + delta);
        }

        [Test]
        public void UnchangedSourceWithCloneExceptionKeepsAllThreeUnits()
        {
            var source = Source();
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone != source) throw new InvalidOperationException("no source change");
            };
            RefusedAndKept(source, 3);
        }

        [Test]
        public void OriginChangeAfterExtractionRefundsExactlyOneUnit()
        {
            var source = Source();
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                Assert.True(Zone.MoveEntity(Actor, 20, 10));
            };
            RefusedAndKept(source, 3);
            Assert.AreEqual((20, 10), Zone.GetEntityPosition(Actor));
        }

        [Test]
        public void NormalThrowStillKeepsTwoAndLandsOne()
        {
            var source = Source();
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(source, 14, 10), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.True(result.ActionCommitted);
            Assert.AreEqual(2, source.GetPart<StackerPart>().StackCount);
            var unit = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Dagger");
            Assert.AreEqual(1, unit.GetPart<StackerPart>().StackCount);
            Assert.AreEqual((14, 10), Zone.GetEntityPosition(unit));
            Assert.AreNotSame(source, unit);
        }

        [TestCase(0)] [TestCase(2)]
        public void ACloneMissingItsStackerCannotLoseSourceUnits(int delta)
        {
            var source = Source();
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                source.GetPart<StackerPart>().StackCount += delta;
                clone.RemovePart(clone.GetPart<StackerPart>());
            };
            RefusedAndKept(source, 3 + delta);
        }

        [Test]
        public void CloneFailureCannotRewriteAStackerRehomedByTheCallback()
        {
            var source = Source(); var original = source.GetPart<StackerPart>();
            var foreign = new Entity();
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                source.RemovePart(original);
                foreign.AddPart(original);
                original.StackCount = 5;
                source.AddPart(new StackerPart { StackCount = 7 });
                throw new InvalidOperationException("after independently replacing the source counter");
            };
            RefusedAndKept(source, 7);
            Assert.AreSame(foreign, original.ParentEntity);
            Assert.AreEqual(5, original.StackCount);
        }

        [Test]
        public void RemovingAnOriginalClayUnitKeepsItsBoundedProvenance()
        {
            var clay = Carry("FireClay");
            clay.GetPart<StackerPart>().StackCount = 3;
            string key = Guid.NewGuid().ToString("N");
            clay.AddPart(new ConnectedClayOriginPart { WorldKey = key, OwnerID = clay.ID, Units = 3 });
            var unit = clay.GetPart<StackerPart>().RemoveOne();
            Assert.NotNull(unit);
            Assert.AreEqual(2, clay.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, unit.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, ConnectedClayProvenance.Mask(clay, key));
            Assert.AreEqual(1, ConnectedClayProvenance.Mask(unit, key));
            Assert.AreEqual(unit.ID, unit.GetPart<ConnectedClayOriginPart>().OwnerID);
        }

        [TestCase(2, true)] [TestCase(-1, true)] [TestCase(-2, false)]
        public void RefusalRefreshesCarryPenaltyForTheQuantityThatActuallyRemains(int delta, bool throws)
        {
            var source = Source();
            int unrelatedPenalty = Actor.GetStat("Speed").Penalty;
            var handling = source.GetPart<HandlingPart>();
            if (handling == null) source.AddPart(handling = new HandlingPart());
            handling.CarryMovePenalty = 4;
            Pack.RefreshHandlingCarryPenalty();
            Assert.AreEqual(unrelatedPenalty + 12, Actor.GetStat("Speed").Penalty);
            ThrowCloneFaultPart.Callback = clone =>
            {
                if (clone == source) return;
                ThrowCloneFaultPart.Callback = null;
                source.GetPart<StackerPart>().StackCount += delta;
                if (throws) throw new InvalidOperationException("after independent quantity change");
            };
            RefusedAndKept(source, 3 + delta);
            Assert.AreEqual(unrelatedPenalty + (3 + delta) * 4, Actor.GetStat("Speed").Penalty);
        }
    }
}
