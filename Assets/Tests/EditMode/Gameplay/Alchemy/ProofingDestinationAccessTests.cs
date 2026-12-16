using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class ProofingDestinationAccessTests : FiftyWorldFixture
    {
        [SetUp] public void SetupPress() { ProofingRegistry.ResetForTests(); }

        InventoryAction[] Rows(Entity reagent) => Actions(reagent).Where(a => a.Name == "PressProofing").ToArray();
        string Destination(Entity reagent, Entity flask) => Rows(reagent)
            .Single(r => !r.IsDisabled && r.Command == "PressProofing|cold|" + Id(flask)).Command;
        Entity[] FilledChoices() => Enumerable.Range(0, 9).Select(n => Flask(n, "cold-proofing")).ToArray();

        [Test]
        public void EveryPressableReagentNamesItsActualFlasksAndKeepsItsRecipe()
        {
            var garden = Flask(0);
            garden.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "Garden water" });
            var spare = Flask(0);
            spare.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.ColorMark, ColorIndex = 4 });
            var first = Flask(0);
            var second = Flask(0);
            int checkedElements = 0;
            foreach (var pair in Factory.Blueprints.Where(pair => pair.Value.Parts.ContainsKey("Reagent")))
            {
                var reagent = Factory.CreateEntity(pair.Key);
                var elements = ProofingRegistry.ElementsOf(reagent);
                if (elements.Count == 0) continue;
                Assert.True(Pack.AddObject(reagent), pair.Key);
                var rows = Rows(reagent);
                Assert.AreEqual(4 * elements.Count, rows.Length, pair.Key);
                foreach (var element in elements)
                {
                    var choices = rows.Where(row => row.RecipeId == "proofing:" + element.Id).ToArray();
                    Assert.AreEqual(4, choices.Length, pair.Key);
                    Assert.AreEqual(4, choices.Select(row => row.Display).Distinct().Count(), pair.Key);
                    Assert.AreEqual(4, choices.Select(row => row.RecipeVariant).Distinct().Count(), pair.Key);
                    foreach (var (flask, name) in new[] { (garden, "[Garden water]"), (spare, "[Cyan mark]"),
                        (first, "liquid flask 1"), (second, "liquid flask 2") })
                    {
                        var row = choices.Single(a => a.Command == "PressProofing|" + element.Id + "|" + Id(flask));
                        StringAssert.Contains(name, row.Display, pair.Key);
                        StringAssert.Contains(flask == first ? "#1" : flask == second ? "#2" : name, row.RecipeVariant, pair.Key);
                        StringAssert.Contains("0→" + ProofingRegistry.Units(reagent, element) + "/12", row.Display);
                    }
                    checkedElements++;
                }
                Assert.True(Pack.RemoveObject(reagent));
            }
            Assert.GreaterOrEqual(checkedElements, 11);
            TestContext.WriteLine("Reagent and element combinations checked: " + checkedElements);
        }

        [Test]
        public void EveryEmptiedCarriedVesselKeepsItsOwnNameAndCapacity()
        {
            var fruit = Carry("EmberFruit");
            Flask(1, "water");
            Skin(0);
            int tested = 0;
            foreach (var pair in Factory.Blueprints.Where(pair => pair.Value.Parts.ContainsKey("LiquidVessel")))
            {
                var bottle = Carry(pair.Key);
                var vessel = bottle.GetPart<LiquidVesselPart>();
                vessel.LiquidId = "";
                vessel.Volume = 0;
                bottle.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "Reserved" });
                var row = Rows(fruit).Single();
                Assert.AreEqual("PressProofing|heat|" + Id(bottle), row.Command, pair.Key);
                StringAssert.Contains(bottle.GetPart<RenderPart>().DisplayName + " [Reserved]", row.Display);
                StringAssert.Contains("0→1/" + vessel.Capacity, row.Display);
                Assert.True(Pack.RemoveObject(bottle));
                tested++;
            }
            Assert.GreaterOrEqual(tested, 5);
        }

        [Test]
        public void MatchingLabelsAndDifferentVolumesStillIdentifyTheChosenVessel()
        {
            var fruit = Carry("EmberFruit");
            var first = Flask(0);
            var second = Flask(0);
            var partFull = Flask(5, "heat-proofing");
            foreach (var flask in new[] { first, second, partFull })
                flask.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "Spare" });
            var rows = Rows(fruit);
            Assert.AreEqual(3, rows.Length);
            Assert.That(rows.Select(row => row.RecipeVariant).Distinct().Count(), Is.EqualTo(3));
            StringAssert.Contains("liquid flask [Spare]", rows.Single(row => row.Command.EndsWith("|" + Id(partFull))).Display);
            var pick = rows.Single(row => row.Display.Contains("liquid flask 2 [Spare]"));
            StringAssert.Contains("#2 ", pick.RecipeVariant);
            StringAssert.Contains("#1 ", rows.Single(row => row.Display.Contains("liquid flask 1 [Spare]")).RecipeVariant);
            StringAssert.Contains("5/12", rows.Single(row => row.Command.EndsWith("|" + Id(partFull))).RecipeVariant);
            Assert.True(Act(fruit, pick.Command));
            Assert.AreEqual(0, Units(first));
            Assert.AreEqual(1, Units(second));
            Assert.AreEqual(5, Units(partFull));
        }

        [Test]
        public void TheOnlyDestinationStaysUnnumberedAndKeepsItsEffectHighlight()
        {
            var fruit = Carry("EmberFruit");
            Flask(1, "water");
            Flask(0);
            var row = Rows(fruit).Single();
            StringAssert.StartsWith("press into liquid flask (", row.Display);
            Assert.True(string.IsNullOrEmpty(row.RecipeVariant));
            Assert.IsNotEmpty(row.RecipeHighlights);
        }

        [TestCase(false)] [TestCase(true)]
        public void EveryEligibleDestinationIsOfferedForEachReagentElement(bool dualElement)
        {
            var reagent = Carry(dualElement ? "GlimmerBrine" : "FrostLichen");
            var flasks = Enumerable.Range(0, 9).Select(_ => Flask(0)).ToArray();
            var rows = Rows(reagent);
            Assert.AreEqual(dualElement ? 18 : 9, rows.Length);
            Assert.AreEqual(rows.Length, rows.Select(r => r.Command).Distinct().Count());
            foreach (var flask in flasks)
                Assert.AreEqual(dualElement ? 2 : 1, rows.Count(r => !r.IsDisabled && r.Command.EndsWith("|" + Id(flask), StringComparison.Ordinal)));
        }

        [Test] public void ASelectedLateEmptyFlaskReceivesOnlyItsPaidUnitsWhilePreferredFullerFlasksStayUnchanged()
        {
            var reagent = Carry("FrostLichen"); var flasks = FilledChoices();
            Assert.True(Act(reagent, Destination(reagent, flasks[0])));
            Assert.False(Pack.Objects.Contains(reagent));
            Assert.AreEqual("cold-proofing", flasks[0].GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(2, Units(flasks[0]));
            for (int i = 1; i < flasks.Length; i++) Assert.AreEqual(i, Units(flasks[i]));
        }

        [TestCase("full")] [TestCase("wrong-liquid")] [TestCase("removed")]
        public void AFormerlyLateDestinationIsRevalidatedBeforeAnyPayment(string fault)
        {
            var reagent = Carry("FrostLichen"); var flasks = FilledChoices();
            string command = Destination(reagent, flasks[0]);
            var vessel = flasks[0].GetPart<LiquidVesselPart>();
            if (fault == "full") { vessel.Volume = 12; vessel.LiquidId = "cold-proofing"; }
            if (fault == "wrong-liquid") { vessel.Volume = 1; vessel.LiquidId = "water"; }
            if (fault == "removed") Assert.True(Pack.RemoveObject(flasks[0]));
            int volume = vessel.Volume; string liquid = vessel.LiquidId;
            Assert.False(Act(reagent, command));
            Assert.True(Pack.Objects.Contains(reagent));
            vessel = flasks[0].GetPart<LiquidVesselPart>();
            Assert.AreEqual(volume, vessel.Volume); Assert.AreEqual(liquid, vessel.LiquidId);
            for (int i = 1; i < flasks.Length; i++) Assert.AreEqual(i, Units(flasks[i]));
        }

        [Test] public void InterruptedLateDestinationRestoresBothReagentAndExactVesselState()
        {
            var reagent = Carry("FrostLichen"); var flasks = FilledChoices();
            string command = Destination(reagent, flasks[0]); FailAfter();
            Assert.False(Act(reagent, command));
            Assert.True(Pack.Objects.Contains(reagent));
            Assert.AreEqual(0, Units(flasks[0]));
            Assert.AreEqual("", flasks[0].GetPart<LiquidVesselPart>().LiquidId);
            for (int i = 1; i < flasks.Length; i++) Assert.AreEqual(i, Units(flasks[i]));
        }

        [Test] public void RemovingTheMenuLimitDoesNotOfferFullMixedMalformedStackedOrUnownedVessels()
        {
            var reagent = Carry("FrostLichen"); Flask(12, "cold-proofing"); Flask(1, "water"); Skin(0);
            var malformed = Flask(0); malformed.GetPart<LiquidVesselPart>().LiquidId = "cold-proofing";
            var unowned = Flask(0); unowned.GetPart<PhysicsPart>().InInventory = new Entity();
            var stacked = Flask(0); var stack = stacked.GetPart<StackerPart>();
            if (stack == null) { stack = new StackerPart(); stacked.AddPart(stack); }
            stack.StackCount = 2;
            var rows = Rows(reagent);
            Assert.AreEqual(1, rows.Length); Assert.True(rows[0].IsDisabled);
            Assert.True(Pack.Objects.Contains(reagent));
        }
    }
}
