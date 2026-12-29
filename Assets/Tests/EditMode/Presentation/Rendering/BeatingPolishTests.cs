using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        const string PolishedPath = "Sprites/Live16x24/beating-polish";

        static int ArtSlot(Tile tile)
        {
            var sprite = tile.sprite;
            Assert.AreSame(Resources.Load<Texture2D>(PolishedPath), sprite.texture);
            Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);
            Assert.AreEqual(32, sprite.pixelsPerUnit);
            Assert.AreEqual(new Vector2(16, 24), sprite.pivot);
            Assert.AreEqual(Tile.ColliderType.None, tile.colliderType);
            return (38 - (int)sprite.rect.y / 48) * 64 + (int)sprite.rect.x / 32;
        }

        [Test]
        public void BeatingPreviewRepaintsUnderPlayerAndSwitchesBackWithoutChangingState()
        {
            bool previous = BeatingRelief.Polished;
            try
            {
                BeatingRelief.Polished = false;
                Add("Sand");
                var crust = Add("SaltCrust");
                var player = Add("Player");
                player.GetPart<RenderPart>().RenderLayer = 100;
                using var paint = new Paint(world, zone);
                paint.Step();
                var original = paint.GroundAt(X, Y);
                var traveler = paint.At(X, Y);
                Flats(traveler, 553);
                var menu = new PauseMenuController();
                menu.Open();
                menu.ClickSelect(PauseMenuController.GraphicsIndex, null, null);
                int row = PauseMenuController.BeatingIndex;
                var before = zone.TileState.ToSaveString();
                int tick = WorldClock.CurrentTick;
                Assert.AreEqual("The Beating: Original", menu.GetItemLabel(row));
                menu.ClickSelect(row, null, null);
                Assert.True(paint.FullDirty);
                paint.Step();
                Assert.AreEqual("The Beating: Polished", menu.GetItemLabel(row));
                var plate = paint.GroundAt(X, Y);
                Assert.That(ArtSlot(plate), Is.InRange(264, 327));
                Assert.AreEqual(original.sprite.bounds, plate.sprite.bounds);
                Assert.AreSame(traveler, paint.At(X, Y));
                menu.ClickSelect(row, null, null);
                paint.Step();
                Assert.AreSame(original, paint.GroundAt(X, Y));
                Assert.AreEqual(before, zone.TileState.ToSaveString());
                Assert.AreEqual(tick, WorldClock.CurrentTick);
                menu.ClickSelect(row, null, null);
                paint.Step();
                Assert.AreSame(plate, paint.GroundAt(X, Y));
                Assert.True(zone.RemoveEntity(crust));
                paint.Dirty(X, Y);
                paint.Step();
                Assert.That(ArtSlot(paint.GroundAt(X, Y)), Is.InRange(0, 263));
                Assert.AreSame(traveler, paint.At(X, Y));
                Assert.AreSame(player, View().Owner);
                menu.Close();
            }
            finally { BeatingRelief.Polished = previous; }
        }

        [Test]
        public void BeatingPreviewRejoinsNeighborsWhenWallIsRemoved()
        {
            bool previous = BeatingRelief.Polished;
            try
            {
                BeatingRelief.Polished = true;
                Add("SandstoneFloor");
                var wall = Add("SandstoneWall");
                Add("SandstoneWall", X + 1, Y);
                using var paint = new Paint(world, zone);
                paint.Step();
                Assert.AreEqual(2, (ArtSlot(paint.At(X, Y)) - 456) % 16);
                Assert.AreEqual(8, (ArtSlot(paint.At(X + 1, Y)) - 456) % 16);
                Assert.True(zone.RemoveEntity(wall));
                paint.Dirty(X, Y);
                paint.Step();
                Assert.AreEqual(0, (ArtSlot(paint.At(X + 1, Y)) - 456) % 16);
            }
            finally { BeatingRelief.Polished = previous; }
        }

        [Test]
        public void BeatingPreviewHarvestStillYieldsSalt()
        {
            bool previous = BeatingRelief.Polished;
            try
            {
                BeatingRelief.Polished = true;
                Add("Sand");
                var vein = Add("PaleSaltVein");
                var actor = Add("Player", X - 1, Y);
                using var paint = new Paint(world, zone);
                paint.Step();
                var crystal = paint.At(X, Y);
                Assert.That(ArtSlot(crystal), Is.InRange(546, 549));
                var action = GameEvent.New("InventoryAction");
                try
                {
                    action.SetParameter("Actor", actor);
                    action.SetParameter("Zone", zone);
                    action.SetParameter("Command", "Harvest");
                    action.SetParameter("Random", new System.Random(11));
                    vein.FireEvent(action);
                    Assert.True(action.Handled);
                }
                finally { action.Release(); }
                paint.Dirty(X, Y);
                paint.Step();
                Assert.AreNotSame(crystal, paint.At(X, Y));
                Assert.IsNull(zone.GetEntityCell(vein));
                Assert.True(DensityLootTestScope.Gear(actor).Any(e => e.BlueprintName == "PaleSalt")
                    || zone.GetCell(X, Y).Objects.Any(e => e.BlueprintName == "PaleSalt"));
            }
            finally { BeatingRelief.Polished = previous; }
        }

        [Test]
        public void BeatingPreviewMovesLivingShootsAndLeavesClippedTipsStill()
        {
            bool previous = BeatingRelief.Polished;
            var root = new GameObject("Rain shoot preview", typeof(Grid));
            try
            {
                BeatingRelief.Polished = true;
                var rain = typeof(BeatingRelief).GetMethod("RainTip", I);
                var atlas = Resources.Load<Texture2D>(PolishedPath);
                Sprite last = null;
                using (var art = new BeatingRelief(root.transform))
                {
                    for (int row = 0; row < 10; row++)
                    {
                        var stage = (RainShootPart.Growth)(1 + row / 2);
                        var tile = (SeasonalStandTile)rain.Invoke(art, new object[] { stage, row & 1 });
                        Assert.AreEqual(2396 + row * 4, ArtSlot(tile));
                        if (stage == RainShootPart.Growth.Clipped) Assert.IsNull(tile.breeze);
                        else
                        {
                            Assert.AreEqual(9, tile.breeze.Length);
                            Assert.AreEqual(4, tile.breeze.Distinct().Count());
                            Assert.True(tile.breeze.All(s => s.texture == atlas));
                            Assert.AreEqual((row & 1) == 0 ? 5f : 4f, tile.speed);
                        }
                        last = tile.sprite;
                    }
                }
                Assert.True(last == null);
                Assert.True(atlas);
            }
            finally
            {
                BeatingRelief.Polished = previous;
                Object.DestroyImmediate(root);
            }
        }
    }
}

