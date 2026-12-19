using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class SpringwellTests
    {
        static void Check(Zone z,GrovelandsCompositionPlan site)
        {
            var start=z.GetCell(0,site.WestY);
            var low=Dry(z,start,true);
            var all=Dry(z,start,false);
            string id=z.ZoneID;
            foreach(var xy in new[]{(79,site.EastY),(site.NorthX,0),(site.SouthX,24)})
                Assert.True(low.Contains(z.GetCell(xy.Item1,xy.Item2)),id);
            foreach(var d in Steps)
                Assert.True(low.Contains(z.GetCell(site.FocalX+d.dx,site.FocalY+d.dy)),id+" seep");
            foreach(var e in z.GetReadOnlyEntities())
            {
                var c=z.GetEntityCell(e);
                if(e.HasPart<StairsDownPart>()) Assert.True(low.Contains(c),id);
                if(e.BlueprintName is "GroveSign" or "GroveSeep" or "Bedroll")
                    Assert.AreEqual(WalkLevel.Ground,c.Level,id);
                if(e.BlueprintName is "ChoirTendril" or "GroveRedGrowth" or "GroveSign" or "Bedroll" or "WovenBasket" or "Sack")
                    Assert.True(Steps.Any(d=>all.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level))),id+" "+e.BlueprintName);
            }
            var feet=Feet(z);
            Assert.AreEqual(2,feet.Length,id);
            foreach(var foot in feet)
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var p);
                var top=z.GetCell(p.x,p.y,WalkLevel.Upper);
                Assert.True(low.Contains(foot) && low.Contains(z.GetCell(2*foot.X-p.x,2*foot.Y-p.y)),id);
                Assert.True(all.Contains(top) && all.Contains(z.GetCell(2*p.x-foot.X,2*p.y-foot.Y,WalkLevel.Upper)),id);
                Assert.AreSame(top,z.StepDestination(foot,p.x,p.y));
                Assert.AreSame(foot,z.StepDestination(top,foot.X,foot.Y));
            }
            foreach(var g in z.Cells.Cast<Cell>().Where(c=>c.IsFoundation))
            {
                Assert.False(site.IsApproach(g.X,g.Y),id);
                var c=z.GetCell(g.X,g.Y,WalkLevel.Upper);
                if(!c.BlocksMovement()) Assert.True(all.Contains(c),id);
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void CompletedGrovesRetainTheirWaterAndTwoDryLandings(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int count=0,high=0,talk=0,stores=0,caves=0,aisle=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!GrovelandsCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Grovelands,id)!=Formation.Grove) continue;
                var z=world.GetZone(id);
                var site=GrovelandsCompositionPlan.Create(id,seed,Formation.Grove);
                count++;
                var above=z.GetReadOnlyEntities().Where(e=>z.LevelOf(e)==WalkLevel.Upper).ToList();
                if(seed==65) TestContext.WriteLine($"Grove {x},{y} {site.Character} "+string.Join(" ",above.Select(e=>e.BlueprintName)));
                if(z.UpperLayout==null) continue;
                high++;
                if(site.Character=="young fringe") aisle++;
                if(above.Any(e=>e.HasPart<ContainerPart>())) stores++;
                if(above.Any(e=>e.HasPart<ConversationPart>())) talk++;
                Assert.True(above.Any(e=>e.GetPart<HarvestablePart>()?.YieldBlueprint=="GroveRed" ||
                    e.BlueprintName=="ChoirTendril" && e.HasPart<ConversationPart>()),id);
                Assert.True(z.GetReadOnlyEntities().Any(e=>e.BlueprintName=="GroveRedGrowth" && z.LevelOf(e)==WalkLevel.Ground),id);
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                Check(z,site);
                Assert.AreSame(z,world.GetZone(id));
            }
            TestContext.WriteLine($"Spring {seed} {high}/{count} talk {talk} stores {stores} caves {caves} aisle {aisle}");
            Assert.Positive(high);
            Assert.Null(world.GetZone(OverworldZoneManager.WovenDollZoneID).UpperLayout);
        }
        [TestCase(Home)]
        [TestCase("Overworld.0.2.0")]
        public void RealStepsHaveAnAlternateWayRoundAnOccupant(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            // Population depends on visit order. Follow the same approach
            // to the sanctuary as the multi-grove test.
            if(id=="Overworld.0.2.0") world.GetZone("Overworld.2.0.0");
            var z=world.GetZone(id);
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



        const string Home="Overworld.0.3.0";

        [Test]
        public void PickedRedStaysGoneWhenReturningToTheBank()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Home);
            world.SetActiveZone(z);
            var red=z.GetReadOnlyEntities().First(e=>e.BlueprintName=="GroveRedGrowth" && z.LevelOf(e)==WalkLevel.Upper);
            var at=z.GetEntityCell(red);
            var near=Steps.Select(d=>z.GetCell(at.X+d.dx,at.Y+d.dy,WalkLevel.Upper)).First(c=>c!=null && !c.BlocksMovement());
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,near.X,near.Y,WalkLevel.Upper));
            foreach(var c in new[]{near,z.GetCell(near.X,near.Y)}) c.IsVisible=c.Explored=true;
            StringAssert.Contains("Spring bank",LookQueryService.BuildSnapshot(player,z,near.X,near.Y).Header);
            var old=HarvestablePart.Factory;
            var action=GameEvent.New("InventoryAction");
            try
            {
                HarvestablePart.Factory=scope.Factory;
                action.SetParameter("Command","Harvest");
                action.SetParameter("Actor",player);
                action.SetParameter("Zone",z);
                action.SetParameter("Random",new System.Random(65));
                red.FireEvent(action);
                Assert.True(action.Handled);
                Assert.Null(z.GetEntityCell(red));
            }
            finally { action.Release(); HarvestablePart.Factory=old; }

            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("springwell","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(Home);
            Assert.True(back.HasSpringwell);
            Assert.False(back.HasMossreach || back.HasGrainBank || back.HasSporewalk);
            Assert.AreSame(back.GetCell(near.X,near.Y,WalkLevel.Upper),back.GetEntityCell(state.Player));
            Assert.False(back.GetReadOnlyEntities().Any(e=>e.ID==red.ID));
            Assert.True(state.Player.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName=="GroveRed"));
            Assert.True(back.RemoveEntity(state.Player));
            foreach(var foot in Feet(back))
            {
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
                back.UpperLayout.TryStair(foot.X,foot.Y,out var top);
                Assert.False(back.RemoveEntity(back.GetCell(top.x,top.y).Objects.Single()));
            }
            Check(back,GrovelandsCompositionPlan.Create(Home,65,Formation.Grove));
        }
    }
}
