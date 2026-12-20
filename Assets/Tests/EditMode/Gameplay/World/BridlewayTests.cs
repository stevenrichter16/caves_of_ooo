using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class BridlewayTests : FiftyWorldFixture
    {
        const WalkLevel High=WalkLevel.Upper;
        static Cell[] Top(Zone z)=>z.Cells.Cast<Cell>().Select(c=>z.GetCell(c.X,c.Y,High)).Where(c=>c!=null).ToArray();

        static void Routes(Zone z,SpreadCompositionPlan p)
        {
            var start=z.GetCell(0,p.WestY);
            var low=Dry(z,start,true);
            var both=Dry(z,start,false);
            foreach(var exit in new[]{z.GetCell(79,p.EastY),z.GetCell(p.NorthX,0),z.GetCell(p.SouthX,24),z.GetCell(40,12)})
                Assert.True(low.Contains(exit),z.ZoneID);
            foreach(var o in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(o)),z.ZoneID);
            foreach(var c in Top(z))
                if(!c.BlocksMovement())Assert.True(both.Contains(c),$"{z.ZoneID} {c.X},{c.Y}");
            foreach(var f in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var a));
                Assert.True(low.Contains(f) && low.Contains(z.GetCell(f.X*2-a.x,f.Y*2-a.y)));
                Assert.True(both.Contains(z.GetCell(a.x,a.y,High)));
            }
            Assert.True(Top(z).SelectMany(c=>c.Objects).Any(e=>e.BlueprintName==(z.HasKitchenWalk ? "RipeCropRow" : "Waterskin")));
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void GroundRoutesRemainOpenAcrossCompletePopulations(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int road=0,field=0,yards=0,kitchens=0,prior=0,flat=0;
            foreach(var e in world.Exploration.Entries)
            {
                if(e.PlacementEligible!=true || e.Topology==SpreadExplorationTopology.Legacy)continue;
                var form=FormationSelector.For(BiomeType.Spread,e.ZoneID);
                if(form==Formation.OldRoad && e.Family==SpreadExplorationFamily.None)road++;
                else if(form==Formation.Hedgerow && e.Family==SpreadExplorationFamily.WaysideKitchen)field++;
                else continue;
                var z=world.GetZone(e.ZoneID);
                if(!z.HasBridleway)
                {
                    if(z.UpperLayout==null)flat++;
                    else prior++;
                    continue;
                }
                Assert.AreEqual(form==Formation.OldRoad,z.HasDroversYard);
                if(z.HasDroversYard)yards++;else kitchens++;
                Routes(z,SpreadCompositionPlan.Create(e.ZoneID,seed,form,e.Topology));
                TestContext.WriteLine($"Route {e.ZoneID} {Top(z).Length} cells {Feet(z).Length} flights");
            }
            TestContext.WriteLine($"Bridleway {seed} kitchens {kitchens}/{field} yards {yards}/{road} prior {prior} flat {flat}");
        }

        [TestCase(8,43,8,4,78)]
        [TestCase(9,39,19,3,69)]
        public void WorkingSurfacesSurviveUseOccupancyAndContinue(int x,int u,int v,int flights,int area)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var id=WorldMap.ToZoneID(x,2);
            var z=w.GetZone(id);
            w.SetActiveZone(z);
            Assert.True(z.HasBridleway);
            Assert.AreEqual(x==8,z.HasKitchenWalk);
            Assert.AreEqual(x==9,z.HasDroversYard);
            Assert.False(z.HasGrainBank);
            Assert.AreEqual(area,Top(z).Length);
            Assert.AreEqual(flights,Feet(z).Length);
            var hero=scope.Factory.CreateEntity("Player");
            foreach(var f in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var a));
                var top=z.GetCell(a.x,a.y,High);
                int dx=a.x-f.X,dy=a.y-f.Y;
                Assert.True(z.AddEntity(hero,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(hero,z,dx,dy));
                Assert.AreSame(top,z.GetEntityCell(hero));
                Assert.False(z.RemoveEntity(z.GetCell(a.x,a.y).Objects[0]));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.True(Dry(z,top,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(hero));
                Assert.True(z.RemoveEntity(hero));
            }
            Assert.True(z.AddEntity(hero,u,v,High));
            if(x==8)
            {
                Assert.True(z.GetCell(10,13).Objects.Any(o=>o.HasPart<StairsDownPart>()));
                Assert.True(z.GetCell(54,16).Objects.Any(o=>o.BlueprintName=="SpreadWaysideCook"));
                Assert.True(z.GetCell(40,7).Objects.Any(o=>o.BlueprintName=="Hedge"));
                var target=z.GetCell(43,7,High);
                var b=z.GetCell(43,7);
                b.Explored=b.IsVisible=target.Explored=target.IsVisible=true;
                var grain=target.Objects.Single(o=>o.BlueprintName=="RipeCropRow");
                var old=HarvestablePart.Factory;
                try
                {
                    HarvestablePart.Factory=scope.Factory;
                    Assert.True(BiomeAffordanceTests.Act(grain,hero,z));
                    Assert.AreEqual(1,BiomeAffordanceTests.Grain(hero));
                }
                finally { HarvestablePart.Factory=old; }
            }
            else
            {
                Assert.True(z.GetCell(51,15).Objects.Any(o=>o.GetPart<WellPart>()?.HasWater==true));
                Assert.True(z.GetCell(47,16,High).Objects.Any(o=>o.GetPart<WaterskinPart>()?.Charges==0));
                Assert.True(z.GetCell(39,18,High).Objects.Any(o=>o.HasPart<DoorPart>()));
                Assert.True(MovementSystem.TryMove(hero,z,0,-1));
                Assert.True(MovementSystem.TryMove(hero,z,0,-1));
                Assert.True(ShadePart.CoversFromAbove(z,z.GetCell(39,17,High)));
                Assert.True(z.GetCell(38,17,High).Objects.Any(o=>o.GetPart<ContainerPart>()?.Contents.Any(a=>a.BlueprintName=="LanternOil")==true));
                Assert.True(MovementSystem.TryMove(hero,z,0,1));
                Assert.True(MovementSystem.TryMove(hero,z,0,1));
                var wall=z.GetCell(41,17,High).Objects.Single(o=>o.BlueprintName=="StoneWall");
                DestructionSystem.Destroy(wall,hero,z,"test");
                Assert.False(z.GetCell(41,17,High).BlocksMovement());
                Assert.True(z.GetCell(41,16,High).BlocksMovement());
            }
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("bridleway","test",w,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            Assert.True(back.HasBridleway);
            Assert.AreEqual(x==8,back.HasKitchenWalk);
            Assert.AreSame(back.GetCell(u,v,High),back.GetEntityCell(state.Player));
            Assert.AreEqual(flights,Feet(back).Length);
            var reachable=Dry(back,back.GetEntityCell(state.Player),false);
            foreach(var f in Feet(back))
            {
                Assert.True(reachable.Contains(f));
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
            }
            if(x==8)Assert.AreEqual(1,BiomeAffordanceTests.Grain(state.Player));
            else Assert.False(back.GetCell(41,17,High).BlocksMovement());
        }
    }
}
