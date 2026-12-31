using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Core.WalkLevel;

namespace CavesOfOoo.Tests
{
    public sealed class UpperLevelLayoutTests
    {
        [Test] public void SparseDeckLookupsPreserveOrderAndRejectWrappedCoordinates()
        {
            var zone = new Zone();
            var layout = new UpperLevelLayout();
            var spans = new[] { (Zone.Width - 1, 0), (0, 1), (Zone.Width - 1, Zone.Height - 1), (0, 0), (18, 8) };
            foreach (var (x, y) in spans) Assert.True(layout.TryAddSurface(x, y, UpperSupport.Span));
            Assert.True(zone.TryInstallUpperLevel(layout));
            CollectionAssert.AreEqual(spans, zone.UpperCells.Select(c => (c.X, c.Y)).ToArray());
            foreach (var cell in zone.UpperCells)
            {
                Assert.AreSame(cell, zone.GetCell(cell.X, cell.Y, Upper));
                Assert.AreNotSame(cell, zone.GetCell(cell.X, cell.Y, Ground));
                Assert.Null(zone.GetCell(cell.X, cell.Y, (WalkLevel)255));
            }
            Assert.Null(zone.GetCell(-1, 1, Upper));
            Assert.Null(zone.GetCell(Zone.Width, 0, Upper));
            Assert.Null(zone.GetCell(Zone.Width, -1, Upper));
            Assert.Null(zone.GetCell(-1, Zone.Height, Upper));
            Assert.Null(zone.GetCell(0, int.MinValue, Upper));
            Assert.Null(zone.GetCell(int.MaxValue, int.MaxValue, Upper));
            Assert.Null(zone.GetCell(18, 9, Upper));
        }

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

        [TestCase(false)]
        [TestCase(true)]
        public void ChaseAcrossEitherStairWhileTheOtherIsBlocked(bool east)
        {
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=manager.GetZone("Overworld.8.7.0");
            var target=scope.Factory.CreateEntity("Player");
            var hunter=scope.Factory.CreateEntity("SariSnake");
            Assert.True(z.AddEntity(target,43,18,Upper));
            Assert.True(z.AddEntity(hunter,43,18));
            Assert.True(z.AddEntity(MultiCellSpatialTests.Body(null),east ? 39:47,19,Upper));
            var path=FindPath.ToContact(z,hunter,target);
            Assert.True(path.Usable);
            Assert.False(FindPath.ToContact(z,hunter,target,maxNodes:1).Usable);
            bool climbed=false;
            foreach(var step in path.Steps)
            {
                Assert.True(MovementSystem.TryMove(hunter,z,step.dx,step.dy));
                if (!climbed && z.LevelOf(hunter)==Upper)
                {
                    Assert.AreEqual((east ? 47:39,19),z.GetEntityPosition(hunter));
                    climbed=true;
                }
            }
            Assert.True(climbed);
            Assert.AreEqual(1,SpatialQuery.Distance(z,hunter,target));
            Assert.AreSame(z.GetCell(43,18,Upper),z.GetEntityCell(target));
        }

        [Test]
        public void SearchDistinguishesTwoEndsAtIdenticalCoordinates()
        {
            var z=TwoFloors();
            var actor=MultiCellSpatialTests.Body(null);
            Assert.True(z.AddEntity(actor,11,10,Upper));
            var path=StairTravel.PathTo(z,actor,11,10);
            Assert.NotNull(path);
            Assert.Greater(path.Count,0);
            foreach (var (dx,dy) in path) Assert.True(MovementSystem.TryMove(actor,z,dx,dy));
            Assert.AreSame(z.GetCell(11,10),z.GetEntityCell(actor));
            Assert.True(FindPath.Search(z,11,10,11,10,actor:actor).Usable);
            var up=FindPath.Search(z,11,10,11,10,actor:actor,goalLevel:Upper);
            Assert.True(up.Usable);
            Assert.AreEqual(path.Count,up.Steps.Count);
            Assert.False(FindPath.Search(z,11,10,11,10,actor:actor,goalLevel:Upper,
                canEnterCell:c=>c.Level==Ground).Usable);
        }

