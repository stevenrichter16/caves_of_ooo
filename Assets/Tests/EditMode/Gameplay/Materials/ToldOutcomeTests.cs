using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S55: rules that worked without a word now say what happened, once each time and
    /// once in the journal. None of the outcomes tested here is new.</summary>
    public class ToldOutcomeTests : BeastFixture
    {
        static string[] Files(string folder) => Directory.GetFiles(Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/" + folder), "*.json").Select(File.ReadAllText).ToArray();
        [SetUp] public void Rules() { MaterialReactionResolver.InitializeFromJsonSources(Files("MaterialReactions")); GasRegistry.InitializeFromJsonSources(Files("GasDefinitions")); }
        [TearDown] public void NoRules() { MaterialReactionResolver.Initialize(null); GasRegistry.ResetForTests(); }

        void Heat(Entity what, float joules, int turns)
        {
            for (int i = 0; i < turns; i++)
            {
                var heat = GameEvent.New("ApplyHeat"); heat.SetParameter("Joules", (object)joules); heat.SetParameter("Radiant", (object)false);
                heat.SetParameter("Source", (object)Actor); heat.SetParameter("Zone", (object)Zone); what.FireEventAndRelease(heat); MaterialSimSystem.TickMaterialEntities(Zone);
            }
        }
        void Turn(Entity who) { foreach (string id in new[] { "BeginTakeAction", "EndTurn" }) { var e = GameEvent.New(id); e.SetParameter("Zone", (object)Zone); who.FireEventAndRelease(e); } }
        string[] Learnt => WorldLessons.Read(Actor).ToArray();
        string At(int x) => string.Join(",", Zone.GetCell(x, 10).Objects.Select(o => o.BlueprintName));

        [TestCase("RawMeat", "CookedMeat")] [TestCase("Starapple", "RoastedStarapple")]
        public void RawFoodThatCooksInTheHeat_SaysSo(string raw, string cooked)
        {
            var food = Place(raw, 12); string name = food.GetDisplayName(); Heat(food, 300, 6);
            Assert.AreEqual(cooked, At(12)); Assert.AreEqual(1, Log.Count(m => m == "The " + name + " cooks through in the heat.")); Assert.AreEqual(1, Learnt.Count(l => l.StartsWith("Raw food")));
        }
        [TestCase("RawMeat")]
        [TestCase("Starapple")]
        [TestCase("LakePerch")]
        [TestCase("CutlassPerch")]
        [TestCase("Mushroom")]
        [TestCase("Emberwheat")]
        [TestCase("Hearthbulb")]
        public void AHotFlashThatCooksFoodDoesNotTeachHowASustainedFireBurns(string blueprint)
        {
            var food = Place(blueprint, 12);
            Heat(food, FireDose.Ignition, 1);
            Assert.AreEqual(food.GetPart<CookablePart>().Into, At(12));
            Assert.True(Actor.Properties.ContainsKey(WorldLessons.Prefix + "raw-cooks"));
            Assert.False(Actor.Properties.ContainsKey(WorldLessons.Prefix + "dry-feeds-fire"));
            Assert.AreEqual(1, Learnt.Length);
        }

        [TestCase("Bush")]
        [TestCase("Tree")]
        public void FuelThatKeepsBurningCanStillTeachTheFireLessonOnce(string blueprint)
        {
            var wood = Place(blueprint, 12);
            for (int i = 0; i < 4 && !wood.HasEffect<BurningEffect>(); i++)
                Heat(wood, FireDose.Attack, 1);
            Assert.True(wood.HasEffect<BurningEffect>());
            Assert.True(Actor.Properties.ContainsKey(WorldLessons.Prefix + "dry-feeds-fire"));
            Assert.AreEqual(1, Learnt.Length);
            MaterialSimSystem.TickMaterialEntities(Zone);
            Assert.AreEqual(1, Learnt.Length);
        }

        [Test] public void FoodLeftInTheCool_StaysRaw_AndSaysNothing() { Place("RawMeat", 12); for (int i = 0; i < 6; i++) MaterialSimSystem.TickMaterialEntities(Zone); Assert.AreEqual("RawMeat", At(12)); Assert.IsEmpty(Log); Assert.IsEmpty(Learnt); }
        [Test] public void FoodCookingOutOfSight_CooksUnannounced()
        { var food = Place("RawMeat", 12); Zone.GetCell(12, 10).IsVisible = false; Heat(food, 300, 6); Assert.AreEqual("CookedMeat", At(12)); Assert.IsEmpty(Log); Assert.IsEmpty(Learnt); }
        [Test] public void TheSecondMeal_IsToldButNotLearntAgain()
        { Heat(Place("RawMeat", 12), 300, 6); Heat(Place("Starapple", 14), 300, 6); Assert.AreEqual(2, Log.Count(m => m.EndsWith("cooks through in the heat."))); Assert.AreEqual(1, Notes.Count(m => m.Contains("Raw food"))); }
        [Test] public void AnIceWightThatMelts_DoesNotJustVanish()
        {
            var wight = Beast("IceWight", 12); Hale(wight); wight.ApplyEffect(new BurningEffect(2f), Actor, Zone); Turn(wight);
            Assert.AreEqual("WaterPuddle", At(12)); StringAssert.Contains("ice wight melts away to water", Said); Assert.IsTrue(Learnt.Any(l => l.Contains("a thing of ice")));
        }
        [Test] public void FrozenIron_TeachesThatItCracks_AndWarmIronTeachesNothing()
        {
            var sword = Place("LongSword", 16); MaterialSimSystem.TickMaterialEntities(Zone); Assert.IsEmpty(Learnt); int whole = sword.GetStatValue("Hitpoints");
            sword.GetPart<ThermalPart>().Temperature = -30; sword.ApplyEffect(new FrozenEffect(1f), Actor, Zone); MaterialSimSystem.TickMaterialEntities(Zone);
            Assert.Less(sword.GetStatValue("Hitpoints"), whole); Assert.AreEqual(1, Learnt.Count(l => l.Contains("Frozen metal")));
        }
        [Test] public void EveryRuleWithSomethingToSee_HasWords_AndEveryThingReplacedIsNamed()
        {
            // Nothing to see: heat passed along a wire. Never met: no object is made of shell. Told by the ground already: burning oil.
            var silent = new[] { "lightning_plus_conductor", "cold_plus_chitinous", "oil_plus_fire" };
            Assert.GreaterOrEqual(MaterialReactionResolver.All.Count, 12);
            foreach (var rule in MaterialReactionResolver.All)
            {
                Assert.AreEqual(!silent.Contains(rule.ID), !string.IsNullOrEmpty(rule.Lesson) && !string.IsNullOrEmpty(rule.LessonText), rule.ID);
                if (rule.Effects.Any(e => e.Type == "SwapBlueprint")) StringAssert.Contains("{0}", rule.Told, rule.ID);
                foreach (string word in new[] { "you should", "press", "%", "damage" }) StringAssert.DoesNotContain(word, rule.LessonText.ToLowerInvariant(), rule.ID);
            }
            foreach (var same in MaterialReactionResolver.All.Where(r => !string.IsNullOrEmpty(r.Lesson)).GroupBy(r => r.Lesson)) Assert.AreEqual(1, same.Select(r => r.LessonText).Distinct().Count(), same.Key);
        }

        // ---- gas ----
        bool Breathe(Entity who) { var e = GameEvent.New("CheckGasCanAffect"); e.SetParameter("GasType", (object)"Poison"); return who.FireEventAndRelease(e); }
        [Test] public void ACreatureThePoisonCannotTouch_IsNoticedOnce()
        {
            var rotling = Beast("Rotling", 12); Assert.IsFalse(Breathe(rotling)); Assert.IsFalse(Breathe(rotling)); Assert.AreEqual(1, Notes.Length, Said);
            StringAssert.Contains("rotling breathes poison", Notes[0]); StringAssert.Contains("takes no harm", CreatureLessons.Seen(Actor, rotling)); StringAssert.Contains("takes no harm", string.Join("|", Learnt));
        }
        [Test] public void OneItCanTouch_OrOneUnseen_TeachesNothing()
        { Assert.IsTrue(Breathe(Beast("CaveBear", 12))); var rotling = Beast("Rotling", 14); Zone.GetCell(14, 10).IsVisible = false; Assert.IsFalse(Breathe(rotling)); Assert.IsEmpty(Notes); }

        // ---- the fungus on you speaks English ----
        [Test] public void TheFungusOnYou_IsWorded_AndWarnsThatItSpreads()
        {
            Actor.ApplyEffect(new FungalInfectionEffect(), null, Zone); for (int i = 0; i < 130; i++) Turn(Actor);
            StringAssert.Contains("You sprout visible fungal growths, and they shed spores.", Said); StringAssert.Contains("The fungus on you has run its course.", Said); StringAssert.DoesNotContain("You sprouts", Said);
        }
        [Test] public void OnSomeoneElse_TheirNameIsUsed()
        { var bear = Beast("CaveBear", 14); Hale(bear); bear.ApplyEffect(new FungalInfectionEffect(), null, Zone); for (int i = 0; i < 130; i++) Turn(bear); StringAssert.Contains("cave bear sprouts visible fungal growths, and they shed spores.", Said); StringAssert.Contains("The fungus on cave bear has run its course.", Said); }
    }
}
