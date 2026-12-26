using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using Application = UnityEngine.Application;

namespace CavesOfOoo.Tests
{
    public sealed class HouseDramaContinueTests
    {
        private EntityFactory _factory;
        private TurnManager _turns;
        private Entity _world;
        private SettlementManager _settlements;
        private Dictionary<string, int> _reputation;
        private List<MessageLog.Entry> _log;
        private List<string> _announcements;
        private int _flash, _serial;

        [SetUp]
        public void SetUp()
        {
            _turns = TurnManager.Active;
            _world = TurnManager.World;
            _settlements = SettlementManager.Current;
            _reputation = PlayerReputation.GetAll();
            _log = MessageLog.GetAllEntries();
            _announcements = MessageLog.GetPendingAnnouncementsSnapshot();
            _flash = MessageLog.FlashStamp;
            _serial = MessageLog.NextSerialValue;
            FactionManager.Initialize();
            ConversationManager.EndConversation();
            ConversationActions.Reset();
            ConversationPredicates.Reset();
            ConversationLoader.LoadAll();
            _factory = new EntityFactory();
            _factory.LoadBlueprints(File.ReadAllText(Path.Combine(
                Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            Bootstrap();
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            ConversationLoader.Reset();
            HouseDramaRuntime.Reset();
            HouseDramaLoader.Reset();
            PlayerReputation.Restore(_reputation);
            MessageLog.Restore(_log, _announcements, _flash, _serial);
            TurnManager.World = _world;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, _turns);
            typeof(SettlementManager).GetProperty(nameof(SettlementManager.Current)).SetValue(null, _settlements);
        }

        // Cold launch registers definitions. Only the village builder or a
        // restored session should supply active families and learned facts.
        private static void Bootstrap()
        {
            HouseDramaRuntime.Reset();
            HouseDramaLoader.LoadAll();
            foreach (var drama in HouseDramaLoader.GetAll())
                HouseDramaRuntime.RegisterDrama(drama);
        }

        private GameSessionState Fresh(string house = "Vex")
        {
            var village = new Zone("family-village");
            var player = new Entity { ID = "traveler", BlueprintName = "Player" };
            player.SetTag("Player");
            player.SetTag("Creature");
            player.AddPart(new RenderPart { DisplayName = "you" });
            player.AddPart(new InventoryPart());
            foreach (var stat in new[] { "Hitpoints", "Speed" })
                player.Statistics[stat] = new Stat { Owner = player, Name = stat, BaseValue = 100, Max = 100 };
            Assert.True(village.AddEntity(player, 1, 1));
            if (house != null)
            {
                Assert.True(new HouseDramaZoneBuilder(house).BuildZone(village, _factory, new System.Random(42)));
                Assert.True(HouseDramaRuntime.IsDramaActive(house));
            }
            var manager = new OverworldZoneManager(_factory, 42);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { village.ZoneID, village } },
                village.ZoneID, new Dictionary<string, List<ZoneConnection>>());
            var turns = new TurnManager();
            turns.RestoreSavedState(1, true, player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = player, Energy = 1000 } });
            var world = new Entity { ID = "world-" + house, BlueprintName = "World" };
            world.SetTag("WorldEntity");
            TurnManager.World = world;
            return GameSessionState.Capture(house ?? "plain", "test", manager, turns, player, world: world);
        }

        [Test]
        public void LoadingAnUnpopulatedWorldCannotIntroduceFamiliesItNeverRegistered()
        {
            HouseDramaRuntime.Reset();
            var empty = Write(Fresh(null));
            Bootstrap();
            Read(empty);
            Assert.IsEmpty(HouseDramaRuntime.GetAllDramaIds());
        }

        [Test]
        public void OnlyTheLoadedMapCanSeedItsFamilies()
        {
            var saved = Write(Fresh());
            Bootstrap();
            var resumed = Read(saved);
            var other = OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(), 64, true);
            const string town = "Overworld.8.16.0";
            Assert.False(other.GetZone(town).GetAllEntities().Any(e => e.HasPart<HouseDramaPart>()));
            Assert.True(resumed.ZoneManager.GetZone(town).GetAllEntities().Any(e => e.HasPart<HouseDramaPart>()));
        }

        private static byte[] Write(GameSessionState state, bool legacy = false)
        {
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            if (!legacy) state.Save(writer);
            else
            {
                // Real graph and session envelope, deliberately before the world
                // binding step. A modern save with false flags is not a legacy save.
                writer.WriteHeader(state.GameVersion);
                writer.WriteCheck("GameSession.Begin");
                writer.Write(SaveWriter.FormatVersion);
                writer.WriteString(state.GameID);
                writer.WriteString(state.GameVersion);
                writer.Write(state.WorldSeed);
                writer.WriteString(state.ActiveZoneID);
                writer.Write(state.SelectedHotbarSlot);
                writer.WriteCheck("Player"); writer.WriteEntityReference(state.Player);
                writer.WriteCheck("World"); writer.WriteEntityReference(state.World);
                writer.WriteCheck("ZoneManager"); SaveGraphSerializer.SaveOverworldZoneManager(state.ZoneManager, writer);
                writer.WriteCheck("TurnManager"); SaveGraphSerializer.SaveTurnManager(state.TurnManager, writer);
                writer.WriteCheck("MessageLog"); SaveGraphSerializer.SaveMessageLog(writer);
                writer.WriteCheck("PlayerReputation"); SaveGraphSerializer.SavePlayerReputation(writer);
                writer.WriteQueuedEntityBodies();
                writer.WriteCheck("GameSession.End");
            }
            return stream.ToArray();
        }

        private GameSessionState Read(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            return GameSessionState.Load(new SaveReader(stream, _factory));
        }

        private static void Talk(GameSessionState state, string npc, params string[] path)
        {
            var speaker = state.ZoneManager.ActiveZone.GetAllEntities().Single(
                e => e.GetPart<HouseDramaPart>()?.NpcId == npc);
            Assert.True(ConversationManager.StartConversation(speaker, state.Player), npc);
            foreach (var next in path)
            {
                int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == next);
                Assert.GreaterOrEqual(index, 0, npc + " → " + next);
                Assert.AreEqual(next != "End", ConversationManager.SelectChoice(index), next);
            }
        }

        [Test]
        public void KessAnswersARefusalWithoutGivingAwayHisBuyers()
        {
            var state = Fresh();
            Talk(state, "kess", "Business", "BusinessPressed", "NoSale");
            StringAssert.Contains("my turn to say no", ConversationManager.CurrentText);
            Assert.IsFalse(state.Player.GetPart<KnowledgePart>()?.Knows("vex.sael.war-camps", 3) == true);
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Vex", "PoisonMerchant"));
        }

        [Test]
        public void CorvinAnswersTheQuestionAboutSaltWithoutGivingAwayTheCellar()
        {
            var state = Fresh("Thresker");
            Talk(state, "corvin", "CraftDecline", "AlternativeSalt", "SecondSource");
            StringAssert.Contains("thread broke", ConversationManager.CurrentText);
            Assert.IsFalse(state.Player.GetPart<KnowledgePart>()?.Knows("thresker.holt.salt-sales", 3) == true);
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "PressCorvin"));
        }

        private static void Hear(GameSessionState state, int through = 3)
        {
            if (through == 0) return;
            Talk(state, "sael", new[] { "Deflects", "Edge", "Opening", "Breaks", "After", "Terms" }
                .Take(through + 3).ToArray());
            ConversationManager.EndConversation();
        }

        private static void Choices(GameSessionState state, bool camps, bool offer)
        {
            void Check(string target, bool expected) =>
                Assert.AreEqual(expected, ConversationManager.VisibleChoices.Any(c => c.Target == target), target);
            Talk(state, "theron");
            Check("LyraGrief", true);
            Check("WarlordTruth", camps);
            ConversationManager.EndConversation();
            Talk(state, "kess");
            Check("Confronted", camps);
            Check("ValdrisOffer", offer);
            ConversationManager.EndConversation();
            Talk(state, "nyla");
            Check("Confrontation", camps && offer);
            ConversationManager.EndConversation();
        }

        [Test]
        public void FieldNotesRecallOnlyTheAccountThisTravelerHasHeard()
        {
            var state = Fresh();
            var player = state.Player;
            KnowledgePart.Teach(player, "vex.valdris.offer", 2);
            Assert.IsEmpty(HouseConversationNotes.Read(player), "a suspicion cannot name a buyer");
            Hear(state, 1);
            Assert.That(HouseConversationNotes.Read(player).Single(), Does.Contain("Sael").And.Contain("spear racks"));
            var saved = Write(state);
            Bootstrap();
            var back = Read(saved);
            CollectionAssert.AreEqual(HouseConversationNotes.Read(player), HouseConversationNotes.Read(back.Player));
            Assert.False(back.Player.GetPart<KnowledgePart>().Knows("vex.valdris.offer", 3));
            Assert.AreEqual(1, HouseConversationNotes.Read(back.Player).Count);
            Assert.IsEmpty(HouseConversationNotes.Read(new Entity()));
        }

        [Test]
        public void EarnedTestimonyAndBothDecisionsSurviveColdContinue()
        {
            var state = Fresh();
            Choices(state, false, false);
            Hear(state);
            Choices(state, true, true);
            var testimony = Write(state);
            Bootstrap();
            var back = Read(testimony);
            Choices(back, true, true);
            Assert.True(HouseConversationNotes.Read(back.Player).Any(s => s.Contains("Valdris")));
            Talk(back, "nyla", "Confrontation", "Awakened");
            ConversationManager.EndConversation();
            Talk(back, "kess", "ValdrisOffer", "DealStruck");
            ConversationManager.EndConversation();
            int cost = HouseDramaRuntime.GetCorruption("Vex");
            Assert.Greater(cost, 0);
            var decisions = Write(back);
            Bootstrap();
            var resumed = Read(decisions);
            Assert.AreEqual("NylaAwakens", HouseDramaRuntime.GetPathTaken("Vex", "TaintedHeir"));
            Assert.AreEqual("SeverKess", HouseDramaRuntime.GetPathTaken("Vex", "PoisonMerchant"));
            Assert.AreEqual(cost, HouseDramaRuntime.GetCorruption("Vex"));
            Talk(resumed, "theron");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "WarlordTruth"));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "AfterSever"));
            ConversationManager.EndConversation();
            Talk(resumed, "kess");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "ValdrisOffer" || c.Target == "Confronted"));
            ConversationManager.EndConversation();
            Talk(resumed, "nyla");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Confrontation"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void ARejectedLoadAndAnotherSlotCannotReplaceOrInheritTheLivingHouse()
        {
            var state = Fresh();
            Hear(state);
            HouseDramaRuntime.AdvancePressurePoint("Vex", "VenomVault", "active", substate: "pending");
            HouseDramaRuntime.ClosePath("Vex", "FounderLetter", "LetterBurned");
            var first = Write(state);
            Bootstrap();
            var other = Write(Fresh("Thresker"));
            var restored = Read(first);
            Assert.True(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.False(HouseDramaRuntime.IsDramaActive("Thresker"));
            var corrupt = (byte[])other.Clone();
            corrupt[corrupt.Length - 1] ^= 1;
            Assert.Catch<System.Exception>(() => Read(corrupt));
            Choices(restored, true, true);
            Read(other);
            Assert.True(HouseDramaRuntime.IsDramaActive("Thresker"));
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.False(HouseDramaRuntime.IsPathClosed("Vex", "FounderLetter", "LetterBurned"));
            var detached = Write(restored);
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"), "Saving a detached world cannot switch slots.");
            var again = Read(detached);
            Assert.AreEqual("pending", HouseDramaRuntime.GetPressurePointSubstate("Vex", "VenomVault"));
            Assert.True(HouseDramaRuntime.IsPathClosed("Vex", "FounderLetter", "LetterBurned"));
            Choices(again, true, true);
        }

        [TestCase("ResolvedSever", "AfterSever", "This morning")]
        [TestCase("ResolvedCompromise", "AfterCompromise", "every morning")]
        [TestCase("ResolvedRebuild", "AfterRebuild", "first batch went")]
        public void ImmediateReturnKeepsTheDecisionWithoutAssumingTimeHasPassed(string ending, string reply, string timeSkip)
        {
            var state = Fresh();
            Hear(state);
            Talk(state, "theron", "WarlordTruth", "TheronResolve", "AskLetter", "LetterShared");
            ConversationManager.EndConversation();
            Talk(state, "nyla", "Confrontation", "Awakened");
            ConversationManager.EndConversation();
            Talk(state, "theron", "FinalChoice", ending);
            ConversationManager.EndConversation();
            int cost = HouseDramaRuntime.GetCorruption("Vex");
            var checkpoint = Write(state);
            Bootstrap();
            var back = Read(checkpoint);
            Talk(back, "theron", reply);
            Assert.That(ConversationManager.CurrentNode.Text, Does.Not.Contain(timeSkip));
            Assert.AreEqual(cost, HouseDramaRuntime.GetCorruption("Vex"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void SeveringBeforeSpeakingToNylaDoesNotInviteRenegotiation()
        {
            var state = Fresh();
            Hear(state);
            Talk(state, "kess", "ValdrisOffer", "DealStruck");
            ConversationManager.EndConversation();
            Talk(state, "nyla");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Confrontation" || c.Target == "NeedsTerms"));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "NewLedger"));
            ConversationManager.EndConversation();
            Talk(state, "kess");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Business" || c.Target == "JungleFear"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void AfterAnInterruptedOfferNylaCanAskForTermsAndSaelCanRepeatThem()
        {
            var state = Fresh();
            Hear(state, 2);
            Talk(state, "theron", "CraftExplain", "VorusLegacy", "AskLetter", "LetterShared");
            ConversationManager.EndConversation();
            var paused = Write(state);
            Bootstrap();
            var back = Read(paused);
            Talk(back, "nyla", "NeedsTerms");
            Assert.That(ConversationManager.CurrentNode.Text, Does.Contain("Sael"));
            ConversationManager.EndConversation();
            Talk(back, "sael", "Terms");
            ConversationManager.EndConversation();
            Talk(back, "nyla");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "NeedsTerms"));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "Confrontation"));
            ConversationManager.EndConversation();
            Talk(back, "nyla", "Confrontation", "Awakened");
            ConversationManager.EndConversation();
            Talk(back, "nyla", "Ambition");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "KessDoubt"));
            ConversationManager.EndConversation();
            Talk(back, "theron", "FinalChoice", "ResolvedRebuild");
            ConversationManager.EndConversation();
            var settled = Write(back);
            Bootstrap();
            var returned = Read(settled);
            Talk(returned, "theron", "AfterRebuild");
            ConversationManager.EndConversation();
            Talk(returned, "nyla");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Sideshift" || c.Target == "KessView"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void LegacyReadingProvesTheLetterWasUncoveredWithoutMakingTheFinalChoice()
        {
            var state = Fresh();
            Hear(state);
            Talk(state, "theron", "CraftExplain", "VorusLegacy", "AskLetter", "LetterShared");
            ConversationManager.EndConversation();
            var old = Write(state, legacy: true);
            Bootstrap();
            var back = Read(old);
            Assert.True(back.Player.GetPart<KnowledgePart>().Knows("vex.vorus.letter", 3));
            Assert.AreEqual("LetterUncovered", HouseDramaRuntime.GetPathTaken("Vex", "FounderLetter"));
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Vex", "PoisonMerchant"));
            Talk(back, "theron", "FinalChoice");
            ConversationManager.EndConversation();
            Talk(back, "kess", "Confronted");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Burned"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void ResolvedHarvestProtectsTheLetterFromKess()
        {
            var state = Fresh();
            Hear(state);
            Talk(state, "theron", "CraftExplain", "KessDemand", "HarvestRefused");
            ConversationManager.EndConversation();
            Assert.True(HouseDramaRuntime.IsPathClosed("Vex", "FounderLetter", "LetterBurned"));
            Talk(state, "kess", "Confronted");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Burned"));
            ConversationManager.EndConversation();
        }

        [TestCase(0)] // Never spoke.
        [TestCase(1)] // Left on Breaks without acknowledging the camps.
        [TestCase(2)] // Reached After but may not have taken its final reply.
        public void LegacyResidentsReturnWithOnlyProvableTestimony(int through)
        {
            var state = Fresh();
            Hear(state, through);
            var old = Write(state, legacy: true);
            Bootstrap();
            var back = Read(old);
            var knowledge = back.Player.GetPart<KnowledgePart>();
            Assert.AreEqual(through >= 1, knowledge?.Knows("vex.sael.war-camps", 3) == true);
            Assert.AreEqual(through >= 2, knowledge?.Knows("vex.valdris.offer", 3) == true);
            Assert.False(HouseDramaRuntime.IsDramaActive("Thresker"));
            Assert.AreEqual(through == 2, HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "competing_merchant_valdris"));
            Choices(back, through == 2, false);
            Hear(back);
            Choices(back, true, true);
        }
    }
}
