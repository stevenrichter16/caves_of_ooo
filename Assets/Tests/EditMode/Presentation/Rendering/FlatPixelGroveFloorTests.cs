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
        static void WoodlandSurface(Tile tile)
        {
            Assert.AreEqual("Peat Works relief",tile?.sprite?.texture?.name);
            Assert.AreEqual(new Vector2(16,24),tile.sprite.rect.size);
            Assert.AreEqual(new Vector2(8,12),tile.sprite.pivot);
            Assert.AreEqual(16,tile.sprite.pixelsPerUnit);
            Assert.AreEqual(TileFlags.None,tile.flags);
            Assert.AreEqual(Tile.ColliderType.None,tile.colliderType);
        }

        [TestCase(1)][TestCase(65)][TestCase(777)]
        public void BowerKeepsTheQuietGroveAndOnlyShowsTheHeldArmInSight(int seed)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            zone=manager.GetZone(OverworldZoneManager.WovenDollZoneID);
            manager.SetActiveZone(zone);
            Reveal(zone);
            Assert.IsNull(zone.UpperLayout);
            Assert.True(Supported(zone));
            Entity doll=null;
            foreach(var e in zone.GetReadOnlyEntities())
                if(e.BlueprintName=="WovenDoll") { Assert.IsNull(doll); doll=e; }
            Assert.NotNull(doll);
            var spot=zone.GetEntityCell(doll);
            int x=spot.X,y=spot.Y;
            var arm=zone.GetCell(x-1,y);
            var version=zone.EntityVersion;
            using var paint=new Paint(world,zone);
            paint.Step();
            var held=paint.At(x,y);
            WoodlandSurface(held);
            WoodlandSurface(paint.At(x-1,y));
            arm.IsVisible=false;
            paint.Dirty(x-1,y);paint.Dirty(x,y);paint.Step();
            var loose=paint.At(x,y);
            WoodlandSurface(loose);
            Assert.AreNotSame(held,loose);
            arm.IsVisible=true;
            paint.Dirty(x-1,y);paint.Dirty(x,y);paint.Step();
            Assert.AreSame(held,paint.At(x,y));
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.True(zone.RemoveEntity(doll));
            paint.Dirty(x,y);paint.Step();
            Assert.AreNotSame(held,paint.At(x,y));
            Assert.True(Supported(zone));
            manager.WorldMap.POIs[1,6]=new PointOfInterest(POIType.Lair,"other");
            Assert.False(Supported(zone));
        }

        [TestCase("Overworld.5.4.0","SandstoneFloor")]
        [TestCase("Overworld.4.6.0","StoneFloor")]
        [TestCase("Overworld.2.7.0","SandstoneFloor")]
        public void CairnUsesTheNativeStoneAndOnlyJoinsVisibleLip(string id,string floor)
        {
            zone=Attach(id);
            Assert.True(Supported(zone));
            Add(floor,X,Y);
            Add("Grass",X+1,Y);
            Add("Grass",X+2,Y);
            Add("Grass",X+3,Y);
            Add("SinkholeLip",X+1,Y);
            var far=Add("SinkholeLip",X+2,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            WoodlandSurface(paint.GroundAt(X,Y));
            WoodlandSurface(paint.GroundAt(X+3,Y));
            var connected=paint.At(X+1,Y);
            WoodlandSurface(connected);
            Assert.True(zone.GetCell(X+1,Y).BlocksMovement());
            Assert.False(zone.GetCell(X,Y).BlocksMovement());
            zone.GetCell(X+2,Y).IsVisible=false;
            paint.Dirty(X+2,Y);paint.Dirty(X+1,Y);paint.Step();
            var broken=paint.At(X+1,Y);
            WoodlandSurface(broken);
            Assert.AreNotSame(connected,broken);
            Assert.True(zone.RemoveEntity(far));
            zone.GetCell(X+2,Y).IsVisible=true;
            paint.Dirty(X+2,Y);paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(broken,paint.At(X+1,Y));
            Assert.False(zone.GetCell(X+2,Y).BlocksMovement());
            var (x,y,_)=WorldMap.FromZoneID(id);
            manager.WorldMap.POIs[x,y]=null;
            Assert.False(Supported(zone));
        }

        [TestCase("RepairLinedWell")][TestCase("RepairRopeWell")]
        [TestCase("RepairClayBank")][TestCase("RepairTimberPile")][TestCase("RepairCordBundle")]
        [TestCase("DryClaySpoilHeap")][TestCase("Signpost")][TestCase("RepairWoodenGate")]
        public void AllotmentUsesItsOwnStateAndClearsTheOldImage(string blueprint)
        {
            zone=Attach(RepairCultivationSite.ZoneID);
            Add("Grass");
            var owner=Add(blueprint);
            if(blueprint=="Signpost")
            {
                owner.ID="repair-cultivation:allotment-notice";
                owner.Properties[RepairCultivationSite.RoleKey]="notice";
            }
            Assert.AreSame(owner,View().Owner);
            using var paint=new Paint(world,zone);
            paint.Step();
            var before=paint.At(X,Y);
            WoodlandSurface(before);
            if(owner.GetPart<RepairablePart>() is { } damage)
            {
                damage.Repaired=true;
                paint.Dirty(X,Y);paint.Step();
                var after=paint.At(X,Y);
                WoodlandSurface(after);
                Assert.AreNotSame(before,after);
                if(owner.GetPart<WellPart>() is { } well)
                {
                    well.Stock=0;
                    paint.Dirty(X,Y);paint.Step();
                    WoodlandSurface(paint.At(X,Y));
                    Assert.AreNotSame(after,paint.At(X,Y));
                }
            }
            Assert.True(zone.RemoveEntity(owner));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(before,paint.At(X,Y));
        }

        [TestCase("BloomingFruitingBody",true)]
        [TestCase("DryBrush",false)]
        public void FruitingWallPlantsShowWearAndReturnToGrass(string name,bool solid)
        {
            Add("Grass"); Add(name);
            var plant=View().Owner;
            Assert.AreEqual(name,plant.BlueprintName);
            Assert.True(View().LocalGround,"A fallback rectangle cannot replace the real grass.");
            Assert.True(Ground(out _,out var floor));
            Assert.AreEqual("Grass",floor.BlueprintName);
            using var paint=new Paint(world,zone);
            paint.Step();
            var intact=paint.At(X,Y);
            WoodlandSurface(intact);
            Assert.AreEqual(solid,View().BlocksMovement);
            var hp=plant.GetPart<DestructiblePart>();
            hp.HP=hp.MaxHP/2;
            paint.Dirty(X,Y); paint.Step();
            var cut=paint.At(X,Y);
            WoodlandSurface(cut);
            Assert.AreNotSame(intact,cut);
            if(solid)
            {
                hp.HP=1;
                paint.Dirty(X,Y);paint.Step();
                Assert.AreNotSame(cut,paint.At(X,Y));
            }
            Assert.True(zone.RemoveEntity(plant));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(intact,paint.At(X,Y));
            Assert.False(View().BlocksMovement);
        }

        [Test] public void UnderstoryVinesConnectAcrossSharedEdgesInBothPalettes()
        {
            Add("Grass");
            using var paint=new Paint(world,zone);
            paint.Step();
            var atlas=Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            var art=Read(atlas,"atlas");
            var pixels=(Color32[])Read(art,"endpoints");
            int Number(string key) => (int)art.GetType().GetField(key,S).GetRawConstantValue();
            int width=Number("Width"), count=Number("Count"), columns=Number("Columns");
            int briar=Number("Briar");
            int Alpha(int frame,int x,int y) => pixels[(frame/columns*24+23-y)*width+frame%columns*16+x].a;
            for(int band=0;band<=1;band++)
            for(int mask=0;mask<16;mask++)
            {
                int frame=briar+mask+band*count;
                for(int y=10;y<=16;y++)
                {
                    if((mask&2)!=0) Assert.AreEqual(255,Alpha(frame,15,y));
                    if((mask&8)!=0) Assert.AreEqual(255,Alpha(frame,0,y));
                }
                for(int x=5;x<=10;x++)
                {
                    if((mask&1)!=0) Assert.AreEqual(255,Alpha(frame,x,0));
                    if((mask&4)!=0) Assert.AreEqual(255,Alpha(frame,x,23));
                }
                Assert.Zero(Alpha(frame,0,0),"No black rectangle behind the silhouette.");
            }
        }

        [Test] public void UnderstoryHedgeSharesEdgesShowsCutsAndDisconnects()
        {
            for(int i=-1;i<=1;i++) { Add("Grass",X+i,Y); Add("VineWall",X+i,Y); }
            var vine=View().Owner;
            var wall=vine.GetPart<DestructiblePart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            var full=EnvironmentSpriteRenderer.Perf.FullPasses;
            var west=paint.At(X-1,Y);
            var middle=paint.At(X,Y);
            var east=paint.At(X+1,Y);
            WoodlandSurface(middle);
            Assert.AreNotSame(west,east);
            zone.GetCell(X-1,Y).IsVisible=false;
            paint.Dirty(X-1,Y);paint.Step();
            Assert.AreNotSame(middle,paint.At(X,Y));
            zone.GetCell(X-1,Y).IsVisible=true;
            paint.Dirty(X-1,Y);paint.Step();
            Assert.AreSame(middle,paint.At(X,Y));
            var pieces=new HashSet<Tile>();
            foreach(int hp in new[]{14,13,10,7,3,1})
            {
                wall.HP=hp;
                paint.Dirty(X,Y);paint.Step();
                Assert.IsTrue(pieces.Add(paint.At(X,Y)),hp.ToString());
                Assert.AreSame(west,paint.At(X-1,Y));
                Assert.AreSame(east,paint.At(X+1,Y));
                Assert.IsTrue(View().BlocksMovement);
            }
            Assert.True(zone.RemoveEntity(vine));
            paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(paint.At(X,Y));
            Assert.AreNotSame(west,paint.At(X-1,Y));
            Assert.AreNotSame(east,paint.At(X+1,Y));
            Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses);
        }

        [TestCase("FruitingBody",true)] [TestCase("Bush",false)]
        public void UnderstoryFormsVaryWithoutChangingCollision(string name,bool solid)
        {
            for(int i=0;i<16;i++) { Add("Grass",X+i,Y);Add(name,X+i,Y); }
            using var paint=new Paint(world,zone);
            paint.Step();
            var forms=new HashSet<Tile>();
            for(int i=0;i<16;i++)
            {
                var shown=paint.At(X+i,Y);
                WoodlandSurface(shown);
                forms.Add(shown);
                Assert.AreEqual(solid,View(X+i,Y).BlocksMovement);
            }
            Assert.GreaterOrEqual(forms.Count,4);
            var first=paint.At(X,Y);
            var traveler=Add("Player");
            traveler.GetPart<RenderPart>().RenderLayer=100;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(first,paint.At(X,Y));
            zone.RemoveEntity(traveler);
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(first,paint.At(X,Y));
        }

        [Test] public void UnderstoryFloorDoesNotReplaceWaterOrInferHarvestables()
        {
            for(int y=Y-3;y<=Y+3;y++)
            for(int x=X-4;x<=X+4;x++) Add("Grass",x,y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var ground=paint.GroundAt(X,Y);
            WoodlandSurface(ground);
            var variants=new HashSet<Tile>();
            for(int y=Y-3;y<=Y+3;y++)
            for(int x=X-4;x<=X+4;x++) variants.Add(paint.GroundAt(x,y));
            Assert.Greater(variants.Count,6);
            var actor=Add("SariSnake");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(ground,paint.GroundAt(X,Y));
            zone.TileState.WriteCoating(X,Y,"water",10);
            paint.Step();
            Assert.AreNotSame(ground,paint.GroundAt(X,Y));
            Assert.True(zone.TileState.RemoveCoating(X,Y,"water"));
            paint.Step();
            Assert.AreSame(ground,paint.GroundAt(X,Y));
            zone.RemoveEntity(actor);
            paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(paint.At(X,Y));
        }

        [Test] public void UnderstoryPickupRechecksVisibilityAndReusesUnaffectedFloors()
        {
            for(int i=1;i<48;i++) Add("Grass",i,Y);
            var gland=Add("VenomGland");
            using var paint=new Paint(world,zone);
            paint.Step();
            var meadow=paint.GroundAt(X-1,Y);
            var floor=paint.GroundAt(X,Y);
            Assert.NotNull(paint.At(X,Y));
            Assert.True(zone.RemoveEntity(gland));
            zone.GetCell(X-1,Y).IsVisible=false;
            EnvironmentSpriteRenderer.Perf.Reset();
            paint.Renderer.MarkDirty("Inventory.Pickup");
            paint.Step();
            Assert.IsNull(paint.At(X,Y));
            Assert.AreSame(floor,paint.GroundAt(X,Y));
            Assert.AreNotSame(meadow,paint.GroundAt(X-1,Y));
            Assert.GreaterOrEqual(EnvironmentSpriteRenderer.Perf.ReusedSurfaceTiles,44);
            zone.GetCell(X-1,Y).IsVisible=true;
            paint.Renderer.MarkDirty("Unknown");
            paint.Renderer.MarkDirty("Inventory.Pickup");
            paint.Step();
            Assert.AreSame(meadow,paint.GroundAt(X-1,Y));
        }

        [Test] public void UnderstoryMendleafClosesInRainAndVanishesAfterHarvest()
        {
            var prior=TurnManager.Active;
            try
            {
                Add("Grass");var plant=Add("MendleafPlant");
                using var paint=new Paint(world,zone);
                var clock=new TurnManager();
                paint.Step();
                var start=paint.At(X,Y);
                WoodlandSurface(start);
                bool Wet() => RegionalWeather.Current(zone,WorldClock.CurrentTick,RegionalWeather.PolicyVersion).Raining;
                bool first=Wet();
                for(int i=0;i<64 && Wet()==first;i++)clock.AdvanceClock(RegionalWeather.WindowTicks);
                Assert.AreNotEqual(first,Wet());
                paint.Step();
                Assert.AreNotEqual(start.sprite.rect.x,paint.At(X,Y).sprite.rect.x);
                WoodlandSurface(paint.At(X,Y));
                var open=first ? paint.At(X,Y) : start;
                if (!Wet()) for(int i=0;i<64 && !Wet();i++)clock.AdvanceClock(RegionalWeather.WindowTicks);
                Assert.IsTrue(Wet());
                zone.GetCell(X,Y).IsInterior=true;
                paint.Dirty(X,Y);paint.Step();
                Assert.AreEqual(open.sprite.rect.x,paint.At(X,Y).sprite.rect.x,"Shelter keeps the leaves open.");
                zone.GetCell(X,Y).IsInterior=false;
                paint.Dirty(X,Y);paint.Step();
                Assert.AreNotEqual(open.sprite.rect.x,paint.At(X,Y).sprite.rect.x);
                Assert.True(zone.RemoveEntity(plant));
                paint.Dirty(X,Y);paint.Step();
                Assert.IsNull(paint.At(X,Y));
                Assert.IsFalse(View().BlocksMovement);
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }
    }
}