        [Test] public void LookPicksOneVisibleSurfaceAndNeverCarriesAHiddenTarget()
        {
            using var scope=new DensityLootTestScope();
            var z=TwoFloors();
            var player=scope.Factory.CreateEntity("Player");
            var snake=scope.Factory.CreateEntity("SariSnake");
            Assert.True(z.AddEntity(player,11,10,Upper));
            Assert.True(z.AddEntity(snake,11,10));
            FieldOfView.Compute(z,11,10,4);
            var cursor=new WorldCursorState();
            cursor.Activate(WorldCursorMode.Look,z,11,10,11,10);
            Assert.AreSame(player,LookQueryService.Inspect(player,cursor).PrimaryEntity);
            Assert.True(cursor.SwitchSurface(player));
            var road=LookQueryService.Inspect(player,cursor);
            Assert.AreSame(snake,road.PrimaryEntity);
            Assert.AreSame(z.GetEntityCell(snake),road.Cell);
            Assert.AreEqual(11,cursor.X);
            Assert.AreEqual(10,cursor.Y);
            cursor.MoveBy(1,0);
            Assert.AreSame(z.GetCell(12,10,Upper),LookQueryService.Inspect(player,cursor).Cell);
            cursor.MoveBy(-1,0);
            Assert.AreSame(player,LookQueryService.Inspect(player,cursor).PrimaryEntity);
            Assert.True(cursor.SwitchSurface(player));
            z.GetCell(11,10).IsVisible=false;
            Assert.False(cursor.SwitchSurface(player));
            var unknown=LookQueryService.Inspect(player,cursor);
            Assert.Null(unknown.PrimaryEntity);
            Assert.Null(unknown.Cell);
            Assert.IsEmpty(unknown.DetailLines);
            cursor.Activate(WorldCursorMode.ThrowTarget,z,11,10,11,10);
            Assert.False(cursor.SwitchSurface(player));
        }

        [Test] public void PreviewAndControllerPathAgreeAcrossStairs()
        {
            var z=TwoFloors();
            var actor=ControllerTravelTests.Actor(z,10,11);
            var cursor=new WorldCursorState();
            cursor.Activate(WorldCursorMode.InspectTarget,z,10,10,10,11);
            Assert.AreSame(z.GetCell(10,10,Upper),cursor.FocusCell(actor));
            var hidden=ControllerTravel.BuildReachable(z,actor);
            Assert.False(hidden.CanReach(11,10,Upper));
            FieldOfView.Compute(z,10,11,6);
            var map=ControllerTravel.BuildReachable(z,actor);
            Assert.True(map.CanReach(11,10,Upper));
            Assert.True(map.CanReach(11,10,Ground));
            Assert.False(map.CanReach(10,10,Ground));
            Assert.False(map.CanReach(11,10,(WalkLevel)2));
            foreach(var floor in new[]{Upper,Ground})
            {
                var goal=z.GetCell(11,10,floor);
                for(int i=0;i<8 && z.GetEntityCell(actor)!=goal;i++)
                {
                    Assert.True(ControllerTravel.TryStepTowardPoint(z,actor,11,10,out int dx,out int dy,floor));
                    var from=z.GetEntityCell(actor);
                    var next=z.StepDestination(from,from.X+dx,from.Y+dy);
                    Assert.True(MovementSystem.TryMove(actor,z,dx,dy));
                    Assert.AreSame(next,z.GetEntityCell(actor));
                }
                Assert.AreSame(goal,z.GetEntityCell(actor));
            }
        }

