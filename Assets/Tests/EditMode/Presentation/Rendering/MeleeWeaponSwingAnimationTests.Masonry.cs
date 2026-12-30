using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [TestCase(null, 1, 0)]
        [TestCase(null, -1, 0)]
        [TestCase(null, 0, -1)]
        [TestCase(null, 0, 1)]
        [TestCase(null, 1, -1)]
        [TestCase(null, 1, 1)]
        [TestCase(null, -1, -1)]
        [TestCase(null, -1, 1)]
        [TestCase("Hatchet", -1, 0)]
        [TestCase("Dagger", 0, -1)]
        [TestCase("Greatsword", 0, 1)]
        [TestCase("Mace", 1, 1)]
        [TestCase("Battleaxe", 1, -1)]
        [TestCase("ThunderHammer", -1, 1)]
        [TestCase("CryoLance", -1, -1)]
        public void StoneHasNoCombatReceiptAndCannotHoldTheNextSwing(string item, int dx, int dy)
        {
            using var f = new MeleeFixture();
            var visual = ToolFieldGuide.ResolveMeleeWeapon(item == null ? null : f.EquipWeapon(item));
            var wall = f.Factory.CreateEntity("SandstoneWall");
            Assert.True(f.Zone.AddEntity(wall, 8 + dx, 9 + dy));
            var cell = f.Zone.GetEntityCell(wall);
            f.Frame();
            bool flip = f.Body.flipX;
            f.Actors.StrikeMasonry(f.Player, wall, f.Zone, cell, false);
            Assert.True(f.Actors.IsMeleeSwingActive);
            Assert.False(f.Actors.WaitingForMeleeMiss(cell.X, cell.Y));
            Assert.False(f.Actors.WaitingForMeleeContact(wall, cell));
            f.Tick(SecondsAt(visual, visual.Contact));
            AssertContact(f, visual);
            AssertArticulatedArms(ReadField<object>(f.Actors, "_work"));
            if (dy > 0 && item == null)
                Assert.GreaterOrEqual(ReadField<int>(ReadField<object>(f.Actors, "_work"), "actorY"), 43);
            var plane = f.Actors.transform.Find("Tool action").GetComponent<SpriteRenderer>();
            Assert.True(plane.enabled);
            if (dx != 0) Assert.AreEqual(dx < 0, f.Body.flipX);

            cell.IsVisible = false;
            f.Tick(.01f);
            Assert.False(plane.enabled);
            Assert.False(f.Actors.IsMeleeSwingActive);
            f.Actors.StrikeMasonry(f.Player, wall, f.Zone, cell, false);
            Assert.False(f.Actors.IsMeleeSwingActive);

            cell.IsVisible = true;
            f.Zone.RemoveEntity(wall);
            f.Actors.StrikeMasonry(f.Player, wall, f.Zone, cell, true);
            Assert.True(plane.enabled, "Contact must be present on the frame the stone vanishes.");
            f.Tick(.001f);
            Assert.True(plane.enabled);
            Assert.That(ReadField<float>(f.Actors, "_meleeTime"), Is.GreaterThanOrEqualTo(visual.Contact * visual.Duration));
            Assert.Null(f.Zone.GetEntityCell(wall));
            f.Tick(visual.Duration);
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.AreEqual(flip, f.Body.flipX);
            Assert.False(plane.enabled);
            var foe = f.SpawnFoe(8 + dx, 9 + dy);
            EntityVisualHooks.EmitAttack(f.Player, foe, f.Zone);
            Assert.True(f.Actors.WaitingForMeleeMiss(cell.X, cell.Y));
        }
    }
}

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase("SandstoneWall")]
        [TestCase("StoneWall")]
        [TestCase("Pillar")]
        public void StoneBlowsRequireAnAdjacentDisclosedOrdinaryFace(string kind)
        {
            var player = Add("Player");
            var stone = Add(kind, X - 1, Y + 1);
            var face = zone.GetEntityCell(stone);
            Assert.AreSame(face, InputHandler.MasonryFace(stone, player, zone));
            face.IsVisible = false;
            Assert.Null(InputHandler.MasonryFace(stone, player, zone));
            face.IsVisible = true;
            stone.GetPart<RenderPart>().VisualVariant = "local-design";
            Assert.Null(InputHandler.MasonryFace(stone, player, zone));
            Assert.Null(InputHandler.MasonryFace(Add(kind, X + 2, Y), player, zone));
            zone = Attach("Overworld.5.17.0");
            Assert.Null(InputHandler.MasonryFace(Add(kind, X + 1, Y), Add("Player"), zone));
        }
    }
}
