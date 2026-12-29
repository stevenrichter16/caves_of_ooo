using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void WindStrengthTracksRainWhileIdleFramesOnlyAdvanceTheMaterialClock()
        {
            int dry = DryHeight(BiomeType.Sodden, 16, 7);
            int wet = RegionalWeather.NextRainWindow(manager.WorldSeed, BiomeType.Sodden,
                dry / RegionalWeather.WindowTicks) * RegionalWeather.WindowTicks;
            Add("Grass");
            Add("Reeds");
            // Adjacent turf can carry the reed's own sedge decoration.
            Add("Grass", X + 5, Y);
            Add("Duckboard", X + 2, Y);
            using var paint = new Paint(world, zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var overlay = paint.Renderer.transform.parent.Find("EnvironmentSpriteTilemap").GetComponent<TilemapRenderer>();
            var baseGround = ground.sharedMaterial;
            var baseOverlay = overlay.sharedMaterial;
            paint.Step();
            var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
            air.Hide();
            air.Present(zone, dry, 1, true);
            var wind = overlay.sharedMaterial;
            Assert.AreNotSame(baseOverlay, wind);
            Assert.True(wind.shader.isSupported);
            var mask = (Texture2D)wind.GetTexture("_Plants");
            Assert.AreEqual(FilterMode.Point, mask.filterMode);
            Color At(int x) => mask.GetPixel(x, Zone.Height - 1 - Y);
            Assert.Greater(At(X).g, 0, "Reeds");
            Assert.Greater(At(X + 5).r, 0, "Turf");
            Assert.Zero(At(X + 2).g, "Duckboard");
            Assert.NotNull(paint.At(X, Y));
            float calm = wind.GetVector("_Wind").z;
            Assert.Greater(calm, 0);
            uint uploads = mask.updateCount;
            long writes = EnvironmentSpriteRenderer.Perf.TilemapWrites;
            int clock = WorldClock.CurrentTick, version = zone.EntityVersion;
            air.Present(zone, dry, 2, false);
            Assert.AreEqual(2f, wind.GetFloat("_Seconds"));
            Assert.AreEqual(uploads, mask.updateCount);
            Assert.AreEqual(writes, EnvironmentSpriteRenderer.Perf.TilemapWrites);
            Assert.AreEqual(clock, WorldClock.CurrentTick);
            Assert.AreEqual(version, zone.EntityVersion);
            air.Present(zone, wet, 2, false);
            Assert.AreEqual(calm, wind.GetVector("_Wind").z, "The wind must not jump at the weather boundary.");
            air.Present(zone, wet, 2.6, false);
            float building = wind.GetVector("_Wind").z;
            air.Present(zone, wet, 3.3, false);
            float gust = wind.GetVector("_Wind").z;
            Assert.That(building, Is.GreaterThan(calm).And.LessThan(gust));
            air.Present(zone, dry, 3.3, false);
            Assert.AreEqual(gust, wind.GetVector("_Wind").z);
            air.Present(zone, dry, 4.6, false);
            Assert.AreEqual(calm, wind.GetVector("_Wind").z);
            Assert.AreEqual(uploads, mask.updateCount);
            Assert.AreEqual(writes, EnvironmentSpriteRenderer.Perf.TilemapWrites);
            air.Hide();
            Assert.AreSame(baseGround, ground.sharedMaterial);
            Assert.AreSame(baseOverlay, overlay.sharedMaterial);
        }

        [Test]
        public void WindKeepsTheRearAndFrontOfASoddenTreeTogether()
        {
            zone = Attach(WorldMap.ToZoneID(19, 1));
            for (int x = X-1; x <= X+1; x++)
            for (int y = Y-2; y <= Y; y++) Add("Grass", x, y);
            Add("DeadTree");
            using var paint = new Paint(world, zone);
            paint.Step();
            Material Layer(string name) => paint.Renderer.transform.parent.Find(name).GetComponent<TilemapRenderer>().sharedMaterial;
            var near = Layer("Foreground branches");
            var far = Layer("Rear wood");
            var mask = (Texture2D)near.GetTexture("_Plants");
            Assert.NotNull(mask);
            Assert.AreSame(mask, far.GetTexture("_Plants"));
            Assert.AreEqual(near.GetVector("_Channel"), far.GetVector("_Channel"));
            Assert.AreEqual(near.GetVector("_Wind"), far.GetVector("_Wind"));
            Assert.AreEqual(near.GetFloat("_Seconds"), far.GetFloat("_Seconds"));
            Assert.Greater(mask.GetPixel(X, Zone.Height+1-Y).b, mask.GetPixel(X, Zone.Height-Y).b);
        }

        [Test]
        public void WindLeavesCutRowsAndShelteredGrassStill()
        {
            zone = Attach("Overworld.10.11.0");
            Add("Grass");
            var row = Add("RipeCropRow");
            Add("Grass", X + 1, Y);
            zone.GetCell(X + 1, Y).IsInterior = true;
            using var paint = new Paint(world, zone);
            paint.Step();
            var overlay = paint.Renderer.transform.parent.Find("EnvironmentSpriteTilemap").GetComponent<TilemapRenderer>();
            var mask = (Texture2D)overlay.sharedMaterial.GetTexture("_Plants");
            Color At(int x) => mask.GetPixel(x, Zone.Height - 1 - Y);
            Assert.Greater(At(X).g, 0);
            Assert.Zero(At(X + 1).r);
            row.GetPart<FieldHarvestPart>().Harvested = true;
            row.GetPart<RenderPart>().RenderString = "\"";
            row.GetPart<RenderPart>().ColorString = "&w";
            paint.Dirty(X, Y);
            paint.Step();
            Assert.NotNull(paint.At(X, Y));
            Assert.Zero(At(X).g);
        }

        [Test]
        public void WindFollowsTheVisibleCrownIndependentlyOfTheCreatureUnderIt()
        {
            zone = Attach("Overworld.1.1.0");
            Add("Grass");
            Add("Grass", X, Y - 1);
            var tree = Add("Tree");
            Add("SariSnake", X, Y - 1);
            using var paint = new Paint(world, zone);
            paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            paint.Step();
            Assert.NotNull(paint.BranchAt(X, Y - 1));
            Assert.NotNull(paint.At(X, Y - 1));
            var branches = paint.Renderer.transform.parent.Find("Foreground branches").GetComponent<TilemapRenderer>();
            var mask = (Texture2D)branches.sharedMaterial.GetTexture("_Plants");
            Color Canopy() => mask.GetPixel(X, Zone.Height - Y);
            Assert.Greater(Canopy().b, 0);
            Assert.Zero(Canopy().g, "The snake is in the same cell on a separate layer.");
            var root = zone.GetCell(X, Y);
            root.IsVisible = false;
            paint.Dirty(X, Y);
            paint.Step();
            Assert.Zero(Canopy().b);
            root.IsVisible = true;
            paint.Dirty(X, Y);
            paint.Step();
            Assert.Greater(Canopy().b, 0);
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(X, Y);
            paint.Step();
            Assert.Zero(Canopy().b);
            Assert.NotNull(paint.At(X, Y - 1));
        }
    }
}
