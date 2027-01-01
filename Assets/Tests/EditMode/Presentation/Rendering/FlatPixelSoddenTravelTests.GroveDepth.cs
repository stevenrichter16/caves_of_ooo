using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void GroveDepthFollowsAnElderFootAcrossFogAndIncrementalFelling()
        {
            zone = Attach("Overworld.4.0.0");
            const int x = 71, y = 9;
            var tree = Add("Tree", x, y);
            using var paint = new Paint(world, zone);
            paint.Step();
            var sky = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var depth = (Texture2D)sky.sharedMaterial.GetTexture("_GroveDepth");
            Color32 At(int dx, int dy) => depth.GetPixel(x + dx, Zone.Height - 1 - y - dy);
            Assert.AreEqual(FilterMode.Bilinear, depth.filterMode);
            Assert.Greater(At(0, 0).r, At(-2, 0).r);
            Assert.Greater(At(-2, 0).r, 0);
            Assert.Greater(At(0, 0).b, At(6, 0).b);
            Assert.AreEqual(255, At(0, 0).a);
            Assert.Zero(At(0, -8).a, "No rectangular ground mask behind the overhang");
            Assert.Greater(At(2, 3).g, At(4, 6).g);
            Assert.Greater(At(4, 6).g, 0);
            Assert.Zero(At(-2, 3).g);

            var uploads = depth.updateCount;
            paint.Dirty(x, y);
            paint.Step();
            Assert.AreEqual(uploads, depth.updateCount);
            zone.GetCell(x, y).IsVisible = false;
            paint.Dirty(x, y);
            paint.Step();
            Assert.AreEqual(default(Color32), At(0, 0));
            Assert.Zero(At(0, -8).a);
            Assert.Zero(At(2, 3).g);
            Assert.Zero(At(-2, 0).r);
            zone.GetCell(x, y).IsVisible = true;
            paint.Dirty(x, y);
            paint.Step();
            Assert.Greater(At(2, 3).g, 0);
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(x, y);
            paint.Step();
            Assert.Zero(At(0, -8).a);
            Assert.Zero(At(2, 3).g);
            Assert.Zero(At(-2, 0).r);
        }

        [Test]
        public void GroveDepthPutsOnlyDisclosedRootsIntoEachProfileAndDropsThemOnSightLoss()
        {
            using var paint = SecondWalk("Overworld.7.3.0");
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var sky = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var depth = (Texture2D)sky.sharedMaterial.GetTexture("_GroveDepth");
            var roots = new System.Collections.Generic.List<Cell>();
            int shortTrees = 0, highTrees = 0;
            var before = depth.GetPixels32();
            var exposed = sky.sprite.texture.GetPixels32();
            for (int slot = 0; slot < before.Length; slot++)
            {
                int x = slot % Zone.Width, y = Zone.Height - 1 - slot / Zone.Width;
                var surface = env.GroveAt(zone, y * Zone.Width + x, slot);
                var code = before[slot].a;
                if (exposed[slot].a == 0 || zone.GetCell(x,y,WalkLevel.Upper) != null ||
                    surface is not (GroveSurface.Tree or GroveSurface.Crown or GroveSurface.Elder))
                {
                    Assert.Less(code, 224, $"No live root at {x},{y}");
                    continue;
                }
                if (surface == GroveSurface.Elder) Assert.AreEqual(255, code);
                else
                {
                    Assert.AreEqual(env.GroveTreeProfile(slot), code);
                    if (surface == GroveSurface.Tree)
                    {
                        Assert.That((int)code, Is.InRange(224,238));
                        shortTrees++;
                    }
                    else
                    {
                        Assert.That((int)code, Is.InRange(240,254));
                        highTrees++;
                    }
                }
                roots.Add(zone.GetCell(x,y));
            }
            Assert.Positive(shortTrees);
            Assert.Positive(highTrees);
            foreach (var cell in roots)
            {
                cell.IsVisible = false;
                paint.Dirty(cell.X,cell.Y);
            }
            paint.Step();
            foreach (var sample in depth.GetPixels32())
                Assert.Less(sample.a, 224, "A remembered tree cannot cast a live shadow");
            foreach (var cell in roots)
            {
                cell.IsVisible = true;
                paint.Dirty(cell.X,cell.Y);
            }
            paint.Step();
            CollectionAssert.AreEqual(before, depth.GetPixels32());
        }

        [Test]
        public void GroveWindFirstPoolSharesTheWalkingPageBeforeTheFirstRepaint()
        {
            var prior = TurnManager.Active;
            try
            {
                using var paint = SecondWalk("Overworld.0.5.0");
                var clock = new TurnManager();
                var ticks = typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                ticks.SetValue(clock, 3010);
                paint.Step();
                const int x = 38, y = 4;
                Assert.AreEqual("BrinePool",zone.GetCell(x,y).GetTopVisibleObject()?.BlueprintName);
                var pool = paint.GroundAt(x,y);
                var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                var relief = (PeatWorksRelief)Read(env, "_peatWorks");
                Assert.True(relief.WalkingPage);
                Assert.True(((PeatWorksPalette)Read(relief, "atlas")).MutablePage(pool.sprite.texture));
                SameAfterRepaint(paint,x,y);
                ticks.SetValue(clock, 920);
                paint.Step();
                Assert.AreSame(pool,paint.GroundAt(x,y));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        [Test]
        public void GroveWindUsesOneLiveOrchardPatchThroughDuskAndSightLoss()
        {
            var prior = TurnManager.Active;
            try
            {
                using var paint = SecondWalk("Overworld.6.2.0");
                var clock = new TurnManager();
                var ticks = typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                ticks.SetValue(clock, 11020);
                paint.Step();
                const int x = 41, y = 19;
                var tree = zone.GetCell(x,y).GetTopVisibleObject();
                Assert.AreEqual("Tree",tree?.BlueprintName);
                Assert.True(tree.HasPart<FruitingBoughPart>());
                Assert.AreEqual(11020,WorldClock.CurrentTick);
                Assert.AreSame(zone,manager.ActiveZone);
                var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                var wind = (Color32[])Read(env, "windArt");
                void Check(bool present)
                {
                    for (int i = 0; i < 9; i++)
                    {
                        int u = x-1+i%3, v = y-1+i/3;
                        var ground = paint.GroundAt(u,v);
                        byte mask = wind[(Zone.Height-1-v)*Zone.Width+u].r;
                        if (present)
                        {
                            Assert.AreEqual(PeatWorksPalette.Dapple+PeatWorksPalette.LeafStride+i, NativeIndex(ground),
                                $"Ground at {u},{v}, tick {WorldClock.CurrentTick}, mask {mask}, status {zone.TileState.Get(u,v)?.IsEmpty}");
                            Assert.AreEqual(i, ((GroveDappleTile)ground).Slice);
                            Assert.AreEqual(18+i, mask);
                        }
                        else
                        {
                            Assert.False(ground is GroveDappleTile, $"Hidden root at {u},{v}");
                            Assert.False(mask is >= 18 and <= 26);
                        }
                    }
                }
                Check(true);
                Assert.False(paint.At(x,y) is SeasonalStandTile);
                Assert.False(paint.BranchAt(x,y-1) is SeasonalStandTile);
                var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
                var actors = new GameObject("Under the bower").AddComponent<AnimatedEntityRenderer>();
                try
                {
                    actors.Init(null, paint.Renderer.BgTilemap);
                    actors.SetFlatPixelMode(true);
                    actors.SetZone(zone);
                    air.GroveActors = actors;
                    air.Present(zone, 11020, 1, true);
                    var body = (Material)Read(air, "groveBody");
                    Assert.NotNull(env.GroveBowers);
                    Assert.AreSame(env.GroveBowers, body.GetTexture("_Bowers"));
                    var sky = (Texture2D)body.GetTexture("_Exposure");
                    Assert.Zero(sky.GetPixel(x, Zone.Height-1-y).a, "Still sheltered from the sky");
                }
                finally
                {
                    air.GroveActors = null;
                    Object.DestroyImmediate(actors.gameObject);
                }
                ticks.SetValue(clock, 11060);
                paint.Step();
                Check(true);
                SameAfterRepaint(paint,x,y);
                zone.GetCell(x,y).IsVisible = false;
                paint.Dirty(x,y);
                paint.Step();
                Check(false);
                zone.GetCell(x,y).IsVisible = true;
                paint.Dirty(x,y);
                paint.Step();
                Check(true);
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior); }
        }

        [Test]
        public void GroveWindFollowsTheLeavesAcrossRainAndDirectionChangesWithoutRepainting()
        {
            using var paint = SecondWalk("Overworld.7.3.0");
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
            var sky = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>().sharedMaterial;
            air.Present(zone, 3010, 1, true);
            var depth = sky.GetTexture("_GroveDepth");
            var profiles = sky.GetTexture("_TreeProfiles");
            Assert.IsNotNull(profiles);
            var uploads = depth.updateCount;
            var atlasUploads = profiles.updateCount;
            var writes = EnvironmentSpriteRenderer.Perf.TilemapWrites;
            Vector4 Wind(float time)
            {
                air.Present(zone, 3010, time, false);
                var observed = sky.GetVector("_TreeWind");
                Assert.AreEqual(env.WindAt(sky.GetFloat("_Seconds")), observed);
                return observed;
            }
            env.ObserveWind(zone, Vector2.right, false, 41, 2);
            float dry = Wind(4).z;
            Assert.Greater(dry, 0);
            env.ObserveWind(zone, Vector2.right, true, 41, 4);
            float middle = Wind(4.6f).z;
            float wet = Wind(6).z;
            Assert.Greater(wet, middle);
            Assert.Greater(middle, dry);
            env.ObserveWind(zone, Vector2.left, true, 41, 6);
            Assert.Less(Wind(6.6f).z, .05f);
            Assert.Less(Wind(8).x, 0);
            Assert.AreSame(profiles, sky.GetTexture("_TreeProfiles"));
            Assert.AreEqual(uploads, depth.updateCount);
            Assert.AreEqual(atlasUploads, profiles.updateCount);
            Assert.AreEqual(writes, EnvironmentSpriteRenderer.Perf.TilemapWrites);
        }

        [Test]
        public void GroveDepthStopsBankMistAtHiddenGroundAndExcludesSpans()
        {
            zone = Attach("Overworld.0.8.0");
            Add("Grass");
            zone.TileState.WriteCoating(X, Y, "water", ZoneTileState.Permanent);
            using var paint = new Paint(world, zone);
            paint.Renderer.BgTilemap.gameObject.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>();
            paint.Step();
            var air = (RegionalAtmosphere)Read(paint.Renderer, "_atmosphere");
            var sky = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var depth = (Texture2D)sky.sharedMaterial.GetTexture("_GroveDepth");
            Color32 At(int dx) => depth.GetPixel(X + dx, Zone.Height - 1 - Y);
            Assert.Greater(At(0).b, At(1).b);
            Assert.Greater(At(1).b, At(2).b);
            zone.GetCell(X + 1, Y).IsInterior = true;
            air.Present(zone, 3010, 2, true);
            Assert.AreEqual(default(Color32), At(1));
            Assert.Greater(At(-1).b, At(-2).b);
            var span = new UpperLevelLayout();
            Assert.True(span.TryAddSurface(X, Y, UpperSupport.Span));
            Assert.True(zone.TryInstallUpperLevel(span));
            var top = zone.GetCell(X, Y, WalkLevel.Upper);
            top.IsVisible = top.Explored = true;
            air.Present(zone, 3010, 2, true);
            Assert.AreEqual(default(Color32), At(0));
            Assert.AreEqual(At(-2).b, At(-1).b);
        }
    }
}