        [TestCase(Upper)]
        [TestCase(Ground)]
        public void ThrowAcrossOccupiedSpanOnlyHitsItsOwnFloor(WalkLevel route)
        {
            using var scope=new DensityLootTestScope();
            var z=TwoFloors();
            var other=route==Upper ? Ground : Upper;
            var actor=scope.Factory.CreateEntity("Player");
            var below=scope.Factory.CreateEntity("MarlbackScrabbler");
            var target=scope.Factory.CreateEntity("MarlbackScrabbler");
            var knife=scope.Factory.CreateEntity("Dagger");
            Assert.True(z.AddEntity(actor,11,10,route));
            Assert.True(z.AddEntity(below,11,10,other));
            Assert.True(z.AddEntity(target,12,10,route));
            Assert.True(z.AddEntity(knife,11,10,route));
            foreach(var e in new[]{actor,below,target})
                z.GetEntityCell(e).IsVisible=z.GetEntityCell(e).Explored=true;
            Assert.AreSame(knife,ThrowTrajectory.ResolveIntent(z,actor,11,10,true).Target);
            var wrong=ThrowIntent.AtEntity(below,11,10);
            Assert.False(ThrowTrajectory.ValidateIntent(z,actor,wrong,false,out _));
            var intent=ThrowTrajectory.ResolveIntent(z,actor,12,10,true);
            Assert.AreSame(target,intent.Target);
            var preview=ThrowPreview.Build(z,actor,knife,intent,10,false,false);
            Assert.AreSame(target,preview.Trace.HitEntity);
            Assert.AreSame(z.GetEntityCell(target),preview.Trace.RestCell);
            Assert.True(preview.IsCurrent(z,actor,12,10));
            z.GetEntityCell(target).IsVisible=false;
            Assert.False(preview.IsCurrent(z,actor,12,10));
            var hidden=ThrowPreview.Build(z,actor,knife,intent,10,false,false);
            Assert.True(hidden.Trace.Uncertain);
            Assert.IsNull(hidden.Trace.Intent.Target);
            Assert.IsNull(hidden.Trace.HitEntity);
            z.GetEntityCell(target).IsVisible=true;
            int hp=below.GetStatValue("Hitpoints");
            var result=InventorySystem.ExecuteCommand(new Core.Inventory.Commands.ThrowItemCommand(
                knife,intent,new System.Random(123)),actor,z);
            Assert.True(result.Success);
            Assert.AreEqual(hp,below.GetStatValue("Hitpoints"));
            Assert.AreSame(z.GetCell(12,10,route),z.GetEntityCell(knife));
        }

        [Test] public void ThrowFromDeckCannotTakeFromRoadOrLeaveDeck()
        {
            using var scope=new DensityLootTestScope();
            var z=TwoFloors();
            var actor=scope.Factory.CreateEntity("Player");
            var dagger=scope.Factory.CreateEntity("Dagger");
            Assert.True(z.AddEntity(actor,11,10,Upper));
            Assert.True(z.AddEntity(dagger,11,10,Ground));
            Assert.False(InventorySystem.Throw(actor,dagger,12,10,z));
            Assert.AreSame(z.GetCell(11,10),z.GetEntityCell(dagger));
            Assert.True(z.RemoveEntity(dagger));
            Assert.True(z.AddEntity(dagger,11,10,Upper));
            Assert.False(InventorySystem.Throw(actor,dagger,13,10,z));
            Assert.AreSame(z.GetCell(11,10,Upper),z.GetEntityCell(dagger));
            Assert.True(InventorySystem.Throw(actor,dagger,10,10,z));
            Assert.AreSame(z.GetCell(10,10,Upper),z.GetEntityCell(dagger));
            Assert.True(MovementSystem.TryMove(actor,z,-1,0));
            Assert.True(InventorySystem.Pickup(actor,dagger,z));
        }

        [Test] public void RetrieverClimbsToFetchAndBringsTheSameUnitBackDown()
        {
            using var log=new DensityPetRetrievalTests.LogScope();
            var z=TwoFloors();
            var dog=DensityPetRetrievalTests.Creature(z,12,10,"dog",true);
            var actor=DensityPetRetrievalTests.Creature(z,10,11,"thrower");
            var item=DensityPetRetrievalTests.Item();
            Assert.True(MovementSystem.TryMove(actor,z,0,-1));
            Assert.True(z.AddEntity(item,10,10,Upper));
            Assert.True(InventorySystem.Throw(actor,item,12,10,z));
            Assert.AreSame(z.GetCell(12,10,Upper),z.GetEntityCell(item));
            Assert.NotNull(DensityPetRetrievalTests.Fetch(dog));
            DensityPetRetrievalTests.Turn(dog);
            Assert.IsNull(item.GetPart<PhysicsPart>().InInventory,"No pickup through the deck.");
            Assert.True(MovementSystem.TryMove(actor,z,0,1));
            Assert.True(MovementSystem.TryMove(actor,z,-1,0));
            bool climbed=false,carried=false;
            for(int i=0;i<30 && DensityPetRetrievalTests.Fetch(dog)!=null;i++)
            {
                DensityPetRetrievalTests.Turn(dog);
                climbed |= z.LevelOf(dog)==Upper;
                carried |= z.LevelOf(dog)==Upper && item.GetPart<PhysicsPart>().InInventory==dog;
            }
            Assert.True(climbed);
            Assert.True(carried);
            DensityPetRetrievalTests.Returned(z,dog,actor,item);
            Assert.AreEqual(Ground,z.LevelOf(item));
        }

