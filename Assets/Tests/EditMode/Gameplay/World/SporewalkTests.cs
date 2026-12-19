using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class SporewalkTests
    {
        const string Home="Overworld.7.4.0";

        static void Check(Zone z,int seed)
        {
            string id=z.ZoneID;
            var site=GrovelandsCompositionPlan.Create(id,seed,Formation.FruitingWall);
            var low=Dry(z,z.GetCell(40,12),true);
            foreach(var v in new[]{(0,site.WestY),(79,site.EastY),(site.NorthX,0),(site.SouthX,24)})
                Assert.True(low.Contains(z.GetCell(v.Item1,v.Item2)),id);
            foreach(var cave in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(cave)),id);
            var feet=Feet(z);
            Assert.AreEqual(2,feet.Length,id);
            var caps=z.Cells.Cast<Cell>().Where(g=>g.IsFoundation).ToArray();
            Assert.GreaterOrEqual(caps.Length,7,id);
            foreach(var g in caps)
            {
                Assert.False(site.IsApproach(g.X,g.Y),id);
                foreach(var d in Steps)
                    Assert.False(z.GetCell(g.X+d.dx,g.Y+d.dy).Objects.Any(e=>e.BlueprintName=="FruitingBody"),id);
                Assert.AreEqual("Grass",g.Objects.Single().BlueprintName,id);
            }
            var tiles=caps.Select(g=>z.GetCell(g.X,g.Y,WalkLevel.Upper)).Where(c=>!c.BlocksMovement()).ToList();
            var path=Dry(z,tiles[0],false);
            Assert.True(tiles.All(path.Contains),id);
            CollectionAssert.AreEquivalent(tiles,SaltShelfTests.Reach(z,tiles[0],true),id);
            foreach(var e in z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="HollowLog"))
            {
                var c=z.GetEntityCell(e);
                Assert.True(Steps.Any(d=>(c.Level==WalkLevel.Upper?path:low).Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level))),id);
            }
            foreach(var f in feet)
            {
                z.UpperLayout.TryStair(f.X,f.Y,out var p);
                var top=z.GetCell(p.x,p.y,WalkLevel.Upper);
                Assert.True(low.Contains(f) && low.Contains(z.GetCell(2*f.X-p.x,2*f.Y-p.y)),id);
                Assert.True(tiles.Contains(top) && tiles.Contains(z.GetCell(2*p.x-f.X,2*p.y-f.Y,WalkLevel.Upper)),id);
                Assert.AreSame(f,z.StepDestination(top,f.X,f.Y));
                Assert.AreSame(top,z.StepDestination(f,p.x,p.y));
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void EveryHighLogHasTwoDryRoutes(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int count=0,raised=0,caves=0,side=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                string id=WorldMap.ToZoneID(x,y);
                if(!GrovelandsCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Grovelands,id)!=Formation.FruitingWall) continue;
                var z=world.GetZone(id);
                ++count;
                var logs=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="HollowLog").ToList();
                if(z.UpperLayout==null){TestContext.WriteLine($"Flat {id} logs {logs.Count}");continue;}
                ++raised;
                var log=logs.Single(e=>z.LevelOf(e)==WalkLevel.Upper);
                var c=z.GetEntityCell(log);
                var storage=log.GetPart<ContainerPart>();
                Assert.NotNull(storage);
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                var feet=Feet(z);
                if(feet.Any(f=>z.UpperLayout.TryStair(f.X,f.Y,out var v) && v.y==f.Y)) ++side;
                TestContext.WriteLine($"{id} log {c.X},{c.Y} stock {storage.Contents.Count} feet "+string.Join(" ",feet.Select(f=>$"{f.X},{f.Y}")));
                Check(z,seed);
                Assert.True(z.RemoveEntity(log));
                Assert.AreSame(z,world.GetZone(id));
                Check(z,seed);
            }
            TestContext.WriteLine($"Walk {seed} raised {raised}/{count} side {side} caves {caves}");
            Assert.Positive(raised);
            Assert.Null(world.GetZone(OverworldZoneManager.WovenDollZoneID).UpperLayout);
        }

        [TestCase(Home)]
        public void RealStepsHaveAnAlternateWayRoundAnOccupant(string id)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            Assert.NotNull(z.UpperLayout);
            foreach(var foot in Feet(z))
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var t);
                int dx=t.x-foot.X,dy=t.y-foot.Y;
                var wall=scope.Factory.CreateEntity("SandstoneWall");
                Assert.False(z.AddEntity(wall,foot.X-dx,foot.Y-dy));
                Assert.False(z.AddEntity(wall,t.x,t.y,WalkLevel.Upper));
                var traveler=scope.Factory.CreateEntity("Player");
                Assert.True(z.AddEntity(traveler,foot.X,foot.Y));
                Assert.True(MovementSystem.TryMove(traveler,z,dx,dy));
                var above=z.GetEntityCell(traveler);
                Assert.AreEqual(WalkLevel.Upper,above.Level);
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,foot.X,foot.Y));
                Assert.False(MovementSystem.TryMove(traveler,z,-dx,-dy));
                Assert.True(Dry(z,above,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(traveler,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(traveler));
                Assert.True(z.RemoveEntity(traveler));
            }
        }


        [Test]
        public void BreachStillLeadsToTheLowerLog()
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(Home);
            Assert.NotNull(z.UpperLayout);
            // The regional population can roll a different number of logs.
            // Recreate the live player's sheltered log when that roll differs.
            var log=z.GetCell(31,8).Objects.SingleOrDefault(e=>e.BlueprintName=="HollowLog");
            if(log==null)
            {
                log=scope.Factory.CreateEntity("HollowLog");
                Assert.True(z.AddEntity(log,31,8));
            }
            Assert.NotNull(log.GetPart<ContainerPart>());
            var wall=z.GetCell(31,10).Objects.Single(e=>e.BlueprintName=="FruitingBody");
            var traveler=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(traveler,31,11));
            Assert.False(MovementSystem.TryMove(traveler,z,0,-1));
            Assert.True(z.RemoveEntity(wall));
            Assert.True(MovementSystem.TryMove(traveler,z,0,-1));
            Assert.True(MovementSystem.TryMove(traveler,z,0,-1));
            Assert.AreSame(z.GetCell(31,9),z.GetEntityCell(traveler));
            Assert.True(z.RemoveEntity(traveler));
            Check(z,65);
        }

        [Test]
        public void OccupiedShelfAndEditedStorageSurviveContinue()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Home);
            world.SetActiveZone(z);
            var log=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="HollowLog" && z.LevelOf(e)==WalkLevel.Upper);
            var at=z.GetEntityCell(log);
            var store=log.GetPart<ContainerPart>();
            var first=store.Contents.First();
            Assert.True(store.RemoveItem(first));
            var expected=store.Contents.Select(e=>e.ID).ToArray();
            var near=Steps.Select(d=>z.GetCell(at.X+d.dx,at.Y+d.dy,WalkLevel.Upper)).First(c=>c!=null && !c.BlocksMovement());
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,near.X,near.Y,WalkLevel.Upper));
            foreach(var c in new[]{near,z.GetCell(near.X,near.Y)}) c.IsVisible=c.Explored=true;
            StringAssert.Contains("Fruiting shelf",LookQueryService.BuildSnapshot(player,z,near.X,near.Y).Header);
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("sporewalk","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(Home);
            Assert.True(back.HasSporewalk);
            Assert.False(back.HasMossreach || back.HasGrainBank);
            Assert.AreSame(back.GetCell(near.X,near.Y,WalkLevel.Upper),back.GetEntityCell(state.Player));
            var saved=back.GetCell(at.X,at.Y,WalkLevel.Upper).Objects.Single(e=>e.BlueprintName=="HollowLog");
            Assert.AreEqual(log.ID,saved.ID);
            CollectionAssert.AreEquivalent(expected,saved.GetPart<ContainerPart>().Contents.Select(e=>e.ID).ToArray());
            Assert.True(back.RemoveEntity(state.Player));
            foreach(var foot in Feet(back))
            {
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
                back.UpperLayout.TryStair(foot.X,foot.Y,out var top);
                Assert.False(back.RemoveEntity(back.GetCell(top.x,top.y).Objects.Single()));
            }
            Check(back,65);
        }
    }
}
