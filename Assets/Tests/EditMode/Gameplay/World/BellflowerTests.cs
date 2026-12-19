using CavesOfOoo.Core;
using NUnit.Framework;
using System.Linq;
using System.Collections.Generic;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public sealed class BellflowerTests
    {
        const string Fork="Overworld.9.9.0",Moon="Overworld.10.9.0";
        [TestCase(Fork,31,7,"TokenDish")][TestCase(Moon,54,17,"Sack")]
        public void TwoApproachesToMeadowStores(string id,int x,int y,string purpose)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var p=SpreadCompositionPlan.Create(id,65,Formation.FlowerMeadow,world.Exploration.Find(id).Topology);
            Assert.NotNull(z.UpperLayout);
            Assert.True(z.GetCell(id==Fork ? 62 : 4,id==Fork ? 21 : 10,WalkLevel.Upper)
                .Objects.Any(e=>e.BlueprintName=="BerryBush"));
            Assert.True(z.GetCell(x,y,WalkLevel.Upper).Objects.Any(e=>e.BlueprintName==purpose));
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
            var removed=z.GetCell(x,y,WalkLevel.Upper).Objects.Single(e=>e.BlueprintName==purpose);
            Assert.True(z.RemoveEntity(removed));
            var hero=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(hero,x,y,WalkLevel.Upper));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("bellflower","test",world,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(id);
            Assert.False(loaded.GetReadOnlyEntities().Any(e=>e.ID==removed.ID));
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

        [TestCase(Fork,31,7,"TokenDish")]
        [TestCase(Moon,54,17,"Sack")]
        public void OnlyTransitionsBetweenFullAndEmptyRepaintTheContainer(string id,int x,int y,string kind)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var c=z.GetCell(x,y,WalkLevel.Upper);
            var container=c.Objects.Single(e=>e.BlueprintName==kind).GetPart<ContainerPart>();
            foreach(var e in container.Contents.ToArray()) Assert.True(container.RemoveItem(e));
            var a=scope.Factory.CreateEntity("Hatchet");
            var b=scope.Factory.CreateEntity("Dagger");
            var prior=ZoneRenderHooks.CellDirtyCallback;
            var redraw=new List<(int,int)>();
            try
            {
                ZoneRenderHooks.CellDirtyCallback=(u,v,source)=>redraw.Add((u,v));
                Assert.True(container.AddItem(a));
                Assert.AreEqual(1,redraw.Count);
                Assert.True(container.AddItem(b));
                Assert.True(container.RemoveItem(a));
                Assert.AreEqual(1,redraw.Count);
                Assert.True(container.RemoveItem(b));
                CollectionAssert.AreEqual(new[]{(x,y),(x,y)},redraw);
            }
            finally { ZoneRenderHooks.CellDirtyCallback=prior; }
        }

        static void Check(Zone z,SpreadCompositionPlan p,bool stocked)
        {
            Assert.True(z.HasBellflower);
            Assert.False(z.HasGrainBank || z.HasLoamyard);
            CheckGrassRoutes(z,p,stocked,"TokenDish");
        }

        internal static void CheckGrassRoutes(Zone z,SpreadCompositionPlan p,bool stocked,string supply)
        {
            var low=Dry(z,z.GetCell(0,p.WestY),true);
            var all=Dry(z,z.GetCell(0,p.WestY),false);
            foreach(var a in new[]{(79,p.EastY),(p.NorthX,0),(p.SouthX,24),(40,12)})
                Assert.True(low.Contains(z.GetCell(a.Item1,a.Item2)),z.ZoneID);
            foreach(var e in z.GetReadOnlyEntities())
            {
                var at=z.GetEntityCell(e);
                if(e.HasPart<StairsDownPart>()) Assert.True(low.Contains(at));
                if(e.BlueprintName is "Tree" or "HollowStump" or "StrongBox" || e.GetIntProperty("Spread.MeadowPath")!=0)
                {
                    Assert.AreEqual(WalkLevel.Ground,at.Level);
                    Assert.False(at.IsFoundation);
                }
            }
            var todo=z.Cells.Cast<Cell>().Where(c=>c.IsFoundation)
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
                    else Assert.True(c.Objects.Any(e=>e.BlueprintName==(supply=="Crate" ? "Crate" : "Signpost")));
                    purpose|=c.Objects.Any(e=>e.BlueprintName is "Sack" or "BerryBush" || e.BlueprintName==supply);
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
        public void EveryMeadowBankHasTwoStairsAndKeepsTheOriginalGroundRoutes(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int total=0,banks=0,pairs=0,caves=0,tiles=0;
            foreach(var e in world.Exploration.Entries)
            {
                string id=e.ZoneID;
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy ||
                    id==ReferenceGladePlan.ZoneID || id is "Overworld.12.11.0" or "Overworld.11.8.0" or "Overworld.1.6.0" ||
                    FormationSelector.For(BiomeType.Spread,id)!=Formation.FlowerMeadow) continue;
                var z=world.GetZone(id);
                if(e.Family==SpreadExplorationFamily.CollectorReturn)
                {
                    Assert.False(z.HasBellflower);
                    continue;
                }
                total++;
                if(!z.HasBellflower) continue;
                banks++;
                if(Feet(z).Length==4) pairs++;
                caves+=z.GetReadOnlyEntities().Count(o=>o.HasPart<StairsDownPart>());
                tiles+=z.Cells.Cast<Cell>().Count(c=>c.IsFoundation);
                Check(z,SpreadCompositionPlan.Create(id,seed,Formation.FlowerMeadow,e.Topology),true);
                Assert.AreSame(z,world.GetZone(id));
            }
            TestContext.WriteLine($"Meadows {seed} raised {banks}/{total} pairs {pairs} caves {caves} cells {tiles}");
            Assert.Positive(banks);
        }
    }
}
