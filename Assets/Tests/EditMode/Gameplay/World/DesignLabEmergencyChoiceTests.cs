using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabEmergencyChoiceTests : FiftyWorldFixture
    {
        [SetUp] public void Reveal()
        { foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true; }

        [TestCase(false, false, "shock")] [TestCase(true, false, "shock")]
        [TestCase(false, true, "shock")] [TestCase(true, true, "shock")]
        [TestCase(false, false, "cold")] [TestCase(true, false, "cold")]
        [TestCase(false, true, "cold")] [TestCase(true, true, "cold")]
        public void ChosenDousingChangesTheFollowingHazardAndKeepsTheOtherSupply(bool clay, bool friend, string hazard)
        {
            var target = friend ? Place("MarlbackScrabbler") : Actor;
            if (friend) Assert.True(target.GetPart<BrainPart>().SetPartyLeader(Actor));
            var water = Skin(1); var material = Carry("FireClay");
            Assert.True(target.ApplyEffect(new BurningEffect(1)));
            var supply = clay ? material : water;
            string command = Choice(supply, clay ? "SmotherFire|" : "DrenchCreature|",
                a => a.Command.Split('|')[4] == Id(target));
            Assert.True(Act(supply, command));
            Assert.False(target.HasEffect<BurningEffect>());
            Assert.AreEqual(!clay, target.HasEffect<WetEffect>());
            Assert.AreEqual(clay ? 1 : 0, Units(water));
            Assert.AreEqual(clay ? 0 : 1, Count("FireClay"));
            if (hazard == "shock") Assert.True(target.ApplyEffect(new ElectrifiedEffect(1)));
            else Assert.True(target.ApplyEffect(new FrozenEffect(.4f)));
            float observed = hazard == "shock" ? target.GetEffect<ElectrifiedEffect>().Charge : target.GetEffect<FrozenEffect>().Cold;
            Assert.AreEqual(friend ? 25 : 0, target.GetStatValue("ColdResistance", 0));
            // Preregistered ally prediction failed: the real recipient has 25% cold resistance.
            float predicted = hazard == "shock" ? (clay ? 1 : 2)
                : friend ? (clay ? .3f : .45f) : (clay ? .4f : .6f);
            Assert.That(observed, Is.EqualTo(predicted).Within(.0001f));
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(target);
            float saved = hazard == "shock" ? loaded.GetEffect<ElectrifiedEffect>().Charge : loaded.GetEffect<FrozenEffect>().Cold;
            Assert.That(saved, Is.EqualTo(observed));
            var savedActor = PartRoundTripHelper.RoundTripEntityViaTokenGraph(Actor);
            var savedPack = savedActor.GetPart<InventoryPart>();
            Assert.AreEqual(clay ? 1 : 0, savedPack.Objects.Single(e => e.ID == water.ID).GetPart<WaterskinPart>().Charges);
            Assert.AreEqual(!clay, savedPack.Objects.Any(e => e.ID == material.ID));
            TestContext.WriteLine("DL004 treatment=" + (clay ? "clay" : "water") + ";recipient=" + (friend ? "party" : "self")
                + ";hazard=" + hazard + ";predicted=" + predicted + ";observed=" + observed + ";saved=" + saved
                + ";water=" + Units(water) + ";clay=" + Count("FireClay") + ";route=" + command);
        }

        [TestCase("oil")] [TestCase("pitch")]
        public void CleanupAndMedicalSupplyRemainDistinctChoices(string liquid)
        {
            var pith = Carry("PrismreedPith"); var bandage = Carry("KnotflaxBandage");
            Assert.True(Actor.ApplyEffect(new LiquidCoveredEffect(liquid, 20)));
            var burn = new BurningEffect(1); var poison = new PoisonedEffect(4, "1");
            Assert.True(Actor.ApplyEffect(burn)); Assert.True(Actor.ApplyEffect(poison));
            Assert.True(Actions(bandage).Any(a => a.Command.StartsWith("WickBody|", StringComparison.Ordinal)));
            Assert.True(Act(pith, Choice(pith, "WickBody|", a => a.Command.Split('|')[4] == Id(Actor))));
            Assert.False(Actor.HasEffect<LiquidCoveredEffect>()); Assert.AreSame(burn, Actor.GetEffect<BurningEffect>());
            Assert.AreSame(poison, Actor.GetEffect<PoisonedEffect>()); Assert.AreEqual(0, Count("PrismreedPith"));
            Assert.True(Pack.Objects.Contains(bandage));
            TestContext.WriteLine("DL004 cleanup=" + liquid + ";removed=20;pith=0;bandage=1;burning=retained;poison=retained;bandageCleanup=limited-alternative");
        }
    }
}
