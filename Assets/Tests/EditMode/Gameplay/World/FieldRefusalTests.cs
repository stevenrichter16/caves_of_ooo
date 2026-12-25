using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S21: at a bed, the vessel or seed in the pack says why it is no use there.</summary>
    public sealed class FieldRefusalTests : FiftyWorldFixture
    {
        [SetUp] public void See()
        { for (int x = 8; x < 15; x++) for (int y = 8; y < 13; y++) { var cell = Zone.GetCell(x, y); cell.IsVisible = cell.Explored = true; } }
        InventoryAction[] Refusals(string code) => CellMenu(11, 10).Where(row => row.IsDisabled && row.DisabledCode == code).ToArray();

        [Test] public void AnEmptySkinSaysItIsEmptyAtADryCrop()
        {
            Crop(1, 0); Skin(0);
            StringAssert.Contains("empty", Refusals("no-water").Single().DisabledReason);
        }
        [Test] public void AFlaskOfOilSaysWhatItHolds()
        {
            Crop(1, 0); Flask(3, "oil");
            StringAssert.Contains("oil", Refusals("no-water").Single().DisabledReason);
        }
        [Test] public void SeveralUselessVesselsStillMakeOneRow()
        {
            Crop(1, 0); Skin(0); Flask(3, "oil"); Flask(0);
            Assert.AreEqual(1, Refusals("no-water").Length);
        }
        [Test] public void NothingIsSaidWithoutAVesselOrWhenAnotherOneWorks()
        {
            Crop(1, 0); Assert.IsEmpty(Refusals("no-water"));
            Skin(0); Flask(3); Assert.IsEmpty(Refusals("no-water"));
            Assert.True(CellMenu(11, 10).Any(row => !row.IsDisabled && row.Name == "WaterCrop"));
        }
        [TestCase(2, 0), TestCase(1, 40)] public void ACropThatNeedsNoWaterRefusesNothing(int stage, int moisture)
        { Crop(stage, moisture); Skin(0); Assert.IsEmpty(Refusals("no-water")); }

        [Test] public void AFloodedBedTellsTheSeedCarrierOnce()
        {
            Bed(); Pool(); Seed(); Carry("EmberwheatSeed");
            StringAssert.Contains("flooded", Refusals("bed-flooded").Single().DisabledReason);
        }
        [Test] public void ADryBedOrAnEmptyPackHearsNothingOfFloods()
        {
            Bed(); Pool(); Assert.IsEmpty(Refusals("bed-flooded"));
            Zone.RemoveEntity(Zone.GetCell(11, 10).Objects.Single(e => e.HasPart<LiquidPoolPart>()));
            Seed(); Assert.IsEmpty(Refusals("bed-flooded"));
            Assert.True(CellMenu(11, 10).Any(row => !row.IsDisabled && row.Name == "PlantAdjacent"));
        }
        [Test] public void AnOrdinaryPondIsNotABed()
        { Place("Grass"); Pool(); Seed(); Assert.IsEmpty(Refusals("bed-flooded")); }
    }
}
