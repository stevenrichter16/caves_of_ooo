using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using Perf = CavesOfOoo.Rendering.EnvironmentSpriteRenderer.Perf;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void DoorPassMatchesFullPaintWhenOpeningAndClosingInTheGrove(bool alsoMove)
        {
            zone = Attach("Overworld.6.5.0");
            const int aperture = X + 1, behind = X + 2, farther = X + 3;
            var player = Add("Player");
            var lamp = player.GetPart<LightSourcePart>();
            lamp.Enabled = true;
            lamp.Radius = 6;
            lamp.Intensity = .8f;
            var panel = Add("VillageDoor", aperture, Y);
            // Use the same hinge and threshold art as a stamped landmark.
            panel.SetIntProperty("Building.Threshold", 1);
            var door = panel.GetPart<DoorPart>();
            door.QuarterTurns = 1;
            Add("Dagger", behind, Y);
            zone.TileState.AddHeat(farther, Y, 25);
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Renderer.FovRadius = 7;
            Assert.True(door.TrySetOpen(player, zone, false));
            paint.Step();
            var closed = paint.At(aperture, Y);
            Assert.NotNull(closed);
            Assert.False(zone.GetCell(behind, Y).IsVisible);
            var light = (LightMap)Read(paint.Renderer, "_lightMap");
            float dark = light.GetBrightness(behind, Y);
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer, "_envSpriteRenderer");
            var foreground = (Tilemap)Read(env, "_overlayTilemap");

            object Sample(int x)
            {
                var pos = new Vector3Int(x, Zone.Height - 1 - Y, 0);
                var front = paint.At(x, Y);
                var ground = paint.GroundAt(x, Y);
                return (front, front ? foreground.GetColor(pos) : Color.clear, ground,
                    ground ? paint.Renderer.BgTilemap.GetColor(pos) : Color.clear, paint.MarkAt(x, Y), zone.GetCell(x, Y).IsVisible,
                    light.GetBrightness(x, Y), light.GetTint(x, Y));
            }
            object[] Snapshot() => new[] { Sample(X - 1), Sample(X), Sample(aperture), Sample(behind), Sample(farther) };

            void Change(bool open)
            {
                long full = Perf.FullPasses, incremental = Perf.IncrementalPasses;
                // Open before stepping back. Step into reach before closing.
                // Both events arrive in the same LateUpdate in either order.
                if (alsoMove && !open) Assert.True(MovementSystem.TryMove(player, zone, 1, 0));
                Assert.True(door.TrySetOpen(player, zone, open));
                if (alsoMove && open) Assert.True(MovementSystem.TryMove(player, zone, -1, 0));
                paint.Step();

                Assert.AreEqual(full, Perf.FullPasses);
                Assert.AreEqual(incremental + 1, Perf.IncrementalPasses);
                Assert.AreEqual(open, zone.GetCell(behind, Y).IsVisible);
                Assert.AreEqual(open, zone.GetCell(farther, Y).IsVisible);
                Assert.AreEqual(open, paint.MarkAt(farther, Y) != null);
                var fresh = new LightMap();
                fresh.Compute(zone);
                Assert.AreEqual(fresh.GetBrightness(behind, Y), light.GetBrightness(behind, Y));
                if (open)
                {
                    Assert.NotNull(paint.At(aperture, Y));
                    Assert.AreNotSame(closed, paint.At(aperture, Y));
                    Assert.Greater(light.GetBrightness(behind, Y), dark + .1f);
                }
                else
                {
                    Assert.AreSame(closed, paint.At(aperture, Y));
                    Assert.AreEqual(dark, light.GetBrightness(behind, Y));
                }

                var actual = Snapshot();
                paint.Renderer.MarkDirty();
                paint.Step();
                Assert.AreEqual(full + 1, Perf.FullPasses);
                CollectionAssert.AreEqual(actual, Snapshot());
            }

            Change(true);
            Change(false);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RemoteDoorPreservesLocalCellsSightAndRecoveryInEitherOrder(bool remoteFirst)
        {
            zone = Attach("Overworld.6.5.0");
            var player = Add("Player");
            var local = Add("VillageDoor", X + 1).GetPart<DoorPart>();
            var other = new Zone("Overworld.10.10.0");
            var actor = content.Factory.CreateEntity("Villager");
            actor.SetTag("CanOpenDoors");
            var panel = content.Factory.CreateEntity("VillageDoor");
            Assert.True(other.AddEntity(actor, X, Y));
            Assert.True(other.AddEntity(panel, X + 1, Y));
            var remote = panel.GetPart<DoorPart>();
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Renderer.FovRadius = 7;
            paint.Step();

            void Change(bool open) => Assert.True(remote.TrySetOpen(actor, other, open));
            const int behind = X + 2;
            int version = zone.DoorOcclusionVersion;
            long full = Perf.FullPasses, incremental = Perf.IncrementalPasses;
            if (remoteFirst) Change(false);
            zone.TileState.AddHeat(behind, Y, 25);
            if (!remoteFirst) Change(false);
            Assert.False(paint.FullDirty);
            paint.Step();
            Assert.True(remote.IsClosed);
            Assert.AreEqual(version, zone.DoorOcclusionVersion);
            Assert.AreEqual(full, Perf.FullPasses);
            Assert.AreEqual(incremental + 1, Perf.IncrementalPasses);
            Assert.True(zone.GetCell(behind, Y).IsVisible);
            Assert.NotNull(paint.MarkAt(behind, Y));

            if (remoteFirst) Change(true);
            Assert.True(local.TrySetOpen(player, zone, false));
            if (!remoteFirst) Change(true);
            paint.Step();
            Assert.False(remote.IsClosed);
            Assert.AreEqual(full, Perf.FullPasses);
            Assert.AreEqual(incremental + 2, Perf.IncrementalPasses);
            Assert.False(zone.GetCell(behind, Y).IsVisible);
            Assert.Null(paint.MarkAt(behind, Y));
            var fresh = new LightMap();
            fresh.Compute(zone);
            var cached = (LightMap)Read(paint.Renderer, "_lightMap");
            Assert.AreEqual(fresh.GetBrightness(behind, Y), cached.GetBrightness(behind, Y));
            var closed = paint.At(X + 1, Y);

            if (remoteFirst) Change(false);
            paint.Renderer.MarkDirty("World.DeclaredAction");
            if (!remoteFirst) Change(false);
            paint.Step();
            Assert.AreEqual(full + 1, Perf.FullPasses);
            Assert.AreEqual(incremental + 2, Perf.IncrementalPasses);
            Assert.AreSame(closed, paint.At(X + 1, Y));
            Assert.False(zone.GetCell(behind, Y).IsVisible);
            Assert.Null(paint.MarkAt(behind, Y));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DoorPassPreservesUnrelatedFullRecoveryInEitherOrder(bool recoveryFirst)
        {
            zone = Attach("Overworld.6.5.0");
            var player = Add("Player");
            var door = Add("VillageDoor", X + 1).GetPart<DoorPart>();
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Step();
            long full = Perf.FullPasses, incremental = Perf.IncrementalPasses;
            if (recoveryFirst) paint.Renderer.MarkDirty("World.DeclaredAction");
            Assert.True(door.TrySetOpen(player, zone, false));
            if (!recoveryFirst) paint.Renderer.MarkDirty("World.DeclaredAction");
            paint.Step();
            Assert.AreEqual(full + 1, Perf.FullPasses);
            Assert.AreEqual(incremental, Perf.IncrementalPasses);
            Assert.False(zone.GetCell(X + 2, Y).IsVisible);
        }
    }
}
