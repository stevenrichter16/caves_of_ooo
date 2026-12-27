using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class ExternalCargoBuildTests : FiftyWorldFixture
    {
        EntityFactory oldForge;
        Entity bench;
        OverworldZoneManager map;

        [SetUp]
        public void PrepareSite()
        {
            oldForge = ForgePart.Factory;
            ForgePart.Factory = Factory;
            MaterialProcessRegistry.ResetForTests();
            map = OverworldZoneManager.CreateDetached(Factory, 64, true);
            var id = Enumerable.Range(0, WorldMap.Width * WorldMap.Height)
                .Select(i => WorldMap.ToZoneID(i % WorldMap.Width, i / WorldMap.Width, 0))
                .First(z => HeldPlaceZones.Classify(map, z) == HeldPlaceZoneClass.WildSurface);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone(id);
            map.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            for (int x = 7; x <= 13; x++)
            for (int y = 7; y <= 13; y++)
            {
                Place("Grass", x, y);
                Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = true;
            }
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            bench = Carry("CampBench");
            Assert.True(Act(bench, Choice(bench, "SetDown|", a => a.ActsOnCell(11, 10))));
        }

        [TearDown] public void RestoreForge()
        {
            ForgePart.Factory = oldForge;
            MaterialProcessRegistry.ResetForTests();
        }

        Entity Materials(int wood, int cord)
        {
            var boards = Carry("SalvagedTimber");
            boards.GetPart<StackerPart>().StackCount = wood;
            Carry("KnotflaxCord").GetPart<StackerPart>().StackCount = cord;
            return boards;
        }

        InventoryAction Build()
        {
            var menu = CellMenu(11, 10);
            var row = menu.SingleOrDefault(a => a.Command?.StartsWith("BuildFreightBox|" + bench.ID + "|10|9|") == true);
            Assert.NotNull(row, string.Join(",", menu.Select(a => a.Display)));
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            return row;
        }

        [TestCase("after")] [TestCase("stock")] [TestCase("obstacle")] [TestCase("bench")]
        public void AStaleOrVetoedBuildCannotSpendStockOrLeaveABox(string change)
        {
            var boards = Materials(8, 4);
            var row = Build();
            if (change == "after") FailAfter();
            if (change == "stock") boards.GetPart<StackerPart>().StackCount--;
            if (change == "obstacle") Place("StoneWall", 10, 9);
            if (change == "bench") bench.GetPart<InstallablePart>().State = InstallablePart.Loose;
            Assert.False(ChooseRow(row, 11, 10));
            Assert.AreEqual(0, Count("FreightBox"));
            Assert.AreEqual(change == "stock" ? 7 : 8, Count("SalvagedTimber"));
            Assert.AreEqual(4, Count("KnotflaxCord"));
        }

        [Test]
        public void ASecondFrameOrGuardShowsTheActualBenefitBeforeSpending()
        {
            Materials(8, 4);
            Assert.True(ChooseRow(Build(), 11, 10));
            var box = Zone.GetCell(10, 9).Objects.Single(x => x.BlueprintName == "FreightBox");
            var sled = Carry("CargoSled");
            Materials(6, 2);
            Assert.True(Act(sled, Choice(sled, "ImproveCargo|Guard|1|")));
            Assert.True(Act(sled, Choice(sled, "ImproveCargo|Frame|1|")));
            Assert.True(Act(sled, Choice(sled, "FitCargoSled|" + box.ID + "|")));
            string Quote(string upgrade)
            {
                var options = WorldInteractionSystem.GatherCellActions(box, Zone.GetEntityCell(box), Actor);
                var row = options.SingleOrDefault(a => a.Command?.StartsWith("ImproveCargo|" + upgrade + "|1|" + box.ID + "|") == true);
                Assert.NotNull(row, upgrade + " among " + string.Join(", ", options.Select(a => a.Display)));
                return row.Hint;
            }
            Assert.That(Quote("Frame"), Does.Contain("No gain").And.Contain("28 lb"));
            Assert.That(Quote("Guard"), Does.Contain("No gain"));
            Assert.AreEqual(3, Count("SalvagedTimber"));
            Assert.AreEqual(1, Count("KnotflaxCord"));
            Assert.AreEqual(0, box.GetPart<CargoFittingsPart>().Revision);
            Assert.True(Act(sled, Choice(sled, "TakeCargoSled|")));
            Assert.That(Quote("Frame"), Does.Contain("16 to 28 lb"));
            Assert.That(Quote("Guard"), Does.Contain("Reduces blunt blows by 1"));
        }

        [Test]
        public void MakeBothHostsFromMaterialsThenFitLoadAndRecoverTheSameSled()
        {
            Materials(8, 4);
            Assert.True(ChooseRow(Build(), 11, 10));
            var box = Zone.GetCell(10, 9).Objects.Single(x => x.BlueprintName == "FreightBox");
            Assert.AreEqual(12, HandlingService.GetWeight(box));
            Assert.AreEqual(16, CargoCapacityRules.Limit(box));
            Assert.AreEqual(0, Count("SalvagedTimber"));
            Assert.AreEqual(0, Count("KnotflaxCord"));

            Materials(2, 2);
            var spike = Carry("IronSpikeComponent");
            Assert.True(Act(spike, Choice(spike, "MaterialProcess|make_cargo_sled|")));
            var sled = Pack.Objects.Single(x => x.BlueprintName == "CargoSled");
            Assert.AreEqual(6, HandlingService.GetWeight(sled));
            Materials(4, 2);
            Carry("ChoirIron");
            var frame = Choice(sled, "ImproveCargo|Frame|1|");
            Assert.That(Actions(sled).Single(a => a.Command == frame).Hint, Does.Contain("freight box").And.Contain("camp bench").And.Contain("12 lb"));
            Assert.True(Act(sled, frame));
            var second = Choice(sled, "ImproveCargo|Frame|2|");
            Assert.That(Actions(sled).Single(a => a.Command == second).Hint, Does.Contain("nothing beyond frame I"));
            Assert.True(Act(sled, second));
            Assert.True(Act(box, Choice(box, "ImproveCargo|Guard|1|")));
            Assert.True(Act(box, Choice(box, "ImproveCargo|Guard|2|")));
            Assert.AreEqual(0, Count("SalvagedTimber") + Count("KnotflaxCord") + Count("ChoirIron"));
            Assert.True(Act(sled, Choice(sled, "FitCargoSled|" + box.ID + "|")));
            Assert.AreEqual(28, CargoCapacityRules.Limit(box));
            var boards = Carry("SalvagedTimber");
            boards.GetPart<StackerPart>().StackCount = 17;
            Assert.True(InventorySystem.PutInContainer(Actor, box, boards));
            Assert.False(Actions(sled).Any(a => a.Command.StartsWith("TakeCargoSled|")));
            Assert.True(Act(box, Choice(box, "TakePublicCargoUnit|")));
            Assert.True(Act(sled, Choice(sled, "TakeCargoSled|")));
            Assert.AreSame(sled, Pack.Objects.Single(e => e.BlueprintName == "CargoSled"));
            Assert.AreEqual(10, HandlingService.GetWeight(sled));
            Assert.AreEqual(2, box.GetPart<CargoFittingsPart>().Guard);
            Assert.AreEqual(16, CargoCapacityRules.Limit(box));
            Assert.AreEqual(16, BarterDeal.Units(box.GetPart<ContainerPart>().Contents.Single()));
        }
    }
}
