using System.Collections.Generic;
using System.Linq;
using static CavesOfOoo.Tests.GroveRoutes;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class SkycupTests : FiftyWorldFixture
    {
        const string North="Overworld.3.2.0", Forest="Overworld.2.3.0";
        const string East="Overworld.4.3.0", South="Overworld.3.4.0";

        [TestCase(North,Formation.SummitScrub)]
        [TestCase(East,Formation.SummitScrub)]
        [TestCase(South,Formation.SummitScrub)]
        [TestCase(Forest,Formation.RimForest)]
        public void OrdinarySummitsUseLiveRelief(string id,Formation expected)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            Assert.AreEqual(expected,StumpCompositionPlan.Create(id,65).Formation);
            var active=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief")
                .GetMethod("Supports",BindingFlags.NonPublic|BindingFlags.Static);
            bool Paint(Zone z)=>(bool)active.Invoke(null,new object[]{z});
            Assert.False(Paint(new Zone(id)));
            Assert.True(Paint(world.GetZone(id)));
        }

        const WalkLevel High=WalkLevel.Upper;
        static readonly string[] Sites={North,Forest,East,South};

        static void Routes(Zone z,int seed,bool shelter)
        {
            var p=StumpCompositionPlan.Create(z.ZoneID,seed);
            string context=z.ZoneID+" seed "+seed;
            Assert.NotNull(z.UpperLayout,context);
            var origin=z.GetCell(0,p.WestY);
            var low=Dry(z,origin,true);
            var both=Dry(z,origin,false);
            foreach(var (x,y) in new[]{(79,p.EastY),(p.NorthX,0),(p.SouthX,24),(p.FocalX,p.FocalY)})
                Assert.True(low.Contains(z.GetCell(x,y)),context);
            foreach(var sentinel in z.GetEntitiesWithTag("Creature").Where(e=>e.BlueprintName=="BrocchiniaSentinel"))
            {
                var at=z.GetEntityCell(sentinel);
                Assert.True(z.GetReadOnlyEntities().Any(e=>e.BlueprintName=="TankBrocchinia" &&
                    z.LevelOf(e)==WalkLevel.Ground && System.Math.Abs(z.GetEntityCell(e).X-at.X)<=2 &&
                    System.Math.Abs(z.GetEntityCell(e).Y-at.Y)<=2),context);
            }
            var toes=Feet(z);
            Assert.AreEqual(4,toes.Length,context);
            foreach(var toe in toes)Assert.True(low.Contains(toe),context);
            int stairs=0,cups=0,lowCups=0,shade=0;
            var tops=new HashSet<Cell>();
            foreach(var g in z.Cells)
            {
                var t=z.GetCell(g.X,g.Y,High);
                if(g.Objects.Any(e=>e.HasPart<StairsDownPart>()))
                {
                    stairs++;
                    Assert.True(low.Contains(g),context);
                }
                if(g.Objects.Any(e=>e.BlueprintName=="TankBrocchinia"))lowCups++;
                if(t==null)continue;
                Assert.True(g.IsFoundation && !p.IsApproach(g.X,g.Y),context);
                foreach(var source in t.Objects.Where(e=>e.BlueprintName=="TankBrocchinia"))
                {
                    Assert.True(LiquidSourcePhase.CanDrawWater(z,source),context);
                    cups++;
                }
                if(ShadePart.CoversFromAbove(z,t))shade++;
                if(!t.BlocksMovement())Assert.True(both.Contains(t),context);
                else Assert.True(Steps.Any(d=>both.Contains(z.GetCell(g.X+d.dx,g.Y+d.dy,High))),context);
                if(!Steps.Any(d=>d.dx!=0 && z.GetCell(g.X+d.dx,g.Y,High)!=null) &&
                   !t.Objects.Any(e=>e.BlueprintName=="TankBrocchinia") &&
                   Steps.Count(d=>z.GetCell(g.X+d.dx,g.Y+d.dy,High)!=null)==1)
                    Assert.False(Steps.Any(d=>low.Contains(z.GetCell(g.X+d.dx,g.Y+d.dy))),
                        $"Unnecessary stone projection {g.X},{g.Y} in {context}");
                tops.Add(t);
            }
            Assert.AreEqual(8,cups+lowCups,context);
            Assert.GreaterOrEqual(lowCups,5,context);
            Assert.Positive(cups,context);
            Assert.AreEqual(shelter?9:0,shade,context);
            int count=0;
            TestContext.WriteLine($"Banks {context} tiles {tops.Count} caves {stairs}");
            if(seed==65)
            {
                var fixtures=tops.Where(t=>t.Objects.Count>0).OrderBy(c=>c.X).ThenBy(c=>c.Y);
                TestContext.WriteLine("Steps "+z.ZoneID+" "+string.Join(" ",toes.Select(c=>$"{c.X},{c.Y}"))+
                    " work "+string.Join(" ",fixtures.Select(c=>$"{c.Objects[0].BlueprintName}:{c.X},{c.Y}")));
            }
            while(tops.Count>0)
            {
                var q=new Queue<Cell>();
                q.Enqueue(tops.First());tops.Remove(q.Peek());
                int flights=0,uses=0;
                while(q.Count>0)
                {
                    var t=q.Dequeue();
                    if(z.UpperLayout.TryStair(t.X,t.Y,out _))flights++;
                    if(t.Objects.Any(e=>e.HasPart<WellPart>() || e.HasPart<ContainerPart>()))uses++;
                    foreach(var d in Steps)
                    {
                        var n=z.GetCell(t.X+d.dx,t.Y+d.dy,High);
                        if(n!=null && tops.Remove(n))q.Enqueue(n);
                    }
                }
                Assert.AreEqual(2,flights,context);
                Assert.Positive(uses,context);
                count++;
            }
            Assert.AreEqual(2,count,context);
        }

        [TestCase(65)][TestCase(64)][TestCase(17)][TestCase(1)][TestCase(777)]
        [TestCase(1729)][TestCase(729490642)]
        public void EveryoneKeepsTheTraverseAndEachUpperAreaHasAUse(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            foreach(var site in Sites)Routes(world.GetZone(site),seed,true);
        }

        [TestCase(Forest)][TestCase(North)][TestCase(East)][TestCase(South)]
        public void OccupiedStairStillHasAnExitAndEditsCannotCloseTheLastRoute(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            Assert.NotNull(z.UpperLayout);
            foreach(var f in Feet(z))
            {
                z.UpperLayout.TryStair(f.X,f.Y,out var t);
                int dx=t.x-f.X,dy=t.y-f.Y;
                var player=scope.Factory.CreateEntity("Player");
                Assert.False(z.AddEntity(scope.Factory.CreateEntity("StoneWall"),f.X,f.Y));
                Assert.False(z.RemoveEntity(z.GetCell(t.x,t.y).Objects[0]));
                Assert.True(z.AddEntity(player,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                Assert.AreEqual(High,z.LevelOf(player));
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

        [TestCase(North)][TestCase(Forest)]
        public void RoofFollowsTheVisibleShelterAndLiveWindbreak(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var cloth=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="CampAwning" && z.LevelOf(e)==High);
            var peg=z.GetEntityCell(cloth);
            var back=z.GetCell(peg.X,peg.Y-2,High);
            var wall=back.Objects.Single(e=>e.BlueprintName=="StoneWall");
            var artType=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.ArchwayArt");
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            using var sheet=(System.IDisposable)System.Activator.CreateInstance(artType,
                flags|BindingFlags.Public,null,new object[]{z},null);
            bool Refresh()=>(bool)artType.GetMethod("RefreshAwning",flags).Invoke(sheet,new object[]{z});
            object Roof()=>artType.GetMethod("ShelterWall",flags).Invoke(sheet,new object[]{wall,back.X,back.Y});
            var ground=z.GetCell(peg.X,peg.Y);
            peg.Explored=ground.Explored=ground.IsVisible=true;
            peg.IsVisible=false;
            Refresh();
            Assert.IsNull(Roof());
            peg.IsVisible=true;
            Assert.True(Refresh());
            var whole=Roof();
            Assert.NotNull(whole);
            Assert.False(Refresh());
            Assert.AreSame(whole,Roof());
            wall.GetPart<DestructiblePart>().HP=1;
            Assert.AreNotSame(whole,Roof());
            ground.IsVisible=false;
            Assert.True(Refresh());
            Assert.IsNull(Roof());
            ground.IsVisible=true;
            Assert.True(Refresh());
            Assert.NotNull(Roof());
            DestructionSystem.Destroy(cloth,null,z,"test");
            Assert.True(Refresh());
            Assert.IsNull(Roof());
        }

        [TestCase(Forest)][TestCase(North)]
        public void ContinueKeepsTheShelterAndTakingItDownReopensOnlyTheSky(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            world.SetActiveZone(z);
            Assert.NotNull(z.UpperLayout);
            Entity Fixture(Zone map,string bp)=>map.GetReadOnlyEntities().First(e=>e.BlueprintName==bp && map.LevelOf(e)==High);
            var anchor=z.GetEntityCell(Fixture(z,"CampAwning"));
            var actor=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(actor,anchor.X,anchor.Y,High));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("summit","test",world,null,actor).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            Assert.AreSame(back,state.ZoneManager.ActiveZone);
            Assert.AreEqual(High,back.LevelOf(state.Player));
            Assert.True(ShadePart.CoversFromAbove(back,back.GetEntityCell(state.Player)));
            Assert.True(back.RemoveEntity(state.Player));
            Routes(back,65,true);
            var wall=Fixture(back,"StoneWall");
            var cell=back.GetEntityCell(wall);
            Assert.True(cell.BlocksMovement());
            DestructionSystem.Destroy(wall,null,back,"test");
            Assert.False(cell.BlocksMovement());
            DestructionSystem.Destroy(Fixture(back,"CampAwning"),null,back,"test");
            Routes(back,65,false);
            Assert.False(back.AddEntity(scope.Factory.CreateEntity("StoneWall"),cell.X,cell.Y,High));
            Assert.True(Fixture(back,"Crate").GetPart<ContainerPart>().Contents.Count>0);
        }
    }
}
