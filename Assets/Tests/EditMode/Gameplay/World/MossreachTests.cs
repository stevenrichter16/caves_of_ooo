using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    internal static class GroveRoutes
    {
        internal static readonly (int dx,int dy)[] Steps={(0,1),(0,-1),(1,0),(-1,0)};

        // A swim is not a successful return. Check the lower road separately
        // so the test cannot silently use the very feature under test.
        internal static HashSet<Cell> Dry(Zone z,Cell start,bool groundOnly)
        {
            var visited=new HashSet<Cell>{start};
            var queue=new Queue<Cell>();
            queue.Enqueue(start);
            while(queue.Count>0)
            {
                var c=queue.Dequeue();
                foreach(var d in Steps)
                {
                    var n=z.StepDestination(c,c.X+d.dx,c.Y+d.dy);
                    if(n==null || n.BlocksMovement() || groundOnly && n.Level!=WalkLevel.Ground ||
                       n.Level==WalkLevel.Ground && z.TileState.Get(n.X,n.Y) is { IsEmpty:false } || !visited.Add(n)) continue;
                    if(z.StepDestination(n,c.X,c.Y)!=c) Assert.Fail(z.ZoneID+" one way");
                    queue.Enqueue(n);
                }
            }
            return visited;
        }


        internal static Cell[] Feet(Zone z) => z.Cells.Cast<Cell>()
            .Where(c=>!c.IsFoundation && z.UpperLayout.TryStair(c.X,c.Y,out _)).ToArray();
    }

    public class MossreachTests
    {
        const string Home="Overworld.7.3.0";
        static void Access(Zone z,int seed,bool checkUse=false)
        {
            string id=z.ZoneID;
            var p=GrovelandsCompositionPlan.Create(id,seed,Formation.TendrilFen);
            var origin=z.GetCell(0,p.WestY);
            var low=Dry(z,origin,true);
            var all=Dry(z,origin,false);
            foreach(var v in new[]{(0,p.WestY),(79,p.EastY),(p.NorthX,0),(p.SouthX,24)})
                Assert.True(low.Contains(z.GetCell(v.Item1,v.Item2)),id);
            foreach(var cave in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(cave)),id);
            foreach(var e in z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="ChoirTendril"))
            {
                var c=z.GetEntityCell(e);
                Assert.True(Steps.Any(d=>all.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level))),id);
                Assert.True(WorldInteractionSystem.GatherActions(e).Any(a=>a.Command=="Chat"));
            }
            var feet=Feet(z);
            Assert.True(feet.Length==2 || feet.Length==4,id);
            foreach(var foot in feet)
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var t);
                var top=z.GetCell(t.x,t.y,WalkLevel.Upper);
                Assert.True(low.Contains(foot) && low.Contains(z.GetCell(2*foot.X-t.x,2*foot.Y-t.y)),id);
                Assert.True(all.Contains(z.GetCell(2*t.x-foot.X,2*t.y-foot.Y,WalkLevel.Upper)),id);
                Assert.AreSame(foot,z.StepDestination(top,foot.X,foot.Y));
                Assert.AreSame(top,z.StepDestination(foot,t.x,t.y));
            }
            var walkable=new List<Cell>();
            foreach(Cell baseCell in z.Cells)
            {
                int x=baseCell.X,y=baseCell.Y;
                if(!z.UpperLayout.TrySupport(x,y,out var support)) continue;
                var c=z.GetCell(x,y,WalkLevel.Upper);
                Assert.False(p.IsApproach(x,y),id);
                Assert.AreEqual(support==UpperSupport.Span,z.TileState.HasCoating(x,y,"water"),id);
                if(support==UpperSupport.Span)
                {
                    Assert.True(z.UpperLayout.TrySupport(x-1,y,out _) && z.UpperLayout.TrySupport(x+1,y,out _),id);
                    Assert.False(baseCell.IsFoundation);
                }
                if(c.BlocksMovement())
                    Assert.True(c.Objects.Any(e=>e.BlueprintName=="ChoirTendril"));
                else
                {
                    Assert.True(all.Contains(c),id);
                    walkable.Add(c);
                }
            }
            // Prove a return from each component without using the other bank.
            int sections=0;
            while(walkable.Count>0)
            {
                var part=SaltShelfTests.Reach(z,walkable[0],true);
                Assert.AreEqual(2,part.Count(c=>z.UpperLayout.TryStair(c.X,c.Y,out _)),id);
                if(checkUse)
                {
                    bool harvest=part.Any(c=>c.Objects.Any(e=>e.GetPart<HarvestablePart>()?.YieldBlueprint=="GroveRed"));
                    bool talk=part.Any(c=>Steps.Any(d=>z.GetCell(c.X+d.dx,c.Y+d.dy,WalkLevel.Upper)
                        ?.Objects.Any(e=>e.BlueprintName=="ChoirTendril" && e.HasPart<ConversationPart>())==true));
                    Assert.True(talk || harvest,id+" empty rise");
                }
                Assert.Positive(walkable.RemoveAll(c=>part.Contains(c)));
                ++sections;
            }
            Assert.AreEqual(feet.Length,2*sections,id);
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void FenVoicesStayWithinDryReach(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int count=0,raised=0,caves=0,bridged=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                string id=WorldMap.ToZoneID(x,y);
                if(!GrovelandsCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Grovelands,id)!=Formation.TendrilFen) continue;
                var z=world.GetZone(id);
                ++count;
                var voices=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="ChoirTendril").ToList();
                Assert.NotNull(z.UpperLayout,id);
                ++raised;
                var who=voices.SingleOrDefault(e=>z.LevelOf(e)==WalkLevel.Upper);
                Assert.True(voices.Where(e=>z.LevelOf(e)==WalkLevel.Ground).Select(z.GetEntityCell)
                    .Any(c=>z.TileState.HasCoating(c.X,c.Y,"water")),id);
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                int planks=z.Cells.Cast<Cell>().Count(g=>z.UpperLayout.TrySupport(g.X,g.Y,out var s) && s==UpperSupport.Span);
                if(planks>0) ++bridged;
                var goods=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="GroveRedGrowth" && z.LevelOf(e)==WalkLevel.Upper);
                TestContext.WriteLine($"Bank {seed} {id} cells {z.Cells.Cast<Cell>().Count(g=>z.UpperLayout.TrySupport(g.X,g.Y,out _))} boards {planks} voice {who!=null} harvest {goods.Count()} feet "+string.Join(" ",Feet(z).Select(f=>$"{f.X},{f.Y}")));
                if(seed==65 && id==Home)
                {
                    Assert.Positive(planks);
                    Assert.NotNull(who);
                    Assert.AreEqual(4,Feet(z).Length);
                }
                Access(z,seed,true);
                if(who!=null) Assert.True(z.RemoveEntity(who));
                Assert.AreSame(z,world.GetZone(id));
                Access(z,seed);
            }
            TestContext.WriteLine($"Fen {seed} raised {raised}/{count} bridges {bridged} caves {caves}");
            Assert.AreEqual(count,raised);
            Assert.Null(world.GetZone(OverworldZoneManager.WovenDollZoneID).UpperLayout);
        }

        [TestCase(Home)]
        [TestCase("Overworld.0.0.0")][TestCase("Overworld.5.0.0")]
        [TestCase("Overworld.0.1.0")][TestCase("Overworld.5.1.0")]
        [TestCase("Overworld.1.5.0")][TestCase("Overworld.0.8.0")]
        public void RealStepsHaveAnAlternateWayRoundAnOccupant(string id)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            Assert.NotNull(z.UpperLayout);
            var west=GrovelandsCompositionPlan.Create(id,65,Formation.TendrilFen).WestY;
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
                Assert.True(Dry(z,above,false).Contains(z.GetCell(0,west)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(traveler,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(traveler));
                Assert.True(z.RemoveEntity(traveler));
            }
        }


        [TestCase(Home)]
        [TestCase("Overworld.1.5.0")]
        [TestCase("Overworld.0.1.0")]
        public void RedFruitAndTheSpeakersRemainOnTheirOwnFloorAfterContinue(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            world.SetActiveZone(z);
            Assert.NotNull(z.UpperLayout);
            var fruit=z.GetReadOnlyEntities().First(e=>e.BlueprintName=="GroveRedGrowth" && z.LevelOf(e)==WalkLevel.Upper);
            Assert.AreEqual("GroveRed",fruit.GetPart<HarvestablePart>().YieldBlueprint);
            Assert.True(z.RemoveEntity(fruit));
            var speakers=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="ChoirTendril")
                .ToDictionary(e=>e.ID,e=>z.LevelOf(e));
            var stair=Feet(z).First();
            z.UpperLayout.TryStair(stair.X,stair.Y,out var p);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,p.x,p.y,WalkLevel.Upper));
            z.GetCell(p.x,p.y).IsVisible=z.GetCell(p.x,p.y).Explored=true;
            z.GetEntityCell(player).IsVisible=z.GetEntityCell(player).Explored=true;
            StringAssert.Contains("Moss bank",LookQueryService.BuildSnapshot(player,z,p.x,p.y).Header);
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("mossreach","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            Assert.False(back.HasGrainBank);
            Assert.AreSame(back.GetCell(p.x,p.y,WalkLevel.Upper),back.GetEntityCell(state.Player));
            CollectionAssert.AreEquivalent(speakers,back.GetReadOnlyEntities().Where(e=>e.BlueprintName=="ChoirTendril")
                .ToDictionary(e=>e.ID,e=>back.LevelOf(e)));
            Assert.False(back.GetReadOnlyEntities().Any(e=>e.ID==fruit.ID));
            Assert.True(back.RemoveEntity(state.Player));
            foreach(var foot in Feet(back))
            {
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
                back.UpperLayout.TryStair(foot.X,foot.Y,out var t);
                Assert.False(back.RemoveEntity(back.GetCell(t.x,t.y).Objects.Single()));
            }
            Access(back,65);
        }
    }
}
