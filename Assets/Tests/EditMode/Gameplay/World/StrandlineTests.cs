using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class StrandlineTests
    {
        const string Stock="Overworld.17.13.0";
        static readonly (int dx,int dy)[] Steps={(0,1),(0,-1),(1,0),(-1,0)};

        // A swim is not a successful return. Check the lower road separately
        // so the test cannot silently use the very feature under test.
        static HashSet<Cell> Dry(Zone z,Cell start,bool groundOnly)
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
                       n.Level==WalkLevel.Ground && n.Objects.Any(e=>e.HasPart<LiquidPoolPart>()) || !visited.Add(n)) continue;
                    if(z.StepDestination(n,c.X,c.Y)!=c) Assert.Fail(z.ZoneID+" one way");
                    queue.Enqueue(n);
                }
            }
            return visited;
        }

        internal static void Access(Zone z,BeatingCompositionPlan p,bool stocked)
        {
            string id=z.ZoneID;
            var origin=z.GetCell(40,12);
            var low=Dry(z,origin,true);
            var all=Dry(z,origin,false);
            foreach(var v in new[]{(0,p.WestY),(79,p.EastY),(p.NorthX,0),(p.SouthX,24),(p.FocalX,p.FocalY)})
                Assert.True(low.Contains(z.GetCell(v.Item1,v.Item2)),id);
            foreach(var cave in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(cave)),id);
            int flights=0,seams=0;
            Cell first=null;
            var tops=new List<Cell>();
            foreach(var g in z.Cells)
            {
                if(!g.IsFoundation) continue;
                Assert.False(p.IsApproach(g.X,g.Y) || p.IsWater(g.X,g.Y),id);
                Assert.AreEqual("Sand",g.Objects.Single().BlueprintName,id);
                var c=z.GetCell(g.X,g.Y,WalkLevel.Upper);
                if(c.BlocksMovement())
                {
                    Assert.True(c.Objects.Any(e=>e.BlueprintName=="PaleSaltVein" &&
                        e.GetPart<HarvestablePart>()?.YieldBlueprint=="PaleSalt"),id);
                    Assert.True(Steps.Any(d=>all.Contains(z.GetCell(g.X+d.dx,g.Y+d.dy,WalkLevel.Upper))),id);
                    ++seams;
                    continue;
                }
                tops.Add(c);
                first??=c;
                Assert.True(all.Contains(c),id);
                if(!z.UpperLayout.TryStair(c.X,c.Y,out var f)) continue;
                ++flights;
                var foot=z.GetCell(f.x,f.y);
                Assert.True(low.Contains(foot) && low.Contains(z.GetCell(2*f.x-c.X,2*f.y-c.Y)),id);
                Assert.True(all.Contains(z.GetCell(2*c.X-f.x,2*c.Y-f.y,WalkLevel.Upper)),id);
                Assert.AreSame(foot,z.StepDestination(c,f.x,f.y));
                Assert.AreSame(c,z.StepDestination(foot,c.X,c.Y));
            }
            Assert.AreEqual(2,flights,id);
            Assert.AreEqual(stocked ? 1 : 0,seams,id);
            CollectionAssert.AreEquivalent(tops,SaltShelfTests.Reach(z,first,true),id);
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void BothWaysAroundRealBrine(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int count=0,raised=0,caves=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                string id=WorldMap.ToZoneID(x,y);
                if(!BeatingCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Beating,id)!=Formation.BrineLens) continue;
                var z=world.GetZone(id);
                if(id==Stock){Assert.Null(z.UpperLayout);continue;}
                ++count;
                if(!z.HasSaltShelf){TestContext.WriteLine("Flat "+id);continue;}
                ++raised;
                Assert.True(z.HasStrandline);
                var plan=BeatingCompositionPlan.Create(id,seed);
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                var salt=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="PaleSaltVein" && z.LevelOf(e)==WalkLevel.Upper);
                var cell=z.GetEntityCell(salt);
                var feet=z.Cells.Cast<Cell>().Where(c=>!c.IsFoundation && z.UpperLayout.TryStair(c.X,c.Y,out _));
                TestContext.WriteLine(id+(feet.Any(c=>c.Y<11)?" arc":" tongue")+" steps "+string.Join(" ",feet.Select(c=>$"{c.X},{c.Y}"))+$" salt {cell.X},{cell.Y}");
                Access(z,plan,true);
                Assert.True(z.RemoveEntity(salt));
                Assert.AreSame(z,world.GetZone(id));
                Access(z,plan,false);
            }
            TestContext.WriteLine($"Lens {seed} raised {raised}/{count} caves {caves}");
            Assert.Positive(raised);
        }

        internal const string Arc="Overworld.4.15.0", Tongue="Overworld.16.14.0";

        static Cell[] Feet(Zone z) => z.Cells.Cast<Cell>()
            .Where(c=>!c.IsFoundation && z.UpperLayout.TryStair(c.X,c.Y,out _)).ToArray();

        [TestCase(Tongue)][TestCase(Arc)]
        public void RealStepsHaveAnAlternateWayRoundAnOccupant(string id)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            Assert.True(z.HasStrandline);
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

        [TestCase(Arc)][TestCase(Tongue)]
        public void KeptSaltAndChangedBrineRemainIndependentAfterContinue(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            world.SetActiveZone(z);
            var pools=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="BrinePool").ToList();
            var pool=pools.First();
            var source=pool.GetPart<LiquidPoolPart>();
            Assert.AreEqual("brine",source.LiquidId);
            Assert.AreEqual(90,source.Volume);
            source.Volume-=3;
            Assert.True(z.RemoveEntity(pools.Last()));
            var place=z.GetEntityCell(pool);
            var stair=Feet(z).First();
            z.UpperLayout.TryStair(stair.X,stair.Y,out var p);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,p.x,p.y,WalkLevel.Upper));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("strandline","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            Assert.True(back.HasStrandline && back.HasSaltShelf && !back.HasGrainBank);
            Assert.AreSame(back.GetCell(p.x,p.y,WalkLevel.Upper),back.GetEntityCell(state.Player));
            Assert.AreEqual(pools.Count-1,back.GetReadOnlyEntities().Count(e=>e.BlueprintName=="BrinePool"));
            Assert.AreEqual(87,back.GetCell(place.X,place.Y).Objects.Single(e=>e.BlueprintName=="BrinePool").GetPart<LiquidPoolPart>().Volume);
            Assert.True(back.RemoveEntity(state.Player));
            foreach(var foot in Feet(back))
            {
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
                back.UpperLayout.TryStair(foot.X,foot.Y,out var t);
                Assert.False(back.RemoveEntity(back.GetCell(t.x,t.y).Objects.Single()));
            }
            Access(back,BeatingCompositionPlan.Create(id,65),true);
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void WaterStaysInThreeWholeBasinsAndOutOfTheRoutes(int seed)
        {
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!BeatingCompositionPlan.IsWildernessZone(id) ||
                   FormationSelector.For(BiomeType.Beating,id)!=Formation.BrineLens) continue;
                var plan=BeatingCompositionPlan.Create(id,seed);
                var water=new HashSet<(int x,int y)>();
                for(int v=0;v<Zone.Height;v++)
                for(int u=0;u<Zone.Width;u++)
                    if(plan.IsWater(u,v))
                    {
                        Assert.False(plan.IsApproach(u,v),id);
                        water.Add((u,v));
                    }
                int count=0;
                var pending=new Queue<(int x,int y)>();
                while(water.Count>0)
                {
                    ++count;
                    int old=water.Count;
                    pending.Enqueue(water.First());
                    while(pending.Count>0)
                    {
                        var c=pending.Dequeue();
                        if(!water.Remove(c)) continue;
                        foreach(var d in Steps) pending.Enqueue((c.x+d.dx,c.y+d.dy));
                    }
                    Assert.GreaterOrEqual(old-water.Count,20,id);
                }
                Assert.AreEqual(3,count,id);
            }
        }
    }
}
