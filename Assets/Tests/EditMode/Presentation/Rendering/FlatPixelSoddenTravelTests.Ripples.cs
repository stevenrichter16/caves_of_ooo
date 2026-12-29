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
        public void RipplesFollowTheWaterWhenAVisitorCoversItAndStopWhenItDrains()
        {
            var pool = Add("MirePool").GetPart<LiquidPoolPart>();
            using var paint = new Paint(world, zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var overlay = paint.Renderer.transform.parent.Find("EnvironmentSpriteTilemap").GetComponent<TilemapRenderer>();
            var still = overlay.sharedMaterial;
            paint.Step();
            Assert.AreNotSame(still, overlay.sharedMaterial);
            var mask = (Texture2D)overlay.sharedMaterial.GetTexture("_Plants");
            Color32 Here() => mask.GetPixel(X, Zone.Height-1-Y);
            Assert.AreEqual(10, Here().g);
            Assert.Zero(Here().r);
            var actor = Add("Player");
            actor.GetPart<RenderPart>().RenderLayer = 100;
            paint.Dirty(X,Y);
            paint.Step();
            Assert.AreSame(actor, View().Owner);
            Assert.AreSame(still, overlay.sharedMaterial);
            Assert.AreSame(mask, ground.sharedMaterial.GetTexture("_Plants"));
            Assert.Zero(Here().g);
            Assert.AreEqual(10, Here().r);
            pool.Volume = 0;
            paint.Dirty(X,Y);
            paint.Step();
            Assert.Zero(Here().r);
            Assert.Zero(Here().g);
        }

        [Test]
        public void RipplesCrossPermanentFloodWaterAndRespectColdShelterAndFog()
        {
            EnterWoodland();
            for (int x = X; x <= X+4; x++)
            {
                Add("Grass", x, Y);
                zone.TileState.WriteCoating(x,Y,"water",x == X+4 ? 2 : ZoneTileState.Permanent);
            }
            zone.GetCell(X+1,Y).IsInterior = true;
            zone.GetCell(X+2,Y).IsVisible = false;
            zone.TileState.AddCold(X+3,Y,1);
            using var paint = new Paint(world, zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            paint.Step();
            var mask = (Texture2D)ground.sharedMaterial.GetTexture("_Plants");
            byte Surface(int dx) => ((Color32)mask.GetPixel(X+dx, Zone.Height-1-Y)).r;
            Assert.AreEqual(10, Surface(0));
            for (int dx = 1; dx <= 4; dx++) Assert.AreNotEqual(10, Surface(dx));
            zone.GetCell(X,Y).IsVisible = false;
            zone.GetCell(X+2,Y).IsVisible = true;
            paint.Dirty(X,Y);
            paint.Dirty(X+2,Y);
            paint.Step();
            Assert.AreNotEqual(10, Surface(0));
            Assert.AreEqual(10, Surface(2));
        }

        [Test]
        public void RipplesStopOnFrozenAndMixedPoolsWithoutStoppingTheirNeighbour()
        {
            Add("MirePool");
            var cold = Add("MirePool", X+1, Y).GetPart<ThermalPart>();
            cold.Temperature = cold.FreezeTemperature;
            Add("MirePool", X+2, Y).ForceApplyEffect(new FrozenEffect(1), null, zone);
            Add("MirePool", X+3, Y);
            zone.TileState.WriteCoating(X+3, Y, "oil", 3);
            using var paint = new Paint(world, zone);
            paint.Step();
            var overlay = paint.Renderer.transform.parent.Find("EnvironmentSpriteTilemap").GetComponent<TilemapRenderer>();
            var mask = (Texture2D)overlay.sharedMaterial.GetTexture("_Plants");
            Color32 Surface(int dx) => mask.GetPixel(X+dx, Zone.Height-1-Y);
            Assert.AreEqual(10, Surface(0).g);
            for (int dx = 1; dx <= 3; dx++)
            {
                Assert.AreNotEqual(10, Surface(dx).r);
                Assert.AreNotEqual(10, Surface(dx).g);
            }
        }

        [Test]
        public void RipplesKeepTheirSurfaceAndFollowTheGustBetweenTurns()
        {
            int dry = DryHeight(BiomeType.Sodden, 16, 7);
            int wet = RegionalWeather.NextRainWindow(manager.WorldSeed, BiomeType.Sodden,
                dry / RegionalWeather.WindowTicks) * RegionalWeather.WindowTicks;
            var pool = Add("MirePool").GetPart<LiquidPoolPart>();
            using var paint = new Paint(world, zone);
            paint.Step();
            var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
            air.Hide();
            air.Present(zone, dry, 1, true);
            var overlay = paint.Renderer.transform.parent.Find("EnvironmentSpriteTilemap").GetComponent<TilemapRenderer>();
            var mat = overlay.sharedMaterial;
            var mask = (Texture2D)mat.GetTexture("_Plants");
            var tile = paint.At(X,Y);
            var calm = mat.GetVector("_Wind");
            var version = mask.updateCount;
            var writes = EnvironmentSpriteRenderer.Perf.TilemapWrites;
            var tick = WorldClock.CurrentTick;
            var volume = pool.Volume;
            air.Present(zone, dry, 2, false);
            Assert.AreEqual(2, mat.GetFloat("_Seconds"));
            air.Present(zone, wet, 2, false);
            Assert.AreEqual(calm, mat.GetVector("_Wind"));
            air.Present(zone, wet, 3.5, false);
            Assert.Greater(mat.GetVector("_Wind").z, calm.z);
            Assert.AreSame(tile, paint.At(X,Y));
            Assert.AreEqual(writes, EnvironmentSpriteRenderer.Perf.TilemapWrites);
            Assert.AreEqual(version, mask.updateCount);
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            Assert.AreEqual(volume, pool.Volume);
        }
    }
}
