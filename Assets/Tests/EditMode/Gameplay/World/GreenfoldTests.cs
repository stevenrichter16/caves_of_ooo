using CavesOfOoo.Core;
using NUnit.Framework;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using System.Linq;
using System.Collections.Generic;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public sealed class GreenfoldTests
    {
        [TestCase(0,62,7,"HollowchimeCrop")]
        [TestCase(2,72,2,"GreybladderCrop")]
        public void KeepBothRealBedsAndClimbEitherWay(int wx,int x,int y,string kind)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(WorldMap.ToZoneID(wx,9));
            var p=OverwritCompositionPlan.Create(z.ZoneID,65);
            var plants=z.GetReadOnlyEntities().Where(e=>e.HasPart<CropPart>()).ToArray();
            Assert.AreEqual(2,plants.Length);
            var ripe=plants.Single(e=>e.GetPart<CropPart>().GrowthStage==2);
            var at=z.GetEntityCell(ripe);
            if(z.UpperLayout!=null)
                TestContext.WriteLine("Steps "+z.ZoneID+" "+string.Join(" ",Feet(z).Select(f=>$"{f.X},{f.Y}")));
            Assert.AreEqual(kind,ripe.BlueprintName);
            Assert.AreEqual((x,y),(at.X,at.Y));
            Assert.AreEqual(WalkLevel.Upper,at.Level);
            Check(z,p);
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
        }

        [Test]
        public void GreenRimsKeepWildStocksAndAlwaysGiveEachBankTwoUsableBeds()
        {
            using var scope=new DensityLootTestScope();
            int visits=0,eligible=0,banks=0,caves=0;
            foreach(int seed in new[]{1,17,64,65,777,1729,729490642})
            {
                scope.Seed(seed);
                var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
                foreach(int x in new[]{0,1,2})
                {
                    string id=WorldMap.ToZoneID(x,9);
                    var z=world.GetZone(id);
                    var plants=z.GetReadOnlyEntities().Where(e=>e.HasPart<CropPart>()).ToArray();
                    visits++;
                    if(plants.Length==2)eligible++;
                    if(!z.HasGreenfold)
                    {
                        Assert.Null(z.UpperLayout);
                        foreach(var plant in plants)Assert.AreEqual(WalkLevel.Ground,z.LevelOf(plant));
                        continue;
                    }
                    banks++;
                    var soils=z.GetReadOnlyEntities().Where(e=>e.HasPart<CultivatedSoilPart>()).ToArray();
                    Assert.AreEqual(2,soils.Length);
                    Assert.True(soils.All(e=>z.LevelOf(e)==WalkLevel.Upper && CultivatedSoilPart.IsCultivated(z,z.GetEntityCell(e))));
                    bool assigned=BiomeCropPlan.ForZone(world,id)!=null;
                    Assert.AreEqual(assigned?2:0,plants.Length);
                    if(assigned)Assert.True(plants.Any(e=>e.GetPart<CropPart>().GrowthStage==2));
                    Assert.AreEqual(assigned?1:0,z.GetReadOnlyEntities().Count(e=>e.HasPart<BiomeCropPatchPart>()));
                    Check(z,OverwritCompositionPlan.Create(id,seed));
                    caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                    Assert.AreSame(z,world.GetZone(id));
                    var crop=plants.FirstOrDefault()?.BlueprintName??"open";
                    TestContext.WriteLine($"Bank {seed} {x},9 {crop} {z.Cells.Cast<Cell>().Count(c=>c.IsFoundation)} cells");
                    if(seed==65)
                    {
                        TestContext.WriteLine("Steps "+id+" "+string.Join(" ",Feet(z).Select(f=>$"{f.X},{f.Y}")));
                        TestContext.WriteLine("Soil "+id+" "+string.Join(" ",soils.Select(e=>z.GetEntityPosition(e))));
                    }
                }
                if(seed==65)
                foreach(var address in new[]{(1,10),(4,12),(1,13),(3,10)})
                {
                    var z=world.GetZone(WorldMap.ToZoneID(address.Item1,address.Item2));
                    Assert.False(z.HasGreenfold);
                    if (address == (1,13)) Assert.True(z.HasSuncut);
                    else if(address==(1,10))Assert.Null(z.UpperLayout);
                    else Assert.True(z.HasWayside);
                }
            }
            TestContext.WriteLine($"Greenfold {visits} visits, {eligible} pairs, {banks} banks, {caves} descents");
            Assert.AreEqual(visits,banks,"Every one of the sampled Green Rims should fit a useful bank.");
            Assert.Greater(banks,eligible);
        }

        [TestCase(1,9)]
        [TestCase(0,13)]
        [TestCase(2,14)]
        [TestCase(3,10)]
        [TestCase(4,11)]
        [TestCase(3,13)]
        public void APlantableShoulderOffersNoFreeStockAndRefusesCorruptFoundations(int wx,int wy)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            string id=WorldMap.ToZoneID(wx,wy);
            var z=world.GetZone(id);
            Assert.True(wy==9 ? z.HasGreenfold : wx>=3 ? z.HasWayside : z.HasSuncut);
            Assert.False(z.GetReadOnlyEntities().Any(e=>e.HasPart<CropPart>() || e.HasPart<BiomeCropPatchPart>()));
            world.SetActiveZone(z);
            var actor=scope.Factory.CreateEntity("Player");
            var bed=z.GetEntityCell(z.GetReadOnlyEntities().First(e=>e.HasPart<CultivatedSoilPart>()));
            Assert.True(z.AddEntity(actor,bed.X,bed.Y,WalkLevel.Upper));
            var seed=scope.Factory.CreateEntity("HollowchimeSeed");
            Assert.True(actor.GetPart<InventoryPart>().AddObject(seed));
            var old=SeedPart.Factory;
            var active=SettlementRuntime.ActiveZone;
            try
            {
                SeedPart.Factory=scope.Factory;
                SettlementRuntime.ActiveZone=z;
                Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(seed,"PlantSeed"),actor,z).Success);
                Assert.True(bed.Objects.Any(e=>e.BlueprintName=="HollowchimeCrop"));
                var support=z.Cells.Cast<Cell>().First(c=>c.IsFoundation&&c.Objects.Count==1).Objects[0];
                support.SetTag("Solid");
                using var stream=new System.IO.MemoryStream();
                GameSessionState.Capture("greenfold","test",world,null,actor).Save(new SaveWriter(stream));
                stream.Position=0;
                var failure=Assert.Throws<System.IO.InvalidDataException>(()=>GameSessionState.Load(new SaveReader(stream,scope.Factory)));
                StringAssert.Contains("foundation",failure.Message);
            }
            finally
            {
                SeedPart.Factory=old;
                SettlementRuntime.ActiveZone=active;
            }
        }

        [TestCase(0,9,false)]
        [TestCase(2,9,true)]
        [TestCase(1,13,false)]
        [TestCase(1,13,true)]
        [TestCase(4,12,true)]
        [TestCase(4,12,false)]
        public void HarvestPlantWaterAndContinueAboveTheFoundation(int wx,int wy,bool gather)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            string id=WorldMap.ToZoneID(wx,wy);
            var z=world.GetZone(id);
            var plant=z.GetReadOnlyEntities().Single(e=>e.GetPart<CropPart>()?.GrowthStage==2);
            var bed=z.GetEntityCell(plant);
            var below=z.GetCell(bed.X,bed.Y);
            Assert.True(below.IsFoundation);
            Assert.False(CultivatedSoilPart.IsCultivated(z,below));
            var def=BiomeCropCatalog.ByBlueprint(plant.BlueprintName);
            var actor=scope.Factory.CreateEntity("Player");
            var pack=actor.GetPart<InventoryPart>();
            var oldCrop=CropSystem.Factory;
            var oldSeed=SeedPart.Factory;
            var oldActive=SettlementRuntime.ActiveZone;
            try
            {
                CropSystem.Factory=SeedPart.Factory=scope.Factory;
                world.SetActiveZone(z);
                SettlementRuntime.ActiveZone=z;
                bed.Explored=bed.IsVisible=true;
                var foot=Steps.Select(d=>z.GetCell(bed.X+d.dx,bed.Y+d.dy)).First(c=>!c.IsFoundation&&!c.BlocksMovement());
                Assert.True(z.AddEntity(actor,foot.X,foot.Y));
                bool Do(Entity target,string command)=>InventorySystem.ExecuteCommand(
                    new PerformInventoryActionCommand(target,command),actor,z).Success;
                Assert.False(Do(plant,"HarvestCultivatedCrop"),"A nearby actor below cannot take the crop.");
                Assert.AreSame(bed,z.GetEntityCell(plant));
                Assert.True(z.RemoveEntity(actor));
                Assert.True(z.AddEntity(actor,bed.X,bed.Y,WalkLevel.Upper));
                Assert.True(Do(plant,gather?"GatherCrop":"HarvestCultivatedCrop"),"harvest");
                Assert.IsNull(z.GetEntityCell(plant));
                Assert.False(Do(plant,"HarvestCultivatedCrop"));
                Assert.False(below.Objects.Any(e=>e.HasTag("Item") || e.HasPart<CropPart>()));
                var goods=bed.Objects.Concat(pack.Objects).ToArray();
                Assert.True(goods.Any(e=>e.BlueprintName==def.YieldBlueprint),"yield");
                var seed=goods.First(e=>e.BlueprintName==def.SeedBlueprint);
                if(!gather)
                {
                    Assert.AreSame(bed,z.GetEntityCell(seed));
                    Assert.True(z.RemoveEntity(seed));
                    Assert.True(pack.AddObject(seed));
                }
                else Assert.True(pack.Objects.Contains(seed));
                Assert.True(Do(seed,"PlantSeed"),"replant");
                var young=bed.Objects.Single(e=>e.HasPart<CropPart>());
                Assert.AreEqual(plant.BlueprintName,young.BlueprintName);
                Assert.AreNotEqual(plant.ID,young.ID);
                var skin=scope.Factory.CreateEntity("Waterskin");
                skin.GetPart<WaterskinPart>().Charges=2;
                Assert.True(pack.AddObject(skin));
                Assert.True(Do(young,"WaterCrop|"+System.Uri.EscapeDataString(skin.ID)),"water");
                Assert.AreEqual(1,skin.GetPart<WaterskinPart>().Charges);
                var moisture=young.GetPart<CropPart>().MoistureTicks;
                Assert.Positive(moisture);
                using var stream=new System.IO.MemoryStream();
                GameSessionState.Capture("greenfold","test",world,null,actor).Save(new SaveWriter(stream));
                stream.Position=0;
                var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
                var loaded=state.ZoneManager.GetZone(id);
                Assert.True(wy==9 ? loaded.HasGreenfold : wx>=3 ? loaded.HasWayside : loaded.HasSuncut);
                var restored=loaded.GetEntityCell(state.Player);
                Assert.AreEqual(WalkLevel.Upper,restored.Level);
                Assert.True(CultivatedSoilPart.IsCultivated(loaded,restored));
                Assert.AreEqual(moisture,restored.Objects.Single(e=>e.ID==young.ID).GetPart<CropPart>().MoistureTicks);
                Assert.False(loaded.GetReadOnlyEntities().Any(e=>e.ID==plant.ID));
                Assert.True(loaded.RemoveEntity(state.Player));
                Check(loaded,OverwritCompositionPlan.Create(id,65));
                foreach(var f in Feet(loaded))
                {
                    loaded.UpperLayout.TryStair(f.X,f.Y,out var t);
                    Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
                    Assert.False(loaded.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),t.x,t.y,WalkLevel.Upper));
                    Assert.False(loaded.RemoveEntity(loaded.GetCell(t.x,t.y).Objects[0]));
                }
            }
            finally
            {
                CropSystem.Factory=oldCrop;
                SeedPart.Factory=oldSeed;
                SettlementRuntime.ActiveZone=oldActive;
            }
        }

        static void Check(Zone z,OverwritCompositionPlan p)
        {
            var low=Dry(z,z.GetCell(40,12),true);
            var all=Dry(z,z.GetCell(40,12),false);
            foreach(var v in new[]{(0,p.WestY),(79,p.EastY),(p.NorthX,0),(p.SouthX,24)})
                Assert.True(low.Contains(z.GetCell(v.Item1,v.Item2)),z.ZoneID);
            foreach(var e in z.GetReadOnlyEntities())
            {
                var c=z.GetEntityCell(e);
                if(e.HasPart<StairsDownPart>())Assert.True(low.Contains(c));
                if(!e.HasPart<CropPart>())continue;
                Assert.AreEqual(WalkLevel.Upper,c.Level);
                Assert.True(CultivatedSoilPart.IsCultivated(z,c));
                Assert.True(Steps.Any(d=>all.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level))));
            }
            Assert.AreEqual(2,Feet(z).Length);
            foreach(var f in Feet(z))
            {
                Assert.True(low.Contains(f));
                z.UpperLayout.TryStair(f.X,f.Y,out var t);
                Assert.True(all.Contains(z.GetCell(t.x*2-f.X,t.y*2-f.Y,WalkLevel.Upper)));
            }
            foreach(var c in z.Cells.Cast<Cell>().Where(c=>c.IsFoundation))
            {
                Assert.True(p.IsRim(c.X,c.Y));
                Assert.True(all.Contains(z.GetCell(c.X,c.Y,WalkLevel.Upper)));
            }
        }
    }
}
