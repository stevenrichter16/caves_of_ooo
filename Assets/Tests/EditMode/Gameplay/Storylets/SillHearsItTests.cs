using System.Linq;
using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;
using Application = UnityEngine.Application;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Docs/FELLING-W1-W2-PLAN.md SM7 — the Sill inciting storylet. Canon:
    /// "Start: Sill hears sari... sari... for the first time... An elder
    /// goes pale at a sound from a story" (Lore/History/06_Plot.md:176,
    /// 03_History.md:184). The first non-quest storylet ever to fire —
    /// all 11 previously-shipped storylet files carry Quest.Stages, so
    /// pass 1A (StoryletPart.OnTickEnd) had never actually run on
    /// anything before this.
    /// </summary>
    public class SillHearsItTests
    {
        private NarrativeStatePart _narrativeState;
        private StoryletPart _storyletPart;

        [SetUp]
        public void SetUp()
        {
            StoryletRegistry.Reset();
            ConversationPredicates.Reset();
            MessageLog.Clear();

            _narrativeState = new NarrativeStatePart();
            NarrativeStatePart.Current = _narrativeState;

            _storyletPart = new StoryletPart();
            _narrativeState.RegisterReactor(_storyletPart);

            SettlementRuntime.ActiveZone = null;
        }

        [TearDown]
        public void TearDown()
        {
            NarrativeStatePart.Current = null;
            StoryletPart.Current = null;
            StoryletRegistry.Reset();
            ConversationPredicates.Reset();
            ConversationLoader.Reset();
            MessageLog.Clear();
            SettlementRuntime.Reset();
        }

        private void Tick() => _storyletPart.OnTickEnd(_narrativeState);

        private static void LoadTheShippedStorylet()
        {
            string path = Path.Combine(Application.dataPath,
                "Resources/Content/Data/Storylets/SillHearsIt.json");
            StoryletRegistry.LoadFromJson(File.ReadAllText(path));
        }

        // ════════════════════════════════════════════════════════════
        // 1. The predicate itself
        // ════════════════════════════════════════════════════════════

        [Test]
        public void IfPlayerInZone_TrueWhenActiveZoneMatches()
        {
            SettlementRuntime.ActiveZone = new Zone("Overworld.10.10.0");
            Assert.IsTrue(ConversationPredicates.Evaluate(
                "IfPlayerInZone", null, null, "Overworld.10.10.0"));
        }

        [Test]
        public void IfPlayerInZone_FalseInADifferentZone()
        {
            SettlementRuntime.ActiveZone = new Zone("Overworld.7.8.0");
            Assert.IsFalse(ConversationPredicates.Evaluate(
                "IfPlayerInZone", null, null, "Overworld.10.10.0"));
        }

        [Test]
        public void IfPlayerInZone_FalseWhenActiveZoneIsNull()
        {
            // Adversarial: pre-bootstrap / test context — must not throw.
            SettlementRuntime.ActiveZone = null;
            Assert.DoesNotThrow(() => ConversationPredicates.Evaluate(
                "IfPlayerInZone", null, null, "Overworld.10.10.0"));
            Assert.IsFalse(ConversationPredicates.Evaluate(
                "IfPlayerInZone", null, null, "Overworld.10.10.0"));
        }

        // ════════════════════════════════════════════════════════════
        // 2. The shipped storylet fires, once, only in Sill
        // ════════════════════════════════════════════════════════════

        [Test]
        public void SillHearsIt_FiresOnceThePlayerIsInSill()
        {
            LoadTheShippedStorylet();
            SettlementRuntime.ActiveZone = new Zone(WorldMap.StartingZoneID);

            Tick();

            StringAssert.Contains("elder", MessageLog.GetLast() ?? "");
            StringAssert.Contains("water", MessageLog.GetLast() ?? "",
                "the line names the sound's source without naming the word itself — matching the register's own reluctance to say it plainly");
            Assert.AreEqual(1, _narrativeState.GetFact("sill_sari_heard"));
            Assert.IsTrue(_storyletPart.HasFired("SillHearsIt"));
        }

        [Test]
        public void SillHearsIt_DoesNotFireInAnyOtherZone()
        {
            // Counter-check: identical setup, different zone.
            LoadTheShippedStorylet();
            SettlementRuntime.ActiveZone = new Zone("Overworld.7.8.0"); // Gantry

            Tick();

            Assert.IsNull(MessageLog.GetLast());
            Assert.AreEqual(0, _narrativeState.GetFact("sill_sari_heard"));
            Assert.IsFalse(_storyletPart.HasFired("SillHearsIt"));
        }

        [Test]
        public void SillHearsIt_IsOneShot_NeverFiresTwice()
        {
            LoadTheShippedStorylet();
            SettlementRuntime.ActiveZone = new Zone(WorldMap.StartingZoneID);

            Tick();
            MessageLog.Clear();
            Tick(); // still in Sill, still passes the trigger

            Assert.IsNull(MessageLog.GetLast(), "a one-shot storylet must not fire a second time");
        }

        [Test]
        public void SillHearsIt_PlayerNeverVisitsSill_NeverFiresAndNoOrphanState()
        {
            // Adversarial: this is not a quest — never firing must leave
            // no dangling quest state, just an unset fact.
            LoadTheShippedStorylet();
            SettlementRuntime.ActiveZone = new Zone("Overworld.7.8.0");

            for (int i = 0; i < 5; i++) Tick();

            Assert.AreEqual(0, _narrativeState.GetFact("sill_sari_heard"));
            Assert.IsFalse(_storyletPart.HasFired("SillHearsIt"));
            Assert.AreEqual(0, _storyletPart.GetActiveQuests().Count);
        }

        // ════════════════════════════════════════════════════════════
        // 3. Adversarial — fact/fired-flag are two stores; must not desync
        // ════════════════════════════════════════════════════════════

        [Test]
        public void Adversarial_FactAlreadySetWithoutFiredFlag_DoesNotReFireTheMessage()
        {
            // The save-reach case: a hand-built world state (or a future
            // migration) could set the fact without the OneShot flag
            // having ever been recorded. The trigger predicate reads the
            // fact and would pass again — OneShot must still hold, because
            // it is checked BEFORE Triggers, independent of fact state.
            LoadTheShippedStorylet();
            _narrativeState.SetFact("sill_sari_heard", 1); // fact present...
            _storyletPart.MarkFired("SillHearsIt");        // ...and so is the flag, as it should be together
            SettlementRuntime.ActiveZone = new Zone(WorldMap.StartingZoneID);

            Tick();

            Assert.IsNull(MessageLog.GetLast(),
                "already-fired must win regardless of what the fact store says");
        }

    }

    public class SillSoundDialogueTests
    {
        private HotbarSaveFixture scope;
        private OverworldZoneManager manager;
        private EntityFactory factory;
        private Zone town;
        private Entity player, scribe, elder;

        [SetUp]
        public void SetUp()
        {
            scope = new HotbarSaveFixture(false, false);
            factory = GrovelandsCompositionTests.Factory();
            manager = OverworldZoneManager.CreateDetached(factory, 65, true);
            town = manager.GetZone(WorldMap.StartingZoneID);
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            ConversationLoader.LoadAll();
            player = factory.CreateEntity("Player");
            StoryletPart.LocalPlayer = player;
            NarrativeStatePart.Current = new NarrativeStatePart();
            scribe = town.GetReadOnlyEntitiesWithPart<ConversationPart>().Single(e => e.BlueprintName == "Scribe"
                && e.GetProperty("SettlementId") == town.ZoneID && e.GetPart<ConversationPart>().ConversationID == "Scribe_1");
            elder = town.GetReadOnlyEntitiesWithPart<ConversationPart>().Single(e => e.BlueprintName == "Elder"
                && e.GetProperty("SettlementId") == town.ZoneID);
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            scope.Dispose();
        }

        private void Visit(Entity resident)
        {
            ConversationManager.EndConversation();
            var cell = town.GetEntityCell(resident);
            var previous = manager.CachedZones.Values.FirstOrDefault(zone => zone.GetEntityCell(player) != null);
            if (previous != null) Assert.True(previous.RemoveEntity(player));
            Assert.True(town.AddEntity(player, cell.X + (cell.X == Zone.Width - 1 ? -1 : 1), cell.Y));
            Assert.True(ConversationManager.StartConversation(resident, player));
        }

        private static int Row(string action) => ConversationManager.VisibleChoices.ToList().FindIndex(
            c => c.GetAction("SillSoundDialogue") == action);

        private static void Choose(string action)
        {
            int row = Row(action);
            Assert.GreaterOrEqual(row, 0, action);
            Assert.True(ConversationManager.SelectChoice(row));
        }

        private static void Back()
        {
            int row = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == "Start");
            Assert.GreaterOrEqual(row, 0);
            Assert.True(ConversationManager.SelectChoice(row));
        }

        [Test]
        public void ScribeConversation_GainsTheSariTopic_OnlyAfterTheFactIsSet()
        {
            Visit(scribe);
            Assert.AreEqual(-1, Row("offer"));
            NarrativeStatePart.Current.SetFact("sill_sari_heard", 1);
            ConversationManager.RefreshVisibleChoices();
            Choose("offer");
            Assert.That(ConversationManager.CurrentText, Does.Contain("what part of the day"));
            Back();
            Assert.True(SillSoundAccount.CanBegin(player), "Asking or declining does not make a promise.");
            Assert.That(ConversationManager.VisibleChoices.Any(c => c.Target == "Explain"));
            Choose("offer");
            Choose("begin");
            Back();
            Assert.AreEqual(-1, Row("offer"));
            Assert.AreEqual(-1, Row("report"));
            Choose("waiting");
            Assert.That(ConversationManager.CurrentText, Does.Contain("when it suits you"));
        }

        [Test]
        public void ScribeConversation_SariTopic_IsSillsScribeOnly()
        {
            NarrativeStatePart.Current.SetFact("sill_sari_heard", 1);
            var visitor = factory.CreateEntity("Scribe");
            visitor.GetPart<ConversationPart>().ConversationID = "Scribe_1";
            visitor.Properties["SettlementId"] = "Overworld.7.8.0";
            Assert.True(town.AddEntity(visitor, 20, 12));
            Visit(visitor);
            Assert.AreEqual(-1, Row("offer"));
            Visit(scribe);
            Choose("offer");
            int begin = Row("begin");
            Assert.GreaterOrEqual(begin, 0);
            Assert.True(town.RemoveEntity(scribe));
            Assert.True(ConversationManager.SelectChoice(begin));
            Assert.AreEqual("AboutTheSound", ConversationManager.CurrentNode.ID);
            Assert.True(SillSoundAccount.CanBegin(player), "Losing the speaker invalidates even a displayed acceptance.");
        }

        [Test]
        public void AnInvitationCannotBeOfferedFromAnotherTravelersLedger()
        {
            NarrativeStatePart.Current.SetFact("sill_sari_heard", 1);
            Visit(scribe);
            Choose("offer");
            Choose("begin");

            Assert.True(town.RemoveEntity(player));
            player = factory.CreateEntity("Player");
            StoryletPart.LocalPlayer = player;
            Visit(scribe);
            Assert.True(SillSoundAccount.CanBegin(player), "The second traveler has made no promise.");
            Assert.AreEqual(-1, Row("offer"));
            Assert.AreEqual(-1, Row("waiting"));
            Assert.AreEqual(-1, Row("read"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AnAwayTravelersPromiseRetainsTheOriginalScribeWhenSillWouldOtherwiseUnload(bool promise)
        {
            // The archived seed-65 opening also has a settling deposit that keeps its
            // zone alive. Isolate an older town graph with just the real resident.
            Assert.True(town.RemoveEntity(scribe));
            manager = OverworldZoneManager.CreateDetached(factory, 65, false);
            town = new Zone(WorldMap.StartingZoneID);
            Assert.True(town.AddEntity(scribe, 20, 12));
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            NarrativeStatePart.Current.SetFact("sill_sari_heard", 1);
            Visit(scribe);
            Choose("offer");
            if (promise) Choose("begin");
            else Back();
            ConversationManager.EndConversation();

            var away = new Zone("Overworld.11.10.0");
            Assert.True(town.RemoveEntity(player));
            Assert.True(away.AddEntity(player, 40, 12));
            manager.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            // Fetching a village after its temporary purification lapses normally
            // evicts it and generates a new graph on the player's return.
            var well = manager.SettlementManager.GetSite(town.ZoneID, SettlementSiteDefinitions.MainWellSiteId);
            well.Stage = RepairStage.TemporarilyPurified;
            well.RelapseAtTurn = 10;
            manager.SetTurnProvider(() => 11);
            var returned = manager.GetZone(town.ZoneID);
            Assert.NotNull(returned);
            Assert.AreEqual(RepairStage.Fouled, well.Stage);
            Assert.AreEqual(promise, ReferenceEquals(town, returned));
            if (!promise) return;

            manager.SetActiveZone(returned);
            SettlementRuntime.ActiveZone = returned;
            Visit(scribe);
            Choose("waiting");
            Assert.AreEqual("SoundWaiting", ConversationManager.CurrentNode.ID);
        }

        [TestCase("Elder_Well_1")]
        [TestCase("Elder_1")]
        public void ElderGivesTheRiverVersionAndNamesOnlyAPresentLocalScribe(string conversation)
        {
            elder.GetPart<ConversationPart>().ConversationID = conversation;
            Visit(elder);
            Assert.AreEqual(-1, Row("elder"));
            NarrativeStatePart.Current.SetFact("sill_sari_heard", 1);
            ConversationManager.RefreshVisibleChoices();
            Choose("elder");
            Assert.That(ConversationManager.CurrentText, Does.Contain("old river story").And.Contain("couldn't tell you"));
            Choose("scribe-directions");
            Assert.That(ConversationManager.CurrentText, Does.Contain(scribe.GetProperty("LocalPersonalName")));
            Back();
            Choose("elder");
            int row = Row("scribe-directions");
            Assert.GreaterOrEqual(row, 0);
            Assert.True(town.RemoveEntity(scribe));
            Assert.True(ConversationManager.SelectChoice(row));
            Assert.AreEqual("SillRiverStory", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, Row("scribe-directions"));
            Assert.True(SillSoundAccount.CanBegin(player));
        }

        [Test]
        public void ActualFutureHearingCanBeWithheldFiledAndReadBackByItsScribe()
        {
            NarrativeStatePart.Current.SetFact("sill_sari_heard", 1);
            Visit(scribe);
            int purse = TradeSystem.GetDrams(player);
            Choose("offer");
            Choose("begin");
            ConversationManager.EndConversation();

            var away = manager.GetZone("Overworld.11.10.0");
            manager.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
            Assert.True(town.RemoveEntity(player));
            Assert.True(away.AddEntity(player, 40, 12));
            // A genuine new arrival line is the evidence. Loading, asking about the story,
            // or presenting a manuscript would not write this observation.
            NarrativeStatePart.Current.SetFact(UrquPressure.StoryFact, 1);
            Assert.Greater(UrquPressure.OnZoneEntered(player, away), 0);
            string actual = SillSoundAccount.Observation(player);
            Assert.IsNotEmpty(actual);
            // The mutual promise is its own record, even if the introductory
            // town fact is absent on restore.
            NarrativeStatePart.Current.ClearFact("sill_sari_heard");

            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            Visit(scribe);
            Choose("report");
            Assert.That(ConversationManager.CurrentText, Does.Contain(actual));
            Back();
            Assert.True(SillSoundAccount.CanFile(player, scribe));
            Assert.AreEqual(-1, Row("read"));
            Assert.IsFalse(ConversationActions.TryExecute("SillSoundDialogue", scribe, player, "file"), "Filing requires the preview node.");
            Choose("report");
            Choose("file");
            Assert.That(ConversationManager.CurrentText, Does.Contain(actual).And.Contain("unknown"));
            Back();
            Assert.AreEqual(-1, Row("report"));
            Assert.AreEqual(-1, Row("offer"));
            Choose("read");
            Assert.That(ConversationManager.CurrentText, Does.Contain(actual));
            Assert.AreEqual(purse, TradeSystem.GetDrams(player));
        }
    }
}
