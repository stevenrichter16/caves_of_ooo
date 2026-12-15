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
