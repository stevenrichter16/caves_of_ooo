using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class ThornstepTests : FiftyWorldFixture
    {
        const WalkLevel High=WalkLevel.Upper;
        static Cell[] Upper(Zone z)=>z.Cells.Cast<Cell>()
            .Select(c=>z.GetCell(c.X,c.Y,High)).Where(c=>c!=null).ToArray();

        [TestCase(8,54,17,47)]
        [TestCase(9,42,15,74)]
        public void ThreeWorkingStairsAndRealStockSurviveContinue(int x,int u,int v,int area)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var id=WorldMap.ToZoneID(x,1);
            var z=w.GetZone(id);
            w.SetActiveZone(z);
            Assert.True(z.HasThornstep);
            Assert.AreEqual(area,Upper(z).Length);
            Assert.False(z.HasBellflower || z.HasStubble || z.HasGrainBank);
            Assert.AreEqual(x==8,z.HasFallowBank);
            Assert.AreEqual(x==9,z.HasMeadowBank);
            if(x==9)
                Assert.True(Upper(z).SelectMany(c=>c.Objects).Any(o=>o.BlueprintName=="CharmFlowers" && o.GetIntProperty("Spread.BellBank")==0));
            Assert.AreEqual(3,Feet(z).Length);
            var hero=scope.Factory.CreateEntity("Player");
            foreach(var f in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var t));
                var top=z.GetCell(t.x,t.y,High);
                int dx=t.x-f.X,dy=t.y-f.Y;
                Assert.True(z.AddEntity(hero,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(hero,z,dx,dy));
                Assert.AreSame(top,z.GetEntityCell(hero));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.True(Dry(z,top,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.True(z.RemoveEntity(hero));
            }
            Assert.True(z.AddEntity(hero,u,v+1,High));
            var target=z.GetCell(u,v,High);
            var b=z.GetCell(u,v);
            b.Explored=b.IsVisible=target.Explored=target.IsVisible=true;
            if(x==8)
            {
                var grain=target.Objects.Single(o=>o.BlueprintName=="RipeCropRow");
                var prior=HarvestablePart.Factory;
                try
                {
                    HarvestablePart.Factory=scope.Factory;
                    Assert.True(BiomeAffordanceTests.Act(grain,hero,z));
                    Assert.AreEqual(1,BiomeAffordanceTests.Grain(hero));
                }
                finally { HarvestablePart.Factory=prior; }
            }
            else
            {
                var cistern=target.Objects.Single(o=>o.BlueprintName=="Cistern");
                Assert.True(BiomeAffordanceTests.Act(cistern,hero,z,"DrawWaterAtWell"));
                Assert.True(z.GetCell(34,15,High).Objects.Any(o=>o.BlueprintName=="BerryBush"));
                Assert.True(z.GetCell(43,15,High).Objects.Any(o=>o.GetPart<WaterskinPart>()?.Charges==0));
            }
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("thornstep","test",w,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(id);
            Assert.True(loaded.HasThornstep);
            Assert.AreSame(loaded.GetCell(u,v+1,High),loaded.GetEntityCell(state.Player));
            Assert.AreEqual(3,Feet(loaded).Length);
            var reach=Dry(loaded,loaded.GetEntityCell(state.Player),false);
            foreach(var f in Feet(loaded))
            {
                Assert.True(reach.Contains(f));
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
            }
            if(x==8)Assert.AreEqual(1,BiomeAffordanceTests.Grain(state.Player));
            else Assert.AreEqual(2,loaded.GetCell(u,v,High).Objects.Single(o=>o.BlueprintName=="Cistern").GetPart<WellPart>().Stock);
        }

        [TestCase("Overworld.12.0.0",3)]
        [TestCase("Overworld.7.1.0",1)]
        [TestCase("Overworld.8.0.0",2)]
        [TestCase("Overworld.10.0.0",2)]
        [TestCase("Overworld.3.2.0",2)]
        [TestCase(MorrowfastSceneRuntime.ZoneID,2)]
        public void IntactRoomsHaveWallsAndOperableThresholds(string id,int count)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=w.GetZone(id);
            w.SetActiveZone(z);
            var hero=scope.Factory.CreateEntity("Player");
            var cells=Upper(z);
            bool Floor(Cell c)=>c?.Objects.Any(o=>o.GetIntProperty("Building.Boards")>0)==true;
            bool Wall(Cell c)=>c?.Objects.Any(o=>o.BlueprintName=="StoneWall")==true;
            bool Door(Cell c)=>c?.Objects.Any(o=>o.HasPart<DoorPart>())==true;
            Assert.True(cells.Any(Floor),id);
            foreach(var c in cells.Where(Floor))
            for(int dx=-1;dx<=1;dx++)
            for(int dy=-1;dy<=1;dy++)
            {
                var n=z.GetCell(c.X+dx,c.Y+dy,High);
                Assert.True(Floor(n)||Wall(n)||Door(n),$"{id} breach at {c.X+dx},{c.Y+dy}");
            }
            Assert.AreEqual(count,cells.Count(Door));
            foreach(var c in cells.Where(Door))
            {
                var hinge=c.Objects.Single(o=>o.HasPart<DoorPart>()).GetPart<DoorPart>();
                int dx=hinge.QuarterTurns==1 ? 1 : 0,dy=1-dx;
                Assert.True(Wall(z.GetCell(c.X+dy,c.Y+dx,High)));
                Assert.True(Wall(z.GetCell(c.X-dy,c.Y-dx,High)));
                if(!Floor(z.GetCell(c.X-dx,c.Y-dy,High))){dx=-dx;dy=-dy;}
                var inside=z.GetCell(c.X-dx,c.Y-dy,High);
                Assert.True(Floor(inside));
                Assert.False(inside.BlocksMovement(),$"{id} inside {inside.X},{inside.Y}");
                Assert.True(z.AddEntity(hero,inside.X,inside.Y,High));
                Assert.True(hinge.TrySetOpen(hero,z,false));
                Assert.True(c.BlocksMovement());
                var bump=MovementSystem.TryMoveDetailed(hero,z,dx,dy);
                Assert.True(bump.ActionPerformed && !bump.Moved);
                Assert.True(MovementSystem.TryMove(hero,z,dx,dy));
                Assert.AreSame(c,z.GetEntityCell(hero));
                Assert.False(hinge.TrySetOpen(hero,z,false));
                Assert.True(z.RemoveEntity(hero));
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void RealHedgesLanesAndDescentsRemainIntact(int seed)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int fields=0,meadows=0,grain=0,water=0,spans=0,caves=0;
            foreach(var e in w.Exploration.Entries)
            {
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy)continue;
                var layout=FormationSelector.For(BiomeType.Spread,e.ZoneID);
                if(layout==Formation.Fallow && e.Family==SpreadExplorationFamily.HuntThroughCover)fields++;
                else if(layout==Formation.FlowerMeadow && e.Family==SpreadExplorationFamily.WaysideKitchen)meadows++;
                else continue;
                var z=w.GetZone(e.ZoneID);
                if(!z.HasThornstep)continue;
                if(layout==Formation.Fallow)grain++;else water++;
                var p=SpreadCompositionPlan.Create(e.ZoneID,seed,layout,e.Topology);
                var low=Dry(z,z.GetCell(0,p.WestY),true);
                foreach(var exit in new[]{z.GetCell(79,p.EastY),z.GetCell(p.NorthX,0),z.GetCell(p.SouthX,24),z.GetCell(40,12)})
                    Assert.True(low.Contains(exit),e.ZoneID);
                var both=Dry(z,z.GetCell(0,p.WestY),false);
                foreach(var c in Upper(z))
                {
                    if(!c.BlocksMovement())Assert.True(both.Contains(c),e.ZoneID);
                    var b=z.GetCell(c.X,c.Y);
                    if(b.IsFoundation)continue;
                    spans++;
                    Assert.True(layout==Formation.Fallow ? b.Objects.Any(o=>o.BlueprintName=="Hedge") : low.Contains(b),e.ZoneID);
                }
                Assert.GreaterOrEqual(Feet(z).Length,2);
                foreach(var flower in z.GetReadOnlyEntities().Where(o=>o.BlueprintName=="CharmFlowers" && z.LevelOf(o)==High))
                    Assert.AreEqual(0,flower.GetIntProperty("Spread.BellBank"));
                var actor=scope.Factory.CreateEntity("Player");
                foreach(var f in Feet(z))
                {
                    Assert.True(low.Contains(f),e.ZoneID);
                    Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var t));
                    Assert.True(z.AddEntity(actor,f.X,f.Y));
                    Assert.True(MovementSystem.TryMove(actor,z,t.x-f.X,t.y-f.Y),e.ZoneID);
                    Assert.AreSame(z.GetCell(t.x,t.y,High),z.GetEntityCell(actor));
                    Assert.True(MovementSystem.TryMove(actor,z,f.X-t.x,f.Y-t.y),e.ZoneID);
                    Assert.AreSame(f,z.GetEntityCell(actor));
                    Assert.True(z.RemoveEntity(actor));
                }
                foreach(var stair in z.GetReadOnlyEntities().Where(o=>o.HasPart<StairsDownPart>()))
                {
                    caves++;
                    Assert.True(low.Contains(z.GetEntityCell(stair)),e.ZoneID);
                }
                TestContext.WriteLine($"Thornstep {seed} {e.ZoneID} {Upper(z).Length} cells");
            }
            Assert.AreEqual(fields,grain,"Lost a previously reachable hunt crossing");
            Assert.AreEqual(meadows,water,"Lost a previously reachable garden");
            TestContext.WriteLine($"Fitted {seed} grain {grain}/{fields} water {water}/{meadows} spans {spans} caves {caves}");
        }
    }
}
