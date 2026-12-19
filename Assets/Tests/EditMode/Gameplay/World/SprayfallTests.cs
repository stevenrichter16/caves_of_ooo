using CavesOfOoo.Core;
using NUnit.Framework;
using System.Linq;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public sealed class SprayfallTests
    {
        const WalkLevel Upper=WalkLevel.Upper;

        internal static int Check(Zone z,int seed)
        {
            var plan=StumpCompositionPlan.Create(z.ZoneID,seed);
            var lower=Dry(z,z.GetCell(0,plan.WestY),true);
            foreach(var (x,y) in new[]{(79,plan.EastY),(plan.NorthX,0),(plan.SouthX,24),(plan.FocalX,plan.FocalY)})
                Assert.True(lower.Contains(z.GetCell(x,y)),z.ZoneID);
            var stairs=Feet(z);
            Assert.AreEqual(4,stairs.Length);
            foreach(var s in stairs) Assert.True(lower.Contains(s));
            var both=Dry(z,z.GetCell(0,plan.WestY),false);
            var upper=both.Where(c=>c.Level==Upper).ToHashSet();
            int crossings=0,arms=0,fish=0;
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                var c=z.GetCell(x,y);
                if(plan.IsApproach(x,y)) Assert.False(c.IsFoundation);
                if(plan.IsHabitat(x,y))
                {
                    Assert.False(c.IsFoundation);
                    Assert.True(c.Objects.Any(e=>e.BlueprintName=="SprayPool"));
                    fish++;
                }
                if(c.Objects.Any(e=>e.HasPart<StairsDownPart>()))Assert.True(lower.Contains(c));
                var high=z.GetCell(x,y,Upper);
                if(high!=null) Assert.True(upper.Contains(high));
            }
            while(upper.Count>0)
            {
                var q=new System.Collections.Generic.Queue<Cell>();
                q.Enqueue(upper.First()); upper.Remove(q.Peek());
                int flights=0,wet=0;
                bool spring=false;
                while(q.Count>0)
                {
                    var c=q.Dequeue();
                    if(c.Objects.Contains(z.BankPool)) spring=true;
                    if(z.UpperLayout.TryStair(c.X,c.Y,out _)) flights++;
                    if(plan.IsHabitat(c.X,c.Y)) wet++;
                    foreach(var (dx,dy) in Steps)
                    {
                        var n=z.GetCell(c.X+dx,c.Y+dy,Upper);
                        if(n!=null && upper.Remove(n)) q.Enqueue(n);
                    }
                }
                Assert.AreEqual(2,flights);
                if(spring) arms++;
                if(wet>=6) crossings++;
            }
            Assert.AreEqual(1,arms);
            Assert.AreEqual(1,crossings);
            return fish;
        }

        [TestCase("Overworld.2.1.0")][TestCase("Overworld.3.1.0")]
        public void GorgeHasADryCrossingAndAnAccessibleSpring(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            Assert.NotNull(z.UpperLayout);
            Assert.True(z.CanSpill(out var bed));
            Assert.AreEqual("SprayPool",bed.BlueprintName);
            var high=z.GetEntityCell(z.BankPool);
            TestContext.WriteLine("Steps "+id+" pool "+high.X+","+high.Y+" "+string.Join(" ",Feet(z).Select(f=>$"{f.X},{f.Y}")));
            int fish=Check(z,65);
            Assert.AreEqual(fish*40,z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="SprayPool" || e==z.BankPool)
                .Sum(e=>e.GetPart<LiquidPoolPart>().Volume));
            foreach(var f in Feet(z))
            {
                z.UpperLayout.TryStair(f.X,f.Y,out var t);
                int dx=t.x-f.X,dy=t.y-f.Y;
                var player=scope.Factory.CreateEntity("Player");
                Assert.True(z.AddEntity(player,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                Assert.AreEqual(Upper,z.LevelOf(player));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.True(Dry(z,z.GetEntityCell(player),false).Contains(z.GetCell(0,StumpCompositionPlan.Create(id,65).WestY)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(player));
                Assert.True(z.RemoveEntity(player));
            }
        }

        [TestCase(65)][TestCase(64)][TestCase(1729)]
        public void FreshFoothillsKeepNativeWaterAndLandings(int seed)
        {
            using var scope=new DensityLootTestScope();
            int raised=0,eligible=0;
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!StumpCompositionPlan.IsWildernessZone(id) || StumpBands.BandAt(x,y)!=StumpBand.Foothills)continue;
                var z=world.GetZone(id);
                eligible++;
                if(z.BankPool==null) { Assert.Null(z.UpperLayout);continue; }
                Check(z,seed);
                raised++;
            }
            TestContext.WriteLine($"Banks {seed} {raised}/{eligible} paired landscapes");
            Assert.Greater(raised,0);
        }
    }

    public sealed class SprayfallFlowTests : FiftyWorldFixture
    {
        [Test]
        public void ContinueOnRockKeepsTurnProgressWaterAndProtectedAccess()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone("Overworld.3.1.0");
            world.SetActiveZone(z);
            Assert.True(z.CanSpill(out var bed));
            var high=z.GetEntityCell(z.BankPool);
            var low=z.GetEntityCell(bed);
            Assert.AreSame(bed,FishPond.PoolAt(z,low.X,low.Y));
            Assert.False(z.TileState.HasCoating(high.X,high.Y,"water"));
            Assert.AreEqual(28,bed.GetPart<LiquidPoolPart>().Volume);
            z.TileState.WriteCoating(low.X,low.Y,"ice",2);
            Assert.False(z.CanSpill(out _));
            z.TileState.RemoveCoating(low.X,low.Y,"ice");
            for(int i=0;i<11;i++) ZoneTileStateSystem.OnPlayerTurnEnd(z);
            Assert.AreEqual(12,z.BankPool.GetPart<LiquidPoolPart>().Volume);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,high.X,high.Y,WalkLevel.Upper));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("gorge","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(z.ZoneID);
            Assert.True(loaded.HasSprayfall);
            Assert.True(loaded.CanSpill(out var receiver));
            Assert.AreEqual(bed.ID,receiver.ID);
            Assert.AreSame(loaded.GetEntityCell(loaded.BankPool),loaded.GetEntityCell(state.Player));
            Assert.AreEqual(WalkLevel.Upper,loaded.LevelOf(state.Player));
            ZoneTileStateSystem.OnPlayerTurnEnd(loaded);
            Assert.AreEqual(11,loaded.BankPool.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(29,receiver.GetPart<LiquidPoolPart>().Volume);
            Assert.True(loaded.RemoveEntity(state.Player));
            SprayfallTests.Check(loaded,65);
            foreach(var foot in Feet(loaded))
            {
                loaded.UpperLayout.TryStair(foot.X,foot.Y,out var to);
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
                Assert.False(loaded.RemoveEntity(loaded.GetCell(to.x,to.y).Objects.Single()));
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),to.x,to.y,WalkLevel.Upper));
            }
            for(int i=0;i<132;i++) ZoneTileStateSystem.OnPlayerTurnEnd(loaded);
            Assert.False(loaded.CanSpill(out _));
            Assert.AreEqual(40,receiver.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(0,loaded.BankPool.GetPart<LiquidPoolPart>().Volume);
        }
    }
}
