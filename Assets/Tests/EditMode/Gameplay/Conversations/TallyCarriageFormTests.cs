using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class TallyCarriageFormTests
    {
        const string Show = "Show the scribe my copy of the standard carriage form.";
        const string Ask = "What was scraped out of clause eight?";
        const string Rate = "Where can I get a rate for a parcel?";
        const string Refer = "Who in Tally can look at this carriage form?";
        EntityFactory factory;
        OverworldZoneManager manager;
        Zone town, previous;
        Entity player, scribe, form;

        [OneTimeSetUp] public void Load()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            ConversationLoader.LoadAll();
        }

        [SetUp] public void Arrive()
        {
            previous = SettlementRuntime.ActiveZone;
            manager = OverworldZoneManager.CreateDetached(factory, 137);
            town = new Zone(TallyCompositionPlan.ZoneID);
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            player = factory.CreateEntity("Player");
            scribe = factory.CreateEntity("Scribe");
            scribe.Properties["SettlementId"] = town.ZoneID;
            scribe.SetTag("Faction", "SaccharineConcord");
            form = factory.CreateEntity("Codex06");
            Assert.True(player.GetPart<InventoryPart>().AddObject(form));
            Assert.True(town.AddEntity(player, 10, 10));
            Assert.True(town.AddEntity(scribe, 11, 10));
            Chat();
        }

        [TearDown] public void Leave()
        {
            ConversationManager.EndConversation();
            SettlementRuntime.ActiveZone = previous;
        }

        void Chat() => Assert.True(ConversationManager.StartConversation(scribe, player));
        int Index(string label) => ConversationManager.VisibleChoices.ToList().FindIndex(row => row.Text == label);
        void Choose(string label)
        {
            int index = Index(label);
            Assert.GreaterOrEqual(index, 0, label);
            Assert.True(ConversationManager.SelectChoice(index));
        }

        [TestCase(true)] [TestCase(false)]
        public void ReaderCanAskAboutTheErasureOrGoStraightToParcelDirections(bool ask)
        {
            int money = TradeSystem.GetDrams(player), graphs = manager.CachedZoneCount;
            var inventory = player.GetPart<InventoryPart>();
            if (!ask) Assert.True(inventory.AddObject(factory.CreateEntity("Codex06")));
            int copies = ask ? 1 : 2;
            Assert.AreEqual(copies, form.GetPart<StackerPart>().StackCount);
            var original = inventory.Objects.ToArray();
            Assert.GreaterOrEqual(Index("Any reports from the wilderness?"), 0);
            Assert.GreaterOrEqual(Index("What exactly do you do?"), 0);
            Choose(Show);
            Assert.That(ConversationManager.CurrentText, Does.Contain("signature line is still blank").And.Not.Contain("The rate is the rate"));
            Assert.GreaterOrEqual(Index(Ask), 0);
            if (ask)
            {
                Choose(Ask);
                StringAssert.Contains("The rate is the rate.", ConversationManager.CurrentText);
            }
            Choose(Rate);
            Assert.That(ConversationManager.CurrentText, Does.Contain("Cinderhold (world map 6,6)").And.Contain("the factor")
                .And.Contain("the Last Counter (world map 18,18)").And.Contain("the envoy"));
            Choose("Put the form away.");
            Assert.GreaterOrEqual(Index(Show), 0);
            Choose(Show);
            Assert.False(ConversationManager.SelectChoice(Index("Farewell.")));
            Assert.False(ConversationManager.IsActive);
            Assert.AreEqual(money, TradeSystem.GetDrams(player));
            CollectionAssert.AreEqual(original, inventory.Objects);
            Assert.AreEqual(copies, form.GetPart<StackerPart>().StackCount);
            Assert.AreSame(player, form.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(player.GetPart<ConcordCarriagePart>());
            Assert.AreEqual(graphs, manager.CachedZoneCount);
        }

        [TestCase("ground")] [TestCase("other-owner")] [TestCase("different-copy")]
        [TestCase("different-document")] [TestCase("duplicate-id")]
        public void SelectingTheShownCopyRechecksItsIdentityAndPossession(string change)
        {
            Choose(Show);
            int ask = Index(Ask);
            Assert.GreaterOrEqual(ask, 0);
            var pack = player.GetPart<InventoryPart>();
            if (change == "ground" || change == "different-copy")
            {
                Assert.True(pack.RemoveObject(form));
                Assert.True(town.AddEntity(form, 10, 10));
                if (change == "different-copy") Assert.True(pack.AddObject(factory.CreateEntity("Codex06")));
            }
            if (change == "other-owner") form.GetPart<PhysicsPart>().InInventory = scribe;
            if (change == "different-document") form.GetPart<ReadableDocumentPart>().DocumentId = "codex-05";
            if (change == "duplicate-id")
            {
                var duplicate = factory.CreateEntity("Codex05");
                Assert.True(pack.AddObject(duplicate));
                duplicate.ID = form.ID;
            }
            var page = ConversationManager.CurrentNode;
            Assert.True(ConversationManager.SelectChoice(ask));
            Assert.AreSame(page, ConversationManager.CurrentNode);
            Assert.AreEqual(-1, Index(Ask));
            Choose("Put the form away.");
            Assert.AreEqual(change == "different-copy", Index(Show) >= 0);
        }

        [TestCase("foreign-home")] [TestCase("foreign-faction")] [TestCase("foreign-office")]
        [TestCase("distant")] [TestCase("dead")] [TestCase("different-active-town")]
        public void StaleClerkCannotAnswerAQuestionOfferedEarlier(string change)
        {
            int show = Index(Show);
            Assert.GreaterOrEqual(show, 0);
            if (change == "foreign-home") scribe.Properties["SettlementId"] = "Overworld.6.6.0";
            if (change == "foreign-faction") scribe.SetTag("Faction", "Recension");
            if (change == "foreign-office") scribe.GetPart<ConversationPart>().ConversationID = "RecensionScribe_1";
            if (change == "distant") Assert.True(town.MoveEntity(scribe, 20, 10));
            if (change == "dead") scribe.GetStat("Hitpoints").BaseValue = 0;
            if (change == "different-active-town") manager.SetActiveZone(new Zone("Overworld.6.6.0"));
            Assert.True(ConversationManager.SelectChoice(show));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, Index(Show));
        }

        [Test] public void ReferralUsesTheCurrentMapWithoutVisitingAnotherPost()
        {
            Choose(Show);
            manager.WorldMap.SetPOI(18, 18, null);
            Choose(Rate);
            Assert.That(ConversationManager.CurrentText, Does.Contain("Cinderhold").And.Not.Contain("the Last Counter"));
        }

        Entity AskAtOtherDesk(string blueprint)
        {
            ConversationManager.EndConversation();
            var clerk = factory.CreateEntity(blueprint);
            if (blueprint == "Scribe")
            {
                clerk.Properties["HouseDramaHomeZone"] = town.ZoneID;
                clerk.AddPart(new HouseDramaPart { DramaID = "Vex", NpcRole = "SilencedHelper", NpcId = "sael" });
                clerk.GetPart<ConversationPart>().ConversationID = "Drama_Vex_SilencedHelper";
            }
            else
            {
                clerk.Properties["SettlementId"] = town.ZoneID;
                clerk.SetTag("Faction", "SaccharineConcord");
            }
            Assert.True(town.AddEntity(clerk, 10, 11));
            Assert.True(ConversationManager.StartConversation(clerk, player));
            return clerk;
        }

        [TestCase("Quartermaster")] [TestCase("Scribe")]
        public void ResidentsIdentifyTheWorkingCopyistAndGiveTheUsualWorkArea(string role)
        {
            scribe.Properties["LocalPersonalName"] = "Istren Drav";
            scribe.GetPart<BrainPart>().Stay(19, 5);
            town.GetCell(19, 5).IsInterior = true;
            Assert.True(town.MoveEntity(scribe, 68, 20));
            AskAtOtherDesk(role);
            Assert.AreEqual(-1, Index(Show));
            int money = TradeSystem.GetDrams(player);
            Choose(Refer);
            Assert.That(ConversationManager.CurrentText, Does.Contain("Istren Drav").And.Contain("northwest")
                .And.Not.Contain("southeast").And.Not.Contain("68,20").And.Not.Contain("The rate is the rate"));
            Assert.AreEqual(-1, Index(Ask));
            Assert.AreSame(player, form.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(money, TradeSystem.GetDrams(player));
            Choose("Put the form away.");
            Assert.GreaterOrEqual(Index(Refer), 0);
        }

        [TestCase("copy-removed")] [TestCase("clerk-absent")] [TestCase("wrong-office")]
        [TestCase("foreign-house")] [TestCase("second-copyist")] [TestCase("foreign-copyist")]
        public void ReferralRechecksReaderReferrerAndOfficialAfterTheQuestionAppears(string change)
        {
            var helper = AskAtOtherDesk("Scribe");
            int row = Index(Refer);
            Assert.GreaterOrEqual(row, 0);
            if (change == "copy-removed") Assert.True(player.GetPart<InventoryPart>().RemoveObject(form));
            if (change == "clerk-absent") Assert.True(town.RemoveEntity(scribe));
            if (change == "wrong-office") helper.GetPart<HouseDramaPart>().NpcRole = "NamedAntagonist";
            if (change == "foreign-house") helper.Properties["HouseDramaHomeZone"] = "Overworld.6.6.0";
            if (change == "foreign-copyist") scribe.Properties["SettlementId"] = "Overworld.6.6.0";
            if (change == "second-copyist")
            {
                var other = factory.CreateEntity("Scribe");
                other.Properties["SettlementId"] = town.ZoneID;
                other.SetTag("Faction", "SaccharineConcord");
                Assert.True(town.AddEntity(other, 15, 12));
            }
            Assert.True(ConversationManager.SelectChoice(row));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, Index(Refer));
        }

        [TestCase("Merchant")] [TestCase("Elder")]
        public void OtherVillageServicesKeepTheirOwnBusiness(string role)
        {
            AskAtOtherDesk(role);
            Assert.AreEqual(-1, Index(Refer));
            Assert.AreEqual(-1, Index(Show));
        }

        [Test] public void ClerkWithNoFixedIndoorWorkplaceCanBeNamedWithoutGivingLiveCoordinates()
        {
            scribe.Properties["LocalPersonalName"] = "Istren Drav";
            scribe.GetPart<BrainPart>().Stay(17, 4);
            Assert.False(town.GetCell(17, 4).IsInterior);
            AskAtOtherDesk("Quartermaster");
            Choose(Refer);
            Assert.That(ConversationManager.CurrentText, Does.Contain("Istren Drav").And.Not.Contain("usually works")
                .And.Not.Contain("17,4").And.Not.Contain("northwest"));
        }
    }
}
