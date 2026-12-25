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

    public sealed class HandwearLoadTests
    {
        static Entity LightGloves(EquipmentLifecycleFixture f)
        {
            var item = f.Item("LeatherGloves");
            var glow = new EnhancementGlowQuartz();
            glow.ApplyTier(2);
            item.AddPart(glow);
            Assert.True(f.Inventory.AddObject(item));
            Assert.True(InventorySystem.Equip(f.Actor, item));
            Assert.True(glow.AppliedBonus);
            Assert.AreEqual(2, item.GetPart<LightSourcePart>().Radius);
            return item;
        }

        static void Stored(Entity owner, string id)
        {
            var body = owner.GetPart<Body>();
            Assert.IsEmpty(body.GetPartsByType("Handwear"));
            Assert.AreEqual(1, body.DismemberedParts.Count(p => p.Part.Type == "Handwear" && !p.Part.IsRegenerable()));
            var inventory = owner.GetPart<InventoryPart>();
            var item = inventory.Objects.Single(o => o.ID == id);
            Assert.False(inventory.EquippedItems.Values.Any(o => o.ID == id));
            Assert.AreSame(owner, item.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(item.GetPart<PhysicsPart>().Equipped);
            Assert.False(item.GetPart<EnhancementGlowQuartz>().AppliedBonus);
            Assert.Zero(item.GetPart<LightSourcePart>().Radius);
            Assert.False(InventorySystem.Equip(owner, item));
        }

        [Test]
        public void EnhancedGlovesStopShiningOnlyAfterTheLastHandGoes()
        {
            using var f = new EquipmentLifecycleFixture();
            var item = LightGloves(f);
            Assert.True(f.Body.Dismember(f.RightArm));
            Assert.True(item.GetPart<EnhancementGlowQuartz>().AppliedBonus);
            Assert.True(f.Body.Dismember(f.LeftArm));
            Stored(f.Actor, item.ID);
            Stored(f.RoundTrip().Player, item.ID);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void OlderPairsStayPutUntilTheLastHandIsLost(int armsLost)
        {
            using var f = new EquipmentLifecycleFixture();
            var item = LightGloves(f);
            f.Body.GetPartByType("Handwear").RequiresType = null;
            if (armsLost == 1) Assert.True(f.Body.Dismember(f.LeftArm));
            var owner = f.RoundTrip().Player;
            var body = owner.GetPart<Body>();
            var worn = body.GetPartByType("Handwear")._Equipped;
            Assert.AreEqual(item.ID, worn.ID);
            Assert.True(worn.GetPart<EnhancementGlowQuartz>().AppliedBonus);
            Assert.AreEqual(2, worn.GetPart<LightSourcePart>().Radius);
            foreach (var arm in body.GetPartsByType("Arm")) Assert.True(body.Dismember(arm));
            Stored(owner, item.ID);
        }

        [TestCase("Arm", true)]
        [TestCase("Hand", true)]
        [TestCase("Arm", false)]
        public void RetireJustTheOldGloveSlotAndRestoreItEmpty(string type, bool wearing)
        {
            using var f = new EquipmentLifecycleFixture();
            int before = CombatSystem.GetAV(f.Actor);
            var item = wearing ? LightGloves(f) : null;
            var slot = f.Body.GetPartByType("Handwear");
            slot.RequiresType = null;
            foreach (var part in f.Body.GetPartsByType(type)) Assert.True(f.Body.Dismember(part));
            Assert.AreSame(slot, f.Body.GetPartByType("Handwear"));
            Assert.AreSame(item, slot._Equipped);
            var unrelated = f.Body.GetPartByType("Back");
            unrelated.RequiresType = "Wings";
            int serial = MessageLog.NextSerialValue;
            var loaded = f.RoundTrip();
            Assert.AreEqual(serial, MessageLog.NextSerialValue);
            foreach (var owner in new[] { loaded.Player, HotbarSaveFixture.RoundTrip(loaded).Player })
            {
                var body = owner.GetPart<Body>();
                Assert.AreEqual(unrelated.ID, body.GetPartByType("Back").ID);
                Assert.IsNull(body.GetPartByType("Handwear"));
                Assert.AreEqual(before, CombatSystem.GetAV(owner));
                if (wearing) Stored(owner, item.ID);
                Assert.True(body.RegenerateLimb(type));
                var recovered = body.GetPartsByType("Handwear").Single();
                Assert.AreEqual(slot.ID, recovered.ID);
                Assert.IsNull(recovered._Equipped);
                if (!wearing) continue;
                var gloves = owner.GetPart<InventoryPart>().Objects.Single(o => o.ID == item.ID);
                Assert.True(InventorySystem.Equip(owner, gloves));
                Assert.AreEqual(2, gloves.GetPart<LightSourcePart>().Radius);
            }
        }

        [TestCase("manager")]
        [TestCase("name")]
        [TestCase("weight")]
        [TestCase("dependency")]
        [TestCase("foreign")]
        [TestCase("other-body")]
        public void LeaveCustomSlotsAlone(string change)
        {
            using var f = new EquipmentLifecycleFixture();
            var slot = f.Body.GetPartByType("Handwear");
            slot.RequiresType = null;
            if (change == "manager") slot.Manager = "mantle";
            if (change == "name") slot.Name = "tentacle sheath";
            if (change == "weight") slot.TargetWeight = 1;
            if (change == "dependency") slot.RequiresType = "Feet";
            if (change == "foreign") slot.Native = false;
            if (change == "other-body")
                foreach (var arm in f.Body.GetPartsByType("Arm")) f.Body.GetBody().RemovePart(arm);
            var saved = f.RoundTrip().Player.GetPart<Body>().GetPartByType("Handwear");
            Assert.NotNull(saved);
            Assert.AreEqual(slot.ID, saved.ID);
            if (change == "dependency") Assert.AreEqual("Feet", saved.RequiresType);
            else Assert.IsTrue(string.IsNullOrEmpty(saved.RequiresType));
        }
    }
}
