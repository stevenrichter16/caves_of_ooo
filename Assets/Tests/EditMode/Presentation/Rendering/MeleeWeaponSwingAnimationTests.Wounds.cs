using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using Stance = CavesOfOoo.Rendering.WoundedPose.Posture;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [Test]
        public void WoundedPlayerClutchesAndRecoversWithoutChangingStrideOrCombat()
        {
            using var f = new MeleeFixture();
            var hp = f.Player.GetStat("Hitpoints");
            hp.Max = 40;
            hp.BaseValue = 11;
            f.Tick(.001f);
            var original = f.Body.sprite;
            Assert.AreEqual(Stance.None, WoundedPose.Select(f.Player, 0, -1, false));
            hp.BaseValue = 10;
            f.Tick(0);
            var pose = WoundedPose.Select(f.Player, 0, -1, false);
            Assert.AreNotEqual(Stance.None, pose & (Stance.RightArm | Stance.LeftArm));
            Assert.AreNotSame(original, f.Body.sprite);
            Assert.AreEqual(original.pivot, f.Body.sprite.pivot);
            Assert.AreEqual(10, hp.Value);
            hp.BaseValue = 30;
            f.Tick(0);
            Assert.AreSame(original, f.Body.sprite);
            hp.BaseValue = 8;
            f.EquipWeapon("Mace");
            EntityVisualHooks.EmitAttack(f.Player, f.SpawnFoe(9, 9), f.Zone);
            f.Tick(.15f);
            Assert.True(f.Actors.IsMeleeSwingActive);
            Assert.AreNotEqual("Wounded pose", f.Body.sprite.texture.name);
        }

        [Test]
        public void WoundedTileResidentRecoversOnItsCurrentCell()
        {
            using var f = new MeleeFixture();
            var owner = f.SpawnResident();
            var floor = f.Zone.GetCell(9, 9);
            var world = ReadField<EnvironmentSpriteRenderer>(f.Renderer, "_envSpriteRenderer");
            var frame = world.DisclosedBody(owner, floor);
            Assert.NotNull(frame);
            owner.GetStat("Hitpoints").BaseValue = 4;
            f.Renderer.MarkCellDirty(9, 9, "wounded resident");
            f.Frame();
            var injured = world.DisclosedBody(owner, floor);
            Assert.NotNull(injured);
            Assert.AreNotSame(frame, injured);
            Assert.AreSame(floor, f.Zone.GetEntityCell(owner));
            owner.GetStat("Hitpoints").BaseValue = 20;
            f.Renderer.MarkCellDirty(9, 9, "healed resident");
            f.Frame();
            Assert.AreSame(frame, world.DisclosedBody(owner, floor));
        }

        [Test]
        public void WoundedWalkingUsesTheSoundHandAndNeverRestoresLostLimbs()
        {
            using var f = new MeleeFixture();
            var body = f.Player.GetPart<Body>();
            var arms = body.GetParts().FindAll(p => p.Type == "Arm");
            Assert.True(body.Dismember(arms[0], f.Zone));
            var a = WoundedPose.Select(f.Player, 0, .24f, false);
            var grip = a & (Stance.LeftArm | Stance.RightArm);
            Assert.AreNotEqual(Stance.None, a & Stance.Drag);
            Assert.AreEqual(LimbSilhouette.Region(arms[0]) == LimbRegion.LeftArm ?
                Stance.RightArm : Stance.LeftArm, grip);
            Assert.True(body.Dismember(arms[1], f.Zone));
            Assert.AreEqual(Stance.None, WoundedPose.Select(f.Player, 0, .7f, false) &
                (Stance.LeftArm | Stance.RightArm));
        }

        [Test]
        public void WoundedHobbleEndsOnRemovalAndYieldsToActiveAfflictions()
        {
            var e = new Entity();
            e.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", Max = 12, BaseValue = 12 };
            e.AddPart(new StatusEffectsPart());
            Assert.True(e.ApplyEffect(new HobbledEffect()));
            Assert.AreNotEqual(Stance.None, WoundedPose.Select(e, 0, .24f, false) & Stance.Drag);
            Assert.True(e.ApplyEffect(new PoisonedEffect()));
            Assert.AreEqual(Stance.None, WoundedPose.Select(e, 0, .24f, false));
            Assert.True(e.RemoveEffect<PoisonedEffect>());
            Assert.True(e.RemoveEffect<HobbledEffect>());
            Assert.AreEqual(Stance.None, WoundedPose.Select(e, 0, .24f, false));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void WoundedPosesRetainArtistPalettePivotAndWeightedFoot(int scale)
        {
            using var art = new WoundedPose();
            var texture = new Texture2D(16*scale, 24*scale, TextureFormat.RGBA32, false);
            var coat = new Color32(84, 112, 38, 255);
            for (int x = 0; x < texture.width; ++x)
            for (int y = 0; y < texture.height; ++y)
                texture.SetPixel(x, y, x/scale >= 4 && x/scale <= 11 && y/scale >= 2 && y/scale <= 21
                    ? (Color)coat : Color.clear);
            texture.Apply();
            var raw = Sprite.Create(texture, new Rect(0,0,texture.width,texture.height), new Vector2(.5f,0), 16*scale);
            try
            {
                var drag = art.Frame(raw, Stance.Drag | Stance.RightArm);
                Assert.AreSame(drag, art.Frame(raw, Stance.Drag | Stance.RightArm));
                var wince = art.Frame(raw, Stance.Buckle | Stance.RightArm);
                Assert.AreEqual(raw.pivot / scale, drag.sprite.pivot);
                Assert.AreEqual(new Vector2(16,24), drag.sprite.rect.size);
                Assert.AreEqual(coat, (Color32)drag.sprite.texture.GetPixel(10,2));
                Assert.AreEqual(coat, (Color32)drag.sprite.texture.GetPixel(2,2));
                Assert.AreEqual(0, wince.sprite.texture.GetPixel(2,2).a);
                Assert.AreEqual(0, wince.sprite.texture.GetPixel(9,20).a);
                Assert.AreEqual(coat, (Color32)texture.GetPixel(9*scale,20*scale));
                // A repainted atlas may keep the very same Sprite object.
                for (int i = 0; i < scale; i++)
                for (int j = 0; j < scale; j++)
                    texture.SetPixel(10 * scale + i, 2 * scale + j, Color.blue);
                texture.Apply();
                Assert.AreSame(drag, art.Frame(raw, Stance.Drag | Stance.RightArm));
                Assert.AreEqual((Color32)Color.blue, (Color32)drag.sprite.texture.GetPixel(10,2));
            }
            finally
            {
                Object.DestroyImmediate(raw);
                Object.DestroyImmediate(texture);
            }
        }
    }
}
