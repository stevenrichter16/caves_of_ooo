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
        [TestCase(MorrowfastSceneRuntime.ZoneID)]
        public void RoofAndFloorRenderSeparatelyAndRespectVisibility(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var art=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.ArchwayArt");
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            using var sheet=(System.IDisposable)System.Activator.CreateInstance(art,
                flags|BindingFlags.Public,null,new object[]{z},null);
            var draw=art.GetMethod("BuildingAt",flags);
            object Layer(Cell target,string key,bool back=true)
            {
                var row=draw.Invoke(sheet,new object[]{target,back});
                return row.GetType().GetField(key,flags).GetValue(row);
            }
            var panel=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="CampAwning" &&
                z.LevelOf(e)==High && e.GetIntProperty("Building.Trade")>0);
            var gable=z.GetEntityCell(panel);
            var ground=z.GetCell(gable.X,gable.Y);
            ground.Explored=ground.IsVisible=gable.Explored=gable.IsVisible=true;
            var ceiling=Layer(gable,"Overhead");
            var boards=Layer(gable,"Floor");
            Assert.NotNull(ceiling);
            Assert.NotNull(boards);
            Assert.AreNotSame(ceiling,boards);
            Assert.NotNull(Layer(gable,"Detail"));
            Assert.IsNull(Layer(gable,"Detail",false));
            Assert.AreSame(ceiling,Layer(gable,"Overhead"));
            ground.IsVisible=false;
            Assert.IsNull(Layer(gable,"Overhead"));
            ground.IsVisible=true;
            gable.IsVisible=false;
            Assert.IsNull(Layer(gable,"Floor"));
            gable.IsVisible=true;
            panel.GetPart<DestructiblePart>().HP=1;
            Assert.AreNotSame(ceiling,Layer(gable,"Overhead"));
            Assert.AreSame(boards,Layer(gable,"Floor"));
            DestructionSystem.Destroy(panel,null,z,"test");
            Assert.IsNull(Layer(gable,"Overhead"));
            Assert.IsNull(Layer(gable,"Detail"));
            Assert.AreSame(boards,Layer(gable,"Floor"));
            var next=z.GetCell(gable.X+1,gable.Y,High);
            var stone=z.GetCell(next.X,next.Y-1,High);
            z.GetCell(next.X,next.Y).IsVisible=z.GetCell(next.X,next.Y).Explored=true;
            next.Explored=next.IsVisible=true;
            var pitch=Layer(next,"Overhead");
            Assert.NotNull(pitch);
            DestructionSystem.Destroy(stone.Objects.Single(e=>e.BlueprintName=="StoneWall"),null,z,"test");
            Assert.AreSame(pitch,Layer(next,"Overhead"));
            Assert.True(ShadePart.CoversFromAbove(z,next));
            DestructionSystem.Destroy(next.Objects.Single(e=>e.BlueprintName=="Floor"),null,z,"test");
            Assert.AreSame(pitch,Layer(next,"Overhead"));
            Assert.IsNull(Layer(next,"Floor"));
        }

        [TestCase("CampAwning")]
        [TestCase("Floor")]
        public void StationaryStrikeRefreshesOnlyTheAffectedBuildingBlockOnWearChanges(string kind)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(North);
            var target=z.GetReadOnlyEntities().First(e=>e.BlueprintName==kind && z.LevelOf(e)==High);
            var cell=z.GetEntityCell(target);
            var hp=target.GetPart<DestructiblePart>();
            var saved=ZoneRenderHooks.CellDirtyCallback;
            var changed=new List<(int,int)>();
            try
            {
                ZoneRenderHooks.CellDirtyCallback=(x,y,why)=>
                {
                    if(why=="Building block damage")changed.Add((x,y));
                };
                for(int i=1;i<hp.MaxHP;i++)
                {
                    DestructionSystem.Damage(target,1,null,z);
                    Assert.AreEqual(i<hp.MaxHP/2?1:2,changed.Count);
                    Assert.AreEqual((cell.X,cell.Y),changed.Last());
                }
            }
            finally { ZoneRenderHooks.CellDirtyCallback=saved; }
        }

        [Test]
        public void SameKitBuildsAWiderPorchAndSurvivesOpenBays()
        {
            using var scope=new DensityLootTestScope();
            var kit=typeof(Zone).Assembly.GetType("CavesOfOoo.Core.BuildingBlocks");
            var test=new Zone();
            var label=kit.GetNestedType("Sign",BindingFlags.NonPublic);
            var assemble=kit.GetMethod("Porch",BindingFlags.Static|BindingFlags.NonPublic);
            System.Func<Entity,int,int,bool> add=(e,x,y)=>test.AddEntity(e,x,y);
            Assert.True((bool)assemble.Invoke(null,new object[]{scope.Factory,10,6,5,4,System.Enum.Parse(label,"Aid"),add}));
            var entries=test.GetReadOnlyEntities();
            Assert.AreEqual(5,entries.Count(e=>e.BlueprintName=="StoneWall"));
            Assert.AreEqual(20,entries.Count(e=>e.BlueprintName=="Floor"));
            Assert.AreEqual(20,entries.Count(e=>e.BlueprintName=="CampAwning"));
            var remove=test.GetCell(11,7);
            foreach(var e in remove.Objects.ToArray())Assert.True(test.RemoveEntity(e));
            Assert.False(ShadePart.CoversFromAbove(test,remove));
            Assert.True(ShadePart.CoversFromAbove(test,test.GetCell(12,7)));
            Assert.True(ShadePart.CoversFromAbove(test,test.GetCell(10,7)));
        }

        [TestCase(Forest)][TestCase(North)]
        public void IndependentRoofAndDeckGapsSurviveContinue(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            world.SetActiveZone(z);
            Cell[] panels=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="CampAwning" && z.LevelOf(e)==High)
                .Select(e=>z.GetEntityCell(e)).OrderBy(c=>c.X).ThenBy(c=>c.Y).ToArray();
            Assert.AreEqual(9,panels.Distinct().Count());
            foreach(var c in panels)
            {
                var panel=c.Objects.Single(e=>e.BlueprintName=="CampAwning");
                Assert.AreEqual(0,panel.GetPart<ShadePart>().Radius);
                Assert.True(panel.GetIntProperty("Building.Canopy")>0);
                Assert.True(c.Objects.Single(e=>e.BlueprintName=="Floor").GetIntProperty("Building.Boards")>0);
                Assert.True(ShadePart.CoversFromAbove(z,c));
            }
            var hole=panels[4];
            var bare=panels[6];
            var roof=hole.Objects.Single(e=>e.BlueprintName=="CampAwning");
            var boards=bare.Objects.Single(e=>e.BlueprintName=="Floor");
            DestructionSystem.Destroy(roof,null,z,"test");
            DestructionSystem.Destroy(boards,null,z,"test");
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,hole.X,hole.Y,High));
            void Check(Zone map)
            {
                foreach(var old in panels)
                {
                    var c=map.GetCell(old.X,old.Y,High);
                    Assert.AreEqual(old!=hole,ShadePart.CoversFromAbove(map,c));
                    Assert.AreEqual(old!=hole,c.Objects.Any(e=>e.BlueprintName=="CampAwning"));
                    Assert.AreEqual(old!=bare,c.Objects.Any(e=>e.BlueprintName=="Floor"));
                    Assert.True(map.GetCell(old.X,old.Y).IsFoundation);
                }
            }
            Check(z);
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("gap","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            Check(back);
            Assert.AreEqual(High,back.LevelOf(state.Player));
            Assert.True(MovementSystem.TryMove(state.Player,back,0,1));
            Assert.True(ShadePart.CoversFromAbove(back,back.GetEntityCell(state.Player)));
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
            var panels=back.GetReadOnlyEntities().Where(e=>e.BlueprintName=="CampAwning" && back.LevelOf(e)==High).ToArray();
            Assert.AreEqual(9,panels.Length);
            foreach(var panel in panels)DestructionSystem.Destroy(panel,null,back,"test");
            Assert.AreEqual(9,back.GetReadOnlyEntities().Count(e=>e.BlueprintName=="Floor" && back.LevelOf(e)==High));
            Routes(back,65,false);
            Assert.False(back.AddEntity(scope.Factory.CreateEntity("StoneWall"),cell.X,cell.Y,High));
            Assert.True(Fixture(back,"Crate").GetPart<ContainerPart>().Contents.Count>0);
        }
    }
}
