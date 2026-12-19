using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class DrownedCopseTests
    {
        [TestCase("Overworld.17.0.0",false)]
        [TestCase("Overworld.18.3.0",true)]
        public void FirstVisitHasWorkAndDryStairsOverShallowWater(string id,bool stage)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone = world.GetZone(id);
            Assert.NotNull(zone.UpperLayout,id);
            Assert.AreEqual(2, zone.Cells.Cast<Cell>().Count(c=>zone.UpperLayout.TryStair(c.X,c.Y,out _) && zone.GetCell(c.X,c.Y,WalkLevel.Upper)==null));
            Assert.True(zone.GetReadOnlyEntities().Any(e=>zone.LevelOf(e)==WalkLevel.Upper &&
                e.BlueprintName=="SalvagedTimber"));
            Assert.AreEqual(stage, zone.GetReadOnlyEntities().Any(e=>zone.LevelOf(e)==WalkLevel.Upper &&
                e.BlueprintName=="Hatchet"));
            Assert.False(zone.GetReadOnlyEntities().Any(e=>e.BlueprintName=="MirePool"));
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void EveryWalkKeepsItsEndsAfterCuttingTheSnag(int seed)
        {
            using var scope = new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int count=0,installed=0,caves=0,tiles=0;
            foreach(var id in SoddenDryRoutes.Ordinary(world,Formation.DrownedCopse))
            {
                var zone=world.GetZone(id);
                count++;
                Assert.False(zone.HasPeatRim || zone.HasGrainBank || zone.HasCauseway);
                if(!zone.HasCopseWalk)
                {
                    TestContext.WriteLine("Skipped "+id);
                    Assert.Null(zone.UpperLayout);
                    continue;
                }
                var plan=SoddenCompositionPlan.Create(id,seed);
                Assert.That(zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="MawToad"),Is.GreaterThanOrEqualTo(1));
                CheckRoute(zone,plan);
                ++installed;
                caves+=zone.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                tiles+=zone.Cells.Cast<Cell>().Count(c=>zone.UpperLayout.TrySupport(c.X,c.Y,out var kind) && kind==UpperSupport.Span);
                var snag=zone.GetReadOnlyEntities().First(e=>e.BlueprintName=="DeadTree" && zone.GetEntityCell(e).Y==10);
                var cell=zone.GetEntityCell(snag);
                Assert.True(zone.RemoveEntity(snag));
                Assert.False(cell.BlocksMovement());
                CheckRoute(zone,plan);
            }
            TestContext.WriteLine($"Copse {seed} installed {installed}/{count}, caves {caves}, spans {tiles}");
            Assert.Positive(installed);
        }

        [TestCase("Overworld.17.0.0",21,6)]
        [TestCase("Overworld.18.3.0",47,7)]
        public void ContinueOnTheWalkWithTheFirstFlightOccupied(string id,int exitX,int exitY)
        {
            using var scope = new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone=world.GetZone(id);
            world.SetActiveZone(zone);
            var actor=scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor,40,10));
            void Walk(int dx,int dy,int count=1)
            {
                for(int i=0;i<count;i++)
                {
                    Assert.True(MovementSystem.TryMove(actor,zone,dx,dy),"from "+zone.GetEntityPosition(actor));
                    Assert.False(actor.HasEffect<LiquidCoveredEffect>());
                }
            }
            Walk(0,-1,10-exitY);
            Assert.AreEqual(WalkLevel.Upper,zone.LevelOf(actor));
            Assert.True(zone.TileState.HasCoating(40,exitY,"water"));
            var snake=scope.Factory.CreateEntity("SariSnake");
            Assert.True(zone.AddEntity(snake,40,10));
            Assert.False(zone.AddEntity(scope.Factory.CreateEntity("PeatBank"),exitX,exitY));
            var load=zone.GetReadOnlyEntities().Single(e=>zone.LevelOf(e)==WalkLevel.Upper && e.BlueprintName=="SalvagedTimber");
            Assert.True(zone.RemoveEntity(load));
            Assert.True(actor.GetPart<InventoryPart>().AddObject(load));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("copse","test",world,null,actor).Save(new SaveWriter(stream));
            stream.Position=0;
            var restored=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            zone=restored.ZoneManager.ActiveZone;
            actor=restored.Player;
            Assert.AreSame(zone,restored.ZoneManager.GetZone(id));
            Assert.True(zone.HasCopseWalk);
            Assert.False(zone.HasPeatRim || zone.HasGrainBank || zone.HasCauseway);
            Assert.AreEqual(WalkLevel.Upper,zone.LevelOf(actor));
            Assert.True(actor.GetPart<InventoryPart>().Objects.Any(e=>e.ID==load.ID));
            Assert.False(zone.GetReadOnlyEntities().Any(e=>e.ID==load.ID));
            Assert.False(zone.AddEntity(scope.Factory.CreateEntity("Hedge"),exitX,exitY));
            Assert.False(zone.AddEntity(scope.Factory.CreateEntity("Hedge"),40,8,WalkLevel.Upper));
            Assert.True(zone.TileState.HasCoating(40,exitY,"water"));
            int direction=System.Math.Sign(exitX-40), distance=System.Math.Abs(exitX-40);
            Walk(direction,0,distance);
            Assert.AreSame(zone.GetCell(exitX,exitY),zone.GetEntityCell(actor));
            Assert.True(zone.RemoveEntity(zone.GetReadOnlyEntities().Single(e=>e.ID==snake.ID)));
            Walk(-direction,0,distance);
            Walk(0,1,10-exitY);
            Assert.AreSame(zone.GetCell(40,10),zone.GetEntityCell(actor));
        }

        static void CheckRoute(Zone zone, SoddenCompositionPlan plan)
        {
            var seen = new HashSet<Cell>();
            var queue = new Queue<Cell>();
            void Add(Cell cell)
            {
                if (cell==null || cell.BlocksMovement()) return;
                if (cell.Level==WalkLevel.Ground && (cell.Objects.Any(e=>e.HasPart<LiquidPoolPart>())
                    || zone.TileState.Get(cell.X,cell.Y) is { IsEmpty:false })) return;
                if (seen.Add(cell)) queue.Enqueue(cell);
            }
            Add(zone.GetCell(0,plan.WestY));
            while (queue.Count>0)
            {
                var cur=queue.Dequeue();
                foreach(var d in SoddenDryRoutes.Directions)
                {
                    var next=zone.StepDestination(cur,cur.X+d.dx,cur.Y+d.dy);
                    if(next==null)continue;
                    Assert.AreSame(cur,zone.StepDestination(next,cur.X,cur.Y));
                    Add(next);
                }
            }
            foreach (var entry in new[] {(79,plan.EastY),(plan.NorthX,0),(plan.SouthX,24),(40,12),(plan.FocalX,plan.FocalY)})
                Assert.True(seen.Contains(zone.GetCell(entry.Item1,entry.Item2)),zone.ZoneID);
            foreach (var stair in zone.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(seen.Contains(zone.GetEntityCell(stair)),zone.ZoneID+" cave");
            var low=SoddenDryRoutes.Reach(40,12,(x,y)=> !zone.GetCell(x,y).BlocksMovement()
                && zone.TileState.Get(x,y) is not {IsEmpty:false});
            int steps=0;
            foreach (var cell in zone.Cells.Cast<Cell>())
            {
                var upper=zone.GetCell(cell.X,cell.Y,WalkLevel.Upper);
                if(upper==null)continue;
                Assert.True(seen.Contains(upper),zone.ZoneID+" shelf "+cell.X+","+cell.Y);
                Assert.True(zone.UpperLayout.TrySupport(cell.X,cell.Y,out var kind));
                if(kind==UpperSupport.Span)
                {
                    Assert.True(zone.TileState.HasCoating(cell.X,cell.Y,"water"));
                    Assert.False(zone.TileState.HasCoating(cell.X,cell.Y,"bog-mire"));
                    Assert.False(cell.BlocksMovement());
                }
                else Assert.False(zone.TileState.HasCoating(cell.X,cell.Y,"water"));
                if (!zone.UpperLayout.TryStair(cell.X,cell.Y,out var foot)) continue;
                Assert.True(seen.Contains(zone.GetCell(foot.x,foot.y)),zone.ZoneID+" landing");
                Assert.True(low[foot.x,foot.y],zone.ZoneID+" no independent land route to "+foot);
                steps++;
            }
            Assert.AreEqual(2,steps,zone.ZoneID);
            var timber=zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="SalvagedTimber" && zone.LevelOf(e)==WalkLevel.Upper);
            Assert.True(seen.Contains(zone.GetEntityCell(timber)));
        }
    }
}
