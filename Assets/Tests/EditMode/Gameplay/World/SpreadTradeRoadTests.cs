using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadTradeRoadTests
    {
        private static readonly (int dx,int dy)[] Steps={(1,0),(0,1),(-1,0),(0,-1)};

        [Test]
        public void TradeRoadReachesBothTownsAcross128UnselectedSeeds()
        {
            var differentFirstExits=new HashSet<int>();
            for(int n=0; n<128; n++)
            {
                int seed=unchecked(14621+n*1439);
                var map=WorldGenerator.Generate(seed);
                var plan=new SpreadRegionalGeography(map);
                var reached=new HashSet<(int x,int y)>{(10,10)};
                var pending=new Queue<(int x,int y)>(reached);
                int first=0;
                while(pending.Count>0)
                {
                    var p=pending.Dequeue();
                    var cell=plan.At(p.x,p.y);
                    for(int i=0;i<Steps.Length;i++)
                    {
                        var d=Steps[i];
                        var next=(x:p.x+d.dx,y:p.y+d.dy);
                        var neighbor=plan.At(next.x,next.y);
                        if(neighbor==null)continue;
                        bool connects=false;
                        int width=d.dx!=0?Zone.Height:Zone.Width;
                        for(int k=0;k<width;k++)
                        {
                            int ax=d.dx==0?k:(d.dx>0?79:0),ay=d.dy==0?k:(d.dy>0?24:0);
                            int bx=d.dx==0?k:79-ax,by=d.dy==0?k:24-ay;
                            const SpreadTerrainFeature links=SpreadTerrainFeature.Road|SpreadTerrainFeature.River;
                            var a=cell.TileAt(ax,ay)&links;var b=neighbor.TileAt(bx,by)&links;
                            if(a!=b)Assert.Fail($"seed {seed} mismatched {p} to {next} at {k}: {a} / {b}");
                            connects|=(a&SpreadTerrainFeature.Road)!=0;
                        }
                        if(!connects)continue;
                        if(p==(10,10))first|=1<<i;
                        if(reached.Add(next))pending.Enqueue(next);
                    }
                }
                Assert.That(reached.Contains((7,8)),Is.True,"Unreachable Gantry, seed "+seed);
                differentFirstExits.Add(first);
            }
            Assert.Greater(differentFirstExits.Count,1,"The road always leaves Sill by the same border.");
        }

        [Test]
        public void AdvertisedPassagesAreDryPavingAndSillCurrentStaysInWater()
        {
            using var fixture=new HotbarSaveFixture(false,false);
            int passages=0, riverCells=0;
            foreach(int seed in new[]{17,59,127,199})
            {
                var manager=OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(),seed,true);
                var plan=manager.WorldMap.SpreadGeography;
                for(int y=SpreadRegionalGeography.North;y<=SpreadRegionalGeography.South;y++)
                for(int x=SpreadRegionalGeography.West;x<=SpreadRegionalGeography.East;x++)
                {
                    var land=plan.At(x,y);
                    if(land==null || (land.Features&SpreadTerrainFeature.River)==0)continue;
                    var zone=manager.GetZone(WorldMap.ToZoneID(x,y));
                    int dry=0, wet=0;
                    for(int j=0;j<Zone.Height;j++)
                    for(int i=0;i<Zone.Width;i++)
                    {
                        var f=land.TileAt(i,j);
                        if((f&SpreadTerrainFeature.River)==0)continue;
                        var cell=zone.GetCell(i,j);
                        if((f&SpreadTerrainFeature.Crossing)!=0)
                        {
                            Assert.False(zone.TileState.HasCoating(i,j,"water"),$"{zone.ZoneID} {i},{j} wet ford");
                            Assert.True(cell.Objects.Any(e=>e.BlueprintName=="RoadStone"||e.BlueprintName=="Cobblestone"),$"{zone.ZoneID} {i},{j} missing stone");
                            Assert.False(cell.Objects.Any(e=>e.HasTag("Solid")&&!e.HasTag("Creature")),$"{zone.ZoneID} {i},{j} fixed obstruction");
                            dry++;continue;
                        }
                        var water=cell.Objects.FirstOrDefault(e=>e.BlueprintName=="WaterPuddle");
                        if(water==null)continue;
                        wet++;
                        if(water.HasTag("FlowsEast"))Assert.True(zone.GetCell(i+1,j)?.Objects.Any(e=>e.BlueprintName=="WaterPuddle")==true);
                        if(water.HasTag("FlowsSouth"))Assert.True(zone.GetCell(i,j+1)?.Objects.Any(e=>e.BlueprintName=="WaterPuddle")==true);
                    }
                    Assert.Positive(wet,$"Seed {seed}: river entirely lost at {zone.ZoneID}");
                    Assert.AreEqual(dry>0,(land.Features&SpreadTerrainFeature.Crossing)!=0);
                    passages+=dry;riverCells++;
                }
            }
            Assert.Positive(passages);Assert.Positive(riverCells);
        }

        [TestCase(101)]
        [TestCase(107)]
        [TestCase(119)]
        public void WalkRealPavingFromSillSquareToGantryExchange(int seed)
        {
            using var fixture=new HotbarSaveFixture(false,false);
            var manager=OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(),seed,true);
            WalkPaving(manager, (10,10), (36,12), (7,8), "GantryWayboard");
        }

        internal static void WalkPaving(OverworldZoneManager manager, (int x,int y) origin,
            (int x,int y) departure, (int x,int y) destination, string boardBlueprint,
            Func<int,int,bool> allowed=null)
        {
            var map=manager.WorldMap;
            var plan=map.SpreadGeography;
            var zones=new Dictionary<(int,int),Zone>();
            Zone Ground(int wx,int wy)
            {
                if(!zones.TryGetValue((wx,wy),out var found))
                    zones[(wx,wy)]=found=manager.GetZone(WorldMap.ToZoneID(wx,wy));
                return found;
            }
            bool Accept(int x,int y)
            {
                int wx=x/80,wy=y/25,lx=x%80,ly=y%25;
                if(allowed!=null&&!allowed(wx,wy))return false;
                var region=plan.At(wx,wy);
                if(region==null || (region.TileAt(lx,ly)&SpreadTerrainFeature.Road)==0)return false;
                var c=Ground(wx,wy).GetCell(lx,ly);
                return c.IsPassable() && c.Objects.Any(e=>e.BlueprintName=="RoadStone"||e.BlueprintName=="Cobblestone"||e.BlueprintName=="StoneFloor");
            }
            var start=(x:origin.x*80+departure.x,y:origin.y*25+departure.y);
            Assert.True(Accept(start.x,start.y),$"Public departure from {origin} at {departure}");
            var town=Ground(destination.x,destination.y);
            var board=town.GetAllEntities().Single(e=>e.BlueprintName==boardBlueprint);
            var stand=town.GetEntityCell(board);
            var previous=new Dictionary<(int,int),(int,int)>{[start]=start};
            var pending=new Queue<(int x,int y)>();pending.Enqueue(start);
            var target=start;
            while(pending.Count>0)
            {
                var p=pending.Dequeue();
                if(p.x/80==destination.x && p.y/25==destination.y && Math.Max(Math.Abs(p.x%80-stand.X),Math.Abs(p.y%25-stand.Y))<=1)
                {target=p;break;}
                foreach(var d in Steps)
                {
                    var q=(x:p.x+d.dx,y:p.y+d.dy);
                    if(previous.ContainsKey(q)||!Accept(q.x,q.y))continue;
                    previous[q]=p;pending.Enqueue(q);
                }
            }
            Assert.AreNotEqual(start,target,"The physical paved road never reached a standing cell at "+boardBlueprint);
            var path=new Stack<(int x,int y)>();
            for(var at=target;at!=start;at=previous[at])path.Push(at);
            var traveler=new Entity{ID="road-traveler",BlueprintName="Traveler"};
            traveler.SetTag("Creature");traveler.SetTag("Player");traveler.AddPart(new PhysicsPart{Solid=true});
            var zone=Ground(origin.x,origin.y);manager.SetActiveZone(zone);
            Assert.True(zone.AddEntity(traveler,start.x%80,start.y%25));
            var last=start;
            foreach(var next in path)
            {
                int dx=next.x-last.x,dy=next.y-last.y;
                if(last.x/80==next.x/80 && last.y/25==next.y/25)
                    Assert.True(MovementSystem.TryMove(traveler,zone,dx,dy),$"{zone.ZoneID} {next} walking");
                else
                {
                    var dir=ZoneTransitionSystem.GetTransitionDirection(last.x%80,last.y%25,dx,dy);
                    Assert.True(dir.HasValue);
                    var crossing=ZoneTransitionSystem.TransitionPlayer(traveler,zone,dir.Value,last.x%80,last.y%25,manager,map);
                    Assert.True(crossing.Success,crossing.ErrorReason);
                    zone=crossing.NewZone;manager.SetActiveZone(zone);
                }
                Assert.AreEqual((next.x%80,next.y%25),zone.GetEntityPosition(traveler),"Unexpected detour or slip");
                last=next;
            }
            Assert.AreSame(town,zone);
            zone.RemoveEntity(traveler);
        }
    }
}
