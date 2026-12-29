using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Tests.TestSupport;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// T2.2 — LightSourcePart propagation through equipment.
    ///
    /// User-visible invariant: when a wielder equips an item that has a
    /// `LightSourcePart` (FlamingSword, IceSword, ThunderHammer, future
    /// torches/lanterns), the wielder's cell becomes a light source with
    /// the item's radius/color/intensity. Holding the item in inventory
    /// (not equipped) does NOT produce light.
    ///
    /// Tests pin:
    ///   1. Positive: equipped FlamingSword adds light at the wielder's cell.
    ///   2. Counter-check: same FlamingSword in inventory but NOT equipped
    ///      → no light.
    ///   3. Tint pass-through: red light color reaches the cell tint.
    ///   4. Counter-check: equipped item without `LightSourcePart` → no light.
    ///   5. Adversarial: wielder without InventoryPart → no crash.
    ///   6. Adversarial: equipped item is null in EquippedItems dict → no crash.
    /// </summary>
    public class LightMapEquipmentLightingTests
    {
        private static ScenarioTestHarness _harness;

        [OneTimeSetUp]
        public void OneTimeSetup() => _harness = new ScenarioTestHarness();

        [OneTimeTearDown]
        public void OneTimeTearDown() { _harness?.Dispose(); _harness = null; }

        [SetUp]
        public void Setup() => MessageLog.Clear();

        // ====================================================================
        // 1. Positive: equipped FlamingSword adds light at wielder cell
        // ====================================================================

        [Test]
        public void EquippedFlamingSword_AddsLightAtWielderCell()
        {
            var zone = new Zone();
            var wielder = MakeWielder();
            zone.AddEntity(wielder, 10, 10);

            var sword = _harness.Factory.CreateEntity("FlamingSword");
            Assert.IsNotNull(sword, "FlamingSword blueprint must exist");
            Assert.IsNotNull(sword.GetPart<LightSourcePart>(),
                "FlamingSword blueprint must declare LightSource part (T2.2 wiring)");

            var inv = wielder.GetPart<InventoryPart>();
            inv.AddObject(sword);
            inv.Equip(sword, "Hand");

            var lightMap = new LightMap();
            lightMap.Compute(zone);

            float brightness = lightMap.GetBrightness(10, 10);
            Assert.Greater(brightness, lightMap.AmbientLevel,
                "Wielder's cell brightness must exceed ambient when an equipped " +
                $"item has LightSourcePart. Got {brightness} vs ambient {lightMap.AmbientLevel}.");
        }

        // ====================================================================
        // 2. Counter-check: same sword carried but NOT equipped → no light
        // ====================================================================

        [Test]
        public void UnequippedFlamingSword_DoesNotAddLight()
        {
            var zone = new Zone();
            var wielder = MakeWielder();
            zone.AddEntity(wielder, 10, 10);

            var sword = _harness.Factory.CreateEntity("FlamingSword");
            // Add to inventory but DO NOT equip.
            wielder.GetPart<InventoryPart>().AddObject(sword);

            var lightMap = new LightMap();
            lightMap.Compute(zone);

            float brightness = lightMap.GetBrightness(10, 10);
            Assert.AreEqual(lightMap.AmbientLevel, brightness, 0.0001f,
                "Wielder's cell brightness must equal ambient when the FlamingSword " +
                "is carried but not equipped (only equipped items project light). " +
                $"Got {brightness}.");
        }

        // ====================================================================
        // 3. Light color tints the cell
        // ====================================================================

        [Test]
        public void EquippedFlamingSword_TintAtWielderCellHasRedComponent()
        {
            // FlamingSword's LightColor is "&R" — red. We pin that the LightMap
            // tints the wielder's cell toward red, not just brightens it
            // (catches "we got brightness but the wrong color" bugs where a
            // future refactor mis-routes the LightSourcePart.LightColor field).
            var zone = new Zone();
            var wielder = MakeWielder();
            zone.AddEntity(wielder, 10, 10);

            var sword = _harness.Factory.CreateEntity("FlamingSword");
            wielder.GetPart<InventoryPart>().AddObject(sword);
            wielder.GetPart<InventoryPart>().Equip(sword, "Hand");

            var lightMap = new LightMap();
            lightMap.Compute(zone);

            Color tint = lightMap.GetTint(10, 10);
            Color baseTint = zone.AmbientTint;
            // LightMap.AddLight calls Color.Lerp(existingTint, lightColor, blend).
            // If baseline tint is white (1,1,1) and lightColor is red (1,0,0),
            // the lerp drives green and blue DOWN while red stays at 1.0 —
            // so we can't assert "red goes up", we have to assert "red
            // dominates green and blue after the tint blend".
            Assert.Greater(tint.r, tint.g,
                $"Red component must dominate green under a red-light tint. " +
                $"Got tint=(r={tint.r}, g={tint.g}, b={tint.b}).");
            Assert.Greater(tint.r, tint.b,
                $"Red component must dominate blue under a red-light tint. " +
                $"Got tint=(r={tint.r}, g={tint.g}, b={tint.b}).");
            // Counter-pin: green and blue should have actually dropped below
            // the baseline's white-flat values (not just stayed equal — that
            // would mean the lerp didn't fire).
            Assert.Less(tint.g, baseTint.g,
                $"Green should drop below baseline ({baseTint.g}) under red tint. Got {tint.g}.");
            Assert.Less(tint.b, baseTint.b,
                $"Blue should drop below baseline ({baseTint.b}) under red tint. Got {tint.b}.");
        }

        // ====================================================================
        // 4. Equipped item without LightSourcePart → no light contribution
        // ====================================================================

        [Test]
        public void EquippedNonLightItem_DoesNotAddLight()
        {
            // Counter-check: a regular non-glowing weapon, equipped, must NOT
            // produce light. Proves the light comes from the LightSourcePart
            // gate, not a bug where ANY equipped item lights up.
            var zone = new Zone();
            var wielder = MakeWielder();
            zone.AddEntity(wielder, 10, 10);

            // LongSword has no LightSource — used as the negative control.
            var plainSword = _harness.Factory.CreateEntity("LongSword");
            Assert.IsNotNull(plainSword, "LongSword blueprint must exist");
            Assert.IsNull(plainSword.GetPart<LightSourcePart>(),
                "Precondition: LongSword must NOT have LightSourcePart " +
                "(if it does, this test's negative-control assumption breaks).");

            wielder.GetPart<InventoryPart>().AddObject(plainSword);
            wielder.GetPart<InventoryPart>().Equip(plainSword, "Hand");

            var lightMap = new LightMap();
            lightMap.Compute(zone);

            float brightness = lightMap.GetBrightness(10, 10);
            Assert.AreEqual(lightMap.AmbientLevel, brightness, 0.0001f,
                "Equipped LongSword (no LightSourcePart) must not produce light. " +
                $"Got {brightness}.");
        }

        // ====================================================================
        // 5. Wielder without InventoryPart does not crash
        // ====================================================================

        [Test]
        public void WielderWithoutInventoryPart_DoesNotCrash()
        {
            var zone = new Zone();
            var wielder = new Entity { ID = "no-inv", BlueprintName = "TestNoInv" };
            wielder.AddPart(new RenderPart { DisplayName = "no-inv" });
            // Intentionally NO InventoryPart.
            zone.AddEntity(wielder, 10, 10);

            var lightMap = new LightMap();
            Assert.DoesNotThrow(() => lightMap.Compute(zone),
                "LightMap.Compute must tolerate entities without InventoryPart");

            float brightness = lightMap.GetBrightness(10, 10);
            Assert.AreEqual(lightMap.AmbientLevel, brightness, 0.0001f,
                "No equipment to light up → cell stays at ambient.");
        }

        // ====================================================================
        // 6.5. Eager cache invalidation: stationary equip becomes visible on
        //     the very NEXT Compute call. Closes the T2.2 v1 🟡 finding
        //     where the LightMap cached on Zone.EntityVersion alone, leaving
        //     equipment changes invisible until the next entity move.
        //     Mechanism: InventoryPart's 4 mutation entry points each call
        //     EquipmentChangeBus.NotifyChanged(ParentEntity); LightMap.Compute
        //     reads EquipmentChangeBus.GlobalVersion as part of its cache key.
        // ====================================================================

        [Test]
        public void StationaryEquip_VisibleOnNextCompute_NoEntityMoveRequired()
        {
            EquipmentChangeBus.ResetForTests();
            var zone = new Zone();
            var wielder = MakeWielder();
            zone.AddEntity(wielder, 10, 10);

            var lightMap = new LightMap();
            // First compute with no equipped lights → cell at ambient.
            lightMap.Compute(zone);
            Assert.AreEqual(lightMap.AmbientLevel, lightMap.GetBrightness(10, 10), 0.0001f,
                "Precondition: no equipped lights → ambient.");

            // Equip the FlamingSword. EquipmentChangeBus.NotifyChanged is
            // called inside InventoryPart.Equip, which bumps GlobalVersion.
            // No entity move, no manual cache reset.
            var sword = _harness.Factory.CreateEntity("FlamingSword");
            wielder.GetPart<InventoryPart>().AddObject(sword);
            wielder.GetPart<InventoryPart>().Equip(sword, "Hand");

            // Compute again WITHOUT bumping EntityVersion (no move).
            // The new equipment-version cache key invalidates → recompute →
            // equipped FlamingSword's light is visible immediately.
            lightMap.Compute(zone);
            Assert.Greater(lightMap.GetBrightness(10, 10), lightMap.AmbientLevel,
                "Equipped FlamingSword's light must be visible on the very " +
                "next Compute call after Equip — no entity-move required. " +
                "If still ambient: the EquipmentChangeBus integration in " +
                "LightMap.Compute is broken (cache key isn't reading the " +
                "global version, OR InventoryPart.Equip isn't notifying).");
        }

        // ====================================================================
        // 6.6. Counter-check: Unequip also invalidates the cache.
        //     Pins that the bus fires on BOTH paths — equip AND unequip
        //     — not just one direction.
        // ====================================================================

        [Test]
        public void Unequip_BumpsEquipmentVersion_RemovesLightOnNextCompute()
        {
            EquipmentChangeBus.ResetForTests();
            var zone = new Zone();
            var wielder = MakeWielder();
            var sword = _harness.Factory.CreateEntity("FlamingSword");
            wielder.GetPart<InventoryPart>().AddObject(sword);
            wielder.GetPart<InventoryPart>().Equip(sword, "Hand");
            zone.AddEntity(wielder, 10, 10);

            var lightMap = new LightMap();
            lightMap.Compute(zone);
            Assert.Greater(lightMap.GetBrightness(10, 10), lightMap.AmbientLevel,
                "Precondition: equipped FlamingSword should be lighting up.");

            // Unequip — this fires EquipmentChangeBus.NotifyChanged via
            // InventoryPart.Unequip, bumping GlobalVersion.
            wielder.GetPart<InventoryPart>().Unequip("Hand");

            // Without an entity move. The next Compute must recompute
            // (because GlobalVersion changed) and the cell drops to ambient
            // (because nothing's equipped anymore).
            lightMap.Compute(zone);
            Assert.AreEqual(lightMap.AmbientLevel, lightMap.GetBrightness(10, 10), 0.0001f,
                "After Unequip the wielder's cell must drop to ambient on " +
                "the next Compute. If still lit: Unequip isn't notifying " +
                "the bus, OR LightMap isn't reading the version.");
        }

        // ====================================================================
        // 7. Null entries in EquippedItems dict → no crash
        // ====================================================================

        [Test]
        public void NullEquippedEntry_DoesNotCrash()
        {
            // Adversarial: a save-loaded entity that ended up with a null
            // EquippedItems entry (e.g. an item that got stripped between
            // saves but the dict entry persisted). The Pass 2 walk must
            // tolerate that without NRE'ing.
            var zone = new Zone();
            var wielder = MakeWielder();
            zone.AddEntity(wielder, 10, 10);

            // Inject a null entry directly.
            wielder.GetPart<InventoryPart>().EquippedItems["BogusSlot"] = null;

            var lightMap = new LightMap();
            Assert.DoesNotThrow(() => lightMap.Compute(zone),
                "LightMap.Compute must tolerate null entries in EquippedItems " +
                "(can occur after save-load if an equipped item was stripped).");
        }

        // ====================================================================
        // Helpers
        // ====================================================================

        [Test]
        public void RaysLightTheSmokeCellButRefreshTheShadowWhenItClears()
        {
            var zone = new Zone();
            var lamp = new Entity { ID="lamp", BlueprintName="TestLight" };
            lamp.AddPart(new LightSourcePart { Enabled=true, Radius=6, Intensity=.8f });
            Assert.True(zone.AddEntity(lamp, 10, 10));
            var map = new LightMap();
            map.Compute(zone);
            float clear = map.GetBrightness(14, 10);
            Assert.Greater(clear, map.AmbientLevel);

            zone.TileState.WriteCloud(11, 10, "smoke", 5);
            map.Compute(zone);
            Assert.Greater(map.GetBrightness(11, 10), map.AmbientLevel);
            Assert.AreEqual(map.AmbientLevel, map.GetBrightness(14, 10));

            zone.TileState.WriteCloud(11, 10, "steam", 5);
            map.Compute(zone);
            Assert.AreEqual(clear, map.GetBrightness(14, 10));
        }

        [Test]
        public void MovingLightsPreserveBlendOrderAcrossPartChangesAndReindexing()
        {
            var zone = new Zone();
            var first = new Entity { ID="first", BlueprintName="TestLight" };
            var second = new Entity { ID="second", BlueprintName="TestLight" };
            var red = new LightSourcePart { LightColor="&R", Intensity=.6f };
            var blue = new LightSourcePart { LightColor="&B", Intensity=.6f };
            Assert.True(zone.AddEntity(first, 10, 10));
            Assert.True(zone.AddEntity(second, 9, 10));
            var map = new LightMap();
            map.Compute(zone);
            float ambient = map.GetBrightness(10, 10);

            void CompareFresh()
            {
                var fresh = new LightMap();
                fresh.Compute(zone);
                map.Compute(zone);
                for (int x=4; x<=16; ++x)
                {
                    Assert.AreEqual(fresh.GetTint(x,10), map.GetTint(x,10));
                    Assert.AreEqual(fresh.GetBrightness(x,10), map.GetBrightness(x,10));
                }
            }

            second.AddPart(blue);
            CompareFresh();
            Assert.Greater(map.GetBrightness(10,10), ambient);
            first.AddPart(red);
            CompareFresh();
            Assert.True(zone.MoveEntity(second, 8, 10));
            CompareFresh();
            Assert.True(first.RemovePart(red));
            CompareFresh();
            first.AddPart(red);
            zone.RebuildEntityCellsFromCells();
            CompareFresh();
            Assert.True(zone.RemoveEntity(second));
            Assert.True(zone.RemoveEntity(first));
            CompareFresh();
            Assert.AreEqual(ambient, map.GetBrightness(10,10));
        }

        private static Entity MakeWielder()
        {
            var entity = new Entity { ID = "wielder", BlueprintName = "TestWielder" };
            entity.Statistics["Hitpoints"] = new Stat
            { Owner = entity, Name = "Hitpoints", BaseValue = 50, Min = 0, Max = 50 };
            entity.Statistics["Strength"] = new Stat
            { Owner = entity, Name = "Strength", BaseValue = 10 };
            entity.AddPart(new RenderPart { DisplayName = "wielder" });
            entity.AddPart(new InventoryPart());
            return entity;
        }
    }
}
