using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public sealed class FiftyWorldEnvironmentTests : FiftyWorldFixture
    {
        Entity BurningProp(int x = 11, int y = 10)
        {
            var prop = Place("PhysicalObject", x, y); prop.AddPart(new ThermalPart { Temperature = 450, FlameTemperature = 300 });
            prop.AddPart(new FuelPart { FuelMass = 20, MaxFuel = 20 }); prop.AddPart(new MaterialPart { MaterialTagsRaw = "Wood,Flammable" }); Assert.True(prop.ApplyEffect(new BurningEffect(1)), "The fixture must actually be burning."); return prop;
        }
        Entity WetGear()
        { var gear = Factory.CreateEntity("PhysicalObject"); gear.GetPart<PhysicsPart>().Takeable = true; Assert.True(Pack.AddObject(gear)); gear.ApplyEffect(new WetEffect(0.5f)); return gear; }
        Entity ColdCoals()
        { var coals = Place("SpreadCookingCoals"); coals.GetPart<FuelPart>().FuelMass = 0; coals.GetPart<ThermalPart>().Temperature = 25; return coals; }
        Entity HeldTorch(bool equip = true)
        { var torch = Carry("Torch"); if (equip) { Assert.True(InventorySystem.Equip(Actor, torch)); Assert.NotNull(Pack.FindEquippedBodyPart(torch)); } return torch; }

        [Test] public void OneWaterUnitDousesOnlyTheSelectedActualBurningProp()
        {
            var prop = BurningProp(); var other = BurningProp(10, 11); var water = Skin(3);
            Assert.True(Act(water, Choice(water, "DouseWorld|", a => a.Command == "DouseWorld|" + Id(prop))));
            Assert.AreEqual(2, Units(water)); Assert.False(prop.HasEffect<BurningEffect>()); Assert.Less(prop.GetPart<ThermalPart>().Temperature, 300);
            Assert.True(other.HasEffect<BurningEffect>()); Assert.AreEqual(20, prop.GetPart<FuelPart>().FuelMass);
            Assert.False(Act(water, "DouseWorld|" + Id(prop))); Assert.AreEqual(2, Units(water));
        }
        [TestCase("acid")] [TestCase("remote")] [TestCase("creature")]
        public void DousingRefusesNonwaterRemoteAndCreatureTargets(string refusal)
        {
            var prop = BurningProp(); var water = Flask(3, refusal == "acid" ? "acid" : "water");
            if (refusal == "remote") Zone.MoveEntity(prop, 20, 10); if (refusal == "creature") prop.SetTag("Creature");
            Assert.False(Act(water, "DouseWorld|" + Id(prop))); Assert.AreEqual(3, Units(water)); Assert.True(prop.HasEffect<BurningEffect>());
        }
        [Test] public void FailedDousingRestoresTheOriginalFlameAndWater()
        {
            var prop = BurningProp(); var burn = prop.GetEffect<BurningEffect>(); float heat = prop.GetPart<ThermalPart>().Temperature; var water = Skin(3); FailAfter();
            Assert.False(Act(water, "DouseWorld|" + Id(prop))); Assert.AreEqual(3, Units(water)); Assert.AreSame(burn, prop.GetEffect<BurningEffect>()); Assert.AreEqual(heat, prop.GetPart<ThermalPart>().Temperature);
        }

        Entity VisibleHeat(string kind = "SpreadCookingCoals", int x = 11, int y = 10)
        {
            var hearth = Place(kind == "oven" ? "PhysicalObject" : kind, x, y);
            if (kind == "oven") hearth.AddPart(new CampfirePart());
            hearth.GetPart<PhysicsPart>().Takeable = false;
            if (hearth.GetPart<FuelPart>() is FuelPart fuel) fuel.FuelMass = 9;
            if (hearth.GetPart<ThermalPart>() is ThermalPart heat) heat.Temperature = 450;
            var cell = Zone.GetCell(x, y);
            cell.IsVisible = cell.Explored = true;
            return hearth;
        }

        InventoryAction[] DryFromItem(Entity gear) =>
            Actions(gear).Where(a => a.Display.StartsWith("dry by ")).ToArray();

        [TestCase("SpreadCookingCoals")]
        [TestCase("Campfire")]
        [TestCase("FieldCampfire")]
        [TestCase("CampHearth")]
        [TestCase("oven")]
        public void PackDryHeatMatchesTheHearthAndDoesNotSpendExtraFuel(string kind)
        {
            var fire = VisibleHeat(kind);
            var gear = WetGear();
            var other = WetGear();
            var row = DryFromItem(gear).Single();
            Assert.That(row.Display, Does.Contain("east").And.Contain("50% to 25%"));
            Assert.That(Actions(fire).Single(a => a.Command == "DryGear|" + Id(gear)).Display, Does.Contain("50% to 25%"));
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(Act(gear, row.Command));
            Assert.AreEqual(.25f, gear.GetEffect<WetEffect>().Moisture);
            Assert.AreEqual(.50f, other.GetEffect<WetEffect>().Moisture);
            Assert.True(Pack.Contains(gear));
            Assert.False(Act(gear, row.Command), "Spent quote");
            Assert.True(Act(gear, DryFromItem(gear).Single().Command));
            Assert.False(gear.HasEffect<WetEffect>());
            Assert.IsEmpty(DryFromItem(gear));
            if (kind != "oven") Assert.AreEqual(9f, fire.GetPart<FuelPart>().FuelMass);
        }

        [TestCase("cold")] [TestCase("spent")] [TestCase("hidden")] [TestCase("unseen")]
        [TestCase("distant")] [TestCase("takeable")] [TestCase("frozen")] [TestCase("scenery")]
        public void PackDryHeatRequiresUsableGearAndAVisibleHotHearth(string why)
        {
            var gear = WetGear();
            var fire = why == "scenery" ? BurningProp() : VisibleHeat();
            var cell = Zone.GetEntityCell(fire);
            if (why == "scenery") cell.IsVisible = cell.Explored = true;
            if (why == "cold") fire.GetPart<ThermalPart>().Temperature = 25;
            if (why == "spent") fire.GetPart<FuelPart>().FuelMass = 0;
            if (why == "hidden") fire.GetPart<RenderPart>().Visible = false;
            if (why == "unseen") cell.IsVisible = false;
            if (why == "distant") Zone.MoveEntity(fire, 12, 10);
            if (why == "takeable") fire.GetPart<PhysicsPart>().Takeable = true;
            if (why == "frozen")
            {
                gear.AddPart(new MaterialPart { MaterialTagsRaw = "Metal" });
                Assert.True(gear.ApplyEffect(new FrozenEffect(1)));
            }
            Assert.IsEmpty(DryFromItem(gear));
        }

        [Test]
        public void PackDryHeatRejectsInvalidMoistureAtBothEnds()
        {
            var hearth = VisibleHeat();
            var gear = WetGear();
            gear.GetEffect<WetEffect>().Moisture = 100f; // Effects use 0..1, not percentage points.
            Assert.IsEmpty(DryFromItem(gear));
            Assert.False(Actions(hearth).Any(a => a.Name == "DryGear"));
            Assert.False(Act(hearth, "DryGear|" + Id(gear)));
            Assert.AreEqual(100f, gear.GetEffect<WetEffect>().Moisture);
        }

        [Test]
        public void PackDryHeatBindsTheChosenFireAcrossDiagonalAndUnderfootChoices()
        {
            var nw = VisibleHeat("SpreadCookingCoals", 9, 9);
            VisibleHeat("Campfire", 10, 10);
            var gear = WetGear();
            var rows = DryFromItem(gear);
            Assert.AreEqual(2, rows.Length);
            var diagonal = rows.Single(a => a.Display.Contains("northwest"));
            var underfoot = rows.Single(a => a.Display.Contains("here"));
            nw.GetPart<ThermalPart>().Temperature = 25;
            Assert.False(Act(gear, diagonal.Command));
            Assert.AreEqual(.5f, gear.GetEffect<WetEffect>().Moisture);
            Assert.True(Act(gear, underfoot.Command));
        }

        [TestCase(true, "wet")] [TestCase(false, "wet")]
        [TestCase(true, "drop")] [TestCase(false, "drop")]
        [TestCase(true, "cold")] [TestCase(false, "cold")]
        [TestCase(true, "replace")] [TestCase(false, "replace")]
        public void PackDryHeatInterruptedAtEitherEndKeepsTheIndependentChange(bool fromItem, string why)
        {
            var fire = VisibleHeat();
            var gear = WetGear();
            var wet = gear.GetEffect<WetEffect>();
            string command = fromItem ? DryFromItem(gear).Single().Command : Actions(fire).Single(a => a.Name == "DryGear").Command;
            bool changed = false;
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (e.ID != "AfterInventoryAction" || changed) return;
                changed = true;
                if (why == "wet") wet.Moisture += .125f;
                if (why == "drop") Pack.RemoveObject(gear);
                if (why == "cold") fire.GetPart<ThermalPart>().Temperature = 25;
                if (why == "replace")
                {
                    gear.GetPart<StatusEffectsPart>().RemoveEffect(wet);
                    gear.ApplyEffect(new WetEffect(.1f));
                }
            }});
            Assert.False(Act(fromItem ? gear : fire, command));
            Assert.True(changed);
            Assert.AreEqual(why == "replace" ? .1f : why == "wet" ? .625f : .5f, gear.GetEffect<WetEffect>().Moisture, .00001f);
            Assert.AreEqual(why != "drop", Pack.Contains(gear));
        }

        [Test] public void EachFireDryingActionRemovesOnlyAQuarterOfTheSelectedGearsMoisture()
        {
            var fire = Place("SpreadCookingCoals"); var gear = WetGear(); string command = Choice(fire, "DryGear|", a => a.Command == "DryGear|" + Id(gear));
            Assert.True(Act(fire, command)); Assert.AreEqual(0.25f, gear.GetEffect<WetEffect>().Moisture, 0.00001f);
            Assert.True(Act(fire, command)); Assert.False(gear.HasEffect<WetEffect>()); Assert.False(Act(fire, command));
        }
        [TestCase("cold")] [TestCase("spent")] [TestCase("frozen")] [TestCase("foreign")]
        public void DryingRequiresActualHeatFuelAndOwnedUnfrozenGear(string refusal)
        {
            var fire = Place("SpreadCookingCoals"); var gear = WetGear();
            if (refusal == "cold") fire.GetPart<ThermalPart>().Temperature = 25;
            if (refusal == "spent") fire.GetPart<FuelPart>().FuelMass = 0;
            if (refusal == "frozen") { gear.AddPart(new MaterialPart { MaterialTagsRaw = "Metal" }); Assert.True(gear.ApplyEffect(new FrozenEffect(1))); }
            if (refusal == "foreign") Pack.RemoveObject(gear);
            Assert.False(Act(fire, "DryGear|" + Id(gear))); Assert.AreEqual(0.5f, gear.GetEffect<WetEffect>().Moisture);
        }
        [Test] public void DryingJoinsOuterRollback()
        { var fire = Place("SpreadCookingCoals"); var gear = WetGear(); FailAfter(); Assert.False(Act(fire, "DryGear|" + Id(gear))); Assert.AreEqual(0.5f, gear.GetEffect<WetEffect>().Moisture); }
        [Test] public void TimberFeedsColdCoalsButActualFlameIsStillRequiredToRelight()
        {
            var fire = ColdCoals(); Carry("SalvagedTimber"); Assert.True(Act(fire, Choice(fire, "FeedCookingFire")));
            Assert.AreEqual(0, Count("SalvagedTimber")); Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass); Assert.AreEqual(25, fire.GetPart<ThermalPart>().Temperature);
            Assert.False(Act(fire, "RelightCookingFire")); HeldTorch(); Assert.True(Act(fire, Choice(fire, "RelightCookingFire")));
            Assert.AreEqual(450, fire.GetPart<ThermalPart>().Temperature); Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
            Assert.False(fire.GetPart<CampfirePart>().AllowRest); var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(fire);
            Assert.AreEqual(10, copy.GetPart<FuelPart>().FuelMass); Assert.False(copy.GetPart<CampfirePart>().AllowRest);
        }
        [TestCase("no-timber")] [TestCase("full")] [TestCase("ordinary")]
        public void FeedingIsOnlyForActualFiniteCoalsWithRoomAndCarriedTimber(string refusal)
        {
            var fire = refusal == "ordinary" ? Place("Campfire") : ColdCoals(); if (refusal != "no-timber") Carry("SalvagedTimber");
            if (refusal == "full") fire.GetPart<FuelPart>().FuelMass = fire.GetPart<FuelPart>().MaxFuel;
            float fuel = fire.GetPart<FuelPart>()?.FuelMass ?? 0; int timber = Count("SalvagedTimber");
            Assert.False(Act(fire, "FeedCookingFire")); Assert.AreEqual(fuel, fire.GetPart<FuelPart>()?.FuelMass ?? 0); Assert.AreEqual(timber, Count("SalvagedTimber"));
        }
        [Test] public void FeedingRollbackRestoresTimberAndFuel()
        { var fire = ColdCoals(); Carry("SalvagedTimber"); FailAfter(); Assert.False(Act(fire, "FeedCookingFire")); Assert.AreEqual(1, Count("SalvagedTimber")); Assert.AreEqual(0, fire.GetPart<FuelPart>().FuelMass); }
        [Test] public void ARealEquippedTorchCanPassFireToAnAdjacentLooseTorch()
        {
            var held = HeldTorch(); var spare = Place("Torch"); Assert.True(Act(spare, "ExtinguishTorch"));
            Assert.True(Act(spare, "LightTorch")); Assert.True(spare.GetPart<ThermalPart>().IsAflame); Assert.AreEqual(50, held.GetPart<FuelPart>().FuelMass);
        }
        [TestCase("in pack", true)] [TestCase("in chest", false)]
        [TestCase("off", false)] [TestCase("spent", false)]
        public void AWorkingTorchInReachCanDonateFire(string state, bool canLight)
        {
            var held = HeldTorch(false);
            var spare = Place("Torch");
            Assert.True(Act(spare, "ExtinguishTorch"));
            if (state == "in chest")
            {
                Assert.True(Pack.RemoveObject(held));
                Assert.True(Place("Chest", 9, 10).GetPart<ContainerPart>().AddItem(held));
            }
            if (state == "off") Assert.True(Act(held, "ExtinguishTorch"));
            if (state == "spent") held.GetPart<FuelPart>().FuelMass = 0;
            Assert.AreEqual(canLight, Act(spare, "LightTorch"));
            Assert.AreEqual(canLight, spare.GetPart<ThermalPart>().IsAflame);
        }
    }
}
