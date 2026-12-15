using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CarriedFlaskDrinkingTests : FiftyWorldFixture
    {
        private const string Drink = "DrinkFlaskWater";
        private static readonly string[] MeasuredShells =
        {
            "LiquidFlask", "ClayFlask", "TonicFlask", "GreybladderCup", "WritingInkVial"
        };

        [Test]
        public void AuthoredMeasuredWaterHoldersMatchTheMenuCases()
        {
            bool HasMeasuredVessel(CavesOfOoo.Data.Blueprint definition)
            {
                for (var current = definition; current != null; current = current.Parent)
                    if (current.Parts.ContainsKey("LiquidVessel")) return true;
                return false;
            }
            var blueprints = Factory.Blueprints.Values.Where(HasMeasuredVessel).Select(definition => definition.Name);
            CollectionAssert.AreEquivalent(MeasuredShells, blueprints);
        }

        [TestCase("LiquidFlask")]
        [TestCase("ClayFlask")]
        [TestCase("TonicFlask")]
        [TestCase("GreybladderCup")]
        [TestCase("WritingInkVial")]
        public void EachMeasuredShellCanBeFilledAndDrunkWithoutConsumingTheShell(string blueprint)
        {
            var item = Carry(blueprint);
            var vessel = item.GetPart<LiquidVesselPart>();
            if (blueprint == "WritingInkVial")
            {
                Assert.AreEqual("iron-gall-ink", vessel.LiquidId);
                Assert.False(Actions(item).Any(IsDrinkRow));
                Assert.True(Act(item, Pour(item, false, 10, 11)), "empty the original ink before drawing clean water");
            }
            Assert.AreEqual(0, vessel.Volume);
            Assert.False(Actions(item).Any(IsDrinkRow));
            var source = Pool(1);
            var at = Zone.GetEntityCell(source);
            at.Explored = at.IsVisible = true;
            Assert.True(Act(item, Choice(item, "FillLiquidVessel|")));
            Assert.AreEqual((1, "water"), (vessel.Volume, vessel.LiquidId));
            Assert.AreEqual(0, source.GetPart<LiquidPoolPart>().Volume);
            Assert.True(Actor.ApplyEffect(new ParchedEffect { Stacks = 2 }));
            var row = Offer(item);
            Assert.AreEqual(Drink, row.Command);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.That(row.Display, Does.Contain("drink water").IgnoreCase);
            Assert.That(row.Display, Does.Contain($"1/{vessel.Capacity}"));
            string id = item.ID;
            int hp = Actor.GetStatValue("Hitpoints"), weight = Pack.GetCarriedWeight();
            int shellCount = Pack.Objects.Count;

            Assert.True(Act(item, row.Command));
            Assert.AreEqual((0, ""), (vessel.Volume, vessel.LiquidId));
            Assert.AreSame(vessel, item.GetPart<LiquidVesselPart>());
            Assert.AreEqual(id, item.ID);
            Assert.AreSame(item, Pack.Objects.Single(entry => entry.ID == id));
            Assert.AreEqual(shellCount, Pack.Objects.Count);
            Assert.AreEqual(weight, Pack.GetCarriedWeight());
            Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
            AssertDebt(1);
            Assert.False(Actions(item).Any(IsDrinkRow));
            Assert.False(Act(item, row.Command));
            AssertDebt(1);
        }

        [TestCase(2, "oil", 12)]
        [TestCase(2, "brine", 12)]
        [TestCase(2, "acid", 12)]
        [TestCase(2, "iron-gall-ink", 12)]
        [TestCase(2, "bog-mire", 12)]
        [TestCase(2, "water;oil", 12)]
        [TestCase(2, "", 12)]
        [TestCase(0, "water", 12)]
        [TestCase(-1, "water", 12)]
        [TestCase(13, "water", 12)]
        [TestCase(1, "water", 0)]
        public void NonwaterOrInvalidContentsCannotAuthorizeDrinking(int volume, string kind, int capacity)
        {
            var flask = Flask();
            var vessel = flask.GetPart<LiquidVesselPart>();
            vessel.Volume = volume;
            vessel.LiquidId = kind;
            vessel.Capacity = capacity;
            Assert.True(Actor.ApplyEffect(new ParchedEffect()));
            Assert.False(Actions(flask).Any(action => IsDrinkRow(action) && !action.IsDisabled));
            Assert.False(Act(flask, Drink));
            Assert.AreEqual((volume, kind, capacity), (vessel.Volume, vessel.LiquidId, vessel.Capacity));
            AssertDebt(1);
        }

        [TestCase("pour and replace")]
        [TestCase("set down")]
        [TestCase("stored")]
        [TestCase("reserved")]
        public void APreviouslyOfferedDrinkRechecksTheExactCarriedWaterSource(string change)
        {
            var item = Flask(2);
            var vessel = item.GetPart<LiquidVesselPart>();
            Assert.True(Actor.ApplyEffect(new ParchedEffect()));
            var row = Offer(item);
            switch (change)
            {
                case "pour and replace":
                    Assert.True(Act(item, Pour(item, false, 10, 11)));
                    var source = Pool(2, "oil");
                    Zone.GetEntityCell(source).IsVisible = Zone.GetEntityCell(source).Explored = true;
                    Assert.True(Act(item, Choice(item, "FillLiquidVessel|")));
                    break;
                case "set down": Assert.True(InventorySystem.Drop(Actor, item, Zone)); break;
                case "stored":
                    var bag = Carry("FieldSatchel");
                    Assert.True(CarriedStorage.TryDeposit(Actor, bag, item, Zone, out string reason), reason);
                    break;
                case "reserved": item.AddPart(new LocalPorterReservationPart()); break;
            }

            Assert.False(Actions(item).Any(action => IsDrinkRow(action) && !action.IsDisabled));
            Assert.False(Act(item, row.Command));
            Assert.AreEqual((2, change == "pour and replace" ? "oil" : "water"), (vessel.Volume, vessel.LiquidId));
            AssertDebt(1);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OilAddedByTheFinalReliefCallbackSurvivesWithoutARefillOrFreeRelief(bool veto)
        {
            var flask = Flask(1);
            var vessel = flask.GetPart<LiquidVesselPart>();
            var thirst = new ParchedEffect();
            Assert.True(Actor.ApplyEffect(thirst));
            var row = Offer(flask);
            bool changed = false;
            int hp = Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (changed || e.ID != "EffectRemoved" || e.GetParameter<Effect>("Effect") != thirst) return;
                changed = true;
                vessel.LiquidId = "oil";
                vessel.Volume = 2;
                Actor.GetStat("Hitpoints").BaseValue -= 2;
                if (veto) throw new InvalidOperationException("independent liquid and injury");
            } });

            Assert.False(Act(flask, row.Command));
            Assert.True(changed);
            Assert.AreEqual((2, "oil"), (vessel.Volume, vessel.LiquidId));
            Assert.AreSame(vessel, flask.GetPart<LiquidVesselPart>());
            Assert.AreEqual(hp - 2, Actor.GetStatValue("Hitpoints"));
            AssertDebt(1);
        }

        [Test]
        public void LateAdditionalWaterAndVetoPreserveTheIndependentGainAndRestoreTheOwnDebit()
        {
            var flask = Flask(3);
            var vessel = flask.GetPart<LiquidVesselPart>();
            Assert.True(Actor.ApplyEffect(new ParchedEffect { Stacks = 2 }));
            var row = Offer(flask);
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (e.ID != "AfterInventoryAction") return;
                vessel.Volume++;
                throw new InvalidOperationException("independent added water");
            } });

            Assert.False(Act(flask, row.Command));
            Assert.AreEqual((4, "water"), (vessel.Volume, vessel.LiquidId));
            AssertDebt(2);
        }

        [Test]
        public void AStackMustBeSeparatedBeforeOnlyOnePhysicalFlaskCanChangeContents()
        {
            var flask = Flask(2);
            var stack = flask.GetPart<StackerPart>();
            if (stack == null) flask.AddPart(stack = new StackerPart());
            stack.StackCount = 3;
            Assert.True(Actor.ApplyEffect(new ParchedEffect()));
            var row = Actions(flask).Single(IsDrinkRow);
            Assert.True(row.IsDisabled);
            Assert.That(row.Display + " " + row.Hint + " " + row.DisabledReason, Does.Contain("Separate one").IgnoreCase);
            Assert.False(Act(flask, Drink));
            Assert.AreEqual(3, stack.StackCount);
            Assert.AreEqual(2, Units(flask));
            AssertDebt(1);

            var split = new SeparateOneCommand(flask);
            Assert.True(InventorySystem.ExecuteCommand(split, Actor, Zone).Success);
            var exact = split.SeparatedItem;
            Assert.NotNull(exact);
            Assert.AreNotEqual(flask.ID, exact.ID);
            Assert.AreEqual(2, Units(exact));
            Assert.AreEqual(2, stack.StackCount);
            Assert.True(Act(exact, Offer(exact).Command));
            Assert.AreEqual(1, Units(exact));
            Assert.AreEqual(2, Units(flask));
            Assert.AreEqual("water", flask.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(2, stack.StackCount);
            AssertDebt(0);
        }

        [Test]
        public void TransferringIntoAFlaskOrWaterskinKeepsBothDrinksAndTheirReliefEquivalent()
        {
            var skin = Skin(2);
            var flask = Flask(0);
            Assert.True(Actor.ApplyEffect(new ParchedEffect { Stacks = 2 }));
            Assert.True(Act(skin, Choice(skin, "TransferWater|")));
            Assert.AreEqual(0, Units(skin));
            Assert.AreEqual(2, Units(flask));
            Assert.True(Act(flask, Offer(flask).Command));
            Assert.AreEqual(1, Units(flask));
            AssertDebt(1);
            Assert.True(Act(flask, Choice(flask, "TransferWater|")));
            Assert.AreEqual((0, ""), (Units(flask), flask.GetPart<LiquidVesselPart>().LiquidId));
            Assert.AreEqual(1, Units(skin));
            Assert.True(Act(skin, "DrinkWaterskin"));
            Assert.AreEqual(0, Units(skin));
            AssertDebt(0);
        }

        private static bool IsDrinkRow(InventoryAction row) => row.Name == "DrinkWater" || row.Command == Drink;

        private InventoryAction Offer(Entity item) => Actions(item).Single(action => IsDrinkRow(action) && !action.IsDisabled);

        private void AssertDebt(int expected)
        {
            Assert.AreEqual(expected, Actor.GetEffect<ParchedEffect>()?.Stacks ?? 0);
            Assert.AreEqual(expected, Actor.GetStat("Strength").Penalty);
            Assert.AreEqual(expected, Actor.GetStat("Agility").Penalty);
        }
    }
}
