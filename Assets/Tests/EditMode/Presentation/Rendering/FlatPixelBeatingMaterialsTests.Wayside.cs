using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase("Overworld.18.14.0","Salt")]
        [TestCase("Overworld.16.14.0","Salt")]
        [TestCase("Overworld.17.14.0","Scoured")]
        [TestCase("Overworld.19.14.0","Scoured")]
        [TestCase("Overworld.19.13.0","Plain")]
        [TestCase("Overworld.19.12.0","Plain")]
        public void ExposedSandstoneKeepsTheLocalWearAndOnlyJoinsDisclosedStone(string id,string expected)
        {
            zone=Attach(id);
            var sand=Add("Sand");
            Add("Sand",X+1,Y);
            var wall=Add("SandstoneWall");
            Add("SandstoneWall",X+1,Y);
            using var p=new Paint(world,zone);
            p.Step();
            var relief=Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating");
            var print=(BeatingImprint)Read(relief,"imprint");
            Assert.AreEqual(expected,print.Masonry.ToString());
            var joined=p.At(X,Y);
            Assert.AreEqual("The Beating",joined.sprite.texture.name);
            Assert.AreEqual(new Vector2(16,24),joined.sprite.rect.size);
            zone.GetCell(X+1,Y).IsVisible=false;
            p.Dirty(X+1,Y);p.Step();
            Assert.AreNotSame(joined,p.At(X,Y));
            zone.GetCell(X+1,Y).IsVisible=true;
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(joined,p.At(X,Y));
            // These blueprints tie on the render layer. Replace the
            // substrate in builder order and retain the very same wall.
            Assert.True(zone.RemoveEntity(wall));
            Assert.True(zone.RemoveEntity(sand));
            Add("SandstoneFloor");
            Assert.True(zone.AddEntity(wall,X,Y));
            p.Dirty(X,Y);p.Step();
            Assert.AreSame(wall,zone.GetCell(X,Y).GetTopVisibleObject());
            Flats(p.At(X,Y),456,64,2);
            if(expected=="Plain")Assert.AreSame(joined,p.At(X,Y));
            else Assert.AreNotSame(joined,p.At(X,Y));
            wall.GetPart<RenderPart>().VisualVariant="custom";
            p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(joined,p.At(X,Y));
        }

        [Test]
        public void SaltAndScourNeverChangeTheWallFootprint()
        {
            var a=new BeatingForms();
            var b=new BeatingForms();
            foreach(var wear in new[]{BeatingForms.WallWear.Salt,BeatingForms.WallWear.Scoured})
            for(int mask=0;mask<16;mask++)
            {
                int changed=0;
                int phases=wear==BeatingForms.WallWear.Salt?4:8;
                for(int phase=0;phase<phases;phase++)
                {
                    a.Ashlar(mask,phase&3,false);
                    b.ExposedWall(mask,phase,wear);
                    for(int j=0;j<a.Pixels.Length;j++)
                    {
                        Assert.AreEqual(a.Pixels[j]==0,b.Pixels[j]==0);
                        if(a.Pixels[j]!=b.Pixels[j])changed++;
                    }
                }
                Assert.Greater(changed,12,"The whole course should show wear.");
            }
        }

        [Test]
        public void ADriftFollowsTheDisclosedCourseAndLetsFeetPassOverIt()
        {
            zone=Attach("Overworld.17.14.0");
            const int x=7,y=19;
            Entity middle=null;
            for(int i=6;i<=11;i++)
            {
                Add("Sand",i,y-1);
                var wall=Add("SandstoneWall",i,y-1);
                if(i==x)middle=wall;
                Add("Sand",i,y).SetIntProperty(BeatingPassageBuilder.Surface,(int)BeatingSurface.Shingle);
            }
            Add("Sand",x,y+1);
            using var p=new Paint(world,zone);
            p.Step();
            var env=Read(p.Renderer,"_envSpriteRenderer");
            var map=(Tilemap)Read(env,"_flatGroundDecorationTilemap");
            Tile Mark(int col,int row)=>(Tile)map.GetTile(new Vector3Int(col,Zone.Height-1-row,0));
            var toe=Mark(x,y);
            Assert.NotNull(toe);
            Assert.AreEqual("The Beating",toe.sprite.texture.name);
            Assert.AreEqual(Tile.ColliderType.None,toe.colliderType);
            Assert.AreEqual(new Vector2(16,24),toe.sprite.rect.size);
            Assert.LessOrEqual(toe.sprite.rect.yMax,toe.sprite.texture.height);
            Assert.IsNull(Mark(x,y+1));
            var player=Add("Player",x,y);
            p.Dirty(x,y);p.Step();
            Assert.AreSame(toe,Mark(x,y));
            Assert.AreSame(player,zone.GetCell(x,y).GetTopVisibleObject());
            Assert.True(zone.RemoveEntity(player));p.Dirty(x,y);p.Step();
            var west=Mark(x-1,y);
            zone.GetCell(x,y-1).IsVisible=false;p.Dirty(x,y-1);p.Step();
            Assert.IsNull(Mark(x,y));
            Assert.AreNotSame(west,Mark(x-1,y));
            zone.GetCell(x,y-1).IsVisible=true;p.Dirty(x,y-1);p.Step();
            Assert.AreSame(toe,Mark(x,y));
            Assert.AreSame(west,Mark(x-1,y));
            zone.GetCell(x,y).IsVisible=false;p.Dirty(x,y);p.Step();
            Assert.IsNull(Mark(x,y));
            zone.GetCell(x,y).IsVisible=true;p.Dirty(x,y);p.Step();
            Assert.AreSame(toe,Mark(x,y));
            Assert.True(zone.RemoveEntity(middle));p.Dirty(x,y-1);p.Step();
            Assert.IsNull(Mark(x,y));
            Assert.AreNotSame(west,Mark(x-1,y));
        }

        [Test]
        public void RoadlessStandShowsOnlyTheExistingScenery()
        {
            zone=Attach("Overworld.19.19.0");
            Add("Sand");
            var cactus=Add("Cactus");
            using var p=new Paint(world,zone);
            p.Step();
            var spine=p.At(X,Y);
            Assert.NotNull(spine);
            Assert.AreEqual("The Beating",spine.sprite.texture.name);
            Assert.AreEqual(new Vector2(16,24),spine.sprite.rect.size);
            Assert.AreEqual(FilterMode.Point,spine.sprite.texture.filterMode);
            Assert.True(cactus.GetPart<PhysicsPart>().Solid);
            Assert.False(cactus.HasPart<HarvestablePart>());
            var r=cactus.GetPart<RenderPart>();
            r.VisualVariant="alternate";
            p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(spine,p.At(X,Y));
            r.VisualVariant=null;
            p.Dirty(X,Y);p.Step();
            Assert.AreSame(spine,p.At(X,Y));
            zone.GetCell(X,Y).IsVisible=false;
            p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(spine,p.At(X,Y));
            zone.GetCell(X,Y).IsVisible=true;
            cactus.AddPart(new HarvestablePart());
            p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(spine,p.At(X,Y));
        }

        [TestCase("CinderpeaCrop")]
        [TestCase("ShalebeanCrop")]
        [TestCase("SpurgrassCrop")]
        [TestCase("ShadefanCrop")]
        [TestCase("SunbladderCrop")]
        public void WildCropKeepsTheRealSandAndOnlyItsOwnMoisture(string blueprint)
        {
            var terrain=Add("Sand");
            terrain.SetTag("Plantable");
            zone.NotifyEntityTagAdded(terrain,"Plantable");
            terrain.AddPart(new CultivatedSoilPart());
            var plant=Add(blueprint);
            var crop=plant.GetPart<CropPart>();
            var render=plant.GetPart<RenderPart>();
            crop.MoistureTicks=0;
            var cell=zone.GetCell(X,Y);
            using var p=new Paint(world,zone);
            p.Step();
            var env=(EnvironmentSpriteRenderer)Read(p.Renderer,"_envSpriteRenderer");
            var low=(Tilemap)Read(env,"_flatGroundDecorationTilemap");
            Tile Soil()=>low.GetTile<Tile>(new Vector3Int(X,Zone.Height-1-Y,0));
            var dry=Soil();
            Assert.NotNull(dry);
            Assert.IsInstanceOf<BeatingFloorTile>(p.GroundAt(X,Y));
            Assert.AreEqual("The Beating",dry.sprite.texture.name);
            Assert.AreEqual(FilterMode.Point,dry.sprite.texture.filterMode);
            Assert.LessOrEqual(dry.sprite.rect.yMax,dry.sprite.texture.height);
            var seed=p.At(X,Y);
            Assert.NotNull(seed);
            void Grow(int stage)
            {
                crop.GrowthStage=stage;
                render.RenderString=crop.GlyphForStage(stage).ToString();
                render.ColorString=crop.ColorForStage(stage);
                p.Dirty(X,Y);p.Step();
            }
            Grow(1);
            var sprout=p.At(X,Y);
            Assert.AreNotSame(seed,sprout);
            Assert.AreSame(dry,Soil());
            crop.MoistureTicks=6;
            Grow(2);
            Assert.AreNotSame(sprout,p.At(X,Y));
            var wet=Soil();
            Assert.NotNull(wet);
            Assert.AreNotSame(dry,wet);
            var traveler=Add("Player");
            p.Dirty(X,Y);p.Step();
            Assert.AreSame(wet,Soil());
            Assert.AreSame(traveler,cell.GetTopVisibleObject());
            Assert.AreEqual(6,crop.MoistureTicks);
            cell.IsVisible=false;p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(wet,Soil());
            cell.IsVisible=true;p.Dirty(X,Y);p.Step();
            Assert.AreSame(wet,Soil());
            Assert.True(zone.RemoveEntity(plant));p.Dirty(X,Y);p.Step();
            Assert.AreSame(dry,Soil());
            Assert.AreSame(traveler,cell.GetTopVisibleObject());
            Assert.True(zone.RemoveEntity(traveler));p.Dirty(X,Y);p.Step();
            Assert.IsInstanceOf<BeatingFloorTile>(p.GroundAt(X,Y));
            Assert.AreSame(dry,Soil());
            Assert.True(CultivatedSoilPart.IsCultivated(zone,cell));
            terrain.GetPart<RenderPart>().VisualVariant="other";
            p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(dry,Soil());
        }

        [Test]
        public void WaysideBeddingStaysUnderTheOccupantAndRetiresWithItsOwner()
        {
            Add("Sand");
            var bed=Add("Bedroll");
            var cell=zone.GetCell(X,Y);
            using var p=new Paint(world,zone);
            p.Step();
            var bedding=p.At(X,Y);
            Assert.NotNull(bedding);
            Assert.AreEqual("The Beating",bedding.sprite.texture.name);
            Assert.LessOrEqual(bedding.sprite.rect.yMax,bedding.sprite.texture.height);
            Assert.AreEqual(new Vector2(16,24),bedding.sprite.rect.size);
            Assert.AreEqual(FilterMode.Point,bedding.sprite.texture.filterMode);
            var r=bed.GetPart<RenderPart>();
            r.VisualVariant="custom";p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(bedding,p.At(X,Y));
            r.VisualVariant=null;
            var player=Add("Player");
            p.Dirty(X,Y);p.Step();
            var env=(EnvironmentSpriteRenderer)Read(p.Renderer,"_envSpriteRenderer");
            var tilemap=(Tilemap)Read(env,"_flatGroundDecorationTilemap");
            TileBase Underfoot()=>tilemap.GetTile(new Vector3Int(X,Zone.Height-1-Y,0));
            Assert.AreNotSame(bedding,p.At(X,Y));
            Assert.AreSame(bedding,Underfoot());
            Assert.False(ShadePart.CoversFromAbove(zone,cell));
            Assert.False(ShadePart.Covers(zone,cell));
            Assert.AreSame(player,cell.GetTopVisibleObject());
            r.Visible=false;p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(bedding,Underfoot());
            r.Visible=true;
            cell.IsVisible=false;p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(bedding,Underfoot());
            cell.IsVisible=true;p.Dirty(X,Y);p.Step();
            Assert.AreSame(bedding,Underfoot());
            Assert.True(zone.RemoveEntity(player));p.Dirty(X,Y);p.Step();
            Assert.AreSame(bedding,p.At(X,Y));
            Assert.AreNotSame(bedding,Underfoot());
            Assert.True(zone.RemoveEntity(bed));p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(bedding,p.At(X,Y));
            Assert.AreNotSame(bedding,Underfoot());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WaysideCoolFloorFollowsOnlyTheActualInterior(bool cistern)
        {
            int width=cistern ? 3 : 2;
            for(int i=0;i<width;i++)
            {
                Add("Sand",X+i,Y-1);
                Add(cistern && i==1 ? "Cistern":"SandstoneWall",X+i,Y-1);
                Add("Sand",X+i,Y);
            }
            if(!cistern) Add("Bedroll",X,Y);
            using var p=new Paint(world,zone);
            p.Step();
            var original=new Tile[width];
            var wallTiles=new Tile[width];
            for(int i=0;i<width;i++)
            {
                original[i]=p.GroundAt(X+i,Y);
                wallTiles[i]=p.At(X+i,Y-1);
                zone.GetCell(X+i,Y).IsInterior=cistern ? i!=1 : i==1;
                p.Dirty(X+i,Y);
            }
            p.Step();
            for(int i=0;i<width;i++)
            {
                bool cover=ShadePart.CoversFromAbove(zone,zone.GetCell(X+i,Y));
                Assert.AreEqual(cistern ? i!=1 : i==1,cover);
                Assert.AreEqual(cover,p.GroundAt(X+i,Y)!=original[i]);
                Assert.AreEqual(cover,p.At(X+i,Y-1)!=wallTiles[i]);
            }
            int last=X+width-1;
            var cool=p.GroundAt(last,Y);
            Assert.NotNull(cool);
            var wall=zone.GetCell(last,Y-1);
            wall.IsVisible=false;p.Dirty(last,Y-1);p.Step();
            Assert.AreNotSame(cool,p.GroundAt(last,Y));
            Assert.AreNotSame(original[width-1],p.GroundAt(last,Y));
            Assert.True(ShadePart.CoversFromAbove(zone,zone.GetCell(last,Y)));
            wall.IsVisible=true;p.Dirty(last,Y-1);p.Step();
            Assert.AreSame(cool,p.GroundAt(last,Y));
            zone.GetCell(last,Y).IsInterior=false;p.Dirty(last,Y);p.Step();
            Assert.AreSame(original[width-1],p.GroundAt(last,Y));
            Assert.AreSame(wallTiles[width-1],p.At(last,Y-1));
        }
    }
}