        [Test] public void BrokenLineStopsAtTheNearEdgeEvenIfTheFarSideIsWalkable()
        {
            using var scope=new DensityLootTestScope();
            var z=new Zone("turn");
            var layout=new UpperLevelLayout();
            foreach(var pair in new[]{(10,10),(11,10),(11,9),(12,9),(13,9),(13,10)})
                Assert.True(layout.TryAddSurface(pair.Item1,pair.Item2,pair==(10,10) ? UpperSupport.Solid : UpperSupport.Span));
            Assert.True(layout.TryAddStair(10,11,10,10));
            Assert.True(z.TryInstallUpperLevel(layout));
            var actor=scope.Factory.CreateEntity("Player");
            var dagger=scope.Factory.CreateEntity("Dagger");
            var target=scope.Factory.CreateEntity("MarlbackScrabbler");
            Assert.True(z.AddEntity(actor,10,10,Upper));
            Assert.True(z.AddEntity(target,13,10,Upper));
            foreach(var cell in new[]{z.GetEntityCell(actor),z.GetCell(11,10,Upper),z.GetEntityCell(target)})
                cell.Explored=cell.IsVisible=true;
            var intent=ThrowIntent.AtEntity(target,13,10);
            Assert.True(ThrowTrajectory.Trace(z,actor,dagger,intent,5,true).Uncertain);
            z.GetCell(12,10).Explored=z.GetCell(12,10).IsVisible=true;
            foreach(bool preview in new[]{true,false})
            {
                var trace=ThrowTrajectory.Trace(z,actor,dagger,intent,5,preview);
                Assert.True(trace.BlockedBySolid);
                Assert.IsNull(trace.HitEntity);
                Assert.AreSame(z.GetCell(11,10,Upper),trace.RestCell);
                Assert.AreEqual(1,trace.FlightPath.Count);
                Assert.AreEqual(Upper,trace.FlightPath[0].Level);
            }
        }

        [Test] public void DirectAttacksAndSplashStayOnTheSelectedSurface()
        {
            using var scope=new DensityLootTestScope();
            var z=TwoFloors();
            var actor=scope.Factory.CreateEntity("Player");
            var decoy=scope.Factory.CreateEntity("MarlbackScrabbler");
            var target=scope.Factory.CreateEntity("MarlbackScrabbler");
            Assert.True(z.AddEntity(actor,10,10,Upper));
            Assert.True(z.AddEntity(decoy,11,10,Ground));
            Assert.True(z.AddEntity(target,12,10,Upper));
            foreach(var cell in new[]{z.GetEntityCell(actor),z.GetCell(11,10,Upper),z.GetEntityCell(target),z.GetEntityCell(decoy)})
                cell.Explored=cell.IsVisible=true;
            Assert.AreSame(target,LineTargeting.TraceFirstImpact(z,actor,10,10,1,0,4).HitEntity);
            Assert.AreSame(target,LineTargeting.TraceMeleeReach(z,actor,10,10,1,0,3).HitEntity);
            Assert.AreSame(target,Skills.SkillLine.Collect(z,actor,10,10,1,0,4).Single());
            Assert.AreSame(target,Skills.SkillLine.FirstVisibleContact(z.GetEntityCell(actor),actor,1,0,4,out _,out _));
            z.GetEntityCell(target).IsVisible=false;
            Assert.Null(Skills.SkillLine.FirstVisibleContact(z.GetEntityCell(actor),actor,1,0,4,out _,out _));
            var cells=new System.Collections.Generic.List<Cell>();
            ThrowPayloadResolver.CollectFootprint(z,z.GetCell(11,10,Upper),false,cells);
            Assert.IsTrue(cells.Count>0 && cells.All(c=>c.Level==Upper));
            var item=scope.Factory.CreateEntity("Dagger");
            item.AddPart(new GasGrenadePart());
            Assert.True(z.AddEntity(item,10,10,Upper));
            Assert.False(InventorySystem.Throw(actor,item,11,10,z));
            Assert.AreSame(z.GetCell(10,10,Upper),z.GetEntityCell(item));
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

        [TestCase(10)] // Solid support, no usable road underneath.
        [TestCase(11)] // A span with another pile on the road.
        public void RefusedPickupKeepsTheOriginalSurface(int x)
        {
            using var scope = new DensityLootTestScope();
            var zone = TwoFloors();
            var actor = scope.Factory.CreateEntity("Player");
            var item = scope.Factory.CreateEntity("DriedMeat");
            var other = scope.Factory.CreateEntity("GoldCoin");
            var inventory = actor.GetPart<InventoryPart>();
            var source = zone.GetCell(x, 10, Upper);
            Assert.True(zone.AddEntity(actor, x, 10, Upper));
            Assert.True(zone.AddEntity(item, x, 10, Upper));
            Assert.True(zone.AddEntity(other, 11, 10, Ground));
            Assert.Greater(InventoryPart.GetItemWeight(item), 0);
            inventory.MaxWeight = inventory.GetCarriedWeight();
            Assert.False(InventorySystem.Pickup(actor, item, zone));
            Assert.AreSame(source, zone.GetEntityCell(item));
            Assert.AreEqual(1, source.Objects.Count(e => e == item));
            Assert.False(inventory.Objects.Contains(item));
            Assert.AreSame(zone.GetCell(11, 10), zone.GetEntityCell(other));
            inventory.MaxWeight += InventoryPart.GetItemWeight(item);
            Assert.True(InventorySystem.Pickup(actor, item, zone));
            Assert.IsNull(zone.GetEntityCell(item));
            Assert.True(inventory.Objects.Contains(item));
        }

        private sealed class MoveToRoadBeforePickup : Part
        {
            public Zone Zone;
            public override string Name => "MoveToRoadBeforePickup";
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeforeBeingPickedUp") return true;
                var cell = Zone.GetEntityCell(ParentEntity);
                Zone.RemoveEntity(ParentEntity);
                Zone.AddEntity(ParentEntity, cell.X, cell.Y, Ground);
                return true;
            }
        }

