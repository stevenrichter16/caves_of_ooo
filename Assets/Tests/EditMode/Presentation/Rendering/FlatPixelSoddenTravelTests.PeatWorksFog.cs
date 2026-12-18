using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        static SpriteRenderer Mist(Paint paint)
        {
            var sheet = paint.Renderer.transform.parent.Find("Peat Works fog");
            Assert.NotNull(sheet, "Missing fog in the Peat Works");
            return sheet.GetComponent<SpriteRenderer>();
        }

        static Color[] FogCell(Paint paint, int x = X, int y = Y)
            => Mist(paint).sprite.texture.GetPixels(x*16,(Zone.Height-1-y)*24,16,24);

        [Test] public void GroveMistRemembersOnlySeenGroundOnContinue()
        {
            const string woods="Overworld.1.1.0";
            zone=Attach(woods);
            Add("Grass");var oak=Add("Tree");
            Color[] memory;
            using(var paint=new Paint(world,zone))
            {
                paint.Step();
                zone.GetCell(X,Y).IsVisible=false;
                paint.Dirty(X,Y);paint.Step();
                memory=FogCell(paint);
                Assert.True(zone.RemoveEntity(oak));
            }
            var state=GameSessionState.Capture("grove","test",manager,null,null);
            using var stream=new System.IO.MemoryStream();
            state.Save(new SaveWriter(stream));stream.Position=0;
            var loaded=GameSessionState.Load(new SaveReader(stream,content.Factory));
            zone=loaded.ZoneManager.CachedZones[woods];
            using var fresh=new FlatPixelGreyboxCatalog();
            using var again=new Paint(fresh,zone);again.Step();
            CollectionAssert.AreEqual(memory,FogCell(again));
            Assert.IsNull(again.At(X,Y));
        }

        [Test] public void GroveMistReleasesTheOverhangWithItsTrunk()
        {
            zone=Attach("Overworld.1.1.0");
            Add("Grass");Add("Grass",X,Y-1);
            var trunk=Add("Tree");
            using var paint=new Paint(world,zone);paint.Step();
            var crown=paint.DecorationAt(X,Y-1);
            Assert.True(PeatArt(crown));
            var cell=zone.GetCell(X,Y);
            cell.IsVisible=false;paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y-1));
            cell.IsVisible=true;paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(crown,paint.DecorationAt(X,Y-1));
            var snake=Add("SariSnake",X,Y-1);paint.Dirty(X,Y-1);paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y-1));Assert.NotNull(paint.At(X,Y-1));
            Assert.True(zone.RemoveEntity(snake));paint.Dirty(X,Y-1);paint.Step();
            Assert.AreSame(crown,paint.DecorationAt(X,Y-1));
            Assert.True(zone.RemoveEntity(trunk));paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y-1));
        }

        [Test] public void GroveMistNeverReportsAFellingOutsideSight()
        {
            zone=Attach("Overworld.1.1.0");
            Add("Grass");var oak=Add("Tree");
            using var paint=new Paint(world,zone);paint.Step();
            var item=paint.At(X,Y);Assert.NotNull(item);
            var c=zone.GetCell(X,Y);
            c.IsVisible=false;paint.Dirty(X,Y);paint.Step();
            var memory=FogCell(paint);
            Assert.True(zone.RemoveEntity(oak));paint.Dirty(X,Y);paint.Step();
            CollectionAssert.AreEqual(memory,FogCell(paint));
            Assert.AreNotSame(item,paint.At(X,Y));
            c.IsVisible=true;paint.Dirty(X,Y);paint.Step();
            CollectionAssert.AreNotEqual(memory,FogCell(paint));
            Assert.AreNotSame(item,paint.At(X,Y));
        }

        [TestCase("Duckboard")]
        [TestCase("PeatBank")]
        [TestCase("MirePool")]
        public void PeatFogRemembersOnlyObservedTerrainUntilSeenAgain(string bp)
        {
            PeatHome();
            Add("Grass");
            var cell = zone.GetCell(X,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            cell.IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            var grass = FogCell(paint);
            var feature = Add(bp);
            paint.Renderer.MarkDirty(); paint.Step();
            CollectionAssert.AreEqual(grass,FogCell(paint), "Unseen addition");
            cell.IsVisible = true;
            paint.Dirty(X,Y); paint.Step();
            cell.IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            var remembered = FogCell(paint);
            CollectionAssert.AreNotEqual(grass,remembered);
            Assert.True(zone.RemoveEntity(feature));
            Add("MawToad"); Add("Rock"); zone.TileState.AddHeat(X,Y,4);
            paint.Dirty(X,Y); paint.Step();
            CollectionAssert.AreEqual(remembered,FogCell(paint), "Unseen removal, actor, loot or heat");
            Assert.IsNull(paint.Mark);
            paint.Renderer.MarkDirty(); paint.Step();
            CollectionAssert.AreEqual(remembered,FogCell(paint));
            cell.IsVisible = true;
            paint.Dirty(X,Y); paint.Step();
            Assert.True(System.Array.TrueForAll(FogCell(paint), pixel => pixel.a == 0));
        }

        [Test] public void PeatFogUnknownIsOpaqueAndIgnoresPreviousSightings()
        {
            PeatHome();
            Add("Grass"); var boards = Add("Duckboard");
            var cell = zone.GetCell(X,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            cell.IsVisible = cell.Explored = false;
            paint.Dirty(X,Y); paint.Step();
            var empty = FogCell(paint);
            Assert.True(System.Array.TrueForAll(empty, pixel => pixel.a == 1));
            zone.RemoveEntity(boards); var pool = Add("MirePool");
            paint.Renderer.MarkDirty(); paint.Step();
            CollectionAssert.AreEqual(empty,FogCell(paint));
            cell.Explored = true;
            paint.Dirty(X,Y); paint.Step();
            var unrecorded = FogCell(paint);
            Assert.True(zone.RemoveEntity(pool));
            paint.Dirty(X,Y); paint.Step();
            CollectionAssert.AreEqual(unrecorded,FogCell(paint));
            CollectionAssert.AreNotEqual(empty,unrecorded);
        }

        [TestCase("MirePool"), TestCase("Duckboard")]
        public void PeatFogJoinsOldAndNewSightingsWithoutReadingHiddenChanges(string bp)
        {
            PeatHome();
            Add(bp); var east = Add(bp,X+1,Y);
            var here = zone.GetCell(X,Y);
            var next = zone.GetCell(X+1,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            here.IsVisible = next.IsVisible = false;
            paint.Renderer.MarkDirty(); paint.Step();
            var together = FogCell(paint);

            // Walk away one tile at a time. The last live tile has a capped
            // end, but both cells were observed as part of the same feature.
            here.IsVisible = true;
            paint.Dirty(X,Y); paint.Step();
            here.IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            CollectionAssert.AreEqual(together,FogCell(paint));
            Assert.True(zone.RemoveEntity(east));
            paint.Dirty(X+1,Y); paint.Step();
            CollectionAssert.AreEqual(together,FogCell(paint));

            next.IsVisible = true;
            paint.Dirty(X+1,Y); paint.Step();
            next.IsVisible = false;
            paint.Dirty(X+1,Y); paint.Step();
            CollectionAssert.AreNotEqual(together,FogCell(paint));
        }

        [TestCase(SoddenDistrictPlan.WorksZoneID)]
        [TestCase(Crossing)]
        [TestCase(SoddenDistrictPlan.StopZoneID)]
        [TestCase(Quay)]
        public void PeatFogSaveRecallsASeenWalkwayEvenAfterHiddenRemoval(string district)
        {
            zone = Attach(district);
            Add(district==Quay ? "Floor" : "Grass");
            var board = Add("Duckboard");
            Color[] before;
            using (var paint = new Paint(world,zone))
            {
                paint.Step();
                zone.GetCell(X,Y).IsVisible = false;
                paint.Dirty(X,Y); paint.Step();
                Assert.True(zone.RemoveEntity(board));
                before = FogCell(paint);
            }
            var state = GameSessionState.Capture("remembered-boards","test",manager,null,null);
            using var stream = new System.IO.MemoryStream();
            state.Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream,content.Factory));
            zone = loaded.ZoneManager.CachedZones[district];
            world = new FlatPixelGreyboxCatalog();
            using var again = new Paint(world,zone);
            again.Step();
            CollectionAssert.AreEqual(before,FogCell(again));
            zone.GetCell(X,Y).IsVisible = true;
            again.Dirty(X,Y); again.Step();
            zone.GetCell(X,Y).IsVisible = false;
            again.Dirty(X,Y); again.Step();
            CollectionAssert.AreNotEqual(before,FogCell(again));
        }

        [TestCase("StoneWall"), TestCase("StoneFloor")]
        public void PeatFogPreservesLegacyMasonryWithoutConsultingHiddenUpdates(string bp)
        {
            PeatHome();
            var stone = Add(bp);
            zone.GetCell(X,Y).IsVisible = false;
            using var paint = new Paint(world,zone);
            paint.Step();
            var legacy = FogCell(paint);
            Assert.True(zone.RemoveEntity(stone));
            paint.Renderer.MarkDirty(); paint.Step();
            CollectionAssert.AreEqual(legacy,FogCell(paint));
            zone.GetCell(X,Y).IsVisible = true;
            paint.Dirty(X,Y); paint.Step();
            zone.GetCell(X,Y).IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            CollectionAssert.AreNotEqual(legacy,FogCell(paint));
        }

        [Test] public void PeatFogDoesNotFollowThePlayerOrCarryBetweenWorlds()
        {
            PeatHome();
            Add("Grass"); Add("Duckboard");
            using var paint = new Paint(world,zone);
            paint.Step();
            zone.GetCell(X,Y).IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            var first = FogCell(paint);
            var sheet = Mist(paint);
            zone = Attach(Crossing);
            zone.GetCell(X,Y).IsVisible = false;
            paint.Renderer.SetZone(zone);
            paint.Step();
            Assert.True(sheet.enabled);
            CollectionAssert.AreNotEqual(first,FogCell(paint));
            zone=Attach("Overworld.10.10.0"); // Leave both regional fog renderers.
            paint.Renderer.SetZone(zone);
            paint.Step();
            Assert.False(sheet.enabled);
            PeatHome();
            Add("Grass"); Add("Duckboard");
            zone.GetCell(X,Y).IsVisible = false;
            paint.Renderer.SetZone(zone);
            paint.Step();
            Assert.True(sheet.enabled);
            CollectionAssert.AreNotEqual(first,FogCell(paint));
        }

        [Test] public void PeatFogSoftensOnlyTheVisibleRimAndClearsForMenus()
        {
            PeatHome();
            Add("Grass"); Add("Grass", X+1,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var sheet = Mist(paint);
            var cell = zone.GetCell(X+1,Y);
            cell.Explored = cell.IsVisible = false;
            paint.Dirty(X+1,Y); paint.Step();
            var fringe = FogCell(paint);
            Assert.Greater(fringe[12*16+15].a, fringe[12*16].a);
            Assert.Less(fringe[12*16+15].a, .8f);
            Assert.Zero(fringe[12*16].a);
            paint.Renderer.MarkDirty(); paint.Step();
            CollectionAssert.AreEqual(fringe,FogCell(paint));
            paint.Renderer.Paused = true;
            Assert.False(sheet.enabled);
            paint.Renderer.Paused = false;
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.True(sheet.enabled);
            cell.IsVisible = cell.Explored = true;
            paint.Dirty(X+1,Y); paint.Step();
            Assert.True(System.Array.TrueForAll(FogCell(paint), p => p.a == 0));
        }
    }
}
