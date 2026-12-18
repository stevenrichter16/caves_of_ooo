using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadOldRoadTests
    {
        const string Gate="Overworld.8.7.0", Bay="Overworld.13.5.0";
        const string Stone="Spread.Paving", Track="Spread.FieldWear", Height="Spread.WovenHedge";

        [TestCase(Gate,430)]
        [TestCase(Bay,442)]
        public void PreserveTheOriginalPavingAndBringRolledGoodsToTheVerge(string id,int count)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            Assert.True(manager.Exploration.TryGetPlacement(manager,id,out var entry));
            Assert.AreEqual(SpreadExplorationFamily.RoadSpill,entry.Family);
            var z=manager.GetZone(id);
            var all=z.GetReadOnlyEntities().ToArray();
            Assert.AreEqual(2,manager.Exploration.DispositionFor(id));
            Assert.AreEqual(count,all.Count(e=>e.BlueprintName=="RoadStone"));
            Assert.AreEqual(count,all.Count(e=>e.GetIntProperty(Stone)>0));
            var goods=z.GetEntityCell(all.Single(e=>e.BlueprintName=="Sack"));
            Assert.LessOrEqual(Math.Abs(goods.Y-12),4,"missing road spill");
            var access=new[]{z.GetCell(goods.X-1,goods.Y),z.GetCell(goods.X+1,goods.Y),
                z.GetCell(goods.X,goods.Y-1),z.GetCell(goods.X,goods.Y+1)};
            Assert.True(access.Any(c=>c.Objects.Any(e=>e.GetIntProperty(Track)>0)));
            Assert.GreaterOrEqual(access.Count(c=>!c.BlocksMovement()),2);
            Assert.True(all.Any(e=>e.BlueprintName=="Signpost"));
            if(id==Bay)
            {
                Assert.True(z.GetCell(11,3).Objects.Any(e=>e.BlueprintName=="StairsDown"));
                Assert.True(z.GetCell(37,18).Objects.Any(e=>e.BlueprintName=="RiverShrine"));
                Assert.True(z.GetCell(47,9).Objects.Any(e=>e.BlueprintName=="Signpost"));
                Assert.True(z.GetCell(20,20).Objects.Any(e=>e.BlueprintName=="Crate"));
            }
            else Assert.True(z.GetCell(27,10).Objects.Any(e=>e.BlueprintName=="Signpost"));
            var cover=z.GetEntityCell(all.First(e=>e.GetIntProperty(Height)==2));
            foreach(int dy in new[]{-1,1})
            {
                FieldOfView.Compute(z,cover.X,cover.Y+dy,6);
                Assert.False(z.GetCell(cover.X,cover.Y-dy).IsVisible);
                Assert.False(AIHelpers.HasLineOfSight(z,cover.X,cover.Y+dy,cover.X,cover.Y-dy));
            }
            Assert.AreSame(z,manager.GetZone(id));
        }

        [TestCase(1)]
        [TestCase(65)]
        [TestCase(817)]
        [TestCase(1729)]
        [TestCase(3391)]
        [TestCase(88041)]
        public void EveryOrdinaryRoadKeepsItsOriginalStonesAndFootAccess(int seed)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int gates=0,bays=0,access=0;
            foreach(var entry in manager.Exploration.Entries)
            {
                string id=entry.ZoneID;
                if(!entry.PlacementEligible || FormationSelector.For(BiomeType.Spread,id)!=Formation.OldRoad
                    || entry.Family is not (SpreadExplorationFamily.RoadSpill or SpreadExplorationFamily.None
                        or SpreadExplorationFamily.RoadsideExchange))continue;
                var p=SpreadCompositionPlan.Create(id,seed,Formation.OldRoad,entry.Topology);
                var z=manager.GetZone(id);
                Assert.NotNull(z,id);
                int stones=0,tracks=0,hedges=0;
                var joins=new HashSet<int>();
                var mask=new HashSet<int>();
                bool gate=Math.Abs(p.NorthX-p.SouthX)>12;
                for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
                {
                    var c=z.GetCell(x,y);
                    var stone=c.Objects.FirstOrDefault(e=>e.BlueprintName=="RoadStone");
                    if((stone!=null)!=(p.GroundAt(x,y)=="RoadStone"))Assert.Fail(id+" paving moved at "+x+","+y);
                    if(stone!=null)
                    {
                        stones++;
                        if(stone.GetIntProperty(Stone)<=0)Assert.Fail(id+" unmarked road");
                    }
                    if(c.Objects.Any(e=>e.GetIntProperty(Height)>0))
                    {
                        hedges++;
                        if(p.IsApproach(x,y)||p.IsLawn(x,y)||stone!=null||p.ObjectAt(x,y)!=null)
                            Assert.Fail(id+" hedge over existing approach or plant");
                    }
                    if(!c.Objects.Any(e=>e.GetIntProperty(Track)>0))continue;
                    tracks++;
                    if(stone!=null||p.ObjectAt(x,y)!=null||c.BlocksMovement())
                        Assert.Fail(id+" path obstructed at "+x+","+y);
                    mask.Add(x+Zone.Width*y);
                    if(p.GroundAt(x,y+(gate?1:-1))=="RoadStone")joins.Add(x);
                }
                Assert.Greater(stones,120,id);
                Assert.Greater(hedges,4,id+" "+entry.Topology+" gate="+gate);
                Assert.Greater(tracks,8,id);
                if(gate)gates++;else bays++;
                Assert.GreaterOrEqual(joins.Count,2,id+" needs a way back");
                var reached=new HashSet<int>();
                var queue=new Queue<int>();
                void Visit(int k){if(mask.Contains(k)&&reached.Add(k))queue.Enqueue(k);}
                Visit(mask.First());
                while(queue.Count!=0)
                {
                    int k=queue.Dequeue();
                    Visit(k-1);Visit(k+1);Visit(k-Zone.Width);Visit(k+Zone.Width);
                }
                Assert.AreEqual(mask.Count,reached.Count,id+" disconnected path");
                // Check final access from the west edge. Creatures can move.
                var open=new HashSet<(int,int)>();
                var visit=new Queue<(int x,int y)>();
                void Step(int x,int y)
                {
                    var cell=z.GetCell(x,y);
                    if(cell==null||open.Contains((x,y))||cell.Objects.Any(e=>!e.HasPart<BrainPart>()
                        && (e.GetPart<PhysicsPart>()?.Solid==true||e.HasTag("Solid"))))return;
                    open.Add((x,y));visit.Enqueue((x,y));
                }
                Step(0,p.WestY);
                while(visit.Count>0)
                {
                    var (x,y)=visit.Dequeue();
                    Step(x+1,y);Step(x-1,y);Step(x,y+1);Step(x,y-1);
                }
                Assert.True(open.Contains((Zone.Width-1,p.EastY)),id+" east");
                Assert.True(open.Contains((p.NorthX,0)),id+" north");
                Assert.True(open.Contains((p.SouthX,Zone.Height-1)),id+" south");
                foreach(var e in z.GetReadOnlyEntities())
                {
                    if(e.BlueprintName is not ("Crate" or "Sack" or "BerryBush" or "StairsDown" or "RiverShrine")
                        && !e.HasPart<FieldHarvestPart>())continue;
                    var cell=z.GetEntityCell(e);
                    int x=cell.X,y=cell.Y;
                    Assert.True(open.Contains((x-1,y))||open.Contains((x+1,y))
                        ||open.Contains((x,y-1))||open.Contains((x,y+1)),id+" "+e.BlueprintName+" "+x+","+y);
                    access++;
                }
            }
            TestContext.WriteLine("Seed "+seed+" entrances "+gates+" bays "+bays+" accessible "+access);
            Assert.Positive(gates+bays);
        }

        [TestCase("Overworld.11.7.0")]
        [TestCase("Overworld.6.10.0")]
        [TestCase("Overworld.14.6.0")]
        [TestCase("Overworld.12.11.0")]
        [TestCase("Overworld.5.9.0")]
        public void ProtectedSitesDoNotGetTheRoadTreatment(string id)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone=manager.GetZone(id);
            Assert.NotNull(zone);
            Assert.False(zone.GetReadOnlyEntities().Any(e=>e.GetIntProperty(Stone)>0
                || e.GetIntProperty(Track)>0 || e.GetIntProperty(Height)>0));
        }
    }
}
