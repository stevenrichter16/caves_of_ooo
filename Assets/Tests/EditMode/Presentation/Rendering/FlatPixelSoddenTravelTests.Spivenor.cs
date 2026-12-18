using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        const string SpireSite="Overworld.16.4.0";

        [TestCase("Tree")] [TestCase("Bush")] [TestCase("Player")]
        [TestCase("StairsDown")] [TestCase("SinkholeLip")] [TestCase("Viper")]
        [TestCase("PeatBog")] [TestCase("AcidPool")] [TestCase("Duckboard")]
        [TestCase("VineWall")] [TestCase("Reedfrog")] [TestCase("HollowLog")]
        [TestCase("FallenBeam")] [TestCase("Greatdew")] [TestCase("Sack")]
        public void SpivenorSurfaceKeepsItsOwnGroundAndSubject(string kind)
        {
            zone=Attach(SpireSite);
            Add("Grass");var thing=Add(kind);
            var original=View();
            Assert.AreSame(thing,original.Owner,kind);
            var state=zone.TileState.ToSaveString();
            int version=zone.EntityVersion;
            using var paint=new Paint(world,zone);
            paint.Step();
            var tile=paint.At(X,Y);
            Assert.True(PeatArt(tile),"subject "+kind);
            Assert.True(PeatArt(paint.GroundAt(X,Y)),"base "+kind);
            Assert.AreSame(thing,View().Owner);
            Assert.AreEqual(original.BlocksMovement,View().BlocksMovement);
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            if(kind=="Tree" || kind=="Bush" || kind=="SinkholeLip" || kind=="Viper" || kind=="StairsDown")
            {
                var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                Assert.True(env.TryGetFlatSubjectSprite(zone,thing,X,Y,out var icon,out _),kind);
                Assert.AreSame(tile.sprite,icon);
            }
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(tile,paint.At(X,Y));
        }

        [Test] public void SpivenorCrownFollowsOnlyTheLiveTreeAndYieldsToAnActor()
        {
            zone=Attach(SpireSite);
            for(int x=X-1;x<=X+1;x++)
            for(int y=Y-1;y<=Y;y++) Add("Grass",x,y);
            var tree=Add("Tree");
            using var paint=new Paint(world,zone);
            paint.Step();
            var trunk=paint.At(X,Y);
            var leaves=paint.DecorationAt(X,Y-1);
            Assert.True(PeatArt(trunk) && PeatArt(leaves));
            var visitor=Add("Player",X,Y-1);
            paint.Dirty(X,Y-1);paint.Step();
            Assert.AreEqual(MarshIndex("Traveler"),MarshFrame(paint.At(X,Y-1)));
            Assert.AreNotSame(leaves,paint.DecorationAt(X,Y-1));
            Assert.True(zone.RemoveEntity(visitor));
            paint.Dirty(X,Y-1);paint.Step();
            Assert.AreSame(leaves,paint.DecorationAt(X,Y-1));
            var cell=zone.GetCell(X,Y);
            cell.IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(leaves,paint.DecorationAt(X,Y-1));
            cell.IsVisible=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(leaves,paint.DecorationAt(X,Y-1));
            var full=EnvironmentSpriteRenderer.Perf.FullPasses;
            Assert.True(zone.RemoveEntity(tree));paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(trunk,paint.At(X,Y));
            Assert.AreNotSame(leaves,paint.DecorationAt(X,Y-1));
            Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses);
        }

        [TestCase("Bush")] [TestCase("Tree")] [TestCase("SinkholeLip")]
        public void SpivenorKeepsCustomVisualsAndRevokesStaleSites(string kind)
        {
            zone=Attach(SpireSite);
            Add("Grass");var owner=Add(kind);
            using var paint=new Paint(world,zone);
            paint.Step();
            var frame=paint.At(X,Y);
            Assert.True(PeatArt(frame));
            owner.GetPart<RenderPart>().VisualID="other";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(frame,paint.At(X,Y));
            owner.GetPart<RenderPart>().VisualID=null;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(frame,paint.At(X,Y));
            var poi=manager.WorldMap.GetPOI(16,4);
            poi.Profile="different";
            paint.Renderer.MarkDirty();paint.Step();
            Assert.False(PeatArt(paint.At(X,Y)));
            Assert.False(PeatArt(paint.GroundAt(X,Y)));
            poi.Profile=null;poi.Name="another sinkhole";
            paint.Renderer.MarkDirty();paint.Step();
            Assert.False(PeatArt(paint.At(X,Y)));
        }

        [TestCase("Bush")] [TestCase("Duckboard")] [TestCase("Tree")]
        [TestCase("SinkholeLip")] [TestCase("AcidPool")] [TestCase("Player")]
        public void SpivenorClosesTheTreeCrownWhenSpaceIsOccupied(string kind)
        {
            zone=Attach(SpireSite);
            Add("Grass");Add("Grass",X,Y-1);
            var tree=Add("Tree");
            using var paint=new Paint(world,zone);
            paint.Step();
            var trunk=paint.At(X,Y);
            var leaves=paint.DecorationAt(X,Y-1);
            var other=Add(kind,X,Y-1);
            paint.Dirty(X,Y-1);paint.Step();
            var shortTree=paint.At(X,Y);
            Assert.True(PeatArt(shortTree));
            Assert.AreNotSame(trunk,shortTree);
            Assert.AreNotSame(leaves,paint.DecorationAt(X,Y-1));
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,tree,X,Y,out var icon,out _));
            Assert.AreSame(shortTree.sprite,icon);
            Assert.True(zone.RemoveEntity(other));
            paint.Dirty(X,Y-1);paint.Step();
            Assert.AreSame(trunk,paint.At(X,Y));
            Assert.AreSame(leaves,paint.DecorationAt(X,Y-1));
        }

        [Test] public void SpivenorRefreshRetainsUnchangedLayersAndClearsRemovedOwners()
        {
            zone=Attach(SpireSite);
            Add("Grass");Add("Grass",X,Y-1);
            var tree=Add("Tree");
            using var paint=new Paint(world,zone);
            paint.Step();
            long reused=EnvironmentSpriteRenderer.Perf.ReusedSurfaceTiles;
            var trunk=paint.At(X,Y);
            var leaves=paint.DecorationAt(X,Y-1);
            paint.Dirty(X,Y);paint.Step();
            Assert.GreaterOrEqual(EnvironmentSpriteRenderer.Perf.ReusedSurfaceTiles-reused,2);
            Assert.AreSame(trunk,paint.At(X,Y));
            Assert.AreSame(leaves,paint.DecorationAt(X,Y-1));
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(trunk,paint.At(X,Y));
            Assert.AreNotSame(leaves,paint.DecorationAt(X,Y-1));
        }

        [TestCase(null)] [TestCase("Player")] [TestCase("Duckboard")] [TestCase("SinkholeLip")]
        public void SpivenorBareClearingsGetSoilOnlyWhileVisible(string kind)
        {
            zone=Attach(SpireSite);
            if (kind!=null) Add(kind);
            var cell=zone.GetCell(X,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var dirt=paint.GroundAt(X,Y);
            var background=(Tilemap)Read(paint.Renderer,"_bgTilemap");
            var pos=new Vector3Int(X,Zone.Height-1-Y,0);
            Assert.True(PeatArt(dirt));
            Assert.Greater(background.GetColor(pos).maxColorComponent,.15f);
            cell.IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(dirt,paint.GroundAt(X,Y));
            cell.IsVisible=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(dirt,paint.GroundAt(X,Y));
        }

        [Test] public void SpivenorReleasesTheSecondRowOfATallDeadTree()
        {
            zone=Attach(SpireSite);
            for (int y=Y-2;y<=Y;y++) Add("Grass",X,y);
            using var paint=new Paint(world,zone);
            paint.Step();
            long before=EnvironmentSpriteRenderer.Perf.CellsResolved;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreEqual(9,EnvironmentSpriteRenderer.Perf.CellsResolved-before);
            var tree=Add("DeadTree");
            paint.Dirty(X,Y);paint.Step();
            var leaf=paint.DecorationAt(X,Y-2);
            Assert.True(PeatArt(leaf));
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(leaf,paint.DecorationAt(X,Y-2));
        }

        [Test] public void SpivenorIncrementalRefreshRestoresTheLatestExternalPaint()
        {
            zone=Attach(SpireSite);
            Add("Grass");Add("Tree");
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var main=(Tilemap)Read(env,"_mainTilemap");
            var ground=(Tilemap)Read(env,"_bgTilemap");
            var pos=new Vector3Int(X,Zone.Height-1-Y,0);
            var dirty=new System.Collections.Generic.HashSet<int>{Y*Zone.Width+X};
            var external=ScriptableObject.CreateInstance<Tile>();
            try
            {
                external.flags=TileFlags.None;
                main.SetTile(pos,external);main.SetColor(pos,Color.red);
                ground.SetTile(pos,external);ground.SetColor(pos,Color.green);
                env.PostRender(zone,Zone.Width,Zone.Height,dirty);
                Assert.False(main.HasTile(pos));
                Assert.True(PeatArt(paint.At(X,Y)) && PeatArt(paint.GroundAt(X,Y)));
                env.PostRender(zone,Zone.Width,Zone.Height,dirty);
                env.ReleaseAllClaims();
                Assert.AreSame(external,main.GetTile(pos));
                Assert.AreEqual(Color.red,main.GetColor(pos));
                Assert.AreSame(external,ground.GetTile(pos));
                Assert.AreEqual(Color.green,ground.GetColor(pos));
                Assert.IsNull(paint.At(X,Y));
            }
            finally { Object.DestroyImmediate(external); }
        }

        [Test] public void SpivenorRechecksTheCurrentWorldAfterChangingSites()
        {
            var first=Attach(SpireSite);
            Assert.True(FlatPixelSiteAdmission.IsOrdinarySite(first,BiomeType.Sodden));
            var other=Attach("Overworld.12.3.0");
            Assert.True(FlatPixelSiteAdmission.IsOrdinarySite(other,BiomeType.Spread));
            Assert.False(FlatPixelSiteAdmission.IsOrdinarySite(other,BiomeType.Sodden));
            Assert.True(FlatPixelSiteAdmission.IsOrdinarySite(first,BiomeType.Sodden));
            var current=Attach(SpireSite);
            Assert.False(FlatPixelSiteAdmission.IsOrdinarySite(first,BiomeType.Sodden));
            Assert.True(FlatPixelSiteAdmission.IsOrdinarySite(current,BiomeType.Sodden));
        }

        [Test] public void SpivenorRimBreaksAtUnseenRockAndWinsOverBuriedBoard()
        {
            zone=Attach(SpireSite);
            Add("Grass");Add("Duckboard");var ledge=Add("SinkholeLip");
            var right=Add("SinkholeLip",X+1,Y);
            Add("Grass",X-1,Y);Add("Duckboard",X-1,Y);
            Assert.AreSame(ledge,View().Owner);
            Assert.True(View().BlocksMovement);
            using var paint=new Paint(world,zone);
            paint.Step();
            var joined=paint.At(X,Y);
            Assert.True(PeatArt(joined));Assert.IsNull(paint.DecorationAt(X,Y));
            var single=paint.At(X-1,Y);
            var cell=zone.GetCell(X+1,Y);
            cell.IsVisible=false;
            paint.Dirty(X+1,Y);paint.Step();
            var cap=paint.At(X,Y);Assert.AreNotSame(joined,cap);
            Assert.True(zone.RemoveEntity(right));paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(cap,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(ledge));paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(cap,paint.At(X,Y));
            Assert.AreNotSame(single,paint.At(X-1,Y));
        }

        [TestCase("AcidPool")] [TestCase("Duckboard")]
        public void SpivenorWalkOverRetainsTheRealLayerUnderfoot(string role)
        {
            zone=Attach(SpireSite);
            Add("Grass");Add(role);
            using var paint=new Paint(world,zone);
            paint.Step();
            var open=paint.At(X,Y);
            Assert.True(PeatArt(open));
            var visitor=Add("Player");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(open,paint.DecorationAt(X,Y));
            Assert.AreEqual(MarshIndex("Traveler"),MarshFrame(paint.At(X,Y)));
            Assert.True(zone.RemoveEntity(visitor));paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(open,paint.At(X,Y));
            Assert.AreNotSame(open,paint.DecorationAt(X,Y));
        }
    }
}
