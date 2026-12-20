using CavesOfOoo.Core;
using NUnit.Framework;
using System.Linq;
using System.Collections.Generic;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public sealed class HeadgateTests
    {
        const string Gate="Overworld.7.9.0",Corner="Overworld.9.7.0";

        [TestCase(Gate,49,18)][TestCase(Corner,46,8)]
        public void OriginalSackHasTwoWaysUp(string id,int x,int y)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var p=SpreadCompositionPlan.Create(id,65,Formation.Hedgerow,world.Exploration.Find(id).Topology);
            Assert.NotNull(z.UpperLayout);
            Assert.True(z.GetCell(x,y,WalkLevel.Upper).Objects.Any(e=>e.BlueprintName=="Sack"));
            Check(z,p,true);
            Assert.AreEqual(4,Feet(z).Length);
            TestContext.WriteLine("Steps "+id+" "+string.Join(" ",Feet(z).Select(f=>$"{f.X},{f.Y}")));
            foreach(var f in Feet(z))
            {
                z.UpperLayout.TryStair(f.X,f.Y,out var t);
                int dx=t.x-f.X,dy=t.y-f.Y;
                var player=scope.Factory.CreateEntity("Player");
                Assert.True(z.AddEntity(player,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                Assert.AreEqual(WalkLevel.Upper,z.LevelOf(player));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.True(Dry(z,z.GetEntityCell(player),false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(player));
                Assert.True(z.RemoveEntity(player));
            }

            world.SetActiveZone(z);
            var sack=z.GetCell(x,y,WalkLevel.Upper).Objects.Single(e=>e.BlueprintName=="Sack");
            Assert.True(z.RemoveEntity(sack));
            var hero=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(hero,x,y,WalkLevel.Upper));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("headgate","test",world,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(id);
            Assert.False(loaded.GetReadOnlyEntities().Any(e=>e.ID==sack.ID));
            Assert.AreSame(loaded.GetCell(x,y,WalkLevel.Upper),loaded.GetEntityCell(state.Player));
            Assert.True(loaded.RemoveEntity(state.Player));
            foreach(var f in Feet(loaded))
            {
                loaded.UpperLayout.TryStair(f.X,f.Y,out var t);
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),t.x,t.y,WalkLevel.Upper));
                Assert.False(loaded.RemoveEntity(loaded.GetCell(t.x,t.y).Objects.Single()));
            }
            Check(loaded,p,false);
        }

        [Test]
        public void SackChangesAppearanceOnlyOnTheFirstAndLastItem()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Corner);
            var c=z.GetCell(46,8,WalkLevel.Upper);
            var sack=c.Objects.Single(e=>e.BlueprintName=="Sack").GetPart<ContainerPart>();
            foreach(var e in sack.Contents.ToArray()) Assert.True(sack.RemoveItem(e));
            var a=scope.Factory.CreateEntity("Hatchet");
            var b=scope.Factory.CreateEntity("Dagger");
            var prior=ZoneRenderHooks.CellDirtyCallback;
            var redraw=new List<(int,int)>();
            try
            {
                ZoneRenderHooks.CellDirtyCallback=(x,y,source)=>redraw.Add((x,y));
                Assert.True(sack.AddItem(a));
                Assert.AreEqual(1,redraw.Count);
                Assert.True(sack.AddItem(b));
                Assert.True(sack.RemoveItem(a));
                Assert.AreEqual(1,redraw.Count);
                Assert.True(sack.RemoveItem(b));
                CollectionAssert.AreEqual(new[]{(46,8),(46,8)},redraw);
            }
            finally { ZoneRenderHooks.CellDirtyCallback=prior; }
        }

        [Test]
        public void CrossingWorksInBothDirectionsBeforeAndAfterRemovingTheHedge()
        {
            const string id="Overworld.9.0.0";
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var p=SpreadCompositionPlan.Create(id,65,Formation.Hedgerow,world.Exploration.Find(id).Topology);
            Check(z,p,true);
            Assert.AreEqual(4,Feet(z).Length);
            Assert.True(z.GetCell(38,9,WalkLevel.Upper).Objects.Any(o=>o.BlueprintName=="Crate"));
            Assert.True(z.GetCell(49,18,WalkLevel.Upper).Objects.Any(o=>o.BlueprintName=="Crate"));
            var hedge=z.GetCell(40,7).Objects.Single(o=>o.BlueprintName=="Hedge");
            Assert.True(z.GetCell(40,7).BlocksMovement());
            Assert.True(Dry(z,z.GetCell(40,12),true).Contains(z.GetCell(41,7)));
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,37,7));
            void Walk(int from,int to,int dx)
            {
                for(int x=from+dx;x!=to+dx;x+=dx)
                {
                    Assert.True(MovementSystem.TryMove(player,z,dx,0));
                    Assert.AreSame(z.GetCell(x,7,x==to ? WalkLevel.Ground : WalkLevel.Upper),z.GetEntityCell(player));
                }
            }
            Walk(37,46,1);
            Assert.True(z.RemoveEntity(hedge));
            Assert.True(Dry(z,z.GetCell(40,12),true).Contains(z.GetCell(40,7)));
            Walk(46,37,-1);
            Assert.True(z.RemoveEntity(player));
            Check(z,p,true);
        }

        static void Check(Zone z,SpreadCompositionPlan p,bool stocked)
        {
            Assert.True(z.HasHeadgate);
            Assert.False(z.HasGrainBank || z.HasLoamyard);
            var low=Dry(z,z.GetCell(0,p.WestY),true);
            var all=Dry(z,z.GetCell(0,p.WestY),false);
            foreach(var a in new[]{(79,p.EastY),(p.NorthX,0),(p.SouthX,24),(40,12)})
                Assert.True(low.Contains(z.GetCell(a.Item1,a.Item2)),z.ZoneID);
            foreach(var e in z.GetReadOnlyEntities())
            {
                var at=z.GetEntityCell(e);
                if(e.HasPart<StairsDownPart>()) Assert.True(low.Contains(at));
                if(e.BlueprintName=="Hedge" || e.GetIntProperty("Spread.FieldWear")!=0)
                {
                    Assert.AreEqual(WalkLevel.Ground,at.Level);
                    Assert.False(at.IsFoundation);
                }
            }
            // Include the boards over the intact hedge, not just the solid abutments.
            var todo=z.Cells.Cast<Cell>().Where(c=>z.UpperLayout.TrySupport(c.X,c.Y,out _))
                .Select(c=>z.GetCell(c.X,c.Y,WalkLevel.Upper)).ToHashSet();
            int islands=0;
            while(todo.Count>0)
            {
                var seen=new Queue<Cell>();
                var start=todo.First(c=>!c.BlocksMovement());
                todo.Remove(start);
                seen.Enqueue(start);
                int stairs=0;
                bool purpose=false;
                islands++;
                while(seen.Count>0)
                {
                    var c=seen.Dequeue();
                    Assert.AreEqual(WalkLevel.Upper,c.Level);
                    Assert.False(p.IsApproach(c.X,c.Y) || p.IsLawn(c.X,c.Y),z.ZoneID);
                    if(!c.BlocksMovement()) Assert.True(all.Contains(c));
                    else Assert.True(c.Objects.Any(e=>e.BlueprintName=="Crate"));
                    purpose|=c.Objects.Any(e=>e.BlueprintName is "Sack" or "Crate" or "BerryBush" or "Hatchet");
                    if(z.UpperLayout.TryStair(c.X,c.Y,out var f))
                    {
                        stairs++;
                        var foot=z.GetCell(f.x,f.y);
                        Assert.True(low.Contains(foot));
                        Assert.True(low.Contains(z.GetCell(f.x*2-c.X,f.y*2-c.Y)));
                        Assert.True(all.Contains(z.GetCell(c.X*2-f.x,c.Y*2-f.y,WalkLevel.Upper)));
                        Assert.AreSame(foot,z.StepDestination(c,f.x,f.y));
                        Assert.AreSame(c,z.StepDestination(foot,c.X,c.Y));
                    }
                    foreach(var d in Steps)
                    {
                        var n=z.StepDestination(c,c.X+d.dx,c.Y+d.dy);
                        if(n!=null && n.Level==WalkLevel.Upper && todo.Remove(n)) seen.Enqueue(n);
                    }
                }
                Assert.AreEqual(2,stairs);
                if(stocked) Assert.True(purpose,z.ZoneID);
            }
            Assert.That(islands,Is.InRange(1,2));
            Assert.AreEqual(islands*2,Feet(z).Length);
        }

        [TestCase(1)][TestCase(17)][TestCase(65)][TestCase(1729)][TestCase(88041)]
        public void EveryPackingYardKeepsItsOwnStairsAndItsOriginalGroundRoutes(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int total=0,banks=0,pairs=0,caves=0,tiles=0;
            foreach(var e in world.Exploration.Entries)
            {
                string id=e.ZoneID;
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy ||
                    id==ReferenceGladePlan.ZoneID || id is "Overworld.12.11.0" or "Overworld.11.8.0" or "Overworld.1.6.0" ||
                    FormationSelector.For(BiomeType.Spread,id)!=Formation.Hedgerow) continue;
                var z=world.GetZone(id);
                if(e.Family==SpreadExplorationFamily.CollectorReturn)
                {
                    Assert.False(z.HasHeadgate);
                    continue;
                }
                total++;
                if(!z.HasHeadgate) continue;
                banks++;
                if(Feet(z).Length==4) pairs++;
                caves+=z.GetReadOnlyEntities().Count(o=>o.HasPart<StairsDownPart>());
                tiles+=z.Cells.Cast<Cell>().Count(c=>c.IsFoundation);
                Check(z,SpreadCompositionPlan.Create(id,seed,Formation.Hedgerow,e.Topology),true);
                Assert.AreSame(z,world.GetZone(id));
            }
            TestContext.WriteLine($"Yards {seed} raised {banks}/{total} pairs {pairs} caves {caves} cells {tiles}");
            Assert.Positive(banks);
        }
    }
}
