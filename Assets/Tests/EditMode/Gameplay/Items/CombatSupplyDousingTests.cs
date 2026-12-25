using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CombatSupplyDousingTests : FiftyWorldFixture
    {
        [SetUp] public void SetupDousing()
        {
            MessageLog.Clear();
            Diag.ResetAll();
            for (int y = 9; y <= 11; y++)
            for (int x = 9; x <= 11; x++)
                Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = true;
        }

        static readonly string[] RescueCarriers =
        {
            "Waterskin", "DrawgourdShell", "SunbladderShell", "RaingourdCup", "LiquidFlask",
            "TonicFlask", "ClayFlask", "GreybladderCup", "WritingInkVial"
        };

        [Test]
        public void Rescue_SupplyColumnKeepsTheCostShortAndTheActualFillBesideEachName()
        {
            var target = Place("MarlbackScrabbler");
            Burn(target);
            var small = Flask(1);
            var full = Flask(12);
            var options = WorldMenuLayout.Children(Zone.GetCell(11, 10), Actor, "put out fire", target, false);
            var pick = options.Single(a => a.Via == small);
            StringAssert.Contains("1/12", pick.Display);
            StringAssert.Contains("12/12", options.Single(a => a.Via == full).Display);
            Assert.AreEqual("1 water · wet", pick.WorldMenuAside);
            Assert.True(ChooseRow(pick, 11, 10));
            Assert.Zero(Units(small));
            Assert.AreEqual(12, Units(full));
        }

        [Test]
        public void Rescue_TwoEqualMarkedFlasksSpendOnlyTheSelectedMeasure()
        {
            var target = Place("MarlbackScrabbler");
            Burn(target);
            Entity Marked(string label)
            {
                var item = Factory.CreateEntity("LiquidFlask");
                var liquid = item.GetPart<LiquidVesselPart>();
                liquid.Volume = 2;
                liquid.LiquidId = "water";
                item.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = label });
                Assert.True(Pack.AddObject(item));
                return item;
            }
            var reserve = Marked("Reserve");
            var aid = Marked("Aid");
            var choices = WorldMenuLayout.Children(Zone.GetCell(11, 10), Actor, "put out fire", target, false);
            var row = choices.Single(a => a.Display.Contains("Aid"));
            Assert.AreSame(aid, row.Via);
            Assert.AreSame(reserve, choices.Single(a => a.Display.Contains("Reserve")).Via);
            Assert.True(ChooseRow(row, 11, 10));
            Assert.AreEqual(1, Units(aid));
            Assert.AreEqual(2, Units(reserve));
        }

        [Test]
        public void Rescue_OneTileWithTwoFiresNamesTheRecipientAndOnlyPutsOutThatFire()
        {
            var target = Place("MarlbackScrabbler");
            Burn(target);
            var prop = Place("PhysicalObject");
            prop.AddPart(new ThermalPart { Temperature = 450, FlameTemperature = 300 });
            prop.AddPart(new FuelPart { FuelMass = 20, MaxFuel = 20 });
            prop.AddPart(new MaterialPart { MaterialTagsRaw = "Wood,Flammable" });
            Burn(prop);
            var clay = Carry("FireClay");
            var choices = WorldMenuLayout.Children(Zone.GetCell(11, 10), Actor, "put out fire", target, false);
            var rescue = choices.Single(a => a.Command == Selection(clay, target, true));
            var other = choices.Single(a => a.Command == Selection(clay, prop, true));
            StringAssert.Contains(target.GetDisplayName(), rescue.Display);
            StringAssert.Contains(prop.GetDisplayName(), other.Display);
            Assert.True(ChooseRow(rescue, 11, 10));
            Assert.False(target.HasEffect<BurningEffect>());
            Assert.True(prop.HasEffect<BurningEffect>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AFireOnYourOwnSquareCanBeAddressedWithoutPouringOnTheGround(bool clay)
        {
            var water = Flask(4);
            var dry = Carry("FireClay");
            Amount(dry, 2);
            Assert.True(Offered(water, Actor), "deliberate soaking stays available in the pack");
            Assert.False(CellMenu(10, 10).Any(row => row.Group == ToolGroups.Extinguish));
            Burn(Actor);
            Assert.False(CellMenu(11, 10).Any(row => row.Group == ToolGroups.Extinguish));
            var cell = Zone.GetCell(10, 10);
            var group = CellMenu(10, 10).Single(row => row.Display == "put out fire >>");
            var choices = WorldMenuLayout.Children(cell, Actor, group.Command.Split('|')[1],
                WorldInteractionSystem.ResolveTarget(cell, Actor), false);
            var aid = choices.Single(row => row.Via == (clay ? dry : water));
            Assert.AreSame(Actor, aid.VisibleWorldTarget);
            StringAssert.Contains(clay ? "1 clay" : "1 water", aid.WorldMenuAside);
            Assert.True(ChooseRow(aid, 10, 10));
            Assert.False(Actor.HasEffect<BurningEffect>());
            Assert.AreEqual(!clay, Actor.HasEffect<WetEffect>());
            Assert.AreEqual(clay ? 4 : 3, Units(water));
            Assert.AreEqual(clay ? 1 : 2, dry.GetPart<StackerPart>().StackCount);
            Assert.False(cell.Objects.Any(e => e.BlueprintName == "PouredLiquidPool"));
            Assert.False(ChooseRow(aid, 10, 10));
        }

        [Test]
        public void AHotItemAndABurningPlayerRemainDistinctRecipientsAtTheirFeet()
        {
            var prop = Place("PhysicalObject", 10, 10);
            prop.AddPart(new ThermalPart { Temperature = 450, FlameTemperature = 300 });
            prop.AddPart(new FuelPart { FuelMass = 20, MaxFuel = 20 });
            prop.AddPart(new MaterialPart { MaterialTagsRaw = "Wood,Flammable" });
            Burn(prop);
            Burn(Actor);
            var clay = Carry("FireClay");
            var cell = Zone.GetCell(10, 10);
            var choices = WorldMenuLayout.Children(cell, Actor, "put out fire", prop, false);
            var self = choices.Single(row => row.VisibleWorldTarget == Actor);
            var objectRow = choices.Single(row => row.VisibleWorldTarget == prop);
            Assert.AreNotEqual(objectRow.Display, self.Display);
            Assert.True(ChooseRow(self, 10, 10));
            Assert.False(Actor.HasEffect<BurningEffect>());
            Assert.True(prop.HasEffect<BurningEffect>());
            Assert.False(Pack.Objects.Contains(clay));
        }

        [Test]
        public void GroundPourCanSoakABurningTravelerWithoutSpendingAnEmergencyDose()
        {
            var water = Flask(4);
            Burn(Actor);
            Assert.True(Act(water, Pour(water, false, 10, 10)));
            Assert.AreEqual(0, Units(water));
            Assert.AreEqual(4, Zone.GetCell(10, 10).Objects.Single(e => e.BlueprintName == "PouredLiquidPool").GetPart<LiquidPoolPart>().Volume);
            Assert.True(Actor.HasEffect<BurningEffect>());
            Assert.True(Actor.HasEffect<WetEffect>());
            Assert.False(CellMenu(10, 10).Any(row => row.Name == "DrenchCreature"));
        }

        [Test]
        public void Rescue_CarrierCasesIncludeInheritedParts()
        {
            bool HoldsWater(CavesOfOoo.Data.Blueprint blueprint)
            {
                for (var b = blueprint; b != null; b = b.Parent)
                    if (b.Parts.ContainsKey("Waterskin") || b.Parts.ContainsKey("LiquidVessel")) return true;
                return false;
            }
            CollectionAssert.AreEquivalent(RescueCarriers, Factory.Blueprints.Values.Where(HoldsWater).Select(b => b.Name));
        }

        [TestCaseSource(nameof(RescueCarriers))]
        public void Rescue_EachWaterSourceOffersThePaidPackCommandBesideTheFlame(string blueprint)
        {
            var target = Place("MarlbackScrabbler", 9, 9);
            Burn(target);
            var water = Carry(blueprint);
            if (water.GetPart<WaterskinPart>() is WaterskinPart skin) skin.Charges = 1;
            else
            {
                var vessel = water.GetPart<LiquidVesselPart>();
                vessel.LiquidId = "water";
                vessel.Volume = 1;
            }
            var row = CellMenu(9, 9).Single(a => a.Name == "DrenchCreature");
            StringAssert.Contains("put out fire", row.Display);
            StringAssert.Contains("1 water", row.Display);
            StringAssert.Contains("wet", row.Hint.ToLowerInvariant());
            StringAssert.Contains("electric", row.Hint.ToLowerInvariant());
            Assert.AreSame(water, row.Via);
            Assert.AreEqual(Selection(water, target), row.Command);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.AreEqual(1, Units(water));
            Assert.True(ChooseRow(row, 9, 9));
            Assert.Zero(Units(water));
            CollectionAssert.Contains(Pack.Objects, water);
            Assert.False(target.HasEffect<BurningEffect>());
            Assert.True(target.HasEffect<WetEffect>());
            Assert.False(target.GetPart<BrainPart>().IsPersonallyHostileTo(Actor));
            Assert.False(ChooseRow(row, 9, 9));
        }

        [TestCase(true)] [TestCase(false)]
        public void Rescue_MultipleSuppliesExplainTheDifferenceAndOnlyConsumeTheChosenOne(bool chooseClay)
        {
            var target = Place("MarlbackScrabbler");
            Burn(target);
            var water = Skin(2);
            var clay = Carry("FireClay");
            Amount(clay, 2);
            var group = CellMenu(11, 10).Single(row => row.Display == "put out fire >>");
            var menu = WorldMenuLayout.Children(Zone.GetCell(11, 10), Actor, group.Command.Split('|')[1], target, false);
            var wet = menu.Single(row => row.Via == water);
            var dry = menu.Single(row => row.Via == clay);
            Assert.AreEqual("waterskin", wet.Display);
            Assert.AreEqual("fire clay", dry.Display);
            StringAssert.Contains("1 water", wet.WorldMenuAside);
            StringAssert.Contains("1 clay", dry.WorldMenuAside);
            Assert.AreEqual(Selection(clay, target, true), dry.Command);
            Assert.True(ChooseRow(chooseClay ? dry : wet, 11, 10));
            Assert.AreEqual(chooseClay ? 2 : 1, Units(water));
            Assert.AreEqual(chooseClay ? 1 : 2, clay.GetPart<StackerPart>().StackCount);
            Assert.False(target.HasEffect<BurningEffect>());
            Assert.AreEqual(!chooseClay, target.HasEffect<WetEffect>());
        }

        [TestCase(true)] [TestCase(false)]
        public void Rescue_FireGoneDoesNotTurnAidIntoAnUnwantedSoaking(bool companion)
        {
            var target = Place("MarlbackScrabbler");
            if (companion) Assert.True(target.GetPart<BrainPart>().SetPartyLeader(Actor));
            var flame = Burn(target);
            var water = Skin(2);
            string fromPack = Selection(water, target);
            Assert.True(target.GetPart<StatusEffectsPart>().RemoveEffect(flame));
            Assert.False(Act(water, fromPack));
            Assert.AreEqual(2, Units(water));
            Assert.False(target.HasEffect<WetEffect>());
            Assert.False(CellMenu(11, 10).Any(a => a.Name == "DrenchCreature"));
            Assert.True(Offered(water, target), "The deliberate pack action still exists.");
        }

        [Test]
        public void Rescue_OnlyActiveExposedFlamesAndSuitableSuppliesReachTheMenu()
        {
            var target = Place("MarlbackScrabbler");
            var fire = Burn(target);
            var foreign = Flask(3, "brine");
            Skin(0);
            bool Offers(int x) => CellMenu(x, 10).Any(a => a.Name == "DrenchCreature" || a.Display == "put out fire >>");
            Assert.False(Offers(11));
            var flask = Flask(3);
            Assert.True(Offers(11));
            var row = CellMenu(11, 10).Single(a => a.Name == "DrenchCreature");
            Zone.GetCell(11, 10).IsVisible = false;
            Assert.False(Offers(11));
            Assert.False(ChooseRow(row, 11, 10));
            Zone.GetCell(11, 10).IsVisible = true;
            fire.Intensity = 0;
            Assert.False(Offers(11));
            Assert.False(Offers(10));
            Burn(Actor);
            Assert.True(Offers(10));
            var self = CellMenu(10, 10).Single(a => a.Name == "DrenchCreature");
            Zone.GetCell(10, 10).Explored = false;
            Assert.False(Offers(10));
            Assert.False(ChooseRow(self, 10, 10));
            Assert.True(Offered(flask, Actor));
            Assert.AreEqual(3, Units(flask));
            Assert.AreEqual(3, Units(foreign));
        }

        [Test]
        public void Rescue_SelectedFaceMustStillBeVisibleEvenIfAnotherIsInReach()
        {
            var target = Factory.CreateEntity("MarlbackScrabbler");
            target.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0;-1,1" });
            Assert.True(Zone.AddEntity(target, 12, 9));
            Burn(target);
            var water = Skin(2);
            var east = CellMenu(11, 10).Single(a => a.Name == "DrenchCreature");
            var northeast = CellMenu(11, 9).Single(a => a.Name == "DrenchCreature");
            Assert.AreNotEqual(east.Command, northeast.Command);
            Zone.GetCell(12, 9).IsVisible = Zone.GetCell(12, 9).Explored = true;
            Assert.False(CellMenu(12, 9).Any(a => a.Name == "DrenchCreature"));
            Zone.GetCell(11, 10).IsVisible = false;
            Assert.False(ChooseRow(east, 11, 10));
            Assert.AreEqual(2, Units(water));
            Assert.True(ChooseRow(northeast, 11, 9));
            Assert.AreEqual(1, Units(water));
        }

        [Test]
        public void ARescueCannotSilentlyBecomeAnUninvitedDrenching()
        {
            var target = Place("MarlbackScrabbler");
            var fire = Burn(target);
            var item = Skin(1);
            string choice = Selection(item, target);
            Assert.True(target.GetPart<StatusEffectsPart>().RemoveEffect(fire));
            Assert.False(Act(item, choice));
            Assert.AreEqual(1, Units(item));
            Assert.False(target.HasEffect<WetEffect>());
            Assert.False(target.GetPart<BrainPart>().IsPersonallyHostileTo(Actor));
            Assert.That(Actions(item).Single(a => a.Command == Selection(item, target)).Display, Does.Contain("provokes"));
        }

        [TestCase("Waterskin")] [TestCase("DrawgourdShell")] [TestCase("SunbladderShell")] [TestCase("RaingourdCup")]
        [TestCase("LiquidFlask")] [TestCase("TonicFlask")] [TestCase("ClayFlask")]
        [TestCase("GreybladderCup")] [TestCase("WritingInkVial")] [TestCase("FireClay")]
        public void SameNamedNeighborsCanBeToldApartBeforePaying(string name)
        {
            var other = Place("SariSnake", 10, 11);
            var target = Place("SariSnake", 11, 11);
            var item = Carry(name);
            bool clay = name == "FireClay";
            if (clay) { Amount(item, 2); Burn(other); Burn(target); }
            else if (item.GetPart<WaterskinPart>() is WaterskinPart skin) skin.Charges = 1;
            else
            {
                var liquid = item.GetPart<LiquidVesselPart>();
                liquid.Volume = 1;
                liquid.LiquidId = "water";
            }

            var choice = Selection(item, target, clay);
            var alternate = Selection(item, other, clay);
            var actions = Actions(item);
            var text = actions.Single(a => a.Command == choice).Display;
            Assert.That(text, Does.Contain("southeast").And.Contain(clay ? "1 clay" : "1 water"));
            Assert.That(actions.Single(a => a.Command == alternate).Display, Does.Contain("south").And.Not.Contain("southeast"));
            if (!clay)
            {
                Assert.That(text, Does.Contain("provokes"));
                Assert.That(actions.Single(a => a.Command == Selection(item, Actor)).Display, Is.EqualTo("drench yourself (1 water)"));
            }
            Assert.True(Act(item, choice));
            if (clay) Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
            else Assert.Zero(Units(item));
            Assert.False(target.HasEffect<BurningEffect>());
            Assert.AreEqual(!clay, target.HasEffect<WetEffect>());
            Assert.AreEqual(clay, other.HasEffect<BurningEffect>());
            Assert.False(other.HasEffect<WetEffect>());
        }

        [TestCase(0, -1, "north")] [TestCase(1, -1, "northeast")] [TestCase(1, 0, "east")]
        [TestCase(1, 1, "southeast")] [TestCase(0, 1, "south")] [TestCase(-1, 1, "southwest")]
        [TestCase(-1, 0, "west")] [TestCase(-1, -1, "northwest")]
        public void WaterAndClayNameTheVisibleContact(int dx, int dy, string direction)
        {
            var target = Place("MarlbackScrabbler", 10 + dx, 10 + dy);
            Burn(target);
            foreach (var item in new[] { Skin(1), Carry("FireClay") })
            {
                string command = Selection(item, target, item.BlueprintName == "FireClay");
                var text = Actions(item).Single(a => a.Command == command).Display;
                Assert.That(text, Does.Contain(direction).And.Not.Contain("provokes"));
            }
        }

        [TestCase("fog", true)] [TestCase("fog", false)]
        [TestCase("render", true)] [TestCase("render", false)]
        [TestCase("unexplored", true)] [TestCase("unexplored", false)]
        public void AHiddenNeighborIsNeitherNamedNorTreatedByAnOldOffer(string change, bool clay)
        {
            var target = Place("MarlbackScrabbler");
            var original = Burn(target);
            var item = clay ? Carry("FireClay") : Skin(1);
            string command = Selection(item, target, clay);
            if (change == "render") target.GetPart<RenderPart>().Visible = false;
            if (change == "fog") Zone.GetEntityCell(target).IsVisible = false;
            if (change == "unexplored") Zone.GetEntityCell(target).Explored = false;
            Assert.False(Offered(item, target, clay));
            Assert.False(Act(item, command));
            Assert.AreSame(original, target.GetEffect<BurningEffect>());
            Assert.False(target.HasEffect<WetEffect>());
            if (clay) CollectionAssert.Contains(Pack.Objects, item);
            else Assert.AreEqual(1, Units(item));
        }

        [Test]
        public void AVisibleReachableFootprintCellCanBeUsedWithoutRevealingTheHiddenAnchor()
        {
            var target = Factory.CreateEntity("MarlbackScrabbler");
            target.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0;-1,1" });
            Assert.True(Zone.AddEntity(target, 12, 9));
            var water = Skin(1);
            Zone.GetCell(11, 9).IsVisible = false;
            string command = Selection(water, target);
            Assert.That(Actions(water).Single(a => a.Command == command).Display, Does.Contain("east").And.Not.Contain("north"));
            Zone.GetCell(11, 10).IsVisible = false;
            Zone.GetCell(12, 9).IsVisible = Zone.GetCell(12, 9).Explored = true;
            Assert.False(Offered(water, target));
            Zone.GetCell(11, 9).IsVisible = true;
            Assert.False(Act(water, command), "A different visible contact needs a new choice.");
            Assert.AreEqual(1, Units(water));
            Assert.True(Act(water, Selection(water, target)));
            Assert.True(target.HasEffect<WetEffect>());
        }

        string Selection(Entity item, Entity target, bool clay = false)
            => Choice(item, clay ? "SmotherFire|" : "DrenchCreature|", a => a.Command.Split('|')[4] == Id(target));
        bool Offered(Entity item, Entity target, bool clay = false)
            => Actions(item).Any(a => a.Command.StartsWith(clay ? "SmotherFire|" : "DrenchCreature|", StringComparison.Ordinal)
                && a.Command.Split('|')[4] == Id(target));
        static BurningEffect Burn(Entity target)
        { var burn = new BurningEffect(1); Assert.True(target.ApplyEffect(burn)); return burn; }
        static void Amount(Entity item, int count)
        { if (!item.HasPart<StackerPart>()) item.AddPart(new StackerPart()); item.GetPart<StackerPart>().StackCount = count; }

        [TestCase(false)] [TestCase(true)]
        public void CarriedWaterDousesSelfAndKeepsTheEmptyVessel(bool flask)
        {
            var item = flask ? Flask(1) : Skin(1); Burn(Actor);
            Assert.True(Act(item, Selection(item, Actor)));
            Assert.False(Actor.HasEffect<BurningEffect>()); Assert.AreEqual(1f, Actor.GetEffect<WetEffect>().Moisture);
            Assert.Less(Actor.GetPart<ThermalPart>().Temperature, Actor.GetPart<ThermalPart>().FlameTemperature);
            Assert.AreEqual(0, Units(item)); Assert.Contains(item, Pack.Objects);
            Assert.False(Offered(item, Actor));
        }

        [Test] public void DrenchingBeforeFireIsPossibleButWetnessAmplifiesLaterElectricity()
        {
            var item = Skin(2); Assert.True(Act(item, Selection(item, Actor)));
            Assert.False(Actor.HasEffect<BurningEffect>());
            var shock = new ElectrifiedEffect(1); Assert.True(Actor.ApplyEffect(shock)); Assert.AreEqual(2, shock.Charge);
            var dry = Place("MarlbackScrabbler", 12, 10); var dryShock = new ElectrifiedEffect(1);
            Assert.True(dry.ApplyEffect(dryShock)); Assert.AreEqual(1, dryShock.Charge);
        }

        [Test] public void FireClaySmothersWithoutAddingWetAndDoesNotRemoveOtherConditions()
        {
            var item = Carry("FireClay"); Amount(item, 3); Burn(Actor);
            var acid = new AcidicEffect(.4f); Assert.True(Actor.ApplyEffect(acid));
            var poison = new PoisonedEffect(4, "1"); Assert.True(Actor.ApplyEffect(poison));
            Assert.True(Act(item, Selection(item, Actor, true)));
            Assert.False(Actor.HasEffect<BurningEffect>()); Assert.False(Actor.HasEffect<WetEffect>());
            Assert.AreSame(acid, Actor.GetEffect<AcidicEffect>()); Assert.AreSame(poison, Actor.GetEffect<PoisonedEffect>());
            Assert.AreEqual(2, item.GetPart<StackerPart>().StackCount);
        }

        [TestCase(false)] [TestCase(true)]
        public void RescueAdjacentCreatureAndClayAlsoReachesBurningScenery(bool clay)
        {
            var target = Place("MarlbackScrabbler"); var brain = target.GetPart<BrainPart>(); Burn(target);
            var item = clay ? Carry("FireClay") : Skin(2);
            Assert.True(Act(item, Selection(item, target, clay)));
            Assert.False(target.HasEffect<BurningEffect>()); Assert.False(brain.IsPersonallyHostileTo(Actor));
            Assert.AreEqual(!clay, target.HasEffect<WetEffect>());
            var prop = Place("WoodenBarrel", 10, 11); Burn(prop);
            if (clay) { var more = Carry("FireClay"); Assert.True(Act(more, Selection(more, prop, true))); Assert.False(prop.HasEffect<BurningEffect>()); }
            else Assert.False(Offered(item, prop));
        }

        [Test] public void UninvitedDrenchingProvokesAnOutsiderButNotAPartyMember()
        {
            var target = Place("MarlbackScrabbler"); var item = Skin(3);
            Assert.True(Act(item, Selection(item, target))); Assert.True(target.GetPart<BrainPart>().IsPersonallyHostileTo(Actor));
            var friend = Place("MarlbackScrabbler", 10, 11); Assert.True(friend.GetPart<BrainPart>().SetPartyLeader(Actor));
            Assert.True(Act(item, Selection(item, friend))); Assert.False(friend.GetPart<BrainPart>().IsPersonallyHostileTo(Actor));
        }

        [TestCase(false)] [TestCase(true)]
        public void NoOpAndDuplicateSelectionsNeverSpendSupplies(bool clay)
        {
            var item = clay ? Carry("FireClay") : Skin(3); if (clay) Amount(item, 3);
            if (clay) { Assert.False(Offered(item, Actor, true)); Burn(Actor); }
            string command = Selection(item, Actor, clay); Assert.True(Act(item, command));
            Assert.False(Offered(item, Actor, clay)); Assert.False(Act(item, command));
            Assert.AreEqual(2, clay ? item.GetPart<StackerPart>().StackCount : Units(item));
        }

        [TestCase("actor")] [TestCase("target")] [TestCase("amount")] [TestCase("drop")]
        public void StaleWaterSelectionCannotRetargetOrSpend(string change)
        {
            var item = Skin(3); var target = Place("MarlbackScrabbler"); string command = Selection(item, target);
            if (change == "actor") Assert.True(Zone.MoveEntity(Actor, 9, 10));
            if (change == "target") Assert.True(Zone.MoveEntity(target, 10, 11));
            if (change == "amount") item.GetPart<WaterskinPart>().Charges = 2;
            if (change == "drop") { Assert.True(Pack.RemoveObject(item)); Assert.True(Zone.AddEntity(item, 10, 10)); }
            Assert.False(Act(item, command)); Assert.False(target.HasEffect<WetEffect>());
            Assert.AreEqual(change == "amount" ? 2 : 3, Units(item));
        }

        [TestCase(false)] [TestCase(true)]
        public void OuterFailureRestoresTheExactBurnWetnessTemperatureAndPayment(bool clay)
        {
            var item = clay ? Carry("FireClay") : Skin(2); var target = Place("MarlbackScrabbler");
            var burn = Burn(target); burn.LastRemovalCause = "prior"; var wet = new WetEffect(.2f); Assert.True(target.ApplyEffect(wet));
            float temperature = target.GetPart<ThermalPart>().Temperature;
            var before = target.GetPart<StatusEffectsPart>().GetAllEffects().ToArray();
            string command = Selection(item, target, clay); FailAfter();
            Assert.False(Act(item, command)); Assert.AreSame(burn, target.GetEffect<BurningEffect>());
            CollectionAssert.AreEqual(before, target.GetPart<StatusEffectsPart>().GetAllEffects());
            Assert.AreEqual("prior", burn.LastRemovalCause); Assert.AreSame(wet, target.GetEffect<WetEffect>()); Assert.AreEqual(.2f, wet.Moisture);
            Assert.AreEqual(temperature, target.GetPart<ThermalPart>().Temperature); Assert.Contains(item, Pack.Objects);
            if (!clay) Assert.AreEqual(2, Units(item));
            Assert.False(target.GetPart<BrainPart>().IsPersonallyHostileTo(Actor));
            Assert.False(DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = "EmergencyDousingUsed" }).Records.Any());
        }

        [Test] public void WetVetoDoesNotSpendWaterOrRemoveBurning()
        {
            var item = Skin(2); var burn = Burn(Actor); Actor.AddPart(new CombatSupplyRejectWetPart());
            string command = Selection(item, Actor); Assert.False(Act(item, command));
            Assert.AreSame(burn, Actor.GetEffect<BurningEffect>()); Assert.False(Actor.HasEffect<WetEffect>()); Assert.AreEqual(2, Units(item));
        }

        [TestCase("empty")] [TestCase("acid")] [TestCase("unrelated")]
        public void InvalidSupplyHasNoDrenchOrSmotherMenu(string invalid)
        {
            Burn(Actor); var item = invalid == "empty" ? Skin(0) : invalid == "acid" ? Flask(2, "acid") : Carry("PaleSalt");
            Assert.False(Offered(item, Actor)); Assert.False(Offered(item, Actor, true));
        }

        [TestCase(false)] [TestCase(true)]
        public void BlockedActorAndDistantTargetCannotUseSupplies(bool clay)
        {
            var item = clay ? Carry("FireClay") : Skin(2); var target = Place("MarlbackScrabbler", 12, 10); Burn(target);
            Assert.False(Offered(item, target, clay)); Assert.True(Zone.MoveEntity(target, 11, 10));
            string command = Selection(item, target, clay); Assert.True(Actor.ApplyEffect(new StunnedEffect(2)));
            Assert.False(Act(item, command)); Assert.False(Offered(item, target, clay)); Assert.True(target.HasEffect<BurningEffect>());
        }

        [Test] public void ClayPreservesExistingWetnessAndDoesNotMakeTheRecipientFireproof()
        {
            var item = Carry("FireClay"); var wet = new WetEffect(.2f); Actor.ApplyEffect(wet); Burn(Actor);
            Assert.True(Act(item, Selection(item, Actor, true))); Assert.AreSame(wet, Actor.GetEffect<WetEffect>()); Assert.AreEqual(.2f, wet.Moisture);
            Burn(Actor); Assert.True(Actor.HasEffect<BurningEffect>());
        }

        [Test] public void DrenchingSavedSuppliesWorksWithoutRebuildingTheirParts()
        {
            Skin(2); var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(Actor); Zone.RemoveEntity(Actor); Actor = copy;
            Assert.True(Zone.AddEntity(Actor, 10, 10)); var item = Pack.Objects.Single(e => e.BlueprintName == "Waterskin");
            Assert.True(Act(item, Selection(item, Actor))); Assert.AreEqual(1, Units(item)); Assert.True(Actor.HasEffect<WetEffect>());
        }
    }

    public sealed class CombatSupplyRejectWetPart : Part
    {
        public override bool HandleEvent(GameEvent e)
            => !(e.ID == "BeforeApplyEffect" && e.GetParameter<Effect>("Effect") is WetEffect);
    }
}
