using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SoddenBogFaceTests
    {
        [TestCase("Overworld.18.1.0")]
        [TestCase("Overworld.17.2.0")]
        public void AWorkingRimHasTwoWaysOutAndARealPeatLoad(string id)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone = world.GetZone(id);
            Assert.NotNull(zone.UpperLayout, "Expected a walkable peat rim in fresh Bog Face.");
            CheckRoute(zone, SoddenCompositionPlan.Create(id,65));
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void EveryInstalledPeatShelfKeepsTheDryApproachesAfterPopulation(int seed)
        {
            using var scope = new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int count=0,installed=0,caves=0;
            foreach (var id in SoddenDryRoutes.Ordinary(world,Formation.BogFace))
            {
                count++;
                var zone=world.GetZone(id);
                Assert.False(zone.HasGrainBank || zone.HasCauseway);
                Assert.False(zone.GetReadOnlyEntities().Any(e=>e.BlueprintName=="PreFellingBody"));
                if (!zone.HasPeatRim)
                {
                    TestContext.WriteLine("Skipped "+id);
                    Assert.Null(zone.UpperLayout);
                    continue;
                }
                var plan=SoddenCompositionPlan.Create(id,seed);
                CheckRoute(zone,plan);
                installed++;
                caves+=zone.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                var foot=zone.Cells.Cast<Cell>().First(c=>zone.UpperLayout.TryStair(c.X,c.Y,out _)
                    && zone.GetCell(c.X,c.Y,WalkLevel.Upper)==null);
                Assert.False(zone.AddEntity(scope.Factory.CreateEntity("PeatBank"),foot.X,foot.Y));
                var bank=zone.GetReadOnlyEntities().First(e=>e.BlueprintName=="PeatBank");
                var at=zone.GetEntityCell(bank);
                Assert.True(zone.RemoveEntity(bank));
                Assert.False(at.BlocksMovement());
                CheckRoute(zone,plan);
            }
            TestContext.WriteLine($"BogFace {seed} installed {installed}/{count}, caves {caves}");
            Assert.Positive(installed);
        }

        [TestCase("Overworld.18.1.0",39,9,17,6)]
        [TestCase("Overworld.17.2.0",40,7,58,8)]
        public void BothStairsStillWorkAfterLoadingTheUpperRim(string id,int x,int y,int exitX,int exitY)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone=world.GetZone(id);
            world.SetActiveZone(zone);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,x,y+1));
            void Walk(int dx,int dy,int count=1)
            {
                for(int i=0;i<count;i++)
                {
                    Assert.True(MovementSystem.TryMove(player,zone,dx,dy),
                        "step from "+zone.GetEntityPosition(player)+" by "+(dx,dy));
                    Assert.False(player.HasEffect<LiquidCoveredEffect>());
                }
            }
            Walk(0,-1);
            Assert.AreEqual(WalkLevel.Upper,zone.LevelOf(player));
            var other=scope.Factory.CreateEntity("SariSnake");
            Assert.True(zone.AddEntity(other,x,y+1));
            Assert.False(zone.AddEntity(scope.Factory.CreateEntity("PeatBank"),exitX,exitY));
            Assert.False(zone.AddEntity(scope.Factory.CreateEntity("Hedge"),x,y,WalkLevel.Upper));
            var basket=zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="WovenBasket" && zone.LevelOf(e)==WalkLevel.Upper);
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("rim","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            zone=state.ZoneManager.ActiveZone;
            player=state.Player;
            Assert.AreSame(zone,state.ZoneManager.GetZone(id));
            Assert.True(zone.HasPeatRim);
            Assert.False(zone.HasGrainBank || zone.HasCauseway);
            Assert.AreEqual(WalkLevel.Upper,zone.LevelOf(player));
            var saved=zone.GetReadOnlyEntities().Single(e=>e.ID==basket.ID);
            Assert.AreEqual("DriedPeatBrick",saved.GetPart<ContainerPart>().Contents.Single().BlueprintName);
            Assert.AreEqual(WalkLevel.Upper,zone.LevelOf(saved));
            Assert.False(zone.AddEntity(scope.Factory.CreateEntity("PeatBank"),exitX,exitY));
            // The first foot is occupied. Use the other end and return on foot.
            bool west=exitX<x;
            if(west) { Walk(0,-1,3); Walk(-1,0,x-exitX); }
            else { Walk(1,0,8); Walk(0,1); Walk(1,0,exitX-x-8); }
            Assert.AreSame(zone.GetCell(exitX,exitY),zone.GetEntityCell(player));
            Assert.True(zone.RemoveEntity(zone.GetReadOnlyEntities().Single(e=>e.ID==other.ID)));
            if(west) { Walk(1,0,x-exitX); Walk(0,1,3); }
            else { Walk(-1,0,exitX-x-8); Walk(0,-1); Walk(-1,0,8); }
            Walk(0,1);
            Assert.AreSame(zone.GetCell(x,y+1),zone.GetEntityCell(player));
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
            int steps=0;
            foreach (var cell in zone.Cells.Cast<Cell>())
            {
                var upper=zone.GetCell(cell.X,cell.Y,WalkLevel.Upper);
                if(upper==null)continue;
                Assert.True(seen.Contains(upper),zone.ZoneID+" shelf "+cell.X+","+cell.Y);
                Assert.True(zone.UpperLayout.TrySupport(cell.X,cell.Y,out var kind));
                Assert.AreEqual(UpperSupport.Solid,kind);
                if (!zone.UpperLayout.TryStair(cell.X,cell.Y,out var foot)) continue;
                Assert.True(seen.Contains(zone.GetCell(foot.x,foot.y)),zone.ZoneID+" landing");
                steps++;
            }
            Assert.AreEqual(2,steps,zone.ZoneID);
            var basket=zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="WovenBasket" && zone.LevelOf(e)==WalkLevel.Upper);
            Assert.True(seen.Contains(zone.GetEntityCell(basket)));
            Assert.True(basket.GetPart<ContainerPart>().Contents.Any(e=>e.BlueprintName=="DriedPeatBrick"));
        }
    }
}
