using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class HouseWitnessNotesTests
    {
        EntityFactory factory;
        Entity player, holt, maren, corvin, petra;
        Zone village, previousActive;

        [SetUp]
        public void SetUp()
        {
            previousActive = SettlementRuntime.ActiveZone;
            factory = new EntityFactory();
            string content = Path.Combine(Application.dataPath, "Resources/Content");
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(content, "Blueprints/Objects.json")));
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(content, "Conversations/HouseThresker.json")));
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(content, "Conversations/Villagers.json")));
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(content, "Conversations/Quartermaster.json")));
            village = new Zone("Overworld.16.11.0");
            SettlementRuntime.ActiveZone = village;
            player = factory.CreateEntity("Player");
            Assert.True(village.AddEntity(player, 5, 5));
            holt = Person("Scribe", "SilencedHelper", "holt", 6, 5);
            corvin = Person("Elder", "DiminishedHead", "corvin", 5, 6);
            maren = Person("Merchant", "NamedAntagonist", "maren", 8, 5);
            petra = Person("Villager", "RisingInheritor", "petra", 9, 5);
        }

        Entity Person(string blueprint, string role, string id, int x, int y)
        {
            var entity = factory.CreateEntity(blueprint);
            entity.Properties["HouseDramaHomeZone"] = village.ZoneID;
            entity.AddPart(new HouseDramaPart { DramaID = "Thresker", NpcRole = role, NpcId = id });
            entity.GetPart<ConversationPart>().ConversationID = "Drama_Thresker_" + role;
            Assert.True(village.AddEntity(entity, x, y));
            return entity;
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            SettlementRuntime.ActiveZone = previousActive;
        }

        static void Choose(string target)
        {
            int index = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Target == target);
            Assert.GreaterOrEqual(index, 0, target);
            Assert.True(ConversationManager.SelectChoice(index));
        }

        void AskHolt()
        {
            Assert.True(ConversationManager.StartConversation(holt, player));
            Choose("HoltDeflects");
            Choose("HoltEdge");
            Choose("HoltOpening");
            Choose("HoltBreaks");
        }

        void HearHoltWatching()
        {
            Assert.True(ConversationManager.StartConversation(holt, player));
            Choose("HoltNervous");
            Choose("HoltWatching");
        }

        static void AssertNoAccusation(string heard)
        {
            foreach (var word in new[] { "salt", "crate", "grain", "cellar", "sell", "upland", "satchel" })
                Assert.That(heard, Does.Not.Contain(word));
        }

        void ReloadPlayer()
        {
            using var bytes = new MemoryStream();
            var writer = new SaveWriter(bytes);
            writer.WriteEntityReference(player);
            writer.WriteQueuedEntityBodies();
            bytes.Position = 0;
            var reader = new SaveReader(bytes, factory);
            var restored = reader.ReadEntityReference();
            reader.ReadEntityBodies();
            var cell = village.GetEntityCell(player);
            Assert.True(village.RemoveEntity(player));
            Assert.True(village.AddEntity(restored, cell.X, cell.Y));
            player = restored;
        }

        void MeetMaren()
        {
            ConversationManager.EndConversation();
            Assert.True(village.MoveEntity(maren, 6, 6));
            var cell = village.GetEntityCell(maren);
            cell.Explored = cell.IsVisible = true;
            Assert.True(ConversationManager.StartConversation(maren, player));
        }

        static void AcceptTallyOffer()
        {
            Choose("MarenTallyOffer");
            int choice = ConversationManager.VisibleChoices.ToList().FindIndex(c =>
                c.Actions?.Any(a => a.Key == "OfferHouseSaltTally") == true);
            Assert.GreaterOrEqual(choice, 0);
            Assert.False(ConversationManager.SelectChoice(choice), "accepting leaves the conversation");
        }

        [Test]
        public void TallyPermissionObservationAndDisclosureRemainDistinctThroughContinue()
        {
            AskHolt();
            MeetMaren();
            string testimony = HouseWitnessNotes.Read(player).Single();
            Assert.NotNull(ConversationActions.ExecuteRequired("OfferHouseSaltTally", maren, player, ""), "outside her offer");
            Choose("MarenTallyOffer");
            Assert.AreEqual(testimony, HouseWitnessNotes.Read(player).Single(), "hearing her offer alone");
            int decline = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text.StartsWith("Fold it away"));
            Assert.GreaterOrEqual(decline, 0);
            Assert.False(ConversationManager.SelectChoice(decline));
            Assert.False(HouseWitnessNotes.CanReadSaltTally(player, maren, village));
            Assert.True(ConversationManager.StartConversation(maren, player));
            AcceptTallyOffer();
            Assert.AreEqual(testimony, HouseWitnessNotes.Read(player).Single(), "permission alone");
            Assert.True(ConversationManager.StartConversation(corvin, player));
            Assert.False(ConversationPredicates.Evaluate("IfHouseSaltAccount", corvin, player, "unreported"));
            Assert.NotNull(ConversationActions.ExecuteRequired("ReportHouseSaltTally", corvin, player, ""));
            ConversationManager.EndConversation();

            using var globals = new HotbarSaveFixture(false, false);
            var zones = new OverworldZoneManager(factory, 21);
            zones.CachedZones[village.ZoneID] = village;
            zones.SetActiveZone(village);
            var restored = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("dispatch", "test", zones, null, player));
            player = restored.Player;
            village = SettlementRuntime.ActiveZone = restored.ZoneManager.ActiveZone;
            maren = village.GetAllEntities().Single(e => e.ID == maren.ID);
            corvin = village.GetAllEntities().Single(e => e.ID == corvin.ID);
            var cell = village.GetEntityCell(maren);
            cell.Explored = cell.IsVisible = true;
            Assert.True(ConversationManager.StartConversation(maren, player));
            Assert.True(ConversationPredicates.Evaluate("IfHouseSaltAccount", maren, player, "offered"));
            AcceptTallyOffer();
            Assert.True(HouseWitnessNotes.TryReadSaltTally(player, maren, village));
            var seen = HouseWitnessNotes.Read(player);
            Assert.That(seen, Has.Count.EqualTo(2));
            Assert.That(seen[1], Does.Contain("Slip").And.Contain("I saw one dispatch").And.Contain("no count of the stores"));
            var otherCorvin = Person("Elder", "DiminishedHead", "corvin", 4, 5);
            otherCorvin.Properties["HouseDramaHomeZone"] = "Overworld.7.8.0";
            Assert.True(ConversationManager.StartConversation(otherCorvin, player));
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "CorvinOneDispatch"));
            Assert.NotNull(ConversationActions.ExecuteRequired("ReportHouseSaltTally", otherCorvin, player, ""));
            Assert.NotNull(ConversationActions.ExecuteRequired("ReportHouseSaltTally", corvin, player, ""), "not the current interlocutor");
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(corvin, player));
            Choose("CorvinOneDispatch");
            ConversationManager.EndConversation();
            ReloadPlayer();
            var told = HouseWitnessNotes.Read(player).ToArray();
            Assert.That(told, Has.Length.EqualTo(3));
            Assert.AreEqual(testimony, told[0]);
            Assert.AreEqual(seen[1], told[1]);
            Assert.That(told[2], Does.Contain("Slip").And.Contain("I told Corvin about that dispatch without naming Holt."));
            Assert.True(HouseWitnessNotes.TryReadSaltTally(player, maren, village), "permission persists after rereading");
            Assert.True(ConversationManager.StartConversation(corvin, player));
            Assert.True(ConversationPredicates.Evaluate("IfHouseSaltAccount", corvin, player, "reported"));
            Assert.NotNull(ConversationActions.ExecuteRequired("ReportHouseSaltTally", corvin, player, ""), "duplicate disclosure");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "CorvinOneDispatch"));
            Choose("CorvinRemembersDispatch");
            CollectionAssert.AreEqual(told, HouseWitnessNotes.Read(player));
        }

        [TestCase("introduction")]
        [TestCase("concern")]
        [TestCase("unplaced")]
        [TestCase("another household")]
        [TestCase("wrong Holt")]
        public void TallyPermissionRequiresFullAttributedHoltAccount(string caseName)
        {
            if (caseName == "unplaced") holt.Properties.Remove("HouseDramaHomeZone");
            if (caseName == "another household") holt.Properties["HouseDramaHomeZone"] = "Overworld.7.8.0";
            if (caseName == "wrong Holt") holt.GetPart<HouseDramaPart>().NpcId = "someone_else";
            if (caseName == "introduction") HearHoltWatching();
            else if (caseName == "concern")
            {
                Assert.True(ConversationManager.StartConversation(holt, player));
                Choose("HoltDeflects");
                Choose("HoltEdge");
            }
            else AskHolt();
            MeetMaren();
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "MarenTallyOffer"));
            Assert.NotNull(ConversationActions.ExecuteRequired("OfferHouseSaltTally", maren, player, ""));
            ConversationManager.EndConversation();
            Assert.False(HouseWitnessNotes.TryReadSaltTally(player, maren, village));
        }

        [Test]
        public void AShownStripBelongsToThisLivingMerchantAndThisReader()
        {
            AskHolt();
            MeetMaren();
            AcceptTallyOffer();
            var other = factory.CreateEntity("Player");
            Assert.True(village.AddEntity(other, 6, 7));
            string key = "HouseWitnessNote:" + village.ZoneID + "|Thresker|maren";
            other.Properties[key] = player.Properties[key];
            Assert.False(HouseWitnessNotes.CanReadSaltTally(other, maren, village), "Maren's permission belongs to the listener");
            Assert.False(HouseWitnessNotes.CanReadSaltTally(player, corvin, village));
            maren.Properties["HouseDramaHomeZone"] = "Overworld.7.8.0";
            Assert.False(HouseWitnessNotes.TryReadSaltTally(player, maren, village));
            maren.Properties["HouseDramaHomeZone"] = village.ZoneID;
            Assert.True(HouseWitnessNotes.CanReadSaltTally(player, maren, village));
            maren.GetStat("Hitpoints").BaseValue = 0;
            Assert.False(HouseWitnessNotes.TryReadSaltTally(player, maren, village));
            Assert.That(HouseWitnessNotes.Read(player), Has.Count.EqualTo(1));
        }

        [Test]
        public void LeavingAtTheFirstMentionLetsTheTravelerAskForMarenWithoutHearingAnAccusation()
        {
            HearHoltWatching();
            Assert.That(ConversationManager.CurrentText, Does.Contain("cloth merchant").And.Contain("measuring tape"));
            ConversationManager.EndConversation();
            var intro = HouseWitnessNotes.Read(player).Single();
            Assert.That(intro, Does.Contain("asked if Maren was inside").And.Contain("measuring tape"));
            AssertNoAccusation(intro);

            ReloadPlayer();
            Assert.AreEqual(intro, HouseWitnessNotes.Read(player).Single());
            Assert.That(AskAbout(corvin), Does.Contain("I can see Maren"));
            village.GetEntityCell(maren).Explored = village.GetEntityCell(maren).IsVisible = true;
            Assert.AreEqual("cloth merchant", HouseWitnessNotes.Recognized(player, village, maren).Description);
            HearHoltWatching();
            ConversationManager.EndConversation();
            Assert.AreEqual(intro, HouseWitnessNotes.Read(player).Single());
        }

        [Test]
        public void ProtectingHoltOnTheShortageBranchSavesHisConcernAndOnlyUpgradesAfterHisFullAccount()
        {
            Assert.True(ConversationManager.StartConversation(holt, player));
            Choose("HoltDeflects");
            Assert.IsEmpty(HouseWitnessNotes.Read(player));
            Choose("HoltEdge");
            Assert.That(ConversationManager.CurrentText, Does.Contain("Maren, the cloth merchant"));
            var goodbye = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Target == "End");
            Assert.GreaterOrEqual(goodbye, 0);
            Assert.False(ConversationManager.SelectChoice(goodbye));
            var concern = HouseWitnessNotes.Read(player).Single();
            Assert.That(concern, Does.Contain("fears").And.Contain("Maren").And.Not.Contain("inside").And.Not.Contain("measuring tape"));
            AssertNoAccusation(concern);
            HearHoltWatching();
            ConversationManager.EndConversation();
            Assert.AreEqual(concern, HouseWitnessNotes.Read(player).Single());

            maren.GetPart<BrainPart>().Stay(7, 21);
            Assert.True(MovementSystem.TryMove(maren, village, 0, 1), "Corvin sees her walk south");
            Assert.True(village.MoveEntity(maren, 70, 3));
            Assert.That(AskAbout(corvin), Does.Contain("walking south").And.Contain("usually works in the southwest"));
            ReloadPlayer();
            AskHolt();
            ConversationManager.EndConversation();
            var full = HouseWitnessNotes.Read(player).Single();
            Assert.That(full, Does.Contain("lower cellar").And.Contain("sells").And.Contain("southwest")
                .And.Contain("last saw Maren").And.Contain("walking south").And.Not.Contain("satchel"));
            HearHoltWatching();
            Choose("HoltEdge");
            ConversationManager.EndConversation();
            ReloadPlayer();
            Assert.AreEqual(full, HouseWitnessNotes.Read(player).Single());
        }

        [Test]
        public void ExistingUnrankedFullTestimonySurvivesRehearingIntroductoryWords()
        {
            // Literal previous-version player property, written when all notes were full accounts.
            string key = "HouseWitnessNote:" + village.ZoneID + "|Thresker|maren";
            string saved = "{\"DramaId\":\"Thresker\",\"NpcId\":\"maren\",\"Name\":\"Maren\","
                + "\"Description\":\"cloth merchant\",\"Note\":\"Holt said full salt crates were hidden behind the grain in the lower cellar.\","
                + "\"WorkArea\":\"in the southwest part of the village\"}";
            player.Properties[key] = saved;
            ReloadPlayer();
            HearHoltWatching();
            Choose("HoltEdge");
            Choose("HoltOpening");
            Choose("HoltBreaks");
            ConversationManager.EndConversation();
            Assert.AreEqual(saved, player.Properties[key]);
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Contain("lower cellar").And.Contain("southwest"));
            MeetMaren();
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "MarenTallyOffer"));
        }

        [Test]
        public void NativeJsonEmptyHeardAtPreservesVerifiedSightingsAndWorkplaceKnowledge()
        {
            HearHoltWatching();
            ConversationManager.EndConversation();
            string key = "HouseWitnessNote:" + village.ZoneID + "|Thresker|maren";
            var decoded = JsonUtility.FromJson<HouseWitnessLead>(player.Properties[key]);
            decoded.HeardAt = string.Empty;
            player.Properties[key] = JsonUtility.ToJson(decoded);
            Assert.That(player.Properties[key], Does.Contain("\"HeardAt\":\"\""));
            Assert.That(AskAbout(corvin), Does.Contain("I can see Maren"));
            maren.GetPart<BrainPart>().Stay(7, 21);
            Assert.True(village.MoveEntity(maren, 69, 21));
            Assert.That(AskAbout(corvin), Does.Contain("usually works in the southwest"));
        }

        [Test]
        public void ARecruitedHoltDistinguishesHisHomeFromTheSecondHouseholdAfterTravelAndReload()
        {
            var slip = village;
            var slipHolt = holt;
            if (player.GetPart<BrainPart>() == null) player.AddPart(new BrainPart());
            slipHolt.GetPart<BrainPart>().CurrentZone = slip;
            Assert.True(slipHolt.ApplyEffect(new RecruitedEffect(player), player, slip));
            var gantry = village = SettlementRuntime.ActiveZone = new Zone("Overworld.7.8.0");
            Assert.True(slip.TryTransferEntityTo(player, gantry, 5, 5));
            ZoneTransitionSystem.TransitPartyMembers(player, slip, gantry, 5, 5);
            Assert.NotNull(gantry.GetEntityCell(slipHolt));
            Assert.Null(slip.GetEntityCell(slipHolt));
            var localHolt = Person("Scribe", "SilencedHelper", "holt", 5, 6);
            var localMaren = Person("Merchant", "NamedAntagonist", "maren", 7, 5);
            localMaren.GetPart<BrainPart>().Stay(68, 3);
            gantry.GetEntityCell(localMaren).Explored = gantry.GetEntityCell(localMaren).IsVisible = true;
            HearHoltWatching();
            ConversationManager.EndConversation();
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Contain("Slip").And.Not.Contain("Gantry"));
            AssertNoAccusation(HouseWitnessNotes.Read(player).Single());
            Assert.IsEmpty(HouseWitnessNotes.ForZone(player, gantry));
            Assert.Null(HouseWitnessNotes.Recognized(player, gantry, localMaren));
            Assert.That(AskAbout(slipHolt), Does.Contain("Slip").And.Not.Contain("east").And.Not.Contain("I can see"));
            holt = localHolt;
            AskHolt();
            ConversationManager.EndConversation();
            Assert.That(HouseWitnessNotes.ForZone(player, gantry).Single().Note, Does.Contain("Gantry").And.Contain("lower cellar"));
            Assert.That(HouseWitnessNotes.Recognized(player, gantry, localMaren).Name, Is.EqualTo("Maren"));
            // The same session serializer used by Continue must restore both casts, not just the notes.
            using var globals = new HotbarSaveFixture(false, false);
            var zones = new OverworldZoneManager(factory, 21);
            zones.CachedZones[slip.ZoneID] = slip;
            zones.CachedZones[gantry.ZoneID] = gantry;
            zones.SetActiveZone(gantry);
            var restored = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("households", "test", zones, null, player));
            player = restored.Player;
            gantry = village = SettlementRuntime.ActiveZone = restored.ZoneManager.ActiveZone;
            slip = restored.ZoneManager.CachedZones[slip.ZoneID];
            slipHolt = gantry.GetAllEntities().Single(e => e.ID == slipHolt.ID);
            Assert.AreSame(player, slipHolt.GetPart<BrainPart>().PartyLeader);
            Assert.That(AskAbout(slipHolt), Does.Contain("Slip").And.Not.Contain("east"));
            Assert.That(HouseWitnessNotes.Read(player).Count, Is.EqualTo(2));
            Assert.True(gantry.TryTransferEntityTo(player, slip, 5, 5));
            ZoneTransitionSystem.TransitPartyMembers(player, gantry, slip, 5, 5);
            Assert.NotNull(slip.GetEntityCell(slipHolt));
            Assert.Null(gantry.GetEntityCell(slipHolt));
            village = SettlementRuntime.ActiveZone = slip;
            corvin = slip.GetAllEntities().Single(e => e.ID == corvin.ID);
            var homeAccount = HouseWitnessNotes.ForZone(player, slip).Single();
            AssertNoAccusation(homeAccount.Note);
            Assert.That(AskAbout(corvin), Does.Contain("I can see Maren"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LegacyHoltWithoutEvidenceOfHomeKeepsHisWordsWithoutClaimingALocalRelative(bool recruited)
        {
            holt.Properties.Remove("HouseDramaHomeZone");
            holt.Properties["NoiseZone"] = village.ZoneID;
            if (recruited) Assert.True(holt.ApplyEffect(new RecruitedEffect(player), player, village));
            HearHoltWatching();
            ConversationManager.EndConversation();
            var heard = HouseWitnessNotes.Read(player).Single();
            Assert.That(heard, Does.Contain("asked if Maren was inside").And.Not.Contain("Slip"));
            AssertNoAccusation(heard);
            Assert.IsEmpty(HouseWitnessNotes.ForZone(player, village));
            var cell = village.GetEntityCell(maren);
            cell.IsVisible = cell.Explored = true;
            Assert.Null(HouseWitnessNotes.Recognized(player, village, maren));
            ReloadPlayer();
            Assert.AreEqual(heard, HouseWitnessNotes.Read(player).Single());
            if (!recruited) Assert.That(AskAbout(corvin), Does.Contain("cloth merchant").And.Not.Contain("I can see Maren"));
        }

        [Test]
        public void SaltTestimonyIsRecordedOnHearingItEvenIfThePlayerLeavesImmediately()
        {
            Assert.IsEmpty(HouseWitnessNotes.Read(player));
            Assert.True(ConversationManager.StartConversation(holt, player));
            Choose("HoltDeflects");
            Assert.IsEmpty(HouseWitnessNotes.Read(player));
            ConversationManager.EndConversation();
            AskHolt();
            Assert.That(ConversationManager.CurrentText, Does.Contain("Maren").And.Contain("cloth merchant").And.Contain("Three seasons ago"));
            ConversationManager.EndConversation();
            string heard = HouseWitnessNotes.Read(player).Single();
            Assert.That(heard, Does.Contain("Holt").And.Contain("Slip").And.Contain("lower cellar").And.Contain("Maren"));
            Assert.That(heard, Does.Not.Contain("satchel"), "later testimony remains unheard");
            AskHolt();
            ConversationManager.EndConversation();
            Assert.AreEqual(heard, HouseWitnessNotes.Read(player).Single());

            using var bytes = new MemoryStream();
            var writer = new SaveWriter(bytes);
            writer.WriteEntityReference(player);
            writer.WriteQueuedEntityBodies();
            bytes.Position = 0;
            var reader = new SaveReader(bytes, factory);
            var restored = reader.ReadEntityReference();
            reader.ReadEntityBodies();
            Assert.AreEqual(heard, HouseWitnessNotes.Read(restored).Single());
        }

        [Test]
        public void CorvinAndHoltTeachDifferentPeopleWithIndependentVisibilityAndLocality()
        {
            Assert.True(ConversationManager.StartConversation(corvin, player));
            Choose("PetraHope");
            Assert.That(ConversationManager.CurrentText, Does.Contain("weaver").And.Contain("Petra"));
            ConversationManager.EndConversation();
            Assert.AreEqual("petra", HouseWitnessNotes.ForZone(player, village).Single().NpcId);
            var cell = village.GetEntityCell(petra);
            cell.Explored = true;
            cell.IsVisible = false;
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, petra));
            cell.IsVisible = true;
            Assert.AreEqual("Petra", HouseWitnessNotes.Recognized(player, village, petra).Name);
            village.GetEntityCell(maren).Explored = village.GetEntityCell(maren).IsVisible = true;
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, maren));
            AskHolt();
            Assert.AreEqual("cloth merchant", HouseWitnessNotes.Recognized(player, village, maren).Description);
            maren.GetPart<RenderPart>().Visible = false;
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, maren));
            ConversationManager.EndConversation();
            var other = new Zone("Overworld.10.10.0");
            Assert.True(village.RemoveEntity(player));
            Assert.True(other.AddEntity(player, 5, 5));
            Assert.IsEmpty(HouseWitnessNotes.ForZone(player, other));
            Assert.IsNull(HouseWitnessNotes.Recognized(player, village, petra));
            Assert.AreEqual(2, HouseWitnessNotes.Read(player).Count, "testimony travels with the listener");
        }

        string AskAbout(Entity witness, string npc = "maren")
        {
            Assert.True(ConversationManager.StartConversation(witness, player));
            int ask = ConversationManager.VisibleChoices.ToList().FindIndex(choice =>
                choice.GetAction("AskAfterHouseResident") == "Thresker:" + npc);
            Assert.GreaterOrEqual(ask, 0, "earned direction question");
            Assert.True(ConversationManager.SelectChoice(ask));
            Assert.AreEqual("HouseWitnessDirections", ConversationManager.CurrentNode.ID);
            string answer = ConversationManager.CurrentText;
            ConversationManager.EndConversation();
            return answer;
        }

        [Test]
        public void ARelativeCanRecallTheWorkersHomeWithoutSeeingWhereTheyWent()
        {
            AskHolt();
            ConversationManager.EndConversation();
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Not.Contain("southwest"));
            var marensBrain = maren.GetPart<BrainPart>();
            marensBrain.Stay(7, 21);
            Assert.True(village.MoveEntity(maren, 70, 3));

            var local = factory.CreateEntity("Elder");
            local.Properties["SettlementId"] = village.ZoneID;
            Assert.True(village.AddEntity(local, 4, 5));
            Assert.That(AskAbout(local), Does.Contain("haven't seen").And.Not.Contain("southwest"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Not.Contain("southwest"));

            string directions = AskAbout(corvin);
            Assert.That(directions, Does.Contain("usually works in the southwest").And.Not.Contain("I can see"));
            string remembered = HouseWitnessNotes.Read(player).Single();
            Assert.That(remembered, Does.Contain("household").And.Contain("southwest"));
            Assert.True(village.MoveEntity(maren, 72, 21));
            Assert.AreEqual(directions, AskAbout(corvin));

            marensBrain.Staying = false;
            Assert.That(AskAbout(corvin), Does.Contain("haven't seen"));
            marensBrain.Staying = true;
            marensBrain.StartingCellX = -1;
            Assert.That(AskAbout(corvin), Does.Contain("haven't seen"));
            Assert.True(village.RemoveEntity(maren));
            Assert.That(AskAbout(corvin), Does.Contain("haven't seen"));
            Assert.AreEqual(remembered, HouseWitnessNotes.Read(player).Single());

            var other = new Zone("Overworld.10.10.0");
            Assert.True(village.RemoveEntity(player));
            Assert.True(other.AddEntity(player, 5, 5));
            Assert.IsEmpty(HouseWitnessNotes.ForZone(player, other));
            Assert.AreEqual(remembered, HouseWitnessNotes.Read(player).Single(), "historical note away from Slip");
        }

        [Test]
        public void LiveSightCanGiveABearingButANearbyDeadSubjectCannot()
        {
            AskHolt();
            ConversationManager.EndConversation();
            Assert.True(village.MoveEntity(maren, 8, 6));
            Assert.That(AskAbout(corvin), Does.Contain("I can see Maren").And.Contain("east"));
            Assert.That(HouseWitnessNotes.Read(player).Single(), Does.Not.Contain("east of me"),
                "a live bearing need not stay true after movement");
            maren.SetStatValue("Hitpoints", 0);
            Assert.That(AskAbout(corvin), Does.Not.Contain("I can see").And.Not.Contain("Right here"));
        }

        [Test]
        public void PileNamesOnlyTheEarnedVisibleMerchantAndSelectsHerExactEntity()
        {
            var cell = village.GetEntityCell(maren);
            var otherMerchant = factory.CreateEntity("Merchant");
            Assert.True(village.AddEntity(otherMerchant, cell.X, cell.Y));
            Assert.True(village.AddEntity(factory.CreateEntity("SilverSand"), cell.X, cell.Y));
            cell.Explored = cell.IsVisible = true;
            string command = WorldInteractionSystem.PickTargetCommandPrefix + maren.ID;
            string other = WorldInteractionSystem.PickTargetCommandPrefix + otherMerchant.ID;
            Assert.False(WorldInteractionSystem.BuildPileSummaryActions(cell, player).Any(row => row.Command == command));
            AskHolt();
            ConversationManager.EndConversation();
            Assert.True(village.MoveEntity(player, 7, 5));
            var summary = WorldInteractionSystem.BuildPileSummaryActions(cell, player);
            var named = summary.Single(row => row.Command == command);
            Assert.That(named.Display, Does.Contain("Maren").And.Contain("cloth merchant"));
            Assert.AreSame(maren, WorldInteractionSystem.FindInCell(cell,
                named.Command.Substring(WorldInteractionSystem.PickTargetCommandPrefix.Length)));
            Assert.False(summary.Any(row => row.Command == other));
            Assert.True(WorldInteractionSystem.BuildTargetPickerActions(cell, player).Any(row => row.Command == other),
                "the general picker still includes the other merchant");

            cell.IsVisible = false;
            Assert.False(WorldInteractionSystem.BuildPileSummaryActions(cell, player).Any(row => row.Command == command));
            cell.IsVisible = true;
            maren.GetPart<RenderPart>().Visible = false;
            Assert.False(WorldInteractionSystem.BuildPileSummaryActions(cell, player).Any(row => row.Command == command));
        }

        Entity Quartermaster(int sight = 4)
        {
            var resident = factory.CreateEntity("Quartermaster");
            resident.Properties["SettlementId"] = village.ZoneID;
            resident.GetPart<BrainPart>().SightRadius = sight;
            Assert.True(village.AddEntity(resident, 5, 4));
            return resident;
        }

        void StartWitnessTrial()
        {
            AskHolt();
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(corvin, player));
            Choose("PetraHope");
            ConversationManager.EndConversation();
            // Open both sight lines; these setup relocations are not walks.
            Assert.True(village.MoveEntity(petra, 72, 20));
            Assert.True(village.MoveEntity(holt, 61, 13));
        }

        [Test]
        public void TheQuartermasterRemembersOnlyTheLastStepTheySawAndKeepsItOnReload()
        {
            StartWitnessTrial();
            var resident = Quartermaster();
            var originalNotes = HouseWitnessNotes.Read(player).ToArray();
            Assert.True(MovementSystem.TryMove(maren, village, 1, 0), "8,5 to 9,5 within the witness's four-cell sight");
            Assert.That(AskAbout(resident), Does.Contain("I can see Maren"));
            Assert.True(MovementSystem.TryMove(maren, village, 1, 0), "moves out of sight");
            Assert.True(MovementSystem.TryMove(maren, village, 0, 1), "turns south beyond sight");
            CollectionAssert.AreEqual(originalNotes, HouseWitnessNotes.Read(player), "unheard movement stays private to its witness");
            string heard = AskAbout(resident);
            Assert.That(heard, Does.Contain("I last saw Maren in the northwest part of the village, walking east"));
            Assert.That(heard, Does.Not.Contain("south"));
            Assert.That(AskAbout(resident, "petra"), Does.Contain("haven't seen").And.Not.Contain("last saw"));
            Assert.True(HouseWitnessNotes.Read(player).Any(n => n.Contains("A resident told me they last saw Maren in the northwest part of the village, walking east.")));

            using var bytes = new MemoryStream();
            var writer = new SaveWriter(bytes);
            writer.WriteEntityReference(resident);
            writer.WriteQueuedEntityBodies();
            bytes.Position = 0;
            var reader = new SaveReader(bytes, factory);
            var restored = reader.ReadEntityReference();
            reader.ReadEntityBodies();
            Assert.True(village.RemoveEntity(resident));
            Assert.True(village.AddEntity(restored, 5, 4));
            Assert.AreEqual(heard, AskAbout(restored));
            Assert.True(village.RemoveEntity(maren));
            Assert.AreEqual(heard, AskAbout(restored), "honest past observation with no live target");
        }

        [Test]
        public void SeeingOnlyOneSideOfAWallOrOnlyASoundDoesNotMakeAnEyewitness()
        {
            StartWitnessTrial();
            var resident = Quartermaster(8);
            Assert.True(village.MoveEntity(maren, 7, 5));
            var wall = factory.CreateEntity("StoneWall");
            Assert.True(village.AddEntity(wall, 6, 5));
            Assert.That(AskAbout(resident), Does.Contain("I can see Maren"));
            Assert.True(MovementSystem.TryMove(maren, village, 0, 1), "visible departure, screened arrival");
            Assert.That(AskAbout(resident), Does.Contain("haven't seen").And.Not.Contain("last saw"));
            Assert.True(MovementSystem.TryMove(maren, village, 0, -1), "screened departure, visible arrival");
            Assert.True(village.MoveEntity(maren, 60, 20));
            Assert.That(AskAbout(resident), Does.Contain("haven't seen").And.Not.Contain("last saw"));
            Assert.True(village.RemoveEntity(wall));
            Assert.True(village.MoveEntity(maren, 7, 5));
            resident.AddPart(new HuntsBySoundPart());
            Assert.True(MovementSystem.TryMove(maren, village, 1, 0));
            Assert.That(AskAbout(resident), Does.Contain("haven't seen").And.Not.Contain("last saw"));
        }

        [Test]
        public void HiddenSleepingForcedAndTeleportMovesNeverBecomeVillageSightings()
        {
            StartWitnessTrial();
            var resident = Quartermaster(10);
            maren.GetPart<RenderPart>().Visible = false;
            Assert.True(MovementSystem.TryMove(maren, village, 1, 0));
            Assert.That(AskAbout(resident), Does.Contain("haven't seen").And.Not.Contain("last saw"));
            maren.GetPart<RenderPart>().Visible = true;
            var sleep = new AsleepByGasEffect(10);
            resident.ApplyEffect(sleep);
            Assert.True(MovementSystem.TryMove(maren, village, 1, 0));
            Assert.That(AskAbout(resident), Does.Contain("haven't seen").And.Not.Contain("last saw"));
            resident.RemoveEffect(typeof(AsleepByGasEffect));
            Assert.True(MovementSystem.ForceMoveTo(maren, village, 11, 5));
            Assert.True(MovementSystem.TryMoveTo(maren, village, 13, 5), "nonadjacent reposition while in sight");
            var away = new Zone("Overworld.10.10.0");
            Assert.True(village.TryTransferEntityTo(maren, away, 14, 5));
            Assert.That(AskAbout(resident), Does.Contain("haven't seen").And.Not.Contain("last saw"));
        }

        [Test]
        public void HouseholdMemoryLivesAlongsideHomeAndCannotFollowAWitnessToAnotherVillage()
        {
            StartWitnessTrial();
            var home = maren.GetPart<BrainPart>();
            home.Stay(7, 21);
            var resident = Quartermaster(4);
            corvin.GetPart<BrainPart>().SightRadius = 4;
            Assert.True(MovementSystem.TryMove(maren, village, 1, 0));
            Assert.True(village.MoveEntity(maren, 64, 17));
            string family = AskAbout(corvin);
            Assert.That(family, Does.Contain("last saw Maren").And.Contain("usually works in the southwest"));
            string originalHearsay = AskAbout(resident);
            Assert.That(originalHearsay, Does.Contain("last saw Maren").And.Not.Contain("usually works"));

            var slip = village;
            village = SettlementRuntime.ActiveZone = new Zone("Overworld.10.10.0");
            Assert.True(slip.TryTransferEntityTo(player, village, 5, 5));
            Assert.True(slip.TryTransferEntityTo(resident, village, 5, 4));
            resident.Properties["SettlementId"] = village.ZoneID;
            holt = Person("Scribe", "SilencedHelper", "holt", 6, 5);
            AskHolt();
            ConversationManager.EndConversation();
            Assert.That(AskAbout(resident), Does.Contain("haven't seen").And.Not.Contain("last saw"));
        }
    }
}
