using System.Collections;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Player")]
        [TestCase("Shambler")]
        public void SoddenLightingKeepsTheReedSourceWhileItsTileMovesBehindAWalker(string blueprint)
        {
            for (int x = X - 1; x <= X + 1; x++) Add("Grass", x, Y);
            var stem = Add("Reeds");
            var walker = Add(blueprint, X - 1, Y);
            using var paint = new Paint(world, zone);
            paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var actors = paint.Renderer.gameObject.AddComponent<AnimatedEntityRenderer>();
            try
            {
                actors.Init(null);
                actors.SetZone(zone);
                actors.SetFlatPixelMode(true);
                actors.WorkTerrain = env;
                actors.TileActorMoved = env.MoveTileActor;
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                var pos = new Vector3Int(X, Zone.Height - 1 - Y, 0);
                var tile = paint.At(X, Y);
                Assert.NotNull(tile);
                var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
                var mask = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>().sprite.texture;
                void Check(bool visible)
                {
                    air.Present(zone, 8600, 10, true);
                    Color32 sample = mask.GetPixel(pos.x, pos.y);
                    Assert.AreEqual(255, sample.a);
                    Assert.AreEqual(visible ? 255 : 0, sample.g);
                    Assert.AreEqual(visible ? 1 : 0, ((IList)Read(air, "sources")).Count);
                }

                Check(true);
                Assert.True(MovementSystem.TryMove(walker, zone, 1, 0));
                paint.Step();
                Assert.AreSame(walker, View().Owner);
                var layer = paint.Renderer.transform.parent.Find("Undergrowth").GetComponent<Tilemap>();
                Assert.AreSame(tile, layer.GetTile(pos));
                Check(true);
                // The retained tile cannot disclose a now-hidden plant.
                stem.GetPart<RenderPart>().Visible = false;
                Check(false);
                stem.GetPart<RenderPart>().Visible = true;
                Assert.True(MovementSystem.TryMove(walker, zone, 1, 0));
                paint.Step();
                Assert.AreSame(tile, paint.At(X, Y));
                Check(true);
            }
            finally { typeof(AnimatedEntityRenderer).GetMethod("OnDestroy", I).Invoke(actors, null); }
        }

        [Test]
        public void SoddenLightingFollowsTheCookingFireHeatFuelAndLight()
        {
            var fire = Add("FieldCampfire");
            var heat = fire.GetPart<ThermalPart>();
            var fuel = fire.GetPart<FuelPart>();
            var lamp = fire.GetPart<LightSourcePart>();
            using var paint = new Paint(world, zone);
            paint.Step();
            var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
            var mask = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>().sprite.texture;
            byte Glow()
            {
                air.Present(zone, 8600, 10, true);
                Color32 sample = mask.GetPixel(X, Zone.Height - 1 - Y);
                Assert.AreEqual(255, sample.a);
                return sample.b;
            }

            Assert.Zero(Glow());
            fuel.FuelMass = 10;
            heat.Temperature = CookingService.MinimumFiniteCookingTemperature;
            lamp.Enabled = true;
            Assert.True(CookingService.HasCookingHeat(fire));
            Assert.Greater(Glow(), 0);
            lamp.Enabled = false;
            Assert.Zero(Glow());
            lamp.Enabled = true;
            heat.Temperature -= 1;
            Assert.Zero(Glow());
            heat.Temperature += 1;
            fuel.FuelMass = 0;
            Assert.Zero(Glow());
        }
    }
}
