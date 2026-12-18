using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadHedgerowTests
    {
        const string Gate="Overworld.7.9.0", Corner="Overworld.9.7.0";
        const string Track="Spread.FieldWear", Tall="Spread.WovenHedge";
        const int W=Zone.Width,H=Zone.Height;
        const BindingFlags Local=BindingFlags.Instance|BindingFlags.NonPublic;

        [TestCase(Gate,SpreadExplorationFamily.OccupiedBank)]
        [TestCase(Corner,SpreadExplorationFamily.FieldPassage)]
        public void FreshEnclosuresKeepTheirAssignmentAndWorkingStock(string id,SpreadExplorationFamily family)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            Assert.True(manager.Exploration.TryGetPlacement(manager,id,out var entry));
            Assert.AreEqual(family,entry.Family);
            var z=manager.GetZone(id);
            var all=z.GetReadOnlyEntities().ToArray();
            Assert.AreEqual(2,manager.Exploration.DispositionFor(id));
            Assert.Greater(all.Count(e=>e.GetIntProperty(Track)>0),75);
            Assert.Greater(all.Count(e=>e.BlueprintName=="Hedge" && e.GetIntProperty(Tall)>0),60);
            Assert.False(all.Any(e=>e.BlueprintName is "RipeCropRow" or "CropRow"));
            if(id==Corner)Assert.AreEqual(1,all.Count(e=>e.BlueprintName is "SpreadFieldGate" or "GleanersBuckledWicket"));
            var stock=all.Where(e=>e.BlueprintName is "Sack" or "Crate").ToArray();
            Assert.IsNotEmpty(stock);
            foreach(var e in stock)
            {
                var at=z.GetEntityCell(e);
                Assert.LessOrEqual(all.Where(o=>o.GetIntProperty(Track)>0).Min(o=>{
                    var road=z.GetEntityCell(o);
                    return Math.Abs(road.X-at.X)+Math.Abs(road.Y-at.Y);
                }),5,e.BlueprintName+" at "+at.X+","+at.Y);
                Assert.GreaterOrEqual(new[]{z.GetCell(at.X-1,at.Y),z.GetCell(at.X+1,at.Y),
                    z.GetCell(at.X,at.Y-1),z.GetCell(at.X,at.Y+1)}.Count(c=>c!=null&&!c.BlocksMovement()),2);
            }
            Assert.AreSame(z,manager.GetZone(id));
        }

        [Test]
        public void TheTurnScreensTheYardOnlyWhileTheWovenHedgeStands()
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=manager.GetZone(Corner);
            bool Sees(int from,int to)
            {
                FieldOfView.Compute(z,from,8,10);
                return z.GetCell(to,8).IsVisible;
            }
            var hedge=z.GetCell(40,8).Objects.Single(o=>o.BlueprintName=="Hedge");
            Assert.AreEqual(2,hedge.GetIntProperty(Tall));
            var low=z.GetReadOnlyEntities().First(o=>o.BlueprintName=="Hedge" && o.GetIntProperty(Tall)==1);
            var at=z.GetEntityCell(low);
            FieldOfView.Compute(z,at.X-1,at.Y,5);
            Assert.True(z.GetCell(at.X+1,at.Y).IsVisible,"low woven edge");
            Assert.False(Sees(38,42));
            Assert.False(Sees(42,38));
            Assert.True(AIHelpers.HasLineOfSight(z,38,2,42,2));
            Assert.False(AIHelpers.HasLineOfSight(z,38,8,42,8));
            Assert.False(AIHelpers.HasLineOfSight(z,42,8,38,8));
            Assert.False(z.GetCell(40,8).IsWall());
            Assert.True(z.RemoveEntity(hedge));
            Assert.True(AIHelpers.HasLineOfSight(z,38,8,42,8));
            Assert.True(Sees(38,42));
            Assert.True(Sees(42,38));
            Assert.True(z.AddEntity(scope.Factory.CreateEntity("Hedge"),40,8));
            Assert.True(Sees(38,42),"ordinary low hedge");
            Assert.True(AIHelpers.HasLineOfSight(z,42,8,38,8));
            Assert.AreSame(z,manager.GetZone(Corner));
            Assert.True(Sees(42,38));
        }

        static HashSet<int> Reach(int start,Func<int,bool> pass)
        {
            var found=new HashSet<int>();
            var next=new Queue<int>();
            void Visit(int k) { if(pass(k) && found.Add(k))next.Enqueue(k); }
            Visit(start);
            while(next.Count>0)
            {
                int k=next.Dequeue();
                if(k%W>0)Visit(k-1);
                if(k%W<W-1)Visit(k+1);
                if(k>=W)Visit(k-W);
                if(k<W*(H-1))Visit(k+W);
            }
            return found;
        }

        [TestCase(1)]
        [TestCase(65)]
        [TestCase(817)]
        [TestCase(1729)]
        [TestCase(3391)]
        [TestCase(88041)]
        public void EveryHedgerowKeepsItsCrossingsShelterAndSecondWayThrough(int seed)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var arrange=typeof(SpreadCompositionPlan).GetMethod("ArrangeHedges",Local);
            Assert.NotNull(arrange);
            int gates=0,corners=0;
            var cells=Enumerable.Range(0,W*H).ToArray();
            foreach(var entry in manager.Exploration.Entries)
            {
                string id=entry.ZoneID;
                if(!entry.PlacementEligible || entry.Family==SpreadExplorationFamily.CollectorReturn || id=="Overworld.12.11.0" || id=="Overworld.1.6.0"
                    || FormationSelector.For(BiomeType.Spread,id)!=Formation.Hedgerow)continue;
                var p=SpreadCompositionPlan.Create(id,seed,Formation.Hedgerow,entry.Topology);
                var before=cells.Select(k=>p.ObjectAt(k%W,k/W)).ToArray();
                arrange.Invoke(p,null);
                var layout=typeof(SpreadCompositionPlan).GetProperty("Hedges",Local).GetValue(p);
                Assert.NotNull(layout,id);
                var wear=(Func<int,int,int>)layout.GetType().GetMethod("Wear",Local).CreateDelegate(typeof(Func<int,int,int>),layout);
                bool Pass(int k)=>p.ObjectAt(k%W,k/W) is not ("Hedge" or "Tree");
                bool Lane(int k)=>wear(k%W,k/W)!=0;
                var open=Reach(0,Pass);
                Assert.AreEqual(cells.Count(Pass),open.Count,id);
                foreach(int k in cells)
                {
                    int x=k%W,y=k/W;
                    var now=p.ObjectAt(x,y);
                    if((before[k] is "Tree" or "Bush" || p.IsApproach(x,y) || p.IsLawn(x,y)) && before[k]!=now)
                        Assert.Fail(id+" protected "+x+","+y);
                    int mark=wear(x,y);
                    if(mark==0)continue;
                    if(x<W-1 && y<H-1 && Lane(k+1) && Lane(k+W) && Lane(k+W+1))
                        Assert.Fail(id+" doubled track "+x+","+y);
                    if(now!=null || (mark&15)==0 || (mark&2)!=0 && (wear(x+1,y)&8)==0
                        || (mark&4)!=0 && (wear(x,y+1)&1)==0)Assert.Fail(id+" track "+x+","+y);
                }
                int west=p.WestY*W+1,east=p.EastY*W+W-2;
                var route=Reach(west,Lane);
                Assert.AreEqual(cells.Count(Lane),route.Count,id);
                Assert.True(route.Contains(east)&&route.Contains(W+p.NorthX)&&route.Contains((H-2)*W+p.SouthX),id);
                bool gate=Math.Abs(p.WestY-p.EastY)<=3;
                int outside=gate?22:2;
                if(gate)gates++;else corners++;
                Assert.True(Lane(outside*W+40),id);
                Assert.True(Reach(west,k=>Lane(k)&&(k%W!=40||k/W==outside)).Contains(east),id+" bypass");
                Assert.True(Reach(west,k=>Lane(k)&&(k%W!=40||k/W!=outside)).Contains(east),id+" inside");
            }
            TestContext.WriteLine("Seed "+seed+" gates "+gates+" corners "+corners);
            Assert.Positive(gates);
            Assert.Positive(corners);
        }

        [TestCase(1)]
        [TestCase(65)]
        [TestCase(1729)]
        public void ActualStockAndPlantsHaveAWalkUpFromTheBoundary(int seed)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int stock=0,plants=0;
            foreach(var entry in manager.Exploration.Entries)
            {
                string id=entry.ZoneID;
                if(!entry.PlacementEligible || entry.Family==SpreadExplorationFamily.CollectorReturn || id=="Overworld.12.11.0" || id=="Overworld.1.6.0"
                    || FormationSelector.For(BiomeType.Spread,id)!=Formation.Hedgerow)continue;
                var z=manager.GetZone(id);
                // Count a creature as movable, but leave solid props, gates
                // and the container itself in the way.
                bool Walk(int k)=>!z.GetCell(k%W,k/W).Objects.Any(e=>!e.HasPart<BrainPart>()
                    && (e.GetPart<PhysicsPart>()?.Solid==true || e.HasTag("Solid") || e.GetPart<DoorPart>()?.IsClosed==true));
                var reached=Reach(0,Walk);
                foreach(var e in z.GetReadOnlyEntities())
                {
                    if(e.BlueprintName is "Crate" or "Sack")stock++;
                    else if(e.BlueprintName is "BerryBush" or "RipeCropRow" || e.HasPart<FieldHarvestPart>())plants++;
                    else continue;
                    var at=z.GetEntityCell(e);
                    int k=at.X+at.Y*W;
                    Assert.True(reached.Contains(k-W)||reached.Contains(k+W)
                        || at.X>0&&reached.Contains(k-1)||at.X<W-1&&reached.Contains(k+1),
                        id+" "+e.BlueprintName+" "+at.X+","+at.Y);
                }
            }
            TestContext.WriteLine("Seed "+seed+" stock "+stock+" plants "+plants);
            Assert.Positive(stock);
            Assert.Positive(plants);
        }

        [Test]
        public void SameGateAddressRetainsTheOriginalCollectorLandscapeInAnotherWorld()
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,1729,true);
            Assert.AreEqual(SpreadExplorationFamily.CollectorReturn,manager.Exploration.Find(Gate).Family);
            var all=manager.GetZone(Gate).GetReadOnlyEntities();
            Assert.True(all.Any(e=>e.BlueprintName=="Hedge"));
            Assert.False(all.Any(e=>e.GetIntProperty(Tall)!=0 || e.GetIntProperty(Track)!=0));
        }

        [TestCase("Overworld.12.11.0")]
        [TestCase("Overworld.11.8.0")]
        [TestCase("Overworld.1.6.0")]
        [TestCase("Overworld.5.9.0")]
        [TestCase("Overworld.12.7.0")]
        public void ProtectedOrUnrelatedPlacesCannotOptIn(string id)
        {
            var type=typeof(SpreadCompositionPlan).Assembly.GetType("CavesOfOoo.Core.SpreadHedgerowLayout",true);
            var eligible=(Func<string,SpreadExplorationTopology,bool>)type.GetMethod("Eligible",BindingFlags.Static|BindingFlags.NonPublic)
                .CreateDelegate(typeof(Func<string,SpreadExplorationTopology,bool>));
            Assert.True(eligible(Gate,SpreadExplorationTopology.BankCrossing));
            Assert.False(eligible(Gate,SpreadExplorationTopology.Legacy));
            Assert.False(eligible(id,SpreadExplorationTopology.BankCrossing));
        }
    }
}
