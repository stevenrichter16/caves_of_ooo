using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class WaystationTests
    {
        const string Post="Overworld.19.13.0", Lane="Overworld.14.14.0", Camp="Overworld.2.15.0";

        [TestCase(Post,true)]
        [TestCase(Camp,false)]
        public void ResupplyAboveAnOpenRoad(string id,bool water)
        {
            using var scope=new DensityLootTestScope();
            var zone=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            Assert.NotNull(zone.UpperLayout,"No stopping place beside the lane");
            var goods=zone.GetReadOnlyEntities().Where(e=>zone.LevelOf(e)==WalkLevel.Upper).ToArray();
            var stock=goods.Single(e=>e.BlueprintName==(water ? "Waterskin" : "WovenBasket"));
            if(water) Assert.AreEqual(1,stock.GetPart<WaterskinPart>().Charges);
            else Assert.True(stock.GetPart<ContainerPart>().Contents.Any(e=>e.BlueprintName=="KnotflaxBandage"));
            Assert.True(goods.Any(e=>e.HasPart<ShadePart>()));
            TestContext.WriteLine(id+" feet "+string.Join(" ",zone.Cells.Cast<Cell>()
                .Where(c=>!c.IsFoundation && zone.UpperLayout.TryStair(c.X,c.Y,out _)).Select(c=>$"{c.X},{c.Y}"))+
                " assets "+string.Join(" ",goods.Select(e=>e.BlueprintName+" "+zone.GetEntityCell(e).X+","+zone.GetEntityCell(e).Y)));
        }

        static IEnumerable<Cell> Tops(Zone z) =>
            z.Cells.Cast<Cell>().Select(c=>z.GetCell(c.X,c.Y,WalkLevel.Upper)).Where(c=>c!=null);

        static Cell[] Feet(Zone z) => z.Cells.Cast<Cell>()
            .Where(c=>!c.IsFoundation && z.UpperLayout.TryStair(c.X,c.Y,out _)).ToArray();

        static Entity Cloth(Zone z) => z.GetReadOnlyEntities()
            .Single(e=>z.LevelOf(e)==WalkLevel.Upper && e.HasPart<ShadePart>());

        static Entity Stock(Zone z) => z.GetReadOnlyEntities()
            .Single(e=>z.LevelOf(e)==WalkLevel.Upper && e.BlueprintName==(z.IsWaterCourt ? "Waterskin" : "WovenBasket"));

        static void Routes(Zone z,BeatingCompositionPlan site,bool stocked)
        {
            var id=z.ZoneID;
            var low=SaltShelfTests.Reach(z,z.GetCell(40,12),true);
            foreach(var p in new[]{(0,site.WestY),(79,site.EastY),(site.NorthX,0),(site.SouthX,24),(site.FocalX,site.FocalY)})
                Assert.True(low.Contains(z.GetCell(p.Item1,p.Item2)),id);
            foreach(var cave in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(cave)),id);
            var all=SaltShelfTests.Reach(z,z.GetCell(40,12),false);
            var tops=Tops(z).ToArray();
            Assert.AreEqual(tops.Length,SaltShelfTests.Reach(z,tops.First(),true).Count,id);
            Assert.AreEqual(stocked ? 9 : 0,tops.Count(c=>ShadePart.CoversFromAbove(z,c)),id);
            foreach(var c in tops)
            {
                Assert.True(all.Contains(c),id);
                Assert.False(site.IsApproach(c.X,c.Y) || site.IsRoad(c.X,c.Y) || c.BlocksMovement(),id);
                var g=z.GetCell(c.X,c.Y);
                Assert.True(g.IsFoundation && g.BlocksMovement(),id);
                Assert.AreEqual("Sand",g.Objects.Single().BlueprintName,id);
                Assert.False(ShadePart.Covers(z,g),id);
            }
            foreach(var c in z.Cells.Cast<Cell>().Where(c=>site.IsRoad(c.X,c.Y) || site.IsApproach(c.X,c.Y)))
                if(c.IsFoundation || z.UpperLayout.TryStair(c.X,c.Y,out _)) Assert.Fail("Reserved road changed at "+id);
            var feet=Feet(z);
            Assert.AreEqual(2,feet.Length,id);
            foreach(var c in feet)
            {
                z.UpperLayout.TryStair(c.X,c.Y,out var top);
                Assert.True(low.Contains(c),id);
                Assert.True(low.Contains(z.GetCell(2*c.X-top.x,2*c.Y-top.y)),id);
                Assert.True(all.Contains(z.GetCell(2*top.x-c.X,2*top.y-c.Y,WalkLevel.Upper)),id);
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void PopulatedLanesKeepAllTheirExitsAfterResupplyAndDemolition(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int total=0,raised=0,water=0,shorter=0,caves=0,vertical=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!BeatingCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Beating,id)!=Formation.CaravanRoad) continue;
                var z=world.GetZone(id);
                ++total;
                // Compare population independently of entity IDs and test order.
                var occupants=z.GetReadOnlyEntities().Where(e=>e.BlueprintName!="Sand" && z.LevelOf(e)==WalkLevel.Ground)
                    .Select(e=>(entity:e,cell:z.GetEntityCell(e))).Where(p=>p.cell!=null)
                    .Select(p=>$"{p.cell.X},{p.cell.Y}={p.entity.BlueprintName}").OrderBy(v=>v,System.StringComparer.Ordinal);
                TestContext.WriteLine($"Lane {seed} {x},{y} raised={z.HasWaystation} "+string.Join(" ",occupants));
                if(!z.HasWaystation) { Assert.Null(z.UpperLayout,id);continue; }
                var site=BeatingCompositionPlan.Create(id,seed);
                ++raised;
                if(!site.RoadEastWest) ++vertical;
                if(z.IsWaterCourt) ++water;
                if(Tops(z).Count()==15) ++shorter;
                if(seed==65) TestContext.WriteLine("Place "+id+" water="+z.IsWaterCourt+" east="+site.RoadEastWest);
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                Routes(z,site,true);
                var stock=Stock(z);
                if(z.IsWaterCourt)
                {
                    Assert.AreEqual(1,stock.GetPart<WaterskinPart>().Charges);
                    Assert.True(z.GetReadOnlyEntities().Any(e=>e.HasPart<WellPart>() && z.LevelOf(e)==WalkLevel.Ground));
                }
                else Assert.AreEqual("KnotflaxBandage",stock.GetPart<ContainerPart>().Contents.Single().BlueprintName);
                Assert.True(z.RemoveEntity(stock));
                DestructionSystem.Destroy(Cloth(z),null,z,"test");
                Assert.AreSame(z,world.GetZone(id));
                Routes(z,site,false);
            }
            TestContext.WriteLine($"Caravan {seed} raised {raised}/{total} water {water} compact {shorter} vertical {vertical} caves {caves}");
            Assert.Positive(raised);
        }

        [TestCase(Post)][TestCase(Camp)]
        public void TrafficMayDelayButCannotCloseBothExits(string id)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            var feet=Feet(z);
            foreach(var foot in feet)
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var top);
                var sand=z.GetCell(top.x,top.y);
                int dx=top.x-foot.X,dy=top.y-foot.Y;
                foreach(var owner in sand.Objects.ToArray())
                {
                    Assert.False(z.MoveEntity(owner,foot.X,foot.Y));
                    Assert.False(z.RemoveEntity(owner));
                }
                var wall=scope.Factory.CreateEntity("SandstoneWall");
                Assert.False(z.AddEntity(wall,foot.X,foot.Y));
                Assert.False(z.AddEntity(wall,foot.X-dx,foot.Y-dy));
                Assert.False(z.AddEntity(wall,top.x,top.y,WalkLevel.Upper));
                var actor=scope.Factory.CreateEntity("Player");
                Assert.True(z.AddEntity(actor,foot.X,foot.Y));
                Assert.True(MovementSystem.TryMove(actor,z,dx,dy));
                var above=z.GetEntityCell(actor);
                Assert.AreEqual(WalkLevel.Upper,above.Level);
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,foot.X,foot.Y));
                Assert.False(MovementSystem.TryMove(actor,z,-dx,-dy));
                var reached=SaltShelfTests.Reach(z,above,false);
                Assert.True(reached.Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(actor,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(actor));
                Assert.True(z.RemoveEntity(actor));
            }
        }

        [TestCase(Post,false)]
        [TestCase(Post,true)]
        [TestCase(Camp,false)]
        [TestCase(Camp,true)]
        public void ContinueKeepsTheTravelersGoodsAndActualShelter(string id,bool tearDown)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            world.SetActiveZone(z);
            var sail=Cloth(z);
            var peg=z.GetEntityCell(sail);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,peg.X,peg.Y+1,WalkLevel.Upper));
            var under=z.GetEntityCell(player);
            FieldOfView.Compute(z,under.X,under.Y,9);
            bool Shown()=>LookQueryService.BuildSnapshot(player,z,under.X,under.Y).DetailLines.Any(l=>l.Contains("blocks dives"));
            Assert.True(Shown());
            peg.IsVisible=false;
            Assert.False(Shown());
            Assert.True(ShadePart.Covers(z,under));
            peg.IsVisible=true;
            if(tearDown)
            {
                DestructionSystem.Destroy(sail,player,z,"test");
                Assert.True(z.RemoveEntity(Stock(z)));
                Assert.False(Shown());
            }
            else DestructionSystem.Damage(sail,5,player,z);
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("court","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            var spot=back.GetEntityCell(state.Player);
            Assert.True(back.HasWaystation);
            Assert.AreEqual(id==Post,back.IsWaterCourt);
            Assert.False(back.HasPortico || back.HasGrainBank || back.HasDunePass || back.HasSaltShelf);
            Assert.AreEqual((under.X,under.Y,under.Level),(spot.X,spot.Y,spot.Level));
            Assert.AreEqual(!tearDown,ShadePart.CoversFromAbove(back,spot));
            if(!tearDown)
            {
                Assert.AreEqual(7,Cloth(back).GetPart<DestructiblePart>().HP);
                if(id==Post) Assert.AreEqual(1,Stock(back).GetPart<WaterskinPart>().Charges);
                else Assert.AreEqual("KnotflaxBandage",Stock(back).GetPart<ContainerPart>().Contents.Single().BlueprintName);
            }
            else Assert.False(Tops(back).Any(c=>c.Objects.Any(e=>e!=state.Player)));
            var foot=Feet(back).First();
            Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
            Assert.True(SaltShelfTests.Reach(back,spot,false).Contains(back.GetCell(40,12)));
            BeatingGlareSystem.ResetForTests();
            try
            {
                for(int i=0;i<BeatingGlareSystem.ExposureTurnsPerStack;i++)
                    BeatingGlareSystem.OnPlayerTurnEnd(state.Player,back,WorldClock.BandLengthTicks+50+i);
                Assert.AreEqual(tearDown,state.Player.HasEffect<ParchedEffect>());
            }
            finally { BeatingGlareSystem.ResetForTests(); }
        }

        [Test]
        public void TheSingleGiftCanBeDrunkUpstairsWithoutDrawingTheCistern()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Post);
            world.SetActiveZone(z);
            var skin=Stock(z);
            var actor=scope.Factory.CreateEntity("Player");
            var tile=z.GetEntityCell(skin);
            var well=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="Cistern").GetPart<WellPart>();
            int units=well.Stock;
            Assert.True(z.AddEntity(actor,tile.X,tile.Y,WalkLevel.Upper));
            Assert.True(z.RemoveEntity(skin));
            Assert.True(actor.GetPart<InventoryPart>().AddObject(skin));
            actor.ApplyEffect(new ParchedEffect());
            Assert.True(actor.HasEffect<ParchedEffect>());
            Assert.True(WaterVesselService.TryAct(actor,skin,z,"DrinkWaterskin"));
            Assert.False(actor.HasEffect<ParchedEffect>());
            Assert.AreEqual(0,skin.GetPart<WaterskinPart>().Charges);
            Assert.False(WaterVesselService.TryAct(actor,skin,z,"DrinkWaterskin"));
            Assert.AreEqual(units,well.Stock);
        }

        [TestCase(Lane)]
        [TestCase("Overworld.15.15.0")]
        [TestCase("Overworld.18.18.0")]
        [TestCase("Overworld.5.17.0")]
        [TestCase("Overworld.8.16.0")]
        [TestCase("Overworld.0.14.0")]
        [TestCase("Overworld.19.12.0")]
        public void CrowdedOrProtectedSitesStayClear(string id)
        {
            using var scope=new DensityLootTestScope();
            var zone=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            Assert.False(zone.HasWaystation);
            if(id!=Lane) return;
            var well=zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="Cistern");
            Assert.AreEqual("Cistern",zone.GetCell(61,6).Objects.Single(e=>e==well).BlueprintName);
            Assert.True(SaltShelfTests.Reach(zone,zone.GetCell(40,12),true).Contains(zone.GetCell(61,7)));
        }
    }
}
