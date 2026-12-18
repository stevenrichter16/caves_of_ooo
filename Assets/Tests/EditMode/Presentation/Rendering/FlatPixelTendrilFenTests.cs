using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelGrovelandsMaterialsTests
    {
        // The underlying bank mask still belongs to the ordinary water
        // catalog. Check the actual rendered page and all four edge bits.
        static void AssertFenFloor(Paint paint,int mask)
        {
            var tile=paint.GroundAt(X,Y);
            WoodlandSurface(tile);
            var surface=Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            var atlas=Read(surface,"atlas");
            int Slot(string name)=>(int)atlas.GetType().GetField(name,S).GetRawConstantValue();
            var rect=tile.sprite.rect;
            int slot=((int)rect.y/24*Slot("Columns")+(int)rect.x/16)%Slot("Count");
            int bank=slot-Slot("Inlet");
            Assert.That(bank,Is.InRange(0,63));
            Assert.AreEqual(mask,bank%16);
        }

        [Test] public void FenStrandBanksFollowOnlyDisclosedDryGround()
        {
            Add("Grass"); FenWater();
            using var paint = new Paint(world,zone);
            var banks = new HashSet<Tile>();
            var offsets = new[]{Vector2Int.down,Vector2Int.right,Vector2Int.up,Vector2Int.left};
            for(int mask=0; mask<16; mask++)
            {
                for(int n=0; n<4; n++)
                {
                    int x=X+offsets[n].x, y=Y+offsets[n].y;
                    zone.TileState.Clear(x,y);
                    if((mask & (1<<n))==0) FenWater(x,y);
                }
                paint.Step();
                NativeFenWater(mask:mask);
                var tile=paint.GroundAt(X,Y);
                AssertFenFloor(paint,mask);
                Assert.True(banks.Add(tile));
                Assert.Null(paint.Mark);
            }
            var isolated=paint.GroundAt(X,Y);
            long full=EnvironmentSpriteRenderer.Perf.FullPasses;
            zone.GetCell(X+1,Y).IsVisible=false;
            paint.Dirty(X+1,Y); paint.Step();
            var hidden=paint.GroundAt(X,Y);
            Assert.AreNotSame(isolated,hidden);
            FenWater(X+1,Y); paint.Step();
            Assert.AreSame(hidden,paint.GroundAt(X,Y));
            zone.GetCell(X+1,Y).IsVisible=true;
            paint.Dirty(X+1,Y); paint.Step();
            Assert.AreSame(hidden,paint.GroundAt(X,Y));
            Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses);
            Assert.True(zone.TileState.RemoveCoating(X,Y,"water"));
            paint.Step();
            Assert.False(banks.Contains(paint.GroundAt(X,Y)));
        }

        [Test] public void FenStrandVoiceLeavesTheSameWaterAfterMovingAway()
        {
            Add("Grass"); FenWater();
            var speaker=Add("ChoirTendril");
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.AreSame(speaker,View().Owner);
            var water=paint.GroundAt(X,Y);
            var first=paint.At(X,Y);
            LiveGroveMotion(first,8);
            WoodlandSurface(water);
            Assert.NotNull(speaker.GetPart<ConversationPart>());
            Assert.True(zone.RemoveEntity(speaker));
            paint.Dirty(X,Y); paint.Step();
            Assert.Null(paint.At(X,Y));
            Assert.AreSame(water,paint.GroundAt(X,Y));
            Assert.IsNull(paint.Mark);
            zone.TileState.Clear(X,Y);
            Assert.True(zone.AddEntity(speaker,X,Y));
            paint.Dirty(X,Y); paint.Step();
            LiveGroveMotion(paint.At(X,Y),8);
            Assert.AreNotSame(first,paint.At(X,Y),"No ripples on land");
            speaker.GetPart<RenderPart>().Visible=false;
            paint.Dirty(X,Y); paint.Step();
            Assert.Null(paint.At(X,Y));
        }

        [TestCase("SteamVent",false)] [TestCase("ChoirIronVein",true)]
        public void FenStrandRevealsGroundWhenTheFeatureLeaves(string id,bool solid)
        {
            Add("Grass");
            var body=Add(id);
            using var paint=new Paint(world,zone);
            paint.Step();
            var old=paint.At(X,Y);
            WoodlandSurface(old);
            Assert.AreSame(body,View().Owner);
            Assert.AreEqual(solid,View().BlocksMovement);
            Assert.True(zone.RemoveEntity(body));
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(old,paint.At(X,Y));
        }

        [Test] public void FenStrandCordsMeetAcrossAllIntactAndCutVariants()
        {
            Add("Grass");
            using var paint=new Paint(world,zone);
            paint.Step();
            var surface=Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            var atlas=Read(surface,"atlas");
            var pixels=(Color32[])Read(atlas,"endpoints");
            int Slot(string name)=>(int)atlas.GetType().GetField(name,S).GetRawConstantValue();
            int w=Slot("Width"), cols=Slot("Columns"), count=Slot("Count");
            Color32 Pixel(int f,int x,int y)=>pixels[(f/cols*24+23-y)*w+f%cols*16+x];
            for(int band=0;band<2;band++)
            {
                int first=Slot("Braid")+band*count;
                for(int variant=0;variant<5;variant++)
                for(int mask=0;mask<16;mask++)
                {
                    int frame=first+variant*16+mask;
                    Assert.Zero(Pixel(frame,0,0).a);
                    for(int i=0;i<9;i++)
                    {
                        var vertical=Pixel(first+1,4+i,0);
                        var horizontal=Pixel(first+8,0,9+i);
                        Assert.AreEqual(255,vertical.a);
                        Assert.AreEqual(255,horizontal.a);
                        if((mask&1)!=0)Assert.AreEqual(vertical,Pixel(frame,4+i,0));
                        if((mask&4)!=0)Assert.AreEqual(vertical,Pixel(frame,4+i,23));
                        if((mask&8)!=0)Assert.AreEqual(horizontal,Pixel(frame,0,9+i));
                        if((mask&2)!=0)Assert.AreEqual(horizontal,Pixel(frame,15,9+i));
                    }
                }
            }
        }

        [Test] public void FenStrandShelfJoinsStopAtACutOrUnseenNeighbor()
        {
            for(int i=-1;i<=1;i++) { Add("Grass",X,Y+i); Add("FruitingBody",X,Y+i); }
            var center=View().Owner;
            using var paint=new Paint(world,zone);
            paint.Step();
            var joined=paint.At(X,Y);
            var top=paint.At(X,Y-1);
            var bottom=paint.At(X,Y+1);
            var passes=EnvironmentSpriteRenderer.Perf.FullPasses;
            zone.GetCell(X,Y+1).IsVisible=false;
            paint.Dirty(X,Y+1); paint.Step();
            Assert.AreNotSame(joined,paint.At(X,Y));
            zone.GetCell(X,Y+1).IsVisible=true;
            paint.Dirty(X,Y+1); paint.Step();
            Assert.AreSame(joined,paint.At(X,Y));
            // No manual dirty call. Standing still and hitting a shelf must
            // itself reveal the split on crossing the half-health threshold.
            int marks=0;
            var dirty=ZoneRenderHooks.CellDirtyCallback;
            ZoneRenderHooks.CellDirtyCallback=(x,y,reason)=>
            {
                if(x==X && y==Y)marks++;
                dirty(x,y,reason);
            };
            try
            {
                DestructionSystem.Damage(center,2,null,zone);
                paint.Step();
                Assert.AreSame(joined,paint.At(X,Y));
                Assert.Zero(marks);
                DestructionSystem.Damage(center,2,null,zone);
                paint.Step();
                Assert.AreEqual(1,marks);
                Assert.AreNotSame(joined,paint.At(X,Y));
                DestructionSystem.Damage(center,1,null,zone);
                paint.Step();
                Assert.AreEqual(1,marks);
            }
            finally { ZoneRenderHooks.CellDirtyCallback=dirty; }
            Assert.True(View().BlocksMovement);
            Assert.True(zone.RemoveEntity(center));
            paint.Dirty(X,Y); paint.Step();
            Assert.Null(paint.At(X,Y));
            Assert.AreNotSame(top,paint.At(X,Y-1));
            Assert.AreNotSame(bottom,paint.At(X,Y+1));
            Assert.AreEqual(passes,EnvironmentSpriteRenderer.Perf.FullPasses);
        }
    }
}
