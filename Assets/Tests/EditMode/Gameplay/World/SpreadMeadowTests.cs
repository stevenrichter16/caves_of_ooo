using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadMeadowTests
    {
        const string Grove="Overworld.10.9.0", Rise="Overworld.9.9.0";
        const string Bank="Spread.BellBank", Trail="Spread.MeadowPath";
        static bool Flower(Entity e)=>e.BlueprintName=="CharmFlowers";

        [TestCase(Grove,191)]
        [TestCase(Rise,339)]
        public void ExistingStockAndAllLastingFlowersSurvive(string id,int count)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=m.GetZone(id);
            var all=z.GetReadOnlyEntities().ToArray();
            Assert.AreEqual(count,all.Count(Flower));
            Assert.AreEqual(count,all.Count(e=>Flower(e)&&e.GetIntProperty(Bank)>0));
            Assert.False(all.Any(e=>e.BlueprintName=="FlowerField"));
            // Stock identity and map coordinates survive a lift. Its physical
            // floor must agree with the supporting terrain.
            bool At(int x,int y,string bp)=>z.GetCell(x,y,z.GetCell(x,y).IsFoundation ? WalkLevel.Upper : WalkLevel.Ground)
                .Objects.Any(e=>e.BlueprintName==bp);
            if(id==Grove)
            {
                Assert.AreEqual(2,m.Exploration.DispositionFor(id));
                Assert.True(At(60,6,"StairsDown")&&At(54,17,"Sack")&&At(4,10,"BerryBush"));
                Assert.True(At(16,20,"HollowStump")&&At(8,21,"Signpost"));
                Assert.AreEqual(2,all.Count(e=>e.BlueprintName=="Viper"));
                Assert.True(z.GetCell(53,17).Objects.Any(e=>e.GetIntProperty(Trail)!=0));
            }
            else
            {
                Assert.True(At(11,3,"OverturnedCart")&&At(10,3,"Sack")&&At(11,4,"StrongBox"));
                Assert.True(At(30,7,"Signpost")&&At(31,7,"TokenDish")&&At(75,8,"RiverShrine"));
                Assert.True(At(42,8,"SteamVent")&&At(70,4,"Crate"));
                Assert.True(all.Any(e=>e.BlueprintName=="Tree"&&e.GetIntProperty(Bank)==3));
            }
            var f=all.First(Flower);
            var at=z.GetEntityCell(f);
            z.RemoveEntity(f);
            Assert.AreSame(z,m.GetZone(id));
            Assert.False(at.Objects.Any(Flower));
            Assert.AreEqual(count-1,z.GetReadOnlyEntities().Count(Flower));
        }

        [TestCase(1)][TestCase(65)][TestCase(817)][TestCase(1729)][TestCase(3391)][TestCase(88041)]
        public void FootwaysConnectThroughTheDriftsAndRespectAllFourCrossings(int seed)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int groves=0,rises=0,stock=0,bells=0;
            foreach(var entry in m.Exploration.Entries)
            {
                string id=entry.ZoneID;
                if(!entry.PlacementEligible||entry.Family is not (SpreadExplorationFamily.None or SpreadExplorationFamily.SnakeForage)
                    ||FormationSelector.For(BiomeType.Spread,id)!=Formation.FlowerMeadow
                    ||id is "Overworld.12.10.0" or "Overworld.11.11.0" or "Overworld.1.6.0")continue;
                var plan=SpreadCompositionPlan.Create(id,seed,Formation.FlowerMeadow,entry.Topology);
                var z=m.GetZone(id);
                bool ring=plan.Landscape=="crescent hollow";
                if(ring)groves++;else rises++;
                int original=0,changed=0;
                var track=new HashSet<(int,int)>();
                for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
                {
                    var c=z.GetCell(x,y);
                    string prior=plan.ObjectAt(x,y);
                    if(prior=="CharmFlowers")original++;
                    if(prior is "Tree" or "Bush" && !c.Objects.Any(e=>e.BlueprintName==prior))Assert.Fail(id+" lost "+prior);
                    var flower=(c.IsFoundation ? z.GetCell(x,y,WalkLevel.Upper) : c).Objects.SingleOrDefault(Flower);
                    if(flower!=null)
                    {
                        bells++;
                        if(prior!="CharmFlowers")changed++;
                        if(plan.IsApproach(x,y)||plan.IsLawn(x,y)||flower.HasPart<LifespanPart>()||flower.HasPart<FlowerCharmPart>()
                            ||flower.GetIntProperty(Bank)!=(ring?2:1))Assert.Fail(id+" invalid bells at "+x+","+y+" bank "+flower.GetIntProperty(Bank)+" approach "+plan.IsApproach(x,y));
                    }
                    if(!c.Objects.Any(e=>e.GetIntProperty(Trail)>0))continue;
                    if(flower!=null||c.BlocksMovement()||z.TileState.Get(x,y) is {IsEmpty:false})
                        Assert.Fail(id+" occluded path at "+x+","+y);
                    track.Add((x,y));
                }
                Assert.AreEqual(original,z.GetReadOnlyEntities().Count(Flower),id);
                Assert.Greater(changed,original/5,id);
                SpreadFootpathChecks.Check(z,plan,track,Trail);
                Assert.Greater(track.Count,28,id);
                var reached=new HashSet<(int,int)>();
                void Flood((int x,int y) first,bool trail)
                {
                    reached.Clear();
                    var q=new Queue<(int x,int y)>();
                    void Step(int x,int y)
                    {
                        if(reached.Contains((x,y)))return;
                        var c=z.GetCell(x,y);
                        if(c==null||trail&&!track.Contains((x,y))||c.Objects.Any(e=>!e.HasPart<BrainPart>()
                            && (e.HasTag("Solid")||e.GetPart<PhysicsPart>()?.Solid==true)))return;
                        reached.Add((x,y));q.Enqueue((x,y));
                    }
                    Step(first.x,first.y);
                    while(q.Count>0)
                    {
                        var (x,y)=q.Dequeue();
                        Step(x-1,y);Step(x+1,y);Step(x,y-1);Step(x,y+1);
                    }
                }
                Flood(track.First(),true);
                Assert.AreEqual(track.Count,reached.Count,id+" broken path");
                Flood((0,plan.WestY),false);
                Assert.True(track.IsSubsetOf(reached)&&reached.Contains((79,plan.EastY))
                    &&reached.Contains((plan.NorthX,0))&&reached.Contains((plan.SouthX,24)),id);
                foreach(var e in z.GetReadOnlyEntities())
                {
                    if(e.BlueprintName is not ("Sack" or "Crate" or "BerryBush" or "StairsDown" or "RiverShrine"
                        or "TokenDish" or "OverturnedCart" or "HollowStump" or "StrongBox"))continue;
                    var (x,y)=z.GetEntityPosition(e);
                    Assert.True(reached.Contains((x-1,y))||reached.Contains((x+1,y))
                        ||reached.Contains((x,y-1))||reached.Contains((x,y+1)),id+" "+e.BlueprintName);
                    stock++;
                }
            }
            TestContext.WriteLine("Meadows "+seed+" groves "+groves+" rises "+rises+" reached "+stock+" bells "+bells);
            Assert.Positive(groves+rises);
        }

        [TestCase("Overworld.12.10.0")][TestCase("Overworld.11.11.0")]
        [TestCase("Overworld.9.1.0")][TestCase("Overworld.12.11.0")][TestCase("Overworld.1.6.0")]
        public void ProtectedLocationsKeepTheirExistingArtAndLand(string id)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            Assert.False(m.GetZone(id).GetReadOnlyEntities().Any(e=>e.GetIntProperty(Bank)!=0||e.GetIntProperty(Trail)!=0));
        }
    }
}
