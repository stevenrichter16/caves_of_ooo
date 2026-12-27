using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S56: a book can be judged before it is bought or read.</summary>
    public class BookLearningTests : BeastFixture
    {
        [SetUp] public void Skills()
        {
            SkillRegistry.ResetForTests();
            foreach (var file in Directory.GetFiles(Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/Skills"), "*.json")) SkillRegistry.LoadFromJson(File.ReadAllText(file), Path.GetFileName(file));
        }
        [TearDown] public void NoSkills() => SkillRegistry.ResetForTests();
        string Full(Entity book) { if (!Pack.Objects.Contains(book)) Assert.IsTrue(Pack.AddObject(book)); return string.Join("|", ExamineDocumentBuilder.BuildInventory(book, Actor).Sections.Select(s => s.Text)); }
        System.Collections.Generic.List<string> StateLines(Entity book, bool full) { var lines = new System.Collections.Generic.List<string>(); StateReader.Collect(book, full, null, null, Actor, lines); return lines; }

        [Test] public void EveryTeachingBook_NamesItsPower_AndSaysWhatItDoes()
        {
            int books = 0;
            foreach (var name in Factory.Blueprints.Keys.ToList())
            {
                if (!Factory.Blueprints[name].Parts.TryGetValue("Grimoire", out var at) || !at.TryGetValue("SkillClassName", out var taught) || string.IsNullOrEmpty(taught)) continue;
                var book = Factory.CreateEntity(name); Assert.IsTrue(SkillRegistry.TryGetPowerByClass(taught, out var power), name);
                Assert.IsTrue(StateLines(book, false).Any(l => l.StartsWith("Teaches " + power.Name + ".")), name);
                string text = Full(book); StringAssert.Contains("Teaches " + power.Name + ".", text, name); StringAssert.DoesNotContain("Also taught by", text, name);
                StringAssert.Contains(name == "DitchkeepersFootwork" ? "Red marks the target" : power.Description.Substring(0, 30), text, name); books++;
            }
            Assert.GreaterOrEqual(books, 27);
        }
        [Test] public void InAShop_TheBookSaysTheSame()
        { string line = Factory.CreateEntity("KindleGrimoire").GetPart<ExaminablePart>().BuildExamineLine(); StringAssert.Contains("Teaches Kindle.", line); StringAssert.Contains("light dry tinder", line); StringAssert.DoesNotContain("already know", line); }
        [Test] public void InAShop_APowerYouHaveIsMarked_SoItIsNotBoughtTwice()
        { Actor.GetPart<SkillsPart>().AddSkill("Pyromancy_Kindle", source: "test"); StringAssert.Contains("which you already know", Factory.CreateEntity("KindleGrimoire").GetPart<ExaminablePart>().BuildExamineLine()); }
        [Test] public void APowerYouHave_IsMarkedAsKnown()
        {
            var book = Factory.CreateEntity("KindleGrimoire"); StringAssert.DoesNotContain("already know", Full(book)); Assert.IsTrue(Actor.GetPart<SkillsPart>().AddSkill("Pyromancy_Kindle", source: "test"));
            StringAssert.Contains("Teaches Kindle, which you already know.", Full(book)); StringAssert.DoesNotContain("already know", Full(Factory.CreateEntity("QuenchGrimoire")));
        }
        [Test]
        public void KindleAndTheLanternRiteDistinguishTheAttackFromTheWard()
        {
            var spark = Factory.CreateEntity("KindleGrimoire");
            var rite = Factory.CreateEntity("KindleRiteGrimoire");
            var spell = spark.GetPart<GrimoirePart>();
            var ward = rite.GetPart<GrimoirePart>();
            Assert.That(spell.SkillClassName, Is.EqualTo("Pyromancy_Kindle"));
            Assert.That(spell.LearnMessage, Does.Contain("Kindle").And.Not.Contain("rite"));
            Assert.That(spell.AlreadyKnownMessage, Does.Contain("Kindle").And.Not.Contain("rite"));
            Assert.That(ward.KnowledgeProperty, Is.EqualTo("KnowsKindleRite"));
            Assert.That(rite.GetDisplayName(), Does.Contain("Lantern Rite").And.Not.Contain("Kindle"));
            Assert.That(ward.LearnMessage, Does.Contain("Lantern Rite"));
            Assert.That(SettlementRepairDefinitions.GetMethodFailureMessage(RepairMethodId.KindleRite),
                Does.Contain("Lantern Rite"));
            Assert.True(Actor.GetPart<SkillsPart>().AddSkill("Pyromancy_Kindle", source: "test"));
            StringAssert.DoesNotContain("already know", Full(rite));
            StringAssert.Contains("already know", Full(spark));
        }

        [TestCase("PurifyWaterGrimoire", "KnowsPurifyWater")] [TestCase("KindleRiteGrimoire", "KnowsKindleRite")] [TestCase("MendingRiteGrimoire", "KnowsMendingRite")]
        public void AVillageRiteBook_HasWords_AndSaysWhenYouKnowIt(string blueprint, string known)
        {
            var book = Factory.CreateEntity(blueprint); Assert.IsNotEmpty(book.GetPart<ExaminablePart>().Description ?? ""); StringAssert.DoesNotContain("already know", Full(book));
            Actor.Properties[known] = "true"; StringAssert.Contains("You already know what it teaches.", Full(book));
        }
        [TestCase("GrimoireCopy")] [TestCase("RiteGrimoire")] public void ABlankBook_ClaimsNothing(string blueprint) => StringAssert.DoesNotContain("Teaches", Full(Factory.CreateEntity(blueprint)));
        [Test] public void AnUnknownPower_ClaimsNothing() { var book = Factory.CreateEntity("KindleGrimoire"); book.GetPart<GrimoirePart>().SkillClassName = "No_Such"; StringAssert.DoesNotContain("Teaches", Full(book)); }
        [Test] public void LookingAtABook_TeachesNothing() { var book = Factory.CreateEntity("KindleGrimoire"); Full(book); Assert.IsFalse(Actor.GetPart<SkillsPart>().HasSkill("Pyromancy_Kindle")); Assert.IsEmpty(Log); }
    }
}
