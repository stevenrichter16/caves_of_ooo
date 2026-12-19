using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Core.WalkLevel;

namespace CavesOfOoo.Tests
{
    public sealed class UpperLevelLayoutTests
    {
        [Test] public void SouthernLaneRetainsAllPavingAndBothLandings()
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=manager.GetZone("Overworld.8.7.0");
            if (z.UpperLayout==null)
                for (int y=15;y<=20;y++)
                for (int x=37;x<=49;x++)
                {
                    var cell=z.GetCell(x,y);
                    if (cell.Occupants.Count!=1 || cell.BlocksMovement() || z.GenReservedCells.Contains((x,y)))
                        TestContext.WriteLine($"Conflict ({x},{y}) {string.Join("/",cell.Objects.Select(e=>e.BlueprintName))} reserved={z.GenReservedCells.Contains((x,y))}");
                }
            Assert.NotNull(z.UpperLayout);
            var actor=MultiCellSpatialTests.Body(null);
            Assert.True(z.AddEntity(actor,39,20));
            Assert.True(MovementSystem.TryMove(actor,z,0,-1));
            Assert.AreEqual(Upper,z.LevelOf(actor));
            Assert.True(MovementSystem.TryMove(actor,z,0,-1));
            for (int i=0;i<8;i++) Assert.True(MovementSystem.TryMove(actor,z,1,0));
            Assert.True(MovementSystem.TryMove(actor,z,0,1));
            Assert.True(MovementSystem.TryMove(actor,z,0,1));
            Assert.AreEqual(Ground,z.LevelOf(actor));
            Assert.AreEqual((47,20),z.GetEntityPosition(actor));
            Assert.True(z.MoveEntity(actor,43,20));
            for (int i=0;i<5;i++) Assert.True(MovementSystem.TryMove(actor,z,0,-1));
            Assert.AreEqual(Ground,z.LevelOf(actor));
            Assert.True(z.GetCell(43,17).Objects.Any(e=>e.BlueprintName=="RoadStone"));
            Assert.AreEqual(3,z.GetReadOnlyEntities().Count(e=>e.BlueprintName=="Crate" && z.LevelOf(e)==Upper));
        }

        [Test]
        public void ArchRequiresAnExistingThroughLaneAndTwoEmptyBanks()
        {
            using var scope=new DensityLootTestScope();
            int built=0;
            foreach(int seed in new[]{1,17,64,65,777,817,1729,3391,88041})
            {
                var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
                var z=manager.GetZone("Overworld.8.7.0");
                Assert.Null(manager.GetZone("Overworld.13.5.0").UpperLayout);
                if (z.UpperLayout==null) continue;
                built++;
                int mid=Enumerable.Range(0,Zone.Width).First(x=>z.GetCell(x,17,Upper)!=null)+6;
                TestContext.WriteLine($"Seed {seed}, lane {mid}");
                for(int x=mid-1;x<=mid+1;x++)
                for(int y=15;y<=20;y++)
                {
                    var c=z.GetCell(x,y);
                    Assert.True(c.Objects.Any(e=>e.BlueprintName=="RoadStone"));
                    Assert.False(c.BlocksMovement());
                }
                for (int x=mid-6;x<=mid+6;x++)
                for (int y=16;y<=19;y++)
                {
                    if (System.Math.Abs(x-mid)<2) continue;
                    var c=z.GetCell(x,y);
                    Assert.True(c.IsFoundation);
                    Assert.False(z.GenReservedCells.Contains((x,y)));
                    Assert.AreEqual("Grass",c.Objects.Single().BlueprintName);
                }
                var actor=MultiCellSpatialTests.Body(null);
                Assert.True(z.AddEntity(actor,mid-4,20));
                Assert.True(MovementSystem.TryMove(actor,z,0,-1));
                Assert.True(MovementSystem.TryMove(actor,z,0,-1));
                for(int i=0;i<8;i++) Assert.True(MovementSystem.TryMove(actor,z,1,0));
                Assert.True(MovementSystem.TryMove(actor,z,0,1));
                Assert.True(MovementSystem.TryMove(actor,z,0,1));
                Assert.AreEqual(Ground,z.LevelOf(actor));
            }
            Assert.GreaterOrEqual(built,1);
        }

