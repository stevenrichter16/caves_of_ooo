using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class VexWitnessReferralTests
    {
        private EntityFactory factory;
        private Entity player, theron, sael, resident;
        private Zone village, previousActive;

        [SetUp]
        public void SetUp()
        {
            previousActive = SettlementRuntime.ActiveZone;
            string content = Path.Combine(Application.dataPath, "Resources/Content");
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(content, "Blueprints/Objects.json")));
            foreach (string file in new[] { "HouseVex", "Quartermaster" })
                ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(content, "Conversations", file + ".json")));

            village = SettlementRuntime.ActiveZone = new Zone(TineCompositionPlan.ZoneID);
            player = factory.CreateEntity("Player");
            Assert.True(village.AddEntity(player, 5, 5));
            theron = HouseMember("Elder", "theron", "DiminishedHead", 5, 6);
            sael = HouseMember("Scribe", "sael", "SilencedHelper", 8, 5);
            resident = Local(village);
        }

        private Entity HouseMember(string blueprint, string id, string role, int x, int y)
        {
            var person = factory.CreateEntity(blueprint);
            person.Properties["HouseDramaHomeZone"] = village.ZoneID;
            person.AddPart(new HouseDramaPart { DramaID = "Vex", NpcRole = role, NpcId = id });
            person.GetPart<ConversationPart>().ConversationID = "Drama_Vex_" + role;
            Assert.True(village.AddEntity(person, x, y));
            return person;
        }

        private Entity Local(Zone zone)
        {
            var person = factory.CreateEntity("Quartermaster");
            person.Properties["SettlementId"] = zone.ZoneID;
            Assert.True(zone.AddEntity(person, 6, 5));
            return person;
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            HouseDramaRuntime.Reset();
            SettlementRuntime.ActiveZone = previousActive;
        }

        private void Talk(Entity speaker)
        {
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(speaker, player));
        }

        private static void Choose(string target)
        {
            int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == target);
            Assert.GreaterOrEqual(index, 0, target);
            Assert.True(ConversationManager.SelectChoice(index));
        }

        private void HearTheron()
        {
            Talk(theron);
            Choose("TheronWeight");
            Choose("PressTheron");
            Assert.That(ConversationManager.CurrentText, Does.Contain("ask Sael").And.Contain("loads the crates"));
        }

        private static int SaelQuestion() => ConversationManager.VisibleChoices.ToList()
            .FindIndex(c => c.GetAction("AskAfterHouseResident") == "Vex:sael");

        private string AskAfterSael(Entity speaker)
        {
            Talk(speaker);
            int index = SaelQuestion();
            Assert.GreaterOrEqual(index, 0, "A listener can follow up on Theron's words in this household's village.");
            Assert.That(ConversationManager.VisibleChoices[index].Text, Does.Contain("Sael"));
            Assert.True(ConversationManager.SelectChoice(index));
            Assert.AreEqual("HouseWitnessDirections", ConversationManager.CurrentNode.ID);
            return ConversationManager.CurrentText;
        }

        [Test]
        public void HearingTheronsReferralEarnsTheLocalQuestionAndFieldNoteThroughContinue()
        {
            var elder = factory.CreateEntity("Elder");
            elder.GetPart<RenderPart>().DisplayName = "Sael";
            Assert.True(village.AddEntity(elder, 4, 5));
            Talk(resident);
            Assert.AreEqual(-1, SaelQuestion());
            Talk(theron);
            Choose("TheronWeight");
            Assert.IsEmpty(HouseWitnessNotes.Read(player));
            Talk(resident);
            Assert.AreEqual(-1, SaelQuestion(), "Listening to Theron's worries alone names no contact.");

            HearTheron();
            string note = HouseWitnessNotes.Read(player).Single();
            Assert.That(note, Does.Contain("Theron").And.Contain("Sael").And.Contain("crates").And.Contain("road"));
            Choose("Start");
            Assert.That(AskAfterSael(resident), Does.Contain("I can see Sael").And.Contain("east of me"));
            Assert.AreEqual(note, HouseWitnessNotes.Read(player).Single(), "The current bearing is not a permanent workplace.");
            var elderCell = village.GetEntityCell(elder);
            elderCell.Explored = elderCell.IsVisible = true;
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, elder));

            ConversationManager.EndConversation();
            using var globals = new HotbarSaveFixture(false, false);
            var manager = OverworldZoneManager.CreateDetached(factory, 21);
            manager.SetActiveZone(village);
            var loaded = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("vex-referral", "test", manager, null, player));
            player = loaded.Player;
            village = SettlementRuntime.ActiveZone = loaded.ZoneManager.ActiveZone;
            Assert.AreEqual(note, HouseWitnessNotes.Read(player).Single());
            resident = village.GetAllEntities().Single(e => e.ID == resident.ID);
            Assert.That(AskAfterSael(resident), Does.Contain("east of me"));
            ConversationManager.EndConversation();

            var otherVillage = SettlementRuntime.ActiveZone = new Zone("Overworld.5.9.0");
            Assert.True(village.RemoveEntity(player));
            Assert.True(otherVillage.AddEntity(player, 5, 5));
            Talk(Local(otherVillage));
            Assert.AreEqual(-1, SaelQuestion(), "A different settlement's resident has no local lead on this Sael.");
            Assert.AreEqual(note, HouseWitnessNotes.Read(player).Single());
        }

        private static bool Offers(string target)
            => ConversationManager.VisibleChoices.Any(choice => choice.Target == target);

        private void HearCargo()
        {
            if (village.GetEntityCell(sael) != village.GetCell(5, 4))
                Assert.True(village.MoveEntity(sael, 5, 4));
            Talk(sael);
            Choose("Deflects");
            Choose("Edge");
            Choose("Opening");
            Choose("Breaks");
        }

        private static void RegisterVex()
        {
            HouseDramaLoader.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Data/HouseDramas/HouseVex.json")));
            HouseDramaRuntime.RegisterDrama(HouseDramaLoader.Get("Vex"));
        }

        private static ChoiceData ChoiceTo(string target) =>
            ConversationManager.VisibleChoices.Single(choice => choice.Target == target);

        private Entity Nyla(int x = 4, int y = 5) =>
            HouseMember("Villager", "nyla", "RisingInheritor", x, y);

        private void AskNyla(Entity nyla)
        {
            Talk(nyla);
            Assert.That(ChoiceTo("LyraQuestion").Text, Does.Contain("Lyra").And.Contain("?"));
            Choose("LyraQuestion");
            // Hearing the account must not repurpose a familiar key or the default response for disclosure.
            CollectionAssert.AreEqual(new[] { "CheckBottle", "End", "Start" },
                ConversationManager.VisibleChoices.Take(3).Select(choice => choice.Target));
            Assert.That(ConversationManager.CurrentText,
                Does.Not.Contain("You tell").And.Not.Contain("mislabeled").And.Not.Contain("label lied"));
        }

        private void HearAboutLyra()
        {
            Talk(theron);
            Assert.That(ChoiceTo("LyraGrief").Text, Does.Contain("Lyra"));
            Choose("LyraGrief");
            Assert.That(ConversationManager.CurrentText, Does.Contain("bottle").And.Contain("mislabeled"));
        }

        [Test]
        public void AskingNylaAboutLyraNeedsNoActiveDramaAndDisclosesNothing()
        {
            RegisterVex();
            var nyla = Nyla();
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"));
            AskNyla(nyla);
            Assert.False(Offers("LyraTruth"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "nyla", "lyra_tragedy_details"));
            Assert.That(ChoiceTo("CheckBottle").Text, Does.Contain("check a bottle"));
            Choose("CheckBottle");
            Assert.That(ConversationManager.CurrentText, Does.Contain("read"));
            Talk(nyla);
            Assert.False(Offers("LyraRemembered"));
        }

        [Test]
        public void HearingTheronCanStayPrivateAndTellingNylaSurvivesImmediateContinue()
        {
            using var globals = new HotbarSaveFixture(false, false);
            RegisterVex();
            HouseDramaRuntime.ActivateDrama("Vex");
            var nyla = Nyla();
            HearAboutLyra();
            AskNyla(nyla);
            Assert.That(ChoiceTo("LyraTruth").Text, Does.Contain("Tell Nyla").And.Contain("Theron").And.Contain("mislabeled bottle"));
            int leave = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Text.Contains("leave it there"));
            Assert.GreaterOrEqual(leave, 0, "The player can explicitly leave the matter private.");
            Assert.False(ConversationManager.SelectChoice(leave));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "nyla", "lyra_tragedy_details"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Contain("Theron").And.Not.Contain("tell Nyla"));
            Talk(nyla);
            Assert.False(Offers("LyraRemembered"));
            Assert.True(Offers("Sideshift"));
            Assert.False(Offers("Confrontation"), "Theron's family history supplies neither of Sael's accounts.");

            // Close the conversation on Nyla's first response, before agreeing to anything about the labels.
            AskNyla(nyla);
            Choose("LyraTruth");
            Assert.That(ConversationManager.CurrentText, Does.Contain("mislabeled").And.Contain("chalk"));
            Assert.True(HouseDramaRuntime.WitnessKnows("Vex", "nyla", "lyra_tragedy_details"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Contain("tell Nyla"));
            ConversationManager.EndConversation();
            var manager = OverworldZoneManager.CreateDetached(factory, 137);
            manager.SetActiveZone(village);
            var state = GameSessionState.Capture("vex-lyra", "test", manager, new TurnManager(), player);
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            HouseDramaRuntime.Reset();
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, factory));
            village = SettlementRuntime.ActiveZone = loaded.ZoneManager.ActiveZone;
            player = loaded.Player;
            nyla = village.GetReadOnlyEntities().Single(e => e.ID == nyla.ID);
            Talk(nyla);
            Assert.True(Offers("Sideshift"));
            Assert.False(Offers("Confrontation"));
            Assert.IsNull(HouseDramaRuntime.GetPathTaken("Vex", "TaintedHeir"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "nyla", "kess_assassination_use"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "nyla", "competing_merchant_valdris"));
            Choose("LyraRemembered");
            Assert.That(ConversationManager.CurrentText, Does.Contain("remember what you told me").And.Contain("bottle"));
            Assert.False(Offers("LyraTruth"));

            var otherNyla = Nyla(4, 6);
            Talk(otherNyla);
            Assert.False(Offers("LyraRemembered"), "A second person in the same house did not hear the player speak.");
        }

        [Test]
        public void OnlyTheRightTheronCanSupplyTheAccountAndOnlyHisHouseholdCanHearIt()
        {
            RegisterVex();
            HouseDramaRuntime.ActivateDrama("Vex");
            var nyla = Nyla();
            var wrongElder = HouseMember("Elder", "sael", "DiminishedHead", 4, 6);
            Talk(wrongElder);
            if (Offers("LyraGrief")) Choose("LyraGrief");
            AskNyla(nyla);
            Assert.False(Offers("LyraTruth"), "A speaker using Theron's conversation cannot supply his account.");

            HearAboutLyra();
            var visitor = Nyla(6, 6);
            visitor.Properties["HouseDramaHomeZone"] = "Overworld.5.9.0";
            AskNyla(visitor);
            Assert.False(Offers("LyraTruth"));
            var wrongHeir = HouseMember("Villager", "sael", "RisingInheritor", 4, 4);
            Talk(wrongHeir);
            if (Offers("LyraQuestion")) Choose("LyraQuestion");
            Assert.False(Offers("LyraTruth"), "Borrowing Nyla's conversation and role does not make this speaker Nyla.");
            AskNyla(nyla);
            Assert.True(Offers("LyraTruth"));
            int tell = ConversationManager.VisibleChoices.ToList().IndexOf(ChoiceTo("LyraTruth"));
            Assert.True(village.MoveEntity(nyla, 15, 5));
            Assert.True(ConversationManager.SelectChoice(tell));
            Assert.AreEqual("LyraQuestion", ConversationManager.CurrentNode.ID, "The displayed choice is stale after Nyla moves away.");
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "nyla", "lyra_tragedy_details"));
        }

        [Test]
        public void HearingSaelWithoutThankingHerSurvivesColdContinueAndOnlyTellingTheronUnlocksHisLetter()
        {
            using var globals = new HotbarSaveFixture(false, false);
            RegisterVex();
            HouseDramaRuntime.ActivateDrama("Vex");
            Talk(theron);
            Assert.False(Offers("WarlordTruth"));
            HearCargo();
            ConversationManager.EndConversation();
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"),
                "Sael spoke to the traveler while Theron was absent.");

            var manager = OverworldZoneManager.CreateDetached(factory, 17);
            manager.SetActiveZone(village);
            var state = GameSessionState.Capture("vex-cargo", "test", manager, new TurnManager(), player);
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            HouseDramaRuntime.Reset();
            RegisterVex();
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, factory));
            village = SettlementRuntime.ActiveZone = loaded.ZoneManager.ActiveZone;
            player = loaded.Player;
            theron = village.GetReadOnlyEntities().Single(e => e.ID == theron.ID);
            Assert.True(HouseDramaRuntime.IsDramaActive("Vex"));
            var visitor = HouseMember("Elder", "theron", "DiminishedHead", 4, 6);
            visitor.Properties["HouseDramaHomeZone"] = "Overworld.5.9.0";
            Talk(visitor);
            Assert.False(Offers("WarlordTruth"), "Another Vex household cannot receive these crates' account.");

            string note = string.Join(" ", HouseWitnessNotes.Read(player));
            Assert.That(note, Does.Contain("Sael").And.Contain("spear racks").And.Not.Contain("Valdris"));
            Talk(theron);
            Assert.True(Offers("WarlordTruth"));
            Assert.False(Offers("ValdrisNews"), "The traveler left before Sael mentioned the other buyer.");
            Choose("CraftExplain");
            Choose("VorusLegacy");
            Assert.False(Offers("AskLetter"), "Listening privately does not yet persuade Theron.");
            Talk(theron);
            Choose("WarlordTruth");
            Assert.True(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.That(string.Join(" ", HouseWitnessNotes.Read(player)), Does.Contain("I told Theron"));
            Talk(theron);
            Assert.False(Offers("WarlordTruth"));
            Assert.False(Offers("ValdrisNews"));
            Choose("CraftExplain");
            Choose("VorusLegacy");
            Assert.True(Offers("AskLetter"), "Theron can act on a report he actually heard.");
        }

        [Test]
        public void TheSecondBuyerCanBeDiscussedWithoutHandingEitherAccountToTheron()
        {
            RegisterVex();
            HouseDramaRuntime.ActivateDrama("Vex");
            var kess = HouseMember("Merchant", "kess", "NamedAntagonist", 4, 5);
            HearCargo();
            Talk(kess);
            Assert.True(Offers("Confronted"));
            Assert.False(Offers("ValdrisOffer"));
            HearCargo();
            Choose("After");
            ConversationManager.EndConversation();
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "competing_merchant_valdris"));
            Talk(kess);
            Assert.True(Offers("ValdrisOffer"));
            Talk(theron);
            Assert.True(Offers("WarlordTruth"));
            Assert.True(Offers("ValdrisNews"));
            Choose("ValdrisNews");
            Assert.True(HouseDramaRuntime.WitnessKnows("Vex", "theron", "competing_merchant_valdris"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Talk(theron);
            Assert.False(Offers("ValdrisNews"));
            Assert.True(Offers("WarlordTruth"));
        }

        [Test]
        public void DecliningToPressSaelLeavesTheronFreeToRefuseTheHarvestOrder()
        {
            RegisterVex();
            HouseDramaRuntime.ActivateDrama("Vex");
            Assert.True(village.MoveEntity(sael, 5, 4));
            Talk(sael);
            Choose("Deflects");
            Choose("Edge");
            ConversationManager.EndConversation();
            Talk(theron);
            Assert.False(Offers("WarlordTruth"));
            Choose("CraftExplain");
            Choose("KessDemand");
            Choose("HarvestRefused");
            Assert.AreEqual("RespectfulHarvest", HouseDramaRuntime.GetPathTaken("Vex", "VenomVault"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "competing_merchant_valdris"));
        }

        [TestCase("HarvestRefused", "NestsSpared", "NestsPromised", "The nests stay")]
        [TestCase("HarvestStripped", "NestsPromised", "NestsSpared", "whole early harvest")]
        public void AskingAboutTheHarvestAfterADecisionRecallsItWithoutRepeatingAdvice(
            string decision, string remembered, string other, string expectedWords)
        {
            RegisterVex();
            HouseDramaRuntime.ActivateDrama("Vex");
            Talk(theron);
            Assert.True(Offers("TheronWeight"));
            Assert.False(Offers(remembered));
            Choose("CraftExplain");
            Choose("KessDemand");
            Assert.True(Offers("HarvestRefused"));
            Assert.True(Offers("HarvestStripped"));
            Choose(decision);

            Talk(theron);
            Assert.False(Offers("TheronWeight"));
            Assert.False(Offers(other));
            Choose(remembered);
            Assert.That(ConversationManager.CurrentText, Does.Contain(expectedWords));
            Choose("PressTheron");
            Assert.That(ConversationManager.CurrentText, Does.Contain("ask Sael"));
            Talk(theron);
            Choose("CraftExplain");
            Assert.False(Offers("KessDemand"));
            Assert.False(Offers(other));
            Choose(remembered);
            Assert.False(Offers("HarvestRefused"));
            Assert.False(Offers("HarvestStripped"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
        }

        [Test]
        public void DistantSaelHasNoReportedWorkplaceUntilTheHouseholdKnowsAStation()
        {
            HearTheron();
            Assert.True(village.MoveEntity(sael, 70, 3));
            var brain = sael.GetPart<BrainPart>();
            Assert.False(brain.HasStartingCell, "No home cell has been assigned to this worker yet.");
            Assert.That(AskAfterSael(theron), Does.Contain("haven't seen").And.Not.Contain("usually works"));
            brain.Stay(8, 21);
            Assert.That(AskAfterSael(resident), Does.Contain("haven't seen").And.Not.Contain("southwest"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Not.Contain("southwest"));
            Assert.That(AskAfterSael(theron), Does.Contain("usually works in the southwest").And.Not.Contain("northeast"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Contain("household says Sael usually works in the southwest"));
        }
    }
}
