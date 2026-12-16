using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests.Gameplay.Items
{
    /// <summary>
    /// TonicExamineService — the "what exactly does this do to its victim"
    /// text behind the inventory Examine popup. The service CONSTRUCTS each
    /// effect through TonicEffectFactory (the real apply path) and reads the
    /// resulting fields, so the description can never drift from what a
    /// drink/shatter actually does — including the coating-fraction clamps
    /// the first live test run surfaced.
    /// </summary>
    public class TonicExamineServiceTests
    {
        private static Entity MakeItem(string name, params Part[] parts)
        {
            var item = new Entity { ID = name, BlueprintName = name };
            item.AddPart(new RenderPart { DisplayName = name });
            foreach (var p in parts)
                item.AddPart(p);
            return item;
        }

        private static CavesOfOoo.Data.EntityFactory AuthoredItems()
        {
            var factory = new CavesOfOoo.Data.EntityFactory();
            factory.LoadBlueprints(System.IO.File.ReadAllText(System.IO.Path.Combine(
                UnityEngine.Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            return factory;
        }

        [TestCase("TonicFlask", "tonic flask")]
        [TestCase("ClayFlask", "clay flask")]
        [TestCase("GreybladderCup", "greybladder cup")]
        [TestCase("WritingInkVial", "writing ink vial")]
        public void BottledHealingShowsWhichEmptyContainerYouKeepOrSpend(string vessel, string name)
        {
            var factory = AuthoredItems();
            var dose = factory.CreateEntity("BrewedTonic");
            var tonic = dose.GetPart<TonicPart>();
            tonic.Healing = "2d4";
            tonic.EmptyVesselBlueprint = vessel;
            var stock = factory.GetBlueprint(vessel);
            var parameters = stock.Parts["LiquidVessel"].ToArray();
            var tags = stock.Tags.ToArray();

            Assert.True(TonicExamineService.TryDescribeDetails(dose, out var text));
            Assert.That(text, Does.Contain("Drink to get an empty " + name + " back."));
            Assert.That(text, Does.Contain("Throwing breaks the container."));
            Assert.That(factory.GetBlueprint(vessel), Is.SameAs(stock));
            CollectionAssert.AreEquivalent(parameters, stock.Parts["LiquidVessel"].ToArray());
            CollectionAssert.AreEquivalent(tags, stock.Tags.ToArray());
        }

        [TestCase("Waterskin")]
        [TestCase("InkVial")]
        [TestCase("UnknownVessel")]
        public void AnUnreturnableVesselIsNotPromisedAsAnEmpty(string vessel)
        {
            var factory = AuthoredItems();
            var dose = factory.CreateEntity("HealingTonic");
            dose.GetPart<TonicPart>().EmptyVesselBlueprint = vessel;
            Assert.True(TonicExamineService.TryDescribeDetails(dose, out var text));
            Assert.That(text, Does.Not.Contain("Drink to get"));
            Assert.That(text, Does.Contain("cannot drink"));
        }

        [TestCase("Coating")]
        [TestCase("Throwable")]
        public void ADrinkableBrewKeepsItsForgeAndThrowUses(string form)
        {
            var dose = AuthoredItems().CreateEntity("BrewedTonic");
            dose.AddPart(new BrewItemPart { Form = form, EffectsRaw = "Burning:2" });
            Assert.True(TonicExamineService.TryDescribeDetails(dose, out var text));
            Assert.That(text, Does.Contain("empty tonic flask").And.Contain("forge").And.Contain("Throwing breaks"));
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void MedicineThatIsAppliedOrEatenDoesNotPromiseAnEmptyBottle(bool drink, bool food)
        {
            var item = AuthoredItems().CreateEntity(food ? "BrewedTonic" : "BurnSalve");
            var tonic = item.GetPart<TonicPart>();
            tonic.Drink = drink;
            tonic.PreparedFood = food;
            tonic.Healing = "1d4";
            Assert.True(TonicExamineService.TryDescribeDetails(item, out var text));
            Assert.That(text, Does.Not.Contain("Drink to get"));
        }

        [Test]
        public void Healing_And_StatBoost_LinesCarryExactValues()
        {
            var item = MakeItem("healing tonic",
                new TonicPart { Healing = "2d4", StatBoost = "Strength:4", Drink = true });

            Assert.IsTrue(TonicExamineService.TryDescribe(item, out string text));
            StringAssert.Contains("2d4", text, "exact healing dice");
            StringAssert.Contains("Strength", text);
            StringAssert.Contains("+4", text, "exact boost amount");
            StringAssert.Contains("healing tonic", text, "names the item");
        }

        [Test]
        public void StatusEffect_LineCarriesConstructedDiceAndDuration()
        {
            var item = MakeItem("poison tonic",
                new TonicPart { Drink = true },
                new StatusTonicPart { EffectName = "Poison", EffectDuration = 7, EffectDamageDice = "1d3" });

            Assert.IsTrue(TonicExamineService.TryDescribe(item, out string text));
            StringAssert.Contains("Poisoned", text);
            StringAssert.Contains("1d3", text, "the dice the constructed effect will roll");
            StringAssert.Contains("7", text, "the constructed duration");
        }

        [Test]
        public void AcidMagnitude_DescribesTheClampedReality_NotTheRawNumber()
        {
            // The whole point of constructing through the factory: a
            // magnitude-3 acid tonic actually applies Corrosion 1.0 (designed
            // clamp) → 5 base damage initially (1 + floor(1.0*4)). The popup must
            // state the real 5, and must NOT claim a "3".
            var item = MakeItem("acid flask",
                new TonicPart(),
                new StatusTonicPart { EffectName = "Acidic", EffectMagnitude = 3f });

            Assert.IsTrue(TonicExamineService.TryDescribe(item, out string text));
            StringAssert.Contains("starts at 5 base damage", text, "damage derived from the CLAMPED corrosion");
            StringAssert.Contains("organic", text);
            StringAssert.Contains("weakens", text);
        }

        [Test]
        public void Brew_MultiEffect_ListsEveryEffect()
        {
            var item = MakeItem("galvanic draught",
                new TonicPart { Drink = true },
                new BrewItemPart { Form = "Tonic", EffectsRaw = "Acidic:2;Electrified:1" });

            Assert.IsTrue(TonicExamineService.TryDescribe(item, out string text));
            StringAssert.Contains("acid", text.ToLowerInvariant());
            StringAssert.Contains("electrified", text.ToLowerInvariant());
        }

        [Test]
        public void CoatingForm_SaysQuench_NotDrink()
        {
            var item = MakeItem("flame coating",
                new BrewItemPart { Form = "Coating", EffectsRaw = "Burning:2" });

            Assert.IsTrue(TonicExamineService.TryDescribe(item, out string text));
            StringAssert.Contains("quench", text.ToLowerInvariant(), "coatings temper blades");
            StringAssert.DoesNotContain("drunk", text.ToLowerInvariant(),
                "a coating is not presented as a drink");
        }

        [Test]
        public void Cure_ListsTheCuredEffect()
        {
            var item = MakeItem("antidote",
                new TonicPart { Drink = true },
                new CureTonicPart { CureEffect = "Poisoned" });

            Assert.IsTrue(TonicExamineService.TryDescribe(item, out string text));
            StringAssert.Contains("Cures", text);
            StringAssert.Contains("Poisoned", text);
        }

        [Test]
        public void ThrowablePayload_MentionsShatter()
        {
            var item = MakeItem("poison tonic",
                new TonicPart { Drink = true },
                new StatusTonicPart { EffectName = "Poison" });

            Assert.IsTrue(TonicExamineService.TryDescribe(item, out string text));
            StringAssert.Contains("shatter", text.ToLowerInvariant(),
                "throwable payloads advertise the shatter delivery");
        }

        [Test]
        public void UnknownEffectName_IsHonestlyLabeled()
        {
            var item = MakeItem("dud vial",
                new TonicPart(),
                new StatusTonicPart { EffectName = "UltraMegaQuantumBurst" });

            Assert.IsTrue(TonicExamineService.TryDescribe(item, out string text));
            StringAssert.Contains("UltraMegaQuantumBurst", text);
            StringAssert.Contains("nothing", text.ToLowerInvariant(),
                "an undispatchable name must not pretend to do something");
        }

        [Test]
        public void PlainItem_NotDescribable()
        {
            // Counter-check: the Examine row only appears for tonic-ish items.
            var rock = MakeItem("plain rock");
            Assert.IsFalse(TonicExamineService.TryDescribe(rock, out _));
            Assert.IsFalse(TonicExamineService.TryDescribe(null, out _));
        }
    }
}
