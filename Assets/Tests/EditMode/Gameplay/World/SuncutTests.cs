using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public sealed class SuncutTests
    {
        static readonly (int x,int y)[] South={(0,13),(1,13),(2,14)};
        static int Distance(Zone z,Cell start,Cell finish,bool below,bool diagonal=false)
        {
            var cost=new Dictionary<Cell,int>{{start,0}};
            var queue=new Queue<Cell>();
            queue.Enqueue(start);
            while(queue.Count!=0)
            {
                var c=queue.Dequeue();
                if(c==finish)return cost[c];
                for(int dx=-1;dx<=1;dx++)
                for(int dy=-1;dy<=1;dy++)
                {
                    if(dx==0 && dy==0 || !diagonal && dx!=0 && dy!=0)continue;
                    var next=z.StepDestination(c,c.X+dx,c.Y+dy);
                    if(next==null || next.BlocksMovement() || cost.ContainsKey(next) ||
                        below && next.Level!=WalkLevel.Ground)continue;
                    cost[next]=cost[c]+1;
                    queue.Enqueue(next);
                }
            }
            return int.MaxValue;
        }

        [TestCase(0,13)]
        [TestCase(1,13)]
        [TestCase(2,14)]
        [TestCase(3,10)]
        [TestCase(4,11)]
        [TestCase(4,12)]
        [TestCase(3,13)]
        [TestCase(3,14)]
        public void ABlockedStairLeavesARealSecondWayOut(int x,int y)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(WorldMap.ToZoneID(x,y));
            foreach(var foot in Feet(z))
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var end);
                int dx=end.x-foot.X,dy=end.y-foot.Y;
                var player=scope.Factory.CreateEntity("Player");
                var wall=scope.Factory.CreateEntity("SandstoneWall");
                Assert.False(z.AddEntity(wall,foot.X-dx,foot.Y-dy));
                Assert.False(z.AddEntity(wall,end.x+dx,end.y+dy,WalkLevel.Upper));
                Assert.True(z.AddEntity(player,foot.X,foot.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                Assert.AreEqual(WalkLevel.Upper,z.LevelOf(player));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,foot.X,foot.Y));
                Assert.False(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.True(Dry(z,z.GetEntityCell(player),false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(player));
                Assert.True(z.RemoveEntity(player));
            }
        }

        [Test]
        public void DryRimKeepsEveryExitAndOffersTwoWaysToReachTheBeds()
        {
            using var scope=new DensityLootTestScope();
            int count=0,raised=0,harvests=0,caves=0,shortcuts=0;
            var missing=new List<string>();
            var indirect=new List<string>();
            foreach(int seed in new[]{1,17,64,65,777,1729,729490642})
            {
                scope.Seed(seed);
                var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
                foreach(var (x,y) in South)
                {
                    count++;
                    string id=WorldMap.ToZoneID(x,y);
                    var z=world.GetZone(id);
                    var p=OverwritCompositionPlan.Create(id,seed);
                    var entities=z.GetReadOnlyEntities().ToArray();
                    var crops=entities.Where(e=>e.HasPart<CropPart>()).ToArray();
                    var down=entities.Where(e=>e.HasPart<StairsDownPart>()).ToArray();
                    string label=$"{seed} {x},{y}";
                    string Locations(IEnumerable<Entity> owners)=>string.Join(" ",owners.Select(e=>z.GetEntityPosition(e)));
                    TestContext.WriteLine($"Rim {label} S{p.SouthX} W{p.WestY} E{p.EastY} {crops.FirstOrDefault()?.BlueprintName} {Locations(crops)} cave {Locations(down)}");
                    if(z.UpperLayout==null){missing.Add(label);continue;}
                    Assert.True(z.HasSuncut && !z.HasGreenfold && !z.HasGrainBank,label);
                    raised++;
                    if(crops.Length>0)harvests++;
                    caves+=down.Length;
                    var origin=z.GetCell(40,12);
                    var low=Dry(z,origin,true);
                    var all=Dry(z,origin,false);
                    Assert.True(low.Contains(z.GetCell(p.NorthX,0)) && low.Contains(z.GetCell(p.SouthX,24))
                        && low.Contains(z.GetCell(0,p.WestY)) && low.Contains(z.GetCell(79,p.EastY)),label);
                    foreach(var exit in down)Assert.True(low.Contains(z.GetEntityCell(exit)),label);
                    var shelf=z.Cells.Cast<Cell>().Where(c=>c.IsFoundation).ToArray();
                    foreach(var c in shelf)
                    {
                        Assert.True(p.IsRim(c.X,c.Y) && !p.IsApproach(c.X,c.Y),label);
                        Assert.True(all.Contains(z.GetCell(c.X,c.Y,WalkLevel.Upper)),label);
                    }
                    var feet=Feet(z);
                    Assert.AreEqual(2,feet.Length,label);
                    foreach(var foot in feet)
                    {
                        Assert.True(low.Contains(foot));
                        z.UpperLayout.TryStair(foot.X,foot.Y,out var top);
                        Assert.True(low.Contains(z.GetCell(2*foot.X-top.x,2*foot.Y-top.y)));
                        if(foot.Y==top.y)
                        {
                            Assert.False(z.GetCell(foot.X,foot.Y-1).IsFoundation,label);
                            Assert.False(z.GetCell(foot.X,foot.Y+1).IsFoundation,label);
                            Assert.False(z.GetCell(2*foot.X-top.x,foot.Y+1).IsFoundation,label);
                        }
                        Assert.True(all.Contains(z.GetCell(2*top.x-foot.X,2*top.y-foot.Y,WalkLevel.Upper)));
                    }
                    int around=Distance(z,feet[0],feet[1],true),across=Distance(z,feet[0],feet[1],false);
                    Assert.Less(around,int.MaxValue);
                    if(across<around)shortcuts++;
                    int diagonal=Distance(z,feet[0],feet[1],false,true);
                    int detour=Distance(z,feet[0],feet[1],true,true);
                    if(diagonal>=detour)indirect.Add(label);
                    if(seed==65)Assert.Less(across,around,label);
                    var beds=entities.Where(e=>e.HasPart<CultivatedSoilPart>()).ToArray();
                    Assert.AreEqual(2,beds.Length,label);
                    Assert.AreEqual(BiomeCropPlan.ForZone(world,id)==null?0:2,crops.Length,label);
                    foreach(var e in beds.Concat(crops))
                    {
                        var c=z.GetEntityCell(e);
                        Assert.AreEqual(WalkLevel.Upper,c.Level);
                        Assert.True(CultivatedSoilPart.IsCultivated(z,c) && all.Contains(c));
                    }
                    Assert.AreSame(z,world.GetZone(id));
                    TestContext.WriteLine($"Bank {label} {shelf.Length} beds {Locations(beds)} via {string.Join(" ",feet.Select(f=>$"{f.X},{f.Y}"))} across {across} around {around} diagonal {diagonal}/{detour}");
                }
            }
            TestContext.WriteLine($"Suncut {raised}/{count}, {harvests} pairs, {caves} descents, {shortcuts} shortcuts");
            Assert.IsEmpty(missing,string.Join(" / ",missing));
            Assert.IsEmpty(indirect,string.Join(" / ",indirect));
            Assert.GreaterOrEqual(shortcuts,19);
        }
    }
}
