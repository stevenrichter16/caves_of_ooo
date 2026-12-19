using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // Check the finished village approaches after the actual owners, passages
    // and rolled stock have landed. A scuffed turning area isn't a lane.
    public sealed class SpreadFarmTrackTests
    {
        const string Wear="Spread.FieldWear", Finish="Spread.FarmTread";
        const int W=Zone.Width,H=Zone.Height;
        static readonly int[] Steps={-W,1,W,-1};

        [TestCase("Overworld.7.10.0",10,15,10)]
        [TestCase("Overworld.7.9.0",24,0,5)]
        [TestCase("Overworld.7.9.0",23,24,5)]
        [TestCase("Overworld.8.7.0",46,6,0)]
        public void FarmTrackRefinement(string id,int x,int y,int expected)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var c=m.GetZone(id).GetCell(x,y);
            int mark=c.Objects.Single(e=>e.BlueprintName=="Grass").GetIntProperty(Wear);
            Assert.AreEqual(expected,mark&15);
        }

        [TestCase(1)][TestCase(65)][TestCase(817)]
        [TestCase(1729)][TestCase(3391)][TestCase(88041)]
        public void FollowTheRutsToActualStops(int seed)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var errors=new List<string>();
            int farms=0,holdings=0,bays=0,stock=0;
            foreach(var e in manager.Exploration.Entries)
            {
                string id=e.ZoneID;
                if(!e.PlacementEligible||e.Topology==SpreadExplorationTopology.Legacy
                    ||id==ReferenceGladePlan.ZoneID||id is "Overworld.11.8.0" or "Overworld.1.6.0" or "Overworld.12.11.0")continue;
                var type=FormationSelector.For(BiomeType.Spread,id);
                bool hedge=type==Formation.Hedgerow,road=type==Formation.OldRoad;
                if(hedge&&e.Family!=SpreadExplorationFamily.CollectorReturn)holdings++;
                else if(type==Formation.FieldStrips)farms++;
                else if(road&&e.Family is SpreadExplorationFamily.None or SpreadExplorationFamily.RoadSpill
                    or SpreadExplorationFamily.RoadsideExchange)bays++;
                else continue;
                var p=SpreadCompositionPlan.Create(id,seed,type,e.Topology);
                var zone=manager.GetZone(id);
                var track=new Dictionary<int,int>();
                var stops=new HashSet<int>();
                var stones=new HashSet<int>();
                var exits=new HashSet<int>();
                if(!road){exits.Add(p.WestY*W);exits.Add(p.EastY*W+W-1);}
                if(hedge){exits.Add(p.NorthX);exits.Add(W*(H-1)+p.SouthX);}
                foreach(var entity in zone.GetReadOnlyEntities())
                {
                    var (x,y)=zone.GetEntityPosition(entity);
                    int k=y*W+x,wear=entity.GetIntProperty(Wear);
                    if(entity.BlueprintName is "Sack" or "Crate" or "StairsDown" or "StrongBox")stops.Add(k);
                    if(entity.BlueprintName=="RoadStone")stones.Add(k);
                    if(wear>0&&wear/16!=2)track.Add(k,wear&15);
                }
                void Fail(string reason)=>errors.Add(id+" "+type+" "+reason);
                if(track.Count==0){Fail("no track");continue;}
                if(!exits.IsSubsetOf(track.Keys))Fail("lost crossing");
                int links=0,mouths=0;
                var queue=new Queue<int>();
                var seen=new HashSet<int>();
                queue.Enqueue(track.Keys.First());
                while(queue.Count>0)
                {
                    int k=queue.Dequeue();
                    if(!seen.Add(k))continue;
                    int mask=0,degree=0;
                    bool service=false;
                    for(int i=0;i<4;i++)
                    {
                        bool border=i==0&&k<W||i==1&&k%W==W-1||i==2&&k>=W*(H-1)||i==3&&k%W==0;
                        if(border)
                        {
                            if(!exits.Contains(k))Fail("unplanned crossing");
                            mask|=1<<i;
                            continue;
                        }
                        int n=k+Steps[i];
                        if(stops.Contains(n))service=true;
                        if(track.ContainsKey(n))
                        {
                            links++;degree++;mask|=1<<i;queue.Enqueue(n);
                        }
                        else if(stones.Contains(n)&&(track[k]&(1<<i))!=0){mouths++;mask|=1<<i;degree++;}
                    }
                    if(mask!=track[k])Fail("join "+k%W+","+k/W);
                    if(degree<2&&!exits.Contains(k))
                    {
                        if(service)stock++;
                        else Fail("blind end "+k%W+","+k/W);
                    }
                    if(k%W!=W-1&&track.ContainsKey(k+1)&&track.ContainsKey(k+W)&&track.ContainsKey(k+W+1))
                        Fail("square "+k%W+","+k/W);
                }
                if(road&&mouths<2)Fail("no road return");
                if(seen.Count!=track.Count)Fail("broken "+seen.Count+"/"+track.Count);
                if(links/2!=seen.Count-(hedge?0:1))Fail("wrong number of circuits");
            }
            TestContext.WriteLine($"Seed {seed} fields {farms} holdings {holdings} roads {bays} service ends {stock} errors {errors.Count}");
            Assert.IsEmpty(errors.Take(12).ToArray());
            Assert.Positive(farms);Assert.Positive(holdings);Assert.Positive(bays);Assert.Positive(stock);
        }

        [TestCase(65,"Overworld.6.15.0",66,12)]
        [TestCase(1729,"Overworld.13.11.0",52,3)]
        public void AnOptionalDescentKeepsBothApproaches(int seed,string id,int x,int y)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var zone=manager.GetZone(id);
            var c=zone.GetCell(x,y);
            Assert.IsTrue(c.Objects.Any(e=>e.BlueprintName=="StairsDown"&&e.HasPart<StairsDownPart>()));
            Assert.IsFalse(c.BlocksMovement());
            int mask=c.Objects.Single(e=>e.BlueprintName=="Grass").GetIntProperty(Wear)&15;
            Assert.That(mask,Is.EqualTo(5).Or.EqualTo(10));
        }

        [TestCase("Overworld.12.7.0",true)][TestCase("Overworld.7.9.0",true)]
        [TestCase("Overworld.8.7.0",true)][TestCase("Overworld.11.8.0",false)]
        [TestCase("Overworld.12.11.0",false)][TestCase("Overworld.1.6.0",false)]
        public void FreshTreadOnlyBelongsToOrdinaryWornGround(string id,bool marked)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone=manager.GetZone(id);
            int count=0;
            foreach(var o in zone.GetReadOnlyEntities())
            {
                int flag=o.GetIntProperty(Finish);
                if(o.GetIntProperty(Wear)==0&&flag==0)continue;
                Assert.AreEqual("Grass",o.BlueprintName);
                Assert.Positive(o.GetIntProperty(Wear));
                Assert.AreEqual(1,flag);
                count++;
            }
            Assert.AreEqual(marked,count>0);
        }
    }
}
