using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelGrovelandsMaterialsTests
    {
        static void LiveGroveMotion(Tile tile, int poses)
        {
            WoodlandSurface(tile);
            var data=new TileAnimationData();
            Assert.True(tile.GetTileAnimationData(Vector3Int.zero,null,ref data));
            Assert.AreEqual(poses,new HashSet<Sprite>(data.animatedSprites).Count);
            foreach(var frame in data.animatedSprites)
                Assert.AreSame(tile.sprite.texture,frame.texture);
        }

        [TestCase(false)] [TestCase(true)]
        public void FormationSearchUncoversTheJoinedRowEvenOnAnEmptyRoll(bool found)
        {
            for(int i=-1;i<=1;i++) { Add("Grass",X+i,Y); Add("CompostRow",X+i,Y); }
            var row=View().Owner;
            var pouch=Add("CompostCache");
            var actor=Add("Player",X,Y-1);
            using var paint=new Paint(world,zone);
            paint.Step();
            var cache=paint.At(X,Y);
            var end=paint.At(X+1,Y);
            WoodlandSurface(cache);
            WoodlandSurface(end);
            var full=EnvironmentSpriteRenderer.Perf.FullPasses;
            Assert.True(Act(pouch,actor,"Harvest",new FixedRoll(found ? 0 : 99)));
            paint.Dirty(X,Y); paint.Step();
            var joined=paint.At(X,Y);
            Assert.AreSame(row,View().Owner);
            Assert.AreNotSame(cache,joined);
            WoodlandSurface(joined);
            Assert.AreSame(end,paint.At(X+1,Y));
            zone.GetCell(X-1,Y).IsVisible=false;
            paint.Dirty(X-1,Y); paint.Step();
            Assert.AreNotSame(joined,paint.At(X,Y),"No thread into fog");
            zone.GetCell(X-1,Y).IsVisible=true;
            paint.Dirty(X-1,Y); paint.Step();
            Assert.AreSame(joined,paint.At(X,Y));
            var traveler=Add("Player");
            traveler.GetPart<RenderPart>().RenderLayer=100;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(traveler,View().Owner);
            Assert.AreNotSame(end,paint.At(X+1,Y));
            Assert.True(zone.RemoveEntity(traveler));
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(end,paint.At(X+1,Y));
            Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses);
        }

        [Test] public void FormationSapTracksLightAndDamageWithoutReplacingTheSource()
        {
            Add("Grass");
            var column=Add("MycelialColumn");
            var light=column.GetPart<LightSourcePart>();
            var hp=column.GetPart<DestructiblePart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            var live=paint.At(X,Y);
            LiveGroveMotion(live,8);
            light.Enabled=false; paint.Dirty(X,Y); paint.Step();
            WoodlandSurface(paint.At(X,Y));
            Assert.AreNotSame(live,paint.At(X,Y));
            Assert.False(light.Enabled);
            light.Enabled=true; paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(live,paint.At(X,Y));
            hp.HP=1; paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(live,paint.At(X,Y));
            Assert.True(View().BlocksMovement);
            Assert.AreEqual(1,hp.HP);
            Assert.AreSame(column,View().Owner);
        }

        [Test] public void FormationLastDrinkKeepsWaterButStopsTheSpring()
        {
            Add("Grass");
            var source=Add("GroveSeep");
            var actor=Add("Player",X-1,Y);
            source.GetPart<LiquidPoolPart>().Volume=1;
            using var paint=new Paint(world,zone);
            paint.Step();
            var wet=paint.At(X,Y);
            LiveGroveMotion(wet,6);
            var bed=paint.GroundAt(X,Y);
            Assert.True(Act(source,actor,"DrawWaterAtWell"));
            paint.Dirty(X,Y); paint.Step();
            var still=paint.At(X,Y);
            WoodlandSurface(still);
            Assert.AreNotSame(wet,still);
            var data=new TileAnimationData();
            Assert.False(still.GetTileAnimationData(Vector3Int.zero,null,ref data));
            Assert.AreSame(bed,paint.GroundAt(X,Y));
            Assert.AreEqual(ZoneTileState.Permanent,zone.TileState.CoatingTurns(X,Y,"water"));
            Assert.IsNull(paint.Mark);
            zone.TileState.WriteCoating(X,Y,"oil",3);
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(still,paint.At(X,Y));
            Assert.NotNull(paint.Mark);
        }

        [TestCase("GroveRedGrowth",false)] [TestCase("WineLeafSundew",false)]
        [TestCase("GroveSign",true)] [TestCase("MycelialColumn",true)]
        public void FormationEdgeBodiesRespectTheCurrentTop(string name,bool solid)
        {
            for(int i=0;i<16;i++) { Add("Grass",X+i,Y); Add(name,X+i,Y); }
            using var paint=new Paint(world,zone);
            paint.Step();
            var forms=new HashSet<Tile>();
            for(int i=0;i<16;i++)
            {
                var tile=paint.At(X+i,Y);
                WoodlandSurface(tile);
                forms.Add(tile);
                Assert.AreEqual(solid,View(X+i,Y).BlocksMovement);
            }
            if(name!="GroveSign") Assert.GreaterOrEqual(forms.Count,3);
            var former=paint.At(X,Y);
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(former,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=true;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(former,paint.At(X,Y));
        }

        [Test] public void FormationHarvestRechecksTheSurfaceWithoutErasingUnchangedGround()
        {
            for(int i=1;i<48;i++) Add("Grass",i,Y);
            var red=Add("GroveRedGrowth");
            using var paint=new Paint(world,zone);
            paint.Step();
            var prior=paint.GroundAt(X-1,Y);
            Assert.NotNull(paint.At(X,Y));
            Assert.True(zone.RemoveEntity(red));
            zone.GetCell(X-1,Y).IsVisible=false;
            EnvironmentSpriteRenderer.Perf.Reset();
            paint.Renderer.MarkDirty("World.Harvest");
            paint.Step();
            Assert.IsNull(paint.At(X,Y));
            Assert.AreNotSame(prior,paint.GroundAt(X-1,Y));
            Assert.GreaterOrEqual(EnvironmentSpriteRenderer.Perf.ReusedSurfaceTiles,44);
            zone.GetCell(X-1,Y).IsVisible=true;
            paint.Renderer.MarkDirty("Unknown");
            paint.Renderer.MarkDirty("World.Harvest");
            paint.Step();
            Assert.AreSame(prior,paint.GroundAt(X-1,Y));
        }

        [TestCase("ChoirwickCrop")] [TestCase("SourmantleCrop")]
        public void FormationCropsHaveThreeDistinctVisibleStagesOnBothSoils(string name)
        {
            Add("Grass");
            var plant=Add(name);
            var crop=plant.GetPart<CropPart>();
            var render=plant.GetPart<RenderPart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            var forms=new HashSet<Tile>();
            for(int i=0;i<3;i++)
            {
                crop.GrowthStage=i;
                render.RenderString=i==0?".":i==1?";":"T";
                crop.MoistureTicks=0;
                paint.Dirty(X,Y); paint.Step();
                var shown=paint.At(X,Y);
                WoodlandSurface(shown);
                Assert.True(forms.Add(shown));
                var dry=paint.GroundAt(X,Y);
                crop.MoistureTicks=5;
                render.BackgroundColor=CropPart.WET_SOIL_BG;
                paint.Dirty(X,Y); paint.Step();
                Assert.AreSame(shown,paint.At(X,Y));
                Assert.AreNotSame(dry,paint.GroundAt(X,Y));
                Assert.AreEqual(5,crop.MoistureTicks);
                render.BackgroundColor="";
            }
            var ripe=paint.At(X,Y);
            render.VisualVariant="foreign";
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(ripe,paint.At(X,Y));
            render.VisualVariant="";
            Assert.True(zone.RemoveEntity(plant));
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
        }

        [Test] public void FormationBeamLeavesNoImageWhenHauled()
        {
            Add("Grass");Add("Grass",X+1,Y);
            var beam=Add("FallenBeam");
            using var paint=new Paint(world,zone);
            paint.Step();
            var carried=paint.At(X,Y);
            WoodlandSurface(carried);
            Assert.True(zone.MoveEntity(beam,X+1,Y));
            paint.Dirty(X,Y); paint.Dirty(X+1,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
            Assert.AreSame(carried,paint.At(X+1,Y));
            Assert.True(View(X+1,Y).BlocksMovement);
        }

        [Test] public void FormationSharedSoilNeverEndsAtTheNextRemnant()
        {
            Add("Grass");
            using var paint=new Paint(world,zone);
            paint.Step();
            var atlas=Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            var art=Read(atlas,"atlas");
            var pixels=(Color32[])Read(art,"endpoints");
            int Number(string key) => (int)art.GetType().GetField(key,S).GetRawConstantValue();
            int width=Number("Width"), count=Number("Count"), columns=Number("Columns");
            int start=Number("RaisedBed"), pocket=Number("Pocket");
            Color32 Edge(int frame,int x,int y) => pixels[(frame/columns*24+23-y)*width+frame%columns*16+x];
            for(int band=0;band<=1;band++)
            for(int y=0;y<24;y++)
            {
                int page=band*count;
                var expected=Edge(start+16+page,15,y);
                if(y>=14 && y<=21) Assert.AreEqual(255,expected.a);
                for(int i=0;i<8;i++)
                {
                    Assert.AreEqual(expected,Edge(start+16+i+page,15,y));
                    Assert.AreEqual(expected,Edge(start+8+i+page,0,y));
                    Assert.Zero(Edge(start+i+page,0,y).a);
                }
                Assert.AreEqual(expected,Edge(pocket+3+page,15,y));
                Assert.AreEqual(expected,Edge(pocket+3+page,0,y));
            }
        }
    }
}