        [Test] public void PickupRechecksFloorWhenAnItemMovesDuringTheAttempt()
        {
            using var scope = new DensityLootTestScope();
            var zone = TwoFloors();
            var actor = scope.Factory.CreateEntity("Player");
            var item = scope.Factory.CreateEntity("DriedMeat");
            item.AddPart(new MoveToRoadBeforePickup { Zone = zone });
            Assert.True(zone.AddEntity(actor, 11, 10, Upper));
            Assert.True(zone.AddEntity(item, 11, 10, Upper));
            Assert.False(InventorySystem.Pickup(actor, item, zone));
            Assert.AreSame(zone.GetCell(11, 10), zone.GetEntityCell(item));
            Assert.False(actor.GetPart<InventoryPart>().Objects.Contains(item));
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
            var hunter=scope.Factory.CreateEntity("SariSnake");
            Assert.True(z.AddEntity(hunter,11,11));
            hunter.GetPart<BrainPart>().PushGoal(new KillGoal(actor) {
                HasLastSeen=true, LastSeenX=11, LastSeenY=10, LastSeenLevel=elevated ? Upper : Ground,
                Searching=true, SearchRemaining=3
            });
            using var bytes=new System.IO.MemoryStream();
            var session=GameSessionState.Capture("arch","test",m,null,actor);
            session.Save(new SaveWriter(bytes));
            Assert.AreEqual(elevated ? 9 : 8,session.CreateInfo().SaveVersion);
            Assert.AreEqual(elevated,System.Text.Encoding.UTF8.GetString(bytes.ToArray()).Contains("LastSeenLevel"));
            bytes.Position=0;
            var copy=GameSessionState.Load(new SaveReader(bytes,scope.Factory));
            var saved=copy.ZoneManager.ActiveZone;
            Assert.AreEqual(elevated?9:8,copy.SaveVersion);
            Assert.AreEqual(elevated?Upper:Ground,saved.LevelOf(copy.Player));
            var search=saved.GetCell(11,11).Objects.Single().GetPart<BrainPart>().FindGoal<KillGoal>();
            Assert.AreEqual(elevated ? Upper : Ground,search.LastSeenLevel);
            Assert.AreEqual(3,search.SearchRemaining);
            Assert.AreSame(copy.Player,search.Target);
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
