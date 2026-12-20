using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class RillwayTests : FiftyWorldFixture
    {
        [Test]
        public void CarriageApproachDoesNotDoubleBackThroughAnEmptyHedgeGap()
        {
            using var s=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(s.Factory,65,true);
            var z=w.GetZone(WorldMap.ToZoneID(7,2));
            bool Worn(int x,int y)=>z.GetCell(x,y).Objects.Any(e=>e.GetIntProperty("Spread.CroftPath")!=0);
            Assert.AreEqual(178,z.GetReadOnlyEntities().Count(e=>e.BlueprintName=="Hedge"));
            Assert.True(z.GetCell(75,5).Objects.Any(e=>e.BlueprintName=="StrongBox"));
            Assert.LessOrEqual(Enumerable.Range(15,3).Count(x=>Worn(x,8)),1);
            Assert.False(Worn(16,5));
            Assert.Greater(z.GetReadOnlyEntities().Count(e=>e.GetIntProperty("Spread.CroftPath")!=0),50);
        }

        const WalkLevel High=WalkLevel.Upper;
        static Cell[] Top(Zone z)=>z.Cells.Cast<Cell>()
            .Select(c=>z.GetCell(c.X,c.Y,High)).Where(c=>c!=null).ToArray();

        static void CheckRoutes(Zone z,SpreadCompositionPlan p)
        {
            var low=Dry(z,z.GetCell(0,p.WestY),true);
            var both=Dry(z,z.GetCell(0,p.WestY),false);
            foreach(var exit in new[]{z.GetCell(79,p.EastY),z.GetCell(p.NorthX,0),z.GetCell(p.SouthX,24),z.GetCell(40,12)})
                Assert.True(low.Contains(exit),z.ZoneID);
            foreach(var cave in z.GetReadOnlyEntities().Where(o=>o.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(cave)),z.ZoneID);
            var remaining=Top(z).ToHashSet();
            while(remaining.Count>0)
            {
                int stairs=0;
                bool purpose=false;
                var todo=new System.Collections.Generic.Queue<Cell>();
                todo.Enqueue(remaining.First());
                while(todo.Count>0)
                {
                    var c=todo.Dequeue();
                    if(!remaining.Remove(c))continue;
                    Assert.True(both.Contains(c),$"{z.ZoneID} {c.X},{c.Y}");
                    purpose|=c.Objects.Any(o=>o.BlueprintName is "Beehive" or "BerryBush" || o==z.BankPool);
                    if(z.UpperLayout.TryStair(c.X,c.Y,out var foot))
                    {
                        stairs++;
                        Assert.True(low.Contains(z.GetCell(foot.x,foot.y)));
                        Assert.True(low.Contains(z.GetCell(2*foot.x-c.X,2*foot.y-c.Y)));
                    }
                    foreach(var (dx,dy) in Steps)
                        if(z.StepDestination(c,c.X+dx,c.Y+dy) is {Level:High} n && remaining.Contains(n))todo.Enqueue(n);
                }
                Assert.AreEqual(3,stairs,z.ZoneID);
                Assert.True(purpose,z.ZoneID);
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void KeepTheLowExitsAndProveEachIndependentWalk(int seed)
        {
            using var s=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(s.Factory,seed,true);
            int river=0,field=0,piers=0,stands=0,pairs=0,prior=0,caves=0;
            foreach(var e in w.Exploration.Entries)
            {
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy || e.Family!=SpreadExplorationFamily.None)continue;
                var form=FormationSelector.For(BiomeType.Spread,e.ZoneID);
                if(form==Formation.RiverMeadow)river++;
                else if(form==Formation.Fallow)field++;
                else continue;
                var z=w.GetZone(e.ZoneID);
                if(!z.HasRillway)
                {
                    if(z.UpperLayout!=null)prior++;
                    continue;
                }
                if(z.HasRushPier)
                {
                    piers++;
                    Assert.True(z.CanSpill(out _));
                    Assert.AreEqual(6,z.BankPool.GetPart<LiquidPoolPart>().Volume);
                    Assert.True(Top(z).Any(c=>z.TileState.CoatingTurns(c.X,c.Y,"water")==ZoneTileState.Permanent &&
                        !z.GetCell(c.X,c.Y).IsFoundation));
                }
                else
                {
                    stands++;
                    if(Feet(z).Length>3)pairs++;
                }
                caves+=z.GetReadOnlyEntities().Count(o=>o.HasPart<StairsDownPart>());
                CheckRoutes(z,SpreadCompositionPlan.Create(e.ZoneID,seed,form,e.Topology));
                TestContext.WriteLine($"Rill walk {seed} {e.ZoneID} {Top(z).Length} cells {Feet(z).Length} flights");
            }
            TestContext.WriteLine($"Rillway {seed} river {piers}/{river} croft {stands}/{field} pairs {pairs} earlier {prior} caves {caves}");
        }

        [TestCase(12,1,3,17,16)]
        [TestCase(7,2,6,47,17)]
        public void CarryWorkAndAccessThroughContinue(int x,int y,int flights,int u,int v)
        {
            using var s=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(s.Factory,65,true);
            string id=WorldMap.ToZoneID(x,y);
            var z=world.GetZone(id);
            world.SetActiveZone(z);
            Assert.True(z.HasRillway);
            Assert.AreEqual(x==12,z.HasRushPier);
            Assert.AreEqual(flights,Feet(z).Length);
            var player=s.Factory.CreateEntity("Player");
            foreach(var foot in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(foot.X,foot.Y,out var t));
                int dx=t.x-foot.X,dy=t.y-foot.Y;
                Assert.True(z.AddEntity(player,foot.X,foot.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                var top=z.GetCell(t.x,t.y,High);
                Assert.AreSame(top,z.GetEntityCell(player));
                Assert.False(z.RemoveEntity(z.GetCell(t.x,t.y).Objects[0]));
                var snake=s.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,foot.X,foot.Y));
                Assert.False(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.True(Dry(z,top,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(player));
                Assert.True(z.RemoveEntity(player));
            }
            Assert.True(z.AddEntity(player,u,v,High));
            if(x==12)
            {
                Assert.True(z.GetCell(30,16).Objects.Any(e=>e.BlueprintName=="Farmer"));
                Assert.AreEqual(0,z.GetCell(16,15,High).Objects.Single().GetPart<WaterskinPart>().Charges);
                Assert.True(z.CanSpill(out var receiver));
                Assert.AreSame(z.GetCell(17,18),z.GetEntityCell(receiver));
                var source=z.BankPool;
                Assert.AreSame(z.GetCell(17,17,High),z.GetEntityCell(source));
                Assert.True(z.TileState.Get(17,17) is null or { IsEmpty:true });
                source.GetPart<ThermalPart>().Temperature=-5;
                Assert.False(z.CanSpill(out _));
                for(int i=0;i<12;i++)ZoneTileStateSystem.OnPlayerTurnEnd(z);
                Assert.AreEqual(6,source.GetPart<LiquidPoolPart>().Volume);
                source.GetPart<ThermalPart>().Temperature=15;
                for(int i=0;i<23;i++)ZoneTileStateSystem.OnPlayerTurnEnd(z);
                Assert.AreEqual(5,source.GetPart<LiquidPoolPart>().Volume);
                Assert.AreEqual(1,receiver.GetPart<LiquidPoolPart>().Volume);
            }
            else
            {
                Assert.True(z.GetCell(56,18).Objects.Any(e=>e.BlueprintName=="Beehive"));
                Assert.True(z.GetCell(9,4,High).Objects.Any(e=>e.BlueprintName=="BerryBush"));
                var at=z.GetCell(u,v-1,High);
                var b=z.GetCell(u,v-1);
                at.IsVisible=at.Explored=b.IsVisible=b.Explored=true;
                var prev=HarvestablePart.Factory;
                try
                {
                    HarvestablePart.Factory=s.Factory;
                    Assert.True(BiomeAffordanceTests.Act(at.Objects.Single(e=>e.BlueprintName=="Beehive"),player,z));
                }
                finally { HarvestablePart.Factory=prev; }
                Assert.True(player.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName=="Honeycomb"));
            }
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("rillway","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,s.Factory));
            var back=state.ZoneManager.GetZone(id);
            Assert.True(back.HasRillway);
            Assert.AreSame(back.GetCell(u,v,High),back.GetEntityCell(state.Player));
            Assert.AreEqual(flights,Feet(back).Length);
            var reachable=Dry(back,back.GetEntityCell(state.Player),false);
            foreach(var foot in Feet(back))
            {
                Assert.True(reachable.Contains(foot));
                Assert.False(back.AddEntity(s.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
            }
            if(x==12)
            {
                Assert.True(back.CanSpill(out var bed));
                ZoneTileStateSystem.OnPlayerTurnEnd(back);
                Assert.AreEqual(4,back.BankPool.GetPart<LiquidPoolPart>().Volume);
                Assert.AreEqual(2,bed.GetPart<LiquidPoolPart>().Volume);
                for(int i=0;i<60;i++)ZoneTileStateSystem.OnPlayerTurnEnd(back);
                Assert.AreEqual(6,bed.GetPart<LiquidPoolPart>().Volume);
                Assert.False(back.CanSpill(out _));
            }
            else
            {
                Assert.True(state.Player.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName=="Honeycomb"));
                Assert.False(back.GetCell(47,16,High).Objects.Any(e=>e.BlueprintName=="Beehive"));
            }
        }
    }
}
