using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed class EnvironmentSpriteRendererBloomTests
    {
        const int X = 50, Y = 7;
        static readonly Vector3Int At = new(X, Zone.Height - 1 - Y, 0);
        DensityLootTestScope content;
        MortalGasScope gases;
        Zone zone;
        GameObject grid;
        EnvironmentSpriteRenderer environment;
        Tilemap background, overlay;
        System.Action<int, int, string> oldCellDirty;
        System.Action<string> oldFullDirty;

        [SetUp]
        public void SetUp()
        {
            oldCellDirty = ZoneRenderHooks.CellDirtyCallback;
            oldFullDirty = ZoneRenderHooks.FullDirtyCallback;
            content = new DensityLootTestScope();
            gases = new MortalGasScope();
            ZoneRenderHooks.CellDirtyCallback = null;
            ZoneRenderHooks.FullDirtyCallback = null;
            zone = new Zone(SoddenDistrictPlan.WorksZoneID);
            OverworldZoneManager.CreateDetached(content.Factory, 65, true).SetActiveZone(zone);
            Assert.True(FlatPixelSoddenTravelCatalog.IsSupportedZone(zone));
            for (int x = X; x <= X + 1; ++x)
            {
                zone.GetCell(x, Y).IsVisible = zone.GetCell(x, Y).Explored = true;
                Assert.True(zone.AddEntity(content.Factory.CreateEntity("StoneFloor"), x, Y));
            }

            grid = new GameObject("Bloom test", typeof(Grid));
            grid.GetComponent<Grid>().cellSize = new Vector3(1, 1.5f, 0);
            var main = Map("Main");
            background = Map("Ground");
            environment = grid.AddComponent<EnvironmentSpriteRenderer>();
            environment.Init(grid.transform, main, background);
            environment.FlatPixelGreyboxEnabled = true;
            overlay = grid.transform.Find("EnvironmentSpriteTilemap").GetComponent<Tilemap>();
            Full();
        }

        [TearDown]
        public void TearDown()
        {
            if (grid) Object.DestroyImmediate(grid);
            gases?.Dispose();
            content?.Dispose();
            ZoneRenderHooks.CellDirtyCallback = oldCellDirty;
            ZoneRenderHooks.FullDirtyCallback = oldFullDirty;
        }

        Tilemap Map(string name)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(grid.transform, false);
            return go.GetComponent<Tilemap>();
        }

        void Full() => environment.PostRender(zone, Zone.Width, Zone.Height);
        void Dirty() => environment.PostRender(zone, Zone.Width, Zone.Height, new HashSet<int> { Y * Zone.Width + X });
        SpriteRenderer[] Clouds(string label = "Bloom spores") => grid.GetComponentsInChildren<SpriteRenderer>()
            .Where(r => r.name == label && r.enabled && r.sprite).ToArray();
        static Color[] Frame(Sprite sprite)
        {
            var rect = sprite.rect;
            return sprite.texture.GetPixels((int)rect.x, (int)rect.y, (int)rect.width, (int)rect.height);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SporeMotionPreservesStoneAndAnyStandingActor(bool occupied)
        {
            if (occupied)
            {
                Assert.True(zone.AddEntity(content.Factory.CreateEntity("SoddenPassageGuard"), X, Y));
                Dirty();
            }
            var floor = background.GetTile(At);
            var tint = background.GetColor(At);
            var front = overlay.GetTile(At);
            Assert.NotNull(floor);
            Assert.AreEqual(occupied, front != null);

            var gas = GasFactory.SpawnGas(zone, X, Y, "bloom-spores", level: BloomedEffect.ERUPT_GAS_LEVEL);
            Assert.NotNull(gas);
            var pool = gas.GetPart<GasPoolPart>();
            var render = gas.GetPart<RenderPart>();
            int version = zone.EntityVersion, density = pool.Density;
            Dirty();
            Assert.AreSame(floor, background.GetTile(At));
            Assert.AreEqual(tint, background.GetColor(At));
            Assert.AreSame(front, overlay.GetTile(At));
            var start = Frame(Clouds().Single().sprite);
            Assert.That(start.Count(c => c.a > 0), Is.InRange(1, start.Length / 2), "Keep the stone visible between spores.");
            environment.AdvanceBloomSpores(.5f);
            CollectionAssert.AreNotEqual(start, Frame(Clouds().Single().sprite), "Spores must drift between turns.");
            Full();
            Assert.AreSame(floor, background.GetTile(At));
            Assert.AreEqual(tint, background.GetColor(At));
            Assert.AreSame(front, overlay.GetTile(At));
            Assert.AreEqual(1, Clouds().Length);
            Assert.AreEqual(density, pool.Density);
            Assert.AreEqual(version, zone.EntityVersion);
            Assert.AreEqual("^m", render.BackgroundColor, "The ASCII presentation still owns its gas color.");
            Assert.AreEqual(GasVisuals.GlyphForDensity(density).ToString(), render.RenderString);
        }

        [Test]
        public void OnlyCurrentlyVisiblePositiveDensityCellsKeepDrifting()
        {
            var gas = GasFactory.SpawnGas(zone, X, Y, "bloom-spores", 1);
            var neighbor = GasFactory.SpawnGas(zone, X + 1, Y, "bloom-spores", 80);
            Full();
            Assert.AreEqual(2, Clouds().Length);
            Assert.True(zone.RemoveEntity(neighbor));
            Dirty();
            Assert.AreEqual(1, Clouds().Length);
            zone.GetCell(X, Y).IsVisible = false;
            Dirty();
            environment.AdvanceBloomSpores(.5f);
            Assert.IsEmpty(Clouds());
            zone.GetCell(X, Y).IsVisible = true;
            gas.GetPart<RenderPart>().Visible = false;
            Dirty();
            Assert.IsEmpty(Clouds());
            gas.GetPart<RenderPart>().Visible = true;
            Dirty();
            Assert.AreEqual(1, Clouds().Length);
            gas.GetPart<GasPoolPart>().Density = 0;
            Dirty();
            Assert.IsEmpty(Clouds());
        }

        [Test]
        public void DensityChangesTheNumberOfMotesWithoutPaintingAnOpaqueTile()
        {
            var gas = GasFactory.SpawnGas(zone, X, Y, "bloom-spores", 1);
            var pool = gas.GetPart<GasPoolPart>();
            int previous = 0;
            foreach (int density in new[] { 1, GasVisuals.MEDIUM_THRESHOLD, GasVisuals.DARK_THRESHOLD })
            {
                pool.Density = density;
                GasVisuals.Refresh(gas, pool, zone);
                Dirty();
                var cloud = Clouds().Single();
                int total = 0;
                for (int i = 0; i < 64; ++i)
                {
                    var pixels = Frame(cloud.sprite);
                    int ink = pixels.Count(c => c.a > .1f);
                    Assert.That(ink, Is.InRange(3, pixels.Length / 5));
                    total += ink;
                    environment.AdvanceBloomSpores(1f / 16);
                }
                Assert.Greater(total, previous);
                previous = total;
            }
        }

        [Test]
        public void TheCloudFollowsTheGasAndClearsForFullscreenUI()
        {
            var gas = GasFactory.SpawnGas(zone, X, Y, "bloom-spores", 60);
            Full();
            var view = Clouds().Single();
            var at = view.transform.position;
            var sprite = view.sprite;
            Assert.True(zone.RemoveEntity(gas));
            Assert.True(zone.AddEntity(gas, X + 1, Y));
            Dirty();
            Assert.AreSame(view, Clouds().Single());
            Assert.AreEqual(at + Vector3.right, view.transform.position);
            Assert.AreNotSame(sprite, view.sprite, "Adjacent clouds should drift out of phase.");
            environment.NotifyMainTilemapCleared();
            environment.AdvanceBloomSpores(.5f);
            Assert.IsEmpty(Clouds());
            Full();
            Assert.AreSame(view, Clouds().Single());
            environment.ReleaseAllClaims();
            Assert.IsEmpty(Clouds());
        }

        [TestCase("poison-vapor")]
        [TestCase("marsh-gas")]
        [TestCase("sleep-vapor")]
        [TestCase("stun-vapor")]
        [TestCase("confusion-vapor")]
        [TestCase("fungal-spores")]
        [TestCase("plasma-gas")]
        [TestCase("cryo-mist")]
        public void GasMovesBetweenTurnsOverTheOriginalSurface(string id)
        {
            var floor = background.GetTile(At);
            var tint = background.GetColor(At);
            var gas = GasFactory.SpawnGas(zone, X, Y, id, 1);
            var pool = gas.GetPart<GasPoolPart>();
            var render = gas.GetPart<RenderPart>();
            int previous = 0;
            foreach (int density in new[] { 1, GasVisuals.MEDIUM_THRESHOLD, GasVisuals.DARK_THRESHOLD })
            {
                pool.Density = density;
                GasVisuals.Refresh(gas, pool, zone);
                Dirty();
                Assert.AreSame(floor, background.GetTile(At));
                Assert.AreEqual(tint, background.GetColor(At));
                Assert.False(overlay.HasTile(At), "The animated cloud replaces the density glyph.");
                Assert.IsEmpty(Clouds(), "Only Bloom should show Bloom spores.");
                var view = Clouds("Gas cloud").Single();
                Assert.AreEqual(id, view.sprite.texture.name);
                var first = view.sprite;
                int total = 0, version = zone.EntityVersion;
                for (int i = 0; i < 64; ++i)
                {
                    var ink = Frame(view.sprite);
                    int visible = ink.Count(c => c.a > .1f);
                    Assert.That(visible, Is.InRange(3, ink.Length / 3));
                    if (i == 8) CollectionAssert.AreNotEqual(Frame(first), ink);
                    total += visible;
                    environment.AdvanceBloomSpores(1f / 16);
                }
                Assert.AreSame(first, view.sprite, "A full animation cycle should reuse its first sprite.");
                Assert.Greater(total, previous);
                previous = total;
                Assert.AreEqual(version, zone.EntityVersion);
                Assert.AreEqual(density, pool.Density);
                Assert.AreEqual(GasVisuals.ToBackgroundCode(pool.ColorString), render.BackgroundColor);
                Assert.AreEqual(GasVisuals.GlyphForDensity(density).ToString(), render.RenderString);
            }
        }

        [Test]
        public void MixedGasKeepsTheOccupantAndOnlyDrawsVisibleClouds()
        {
            Assert.True(zone.AddEntity(content.Factory.CreateEntity("SoddenPassageGuard"), X, Y));
            Dirty();
            var front = overlay.GetTile(At);
            Assert.NotNull(front);
            var vapor = GasFactory.SpawnGas(zone, X, Y, "poison-vapor");
            var spores = GasFactory.SpawnGas(zone, X, Y, "bloom-spores");
            Dirty();
            Assert.AreSame(front, overlay.GetTile(At));
            Assert.AreEqual(1, Clouds().Length);
            Assert.AreEqual("poison-vapor", Clouds("Gas cloud").Single().sprite.texture.name);
            Assert.True(zone.RemoveEntity(spores));
            Dirty();
            Assert.IsEmpty(Clouds());
            Assert.AreEqual(1, Clouds("Gas cloud").Length);
            zone.GetCell(X, Y).IsVisible = false;
            Dirty();
            environment.AdvanceBloomSpores(.5f);
            Assert.IsEmpty(Clouds("Gas cloud"));
            zone.GetCell(X, Y).IsVisible = true;
            Full();
            Assert.AreSame(front, overlay.GetTile(At));
            Assert.AreEqual(1, Clouds("Gas cloud").Length);
            vapor.GetPart<GasPoolPart>().Density = 0;
            Dirty();
            Assert.IsEmpty(Clouds("Gas cloud"));
        }

        [Test]
        public void CustomCloudsKeepTheirExistingTile()
        {
            var gas = GasFactory.SpawnGas(zone, X, Y, "poison-vapor");
            gas.BlueprintName = "unfamiliarCloud";
            Dirty();
            Assert.IsEmpty(Clouds("Gas cloud"));
            Assert.True(overlay.HasTile(At));
        }
    }
}
