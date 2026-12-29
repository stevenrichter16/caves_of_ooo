using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class LiquidHearthFuelTests : FiftySecondPreparationFixture
    {
        const string Prefix = "FeedHearthOil|";

        Entity Hearth(float fuel = 4, float heat = 25, string blueprint = "CampHearth")
        {
            var hearth = Place(blueprint);
            hearth.GetPart<PhysicsPart>().Takeable = false;
            var install = hearth.GetPart<InstallablePart>();
            if (install == null) hearth.AddPart(install = new InstallablePart());
            install.State = InstallablePart.Installed;
            hearth.GetPart<CampfirePart>().FiniteCooking = true;
            var store = hearth.GetPart<FuelPart>();
            store.FuelMass = fuel;
            store.MaxFuel = 30;
            store.BurnRate = .25f;
            hearth.GetPart<ThermalPart>().Temperature = heat;
            return hearth;
        }

        static FuelPart Fuel(Entity hearth) => hearth.GetPart<FuelPart>();
        static LiquidVesselPart Vessel(Entity flask) => flask.GetPart<LiquidVesselPart>();
        InventoryAction[] Rows(Entity hearth) => Actions(hearth).Where(row => row.Command.StartsWith(Prefix, StringComparison.Ordinal)).ToArray();

        const string PackPrefix = "FuelFromPack|";
        InventoryAction[] PackOffers(Entity item) => Actions(item).Where(row => row.Command.StartsWith(PackPrefix, StringComparison.Ordinal)).ToArray();

        [TestCase("SalvagedTimber", 10)] [TestCase("LampOil", 15)] [TestCase("PitchpodResin", 5)]
        [TestCase("DryKnotflaxChaff", 5)] [TestCase("DriedPeatBrick", 10)] [TestCase("BlastcapSpore", 0)]
        public void PackHearthFuelMatchesSinglePieceAtFire(string blueprint, int gain)
        {
            var hearth = Hearth(1, 450);
            var item = Carry(blueprint);
            if (gain == 0) { Assert.IsEmpty(PackOffers(item)); return; }
            var row = PackOffers(item).Single();
            StringAssert.Contains("east", row.Display);
            StringAssert.Contains("+" + gain + " fuel", row.Display);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            var world = Actions(hearth).Single(a => a.Command == "FeedCookingFire" || a.Command.StartsWith("FeedReagentFuel|"));
            Assert.AreEqual(world.Hint, row.Hint);
            Assert.False(CellMenu(11,10).Any(a => a.Command.StartsWith(PackPrefix)));
            Assert.True(Act(item, row.Command));
            Assert.False(Pack.Objects.Contains(item));
            Assert.AreEqual(1 + gain, Fuel(hearth).FuelMass);
            Assert.False(Act(item, row.Command));
        }

        [TestCase("SalvagedTimber")] [TestCase("PitchpodResin")] [TestCase("LiquidFlask")]
        public void PackHearthFuelUsesOnlySecondSourceAtSecondVisibleFire(string blueprint)
        {
            var east = Hearth();
            var west = Place("FieldCampfire", 9, 10);
            Fuel(west).FuelMass = Fuel(west).MaxFuel - 2;
            bool oil = blueprint == "LiquidFlask";
            var first = oil ? Flask(4, "oil") : Carry(blueprint);
            var second = Factory.CreateEntity(blueprint);
            Pack.Objects.Add(second);
            second.GetPart<PhysicsPart>().InInventory = Actor;
            if (oil) { Vessel(second).LiquidId = "oil"; Vessel(second).Volume = 3; }
            else second.GetPart<StackerPart>().StackCount = 3;
            var rows = PackOffers(second);
            Assert.AreEqual(2, rows.Length);
            var row = rows.Single(r => r.Display.Contains("west"));
            StringAssert.Contains("+2 fuel", row.Display);
            if (!oil) StringAssert.Contains("lost", row.Hint);
            Assert.True(Act(second, row.Command));
            Assert.Contains(first, Pack.Objects);
            Assert.AreEqual(oil ? 4 : 1, oil ? Units(first) : first.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(oil ? 1 : 2, oil ? Units(second) : second.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(4, Fuel(east).FuelMass);
            Assert.AreEqual(Fuel(west).MaxFuel, Fuel(west).FuelMass);
            Assert.AreEqual(1, PackOffers(second).Length);
        }

        [TestCase("SalvagedTimber")] [TestCase("LampOil")] [TestCase("LiquidFlask")]
        public void PackHearthFuelRechecksVisibilityAndFuelAndRollsBackOnlyOwnEffects(string blueprint)
        {
            var h = Hearth();
            var item = blueprint == "LiquidFlask" ? Flask(5, "oil") : Carry(blueprint);
            var cmd = PackOffers(item).Single().Command;
            Fuel(h).FuelMass += 1;
            Assert.False(Act(item, cmd));
            cmd = PackOffers(item).Single().Command;
            Zone.GetCell(11, 10).IsVisible = false;
            Assert.False(Act(item, cmd));
            Assert.IsEmpty(PackOffers(item));
            Zone.GetCell(11, 10).IsVisible = true;
            cmd = PackOffers(item).Single().Command;
            Actor.AddPart(new ReagentFuelCallbackPart { Callback = () => Fuel(h).FuelMass += 2 });
            Assert.False(Act(item, cmd));
            Assert.AreEqual(7, Fuel(h).FuelMass);
            Assert.Contains(item, Pack.Objects);
            if (blueprint == "LiquidFlask") Assert.AreEqual(5, Units(item));
        }

        [Test] public void PackHearthFuelRejectsWaterAndDisclosedButBrokenOrFoldedFires()
        {
            var h = Hearth();
            Assert.IsEmpty(PackOffers(Flask(5, "water")));
            var timber = Carry("SalvagedTimber");
            var oil = Carry("LampOil");
            h.GetPart<InstallablePart>().State = InstallablePart.Loose;
            Assert.IsEmpty(PackOffers(timber));
            Assert.IsEmpty(PackOffers(oil));
            h.GetPart<InstallablePart>().State = InstallablePart.Installed;
            h.ApplyEffect(new BrokenEffect());
            Assert.IsEmpty(PackOffers(timber));
            Assert.IsEmpty(PackOffers(oil));
        }

        [TestCase("LiquidFlask")] [TestCase("TonicFlask")] [TestCase("WritingInkVial")]
        [TestCase("ClayFlask")] [TestCase("GreybladderCup")]
        public void PackHearthFuelMeasuresTheSameOilFromEachVessel(string blueprint)
        {
            var h = Hearth(28.25f);
            var input = Carry(blueprint);
            Vessel(input).LiquidId = "oil";
            Vessel(input).Volume = 3;
            var offer = PackOffers(input).Single();
            Assert.AreEqual(Rows(h).Single().Hint, offer.Hint);
            StringAssert.Contains("1 oil, +1 fuel", offer.Display);
            Assert.True(Act(input, offer.Command));
            Assert.AreEqual(2, Units(input));
            Assert.AreEqual(29.25f, Fuel(h).FuelMass);
            Assert.IsEmpty(PackOffers(input));
        }

        [TestCase("Campfire", false)] [TestCase("FieldCampfire", true)] [TestCase("SpreadCookingCoals", true)]
        public void PackHearthFuelOnlyOffersFiniteVisibleFire(string blueprint, bool finite)
        {
            var fire = Place(blueprint);
            Fuel(fire).FuelMass = 5;
            var timber = Carry("SalvagedTimber");
            Assert.AreEqual(finite, Actions(fire).Any(a => a.Command == "FeedCookingFire"));
            Assert.AreEqual(finite, PackOffers(timber).Any());
            if (!finite) return;
            var row = PackOffers(timber).Single();
            fire.GetPart<RenderPart>().Visible = false;
            Assert.IsEmpty(PackOffers(timber));
            Assert.False(Act(timber, row.Command));
            Assert.AreEqual(5, Fuel(fire).FuelMass);
            Assert.Contains(timber, Pack.Objects);
        }

        [TestCase("SalvagedTimber")] [TestCase("PitchpodResin")] [TestCase("LiquidFlask")]
        public void PackHearthFuelCannotRedirectToReplacementItem(string blueprint)
        {
            var h = Hearth();
            Entity Supply() => blueprint == "LiquidFlask" ? Flask(3, "oil") : Carry(blueprint);
            var original = Supply();
            var row = PackOffers(original).Single();
            Pack.RemoveObject(original);
            Assert.True(Zone.AddEntity(original, 10, 10));
            var replacement = Supply();
            Assert.False(Act(original, row.Command));
            Assert.False(Act(replacement, row.Command));
            Assert.AreEqual(4, Fuel(h).FuelMass);
            Assert.Contains(replacement, Pack.Objects);
            Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(original));
        }

        [Test] public void PackHearthFuelUsesOlderTimberButStillChecksForChangesAfterTheQuote()
        {
            var h = Hearth();
            var timber = Carry("SalvagedTimber");
            var recipe = timber.GetPart<PreparationRecipePart>();
            recipe.RecipeIds = "shape_haft";
            timber.GetPart<ExaminablePart>().Text = "Sound lengths sorted from a fallen frame.";
            var prior = PackOffers(timber).Single();
            recipe.RecipeIds = "shape_haft,make_wooden_hoe";
            Assert.False(Act(timber, prior.Command));
            Assert.AreEqual(4, Fuel(h).FuelMass);
            recipe.RecipeIds = "shape_haft";
            Assert.True(Act(timber, PackOffers(timber).Single().Command));
            Assert.AreEqual(14, Fuel(h).FuelMass);
        }

        [Test] public void FireTimePreviewOnOilUsesOnlyTheUnitsBeingPoured()
        {
            var h = Hearth(1, 450);
            Flask(7, "oil");
            StringAssert.Contains("about 12 extra turns", Rows(h).Single().Hint);
            Assert.AreEqual(1f, Fuel(h).FuelMass);
        }

        [TestCase(4f, 1, 5f, 0)]
        [TestCase(4f, 7, 7f, 4)]
        [TestCase(28.25f, 7, 29.25f, 6)]
        public void FiniteSeparateUnitsCreditExactFuelAndKeepTheFlask(float before, int oil, float after, int remainder)
        {
            var hearth = Hearth(before);
            var flask = Flask(oil, "oil");
            var timber = Carry("SalvagedTimber");
            var row = CellMenu(11, 10).Single(action => action.Command.StartsWith(Prefix, StringComparison.Ordinal));
            StringAssert.Contains($"{oil - remainder} oil", row.Display);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.AreEqual(0, Clock.TickCount);
            Assert.AreEqual(oil, Units(flask));
            Assert.True(ChooseRow(row, 11, 10));
            Assert.AreEqual(after, Fuel(hearth).FuelMass);
            Assert.AreEqual(25, hearth.GetPart<ThermalPart>().Temperature);
            Assert.False(hearth.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(remainder, Units(flask));
            Assert.AreEqual(remainder > 0 ? "oil" : "", Vessel(flask).LiquidId);
            Assert.Contains(flask, Pack.Objects);
            Assert.Contains(timber, Pack.Objects);
        }

        [Test] public void TheTwoCarriedFlasksOfferDistinctRowsAndNeverSubstitute()
        {
            var hearth = Hearth(4, 450);
            var first = Flask(2, "oil");
            var second = Flask(3, "oil");
            var rows = Rows(hearth);
            Assert.AreEqual(2, rows.Length);
            string chosen = rows.Single(row => row.Display.Contains("3 oil")).Command;
            Assert.True(Act(hearth, chosen));
            Assert.AreEqual(2, Units(first));
            Assert.AreEqual(0, Units(second));
            Assert.AreEqual(7, Fuel(hearth).FuelMass);
            Assert.AreEqual(450, hearth.GetPart<ThermalPart>().Temperature);
            Assert.False(Act(hearth, chosen));
        }

        [TestCase("water")] [TestCase("stack")] [TestCase("duplicate")]
        [TestCase("too-little-room")] [TestCase("hot-exhausted")] [TestCase("hidden")]
        [TestCase("free")] [TestCase("broken")] [TestCase("loose")]
        public void UnsupportedInputsOrHearthsOfferNoOilAction(string state)
        {
            var hearth = Hearth(state == "hot-exhausted" ? 0 : state == "too-little-room" ? 29.25f : 4,
                state == "hot-exhausted" ? 450 : 25);
            var flask = Flask(3, state == "water" ? "water" : "oil");
            if (state == "stack")
            {
                var stack = flask.GetPart<StackerPart>();
                if (stack == null) flask.AddPart(stack = new StackerPart());
                stack.StackCount = 2;
            }
            if (state == "duplicate") flask.AddPart(new LiquidVesselPart { Volume = 3, LiquidId = "oil" });
            if (state == "hidden") Zone.GetCell(11, 10).IsVisible = false;
            if (state == "free") hearth.GetPart<CampfirePart>().FiniteCooking = false;
            if (state == "broken") hearth.ApplyEffect(new BrokenEffect());
            if (state == "loose") hearth.GetPart<InstallablePart>().State = InstallablePart.Loose;
            Assert.IsEmpty(Rows(hearth));
            Assert.AreEqual(3, Units(flask));
        }

        [TestCase("hearth")]
        [TestCase("flask")]
        public void StaleQuoteDoesNotSpendAnotherLoad(string state)
        {
            var hearth = Hearth();
            var flask = Flask(3, "oil");
            var command = Rows(hearth).Single().Command;
            if (state == "hearth") Fuel(hearth).FuelMass++;
            else Vessel(flask).Volume++;
            Assert.False(Act(hearth, command));
            Assert.AreEqual(state == "hearth" ? 5 : 4, Fuel(hearth).FuelMass);
            Assert.AreEqual(state == "hearth" ? 3 : 4, Units(flask));
        }

        [Test] public void LateInterruptionRefundsOnlyTheFeedAndPreservesOtherChanges()
        {
            var hearth = Hearth();
            var flask = Flask(5, "oil");
            var command = Rows(hearth).Single().Command;
            var hp = Actor.GetStat("Hitpoints");
            var before = hp.Value;
            Actor.AddPart(new ReagentFuelCallbackPart { Callback = () =>
            {
                hp.Penalty += 2;
                Fuel(hearth).FuelMass += 2;
                Vessel(flask).Volume++;
            } });
            Assert.False(Act(hearth, command));
            Assert.AreEqual(before - 2, hp.Value);
            Assert.AreEqual(6, Fuel(hearth).FuelMass);
            Assert.AreEqual(6, Units(flask));
        }

        [Test] public void TimberRemainsTheOrdinaryTenFuelOption()
        {
            var hearth = Hearth();
            Carry("SalvagedTimber");
            Assert.True(Act(hearth, "FeedCookingFire"));
            Assert.AreEqual(14, Fuel(hearth).FuelMass);
        }

        [Test] public void DroppedFlaskWithReplacementLiquidKeepsItsIndependentContents()
        {
            var hearth = Hearth();
            var flask = Flask(3, "oil");
            var command = Rows(hearth).Single().Command;
            Actor.AddPart(new ReagentFuelCallbackPart { Callback = () =>
            {
                Pack.RemoveObject(flask);
                Zone.AddEntity(flask, 10, 10);
                Vessel(flask).LiquidId = "water";
                Vessel(flask).Volume = 2;
            } });
            Assert.False(Act(hearth, command));
            Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(flask));
            Assert.AreEqual("water", Vessel(flask).LiquidId);
            Assert.AreEqual(2, Units(flask));
            Assert.AreEqual(4, Fuel(hearth).FuelMass);
        }
    }
}
