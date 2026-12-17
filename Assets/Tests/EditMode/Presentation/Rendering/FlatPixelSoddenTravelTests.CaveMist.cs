using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        static SpriteRenderer CaveMist(Paint paint)
        {
            var layer=paint.Renderer.transform.parent.Find("Cave fog");
            Assert.NotNull(layer,"Missing shared fog on the cave grid");
            var mist=layer.GetComponent<SpriteRenderer>();
            Assert.True(mist.enabled);
            return mist;
        }

        static Color[] CavePixels(Paint paint) =>
            CaveMist(paint).sprite.texture.GetPixels(X*16,(Zone.Height-1-Y)*24,16,24);

        [TestCase(false)] [TestCase(true)]
        public void CaveMistAndSurfaceSkipUnchangedUploads(bool surface)
        {
            if (surface) { PeatHome(); Add("Grass"); }
            else { UnderWoodland(); Basin(); }
            using var paint=new Paint(world,zone);
            paint.Step();
            long frames=EnvironmentSpriteRenderer.Perf.Frames;
            long uploads=EnvironmentSpriteRenderer.Perf.FogUploads;
            long cells=EnvironmentSpriteRenderer.Perf.FogCells;
            paint.Step();
            Assert.AreEqual(frames,EnvironmentSpriteRenderer.Perf.Frames,"Idle");
            paint.Dirty(X,Y); paint.Step();
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.AreEqual(cells,EnvironmentSpriteRenderer.Perf.FogCells,"Unchanged fog");
            Assert.AreEqual(uploads,EnvironmentSpriteRenderer.Perf.FogUploads);
            long resolved=EnvironmentSpriteRenderer.Perf.CellsResolved;
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreEqual(uploads+1,EnvironmentSpriteRenderer.Perf.FogUploads);
            Assert.AreEqual(9,EnvironmentSpriteRenderer.Perf.FogCells-cells);
            Assert.That(EnvironmentSpriteRenderer.Perf.CellsResolved-resolved,Is.InRange(9L,12L));
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)]
        [TestCase(9)] [TestCase(10)] [TestCase(11)] [TestCase(15)]
        public void CaveMistUsesTheSurfaceEdgeAndHidesUnexploredCells(int depth)
        {
            UnderWoodland();
            zone=Attach("Overworld.16.5."+depth);
            var cell=zone.GetCell(X,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(System.Array.TrueForAll(CavePixels(paint),p=>p.a==0));
            cell.IsVisible=cell.Explored=false;
            paint.Dirty(X,Y); paint.Step();
            var unknown=CavePixels(paint);
            Assert.True(System.Array.TrueForAll(unknown,p=>p.a==1));
            var edge=CaveMist(paint).sprite.texture.GetPixels((X+1)*16,(Zone.Height-1-Y)*24,16,24);
            Assert.Greater(edge[12*16].a,edge[12*16+7].a);
            Assert.Less(edge[12*16].a,1);
            Add("SandstoneWall"); zone.TileState.AddCharge(X,Y,3);
            paint.Renderer.MarkDirty(); paint.Step();
            CollectionAssert.AreEqual(unknown,CavePixels(paint));
            cell.Explored=true;
            paint.Dirty(X,Y); paint.Step();
            CollectionAssert.AreNotEqual(unknown,CavePixels(paint));
            Assert.True(System.Array.TrueForAll(CavePixels(paint),p=>p.a==1));
        }

        [Test] public void CaveMistAndSurfaceMistNeverCoverEachOther()
        {
            UnderWoodland();
            Basin();
            using var paint=new Paint(world,zone);
            paint.Step();
            var cave=CaveMist(paint);
            paint.Renderer.Paused=true;
            Assert.False(cave.enabled);
            paint.Renderer.Paused=false;
            paint.Renderer.MarkDirty();paint.Step();
            Assert.True(cave.enabled);
            PeatHome();
            Add("Grass");
            paint.Renderer.SetZone(zone); paint.Step();
            var peat=Mist(paint);
            Assert.True(peat.enabled);
            Assert.False(cave.enabled);
            UnderWoodland();
            paint.Renderer.SetZone(zone); paint.Step();
            Assert.False(peat.enabled);
            Assert.True(cave.enabled);
            zone=Attach("Overworld.10.10.0"); // Leave both regional fog renderers.
            paint.Renderer.SetZone(zone); paint.Step();
            Assert.False(peat.enabled || cave.enabled);
        }

        [Test] public void CaveMistDoesNotTrackHiddenBreaksOrPoolVolumes()
        {
            UnderWoodland();
            var wall=Add("SandstoneWall");
            var cell=zone.GetCell(X,Y);
            using var paint=new Paint(world,zone);
            Color[] ObserveThenLeave()
            {
                cell.IsVisible=true;
                paint.Dirty(X,Y);paint.Step();
                cell.IsVisible=false;
                paint.Dirty(X,Y);paint.Step();
                return CavePixels(paint);
            }
            var stone=ObserveThenLeave();
            zone.RemoveEntity(wall);
            var pool=Basin();
            paint.Renderer.MarkDirty();paint.Step();
            CollectionAssert.AreEqual(stone,CavePixels(paint));
            var shore=ObserveThenLeave();
            CollectionAssert.AreNotEqual(stone,shore);
            pool.GetPart<LiquidPoolPart>().Volume=0;
            Add("MawToad");Add("Dagger");zone.TileState.AddHeat(X,Y,3);
            paint.Renderer.MarkDirty();paint.Step();
            CollectionAssert.AreEqual(shore,CavePixels(paint));
            Assert.IsNull(paint.Mark);
            cell.Explored=false;
            paint.Dirty(X,Y);paint.Step();
            CollectionAssert.AreNotEqual(shore,CavePixels(paint));
        }

        [Test] public void CaveMistSavesSeparateLandmarksWithoutLiveDetail()
        {
            UnderWoodland();
            var field=typeof(Zone).GetField("LastSeenTerrain",I);
            var type=typeof(Zone).Assembly.GetType("CavesOfOoo.Core.PeatWorksMap");
            var ids=new[]{"Overworld.16.5.1","Overworld.16.5.2","Overworld.16.5.3"};
            for(int i=0;i<ids.Length;i++)
            {
                zone=Attach(ids[i]);
                if(i==0) Basin();
                else Add(i==1?"SandstoneWall":"LimestoneFloor");
                using var paint=new Paint(world,zone);
                paint.Step();
                zone.GetCell(X,Y).IsVisible=false;
            }
            var saved=(Entity)type.GetMethod("BindForSave",Static).Invoke(null,new object[]{manager,null});
            Assert.NotNull(saved);
            foreach(var id in ids) field.SetValue(manager.CachedZones[id],null);
            var restore=type.GetMethod("Restore",Static);
            restore.Invoke(null,new object[]{manager,saved});
            for(int i=0;i<ids.Length;i++)
            {
                var memory=(System.Array)field.GetValue(manager.CachedZones[ids[i]]);
                Assert.NotNull(memory,ids[i]);
                Assert.AreEqual(new[]{"CaveBasin","StoneWall","StoneFloor"}[i],memory.GetValue(Y*Zone.Width+X).ToString());
                field.SetValue(manager.CachedZones[ids[i]],null);
            }
            saved.Properties["Cave.SeenTerrain.v1."+ids[0]]=new string('?',2668);
            restore.Invoke(null,new object[]{manager,saved});
            Assert.IsNull(field.GetValue(manager.CachedZones[ids[0]]));
            Assert.NotNull(field.GetValue(manager.CachedZones[ids[1]]));
        }
    }
}
