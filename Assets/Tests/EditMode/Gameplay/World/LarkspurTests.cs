using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class LarkspurTests : FiftyWorldFixture
    {
        const WalkLevel High=WalkLevel.Upper;
        static Cell[] Upper(Zone z)=>z.Cells.Cast<Cell>()
            .Select(c=>z.GetCell(c.X,c.Y,High)).Where(c=>c!=null).ToArray();

        [TestCase(10,39,8,"AlchemyShelf","Antidote",88)]
        [TestCase(11,18,16,"WoodenBarrel","LanternOil",45)]
        public void ClimbUseAndReload(int x,int u,int v,string fixture,string goods,int area)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var id=WorldMap.ToZoneID(x,1);
            var z=w.GetZone(id);
            w.SetActiveZone(z);
            Assert.True(z.HasLarkspur);
            Assert.AreEqual(x==11,z.HasLampWalk);
            Assert.AreEqual(area,Upper(z).Length);
            Assert.AreEqual(3,Feet(z).Length);
            var actor=scope.Factory.CreateEntity("Player");
            foreach(var foot in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(foot.X,foot.Y,out var t));
                int dx=t.x-foot.X,dy=t.y-foot.Y;
                Assert.True(z.AddEntity(actor,foot.X,foot.Y));
                Assert.True(MovementSystem.TryMove(actor,z,dx,dy));
                var top=z.GetCell(t.x,t.y,High);
                Assert.AreSame(top,z.GetEntityCell(actor));
                Assert.False(z.RemoveEntity(z.GetCell(t.x,t.y).Objects[0]));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,foot.X,foot.Y));
                Assert.False(MovementSystem.TryMove(actor,z,-dx,-dy));
                Assert.True(Dry(z,top,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(actor,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(actor));
                Assert.True(z.RemoveEntity(actor));
            }
            if(x==10)
            {
                Assert.AreEqual(2,Upper(z).SelectMany(c=>c.Objects).Count(o=>o.HasPart<DoorPart>()));
                Assert.True(z.GetCell(45,7).Objects.Any(o=>o.BlueprintName=="Crate"));
                Assert.True(z.AddEntity(actor,44,11));
                for(int j=0;j<2;j++)Assert.True(MovementSystem.TryMove(actor,z,0,-1));
                for(int j=0;j<5;j++)Assert.True(MovementSystem.TryMove(actor,z,-1,0));
            }
            else
            {
                Assert.True(z.GetCell(12,22,High).Objects.Any(o=>o.BlueprintName=="Torch"));
                Assert.True(z.GetCell(16,16,High).Objects.Any(o=>o.BlueprintName=="Hatchet"));
                Assert.True(z.AddEntity(actor,8,21));
                for(int j=0;j<8;j++)Assert.True(MovementSystem.TryMove(actor,z,1,0));
                for(int j=0;j<4;j++)Assert.True(MovementSystem.TryMove(actor,z,0,-1));
                for(int j=0;j<2;j++)Assert.True(MovementSystem.TryMove(actor,z,1,0));
            }
            Assert.AreSame(z.GetCell(u,v+1,High),z.GetEntityCell(actor));
            ContainerPart Storage(Zone map)=>map.GetCell(u,v,High).Objects.Single(o=>o.BlueprintName==fixture).GetPart<ContainerPart>();
            var stock=Storage(z);
            var item=stock.Contents.Single(o=>o.BlueprintName==goods);
            Assert.True(stock.RemoveItem(item));
            Assert.True(actor.GetPart<InventoryPart>().AddObject(item));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("larkspur","test",w,null,actor).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(id);
            Assert.True(loaded.HasLarkspur);
            Assert.AreEqual(x==11,loaded.HasLampWalk);
            Assert.AreSame(loaded.GetCell(u,v+1,High),loaded.GetEntityCell(state.Player));
            Assert.True(state.Player.GetPart<InventoryPart>().Objects.Any(o=>o.BlueprintName==goods));
            Assert.IsEmpty(Storage(loaded).Contents);
            var reach=Dry(loaded,loaded.GetEntityCell(state.Player),false);
            Assert.AreEqual(3,Feet(loaded).Length);
            foreach(var f in Feet(loaded))
            {
                Assert.True(reach.Contains(f));
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
            }
        }

        [Test]
        public void CaveLandsBesideLivingHedgeAndComesBackToTheSameSquare()
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var id=WorldMap.ToZoneID(11,1);
            var z=w.GetZone(id);
            Assert.AreEqual(159,z.GetReadOnlyEntities().Count(e=>e.BlueprintName=="Hedge"));
            Assert.True(z.GetCell(9,20).Objects.Any(o=>o.BlueprintName=="Hedge"));
            var landing=z.GetCell(8,20);
            Assert.False(landing.BlocksMovement());
            Assert.True(landing.Objects.Any(o=>o.HasPart<StairsDownPart>()));
            var below=WorldMap.GetZoneBelow(id);
            var edge=w.GetConnectionsTo(below,"StairsDown").Single();
            Assert.AreEqual((8,20),(edge.SourceX,edge.SourceY));
            Assert.AreEqual((8,20),(edge.TargetX,edge.TargetY));
            Assert.True(w.GetZone(below).GetCell(8,20).Objects.Any(o=>o.HasPart<StairsUpPart>()));
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void AfterPopulationKeepEveryApproachAndGroundRoute(int seed)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int fields=0,meadows=0,lamps=0,herbs=0,previous=0,caves=0;
            foreach(var e in w.Exploration.Entries)
            {
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy)continue;
                var layout=FormationSelector.For(BiomeType.Spread,e.ZoneID);
                if(layout==Formation.Fallow && e.Family==SpreadExplorationFamily.None)fields++;
                else if(layout==Formation.FlowerMeadow && e.Family==SpreadExplorationFamily.SnakeForage)meadows++;
                else continue;
                var z=w.GetZone(e.ZoneID);
                if(!z.HasLarkspur)
                {
                    if(z.UpperLayout!=null)previous++;
                    continue;
                }
                if(z.HasLampWalk)lamps++;else herbs++;
                var p=SpreadCompositionPlan.Create(e.ZoneID,seed,layout,e.Topology);
                var low=Dry(z,z.GetCell(0,p.WestY),true);
                foreach(var exit in new[]{z.GetCell(79,p.EastY),z.GetCell(p.NorthX,0),z.GetCell(p.SouthX,24),z.GetCell(40,12)})
                    Assert.True(low.Contains(exit),e.ZoneID);
                var both=Dry(z,z.GetCell(0,p.WestY),false);
                foreach(var c in Upper(z))
                {
                    if(!c.BlocksMovement())Assert.True(both.Contains(c),e.ZoneID);
                    var b=z.GetCell(c.X,c.Y);
                    if(!b.IsFoundation)Assert.True(b.Objects.Any(o=>o.BlueprintName=="Hedge"),e.ZoneID);
                }
                var stock=Upper(z).SelectMany(c=>c.Objects).ToArray();
                if(z.HasLampWalk)
                {
                    Assert.True(stock.Any(o=>o.BlueprintName=="Torch") && stock.Any(o=>o.BlueprintName=="Hatchet"));
                    Assert.AreEqual(2,Upper(z).Count(c=>!z.GetCell(c.X,c.Y).IsFoundation));
                }
                else if(z.Pollen==Zone.PollenSite.Forage)
                {
                    // The crescent shares the meadow art. Its flower drift
                    // stays below and the high route supplies a descent.
                    var flowers=z.GetReadOnlyEntities().Where(o=>o.BlueprintName=="CharmFlowers").ToArray();
                    Assert.GreaterOrEqual(flowers.Length,5);
                    Assert.True(flowers.All(o=>z.GetEntityCell(o).Level==WalkLevel.Ground));
                    Assert.True(stock.Any(o=>o.BlueprintName=="Torch"));
                    foreach(var pair in new[]{("AlchemyShelf","Antidote"),("WoodenBarrel","LanternOil")})
                        Assert.AreEqual(pair.Item2,stock.Single(o=>o.BlueprintName==pair.Item1)
                            .GetPart<ContainerPart>().Contents.Single().BlueprintName);
                }
                else
                {
                    Assert.True(stock.Any(o=>o.BlueprintName=="Antidote" || o.BlueprintName=="AlchemyShelf"));
                    Assert.GreaterOrEqual(stock.Count(o=>o.BlueprintName=="CharmFlowers"),5);
                }
                Assert.AreEqual(3,Feet(z).Length);
                foreach(var stair in z.GetReadOnlyEntities().Where(o=>o.HasPart<StairsDownPart>()))
                {
                    caves++;
                    Assert.True(low.Contains(z.GetEntityCell(stair)),e.ZoneID);
                }
            }
            TestContext.WriteLine($"Larkspur {seed} lamps {lamps}/{fields} herbs {herbs}/{meadows} prior {previous} caves {caves}");
        }
    }
}
