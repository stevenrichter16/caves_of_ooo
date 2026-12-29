using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Breadth pass B.5 (Docs/BREADTH-PASS.md): the adversarial sweep over B.1–B.4
    /// (ADVERSARIAL_TESTING.md taxonomy) plus hypothesis probes, run first against the
    /// shipped B.1–B.4. Surfaces: journal stacking and ordering; cell descriptions with
    /// odd occupants; Morrowfast naming idempotence and scope; post-ending gates with odd
    /// values and open acts; the sari under extreme turns, interleaved actors, changing
    /// endings, and a disabled diag channel.
    /// </summary>
    public sealed class BreadthAdversarialTests
    {
        private EntityFactory factory;

        [SetUp] public void SetUp()
        {
            factory = GrovelandsCompositionTests.Factory(); StoryletRegistry.Reset(); StoryletRegistry.LoadAll();
            SariAmbience.ResetForTests(); MessageLog.Clear(); Diag.ResetAll(); NarrativeStatePart.Current = new NarrativeStatePart();
        }
        [TearDown] public void TearDown() { StoryletRegistry.Reset(); SariAmbience.ResetForTests(); NarrativeStatePart.Current = null; StoryletPart.Current = null; StoryletPart.LocalPlayer = null; SettlementRuntime.ActiveZone = null; ConversationManager.EndConversation(); }

        private Entity Player() { var p = new Entity { ID = "adv-player", BlueprintName = "Player" }; p.Tags["Player"] = ""; return p; }

        // ════════════════ journal ════════════════

        [Test]
        public void Adversarial_ARefusedThenRetakenAndClosedRegionalAct_IsListedOnceUnderCompleted_AndNotAsRefused()
        {
            var sp = new StoryletPart(); sp.UndertakeAct("regional:adv", "Oil for Sumphold"); sp.RefuseAct("regional:adv"); sp.UndertakeAct("regional:adv", "Oil for Sumphold"); sp.CloseAct("regional:adv");
            var snap = QuestLogStateBuilder.Build(sp);
            Assert.AreEqual(1, snap.Completed.Count(t => t == "Oil for Sumphold")); CollectionAssert.DoesNotContain(snap.Refused, "Oil for Sumphold");
        }

        [Test]
        public void Adversarial_CompletedIsSortedOrdinal_WithRegionalTitlesMixedIn()
        {
            var sp = new StoryletPart();
            foreach (var t in new[] { "Zinc for Tine", "Apples for Sill", "Oil for Sumphold" }) { string id = "regional:" + t; sp.UndertakeAct(id, t); sp.CloseAct(id); }
            sp.StartQuest(new QuestState { QuestId = "MessageForHermit", CurrentStageIndex = 0 }); sp.MarkQuestCompleted("MessageForHermit");
            var list = QuestLogStateBuilder.Build(sp).Completed.ToList();
            CollectionAssert.AreEqual(list.OrderBy(x => x, System.StringComparer.Ordinal).ToList(), list); Assert.AreEqual(4, list.Count);
        }

        [Test]
        public void Adversarial_AnUntitledClosedAct_FallsBackToItsIdRatherThanVanishing()
        {
            var sp = new StoryletPart(); sp.UndertakeAct("regional:untitled", null); sp.CloseAct("regional:untitled");
            CollectionAssert.Contains(QuestLogStateBuilder.Build(sp).Completed, "regional:untitled");
        }

        // ════════════════ cell descriptions ════════════════

        [Test]
        public void Adversarial_ACellHoldingOnlyThePlayer_IsNothing()
        {
            var z = new Zone("AdvZone"); z.AddEntity(Player(), 3, 3);
            Assert.AreEqual("You see nothing here.", WorldInteractionSystem.DescribeCell(z.GetCell(3, 3)));
        }

        [Test]
        public void Adversarial_TwoPlayerTaggedOccupants_AreBothLeftOut()
        {
            var z = new Zone("AdvZone"); z.AddEntity(factory.CreateEntity("Floor"), 3, 3); z.AddEntity(Player(), 3, 3);
            var twin = Player(); twin.ID = "adv-twin"; z.AddEntity(twin, 3, 3);
            Assert.AreEqual("You see the floor.", WorldInteractionSystem.DescribeCell(z.GetCell(3, 3)));
        }

        [Test]
        public void Adversarial_ThePlayerBesideACreature_NamesTheCreatureAlone()
        {
            var z = new Zone("AdvZone"); z.AddEntity(factory.CreateEntity("Floor"), 3, 3); z.AddEntity(Player(), 3, 3); var v = factory.CreateEntity("Villager"); z.AddEntity(v, 3, 3);
            string text = WorldInteractionSystem.DescribeCell(z.GetCell(3, 3)); StringAssert.StartsWith("You see", text); StringAssert.Contains(v.GetDisplayName(), text); StringAssert.DoesNotContain("pile", text);
        }

        // ════════════════ Morrowfast naming ════════════════

        [Test]
        public void Adversarial_NamingTwice_IsIdempotent_AndNamingAnotherZoneTouchesNothing()
        {
            var m = OverworldZoneManager.CreateDetached(factory, 64); var town = m.GetZone(MorrowfastSceneRuntime.ZoneID); var def = MorrowfastSceneDefinition.Load();
            int first = MorrowfastSceneRuntime.NameTerrain(town, def); int second = MorrowfastSceneRuntime.NameTerrain(town, def);
            Assert.AreEqual(first, second); Assert.AreEqual(def.cells.Count(c => !c.water), first);
            Assert.AreEqual(0, MorrowfastSceneRuntime.NameTerrain(m.GetZone(FellingSiteBuilder.ZoneID), def), "no Morrowfast terrain elsewhere");
            Assert.AreEqual(0, MorrowfastSceneRuntime.NameTerrain(null, def)); Assert.AreEqual(0, MorrowfastSceneRuntime.NameTerrain(town, null));
        }

        [Test]
        public void Adversarial_MorrowfastsWaterKeepsItsOwnName()
        {
            var m = OverworldZoneManager.CreateDetached(factory, 64); var town = m.GetZone(MorrowfastSceneRuntime.ZoneID); var def = MorrowfastSceneDefinition.Load();
            var w = def.cells.First(c => c.water); var puddle = town.GetCell(w.x, w.y).Objects.First(o => o.BlueprintName == "WaterPuddle");
            Assert.AreNotEqual(MorrowfastSceneRuntime.GroundName, puddle.GetDisplayName());
        }

        // ════════════════ after the ending ════════════════

        [Test]
        public void Adversarial_AnOpenKeepAct_CanStillBeReleased_AfterADifferentEnding()
        {
            // The world ending does not trap an open act: its giver still takes the no.
            var m = OverworldZoneManager.CreateDetached(factory, 64); var q = m.GetZone(StillleafArchiveContent.QuillholdZoneId);
            var hollin = q.GetAllEntities().Single(e => e.ID == StillleafArchiveContent.SearcherId); var player = factory.CreateEntity("Player");
            var p = q.GetEntityPosition(hollin); bool placed = false;
            for (int dy = -1; dy <= 1 && !placed; dy++) for (int dx = -1; dx <= 1 && !placed; dx++) { if (dx == 0 && dy == 0) continue; var c = q.GetCell(p.x + dx, p.y + dy); if (c != null && !c.BlocksMovement()) placed = q.AddEntity(player, c.X, c.Y); }
            Assert.IsTrue(placed); StoryletPart.Current = new StoryletPart(); StoryletPart.LocalPlayer = player; SettlementRuntime.ActiveZone = q; StillleafArchiveContent.EnsureRegistered();
            StoryletPart.Current.StartQuest(new QuestState { QuestId = EndingRoutes.KeepQuestId, CurrentStageIndex = 0 });
            NarrativeStatePart.Current.SetFact(EndingSpine.EndingFact, EndingSpine.GatheredPath);
            Assert.IsTrue(ConversationManager.StartConversation(hollin, player));
            Assert.IsTrue(ConversationManager.VisibleChoices.Any(c => c.Actions.Any(a => a.Key == "RefuseQuest" && a.Value == EndingRoutes.KeepQuestId)), "the release line survives the ending");
            Assert.IsFalse(ConversationManager.VisibleChoices.Any(c => c.Target == "Stone"), "the stone does not");
        }

        [TestCase(-1)] [TestCase(5)] [TestCase(int.MaxValue)]
        public void Adversarial_NonsenseEndingValues_OpenNoAfterLine_AndCloseTheOffers(int value)
        {
            // Any non-zero Ending closes the offers (the gate is "= 0"); only 1–4 open an After line.
            NarrativeStatePart.Current.SetFact(EndingSpine.EndingFact, value);
            Assert.IsFalse(ConversationPredicates.Evaluate("IfFact", null, factory.CreateEntity("Player"), "Ending:=:0"));
            for (int n = 1; n <= 4; n++) Assert.IsFalse(ConversationPredicates.Evaluate("IfFact", null, factory.CreateEntity("Player"), "Ending:=:" + n));
        }

        // ════════════════ the sari ════════════════

        [TestCase(int.MaxValue - 5)] [TestCase(int.MinValue + 5)] [TestCase(0)]
        public void Adversarial_ExtremeTurns_NeverThrow_AndArrivalStillSpeaks(int turn)
        {
            Assert.DoesNotThrow(() => SariAmbience.OnPlayerTurnEnded(Player(), new Zone("Overworld.3.5.0"), turn));
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = "SariHeard", Limit = 5 }).Records.Count, "arrival at the circle speaks at any turn");
        }

        [Test]
        public void Adversarial_InterleavedNpcTurns_DoNotSpendThePlayersArrival()
        {
            var site = new Zone("Overworld.3.5.0"); var npc = new Entity { ID = "npc", BlueprintName = "Snapjaw" };
            for (int i = 0; i < 5; i++) Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(npc, site, i));
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(Player(), site, 5));
        }

        [Test]
        public void Adversarial_AnEndingEnactedMidZone_SilencesTheNextLines()
        {
            var p = Player(); var site = new Zone("Overworld.3.5.0");
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(p, site, 0));
            p.SetIntProperty(EndingSpine.EndingProperty, EndingSpine.VesselPath);
            for (int t = 1; t < 20000; t++) Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(p, site, t));
        }

        [Test]
        public void Adversarial_TheWorldMapView_IsSilent()
        {
            Assert.AreEqual(0, SariAmbience.TierOf(WorldMap.WorldMapZoneID));
            for (int t = 0; t < 5000; t++) Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(Player(), new Zone(WorldMap.WorldMapZoneID), t));
        }

        [Test]
        public void Adversarial_PacingAcrossTheCircleBorder_HonoursTheArrivalFloor()
        {
            // Hypothesis: leaving a tier-5 zone and stepping back re-arms arrival every time.
            var p = Player(); var site = new Zone("Overworld.3.5.0"); var town = new Zone("Overworld.3.6.0");
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(p, site, 0), "the first arrival speaks");
            int spoken = 0;
            for (int t = 10; t + 10 < SariAmbience.ArrivalSpacing; t += 20)
            {
                if (SariAmbience.OnPlayerTurnEnded(p, town, t)) spoken++;
                if (SariAmbience.OnPlayerTurnEnded(p, site, t + 10)) spoken++;
            }
            Assert.AreEqual(0, spoken, "no arrival line inside the floor");
            SariAmbience.OnPlayerTurnEnded(p, town, SariAmbience.ArrivalSpacing + 10);
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(p, site, SariAmbience.ArrivalSpacing + 20), "counter-check: after the floor, arriving speaks again");
        }

        [Test]
        public void Adversarial_NullZoneAndUntaggedActor_AreSilent_AndDoNotSpendTheArrival()
        {
            var p = Player();
            Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(p, null, 1));
            Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(new Entity { ID = "untagged", BlueprintName = "Player" }, new Zone("Overworld.3.5.0"), 2), "a Player blueprint without the tag is not the player");
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(p, new Zone("Overworld.3.5.0"), 3), "the real player still arrives");
        }

        [Test]
        public void Adversarial_ADisabledEventChannel_StillWritesTheLine()
        {
            Diag.SetChannel("event", false);
            try { Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(Player(), new Zone("Overworld.3.3.0"), 1)); StringAssert.Contains("sari", MessageLog.GetLast()); }
            finally { Diag.SetChannel("event", true); }
        }
    }
}
