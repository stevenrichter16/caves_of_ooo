using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class GleanbankTests : FiftyWorldFixture
    {
        [TestCase(8)][TestCase(9)][TestCase(10)][TestCase(11)]
        public void NorthernFarmAccess(int x)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            string id=$"Overworld.{x}.0.0";
            var z=world.GetZone(id);
            Assert.NotNull(z.UpperLayout,id);
            TestContext.WriteLine($"Farm {x} area {z.Cells.Cast<Cell>().Count(c=>c.IsFoundation)} "+string.Join(" ",z.GetReadOnlyEntities()
                .Where(o=>z.LevelOf(o)==WalkLevel.Upper && o.BlueprintName!="CropRow")
                .Select(o=>$"{o.BlueprintName}@{z.GetEntityCell(o).X},{z.GetEntityCell(o).Y}")));
            Assert.AreEqual(x!=9,z.HasGleanbank);
            Assert.AreEqual(x==8 ? 1 : x==10 ? 2 : 0,z.FarmsteadKind);
            Assert.AreEqual(x==9 ? 4 : x==11 ? 3 : 2,Feet(z).Length);
            var low=Dry(z,z.GetCell(40,12),true);
            foreach(var e in z.GetReadOnlyEntities())
            {
                if(e.HasPart<StairsDownPart>()) Assert.True(low.Contains(z.GetEntityCell(e)));
                if(e.GetPart<SpreadGrazerPart>() is {Configured:true} g)
                {
                    Assert.True(low.Contains(z.GetEntityCell(g.Food)));
                    Assert.True(low.Contains(z.GetEntityCell(g.ReservedRow)));
                }
            }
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
            var spawn=Feet(z).First();
            var hero=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(hero,spawn.X,spawn.Y));
            z.UpperLayout.TryStair(spawn.X,spawn.Y,out var up);
            Assert.True(MovementSystem.TryMove(hero,z,up.x-spawn.X,up.y-spawn.Y));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("glean","test",world,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var loaded=state.ZoneManager.GetZone(id);
            Assert.AreEqual(z.HasGleanbank,loaded.HasGleanbank);
            Assert.AreEqual(z.FarmsteadKind,loaded.FarmsteadKind);
            if(loaded.HasBakehouse)
                Assert.AreEqual("Oven",loaded.GetCell(18,9,WalkLevel.Upper).GetTopVisibleObject()?.BlueprintName);
            Assert.AreEqual(WalkLevel.Upper,loaded.LevelOf(state.Player));
            Assert.True(MovementSystem.TryMove(state.Player,loaded,spawn.X-up.x,spawn.Y-up.y));
            foreach(var f in Feet(loaded))
            {
                loaded.UpperLayout.TryStair(f.X,f.Y,out var t);
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
                Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),t.x,t.y,WalkLevel.Upper));
                Assert.False(loaded.RemoveEntity(loaded.GetCell(t.x,t.y).Objects.Single()));
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void StockAndHarvestStayReachableAcrossFieldPatterns(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int total=0,banks=0,caves=0,cells=0;
            foreach(var e in world.Exploration.Entries)
            {
                string id=e.ZoneID;
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy ||
                   e.Family is not (SpreadExplorationFamily.LastGleanings or SpreadExplorationFamily.CoolingWorkPatch) ||
                   FormationSelector.For(BiomeType.Spread,id)!=Formation.FieldStrips) continue;
                var z=world.GetZone(id);
                total++;
                if(!z.HasGleanbank) continue;
                banks++;
                var p=SpreadCompositionPlan.Create(id,seed,Formation.FieldStrips,e.Topology);
                var low=Dry(z,z.GetCell(0,p.WestY),true);
                var both=Dry(z,z.GetCell(0,p.WestY),false);
                Assert.True(low.Contains(z.GetCell(79,p.EastY)) && low.Contains(z.GetCell(p.NorthX,0)) &&
                    low.Contains(z.GetCell(p.SouthX,24)) && low.Contains(z.GetCell(40,12)),id);
                // Two independent work areas on the cooling farm. Keep the
                // original single-bank bounds for all earlier layouts.
                bool mill=z.Haywater==Zone.HaywaterSite.Mill;
                if(z.Haywater==Zone.HaywaterSite.Barn)Assert.AreEqual(4,Feet(z).Length,id);
                else if(mill)Assert.AreEqual(2,Feet(z).Length,id);
                else Assert.That(Feet(z).Length,Is.InRange(2,3),id);
                foreach(var c in z.Cells.Cast<Cell>().Where(c=>c.IsFoundation))
                {
                    cells++;
                    var upper=z.GetCell(c.X,c.Y,WalkLevel.Upper);
                    if(!upper.BlocksMovement()) Assert.True(both.Contains(upper),id);
                    else Assert.True(upper.Objects.Any(o=>o.BlueprintName is "StoneWall" or "Cistern" or "PetDog" ||
                        mill && (o.BlueprintName=="Oven" && o.HasPart<CampfirePart>() ||
                            o.BlueprintName=="BerryBush" && o.HasPart<HarvestablePart>())), $"{id} {c.X},{c.Y}");
                    Assert.AreEqual(0,c.Objects.Single().GetIntProperty("Spread.FieldWear"));
                }
                bool useful=false;
                foreach(var o in z.GetReadOnlyEntities())
                {
                    if(o.HasPart<StairsDownPart>())
                    {
                        caves++;
                        Assert.True(low.Contains(z.GetEntityCell(o)),id);
                    }
                    if(o.GetPart<SpreadGrazerPart>() is {Configured:true} g)
                    {
                        Assert.True(low.Contains(z.GetEntityCell(g.Food)),id);
                        Assert.True(low.Contains(z.GetEntityCell(g.ReservedRow)),id);
                    }
                    if(z.LevelOf(o)==WalkLevel.Upper)
                        useful|=mill ? o.BlueprintName=="BerryBush" && o.GetPart<HarvestablePart>() is {Harvested:false} :
                            o.BlueprintName=="Sack" && o.HasPart<ContainerPart>() ||
                            o.GetPart<FieldHarvestPart>() is {Harvested:false,YieldCount:>0};
                }
                Assert.True(useful,id);
                Assert.AreSame(z,world.GetZone(id));
            }
            TestContext.WriteLine($"Glean seed {seed} raised {banks}/{total} caves {caves} cells {cells}");
        }

        [Test]
        public void BarnAndCartLaneHaveSeparateOccupantsAndRemovableCover()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone("Overworld.8.0.0");
            var lane=scope.Factory.CreateEntity("Player");
            var courier=scope.Factory.CreateEntity("SariSnake");
            Assert.True(z.AddEntity(lane,65,16));
            Assert.True(z.AddEntity(courier,66,15,WalkLevel.Upper));
            Assert.True(MovementSystem.TryMove(lane,z,1,0));
            Assert.True(MovementSystem.TryMove(courier,z,0,1));
            Assert.AreSame(z.GetCell(66,16),z.GetEntityCell(lane));
            Assert.AreSame(z.GetCell(66,16,WalkLevel.Upper),z.GetEntityCell(courier));
            Assert.True(MovementSystem.TryMove(courier,z,0,1));
            Assert.True(MovementSystem.TryMove(lane,z,1,0));
            Assert.True(MovementSystem.TryMove(lane,z,1,0));
            var bay=z.GetCell(64,12,WalkLevel.Upper);
            Assert.True(ShadePart.CoversFromAbove(z,bay));
            DestructionSystem.Destroy(bay.Objects.Single(e=>e.BlueprintName=="CampAwning"),null,z,"test");
            Assert.False(ShadePart.CoversFromAbove(z,bay));
            Assert.True(ShadePart.CoversFromAbove(z,z.GetCell(65,12,WalkLevel.Upper)));
            Assert.True(bay.Objects.Any(e=>e.BlueprintName=="Floor"));
            Assert.True(z.GetCell(68,15,WalkLevel.Upper).Objects.Any(e=>e.BlueprintName=="PetDog"));
        }

        [Test]
        public void GrainToHeatByTheWestSteps()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone("Overworld.11.0.0");
            var actor=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(actor,39,7,WalkLevel.Upper));
            var row=z.GetCell(40,7,WalkLevel.Upper).Objects.Single(e=>e.BlueprintName=="RipeCropRow");
            var prior=HarvestablePart.Factory;
            try
            {
                HarvestablePart.Factory=scope.Factory;
                Assert.True(BiomeAffordanceTests.Act(row,actor,z));
                Assert.AreEqual(1,BiomeAffordanceTests.Grain(actor));
            }
            finally { HarvestablePart.Factory=prior; }
            foreach(var key in "WAAWWW")
                Assert.True(MovementSystem.TryMove(actor,z,key=='A' ? -1 : 0,key=='W' ? -1 : 0));
            Assert.AreSame(z.GetCell(37,3),z.GetEntityCell(actor));
            Assert.True(z.GetCell(37,2).Objects.Any(o=>o.HasPart<CampfirePart>()));
        }

        [Test]
        public void UpperCounterCooksTheSelectedIngredientAndDrainsOnlyItsOwnWell()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone("Overworld.10.0.0");
            world.SetActiveZone(z);
            const WalkLevel deck=WalkLevel.Upper;
            var actor=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(actor,19,9,deck));
            var oven=z.GetCell(18,9,deck).Objects.Single(e=>e.BlueprintName=="Oven");
            var raw=scope.Factory.CreateEntity("Emberwheat");
            Assert.True(actor.GetPart<InventoryPart>().AddObject(raw));
            var c=z.GetEntityCell(oven);
            c.Explored=c.IsVisible=true;
            z.GetCell(c.X,c.Y).Explored=z.GetCell(c.X,c.Y).IsVisible=true;
            var prior=MaterialReactionResolver.Factory;
            try
            {
                MaterialReactionResolver.Factory=scope.Factory;
                string cmd="CookAt|"+System.Uri.EscapeDataString(z.ZoneID)+"|18|9|"+System.Uri.EscapeDataString(oven.ID);
                Assert.True(BiomeAffordanceTests.Act(raw,actor,z,cmd));
                Assert.AreEqual(0,BiomeAffordanceTests.Grain(actor));
                Assert.False(BiomeAffordanceTests.Act(raw,actor,z,cmd));
            }
            finally { MaterialReactionResolver.Factory=prior; }
            Assert.True(MovementSystem.TryMove(actor,z,0,-1));
            for(int i=0;i<6;i++) Assert.True(MovementSystem.TryMove(actor,z,-1,0));
            var cistern=z.GetCell(13,7,deck).Objects.Single(e=>e.BlueprintName=="Cistern");
            var well=cistern.GetPart<WellPart>();
            for(int i=3;i>0;i--)
            {
                Assert.AreEqual(i,well.Stock);
                Assert.True(BiomeAffordanceTests.Act(cistern,actor,z,"DrawWaterAtWell"));
            }
            Assert.False(well.HasWater);
            Assert.False(BiomeAffordanceTests.Act(cistern,actor,z,"DrawWaterAtWell"));
        }

        [Test]
        public void WaysideCookAndWindbreakUseRealDisclosedOwners()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z = world.GetZone("Overworld.10.0.0");
            world.SetActiveZone(z);
            using var fallback = new FlatPixelFallbackCatalog();
            using var spread = new FlatPixelSpreadEnvironmentCatalog(fallback);
            foreach (var (x,y,id) in new[]{(18,7,"StoneWall"),(19,7,"StoneWall"),(18,9,"Oven"),(20,9,"SpreadWaysideCook")})
            {
                var c = z.GetCell(x,y,WalkLevel.Upper);
                Assert.NotNull(c,id);
                z.GetCell(x,y).Explored=z.GetCell(x,y).IsVisible=true;
                var e = c.Objects.Single(o=>o.BlueprintName==id);
                c.Explored = c.IsVisible = true;
                Assert.AreSame(e,c.GetTopVisibleObject(),"Structural panel hid "+id);
                Assert.False(spread.TryResolveForeground(z,x,y,e,out _),"Upper owner painted on ground");
                Assert.True(spread.TryGetSubjectSprite(z,e,x,y,out var sprite));
                Assert.NotNull(sprite);
                Assert.False(spread.TryGetSubjectSprite(z,e,x+1,y,out _));
                c.IsVisible = false;
                Assert.False(spread.TryResolveForeground(z,x,y,e,out _));
                Assert.False(spread.TryGetSubjectSprite(z,e,x,y,out _));
                c.IsVisible = true;
                e.Properties.Remove(SpreadExplorationResidents.RoleKey);
                Assert.False(spread.TryGetSubjectSprite(z,e,x,y,out _));
                Assert.False(spread.TryResolveForeground(z,x,y,e,out _));
            }
        }
    }
}
