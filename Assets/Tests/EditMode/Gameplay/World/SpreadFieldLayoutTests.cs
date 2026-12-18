using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadFieldLayoutTests
    {
        private const string Track = "Spread.FieldWear";
        const string Lane="Overworld.12.7.0", Yards="Overworld.7.10.0", Third="Overworld.7.13.0";

        [TestCase(Lane,212,3)]
        [TestCase(Yards,147,1)]
        [TestCase(Third,209,3)]
        public void FreshFieldsConnectTheWorkAndRetainTheHarvest(string id,int total,int ripe)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=manager.GetZone(id);
            var all=z.GetReadOnlyEntities().ToArray();
            var beds=all.Where(e=>e.BlueprintName is "CropRow" or "RipeCropRow").ToArray();
            var tracks=all.Where(e=>e.GetIntProperty(Track)>0).ToArray();
            var sacks=all.Where(e=>e.BlueprintName is "Sack" or "Crate").ToArray();
            Assert.AreEqual(total,beds.Length);
            Assert.AreEqual(ripe,beds.Count(e=>e.BlueprintName=="RipeCropRow"));
            Assert.GreaterOrEqual(tracks.Length,52,"No visible way through the working field");
            Assert.GreaterOrEqual(all.Count(e=>e.BlueprintName=="Hedge"),8);
            foreach(var e in tracks)Assert.AreEqual("Grass",e.BlueprintName);
            foreach(var e in all.Where(o=>o.BlueprintName is "CopperPipe" or "PeatBog" or "SteamVent" or "BrinePool"))
            {
                var spot=z.GetEntityCell(e);
                Assert.False(spot.Objects.Any(o=>o.BlueprintName is "RipeCropRow" or "CropRow" or "Hedge"
                    || o.GetIntProperty(Track)>0),"Terrain overlapped the field at "+spot.X+","+spot.Y);
            }
            Assert.True(sacks.Length>0);
            foreach(var c in sacks)
            {
                var spot=z.GetEntityCell(c);
                int Distance(Entity other)
                {
                    var at=z.GetEntityCell(other);
                    return Math.Abs(at.X-spot.X)+Math.Abs(at.Y-spot.Y);
                }
                Assert.LessOrEqual(beds.Min(Distance),3,c.BlueprintName+" at "+spot.X+","+spot.Y);
                Assert.LessOrEqual(tracks.Min(Distance),6);
            }
            Assert.AreSame(z,manager.GetZone(id));
        }

        // The recipe is generation-only. Inspect it without adding an API
        // that could authorize rearranging a live field.
        const System.Reflection.BindingFlags Hidden=System.Reflection.BindingFlags.NonPublic;
        const System.Reflection.BindingFlags Local=Hidden|System.Reflection.BindingFlags.Instance;
        static readonly Type Layout=typeof(SpreadCompositionPlan).Assembly.GetType("CavesOfOoo.Core.SpreadFieldLayout",true);
        static readonly Func<string,SpreadExplorationTopology,bool> Eligible=
            (Func<string,SpreadExplorationTopology,bool>)Layout.GetMethod("Eligible",Hidden|System.Reflection.BindingFlags.Static)
                .CreateDelegate(typeof(Func<string,SpreadExplorationTopology,bool>));

        [TestCase(1)]
        [TestCase(65)]
        [TestCase(817)]
        [TestCase(1729)]
        [TestCase(3391)]
        [TestCase(88041)]
        public void EveryOrdinaryFieldKeepsItsAccessAndYield(int seed)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var entries=SpreadExplorationPlan.Create(manager).Entries;
            var shapes=new HashSet<string>();
            int count=0;
            foreach(var entry in entries)
            {
                if(!entry.PlacementEligible || !Eligible(entry.ZoneID,entry.Topology))continue;
                var plan=SpreadCompositionPlan.Create(entry.ZoneID,seed,Formation.FieldStrips,entry.Topology);
                const int w=Zone.Width,h=Zone.Height;
                int[] cells=Enumerable.Range(0,w*h).ToArray();
                var original=cells.Select(k=>plan.ObjectAt(k%w,k/w)).ToArray();
                var beds=cells.Where(k=>original[k]=="CropRow").ToArray();
                int budget=plan.Condition=="tended"?3:plan.Condition=="returning scrub"?2:1;
                var ripe=new HashSet<int>(beds.OrderBy(k=>plan.Roll(k%w,k/w,409)).Take(budget));
                typeof(SpreadCompositionPlan).GetMethod("ArrangeFields",Local).Invoke(plan,new object[]{ripe});
                var layout=typeof(SpreadCompositionPlan).GetProperty("Fields",Local).GetValue(plan);
                shapes.Add(Layout.GetField("Pattern",Local).GetValue(layout).ToString());
                var wear=(Func<int,int,int>)Layout.GetMethod("Wear",Local).CreateDelegate(typeof(Func<int,int,int>),layout);
                int after=0,marks=0;
                foreach(int k in cells)
                {
                    int x=k%w,y=k/w;
                    string current=plan.ObjectAt(x,y);
                    if(current=="CropRow")after++;
                    if(ripe.Contains(k) || plan.IsApproach(x,y) || plan.IsLawn(x,y)
                        || original[k]!=null && original[k]!="CropRow" || x<2 || y<2 || x>w-3 || y>h-3)
                        if(original[k]!=current)Assert.Fail(entry.ZoneID+" lost original "+x+","+y);
                    int mask=wear(x,y);
                    if(mask==0)continue;
                    marks++;
                    if(current!=null || (mask&15)==0 || mask>63 || (mask>>4)!=2 && ((mask&2)!=0 && (wear(x+1,y)&8)==0
                        || (mask&4)!=0 && (wear(x,y+1)&1)==0))
                        Assert.Fail(entry.ZoneID+" broken join "+x+","+y);
                }
                Assert.AreEqual(beds.Length,after,entry.ZoneID);
                Assert.Greater(marks,45,entry.ZoneID);
                var reached=new HashSet<int>();
                var next=new Queue<int>();
                bool Pass(int k)=>plan.ObjectAt(k%w,k/w) is not ("Hedge" or "Tree");
                void Visit(int k) { if(Pass(k) && reached.Add(k))next.Enqueue(k); }
                Visit(0);
                while(next.Count>0)
                {
                    int k=next.Dequeue();
                    if(k%w>0)Visit(k-1);
                    if(k%w<w-1)Visit(k+1);
                    if(k>=w)Visit(k-w);
                    if(k<w*(h-1))Visit(k+w);
                }
                Assert.AreEqual(cells.Count(Pass),reached.Count,entry.ZoneID);
                count++;
            }
            TestContext.WriteLine("Fields checked "+count+" shapes "+shapes.Count);
            Assert.Greater(count,2);
            if(seed==65)Assert.AreEqual(3,shapes.Count);
        }

        [Test]
        public void NeverRearrangeNellaOldWorldsOrNeighbours()
        {
            Assert.False(Eligible(Lane,SpreadExplorationTopology.Legacy));
            Assert.False(Eligible("Overworld.11.8.0",SpreadExplorationTopology.OffsetLanes));
            Assert.False(Eligible("Overworld.12.7.1",SpreadExplorationTopology.BankCrossing));
            Assert.False(Eligible(ReferenceGladePlan.ZoneID,SpreadExplorationTopology.BrokenEnclosures));
        }

        [TestCase(Lane)]
        [TestCase(Yards)]
        [TestCase(Third)]
        public void MoreTerrainRollsCannotChangeWhoLivesHere(string id)
        {
            using var scope=new DensityLootTestScope();
            string[] Residents(int extraSteps)
            {
                var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
                var method=typeof(OverworldZoneManager).GetMethod("GetPipelineForZone",Local);
                var pipeline=(ZoneGenerationPipeline)method.Invoke(manager,new object[]{id});
                var field=pipeline.Builders.OfType<SpreadCompositionBuilder>().Single();
                var population=pipeline.Builders.OfType<PopulationBuilder>().Single();
                var z=new Zone(id);
                var rng=new Random(451);
                Assert.True(field.BuildZone(z,scope.Factory,rng));
                for(int i=0;i<extraSteps;i++)rng.Next();
                Assert.True(population.BuildZone(z,scope.Factory,rng));
                return z.GetReadOnlyEntities().Where(e=>e.HasTag("Creature") || e.HasPart<BrainPart>())
                    .Select(e=>e.BlueprintName).OrderBy(name=>name).ToArray();
            }
            var expected=Residents(0);
            Assert.IsNotEmpty(expected);
            CollectionAssert.AreEqual(expected,Residents(13));
            CollectionAssert.AreEqual(expected,Residents(35));
        }
    }
}
