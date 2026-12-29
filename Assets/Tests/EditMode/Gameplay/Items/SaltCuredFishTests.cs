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

        private Entity Mark(Entity item, string name)
        {
            item.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = name, ColorIndex = 2 });
            return item;
        }

        [TestCase("LakePerch", "LakePerch")]
        [TestCase("CutlassPerch", "CutlassPerch")]
        [TestCase("CutlassPerch", "LakePerch")]
        public void StartFromTheExactSaltWithoutAddingAnyRecipeRows(string first, string second)
        {
            var keep = Mark(Carry("PaleSalt"), "Trade");
            var salt = Mark(Carry("PaleSalt"), "Lunch");
            var fish = first == second ? Two(first) : Carry(first);
            if (first != second) Carry(second);
            var row = Actions(salt).Single(a => a.Name == "SaltCure");
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(row.RecipeId, Is.Null.Or.Empty);
            Assert.That(row.Hint, Does.Contain("Lunch").And.Not.Contain("Trade"));
            Assert.That(Actions(fish).Count(a => a.RecipeId == "cure:" + Product), Is.EqualTo(1));
            Assert.False(Act(keep, row.Command));
            Assert.True(Act(salt, row.Command));
            Assert.True(Pack.Objects.Contains(keep));
            Assert.False(Pack.Objects.Contains(salt));
            Assert.AreEqual(0, Count(first) + Count(second));
            Assert.AreEqual(1, Count(Product));
            Assert.False(Act(keep, row.Command));
        }

        [Test]
        public void QuoteEachSpeciesPairOnceAndShowBothMarkedStacks()
        {
            var salt = Carry("PaleSalt");
            var rare = Two("CutlassPerch");
            Mark(Carry("LakePerch"), "Trap");
            Mark(Carry("LakePerch"), "Pond");
            var rows = Actions(salt).Where(a => a.Name == "SaltCure").ToArray();
            Assert.AreEqual(3, rows.Length);
            Assert.That(rows[0].Hint, Does.Contain("Trap").And.Contain("Pond").And.Not.Contain("cutlass"));
            Assert.That(rows.Select(a => a.Display).Distinct().Count(), Is.EqualTo(3));
            Assert.True(Act(salt, rows[0].Command));
            Assert.AreEqual(2, rare.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, Count(Product));
        }

        [TestCase("removed")] [TestCase("reserved")] [TestCase("salt")] [TestCase("smaller")] [TestCase("veto")]
        public void CureFromSaltNeverReplacesTheQuotedInputsOrPartiallyPays(string change)
        {
            var salt = Mark(Carry("PaleSalt"), "Use");
            var fish = Two("LakePerch");
            var quote = Actions(salt).Single(a => a.Name == "SaltCure").Command;
            var spare = Two("CutlassPerch");
            var spareSalt = Mark(Carry("PaleSalt"), "Spare");
            if (change == "removed") Assert.True(Pack.RemoveObject(fish));
            if (change == "reserved") fish.AddPart(new LocalPorterReservationPart());
            if (change == "salt") salt.AddPart(new LocalPorterReservationPart());
            if (change == "smaller") fish.GetPart<StackerPart>().StackCount = 1;
            if (change == "veto") FailAfter();
            Assert.False(Act(salt, quote));
            Assert.That(Count(Product), Is.Zero);
            Assert.True(Pack.Objects.Contains(salt) && Pack.Objects.Contains(spareSalt) && Pack.Objects.Contains(spare));
            Assert.AreEqual(change != "removed", Pack.Objects.Contains(fish));
            Assert.AreEqual(change == "smaller" ? 1 : 2, fish.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, Count("CutlassPerch"));
        }

        private sealed class ChangeAtPayment : Part
        {
            public Entity Ingredient;
            public bool Freeze;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "AfterInventoryAction") return true;
                if (Freeze) Ingredient.ApplyEffect(new FrozenEffect(1));
                else Ingredient.AddPart(new LocalPorterReservationPart());
                return true;
            }
        }

        [TestCase(true, "first")] [TestCase(true, "second")] [TestCase(true, "salt")]
        [TestCase(false, "first")] [TestCase(false, "second")] [TestCase(false, "salt")]
        public void NewlyFrozenOrPromisedFoodIsNotPaidEvenDuringTheAction(bool freeze, string which)
        {
            var fish = Carry("LakePerch");
            var other = Carry("CutlassPerch");
            var salt = Two("PaleSalt");
            var changed = which == "first" ? fish : which == "second" ? other : salt;
            // Plain dry goods cannot freeze. Exercise a wet ingredient through the normal material gate.
            if (freeze) changed.Tags["Wet"] = "";
            var source = freeze ? salt : fish;
            var quote = Actions(source).Single(a => a.Name == "SaltCure");
            Actor.AddPart(new ChangeAtPayment { Ingredient = changed, Freeze = freeze });
            Assert.False(Act(source, quote.Command));
            Assert.True(Pack.Objects.Contains(fish) && Pack.Objects.Contains(other) && Pack.Objects.Contains(salt));
            Assert.AreEqual(2, Count("PaleSalt"));
            Assert.AreEqual(0, Count(Product));
            Assert.True(freeze ? changed.HasEffect<FrozenEffect>() : changed.HasPart<LocalPorterReservationPart>());
        }

        [Test]
        public void OnlyTheTwoFreshSpeciesQualifyAndOnlyUnclaimedSaltCanBeUsed()
        {
            var kinds = Factory.Blueprints.Where(pair => pair.Value.Tags.TryGetValue("CuresTo", out var target)
                && target == Product).Select(pair => pair.Key);
            Assert.That(kinds, Is.EquivalentTo(new[] { "LakePerch", "CutlassPerch" }));
            var salt = Carry("PaleSalt");
            Carry("RoastedLakePerch");
            Carry("RoastedCutlassPerch");
            Carry(Product);
            Assert.That(Actions(salt).Single(a => a.Name == "SaltCure").DisabledReason, Does.Contain("2 fresh perch"));
            salt.AddPart(new LocalPorterReservationPart());
            var fish = Two("LakePerch");
            Assert.False(Actions(salt).Any(a => a.Name == "SaltCure"));
            Assert.That(Actions(fish).Single(a => a.Name == "SaltCure").DisabledReason, Does.Contain("1 pale-salt"));
        }

        [Test]
        public void AnUnsaltedPairSuggestsTwoSourcesBeforeLeavingTheBank()
        {
            var lake = Carry("LakePerch");
            string Need() => Actions(lake).Single(a => a.Name == "SaltCure").DisabledReason;
            Assert.That(Need(), Does.Not.Contain("Wellmeet"));
            Carry("CutlassPerch");
            Assert.That(Need(), Does.Contain("1 pale-salt").And.Contain("Wellmeet").And.Contain("ore caches"));
            Carry("PaleSalt");
            Assert.False(Actions(lake).Single(a => a.Name == "SaltCure").IsDisabled);
        }

        [Test]
        public void NameOnlyTheActualShortageAndDoNotAcceptGlacierSalt()
        {
            var ice = Carry("GlacierSalt");
            var fish = Two("LakePerch");
            Assert.False(Actions(ice).Any(a => a.Name == "SaltCure"));
            var missing = Actions(fish).Single(a => a.Name == "SaltCure");
            Assert.That(missing.DisabledReason, Does.Contain("1 pale-salt").And.Not.Contains("perch"));
            fish.GetPart<StackerPart>().StackCount = 1;
            var salt = Carry("PaleSalt");
            var other = Carry("CutlassPerch");
            other.AddPart(new LocalPorterReservationPart());
            foreach (var from in new[] { salt, fish })
                Assert.That(Actions(from).Single(a => a.Name == "SaltCure").DisabledReason,
                    Does.Contain("1 more fresh perch").And.Not.Contain("pale-salt"));
            fish.AddPart(new LocalPorterReservationPart());
            Assert.That(Actions(salt).Single(a => a.Name == "SaltCure").DisabledReason, Does.Contain("2 fresh perch"));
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
