using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        static SpriteRenderer FallingBody(MeleeFixture f) => System.Array.Find(
            f.Actors.GetComponentsInChildren<SpriteRenderer>(), p => p.name == "Fatal impact" && p.enabled);

        [TestCase("LongSword", DeathStyle.Slash)]
        [TestCase("Dagger", DeathStyle.Stab)]
        [TestCase("Spear", DeathStyle.Impale)]
        [TestCase("Hatchet", DeathStyle.Chop)]
        [TestCase("Mace", DeathStyle.Blow)]
        [TestCase("Warhammer", DeathStyle.Crush)]
        public void FatalBlowUsesTheStrikingWeaponAfterExtraction(string blueprint, object result)
        {
            using var f = new MeleeFixture();
            var foe = f.SpawnResident();
            var weapon = f.EquipWeapon(blueprint);
            var visual = ToolFieldGuide.ResolveMeleeWeapon(weapon);
            var damage = new Damage(50);
            damage.AddAttribute("Melee");
            Assert.AreEqual(result, DeathArt.Choose(foe, damage, weapon, ToolFieldGuide.MeleeMotion.UnarmedStrike));
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            CombatSystem.ApplyDamageAndGetAmount(foe, damage, f.Player, f.Zone, strikingWeapon: weapon);
            Assert.Null(f.Zone.GetEntityCell(foe));
            f.Frame();
            f.Tick(.03f);
            Assert.Null(FallingBody(f));
            bool seen = false;
            for (int i = 0; i < 140; i++)
            {
                f.Tick(1f / 60f);
                if (!FallingBody(f)) continue;
                Assert.Greater(i / 60f + .03f, SecondsAt(visual, visual.Contact) - .01f);
                seen = true;
            }
            Assert.True(seen);
            Assert.Null(FallingBody(f));
        }

        [TestCase("Lightning", DeathStyle.Shock)]
        [TestCase("Electric", DeathStyle.Shock)]
        [TestCase("Fire", DeathStyle.Burn)]
        [TestCase("Heat", DeathStyle.Burn)]
        [TestCase("Cold", DeathStyle.Freeze)]
        [TestCase("Ice", DeathStyle.Freeze)]
        [TestCase("Acid", DeathStyle.Dissolve)]
        public void ElementalDeathDoesNotRequireAWeapon(string attribute, object result)
        {
            using var f = new MeleeFixture();
            var target = f.SpawnResident();
            var hit = new Damage(50);
            hit.AddAttribute(attribute);
            Assert.AreEqual(result, DeathArt.Choose(target, hit, null, null));
            CombatSystem.ApplyDamage(target, hit, null, f.Zone);
            Assert.Null(f.Zone.GetEntityCell(target));
            f.Frame();
            f.Tick(.01f);
            Assert.NotNull(FallingBody(f));
            f.Tick(hit.IsHeatDamage() || hit.IsAcidDamage() ? 2.6f : 1.8f);
            Assert.Null(FallingBody(f));
        }

        [TestCase("fog")]
        [TestCase("replacement")]
        [TestCase("pause")]
        public void ElementalDeathEndsWhenTheCellIsLost(string reason)
        {
            using var f = new MeleeFixture();
            var foe = f.SpawnResident();
            CombatSystem.ApplyDamage(foe, 70, "Heat", null, f.Zone);
            f.Tick(.06f);
            Assert.NotNull(FallingBody(f));
            if (reason == "fog") f.Zone.GetCell(9, 9).IsVisible = false;
            if (reason == "replacement") f.SpawnFoe(9, 9);
            if (reason == "pause") f.Renderer.Paused = true;
            f.Tick(.02f);
            Assert.Null(FallingBody(f));
        }

        [Test]
        public void FrozenDeathChecksTheEffectBeforeDeathClearsIt()
        {
            using var f = new MeleeFixture();
            var foe = f.SpawnResident();
            if (foe.GetPart<StatusEffectsPart>() == null) foe.AddPart(new StatusEffectsPart());
            Assert.True(foe.ApplyEffect(new FrozenEffect()));
            Assert.AreEqual(DeathStyle.Freeze, DeathArt.Choose(foe, new Damage(30), f.EquipWeapon("Mace"), null));
            CombatSystem.ApplyDamage(foe, 40, null, f.Zone);
            f.Tick(.02f);
            Assert.NotNull(FallingBody(f));
        }

        [Test]
        public void FallenBodyFollowsTheCorpseUnderLootAndAcrossPickupAndDrop()
        {
            using var f = new MeleeFixture();
            var foe = f.SpawnResident();
            var spawner = foe.GetPart<CorpsePart>();
            if (spawner == null) foe.AddPart(spawner = new CorpsePart());
            spawner.CorpseBlueprint = "CreatureCorpse";
            spawner.CorpseChance = 100;
            var previous = CorpsePart.Factory;
            try
            {
                CorpsePart.Factory = f.Factory;
                CombatSystem.ApplyDamage(foe, 70, "Heat", null, f.Zone);
            }
            finally { CorpsePart.Factory = previous; }

            var corpse = spawner.CreatedCorpse;
            Assert.NotNull(corpse);
            Assert.True(AnimatedEntityRenderer.HasGroundPose(corpse));
            f.Tick(.01f);
            Assert.Zero(GroundCount(f, "Fallen body"));
            Assert.Zero(GroundCount(f, "Blood pool"));
            Assert.True(f.Zone.AddEntity(f.Factory.CreateEntity("GoldCoin"), 9, 9));
            f.Tick(2.6f);
            Assert.AreEqual(1, GroundCount(f, "Fallen body"));
            Assert.AreEqual(1, GroundCount(f, "Blood pool"));
            Assert.True(f.Zone.RemoveEntity(corpse));
            f.Tick(.01f);
            Assert.Zero(GroundCount(f, "Fallen body"));
            Assert.AreEqual(1, GroundCount(f, "Blood pool"));
            Assert.True(f.Zone.AddEntity(corpse, 10, 9));
            f.Tick(.01f);
            Assert.AreEqual(1, GroundCount(f, "Fallen body"));
            f.Zone.GetCell(10, 9).IsVisible = false;
            f.Tick(.01f);
            Assert.Zero(GroundCount(f, "Fallen body"));
        }

        [TestCase(16, 24, 1)]
        [TestCase(16, 24, 2)]
        [TestCase(22, 13, 2)]
        [TestCase(32, 48, 1)]
        public void DeathPosesReadUnrelatedArtworkWithoutChangingTheAtlas(int w, int h, int density)
        {
            var atlas = new Texture2D(w * density, h * density, TextureFormat.RGBA32, false);
            var plane = new GameObject("Fixture", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var original = new Color32[atlas.width * atlas.height];
            for (int y = 1; y < atlas.height - 1; ++y)
            for (int x = 1; x < atlas.width - 1; ++x)
                original[y * atlas.width + x] = new Color32((byte)(x * 6), (byte)(y * 4), 135, 255);
            atlas.SetPixels32(original); atlas.Apply();
            var sprite = Sprite.Create(atlas, new Rect(0, 0, atlas.width, atlas.height), new Vector2(.42f, .05f), 16 * density);
            try
            {
                using var art = new DeathArt(plane);
                var signatures = new HashSet<string>();
                foreach (DeathStyle style in System.Enum.GetValues(typeof(DeathStyle)))
                {
                    if (style == DeathStyle.None) continue;
                    Assert.True(art.Prepare(sprite, true, style, -1, 0));
                    art.Paint(.138f);
                    var frame = plane.sprite.texture.GetPixels32();
                    Assert.True(System.Array.Exists(frame, p => p.a > 0));
                    var key = art.RestingPixels();
                    Assert.IsNotEmpty(key);
                    signatures.Add(key);
                }
                Assert.GreaterOrEqual(signatures.Count, 4);
                CollectionAssert.AreEqual(original, atlas.GetPixels32());
                Assert.Null(DeathArt.RestingFrame("invalid"));
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(atlas);
                Object.DestroyImmediate(plane.gameObject);
            }
        }
    }
}
