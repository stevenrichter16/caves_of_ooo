using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GrimoireTradeReadoutTests : FiftyWorldFixture
    {
        const string BlankPages = "The pages are blank.";
        Entity merchant;

        [SetUp]
        public void SetUpTrade()
        {
            merchant = new Entity { ID = "bookseller" };
            merchant.AddPart(new InventoryPart());
            Actor.SetIntProperty(TradeSystem.CURRENCY_PROP, 70);
        }

        string InspectStock(Entity book)
        {
            var pack = merchant.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(book));
            int clock = Clock.TickCount;
            long messages = MessageLog.Revision;
            int price = TradeSystem.GetBuyPrice(book, TradeSystem.GetTradePerformance(Actor), merchant, 1);
            string details = InventoryDecisionDetails.Trade(Actor, merchant, book, buying: true, selectedCount: 1);
            Assert.That(details, Does.Contain("Price: " + price + " drams."));
            Assert.AreEqual(70, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(clock, Clock.TickCount);
            Assert.AreEqual(messages, MessageLog.Revision);
            Assert.AreSame(merchant, book.GetPart<PhysicsPart>().InInventory);
            Assert.True(pack.Objects.Contains(book));
            Assert.False(Pack.Objects.Contains(book));
            return details;
        }

        [TestCase("RiteGrimoire", true)]
        [TestCase("GrimoireCopy", true)]
        [TestCase("PurifyWaterGrimoire", false)]
        [TestCase("WardGleamGrimoire", false)]
        public void TradeExamineDescribesThePagesBeforePayment(string blueprint, bool blank)
        {
            var book = Factory.CreateEntity(blueprint);
            var payload = book.GetPart<GrimoirePart>();
            string property = payload.KnowledgeProperty, skill = payload.SkillClassName;
            string details = InspectStock(book);
            Assert.AreEqual(blank, details.Contains(BlankPages));
            if (!string.IsNullOrEmpty(property))
            {
                Assert.That(details, Does.Not.Contain(property));
                Assert.False(Actor.Properties.ContainsKey(property));
            }
            if (!string.IsNullOrEmpty(skill))
            {
                Assert.That(details, Does.Not.Contain(skill));
                Assert.False(Actor.GetPart<CavesOfOoo.Skills.SkillsPart>().HasSkill(skill));
            }
        }

        [Test]
        public void ExistingInscribedCopyUsesItsSavedPagesInTradeAndPackExamine()
        {
            var source = Factory.CreateEntity("GrimoireCopy");
            source.GetPart<GrimoirePart>().KnowledgeProperty = "CopiedLesson";
            var book = PartRoundTripHelper.RoundTripEntityViaTokenGraph(source);
            Assert.That(InspectStock(book), Does.Not.Contain(BlankPages).And.Not.Contain("CopiedLesson"));
            Assert.False(Actor.Properties.ContainsKey("CopiedLesson"));

            var payload = book.GetPart<GrimoirePart>();
            payload.KnowledgeProperty = "";
            var full = ExamineDocumentBuilder.BuildInventory(book, merchant);
            Assert.NotNull(full);
            Assert.True(full.Sections.Any(section => section.Text.Contains(BlankPages)));
            payload.SkillClassName = "Acrobatics_Vault";
            Assert.That(InventoryDecisionDetails.Trade(Actor, merchant, book, buying: true), Does.Not.Contain(BlankPages));
            Assert.False(ExamineDocumentBuilder.BuildInventory(book, merchant).Sections.Any(section => section.Text.Contains(BlankPages)));
        }

        [TestCase("document")]
        [TestCase("recipe list")]
        [TestCase("all recipes")]
        public void OtherWritingPreventsABlankPageClaim(string writing)
        {
            var book = Factory.CreateEntity("GrimoireCopy");
            if (writing == "document")
                book.AddPart(new ReadableDocumentPart { DocumentId = "codex-01" });
            else
                book.AddPart(new RecipeBookPart { TeachAll = writing == "all recipes", RecipeIds = writing == "recipe list" ? "bandage" : "" });
            string details = InspectStock(book);
            Assert.That(details, Does.Not.Contain(BlankPages));
            Assert.That(details, Does.Not.Contain("codex-01"));
        }
    }
}
