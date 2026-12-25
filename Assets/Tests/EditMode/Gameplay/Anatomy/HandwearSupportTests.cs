using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class HandwearSupportTests
    {
        static Entity Wear(EquipmentLifecycleFixture f)
        {
            var item = f.Item("LeatherGloves");
            Assert.True(f.Inventory.AddObject(item));
            Assert.True(InventorySystem.Equip(f.Actor, item));
            Assert.AreSame(item, f.Body.GetPartByType("Handwear")._Equipped);
            return item;
        }

        static int GloveHits(Body body)
        {
            var rng = new Random(17);
            int hits = 0;
            for (int i = 0; i < 500; i++)
                if (CombatSystem.SelectHitLocation(body, rng)?.Type == "Handwear") hits++;
            return hits;
        }

        [TestCase("Arm", false)]
        [TestCase("Arm", true)]
        [TestCase("Hand", false)]
        [TestCase("Hand", true)]
        public void TheLastHandRetiresOneHitLocationAndOnePairOfGloves(string type, bool reverse)
        {
            using var f = new EquipmentLifecycleFixture();
            int before = CombatSystem.GetAV(f.Actor);
            var gloves = Wear(f);
            int withGloves = CombatSystem.GetAV(f.Actor);
            Assert.Greater(withGloves, before);
            var parts = f.Body.GetPartsByType(type);
            if (reverse) parts.Reverse();
            var slot = f.Body.GetPartByType("Handwear");
            Assert.True(f.Body.Dismember(parts[0], f.Zone));
            Assert.AreEqual(1, f.Body.GetPartsByType("Hand").Count);
            Assert.AreSame(gloves, f.Body.GetPartByType("Handwear")?._Equipped);
            Assert.Greater(GloveHits(f.Body), 0);
            Assert.AreEqual(withGloves, CombatSystem.GetAV(f.Actor));
            Assert.True(f.Body.Dismember(parts[1], f.Zone));
            Assert.IsEmpty(f.Body.GetPartsByType("Hand"));
            int hits = GloveHits(f.Body);
            Assert.Zero(hits, $"Hits on missing hands out of 500: {hits}. Armor here: {CombatSystem.GetPartAV(f.Actor, slot)}");
            Assert.IsNull(f.Body.GetPartByType("Handwear"));
            Assert.False(slot.IsRegenerable());
            Assert.AreEqual(1, f.Body.DismemberedParts.Count(p => p.Part == slot));
            Assert.AreEqual(before, CombatSystem.GetAV(f.Actor));
            f.Detached(gloves);
            Assert.AreEqual(1, f.Inventory.Objects.Count(o => o == gloves));
            Assert.AreSame(f.Actor, gloves.GetPart<PhysicsPart>().InInventory);
            Assert.False(InventorySystem.Equip(f.Actor, gloves));
            Assert.False(f.Body.RegenerateLimb("Handwear"));
            f.Body.CheckPartRecovery();
            Assert.IsNull(f.Body.GetPartByType("Handwear"));

            var copy = f.RoundTrip().Player;
            var body = copy.GetPart<Body>();
            var saved = copy.GetPart<InventoryPart>().Objects.Single(o => o.ID == gloves.ID);
            body.CheckPartRecovery();
            Assert.IsNull(body.GetPartByType("Handwear"));
            Assert.False(InventorySystem.Equip(copy, saved));
            Assert.True(body.RegenerateLimb(type));
            Assert.AreEqual(1, body.GetPartsByType("Handwear").Count);
            Assert.AreEqual(slot.ID, body.GetPartByType("Handwear").ID);
            Assert.IsNull(body.GetPartByType("Handwear")._Equipped);
            Assert.True(InventorySystem.Equip(copy, saved));
            Assert.True(body.RegenerateLimb(type));
            Assert.AreEqual(1, body.GetPartsByType("Handwear").Count);
            Assert.AreSame(saved, body.GetPartByType("Handwear")._Equipped);
        }

        [Test]
        public void AThirdHandStillSupportsTheGloves()
        {
            using var f = new EquipmentLifecycleFixture();
            var gloves = Wear(f);
            var extra = f.Body.AddPartByManager("visitor", f.Body.GetBody(), "Hand");
            Assert.True(f.Body.Dismember(f.LeftArm, f.Zone));
            Assert.True(f.Body.Dismember(f.RightArm, f.Zone));
            Assert.AreSame(extra, f.Body.GetPartByType("Hand"));
            Assert.AreSame(gloves, f.Body.GetPartByType("Handwear")._Equipped);
            Assert.Greater(GloveHits(f.Body), 0);
        }

        [Test]
        public void VetoPreservesGearAndCleanupOnlyRunsOnce()
        {
            using var f = new EquipmentLifecycleFixture();
            var gloves = Wear(f);
            Assert.True(f.Body.Dismember(f.LeftArm, f.Zone));
            var observer = new EquipmentLifecycleObserver { VetoEvent = "BeforeDismember" };
            f.Actor.AddPart(observer);
            Assert.False(f.Body.Dismember(f.RightArm, f.Zone));
            Assert.AreSame(gloves, f.Body.GetPartByType("Handwear")._Equipped);
            Assert.Zero(observer.AfterCount);
            observer.VetoEvent = "BeforeUnequip";
            f.Inventory.MaxWeight = 0;
            Assert.True(f.Body.Dismember(f.RightArm, f.Zone));
            f.Body.CheckUnsupportedPartLoss();
            Assert.AreEqual(1, observer.AfterCount);
            Assert.AreEqual(1, f.Inventory.Objects.Count(o => o == gloves));
            f.Detached(gloves);
        }
    }
}
