using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The Stillleaf Archive, SA.5 (Docs/MIDGAME-STILLLEAF-ARCHIVE.md): the
    /// dedicated adversarial sweep for the whole chain (ADVERSARIAL_TESTING.md
    /// taxonomy) plus hypothesis-driven probes of what a player actually does
    /// that the per-milestone pins never simulated. Each hypothesis is stated
    /// in its docstring; the commit classifies which ran RED first.
    /// </summary>
    public sealed class StillleafArchiveAdversarialTests
    {
        private HotbarSaveFixture scope;
        private EntityFactory factory;
        private OverworldZoneManager manager;
        private Zone quillhold, salt, vault;
        private Entity player, searcher, indexer, cabinet, door, register;

        [SetUp] public void Setup()
        {
            scope = new HotbarSaveFixture(false, false);
            factory = GrovelandsCompositionTests.Factory();
            manager = OverworldZoneManager.CreateDetached(factory, 64);
            quillhold = manager.GetZone(StillleafArchiveContent.QuillholdZoneId);
            salt = manager.GetZone(StillleafSaltVault.ZoneId);
            vault = manager.GetZone(SealedLibraryBuilder.ZoneID);
            searcher = quillhold.GetAllEntities().Single(e => e.ID == StillleafArchiveContent.SearcherId);
            indexer = salt.GetAllEntities().Single(e => e.ID == StillleafSaltVault.IndexerId);
            cabinet = StillleafSaltVault.FindCabinet(salt);
            door = vault.GetAllEntities().Single(e => e.BlueprintName == "SealedLibraryDoor");
            register = vault.GetAllEntities().Single(e => e.ID == StillleafArchive.RegisterId);
            player = factory.CreateEntity("Player");
            StoryletPart.Current = new StoryletPart(); StoryletPart.LocalPlayer = player;
            StillleafArchiveContent.EnsureRegistered();
            PlayerReputation.Set(StillleafCustody.RecensionFaction, 0); PlayerReputation.Set(StillleafCustody.CurationFaction, 0);
            MessageLog.Clear(); Diag.ResetAll();
        }
        [TearDown] public void Teardown() { ConversationManager.EndConversation(); scope.Dispose(); }

        private static Cell Beside(Zone z, Entity e)
        {
            var p = z.GetEntityPosition(e);
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            { if (dx == 0 && dy == 0) continue; var c = z.GetCell(p.x + dx, p.y + dy); if (c != null && !c.BlocksMovement()) return c; }
            Assert.Fail("no free cell beside " + e.BlueprintName); return null;
        }
        private void Leave() { var z = SettlementRuntime.ActiveZone; if (z != null && z.GetEntityCell(player) != null) z.RemoveEntity(player); }
        private void Go(Zone z, Entity beside) { Leave(); var c = Beside(z, beside); Assert.IsTrue(z.AddEntity(player, c.X, c.Y)); SettlementRuntime.ActiveZone = z; }
        private void GoOutsideTheDoor() { Leave(); var d = vault.GetEntityPosition(door); Assert.IsTrue(vault.AddEntity(player, d.x - 1, d.y)); SettlementRuntime.ActiveZone = vault; }
        private void GoTo(Zone z, int x, int y) { Leave(); Assert.IsTrue(z.AddEntity(player, x, y)); SettlementRuntime.ActiveZone = z; }
        private void CarryRegister() { Assert.IsTrue(vault.RemoveEntity(register)); Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(register)); }
        private void CarryKey() { Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(factory.CreateEntity(StillleafArchive.KeyBlueprint))); }
        private void KnowTheWords(int stage = 0)
        { player.SetIntProperty(StillleafArchiveContent.WordsKnown, 1); StoryletPart.Current.StartQuest(new QuestState { QuestId = StillleafArchiveContent.QuestId, CurrentStageIndex = stage }); }
        private int Stage => StoryletPart.Current.GetActiveQuests().Single(q => q.QuestId == StillleafArchiveContent.QuestId).CurrentStageIndex;
        private static int Rep(string f) => PlayerReputation.Get(f);
        private static int Count(string category, string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = category, Kind = kind, Limit = 60 }).Records.Count;
        private static string LastPayload(string category, string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = category, Kind = kind, Limit = 60 }).Records.Last().PayloadJson;
        private Entity Key => cabinet.GetPart<ContainerPart>().Contents.SingleOrDefault(e => e.ID == StillleafSaltVault.KeyId);

        // ════════════════════════════════════════════════════════════
        //   Boundary inputs: nulls and nonsense never throw, never act
        // ════════════════════════════════════════════════════════════

        [Test]
        public void Adversarial_NullsAndNonsense_AreRefusedWithoutThrowing()
        {
            Assert.IsFalse(StillleafArchive.TryInstallVault(null, factory)); Assert.IsFalse(StillleafArchive.TryInstallVault(vault, null));
            Assert.IsFalse(StillleafArchiveContent.TryInstallSearcher(null, factory)); Assert.IsFalse(StillleafArchiveContent.TryInstallSearcher(quillhold, null));
            Assert.IsFalse(StillleafSaltVault.TryInstall(null, factory)); Assert.IsFalse(StillleafSaltVault.TryInstall(salt, null));
            Go(quillhold, searcher);
            Assert.IsFalse(StillleafArchiveContent.CanConversation(null, player, "accept"));
            Assert.IsFalse(StillleafArchiveContent.CanConversation(searcher, null, "accept"));
            Assert.IsFalse(StillleafArchiveContent.CanConversation(searcher, player, null));
            Assert.IsFalse(StillleafArchiveContent.CanConversation(searcher, player, ""));
            Assert.IsFalse(StillleafArchiveContent.TryConversation(searcher, player, "gibberish"));
            Assert.IsFalse(StillleafCustody.TryWorldAction(null, player, vault, StillleafCustody.ResealCommand, out int c1)); Assert.AreEqual(0, c1);
            Assert.IsFalse(StillleafCustody.TryWorldAction(door, null, vault, StillleafCustody.ResealCommand, out _));
            Assert.IsFalse(StillleafCustody.TryWorldAction(door, player, null, StillleafCustody.ResealCommand, out _));
            Assert.IsFalse(StillleafCustody.TryWorldAction(door, player, vault, "NotACommand", out _));
            Assert.AreEqual(0, StoryletPart.Current.GetActiveQuests().Count);
        }

        [Test]
        public void Adversarial_ForeignZonesAreRefusedByName()
        {
            var tine = manager.GetZone("Overworld.13.7.0"); Diag.ResetAll();
            Assert.IsFalse(StillleafArchive.TryInstallVault(tine, factory)); StringAssert.Contains("not_stillleaf_floor", LastPayload("worldgen", "StillleafRegisterRefused"));
            Assert.IsFalse(StillleafArchiveContent.TryInstallSearcher(tine, factory)); StringAssert.Contains("not_quillhold", LastPayload("worldgen", "StillleafSearcherRefused"));
            Assert.IsFalse(StillleafSaltVault.TryInstall(tine, factory)); StringAssert.Contains("not_salt_vault", LastPayload("worldgen", "StillleafIndexerRefused"));
            Assert.IsFalse(tine.GetAllEntities().Any(e => e.BlueprintName.StartsWith("Stillleaf")));
        }

        // ════════════════════════════════════════════════════════════
        //   Cross-actor: only the player's hands count
        // ════════════════════════════════════════════════════════════

        [Test]
        public void Adversarial_AnNpcTakingTheRegister_LearnsNothingForThePlayer_AndAdvancesNothing()
        {
            KnowTheWords(stage: 2); player.SetIntProperty(StillleafArchiveContent.WordsKnown, 0);
            var scribe = quillhold.GetAllEntities().Single(e => e.BlueprintName == "Scribe");
            Assert.IsTrue(vault.RemoveEntity(register)); Assert.IsTrue(scribe.GetPart<InventoryPart>().AddObject(register));
            var taken = GameEvent.New("Taken"); taken.SetParameter("Actor", (object)scribe); taken.SetParameter("Item", (object)register); register.FireEventAndRelease(taken);
            Assert.AreEqual(0, player.GetIntProperty(StillleafArchiveContent.WordsKnown), "the slate is in the scribe's hands, not the player's");
            Assert.AreEqual(2, Stage, "CompleteObjectiveOnTaken's player gate holds");
        }

        [Test]
        public void Adversarial_AnNpcTakingTheKey_AdvancesNothing()
        {
            KnowTheWords(stage: 1); var key = Key; var scribe = salt.GetAllEntities().First(e => e.BlueprintName == "Scribe");
            Assert.IsTrue(cabinet.GetPart<ContainerPart>().RemoveItem(key)); Assert.IsTrue(scribe.GetPart<InventoryPart>().AddObject(key));
            var taken = GameEvent.New("Taken"); taken.SetParameter("Actor", (object)scribe); taken.SetParameter("Item", (object)key); key.FireEventAndRelease(taken);
            Assert.AreEqual(1, Stage);
        }

        [Test]
        public void Adversarial_AHostileSearcherOffersNothing()
        {
            Go(quillhold, searcher);
            PlayerReputation.Set(StillleafCustody.RecensionFaction, -100);
            Assert.IsTrue(FactionManager.IsHostile(searcher, player), "standing this low is hostility on the faction bridge");
            Assert.IsFalse(StillleafArchiveContent.CanConversation(searcher, player, "accept"));
        }

        // ════════════════════════════════════════════════════════════
        //   Out of order: the chain from the wrong end
        // ════════════════════════════════════════════════════════════

        /// <summary>Hypothesis (corrected by the RED run): the vault door is not
        /// breakable, so the only way in is the keeper's key — by the words or by
        /// theft. A thief who never met the Searcher still holds the keeper's slate
        /// once the register is picked up, and the slate carries the last words;
        /// the index should answer them.</summary>
        [Test]
        public void Hypothesis_AThiefWhoNeverHeardTheWords_ReadsThemOffTheSlate_AndTheIndexAnswers()
        {
            Assert.IsFalse(DestructionSystem.IsBreakable(door), "the vault door cannot be broken; the key is the only way in");
            var fp = salt.GetEntityPosition(cabinet); var key = Key; GoTo(salt, Beside(salt, cabinet).X, Beside(salt, cabinet).Y);
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(cabinet, player, salt, "test"));
            Assert.IsTrue(salt.MoveEntity(player, fp.x, fp.y)); Assert.IsTrue(InventorySystem.ExecuteCommand(new PickupCommand(key), player, salt).Success);
            GoOutsideTheDoor();
            Assert.IsFalse(MovementSystem.TryMove(player, vault, 1, 0)); Assert.IsTrue(MovementSystem.TryMove(player, vault, 1, 0));
            var r = vault.GetEntityPosition(register); Assert.IsTrue(vault.MoveEntity(player, r.x, r.y));
            Assert.AreEqual(0, player.GetIntProperty(StillleafArchiveContent.WordsKnown), "never met the Searcher");
            Assert.IsTrue(InventorySystem.ExecuteCommand(new PickupCommand(register), player, vault).Success);
            Assert.AreEqual(1, player.GetIntProperty(StillleafArchiveContent.WordsKnown), "the slate is read on pickup");
            StringAssert.Contains(StillleafArchiveContent.LastWords, string.Join("\n", MessageLog.GetRecent(6)));
            Go(salt, indexer);
            Assert.IsTrue(StillleafSaltVault.CanConversation(indexer, player, "retrieve"));
            Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "retrieve"));
            Assert.IsFalse(StillleafCustody.CanConversation(indexer, player, "file"), "the broken file cannot receive the record");
            Go(quillhold, searcher); Assert.IsTrue(StillleafCustody.CanConversation(searcher, player, "deliver"), "but Quillhold can");
        }

        /// <summary>Hypothesis: breaking the salt file is theft, once, by name;
        /// the spilled key still works, and the journal still advances when the
        /// player takes it, however it was obtained.</summary>
        [Test]
        public void Hypothesis_BreakingTheSaltFile_CostsCurationStandingOnce_AndTheKeyStillWorks()
        {
            KnowTheWords(stage: 1); var key = Key; var fp = salt.GetEntityPosition(cabinet); GoTo(salt, Beside(salt, cabinet).X, Beside(salt, cabinet).Y);
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(cabinet, player, salt, "test"));
            Assert.AreEqual(StillleafFilePart.CurationForABrokenFile, Rep(StillleafCustody.CurationFaction));
            Assert.AreEqual(1, player.GetIntProperty(StillleafFilePart.Broken));
            Assert.IsTrue(salt.GetCell(fp.x, fp.y).Objects.Contains(key));
            Assert.IsTrue(salt.MoveEntity(player, fp.x, fp.y));
            Assert.IsTrue(InventorySystem.ExecuteCommand(new PickupCommand(key), player, salt).Success);
            Assert.AreEqual(2, Stage, "the key objective does not ask how the key was obtained");
            GoOutsideTheDoor();
            Assert.IsFalse(MovementSystem.TryMove(player, vault, 1, 0)); Assert.IsFalse(door.GetPart<LockPart>().IsLocked, "a stolen key is still the key");
            Assert.AreEqual(StillleafFilePart.CurationForABrokenFile, Rep(StillleafCustody.CurationFaction), "charged once");
        }

        [Test]
        public void Adversarial_SomeoneElseBreakingTheFile_CostsThePlayerNothing()
        {
            var scribe = salt.GetAllEntities().First(e => e.BlueprintName == "Scribe");
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(cabinet, scribe, salt, "test"));
            Assert.AreEqual(0, Rep(StillleafCustody.CurationFaction)); Assert.AreEqual(0, player.GetIntProperty(StillleafFilePart.Broken));
        }

        /// <summary>Hypothesis: taking the errand AFTER reading the file and taking
        /// the key must not leave the journal stuck at a stage whose objectives can
        /// never fire again.</summary>
        [Test]
        public void Hypothesis_AcceptingAfterTheWorkIsDone_FastForwardsTheJournal()
        {
            player.SetIntProperty(StillleafArchiveContent.WordsKnown, 1); Go(salt, indexer);
            Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "retrieve"));
            Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "agree"));
            Assert.IsTrue(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cabinet, Key), player, salt).Success);
            Assert.AreEqual(0, StoryletPart.Current.GetActiveQuests().Count, "no journal yet");
            Go(quillhold, searcher);
            Assert.IsTrue(StillleafArchiveContent.TryConversation(searcher, player, "accept"));
            Assert.AreEqual(2, Stage, "file read and key in hand are already done: the journal opens at 'descend'");
        }

        private static bool TintedByArchiveBeacon(Entity owner)
        {
            var beacon = owner.GetPart<QuestBeaconPart>();
            Assert.AreEqual(StillleafArchiveContent.QuestId, beacon?.Quest);
            var render = GameEvent.New("Render");
            render.SetParameter("ColorString", "&w");
            beacon.HandleEvent(render);
            bool tinted = render.GetStringParameter("ColorString", "&w") == beacon.AvailableColor;
            render.Release();
            return tinted;
        }

        [Test]
        public void ReleasingThenDeliveringWithoutAContractCannotRestartTheSearch()
        {
            Go(quillhold, searcher);
            Assert.True(StillleafArchiveContent.TryConversation(searcher, player, "accept"));
            Assert.True(StillleafArchiveContent.TryConversation(searcher, player, "release"));
            Assert.True(StillleafArchiveContent.CanConversation(searcher, player, "accept"), "A release alone is reversible.");
            Assert.AreEqual(QuestCueState.Available, QuestCueStateQuery.Evaluate(searcher, quillhold, player));
            Assert.True(TintedByArchiveBeacon(searcher));
            CarryRegister();
            Assert.True(StillleafArchiveContent.TryConversation(searcher, player, "deliver"));
            Assert.False(StoryletPart.Current.IsQuestCompleted(StillleafArchiveContent.QuestId));
            Assert.False(StillleafArchiveContent.CanConversation(searcher, player, "accept"), "Hollin already has the register.");
            Assert.AreEqual(QuestCueState.None, QuestCueStateQuery.Evaluate(searcher, quillhold, player));
            Assert.False(TintedByArchiveBeacon(searcher));
            Assert.False(StillleafArchiveContent.TryConversation(searcher, player, "accept"));
            Assert.False(StoryletPart.Current.IsQuestActive(StillleafArchiveContent.QuestId));
            Go(salt, indexer);
            Assert.True(StillleafArchiveContent.CanConversation(indexer, player, "report"));
            Assert.False(TintedByArchiveBeacon(indexer));
            Assert.AreEqual(CavesOfOoo.Concerns.ConcernConversation.CueFor(indexer, salt, player),
                QuestCueStateQuery.Evaluate(indexer, salt, player), "Teodra still owns a separate local concern.");
        }

        [Test]
        public void ReportingAnIrreplaceableLossDoesNotOpenAnotherContract()
        {
            KnowTheWords(stage: 2);
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(register, player, vault, "test"));
            Go(quillhold, searcher);
            Assert.AreEqual(QuestCueState.Active, QuestCueStateQuery.Evaluate(searcher, quillhold, player));
            Assert.True(StillleafArchiveContent.TryConversation(searcher, player, "report"));
            Assert.AreEqual(StillleafCustody.OutcomeLost, player.GetIntProperty(StillleafCustody.Outcome));
            Assert.False(TintedByArchiveBeacon(searcher));
            Assert.False(StillleafArchiveContent.TryConversation(searcher, player, "accept"));
            Assert.AreEqual(ClosureState.Refused, StoryletPart.Current.GetClosure(StillleafArchiveContent.QuestId)?.State);
        }

        [Test]
        public void AnUnopenedDrawerDoesNotPrintTheExactWordsTheTravelerCannotYetSay()
        {
            Go(salt, indexer);
            Assert.True(cabinet.GetPart<ContainerPart>().Locked);
            Assert.False(StillleafSaltVault.CanConversation(indexer, player, "retrieve"));
            Assert.That(cabinet.GetPart<ExaminablePart>().GetDescriptionText(), Does.Not.Contain(StillleafArchiveContent.LastWords));
        }

        [Test]
        public void TeodraCanReadTheIndexAfterLosingTheDrawerButCannotOfferToUnlockIt()
        {
            KnowTheWords();
            var other = salt.GetAllEntities().First(e => e.BlueprintName == "Scribe");
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(cabinet, other, salt, "test"));
            Assert.Zero(player.GetIntProperty(StillleafFilePart.Broken));
            Go(salt, indexer);
            Assert.True(ConversationManager.StartConversation(indexer, player));
            var choices = ConversationManager.VisibleChoices;
            int read = Enumerable.Range(0, choices.Count).First(i => choices[i].Actions?.Any(a =>
                a.Key == "StillleafArchive" && a.Value == "retrieve") == true);
            Assert.True(ConversationManager.SelectChoice(read));
            Assert.AreEqual(1, player.GetIntProperty(StillleafSaltVault.FileFound));
            Assert.That(ConversationManager.CurrentText, Does.Not.Contain("we can release the key").IgnoreCase);
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Request"));
        }

        [Test]
        public void AKeyTakenBeforeTheReadingDoesNotHaveToBeDroppedAndTakenAgain()
        {
            KnowTheWords();
            var key = Key;
            var at = salt.GetEntityPosition(cabinet);
            Go(salt, cabinet);
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(cabinet, player, salt, "test"));
            Assert.True(salt.MoveEntity(player, at.x, at.y));
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(key), player, salt).Success);
            Assert.True(StillleafCustody.HasKey(player));
            Assert.Zero(Stage, "The index has not been read.");
            Go(salt, indexer);
            Assert.True(StillleafArchiveContent.TryConversation(indexer, player, "retrieve"));
            Assert.AreEqual(2, Stage, "The key in hand is already out of the drawer.");
            Assert.Zero(player.GetIntProperty(StillleafSaltVault.Terms));
        }

        [TestCase("agree", StillleafCustody.CurationBrokenAgreement, "agreed")]
        [TestCase("bargain", StillleafCustody.CurationBrokenBargain, "custody not promised")]
        public void BreakingTheReleasedDrawerDoesNotEraseEarlierTerms(string choice, int breach, string terms)
        {
            KnowTheWords();
            Go(salt, indexer);
            Assert.True(StillleafArchiveContent.TryConversation(indexer, player, "retrieve"));
            Assert.True(StillleafArchiveContent.TryConversation(indexer, player, choice));
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cabinet, Key), player, salt).Success);
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(cabinet, player, salt, "test"));
            Go(quillhold, searcher);
            CarryRegister();
            Assert.True(StillleafArchiveContent.TryConversation(searcher, player, "deliver"));
            int standing = StillleafFilePart.CurationForABrokenFile + breach;
            Assert.AreEqual(standing, Rep(StillleafCustody.CurationFaction));

            Go(salt, indexer);
            MessageLog.Clear();
            Assert.True(StillleafArchiveContent.TryConversation(indexer, player, "report"));
            string report = string.Join("\n", MessageLog.GetRecent(6));
            Assert.That(report, Does.Not.Contain("Nothing was promised").IgnoreCase);
            Assert.That(report, Does.Contain(terms).IgnoreCase);
            Assert.That(report, Does.Contain("broken").IgnoreCase);
            Assert.AreEqual(standing, Rep(StillleafCustody.CurationFaction));
            Assert.False(StillleafArchiveContent.TryConversation(indexer, player, "report"));
        }

        [Test]
        public void Hypothesis_AcceptingWhileCarryingTheRegister_OpensAtCustody()
        {
            player.SetIntProperty(StillleafSaltVault.FileFound, 1); CarryKey(); CarryRegister(); Go(quillhold, searcher);
            Assert.IsTrue(StillleafArchiveContent.TryConversation(searcher, player, "accept"));
            Assert.AreEqual(3, Stage);
            Assert.IsTrue(StillleafCustody.CanConversation(searcher, player, "deliver"));
        }

        // ════════════════════════════════════════════════════════════
        //   Lost participants
        // ════════════════════════════════════════════════════════════

        /// <summary>Hypothesis: a destroyed register must close the chain, not
        /// leave it dangling: both residents can be told, nothing is paid, and
        /// the journal is removed rather than failed.</summary>
        [Test]
        public void Hypothesis_ADestroyedRegister_ClosesTheChainOnReport()
        {
            KnowTheWords(stage: 2);
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(register, player, vault, "test"));
            Assert.AreEqual(1, player.GetIntProperty(StillleafRegisterPart.Destroyed));
            Go(quillhold, searcher);
            Assert.IsTrue(StillleafCustody.CanConversation(searcher, player, "report"));
            Assert.IsTrue(StillleafArchiveContent.TryConversation(searcher, player, "report"));
            Assert.AreEqual(StillleafCustody.OutcomeLost, player.GetIntProperty(StillleafCustody.Outcome));
            Assert.IsFalse(StoryletPart.Current.IsQuestActive(StillleafArchiveContent.QuestId)); Assert.IsFalse(StoryletPart.Current.IsQuestFailed(StillleafArchiveContent.QuestId));
            Assert.AreEqual(ClosureState.Refused, StoryletPart.Current.GetClosure(StillleafArchiveContent.QuestId)?.State, "ES.1: a reported loss is a spoken end");
            StringAssert.Contains("Destroyed", string.Join("\n", MessageLog.GetRecent(6)));
            Assert.IsFalse(StillleafCustody.CanConversation(searcher, player, "report"), "told once");
            Assert.True(ConversationManager.StartConversation(searcher, player));
            StringAssert.Contains("kept the map", ConversationManager.CurrentText);
            ConversationManager.EndConversation();
            Assert.AreEqual("unrelated", FirstHourGuidance.Describe(searcher, player, StillleafSaltVault.ConversationId, "Start", "unrelated"));
            Go(salt, indexer);
            Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "report"));
            StringAssert.Contains("destroyed", string.Join("\n", MessageLog.GetRecent(6)));
            Assert.True(ConversationManager.StartConversation(indexer, player));
            StringAssert.Contains("ink stain", ConversationManager.CurrentText);
            ConversationManager.EndConversation();
            Assert.AreEqual(0, Rep(StillleafCustody.RecensionFaction)); Assert.AreEqual(0, Rep(StillleafCustody.CurationFaction));
            GoOutsideTheDoor(); CarryKey(); MovementSystem.TryMove(player, vault, 1, 0);
            Assert.IsFalse(StillleafCustody.TryWorldAction(door, player, vault, StillleafCustody.ResealCommand, out _), "nothing left to seal in");
        }

        [Test]
        public void Adversarial_ADeadSearcherAfterAcceptance_CustodyStillCompletes_ButSheCannotBeTold()
        {
            Go(quillhold, searcher); Assert.IsTrue(StillleafArchiveContent.TryConversation(searcher, player, "accept"));
            searcher.SetStatValue("Hitpoints", 0);
            Go(salt, indexer); CarryRegister(); cabinet.GetPart<ContainerPart>().Locked = false;
            Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "file"));
            Assert.IsTrue(StoryletPart.Current.IsQuestCompleted(StillleafArchiveContent.QuestId));
            Go(quillhold, searcher); Assert.IsFalse(StillleafCustody.CanConversation(searcher, player, "report"));
        }

        [Test]
        public void Adversarial_ADeadIndexerAfterRelease_TheKeyIsStillTakeable()
        {
            KnowTheWords(); Go(salt, indexer);
            Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "retrieve")); Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "agree"));
            indexer.SetStatValue("Hitpoints", 0);
            Assert.IsTrue(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cabinet, Key), player, salt).Success);
            Assert.AreEqual(2, Stage);
        }

        [Test]
        public void Adversarial_ADeadPlayerChangesNothing()
        {
            Go(quillhold, searcher); player.SetStatValue("Hitpoints", 0);
            Assert.IsFalse(StillleafArchiveContent.CanConversation(searcher, player, "accept"));
            GoOutsideTheDoor(); CarryKey(); door.GetPart<LockPart>().IsLocked = false; door.GetPart<PhysicsPart>().Solid = false;
            Assert.IsFalse(StillleafCustody.TryWorldAction(door, player, vault, StillleafCustody.ResealCommand, out _));
            StringAssert.Contains("no_actor", LastPayload("quest", "StillleafArchiveRejected"));
        }

        // ════════════════════════════════════════════════════════════
        //   Anti-exploit
        // ════════════════════════════════════════════════════════════

        /// <summary>Hypothesis: putting the register into the unlocked salt file by
        /// hand is not filing — no outcome, no standing — and it can be taken back.</summary>
        [Test]
        public void Hypothesis_ManualPlacementInTheSaltFileIsNotFiling()
        {
            KnowTheWords(); Go(salt, indexer);
            Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "retrieve")); Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "agree"));
            Assert.IsTrue(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cabinet, Key), player, salt).Success);
            CarryRegister();
            Assert.IsTrue(InventorySystem.ExecuteCommand(new PutInContainerCommand(cabinet, register), player, salt).Success);
            Assert.AreEqual(0, player.GetIntProperty(StillleafCustody.Outcome)); Assert.AreEqual(0, Rep(StillleafCustody.CurationFaction));
            Assert.IsFalse(StillleafCustody.CanConversation(indexer, player, "file"), "not in hand");
            Assert.IsTrue(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cabinet, register), player, salt).Success);
            Assert.IsTrue(StillleafCustody.CanConversation(indexer, player, "file"));
        }

        [Test]
        public void Adversarial_AnImpostorRegisterIsNotTheRecord()
        {
            var fake = factory.CreateEntity(StillleafArchive.RegisterBlueprint); Assert.IsNotNull(fake);
            Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(fake));
            Go(quillhold, searcher); Assert.IsFalse(StillleafCustody.CanConversation(searcher, player, "deliver"));
            Go(salt, indexer); Assert.IsFalse(StillleafCustody.CanConversation(indexer, player, "file"));
            Assert.AreEqual(0, Rep(StillleafCustody.RecensionFaction));
        }

        [TestCase("oldCover")]
        [TestCase("slate")]
        [TestCase("returned")]
        [TestCase("lost")]
        public void BreakingAfterFilingPreservesTheOriginalAndDoesNotBuyAnotherEnding(string next)
        {
            Go(salt, indexer); CarryRegister();
            var cover = register.GetPart<ExaminablePart>();
            string original = cover.GetDescriptionText();
            Assert.True(StillleafCustody.TryConversation(indexer, player, "file"));
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(cabinet, player, salt, "test"));
            Assert.True(salt.GetAllEntities().Contains(register));
            if (next == "oldCover")
                cover.Text = "The Stillleaf register, filed beside its keeper's line, unread. Status: continuing.";
            if (next == "slate" || next == "oldCover") Assert.AreEqual(original, cover.GetDescriptionText());
            if (next == "lost") Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(register, player, salt, "test"));
            else
            {
                Assert.True(salt.RemoveEntity(register));
                Assert.True(player.GetPart<InventoryPart>().AddObject(register));
            }
            Go(quillhold, searcher);
            Assert.False(StillleafCustody.CanConversation(searcher, player, "deliver"));
            Assert.True(StillleafCustody.TryConversation(searcher, player, "report"));
            Assert.That(MessageLog.GetRecent(1).Single(), Does.Contain(next == "lost" ? "destroyed" : "broke the file"));
            Assert.False(StillleafCustody.CanConversation(searcher, player, "report"));
            Assert.AreEqual(StillleafCustody.OutcomeFiled, player.GetIntProperty(StillleafCustody.Outcome));
            Assert.AreEqual(2, Rep(StillleafCustody.CurationFaction));
            Assert.Zero(Rep(StillleafCustody.RecensionFaction));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WatchingTheRecordGoInSupersedesAnEmptyVisit(bool oldSave)
        {
            KnowTheWords(); Go(salt, indexer);
            Assert.True(StillleafArchiveContent.TryConversation(indexer, player, "retrieve"));
            Assert.True(StillleafArchiveContent.TryConversation(indexer, player, "agree"));
            manager.SetActiveZone(salt);
            Go(salt, cabinet);
            var cell = salt.GetEntityCell(cabinet);
            cell.IsVisible = cell.Explored = true;
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cabinet, Key), player, salt).Success);
            const string visit = "Storage.LastEmpty." + StillleafSaltVault.CabinetId;
            Assert.True(player.Properties.ContainsKey(visit));
            bool SaysEmpty()
            {
                var lines = new System.Collections.Generic.List<string>();
                StateReader.CollectMenuStatus(cabinet, salt, cell, player, lines);
                return lines.Contains("Empty when you last checked.");
            }
            Assert.True(SaysEmpty());
            CarryRegister(); Go(salt, indexer);
            Assert.True(StillleafCustody.TryConversation(indexer, player, "file"));
            if (oldSave) player.Properties[visit] = "";
            else Assert.False(player.Properties.ContainsKey(visit), "superseded at successful filing");
            Assert.False(SaysEmpty(), "the viewer knows what went in");
            Assert.AreEqual(oldSave, player.Properties.ContainsKey(visit), "reading does not mutate memory");
        }

        [Test]
        public void FilingCannotLockSomeoneElsesPropertyInTheDrawer()
        {
            KnowTheWords(); Go(salt, indexer);
            Assert.True(StillleafArchiveContent.TryConversation(indexer, player, "retrieve"));
            Assert.True(StillleafArchiveContent.TryConversation(indexer, player, "agree"));
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cabinet, Key), player, salt).Success);
            CarryRegister();
            var sap = factory.CreateEntity("BogSap");
            var pack = player.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(sap));
            var drawer = cabinet.GetPart<ContainerPart>();
            int capacity = drawer.MaxItems;
            Assert.True(StillleafCustody.CanConversation(indexer, player, "file"));
            Assert.True(InventorySystem.ExecuteCommand(new PutInContainerCommand(cabinet, sap), player, salt).Success);
            Assert.False(StillleafCustody.TryConversation(indexer, player, "file"), "the prior offer is stale");
            Assert.True(ConversationManager.StartConversation(indexer, player));
            var rows = ConversationManager.VisibleChoices;
            Assert.False(rows.Any(c => c.Target == "Filed"));
            var read = rows.Single(c => c.Target == "ClearDrawer");
            Assert.True(ConversationManager.SelectChoice(rows.ToList().IndexOf(read)));
            ConversationManager.EndConversation();
            Assert.True(pack.Contains(register));
            Assert.AreSame(sap, drawer.Contents.Single());
            Assert.False(drawer.Locked);
            Assert.AreEqual(capacity, drawer.MaxItems);
            Assert.Zero(player.GetIntProperty(StillleafCustody.Outcome));
            Assert.Zero(Rep(StillleafCustody.CurationFaction));
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(cabinet, sap), player, salt).Success);
            Assert.True(StillleafCustody.TryConversation(indexer, player, "file"));
            Assert.True(pack.Contains(sap));
            Assert.True(drawer.Locked);
            Assert.AreSame(register, drawer.Contents.Single());
            Assert.AreEqual(10, Rep(StillleafCustody.CurationFaction));
        }

        [Test]
        public void Adversarial_FilingWithTheKeyStillInside_MakesRoomForTheRecord()
        {
            // The door was broken instead of unlocked, so the key was never taken.
            Go(salt, indexer); CarryRegister(); cabinet.GetPart<ContainerPart>().Locked = false;
            Assert.AreEqual(1, cabinet.GetPart<ContainerPart>().Contents.Count);
            Assert.IsTrue(StillleafArchiveContent.TryConversation(indexer, player, "file"));
            Assert.AreEqual(2, cabinet.GetPart<ContainerPart>().Contents.Count); Assert.IsTrue(cabinet.GetPart<ContainerPart>().Locked);
        }

        // ════════════════════════════════════════════════════════════
        //   Save/load reach
        // ════════════════════════════════════════════════════════════

        [Test]
        public void Adversarial_SaveLoad_PlayerChainStateRoundTrips()
        {
            player.SetIntProperty(StillleafArchiveContent.WordsKnown, 1); player.SetIntProperty(StillleafSaltVault.FileFound, 1);
            player.SetIntProperty(StillleafSaltVault.Terms, StillleafSaltVault.TermsBargained); player.SetIntProperty(StillleafCustody.Outcome, StillleafCustody.OutcomeResealed);
            player.SetIntProperty(StillleafCustody.ToldIndexer, 1);
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(player);
            Assert.AreEqual(1, loaded.GetIntProperty(StillleafArchiveContent.WordsKnown)); Assert.AreEqual(1, loaded.GetIntProperty(StillleafSaltVault.FileFound));
            Assert.AreEqual(StillleafSaltVault.TermsBargained, loaded.GetIntProperty(StillleafSaltVault.Terms));
            Assert.AreEqual(StillleafCustody.OutcomeResealed, loaded.GetIntProperty(StillleafCustody.Outcome)); Assert.AreEqual(1, loaded.GetIntProperty(StillleafCustody.ToldIndexer));
        }

        [Test]
        public void Adversarial_SaveLoad_ResealedDoorStaysSealed_AndLatchesSurvive()
        {
            GoOutsideTheDoor(); CarryKey(); MovementSystem.TryMove(player, vault, 1, 0);
            Assert.IsTrue(StillleafCustody.TryWorldAction(door, player, vault, StillleafCustody.ResealCommand, out _));
            var loadedDoor = PartRoundTripHelper.RoundTripEntityViaTokenGraph(door);
            Assert.IsTrue(loadedDoor.GetPart<LockPart>().IsLocked); Assert.AreEqual(SealedLibraryBuilder.KeyID, loadedDoor.GetPart<LockPart>().KeyId);
            Assert.IsTrue(loadedDoor.GetPart<SealedLibraryBarrierPart>().IsClosed);
            Assert.AreEqual(1, loadedDoor.GetIntProperty("StillleafRegisterInstalled"), "the register latch outlives the session");
        }

        [Test]
        public void Adversarial_SaveLoad_TheSaltFileKeepsItsLockAndItsKey()
        {
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(cabinet);
            var container = loaded.GetPart<ContainerPart>();
            Assert.IsTrue(container.Locked);
            Assert.AreEqual(1, container.Contents.Count, "the filed key travels with the file");
            Assert.AreEqual(SealedLibraryBuilder.KeyID, container.Contents[0].GetPart<KeyPart>()?.KeyId);
            Assert.AreEqual("key", container.Contents[0].GetPart<CompleteObjectiveOnTaken>()?.Objective);
            Assert.IsNotNull(loaded.GetPart<StillleafFilePart>());
        }

        [Test]
        public void Adversarial_SaveLoad_ResidentsKeepIdentityAndVoice()
        {
            var s = PartRoundTripHelper.RoundTripEntityViaTokenGraph(searcher); var i = PartRoundTripHelper.RoundTripEntityViaTokenGraph(indexer);
            Assert.AreEqual(StillleafArchiveContent.SearcherId, s.ID); Assert.AreEqual("searcher", s.GetPart<StillleafResidentPart>()?.ResidentId);
            Assert.AreEqual(StillleafArchiveContent.ConversationId, s.GetPart<ConversationPart>()?.ConversationID);
            Assert.AreEqual(StillleafSaltVault.IndexerId, i.ID); Assert.AreEqual("indexer", i.GetPart<StillleafResidentPart>()?.ResidentId);
            Assert.AreEqual(StillleafSaltVault.ConversationId, i.GetPart<ConversationPart>()?.ConversationID);
            Assert.IsTrue(ConversationActions.IsRegistered("StillleafArchive"), "OnAfterLoad re-registered the verbs");
        }

        [Test]
        public void Adversarial_SaveLoad_ADeliveredRegisterStaysSealed()
        {
            Go(quillhold, searcher); CarryRegister();
            Assert.IsTrue(StillleafArchiveContent.TryConversation(searcher, player, "deliver"));
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(register);
            Assert.IsFalse(loaded.GetPart<PhysicsPart>().Takeable); StringAssert.Contains("sealed", loaded.GetPart<RenderPart>().DisplayName);
            Assert.IsNotNull(loaded.GetPart<StillleafRegisterPart>()); Assert.AreEqual("register", loaded.GetPart<CompleteObjectiveOnTaken>()?.Objective);
        }

        // ════════════════════════════════════════════════════════════
        //   Diag contracts
        // ════════════════════════════════════════════════════════════

        [Test]
        public void Adversarial_EveryRejectionNamesAReason_AndNeverClaimsSuccess()
        {
            Go(quillhold, searcher); Diag.ResetAll();
            Assert.IsFalse(StillleafArchiveContent.TryConversation(searcher, player, "deliver"));
            Assert.IsFalse(StillleafArchiveContent.TryConversation(searcher, player, "release"));
            Go(salt, indexer);
            Assert.IsFalse(StillleafArchiveContent.TryConversation(indexer, player, "retrieve"));
            Assert.IsFalse(StillleafArchiveContent.TryConversation(indexer, player, "agree"));
            var rejected = DiagQuery.Apply(new DiagQuery.Filter { Category = "quest", Kind = "StillleafArchiveRejected", Limit = 60 }).Records;
            Assert.AreEqual(4, rejected.Count);
            foreach (var r in rejected) StringAssert.Contains("\"reason\"", r.PayloadJson);
            Assert.AreEqual(0, Count("quest", "StillleafArchiveApplied"));
        }
    }
}
