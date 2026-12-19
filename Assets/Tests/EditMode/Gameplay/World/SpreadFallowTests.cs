using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadFallowTests
    {
        const string Gate="Overworld.8.9.0",Island="Overworld.7.11.0",Hunt="Overworld.12.6.0";
        const string Cover="Spread.WovenHedge",Trail="Spread.CroftPath",Soil="Spread.CroftSoil";

        [TestCase(Gate,175,57,33)]
        [TestCase(Island,123,38,47)]
        [TestCase(Hunt,160,36,33)]
        public void OldFieldsKeepTheirOwners(string id,int thorns,int trees,int bushes)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=m.GetZone(id);
            var all=z.GetReadOnlyEntities().ToArray();
            bool At(int x,int y,string bp)=>z.GetCell(x,y,z.GetCell(x,y).IsFoundation ? WalkLevel.Upper : WalkLevel.Ground)
                .Objects.Any(e=>e.BlueprintName==bp);
            Assert.AreEqual(thorns,all.Count(e=>e.BlueprintName=="Hedge"));
            Assert.AreEqual(trees,all.Count(e=>e.BlueprintName=="Tree"));
            Assert.AreEqual(bushes,all.Count(e=>e.BlueprintName=="Bush"));
            bool Tread(int x,int y)=>z.GetCell(x,y).Objects.Any(e=>e.GetIntProperty(Trail)!=0);
            if(id==Gate)
            {
                Assert.True(At(34,13,"Sack")&&At(44,7,"BerryBush")&&At(54,5,"StairsDown"));
                Assert.True(Tread(40,8)&&Tread(34,12));
                Assert.False(Tread(24,12)||Tread(61,12),"the track should fade before the open lawns");
            }
            if(id==Island)
            {
                Assert.True(At(39,19,"Crate")&&At(54,15,"RiverShrine")&&At(22,6,"Signpost"));
                Assert.True(Tread(39,18),"return leg by the crate");
            }
            Assert.Greater(all.Count(e=>e.GetIntProperty(Soil)>0),110);
            Assert.Greater(all.Count(e=>e.GetIntProperty(Trail)>0),35);
            var screens=all.Where(e=>e.GetIntProperty(Cover)==2).ToList();
            if(id==Hunt)
            {
                Assert.IsEmpty(screens);
                Assert.AreEqual(2,m.Exploration.DispositionFor(id));
                Assert.True(all.Any(e=>e.BlueprintName=="Furrowstalker")&&all.Any(e=>e.BlueprintName=="ReedbackGrazer"));
                return;
            }
            Assert.That(screens.Count,Is.InRange(3,18));
            var thorn=screens.First(e=>{
                var (a,b)=z.GetEntityPosition(e);
                return !z.GetCell(a,b-1).BlocksMovement()&&!z.GetCell(a,b+1).BlocksMovement();
            });
            var (x,y)=z.GetEntityPosition(thorn);
            bool Sees()
            {
                FieldOfView.Compute(z,x,y-1,5);
                return z.GetCell(x,y+1).IsVisible;
            }
            Assert.False(Sees());
            Assert.False(AIHelpers.HasLineOfSight(z,x,y-1,x,y+1));
            Assert.True(z.RemoveEntity(thorn));
            Assert.AreSame(z,m.GetZone(id));
            Assert.True(Sees());
            Assert.True(AIHelpers.HasLineOfSight(z,x,y-1,x,y+1));
        }

        [Test]
        public void LastBlowInvalidatesDistantSightEvenAfterTheHedgeIsGone()
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=m.GetZone(Gate);
            // This is the renderer's dirtiness test before computing FOV.
            var version=typeof(Zone).GetProperty("WallLayoutVersion",
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            int Epoch()=>(int)version.GetValue(z);
            var hedge=z.GetCell(43,8).Objects.Single(e=>e.BlueprintName=="Hedge");
            Assert.AreEqual(2,hedge.GetIntProperty(Cover));
            var ordinary=z.GetReadOnlyEntities().First(e=>e.GetIntProperty(Cover)==1);
            int before=Epoch();
            Assert.True(z.RemoveEntity(ordinary));
            Assert.AreEqual(before,Epoch());
            // DestructionSystem marks the owner gone before zone removal.
            var body=hedge.GetPart<DestructiblePart>();
            body.HP=0;body.Gone=true;
            Assert.True(z.RemoveEntity(hedge));
            Assert.AreEqual(before+1,Epoch());
            Assert.False(z.GetCell(43,8).IsWall());
            body.HP=10;body.Gone=false;
            Assert.True(z.AddEntity(hedge,43,8));
            Assert.AreEqual(before+2,Epoch());
        }

        [TestCase(1)][TestCase(65)][TestCase(817)][TestCase(1729)][TestCase(3391)][TestCase(88041)]
        public void EveryTrackHasClearCrossingsAndReachableSupplies(int seed)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int runs=0,rings=0,stock=0,screens=0,hunts=0,gangs=0;
            foreach(var entry in m.Exploration.Entries)
            {
                string id=entry.ZoneID;
                if(!entry.PlacementEligible||entry.Family is not (SpreadExplorationFamily.None or SpreadExplorationFamily.WorkGang
                    or SpreadExplorationFamily.HuntThroughCover)||FormationSelector.For(BiomeType.Spread,id)!=Formation.Fallow
                    ||id is "Overworld.11.9.0" or "Overworld.12.10.0" or "Overworld.11.11.0" or "Overworld.1.6.0")continue;
                var plan=SpreadCompositionPlan.Create(id,seed,Formation.Fallow,entry.Topology);
                var z=m.GetZone(id);
                Assert.NotNull(z,id+" "+entry.Family+" cold generation refused");
                bool hunt=entry.Family==SpreadExplorationFamily.HuntThroughCover;
                if(hunt)hunts++;
                if(entry.Family==SpreadExplorationFamily.WorkGang)gangs++;
                var path=new HashSet<(int,int)>();
                var solids=new HashSet<(int,int)>();
                var supplies=new List<(int,int)>();
                int edges=0;
                foreach(var e in z.GetReadOnlyEntities())
                {
                    var (x,y)=z.GetEntityPosition(e);
                    if(!e.HasPart<BrainPart>()&&(e.HasTag("Solid")||e.GetPart<PhysicsPart>()?.Solid==true))solids.Add((x,y));
                    if(e.BlueprintName is "Sack" or "Crate" or "BerryBush" or "StairsDown" or "RiverShrine"
                        or "TokenDish" or "OverturnedCart" or "HollowStump" or "StrongBox")supplies.Add((x,y));
                    int height=e.GetIntProperty(Cover);
                    if(height>0)
                    {
                        Assert.False(hunt);
                        Assert.AreEqual("Hedge",e.BlueprintName);
                        if(height==2)screens++;
                    }
                    if(e.GetIntProperty("Spread.CroftPlant")!=0)Assert.False(hunt);
                    int mask=e.GetIntProperty(Trail);
                    if(mask==0)continue;
                    if(e.BlueprintName!="Grass"||z.TileState.Get(x,y) is {IsEmpty:false}||plan.IsLawn(x,y))
                        Assert.Fail(id+" invalid trail at "+x+","+y);
                    path.Add((x,y));
                    if((mask&2)!=0)edges++;
                    if((mask&4)!=0)edges++;
                }
                HashSet<(int,int)> Reach((int x,int y) first,bool trail)
                {
                    var seen=new HashSet<(int,int)>();
                    var queue=new Queue<(int,int)>();
                    void Visit(int a,int b)
                    {
                        if(z.GetCell(a,b)==null||trail&&!path.Contains((a,b))||solids.Contains((a,b))||!seen.Add((a,b)))return;
                        queue.Enqueue((a,b));
                    }
                    Visit(first.x,first.y);
                    while(queue.Count>0)
                    {
                        var (x,y)=queue.Dequeue();
                        Visit(x-1,y);Visit(x+1,y);Visit(x,y-1);Visit(x,y+1);
                    }
                    return seen;
                }
                SpreadFootpathChecks.Check(z,plan,path,Trail);
                Assert.Greater(path.Count,30,id);
                Assert.True(path.SetEquals(Reach(path.First(),true)),id+" broken trail");
                if(entry.Topology==SpreadExplorationTopology.BankCrossing)
                {
                    Assert.GreaterOrEqual(edges,path.Count,id+" needs an alternate path");
                    rings++;
                }
                else runs++;
                var reached=Reach((0,plan.WestY),false);
                Assert.True(path.IsSubsetOf(reached)&&reached.Contains((79,plan.EastY))
                    &&reached.Contains((plan.NorthX,0))&&reached.Contains((plan.SouthX,24)),id);
                foreach(var (x,y) in supplies)
                {
                    Assert.True(reached.Contains((x-1,y))||reached.Contains((x+1,y))
                        ||reached.Contains((x,y-1))||reached.Contains((x,y+1)),id+" no approach to "+x+","+y);
                    stock++;
                }
            }
            TestContext.WriteLine("Crofts "+seed+" lanes "+runs+" loops "+rings+" supplies "+stock+" tall "+screens+" hunts "+hunts+" gangs "+gangs);
            Assert.Positive(runs+rings);
        }

        [TestCase("Overworld.11.9.0")][TestCase("Overworld.9.4.0")][TestCase("Overworld.10.4.0")]
        [TestCase("Overworld.12.10.0")][TestCase("Overworld.11.11.0")][TestCase("Overworld.1.6.0")]
        [TestCase(Gate,false)]
        public void ExistingSitesAndLegacySeedsStayUntouched(string id,bool exploration=true)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,exploration);
            var all=m.GetZone(id).GetReadOnlyEntities();
            Assert.False(all.Any(e=>e.GetIntProperty(Soil)!=0||e.GetIntProperty(Trail)!=0
                ||e.GetIntProperty("Spread.CroftPlant")!=0||e.GetIntProperty(Cover)!=0));
        }
    }
}
