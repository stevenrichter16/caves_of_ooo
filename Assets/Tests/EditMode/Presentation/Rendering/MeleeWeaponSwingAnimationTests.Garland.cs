using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        static Entity PlaceGarland(MeleeFixture f, string blueprint, int x)
        {
            var actor = f.Factory.CreateEntity(blueprint);
            Assert.NotNull(actor);
            Assert.AreEqual("OpenGarland", actor.GetTag("Faction"));
            Assert.True(f.Zone.AddEntity(actor, x, 9));
            f.Renderer.MarkCellDirty(x, 9, "garland");
            f.Frame();
            return actor;
        }

        static Sprite GarlandFrame(MeleeFixture f, Entity e)
            => f.Actors.NearbyBody(f.Zone, e)?.sprite;

        [Test]
        public void GarlandActorsShareAClockAndKeepSeparateWorldCells()
        {
            using var f = new MeleeFixture();
            var left = PlaceGarland(f, OpenGarlandArt.Poppy, 9);
            f.Tick(.39f);
            var solo = GarlandFrame(f, left);
            Assert.NotNull(solo);
            Assert.AreEqual(16, solo.rect.width);
            var right = PlaceGarland(f, OpenGarlandArt.Husk, 10);
            int tick = WorldClock.CurrentTick;
            f.Tick(.1f);
            for (int n = 0; n < OpenGarlandArt.Count; ++n)
            {
                var west = GarlandFrame(f, left);
                var east = GarlandFrame(f, right);
                Assert.NotNull(west);
                Assert.NotNull(east);
                Assert.AreSame(west.texture, east.texture);
                Assert.AreEqual(west.rect.xMax, east.rect.xMin);
                Assert.AreEqual(west.rect.y, east.rect.y);
                var rim = f.Actors.InteractionBounds(west);
                Assert.AreEqual(rim, f.Actors.InteractionBounds(east));
                Assert.AreEqual(west.rect.xMin, rim.xMin);
                Assert.AreEqual(east.rect.xMax, rim.xMax);
                Assert.AreEqual(16, west.rect.width - west.pivot.x + east.pivot.x);
                Assert.AreEqual("Garland " + (n * 48 + 1) + " west", west.name);
                f.Tick(3.2f);
            }
            Assert.AreEqual("Garland 1 west", GarlandFrame(f, left).name);
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            Assert.AreSame(f.Zone.GetCell(9,9), f.Zone.GetEntityCell(left));
            Assert.AreSame(f.Zone.GetCell(10,9), f.Zone.GetEntityCell(right));
        }

        [Test]
        public void GarlandStopsForFogAndWhenTheOtherActorWalksAway()
        {
            using var f = new MeleeFixture();
            var left = PlaceGarland(f, OpenGarlandArt.Poppy, 9);
            var right = PlaceGarland(f, OpenGarlandArt.Husk, 10);
            left.SetIntProperty("GarlandRite", 8);
            f.Tick(1f);
            Assert.AreEqual("Garland 351 west", GarlandFrame(f, left).name);
            var cell = f.Zone.GetEntityCell(right);
            cell.IsVisible = false;
            f.Tick(.1f);
            Assert.Null(GarlandFrame(f, right));
            Assert.AreEqual(16, GarlandFrame(f, left).rect.width);
            cell.IsVisible = true;
            f.Renderer.MarkCellDirty(10, 9, "returned");
            f.Frame();
            f.Tick(.2f);
            Assert.AreEqual(24, GarlandFrame(f, right).rect.width);
            Assert.True(MovementSystem.TryMove(right, f.Zone, 1, 0));
            f.Tick(.02f);
            Assert.AreEqual(16, GarlandFrame(f, left).rect.width);
            f.Tick(.5f);
            Assert.AreEqual(16, GarlandFrame(f, right).rect.width);
            f.Actors.SetZone(null);
            Assert.Null(GarlandFrame(f, left));
        }

        [Test]
        public void GarlandYieldsToConversationAndHostility()
        {
            using var f = new MeleeFixture();
            var left = PlaceGarland(f, OpenGarlandArt.Poppy, 9);
            var right = PlaceGarland(f, OpenGarlandArt.Husk, 10);
            var brain = right.GetPart<BrainPart>();
            f.Tick(.5f);
            Assert.AreEqual(24, GarlandFrame(f, left).rect.width);
            brain.InConversation = true;
            f.Tick(.1f);
            Assert.AreEqual(16, GarlandFrame(f, left).rect.width);
            brain.InConversation = false;
            f.Tick(.1f);
            Assert.AreEqual(24, GarlandFrame(f, right).rect.width);
            brain.SetPersonallyHostile(f.Player, false);
            f.Tick(.1f);
            Assert.AreEqual(16, GarlandFrame(f, left).rect.width);
            Assert.AreEqual(16, GarlandFrame(f, right).rect.width);
        }

        [Test]
        public void GarlandGivesWayToAnAttackAndDeath()
        {
            using var f = new MeleeFixture();
            var left = PlaceGarland(f, OpenGarlandArt.Poppy, 9);
            var right = PlaceGarland(f, OpenGarlandArt.Husk, 10);
            f.Tick(.48f);
            Assert.AreEqual(24, GarlandFrame(f, right).rect.width);
            f.EquipWeapon("AcidicDagger");
            left.SetTag("NoXP");
            left.GetStat("Hitpoints").BaseValue = 1;
            Assert.True(CombatSystem.PerformMeleeAttack(f.Player, left, f.Zone, NaturalTwenty()));
            f.Tick(.015f);
            Assert.AreEqual(16, GarlandFrame(f, right).rect.width);
            f.Tick(.2f);
            Assert.NotNull(FallingBody(f));
            StringAssert.Contains("Dissolve", FallingBody(f).sprite.texture.name);
            Assert.NotNull(CriticalMesh(f));
            f.Tick(3f);
            Assert.Null(GarlandFrame(f, left));
            Assert.AreEqual(16, GarlandFrame(f, right).rect.width);
        }

        [Test]
        public void EachGarlandRiteHasItsOwnDrawingsAndReturnsToTheSameStance()
        {
            using var catalog = new OpenGarlandArt();
            var texture = Resources.Load<Texture2D>(OpenGarlandArt.Resource);
            Assert.NotNull(texture);
            Assert.True(texture.isReadable);
            Assert.AreEqual(FilterMode.Point, texture.filterMode);
            Color32[] Drawing(int frame)
            {
                int x = frame % 12 * 48, y = texture.height - (1 + frame / 12) * 40;
                // SpriteImportPostprocessor bleeds neighbour RGB into transparent
                // pixels. Compare every visible colour and every alpha instead.
                var pixels = texture.GetPixels(x, y, 48, 40);
                var result = new Color32[pixels.Length];
                for (int i = 0; i < pixels.Length; i++)
                    if (pixels[i].a > 0) result[i] = pixels[i];
                return result;
            }
            var rest = Drawing(0);
            var samples = new List<Color32[]>();
            for (int n = 0; n < 10; ++n)
            {
                int first = n * 48;
                var pose = Drawing(first + 24);
                Assert.False(pose.SequenceEqual(rest), "Static pose " + n);
                Assert.False(samples.Any(previous => previous.SequenceEqual(pose)), "Duplicate pose " + n);
                samples.Add(pose);
                CollectionAssert.AreEqual(rest, Drawing(first), "Opening pose " + n);
                CollectionAssert.AreEqual(rest, Drawing(first + 47), "Loop seam " + n);
                Assert.AreSame(catalog.Half(first, false), catalog.Half(first, false));
                Assert.AreEqual(first, OpenGarlandArt.At(3.2f, n + 1));
            }
        }
    }
}
