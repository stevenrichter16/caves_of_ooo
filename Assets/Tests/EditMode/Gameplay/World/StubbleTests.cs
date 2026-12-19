using CavesOfOoo.Core;
using NUnit.Framework;
using System.Linq;
using System.Collections.Generic;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public sealed class StubbleTests
    {
        const string Gate="Overworld.8.9.0",Isle="Overworld.7.11.0";
        [TestCase(Gate,34,13,"Sack")][TestCase(Isle,39,19,"Crate")]
        public void TwoApproachesToCroftStores(string id,int x,int y,string purpose)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var p=SpreadCompositionPlan.Create(id,65,Formation.Fallow,world.Exploration.Find(id).Topology);
            Assert.NotNull(z.UpperLayout);
            Assert.True(z.GetCell(x,y,WalkLevel.Upper).Objects.Any(e=>e.BlueprintName==purpose));
            Check(z,p,true);
            Assert.AreEqual(id==Isle ? 4 : 2,Feet(z).Length);
            var berry=z.GetCell(id==Isle ? 63 : 44,id==Isle ? 8 : 7,id==Isle ? WalkLevel.Upper : WalkLevel.Ground);
            Assert.True(berry.Objects.Any(e=>e.BlueprintName=="BerryBush"));
            TestContext.WriteLine("Steps "+id+" "+string.Join(" ",Feet(z).Select(f=>$"{f.X},{f.Y}")));
            foreach(var f in Feet(z))
            {
                z.UpperLayout.TryStair(f.X,f.Y,out var t);
                int dx=t.x-f.X,dy=t.y-f.Y;
                var player=scope.Factory.CreateEntity("Player");
                Assert.True(z.AddEntity(player,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                Assert.AreEqual(WalkLevel.Upper,z.LevelOf(player));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.True(Dry(z,z.GetEntityCell(player),false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(player));
                Assert.True(z.RemoveEntity(player));
            }

            world.SetActiveZone(z);
            var removed=z.GetCell(x,y,WalkLevel.Upper).Objects.Single(e=>e.BlueprintName==purpose);
            Assert.True(z.RemoveEntity(removed));
            var hero=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(hero,x,y,WalkLevel.Upper));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("stubble","test",world,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(id);
            Assert.False(loaded.GetReadOnlyEntities().Any(e=>e.ID==removed.ID));
            Assert.AreSame(loaded.GetCell(x,y,WalkLevel.Upper),loaded.GetEntityCell(state.Player));
            Assert.True(loaded.RemoveEntity(state.Player));
            foreach(var f in Feet(loaded))
            {
                loaded.UpperLayout.TryStair(f.X,f.Y,out var t);
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),t.x,t.y,WalkLevel.Upper));
                Assert.False(loaded.RemoveEntity(loaded.GetCell(t.x,t.y).Objects.Single()));
            }
            Check(loaded,p,false);
        }

        [Test]
        public void CrateAndBothIndependentBanksSurviveContinue()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Isle);
            world.SetActiveZone(z);
            var hero=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(hero,40,19,WalkLevel.Upper));
            var crate=z.GetCell(39,19,WalkLevel.Upper).Objects.Single(e=>e.BlueprintName=="Crate");
            var ids=crate.GetPart<ContainerPart>().Contents.Select(e=>e.ID).ToArray();
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("stubble","test",world,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(Isle);
            Assert.AreSame(loaded.GetCell(40,19,WalkLevel.Upper),loaded.GetEntityCell(state.Player));
            var box=loaded.GetCell(39,19,WalkLevel.Upper).Objects.Single(e=>e.BlueprintName=="Crate");
            Assert.AreEqual(crate.ID,box.ID);
            CollectionAssert.AreEqual(ids,box.GetPart<ContainerPart>().Contents.Select(e=>e.ID));
            Assert.True(loaded.RemoveEntity(state.Player));
            Assert.AreEqual(4,Feet(loaded).Length);
            Check(loaded,SpreadCompositionPlan.Create(Isle,65,Formation.Fallow,world.Exploration.Find(Isle).Topology),true);
        }

        [TestCase(Gate,34,13,"Sack")]
        public void OnlyTransitionsBetweenFullAndEmptyRepaintTheContainer(string id,int x,int y,string kind)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            var c=z.GetCell(x,y,WalkLevel.Upper);
            var container=c.Objects.Single(e=>e.BlueprintName==kind).GetPart<ContainerPart>();
            foreach(var e in container.Contents.ToArray()) Assert.True(container.RemoveItem(e));
            var a=scope.Factory.CreateEntity("Hatchet");
            var b=scope.Factory.CreateEntity("Dagger");
            var prior=ZoneRenderHooks.CellDirtyCallback;
            var redraw=new List<(int,int)>();
            try
            {
                ZoneRenderHooks.CellDirtyCallback=(u,v,source)=>redraw.Add((u,v));
                Assert.True(container.AddItem(a));
                Assert.AreEqual(1,redraw.Count);
                Assert.True(container.AddItem(b));
                Assert.True(container.RemoveItem(a));
                Assert.AreEqual(1,redraw.Count);
                Assert.True(container.RemoveItem(b));
                CollectionAssert.AreEqual(new[]{(x,y),(x,y)},redraw);
            }
            finally { ZoneRenderHooks.CellDirtyCallback=prior; }
        }

        static void Check(Zone z,SpreadCompositionPlan p,bool stocked)
        {
            Assert.True(z.HasStubble);
            Assert.False(z.HasGrainBank || z.HasLoamyard || z.HasBellflower);
            foreach(var e in z.GetReadOnlyEntities())
            {
                if(e.GetPart<SpreadTerritoryPart>()?.Post is Entity post)
                    Assert.AreEqual(WalkLevel.Ground,z.LevelOf(post));
                if(e.BlueprintName is "Tree" or "Bush" or "Hedge" or "Signpost" or "RiverShrine" ||
                    e.GetIntProperty("Spread.CroftPath")!=0)
                {
                    var c=z.GetEntityCell(e);
                    Assert.AreEqual(WalkLevel.Ground,c.Level);
                    Assert.False(c.IsFoundation);
                }
                if(z.LevelOf(e)==WalkLevel.Upper && e.BlueprintName=="Crate")
                {
                    var c=z.GetEntityCell(e);
                    Assert.True(Steps.Any(d=>z.GetCell(c.X+d.dx,c.Y+d.dy,WalkLevel.Upper) is Cell next && !next.BlocksMovement()));
                }
            }
            BellflowerTests.CheckGrassRoutes(z,p,stocked,"Crate");
        }

        [TestCase(1)][TestCase(17)][TestCase(65)][TestCase(1729)][TestCase(88041)]
        public void EveryCroftBankHasTwoStairsAndKeepsTheOriginalGroundRoutes(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int total=0,banks=0,pairs=0,caves=0,tiles=0;
            foreach(var e in world.Exploration.Entries)
            {
                string id=e.ZoneID;
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy ||
                    e.Family is not (SpreadExplorationFamily.None or SpreadExplorationFamily.WorkGang or SpreadExplorationFamily.HuntThroughCover) ||
                    id==ReferenceGladePlan.ZoneID || id is "Overworld.11.9.0" or "Overworld.12.10.0" or "Overworld.11.11.0" or "Overworld.1.6.0" ||
                    FormationSelector.For(BiomeType.Spread,id)!=Formation.Fallow) continue;
                var z=world.GetZone(id);
                if(e.Family==SpreadExplorationFamily.HuntThroughCover)
                {
                    Assert.False(z.HasStubble);
                    continue;
                }
                total++;
                if(!z.HasStubble) continue;
                banks++;
                if(Feet(z).Length==4) pairs++;
                caves+=z.GetReadOnlyEntities().Count(o=>o.HasPart<StairsDownPart>());
                tiles+=z.Cells.Cast<Cell>().Count(c=>c.IsFoundation);
                Check(z,SpreadCompositionPlan.Create(id,seed,Formation.Fallow,e.Topology),true);
                Assert.AreSame(z,world.GetZone(id));
            }
            TestContext.WriteLine($"Crofts {seed} raised {banks}/{total} pairs {pairs} caves {caves} cells {tiles}");
            Assert.Positive(banks);
        }
    }
}