        [Test] public void BreakAStockedCrateOverSolidStone()
        {
            using var scope=new DensityLootTestScope();
            var z=TwoFloors();
            var crate=scope.Factory.CreateEntity("Crate");
            var meat=scope.Factory.CreateEntity("DriedMeat");
            Assert.True(z.AddEntity(crate,10,10,Upper));
            crate.GetPart<ContainerPart>().Contents.Add(meat);
            DestructionSystem.Destroy(crate,null,z,"test");
            Assert.Null(z.GetEntityCell(crate));
            Assert.AreSame(z.GetCell(10,10,Upper),z.GetEntityCell(meat));
            Assert.False(z.GetCell(10,10).Objects.Contains(meat));
        }

        [Test] public void WorldMapReturnsToTheSameDeckWithOccupiedRoadBelow()
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=manager.GetZone("Overworld.8.7.0");
            manager.SetActiveZone(z);
            var actor=scope.Factory.CreateEntity("Player");
            var snake=MultiCellSpatialTests.Body(null);
            Assert.True(z.AddEntity(actor,43,18,Upper));
            Assert.True(z.AddEntity(snake,43,18));
            var up=WorldMapTraversal.TryWorldMapVertical(actor,z,false,manager);
            Assert.True(up.Success);
            manager.SetActiveZone(up.NewZone);
            var down=WorldMapTraversal.TryWorldMapVertical(actor,up.NewZone,true,manager);
            Assert.True(down.Success);
            Assert.AreSame(z,down.NewZone);
            Assert.AreSame(z.GetCell(43,18,Upper),z.GetEntityCell(actor));
            Assert.AreSame(z.GetCell(43,18),z.GetEntityCell(snake));
        }

        private static Zone TwoFloors()
        {
            var zone=new Zone("Overworld.8.7.0");
            var layout=new UpperLevelLayout();
            Assert.True(layout.TryAddSurface(10,10,UpperSupport.Solid));
            Assert.True(layout.TryAddSurface(11,10,UpperSupport.Span));
            Assert.True(layout.TryAddSurface(12,10,UpperSupport.Span));
            Assert.True(layout.TryAddStair(10,11,10,10));
            Assert.True(zone.TryInstallUpperLevel(layout));
            Assert.False(layout.TryAddSurface(13,10,UpperSupport.Span));
            return zone;
        }

        [Test] public void CrossInBothDirectionsAndKeepTheRoadOccupied()
        {
            var z=TwoFloors();
            var below=MultiCellSpatialTests.Body(null);
            var above=MultiCellSpatialTests.Body(null);
            var guard=MultiCellSpatialTests.Body(null);
            Assert.True(z.AddEntity(below,11,11));
            Assert.True(z.AddEntity(above,10,11));
            Assert.True(z.AddEntity(guard,12,10,Upper));
            Assert.True(MovementSystem.TryMoveDetailed(above,z,0,-1).Moved);
            Assert.AreEqual(Upper,z.LevelOf(above));
            Assert.True(MovementSystem.TryMove(above,z,1,0));
            Assert.True(MovementSystem.TryMove(below,z,0,-1));
            Assert.AreSame(z.GetCell(11,10),z.GetEntityCell(below));
            Assert.AreSame(z.GetCell(11,10,Upper),z.GetEntityCell(above));
            Assert.AreEqual(3,z.EntityCount);
            Assert.AreEqual(int.MaxValue,SpatialQuery.Distance(z,above,below));
            Assert.False(z.TrySwapEntities(above,below));
            Assert.False(CombatSystem.PerformMeleeAttack(above,below,z,new System.Random(1)));
            Assert.False(MovementSystem.TryMove(above,z,1,0));
            Assert.False(MovementSystem.TryMove(above,z,0,1));
            Assert.False(MovementSystem.TryMove(below,z,-1,0));
            Assert.True(MovementSystem.TryMove(below,z,1,0));
            Assert.True(MovementSystem.TryMove(above,z,-1,0));
            Assert.True(MovementSystem.TryMove(above,z,0,1));
            Assert.AreEqual(Ground,z.LevelOf(above));
        }

        [Test] public void FootprintsAndRebuildStayOnTheirOwnSurface()
        {
            var z=TwoFloors();
            var cargo=MultiCellSpatialTests.Body("0,0;1,0");
            Assert.True(z.AddEntity(cargo,11,10,Upper));
            var walker=MultiCellSpatialTests.Body(null);
            Assert.True(z.AddEntity(walker,12,10));
            z.RebuildEntityCellsFromCells();
            Assert.True(z.GetCell(12,10,Upper).Occupants.Contains(cargo));
            Assert.False(z.GetCell(12,10).Occupants.Contains(cargo));
            Assert.False(z.MoveEntity(cargo,12,10));
            Assert.False(z.TryChangeFootprint(cargo,"0,0;0,1"));
            Assert.True(z.RemoveEntity(cargo));
            Assert.AreEqual(0,z.GetCell(12,10,Upper).Occupants.Count);
            Assert.AreSame(walker,z.GetCell(12,10).Objects.Single());
        }

        [Test] public void ItemDropsStayAboveAnIndependentPile()
        {
            using var scope=new DensityLootTestScope();
            var z=TwoFloors();
            var actor=scope.Factory.CreateEntity("Player");
            var a=scope.Factory.CreateEntity("GoldCoin");
            var b=scope.Factory.CreateEntity("DriedMeat");
            Assert.True(z.AddEntity(actor,11,10,Upper));
            Assert.True(z.AddEntity(a,11,10));
            Assert.True(z.AddEntity(b,11,10,Upper));
            Assert.False(InventorySystem.Pickup(actor,a,z));
            Assert.True(InventorySystem.Pickup(actor,b,z));
            Assert.True(InventorySystem.Drop(actor,b,z));
            Assert.AreSame(z.GetCell(11,10),z.GetEntityCell(a));
            Assert.AreSame(z.GetCell(11,10,Upper),z.GetEntityCell(b));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SaveAndLoadKeepSeparateOwnersAndStairs(bool elevated)
        {
            using var scope=new DensityLootTestScope();
            var z=elevated ? TwoFloors() : new Zone("Overworld.8.7.0");
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            m.CachedZones[z.ZoneID]=z;
            m.SetActiveZone(z);
            var actor=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(actor,11,10,elevated ? Upper : Ground));
            Assert.True(z.AddEntity(scope.Factory.CreateEntity("GoldCoin"),11,10));
            if (elevated) Assert.True(z.AddEntity(scope.Factory.CreateEntity("Sack"),12,10,Upper));
            using var bytes=new System.IO.MemoryStream();
            var session=GameSessionState.Capture("arch","test",m,null,actor);
            session.Save(new SaveWriter(bytes));
            bytes.Position=0;
            var copy=GameSessionState.Load(new SaveReader(bytes,scope.Factory));
            var saved=copy.ZoneManager.ActiveZone;
            Assert.AreEqual(elevated?9:8,copy.SaveVersion);
            Assert.AreEqual(elevated?Upper:Ground,saved.LevelOf(copy.Player));
            Assert.True(saved.GetCell(11,10).Objects.Any(e=>e.BlueprintName=="GoldCoin"));
            if (!elevated) { Assert.Null(saved.UpperLayout); return; }
            Assert.AreEqual("Sack",saved.GetCell(12,10,Upper).Objects.Single().BlueprintName);
            Assert.AreSame(copy.Player,saved.GetCell(11,10,Upper).Objects.Single());
            Assert.True(MovementSystem.TryMove(copy.Player,saved,-1,0));
            Assert.True(MovementSystem.TryMove(copy.Player,saved,0,1));
            Assert.AreEqual(Ground,saved.LevelOf(copy.Player));
        }

        // The center of the player's fourth reference. Ground traffic heads
        // north under a bridge joining two solid courtyards, each with stairs.
        [Test]
        public void WalkAcrossAnArchAndReturnBeneathIt()
        {
            var map=new UpperLevelLayout();
            for (int x=7;x<=13;x++)
                Assert.True(map.TryAddSurface(x,10,x==7 || x==13 ? UpperSupport.Solid : UpperSupport.Span));
            Assert.True(map.TryAddStair(7,11,7,10));
            Assert.True(map.TryAddStair(13,11,13,10));
            var foot=(7,11,Ground);
            Assert.True(map.TryStep(foot,0,-1,out var actor));
            Assert.AreEqual((7,10,Upper),actor);
            for (int i=0;i<6;i++)
            {
                Assert.True(map.TryStep(actor,1,0,out var next));
                actor=next;
                if (actor.x==10) Assert.AreEqual((10,10,Upper),actor);
            }
            Assert.False(map.TryStep(actor,1,0,out _),"No walking off the edge");
            Assert.True(map.TryStep(actor,0,1,out var down));
            Assert.AreEqual((13,11,Ground),down);
            foreach (var step in new[]{(-1,0),(-1,0),(-1,0),(0,-1),(0,-1)})
            {
                Assert.True(map.TryStep(down,step.Item1,step.Item2,out var next));
                Assert.AreEqual(Ground,next.level);
                down=next;
            }
            Assert.AreEqual((10,9,Ground),down);
            Assert.False(map.TryStep((8,10,Ground),-1,0,out _),"Solid court");
            Assert.False(map.TryStep((7,9,Ground),0,1,out _),"No stair on this side");
        }

        [Test]
        public void AStairCannotStealAnUnderpassOrLeaveConflictingEndpoints()
        {
            var map=new UpperLevelLayout();
            Assert.True(map.TryAddSurface(21,6,UpperSupport.Span));
            Assert.True(map.TryAddSurface(20,6,UpperSupport.Solid));
            Assert.False(map.TryAddSurface(20,6,UpperSupport.Span));
            Assert.False(map.TryAddStair(21,5,21,6));
            Assert.False(map.TryAddStair(21,6,20,6));
            Assert.False(map.TryAddStair(19,5,20,6));
            Assert.False(map.TryAddStair(18,6,20,6));
            Assert.True(map.TryAddStair(19,6,20,6));
            Assert.False(map.TryAddStair(20,7,20,6));
            Assert.False(map.TryAddSurface(19,6,UpperSupport.Solid));
            Assert.True(map.TryStep((19,6,Ground),1,0,out var top));
            Assert.True(map.TryStep(top,-1,0,out var bottom));
            Assert.AreEqual((19,6,Ground),bottom);
        }

        [Test]
        public void NoDiagonalShortcutAcrossEmptyAirSolidCornersOrMapEdges()
        {
            var map=new UpperLevelLayout();
            Assert.False(map.TryAddSurface(Zone.Width,0,UpperSupport.Span));
            Assert.False(map.TryAddSurface(0,-1,UpperSupport.Span));
            Assert.False(map.TryStep((0,0,Ground),0,-1,out _));
            Assert.False(map.TryStep((0,0,Ground),0,0,out _));
            Assert.False(map.TryStep((0,0,Ground),0,2,out _));
            Assert.True(map.TryAddSurface(0,0,UpperSupport.Span));
            Assert.True(map.TryAddSurface(1,1,UpperSupport.Span));
            Assert.False(map.TryStep((0,0,Upper),1,1,out _));
            Assert.True(map.TryAddSurface(1,0,UpperSupport.Solid));
            Assert.False(map.TryStep((0,0,Ground),1,1,out _));
            Assert.True(map.TryAddSurface(0,1,UpperSupport.Span));
            Assert.True(map.TryStep((0,0,Upper),1,1,out _));
            Assert.False(map.TryStep((2,1,Upper),-1,0,out _));
        }

        // Use the populated roads' actual east-west paving. Verify a north-
        // south crossing can coexist without replacing or retagging any stone.
        [TestCase("Overworld.8.7.0",430)]
        [TestCase("Overworld.13.5.0",442)]
        public void CrossingLeavesThePopulatedOldRoadInPlace(string id,int count)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone=manager.GetZone(id);
            bool Paved(int x,int y)=>zone.GetCell(x,y).Objects.Any(e=>e.BlueprintName=="RoadStone");
            int column=Enumerable.Range(6,68).First(x=>
                Enumerable.Range(x-1,3).All(c=>Paved(c,12) && !zone.GetCell(c,12).BlocksMovement())
                && new[]{6,7,18,19}.All(y=>zone.GetCell(x,y).Objects.Count==1 &&
                    zone.GetCell(x,y).Objects[0].BlueprintName=="Grass"));
            var map=new UpperLevelLayout();
            for (int y=7;y<=18;y++)
                Assert.True(map.TryAddSurface(column,y,y==7 || y==18 ? UpperSupport.Solid : UpperSupport.Span));
            Assert.True(map.TryAddStair(column,6,column,7));
            Assert.True(map.TryAddStair(column,19,column,18));
            var p=(column,6,Ground);
            for (int y=7;y<=19;y++)
            {
                Assert.True(map.TryStep(p,0,1,out var next));
                Assert.AreEqual((column,y,y==19 ? Ground : Upper),next);
                p=next;
            }
            Assert.True(map.TryStep((column-1,12,Ground),1,0,out var road));
            Assert.AreEqual((column,12,Ground),road);
            Assert.True(map.TryStep(road,1,0,out _));
            Assert.AreEqual(count,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="RoadStone"));
            TestContext.WriteLine($"Crossing over ({column},12) in {id}");
        }
    }
}
