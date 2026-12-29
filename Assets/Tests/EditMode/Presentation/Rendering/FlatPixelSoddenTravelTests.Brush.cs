using System.Linq;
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
        public void BrushStepsPartOnlyTheCrossedGrassAndRespectTheDirectionOfTravel()
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass",X+1,Y+1);
            Add("Grass",X+1,Y);
            Add("Grass");
            var walker = Add("Player",X+1,Y+1);
            using var paint = new Paint(world,zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            Assert.True(MovementSystem.TryMove(walker,zone,-1,-1));
            env.TerrainStep(walker,zone,X+1,Y+1,X,Y);
            paint.Dirty(X+1,Y+1);
            paint.Dirty(X,Y);
            paint.Step();
            int row = Zone.Height-1-Y;
            var mat = ground.sharedMaterial;
            var brush = (Texture2D)mat.GetTexture("_Brush");
            var art = (Texture2D)mat.GetTexture("_Plants");
            Assert.AreEqual(1,((Color32)art.GetPixel(X,row)).r);
            var hit = brush.GetPixel(X,row);
            Assert.AreEqual(-1,hit.r);
            Assert.AreEqual(1,hit.g);
            Assert.AreEqual(1,hit.b);
            Assert.That(brush.GetPixel(X+1,row-1).b,Is.InRange(.01f,.99f));
            Assert.Zero(brush.GetPixel(X+1,row).b);
            Assert.Zero(mat.GetFloat("_StepCount"));
        }

        [Test]
        public void BrushStepsKeepTheBendThroughFastStepsAndReversals()
        {
            zone = Attach("Overworld.11.3.0");
            for (int x = X-1; x <= X+1; x++) Add("Grass",x,Y);
            var walker = Add("Player",X-1,Y);
            using var paint = new Paint(world,zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            void Pass(int x, int dx)
            {
                Assert.True(zone.MoveEntity(walker,x+dx,Y));
                env.TerrainStep(walker,zone,x,Y,x+dx,Y);
                paint.Dirty(x,Y);
                paint.Dirty(x+dx,Y);
                paint.Step();
            }
            Pass(X-1,1);
            var contacts = (Texture2D)ground.sharedMaterial.GetTexture("_Brush");
            int row = Zone.Height-1-Y;
            var first = contacts.GetPixel(X,row);
            Assert.Greater(first.a,contacts.GetPixel(X-1,row).a);
            Pass(X,1);
            Assert.AreEqual(first,contacts.GetPixel(X,row));
            Pass(X+1,-1);
            Assert.AreEqual(-1,contacts.GetPixel(X,row).r);
            Assert.AreEqual(first,contacts.GetPixel(X,row+2*Zone.Height));
            env.HideWind();
            Assert.Zero(contacts.GetPixel(X,row+2*Zone.Height).b);
        }

        [Test]
        public void BrushStepsReleaseAPlantAlreadyCoveredAtFirstPaint()
        {
            zone = Attach("Overworld.11.3.0");
            var bush = Add("Bush");
            var walker = Add("Player");
            Add("Grass",X+1,Y);
            using var paint = new Paint(world,zone);
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            Assert.True(zone.MoveEntity(walker,X+1,Y));
            env.TerrainStep(walker,zone,X,Y,X+1,Y);
            paint.Dirty(X,Y);
            paint.Dirty(X+1,Y);
            paint.Step();
            Assert.AreSame(bush,View().Owner);
            var mat = paint.Renderer.transform.parent.Find("EnvironmentSpriteTilemap").GetComponent<TilemapRenderer>().sharedMaterial;
            var contacts = (Texture2D)mat.GetTexture("_Brush");
            Assert.That(contacts.GetPixel(X,Zone.Height-1-Y).b,Is.InRange(.01f,.99f));
        }

        [TestCase("Player", "Bush", 4, 1f)]
        [TestCase("PetDog", "Bush", 4, .69f)]
        [TestCase("Shambler", "Reeds", 3, 1f)]
        public void BrushStepsKeepTheLivePlantBehindTheWalker(string blueprint, string plant, int kind, float weight)
        {
            if (plant == "Bush") zone = Attach("Overworld.11.3.0");
            for (int x = X-1; x <= X+1; x++) Add("Grass", x, Y);
            var stem = Add(plant);
            var walker = Add(blueprint, X-1, Y);
            using var paint = new Paint(world, zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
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
                var pos = new Vector3Int(X, Zone.Height-1-Y, 0);
                var tile = paint.At(X,Y);
                Assert.NotNull(tile);
                Assert.AreSame(stem, View().Owner);
                Assert.True(MovementSystem.TryMove(walker, zone, 1, 0));
                paint.Step();
                Assert.AreSame(walker, View().Owner);
                var layer = paint.Renderer.transform.parent.Find("Undergrowth").GetComponent<Tilemap>();
                Assert.AreSame(tile, layer.GetTile(pos));
                var tips = paint.Renderer.transform.parent.Find("Low leaf tips").GetComponent<Tilemap>();
                Assert.AreSame(tile,tips.GetTile(pos));
                var near = tips.GetComponent<TilemapRenderer>();
                Assert.Greater(near.sortingOrder,AnimatedEntityRenderer.BodySortingOrder);
                Assert.AreEqual(1,near.sharedMaterial.GetFloat("_NearLeaves"));
                var mat = layer.GetComponent<TilemapRenderer>().sharedMaterial;
                var art = (Texture2D)mat.GetTexture("_Plants");
                Assert.AreEqual(kind+10, ((Color32)art.GetPixel(pos.x,pos.y)).g);
                var brush = (Texture2D)mat.GetTexture("_Brush");
                var hit = brush.GetPixel(pos.x,pos.y);
                Assert.AreEqual(1,hit.r);
                Assert.Zero(hit.g);
                Assert.AreEqual(weight,hit.b,.001f);
                Assert.Zero(brush.GetPixel(pos.x,pos.y+Zone.Height).b);
                Assert.AreSame(brush,ground.sharedMaterial.GetTexture("_Brush"));
                Assert.AreSame(brush,near.sharedMaterial.GetTexture("_Brush"));
                var tick = WorldClock.CurrentTick;
                long writes = EnvironmentSpriteRenderer.Perf.TilemapWrites;
                var uploads = brush.updateCount;
                env.WindFrame(hit.a+.15f);
                env.WindFrame(hit.a+1f);
                Assert.AreEqual(hit.a+1f,mat.GetFloat("_Seconds"));
                Assert.AreEqual(hit.a+1f,near.sharedMaterial.GetFloat("_Seconds"));
                Assert.AreEqual(uploads,brush.updateCount);
                Assert.AreEqual(writes,EnvironmentSpriteRenderer.Perf.TilemapWrites);
                Assert.AreEqual(tick,WorldClock.CurrentTick);
                Assert.True(MovementSystem.TryMove(walker,zone,1,0));
                paint.Step();
                Assert.IsNull(layer.GetTile(pos));
                Assert.AreSame(tile,paint.At(X,Y));
                Assert.AreEqual(kind,((Color32)art.GetPixel(pos.x,pos.y)).g);
            }
            finally { typeof(AnimatedEntityRenderer).GetMethod("OnDestroy", I).Invoke(actors,null); }
        }

        [Test]
        public void BrushStepsAtHoneyBankStayOnTheTerrace()
        {
            zone = manager.GetZone("Overworld.11.2.0");
            manager.SetActiveZone(zone);
            Reveal(zone);
            foreach (var pair in zone.UpperLayout.Supports)
            {
                var upper = zone.GetCell(pair.Key.x,pair.Key.y,WalkLevel.Upper);
                if (upper != null) upper.Explored = upper.IsVisible = true;
            }
            var player = content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,23,9,WalkLevel.Upper));
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var upperObjects = paint.Renderer.transform.parent.Find("Upper occupants").GetComponent<Tilemap>();
            var pos = new Vector3Int(24,Zone.Height-1-9,0);
            var berry = upperObjects.GetTile(pos);
            Assert.NotNull(berry);
            Assert.True(MovementSystem.TryMove(player,zone,1,0));
            env.TerrainStep(player,zone,23,9,24,9);
            paint.Step();
            var layer = paint.Renderer.transform.parent.Find("Terrace undergrowth").GetComponent<Tilemap>();
            Assert.AreSame(berry,layer.GetTile(pos));
            Assert.AreEqual(upperObjects.transform.localPosition,layer.transform.localPosition);
            var brush = (Texture2D)layer.GetComponent<TilemapRenderer>().sharedMaterial.GetTexture("_Brush");
            Assert.Zero(brush.GetPixel(pos.x,pos.y).b);
            Assert.AreEqual(1,brush.GetPixel(pos.x,pos.y+Zone.Height).b);
            var plant = zone.GetCell(24,9,WalkLevel.Upper).Objects.Single(e => e.BlueprintName == "BerryBush");
            plant.GetPart<HarvestablePart>().Harvested = true;
            paint.Dirty(24,9);
            paint.Step();
            Assert.NotNull(layer.GetTile(pos));
            Assert.AreNotSame(berry,layer.GetTile(pos));
            var tips = paint.Renderer.transform.parent.Find("Terrace leaf tips").GetComponent<Tilemap>();
            Assert.AreEqual(upperObjects.transform.localPosition,tips.transform.localPosition);
            Assert.AreSame(layer.GetTile(pos),tips.GetTile(pos));
        }

        [Test]
        public void BrushStepsDoNotRestoreRemovedBushesOrLeaveMotionAfterHiding()
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass");
            Add("Grass",X,Y-1);
            var bush = Add("Bush");
            var walker = Add("Player",X,Y-1);
            using var paint = new Paint(world, zone);
            var ground = paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            Assert.True(zone.MoveEntity(walker,X,Y));
            env.TerrainStep(walker,zone,X,Y-1,X,Y);
            paint.Dirty(X,Y);
            paint.Dirty(X,Y-1);
            paint.Step();
            var layer = paint.Renderer.transform.parent.Find("Undergrowth").GetComponent<Tilemap>();
            var pos = new Vector3Int(X,Zone.Height-1-Y,0);
            Assert.NotNull(layer.GetTile(pos));
            Assert.True(zone.RemoveEntity(bush));
            paint.Dirty(X,Y);
            paint.Step();
            Assert.IsNull(layer.GetTile(pos));
            var tips = paint.Renderer.transform.parent.Find("Low leaf tips").GetComponent<Tilemap>();
            Assert.IsNull(tips.GetTile(pos));
            var mat = ground.sharedMaterial;
            var brush = (Texture2D)mat.GetTexture("_Brush");
            Assert.AreEqual(-1,brush.GetPixel(X,pos.y).g);
            Assert.AreEqual(1,((Color32)((Texture2D)mat.GetTexture("_Plants")).GetPixel(X,pos.y)).r);
            env.HideWind();
            Assert.False(tips.gameObject.activeSelf);
            env.ObserveWind(zone,Vector2.left,false,65,1);
            Assert.Zero(brush.GetPixel(X,pos.y).b);
        }
    }
}
