using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class SpindleTests : FiftyWorldFixture
    {
        const string Town = MorrowfastSceneRuntime.ZoneID;
        const WalkLevel High = WalkLevel.Upper;

        static Entity Box(Zone z) => z.GetCell(15,9,High).Objects.Single(e=>e.BlueprintName=="Crate");

        static void Check(Zone z)
        {
            Assert.True(z.HasProducePorch);
            Assert.False(z.HasSkycup || z.HasGrainBank);
            var lane = z.GetCell(21,14);
            var low = Dry(z,lane,true);
            var all = Dry(z,lane,false);
            Assert.AreEqual(2,Feet(z).Length);
            foreach (var f in Feet(z)) Assert.Contains(f, low.ToList());
            Assert.AreEqual(2000,z.GetReadOnlyEntities().Count(e=>e.HasTag(MorrowfastSceneRuntime.TerrainTag)));
            Assert.True(low.Contains(z.GetCell(22,14)) && low.Contains(z.GetCell(0,14)));
            Assert.True(z.GetCell(22,14).Objects.Any(e=>e.HasPart<WestBankProduceOrderPart>()));
            Assert.AreEqual(WalkLevel.Ground,z.LevelOf(MorrowfastSceneRuntime.FindOwner(z,"west-bank-courier")));
            int count=0;
            foreach (var ground in z.Cells)
            {
                var top=z.GetCell(ground.X,ground.Y,High);
                if (top==null) continue;
                count++;
                Assert.True(ground.IsFoundation && ground.Y<13);
                var basis=ground.Objects.Single();
                Assert.AreEqual("TepuiStone",basis.BlueprintName);
                Assert.AreEqual($"morrowfast-terrain:{ground.X}:{ground.Y}",basis.ID);
                if (!top.BlocksMovement()) Assert.True(all.Contains(top),$"inaccessible {top.X},{top.Y}");
            }
            Assert.AreEqual(45,count);
            Assert.True(all.Contains(z.GetCell(15,10,High)));
        }

        [TestCase(1)][TestCase(2)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void PopulatedPorchKeepsTheLaneAndItsTwoExits(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var z=world.GetZone(Town);
            Check(z);
            Assert.AreSame(z,world.GetZone(Town));
            Assert.AreEqual(0,Box(z).GetPart<ContainerPart>().Contents.Count);
            var slot=z.GetEntityCell(Box(z));
            slot.Explored=slot.IsVisible=true;
            Assert.AreSame(Box(z),WorldInteractionSystem.ResolveTarget(slot));
            Assert.False(WorldInteractionSystem.IsPileCell(slot));
            Assert.AreEqual(3,WorldInteractionSystem.BuildTargetPickerActions(slot).Count);
            Assert.True(z.AddEntity(scope.Factory.CreateEntity("Dagger"),slot.X,slot.Y,High));
            Assert.True(WorldInteractionSystem.IsPileCell(slot));
            Assert.AreEqual(12,z.GetReadOnlyEntities().Count(e=>e.BlueprintName=="CampAwning" && z.LevelOf(e)==High));
            foreach (var f in Feet(z))
            {
                z.UpperLayout.TryStair(f.X,f.Y,out var t);
                int dx=t.x-f.X,dy=t.y-f.Y;
                Assert.False(z.AddEntity(scope.Factory.CreateEntity("StoneWall"),f.X,f.Y));
                Assert.False(z.AddEntity(scope.Factory.CreateEntity("StoneWall"),f.X-dx,f.Y-dy));
                Assert.False(z.AddEntity(scope.Factory.CreateEntity("StoneWall"),t.x,t.y,High));
                Assert.False(z.RemoveEntity(z.GetCell(t.x,t.y).Objects.Single()));
                var player=scope.Factory.CreateEntity("Player");
                Assert.True(z.AddEntity(player,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(player,z,dx,dy));
                Assert.AreEqual(High,z.LevelOf(player));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.True(Dry(z,z.GetEntityCell(player),false).Contains(z.GetCell(21,14)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(player,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(player));
                Assert.True(z.RemoveEntity(player));
            }
        }

        [Test]
        public void CoveredStockAndSeparateRoofAndFloorGapsSurviveContinue()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Town);
            world.SetActiveZone(z);
            Assert.True(z.HasProducePorch);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,15,10,High));
            var crop=scope.Factory.CreateEntity("Hearthbulb");
            Assert.True(player.GetPart<InventoryPart>().AddObject(crop));
            var slot=z.GetEntityCell(Box(z));
            slot.Explored=slot.IsVisible=true;
            Assert.True(InventorySystem.ExecuteCommand(new PutInContainerCommand(Box(z),crop),player,z).Success);
            var gap=z.GetCell(13,9,High);
            var bare=z.GetCell(14,9,High);
            DestructionSystem.Destroy(gap.Objects.Single(e=>e.BlueprintName=="CampAwning"),null,z,"test");
            DestructionSystem.Destroy(bare.Objects.Single(e=>e.BlueprintName=="Floor"),null,z,"test");
            using var stream=new MemoryStream();
            GameSessionState.Capture("produce","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var town=state.ZoneManager.GetZone(Town);
            Assert.AreEqual(High,town.LevelOf(state.Player));
            Assert.True(town.HasProducePorch);
            Assert.False(ShadePart.CoversFromAbove(town,town.GetCell(13,9,High)));
            Assert.True(ShadePart.CoversFromAbove(town,town.GetCell(14,9,High)));
            Assert.True(town.GetCell(13,9,High).Objects.Any(e=>e.BlueprintName=="Floor"));
            Assert.False(town.GetCell(14,9,High).Objects.Any(e=>e.BlueprintName=="Floor"));
            var stored=Box(town).GetPart<ContainerPart>().Contents.Single();
            Assert.AreEqual("Hearthbulb",stored.BlueprintName);
            var at=town.GetEntityCell(Box(town));
            at.Explored=at.IsVisible=true;
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(Box(town),stored),state.Player,town).Success);
            for(int n=0;n<3;n++) Assert.True(MovementSystem.TryMove(state.Player,town,0,1));
            Assert.AreSame(town.GetCell(15,13),town.GetEntityCell(state.Player));
            Assert.True(town.RemoveEntity(state.Player));
            Check(town);
        }
    }
}
