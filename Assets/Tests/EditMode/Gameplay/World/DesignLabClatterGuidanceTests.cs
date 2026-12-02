using System.Collections.Generic;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabClatterGuidanceTests : FiftyWorldFixture
    {
        [SetUp] public void RevealRoute()
        {
            for (int y = 0; y < Zone.Height; y++) for (int x = 0; x < Zone.Width; x++)
            { Zone.GetCell(x, y).IsVisible = true; Zone.GetCell(x, y).Explored = true; }
        }
        string Preview(Entity item) => ThrowPreview.Build(Zone, Actor, item, ThrowIntent.Ground(14, 10), 6, false, false).Description;

        [TestCase("Dagger")] [TestCase("Bone")]
        public void OrdinaryThrowPreviewExplainsDiversionAndRecoveryWithoutCraftingRequirements(string blueprint)
        {
            var item = Carry(blueprint); string text = Preview(item);
            StringAssert.Contains("Clatter:", text); StringAssert.Contains("idle sound-hunters", text);
            StringAssert.Contains("Audible prey takes priority", text); StringAssert.Contains("Recover", text);
            StringAssert.Contains("1 action", text); StringAssert.DoesNotContain("cutting", text);
            Assert.Contains(item, Pack.Objects); Assert.AreEqual(0, Clock.TickCount);
        }
        [Test] public void HiddenHunterDoesNotChangeTheHintOrRevealItsPresence()
        {
            var item = Carry("Dagger"); string before = Preview(item);
            var hunter = Place("PaleStalker", 15, 13); Zone.GetEntityCell(hunter).IsVisible = false;
            Assert.AreEqual(before, Preview(item)); StringAssert.DoesNotContain("pale stalker", Preview(item));
        }
        [Test] public void UnknownLandingIsConditionalAndDoesNotClaimAResponse()
        {
            var item = Carry("Dagger"); Zone.GetCell(12, 10).IsVisible = false; Zone.GetCell(12, 10).Explored = false;
            string text = Preview(item); StringAssert.Contains("uncertain", text);
            StringAssert.Contains("can draw", text); StringAssert.DoesNotContain("will draw", text);
        }
        [Test] public void LegacyCapabilityGetsTheSamePreviewWithoutAttachingAPart()
        {
            var item = Carry("Dagger"); item.RemovePart(item.GetPart<ClatteringPart>());
            StringAssert.Contains("Clatter:", Preview(item)); Assert.False(item.HasPart<ClatteringPart>());
        }
        [TestCase("soft")] [TestCase("disabled")] [TestCase("duplicate")]
        [TestCase("payload")] [TestCase("grenade")] [TestCase("empty")]
        public void UnsupportedLiveItemDoesNotAdvertiseADiversion(string condition)
        {
            var item = Carry(condition == "soft" ? "KnotflaxBandage" : "Dagger");
            if (condition == "disabled") item.GetPart<ClatteringPart>().Enabled = false;
            if (condition == "duplicate") item.AddPart(new ClatteringPart());
            if (condition == "payload") item.AddPart(new TonicPart { Healing = "1d1" });
            if (condition == "grenade") item.AddPart(new GasGrenadePart());
            if (condition == "empty")
            {
                var stack = item.GetPart<StackerPart>(); Assert.NotNull(stack);
                stack.StackCount = 0;
            }
            StringAssert.DoesNotContain("Clatter:", Preview(item));
            if (item.GetPart<ClatteringPart>() is ClatteringPart clatter)
            {
                var guide = new UseGuide();
                clatter.DescribeUse(new DescribeContext { Owner = item }, guide);
                Assert.False(guide.HasContent, "the full reader must agree with the preview about live payload conflicts");
            }
        }
        [Test] public void ItemUseChoiceIsIndependentOfItsCuttingInstructions()
        {
            var item = Carry("Dagger"); var guide = new UseGuide();
            item.GetPart<ClatteringPart>().DescribeUse(new DescribeContext { Owner = item, Viewer = Actor, Zone = Zone }, guide);
            Assert.IsEmpty(guide.How); Assert.AreEqual(1, guide.Choices.Count);
            StringAssert.StartsWith("Throwing:", guide.Choices[0]);
            StringAssert.Contains("No crafting materials", guide.Choices[0]);
        }
        [Test] public void StaticBandageFlavorDoesNotOverrideLiveCapacityOrDisabledUse()
        {
            var item = Carry("KnotflaxBandage"); string flavor = item.GetPart<ExaminablePart>().GetDescriptionText();
            StringAssert.DoesNotContain("12", flavor); StringAssert.DoesNotContain("wick", flavor);
        }
        const string LegacyBandageFlavor = "Bind an ordinary bleed, or sacrifice the dressing to wick 12 units of oil, pitch, honey or bog mire from a body. Either use spends it. No healing, poison cure or lasting protection.";
        [TestCase(5)] [TestCase(0)]
        public void LegacySavedFlavorIsReadWithoutRewritingTheItemAndLiveCapacityRemainsAuthoritative(int capacity)
        {
            var item = Carry("KnotflaxBandage"); item.GetPart<BodyAbsorbentPart>().Capacity = capacity;
            var examine = item.GetPart<ExaminablePart>(); examine.Text = LegacyBandageFlavor;
            StringAssert.DoesNotContain("12", examine.GetDescriptionText());
            Assert.AreEqual(LegacyBandageFlavor, examine.Text, "reading does not migrate saved identity");
            string use = ItemTacticalUseDescription.Describe(item);
            if (capacity > 0) StringAssert.Contains("up to 5 units", use);
            else StringAssert.DoesNotContain("wick", use);
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(item);
            Assert.AreEqual(capacity, restored.GetPart<BodyAbsorbentPart>().Capacity);
            StringAssert.DoesNotContain("12", restored.GetPart<ExaminablePart>().GetDescriptionText());
        }
        [Test] public void CustomBandageFlavorAndOtherBlueprintsAreNotRewritten()
        {
            var bandage = Carry("KnotflaxBandage"); var examine = bandage.GetPart<ExaminablePart>();
            examine.Text = "A dressing marked for the northward journey.";
            Assert.AreEqual(examine.Text, examine.GetDescriptionText());
            var other = Carry("Bone"); other.GetPart<ExaminablePart>().Text = LegacyBandageFlavor;
            Assert.AreEqual(LegacyBandageFlavor, other.GetPart<ExaminablePart>().GetDescriptionText());
        }
    }
}
