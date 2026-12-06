using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory.Planning;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class EquipmentMeleeReadoutTests
    {
        static string Card(Entity actor, BodyPart hand)
            => InventoryScreenData.BuildEquipmentList(actor, actor.GetPart<InventoryPart>())
                .Single(slot => slot.BodyPartID == hand.ID).MeleeRole;

        static Entity Carry(EquipmentLifecycleFixture f, string name)
        {
            var item = f.Item(name);
            Assert.IsTrue(f.Inventory.AddObject(item));
            return item;
        }

        [TestCase(-20, 0)]
        [TestCase(0, 15)]
        [TestCase(20, 35)]
        [TestCase(200, 100)]
        public void DaggerAndSwordDiscloseTheSwingRollBeforeAndAfterPlacement(int training, int effective)
        {
            using var f = new EquipmentLifecycleFixture();
            f.Body.RegenerateDefaultEquipment();
            f.Actor.Statistics["MultiWeaponSkillBonus"] = new Stat
                { Name = "MultiWeaponSkillBonus", Owner = f.Actor, BaseValue = training, Min = -100, Max = 300 };
            var left = f.LeftHand;
            var dagger = Carry(f, "Dagger");
            Assert.IsTrue(InventorySystem.Equip(f.Actor, dagger, left));
            var sword = Carry(f, "LongSword");
            var plan = new EquipPlanner().Build(f.Actor, sword);
            var right = plan.ClaimedParts.Single();
            Assert.AreNotSame(left, right);
            Assert.AreEqual($"Extra swing ({effective}% now) after {dagger.GetDisplayName()}", EquipmentMeleeReadout.Placement(plan));
            Assert.AreEqual("First swing", EquipmentMeleeReadout.Placement(new EquipPlanner().Build(f.Actor, sword, left)));
            Assert.AreSame(dagger, left._Equipped);
            Assert.IsNull(right._Equipped);
            Assert.Contains(sword, f.Inventory.Objects);

            Assert.IsTrue(InventorySystem.Equip(f.Actor, sword));
            Assert.AreEqual("First swing", Card(f.Actor, left));
            Assert.AreEqual($"Extra swing ({effective}%)", Card(f.Actor, right));
            Assert.AreEqual("First swing with fist", EquipmentMeleeReadout.Removal(f.Actor, dagger));
            Assert.IsTrue(InventorySystem.UnequipItem(f.Actor, dagger));
            Assert.AreEqual("First swing with fist", Card(f.Actor, left));
            Assert.AreEqual($"Extra swing ({effective}%)", Card(f.Actor, right));
        }

        [Test]
        public void ReversedTwoHandGripSwingsOnceAndReleasesBothHandsOnReplacement()
        {
            using var f = new EquipmentLifecycleFixture();
            f.Body.RegenerateDefaultEquipment();
            var left = f.LeftHand;
            Assert.IsTrue(InventorySystem.Equip(f.Actor, Carry(f, "Dagger"), left));
            var hammer = Carry(f, "Warhammer");
            var plan = new EquipPlanner().Build(f.Actor, hammer);
            var right = plan.ClaimedParts[0];
            Assert.AreSame(left, plan.ClaimedParts[1]);
            Assert.AreNotSame(left, right);
            Assert.AreEqual("First swing", EquipmentMeleeReadout.Placement(plan));
            Assert.IsTrue(InventorySystem.Equip(f.Actor, hammer));
            Assert.AreEqual("First swing", Card(f.Actor, right));
            Assert.AreEqual("Supporting grip", Card(f.Actor, left));

            var sword = Carry(f, "LongSword");
            var replacement = new EquipPlanner().Build(f.Actor, sword, right);
            Assert.AreEqual("Extra swing (15% now) after fist", EquipmentMeleeReadout.Placement(replacement));
            Assert.IsTrue(InventorySystem.Equip(f.Actor, sword, right));
            Assert.AreEqual("First swing with fist", Card(f.Actor, left));
            Assert.AreEqual("Extra swing (15%)", Card(f.Actor, right));
        }

        [Test]
        public void ShieldUsesActualNaturalWeaponAndRemainingHandCanLead()
        {
            using var f = new EquipmentLifecycleFixture();
            var left = f.LeftHand;
            var right = f.Body.GetPartsByType("Hand").Single(hand => hand != left);
            left._DefaultBehavior = NaturalWeaponFactory.Create("DefaultClaw");
            left.FirstSlotForDefaultBehavior = true;
            var shield = Carry(f, "Buckler");
            var plan = new EquipPlanner().Build(f.Actor, shield, left);
            Assert.AreEqual("First swing with claw", EquipmentMeleeReadout.Placement(plan));
            Assert.IsTrue(InventorySystem.Equip(f.Actor, shield, left));
            Assert.AreEqual("First swing with claw", Card(f.Actor, left));

            // A non-weapon is never named as an attacking item. A default can
            // be shared with another slot; only its actual first slot can attack.
            left.FirstSlotForDefaultBehavior = false;
            Assert.AreEqual("No swing from this hand", Card(f.Actor, left));
            var sword = Carry(f, "LongSword");
            Assert.AreEqual("First swing", EquipmentMeleeReadout.Placement(new EquipPlanner().Build(f.Actor, sword, right)));
            Assert.IsTrue(InventorySystem.Equip(f.Actor, sword, right));
            Assert.IsTrue(f.Body.Dismember(f.LeftArm, f.Zone));
            Assert.AreEqual("First swing", Card(f.Actor, right));
            Assert.IsFalse(InventoryScreenData.BuildEquipmentList(f.Actor, f.Inventory).Any(slot => slot.BodyPartID == left.ID));
        }
    }
}
