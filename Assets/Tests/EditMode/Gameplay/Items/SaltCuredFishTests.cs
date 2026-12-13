using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SaltCuredFishTests : FiftyWorldFixture
    {
        private const string Product = "SaltCuredPerch";

        private Entity Two(string blueprint)
        {
            var item = Carry(blueprint);
            item.GetPart<StackerPart>().StackCount = 2;
            return item;
        }

        [TestCase("LakePerch", "LakePerch")]
        [TestCase("CutlassPerch", "CutlassPerch")]
        [TestCase("LakePerch", "CutlassPerch")]
        public void TwoFreshFishAndOneSaltPackIntoOneLightMeal(string first, string second)
        {
            var fish = first == second ? Two(first) : Carry(first);
            if (first != second) Carry(second);
            var salt = Two("PaleSalt");
            var row = Actions(fish).Single(a => a.RecipeId == "cure:" + Product);
            Assert.That(row.Hint, Does.Contain("pale-salt").And.Not.Contains("(x"));
            Assert.True(Act(fish, row.Command));
            Assert.That(Count(first), Is.Zero);
            Assert.That(Count(second), Is.Zero);
            Assert.That(salt.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            var meal = Pack.Objects.Single(item => item.BlueprintName == Product);
            Assert.That(meal.GetPart<PhysicsPart>().Weight, Is.EqualTo(1));
            Actor.GetStat("Hitpoints").BaseValue = 1;
            Assert.True(Act(meal, "Eat"));
            Assert.That(Actor.GetStatValue("Hitpoints"), Is.InRange(5, 14));
            Assert.That(Count(Product), Is.Zero);
        }

        [TestCase("reserved")] [TestCase("missing")] [TestCase("late-veto")]
        public void LosingEitherIngredientOrTheActionKeepsTheOriginalGoods(string reason)
        {
            var fish = Carry("LakePerch");
            var other = Carry("CutlassPerch");
            var salt = Carry("PaleSalt");
            string quote = Choice(fish, "SaltCure|");
            if (reason == "reserved") other.AddPart(new LocalPorterReservationPart());
            if (reason == "missing") Assert.True(Pack.RemoveObject(salt));
            if (reason == "late-veto") FailAfter();
            Assert.False(Act(fish, quote));
            Assert.True(Pack.Objects.Contains(fish));
            Assert.True(Pack.Objects.Contains(other));
            Assert.AreEqual(reason != "missing", Pack.Objects.Contains(salt));
            Assert.That(Count(Product), Is.Zero);
        }

        [Test]
        public void WhenBothArePossibleTheCommonFishStackLeavesTheBladeFishAlone()
        {
            Carry("CutlassPerch");
            var common = Two("LakePerch");
            Carry("PaleSalt");
            Assert.True(Act(common, Choice(common, "SaltCure|")));
            Assert.That(Count("CutlassPerch"), Is.EqualTo(1));
            Assert.That(Count("LakePerch"), Is.Zero);
        }
    }
}
