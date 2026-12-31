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
        public void SoddenReflectionRechecksTheActualSourceAtEveryRenewal()
        {
            zone=Attach("Overworld.19.2.0");
            var grass=Add("Grass");
            var pool=Add("MirePool");
            var water=pool.GetPart<LiquidPoolPart>();
            var cell=zone.GetCell(X,Y);
            var state=zone.TileState.Get(X,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var environment=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            Assert.True(environment.PaintingFen);
            bool Keep()=>environment.RetainsPool(zone,X,Y);
            bool Plain()=>FlatPixelSoddenTravelCatalog.PlainMire(pool,state,out _,out _);
            Assert.True(Plain(),string.Join("/",pool.Tags.Keys)+" "+string.Join("/",pool.Parts.Select(p=>p.Name)));
            Assert.True(Keep());
            int stock=water.Volume;
            var render=grass.GetPart<RenderPart>();
            int layer=render.RenderLayer;
            render.RenderLayer=300;
            Assert.False(Keep());
            render.RenderLayer=layer;
            var original=pool.GetPart<ThermalPart>();
            float ambient=original.Temperature;
            original.Temperature=original.FreezeTemperature;
            Assert.False(Plain());
            Assert.False(Keep());
            original.Temperature=ambient;
            pool.Tags["Solid"]="";
            Assert.False(Keep());
            pool.Tags.Remove("Solid");
            pool.Parts.Add(water);
            Assert.False(Keep());
            pool.Parts.RemoveAt(pool.Parts.Count-1);
            cell.IsVisible=false;
            Assert.False(Keep());
            cell.IsVisible=true;
            Assert.True(Keep());
            water.Volume=0;
            Assert.False(Keep());
            paint.Renderer.MarkCellDirty(X,Y,"TileState");
            paint.Step();
            Assert.AreEqual(0,water.Volume);
            Assert.False(environment.ShowsWater(zone,(Zone.Height-1-Y)*Zone.Width+X));
            Assert.True(Keep());
            water.Volume=stock;
            Assert.False(Keep());
            paint.Renderer.MarkCellDirty(X,Y,"TileState");
            paint.Step();
            Assert.True(environment.ShowsWater(zone,(Zone.Height-1-Y)*Zone.Width+X));
            zone.TileState.AddCharge(X,Y,1);
            Assert.False(Keep());
            paint.Step();
            Assert.NotNull(paint.Mark);
        }

        [TestCase("Overworld.17.2.0",40,8)]
        [TestCase("Overworld.15.2.0",41,10)]
        public void SoddenReflectionNoSecondContactOnTheStair(string address,int x,int y)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone(address);
            manager.SetActiveZone(zone);
            Reveal(zone);
            var cell=zone.GetCell(x,y);
            Assert.Greater(ArchwayArt.FootHeight(cell),0);
            var player=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,x,y));
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var relief=(PeatWorksRelief)Read(env,"_peatWorks");
            var tile=paint.DecorationAt(x,y);
            Assert.False(relief.IsActorFooting(tile) || relief.IsLitFooting(tile));
            Assert.True(MovementSystem.TryMove(player,zone,0,1));
            paint.Dirty(x,y);
            paint.Dirty(x,y+1);
            paint.Step();
            tile=paint.DecorationAt(x,y+1);
            Assert.True(relief.IsActorFooting(tile) || relief.IsLitFooting(tile));
        }

        [TestCase("BrinePool",3)]
        [TestCase("MirePool",1)]
        public void SoddenReflectionJoinsOnlyTheDisclosedStock(string name,int water)
        {
            zone=Attach("Overworld.14.2.0");
            Add("Grass");
            Add("Grass",X,Y-1);
            Add(name);
            var second=Add(name,X,Y-1);
            var liquid=second.GetPart<LiquidPoolPart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var surface=Read(env,"shores");
            var cells=(Color32[])Read(surface,"cells");
            byte Water(int y)=>cells[(Zone.Height-1-y)*Zone.Width+X].r;
            void Check(int expected)
            {
                paint.Dirty(X,Y-1);
                paint.Step();
                Assert.AreEqual(water,Water(Y));
                Assert.AreEqual(expected,Water(Y-1));
            }
            Check(water);
            var c=zone.GetCell(X,Y-1);
            c.IsVisible=false;
            Check(0);
            int stock=liquid.Volume;
            liquid.Volume=0;
            Check(0);
            c.IsVisible=true;
            Check(0);
            liquid.Volume=stock;
            Check(water);
            second.GetPart<RenderPart>().VisualID="Special";
            Check(0);
            second.GetPart<RenderPart>().VisualID=null;
            Check(water);
            zone.TileState.WriteCoating(X,Y-1,"oil",3);
            Check(0);
            Assert.True(zone.RemoveEntity(second));
            Check(0);
        }

        [Test]
        public void SoddenReflectionRemovesAllSlicesWithTheTrunk()
        {
            zone=Attach("Overworld.14.2.0");
            Add("Grass");
            Add("MirePool");
            Add("Grass",X,Y+1);
            var tree=Add("DeadTree",X,Y+1);
            using var paint=new Paint(world,zone);
            paint.Step();
            var crown=paint.BranchAt(X,Y-1);
            var overWater=paint.BranchAt(X,Y);
            Assert.True(crown);
            Assert.True(overWater);
            var root=zone.GetCell(X,Y+1);
            root.IsVisible=false;
            paint.Dirty(X,Y+1);
            paint.Step();
            Assert.IsNull(paint.BranchAt(X,Y));
            Assert.IsNull(paint.BranchAt(X,Y-1));
            root.IsVisible=true;
            paint.Dirty(X,Y+1);
            paint.Step();
            Assert.AreSame(overWater,paint.BranchAt(X,Y));
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(X,Y+1);
            paint.Step();
            Assert.IsNull(paint.BranchAt(X,Y));
            Assert.IsNull(paint.BranchAt(X,Y-1));
        }

        [Test]
        public void SoddenReflectionSelectiveTwilightMatchesFullBlendOnBothSlopes()
        {
            using var palette=new PeatWorksPalette();
            using var reference=new PeatWorksPalette();
            // Include fine transparency, frames first encountered during
            // twilight, a dry tree, the foreground bole and wet soil.
            int[] keys={PeatWorksPalette.Meadow+72,PeatWorksPalette.Snag+3,
                PeatWorksPalette.WetWood+4,PeatWorksPalette.Bole+24,
                PeatWorksPalette.Slices+7,PeatWorksPalette.Ties+22,PeatWorksPalette.Bole+47};
            palette.SetLight(3);
            int count=1;
            palette.Get(keys[0]);
            foreach(int light in new[]{5,9,12,17,19,11,6,1})
            {
                palette.ShiftFenLight(light);
                reference.SetLight(light);
                if (count<keys.Length) count++;
                for (int j=0;j<count;j++) palette.Get(keys[j]);
                palette.FlushLight();
                for (int j=0;j<count;j++)
                {
                    Color[] ReadFrame(Tile t)
                    {
                        var r=t.sprite.rect;
                        return t.sprite.texture.GetPixels((int)r.x,(int)r.y,(int)r.width,(int)r.height);
                    }
                    CollectionAssert.AreEqual(ReadFrame(reference.Get(keys[j])),ReadFrame(palette.Get(keys[j])));
                }
            }
        }
    }
}
