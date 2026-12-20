using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class WaypostTests : FiftyWorldFixture
    {
        [Test]
        public void WicketShowsRealHingeDamageAndOpeningOnlyInSight()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone("Overworld.7.1.0");
            world.SetActiveZone(z);
            using var selector=new FlatPixelFallbackCatalog();
            using var art=new FlatPixelSpreadEnvironmentCatalog(selector);
            var c=z.GetCell(9,5);
            var e=c.Objects.Single(o=>o.BlueprintName=="GleanersBuckledWicket");
            c.Explored=c.IsVisible=true;
            Assert.True(art.TryResolveForeground(z,9,5,e,out var sagging));
            Assert.True(art.TryResolveForeground(z,9,5,e,out var repeat));
            Assert.AreSame(sagging,repeat);
            e.GetPart<DestructiblePart>().HP=7;
            Assert.True(art.TryResolveForeground(z,9,5,e,out var nick));
            Assert.AreNotSame(sagging,nick);
            e.GetPart<RepairablePart>().Repaired=true;
            Assert.True(art.TryResolveForeground(z,9,5,e,out var braced));
            Assert.AreNotSame(nick,braced);
            e.GetPart<DoorPart>().IsOpen=true;
            e.GetPart<RenderPart>().RenderString="/";
            Assert.True(art.TryResolveForeground(z,9,5,e,out var open));
            Assert.AreNotSame(braced,open);
            c.IsVisible=false;
            Assert.False(art.TryResolveForeground(z,9,5,e,out _));
            c.IsVisible=true;
            Assert.True(z.RemoveEntity(e));
            Assert.False(art.TryResolveForeground(z,9,5,e,out _));
        }

        [Test]
        public void InfirmaryRoomHasThroughDoorsUsableFurnitureAndLocalWallJoins()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone("Overworld.12.0.0");
            world.SetActiveZone(z);
            Cell Top(int x,int y)=>z.GetCell(x,y,WalkLevel.Upper);
            var art=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.ArchwayArt");
            var mask=art.GetMethod("RoomMask",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            int Join(Cell cell)=>(int)mask.Invoke(null,new object[]{cell});
            var corner=Top(46,3);
            var west=Top(45,3);
            var side=Top(46,4);
            foreach(var cell in new[]{corner,west,side})
            {
                var ground=z.GetCell(cell.X,cell.Y);
                ground.Explored=ground.IsVisible=cell.Explored=cell.IsVisible=true;
                Assert.True(cell.BlocksMovement());
            }
            Assert.AreEqual(12,Join(corner));
            west.IsVisible=false;
            Assert.AreEqual(4,Join(corner));
            west.IsVisible=true;
            z.GetCell(46,4).IsVisible=false;
            Assert.AreEqual(8,Join(corner));
            z.GetCell(46,4).IsVisible=true;
            Assert.AreEqual(12,Join(corner));
            var hero=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(hero,38,6));
            for(int x=39;x<=47;x++)
            {
                Assert.True(MovementSystem.TryMove(hero,z,1,0));
                Assert.AreSame(Top(x,6),z.GetEntityCell(hero));
            }
            Assert.True(Top(42,4).Objects.Any(o=>o.HasPart<BedPart>()));
            Assert.True(Top(44,4).Objects.Any(o=>o.HasPart<ChairPart>()));
            Assert.True(Top(45,4).Objects.Any(o=>o.HasPart<ContainerPart>()));
            Assert.True(Top(43,5).Objects.Any(o=>o.BlueprintName=="HealingTonic"));
            foreach(int col in new[]{42,43,44,45})
                Assert.True(ShadePart.CoversFromAbove(z,Top(col,4)));
            Assert.True(Top(42,7).BlocksMovement());
            Assert.False(Top(43,7).BlocksMovement());
            Assert.True(Top(44,7).BlocksMovement());
            Assert.False(z.GetReadOnlyEntities().Any(o=>o.GetIntProperty("Building.Trade")!=0));
            Assert.True(Top(43,7).Objects.Any(o=>o.HasPart<DoorPart>()));
            Assert.AreEqual(3,z.GetReadOnlyEntities().Where(o=>o.BlueprintName=="Floor" && z.LevelOf(o)==WalkLevel.Upper)
                .Select(o=>o.GetIntProperty("Building.Boards")).Distinct().Count());
            DestructionSystem.Destroy(side.Objects.Single(o=>o.BlueprintName=="StoneWall"),hero,z,"test");
            Assert.AreEqual(8,Join(corner));
            Assert.False(side.BlocksMovement());
            Assert.True(corner.BlocksMovement());
        }

        [TestCase(12,0,4)]
        [TestCase(7,1,2)]
        public void BothApproachesSurviveFurnishingAndContinue(int x,int y,int stairs)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var id=WorldMap.ToZoneID(x,y);
            var z=w.GetZone(id);
            w.SetActiveZone(z);
            Assert.True(z.HasWaypost,id);
            Assert.AreEqual(x==7,z.HasWicketMill);
            Assert.AreEqual(stairs,Feet(z).Length);
            Assert.False(z.HasGrainBank);
            var low=Dry(z,z.GetCell(40,12),true);
            var both=Dry(z,z.GetCell(40,12),false);
            foreach(var c in Upper(z))
                if(!c.BlocksMovement())Assert.True(both.Contains(c),$"Stranded {c.X},{c.Y}");
            var hero=scope.Factory.CreateEntity("Player");
            foreach(var f in Feet(z))
            {
                Assert.True(low.Contains(f));
                Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var t));
                var top=z.GetCell(t.x,t.y,WalkLevel.Upper);
                int dx=t.x-f.X,dy=t.y-f.Y;
                Assert.True(z.AddEntity(hero,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(hero,z,dx,dy));
                Assert.AreSame(top,z.GetEntityCell(hero));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.True(Dry(z,top,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.True(z.RemoveEntity(hero));
            }
            int u=x==7 ? 62 : 38;
            Assert.True(z.AddEntity(hero,u,12,WalkLevel.Upper));
            var other=scope.Factory.CreateEntity("SariSnake");
            Assert.True(z.AddEntity(other,u,12));
            Assert.AreNotSame(z.GetEntityCell(hero),z.GetEntityCell(other));
            Assert.True(z.RemoveEntity(other));
            var roof=z.GetReadOnlyEntities().First(e=>e.GetIntProperty("Building.Canopy")>0);
            var floor=z.GetEntityCell(roof).Objects.Single(e=>e.GetIntProperty("Building.Boards")>0);
            Assert.True(z.RemoveEntity(roof));
            Assert.NotNull(z.GetEntityCell(floor));
            var board=z.GetReadOnlyEntities().First(e=>e!=floor && e.GetIntProperty("Building.Boards")>0);
            Assert.True(z.RemoveEntity(board));
            Assert.AreSame(z,w.GetZone(id));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("waypost","test",w,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(id);
            Assert.True(loaded.HasWaypost);
            Assert.AreEqual(z.HasWicketMill,loaded.HasWicketMill);
            Assert.AreEqual(WalkLevel.Upper,loaded.LevelOf(state.Player));
            Assert.False(loaded.GetReadOnlyEntities().Any(e=>e.ID==roof.ID || e.ID==board.ID));
            Assert.True(loaded.GetReadOnlyEntities().Any(e=>e.ID==floor.ID));
            var reach=Dry(loaded,loaded.GetEntityCell(state.Player),false);
            foreach(var f in Feet(loaded))
            {
                Assert.True(reach.Contains(f));
                loaded.UpperLayout.TryStair(f.X,f.Y,out var t);
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),t.x,t.y,WalkLevel.Upper));
                Assert.False(loaded.RemoveEntity(loaded.GetCell(t.x,t.y).Objects.Single()));
            }
        }

        static Cell[] Upper(Zone z)=>z.Cells.Cast<Cell>()
            .Select(c=>z.GetCell(c.X,c.Y,WalkLevel.Upper)).Where(c=>c!=null).ToArray();

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void LaneAndFieldPassageCoverage(int seed)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int roads=0,hedges=0,posts=0,yards=0,stairs=0,spans=0,caves=0;
            foreach(var e in w.Exploration.Entries)
            {
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy) continue;
                var layout=FormationSelector.For(BiomeType.Spread,e.ZoneID);
                if(e.Family==SpreadExplorationFamily.RoadSpill && layout==Formation.OldRoad) roads++;
                else if(e.Family==SpreadExplorationFamily.FieldPassage && layout==Formation.Hedgerow) hedges++;
                else continue;
                var z=w.GetZone(e.ZoneID);
                if(!z.HasWaypost)continue;
                if(z.HasWicketMill)yards++;else posts++;
                var p=SpreadCompositionPlan.Create(e.ZoneID,seed,layout,e.Topology);
                var low=Dry(z,z.GetCell(0,p.WestY),true);
                foreach(var exit in new[]{z.GetCell(79,p.EastY),z.GetCell(p.NorthX,0),z.GetCell(p.SouthX,24),z.GetCell(40,12)})
                    Assert.True(low.Contains(exit),e.ZoneID);
                var both=Dry(z,z.GetCell(0,p.WestY),false);
                foreach(var c in Upper(z))
                {
                    if(!c.BlocksMovement())Assert.True(both.Contains(c),e.ZoneID);
                    if(!z.GetCell(c.X,c.Y).IsFoundation)
                    {
                        spans++;
                        var b=z.GetCell(c.X,c.Y);
                        Assert.True(b.Objects.Any(o=>o.BlueprintName=="Hedge") || low.Contains(b),e.ZoneID);
                    }
                }
                foreach(var f in Feet(z))
                {
                    stairs++;
                    Assert.True(low.Contains(f),e.ZoneID);
                }
                var all=z.GetReadOnlyEntities();
                foreach(var stair in all.Where(o=>o.HasPart<StairsDownPart>()))
                {
                    caves++;
                    Assert.True(low.Contains(z.GetEntityCell(stair)),e.ZoneID);
                }
                int Stock(string name)=>all.Count(o=>o.BlueprintName==name && z.LevelOf(o)==WalkLevel.Upper);
                if(z.HasWicketMill)
                {
                    Assert.AreEqual(2,Stock("SalvagedTimber"));
                    Assert.True(all.Any(o=>o.BlueprintName=="GleanersBuckledWicket" && RepairablePart.BlocksFunction(o)));
                }
                else
                {
                    Assert.AreEqual(1,Stock("HealingTonic"));
                    Assert.AreEqual(1,Stock("Cistern"));
                    Assert.AreEqual(2,Stock("BerryBush"));
                }
                TestContext.WriteLine($"Waypost {seed} {e.ZoneID} {Upper(z).Length} cells");
            }
            TestContext.WriteLine($"Fitted {seed} roads {posts}/{roads} yards {yards}/{hedges} stairs {stairs} spans {spans} caves {caves}");
        }
    }
}
