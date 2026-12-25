using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S16: an attempt that nearly works says what stopped it.</summary>
    public sealed class LightingRefusalTests : FiftyWorldFixture
    {
        const string Code = "wont-light";
        InventoryAction Refusal(int x = 11) => CellMenu(x, 10).SingleOrDefault(a => a.DisabledCode == Code);
        bool Offered(Entity target) => CellMenu(11, 10).Any(a => !a.IsDisabled && a.Group == ToolGroups.Ignite);

        [SetUp] public void Light()
        { for (int x = 8; x < 15; x++) for (int y = 8; y < 13; y++) { var cell = Zone.GetCell(x, y); cell.IsVisible = cell.Explored = true; } }

        [Test] public void SomethingDryIsOfferedAndSomethingWetSaysWhy()
        {
            var barrel = Place("WoodenBarrel"); Carry("FireMoss");
            Assert.True(Offered(barrel), string.Join(" | ", CellMenu(11, 10).Select(a => a.Display + "/" + a.Group))); Assert.IsNull(Refusal());
            barrel.ApplyEffect(new WetEffect(1f));
            Assert.False(Offered(barrel));
            var row = Refusal(); Assert.NotNull(row);
            StringAssert.Contains(barrel.GetDisplayName(), row.Display); StringAssert.Contains("too wet", row.DisabledReason);
            Assert.True(barrel.GetEffect<WetEffect>().Moisture == 1f && Pack.Objects.Any(i => i.BlueprintName == "FireMoss"), "looking changes nothing");
        }
        [Test] public void SomethingChilledSaysItIsTheCold()
        {
            var barrel = Place("WoodenBarrel"); Carry("FireMoss");
            barrel.GetPart<ThermalPart>().Temperature = -400f;
            StringAssert.Contains("too cold", Refusal()?.DisabledReason);
        }
        [Test] public void SomethingThatNeedsMoreHeatSaysSo()
        {
            var barrel = Place("WoodenBarrel"); Carry("FireMoss");
            barrel.GetPart<ThermalPart>().HeatCapacity = 50f;
            StringAssert.Contains("more heat", Refusal()?.DisabledReason);
        }
        [Test] public void SomethingBurnedOutSaysNothingIsLeft()
        {
            var barrel = Place("WoodenBarrel"); Carry("FireMoss");
            var fuel = barrel.GetPart<FuelPart>() ?? new FuelPart(); if (fuel.ParentEntity == null) barrel.AddPart(fuel);
            fuel.FuelMass = 0f;
            StringAssert.Contains("nothing left", Refusal()?.DisabledReason);
        }
        [Test] public void NothingIsSaidWithoutAFlameOrAboutWhatNeverBurns()
        {
            var barrel = Place("WoodenBarrel"); barrel.ApplyEffect(new WetEffect(1f));
            Assert.IsNull(Refusal(), "no flame carried");
            Carry("FireMoss"); Assert.NotNull(Refusal());
            Zone.RemoveEntity(barrel);
            Place("StoneWall"); Assert.IsNull(Refusal(), "stone is not a failed fire");
        }
        [Test] public void ACreatureOrSomethingAlreadyAlightIsNotAFailedFire()
        {
            Carry("FireMoss"); var beast = Place("MarlbackScrabbler"); beast.ApplyEffect(new WetEffect(1f));
            Assert.IsNull(Refusal());
            Zone.RemoveEntity(beast);
            var barrel = Place("WoodenBarrel"); Assert.True(barrel.ApplyEffect(new BurningEffect(1)));
            Assert.IsNull(Refusal());
        }
        [Test] public void AnUnseenThingSaysNothing()
        {
            var barrel = Place("WoodenBarrel"); barrel.ApplyEffect(new WetEffect(1f)); Carry("FireMoss"); Assert.NotNull(Refusal());
            Zone.GetCell(11, 10).IsVisible = false; Assert.IsNull(Refusal());
        }
        [Test] public void OutOfReachSaysNothing()
        {
            var barrel = Place("WoodenBarrel", 13, 10); barrel.ApplyEffect(new WetEffect(1f)); Carry("FireMoss");
            Assert.IsNull(Refusal(13));
        }
    }
}
