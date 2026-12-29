using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Breadth pass B.4 (Docs/BREADTH-PASS.md): the *sari… sari…* in the log. Never on
    /// tier 1 or 2; from tier 3 up, a chance per player turn that rises with tier, lines
    /// at least <see cref="SariAmbience.Spacing"/> turns apart; arriving in a tier-5 place
    /// always carries it once. After the vessel path or Gathered it is never heard; after
    /// the practice path it is heard with its changed pitch; after Kept it is heard as before.
    /// </summary>
    public sealed class SariAmbienceTests
    {
        private Entity player;

        [SetUp] public void SetUp() { SariAmbience.ResetForTests(); MessageLog.Clear(); Diag.ResetAll(); player = new Entity { ID = "sari-test-player", BlueprintName = "Player" }; player.Tags["Player"] = ""; }
        [TearDown] public void TearDown() { SariAmbience.ResetForTests(); }

        private static int Count(string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = kind, Limit = 500 }).Records.Count;
        private static string LastPayload(string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = kind, Limit = 500 }).Records.Last().PayloadJson.Replace(" ", "");
        private List<int> Heard(Zone zone, int from, int turns, Entity actor = null)
        {
            var at = new List<int>();
            for (int t = from; t < from + turns; t++) if (SariAmbience.OnPlayerTurnEnded(actor ?? player, zone, t)) at.Add(t);
            return at;
        }

        // ════════════════ the tier table ════════════════

        [TestCase("Overworld.3.3.0", 5)] [TestCase("Overworld.3.5.0", 5)] [TestCase("Overworld.3.6.0", 3)]
        [TestCase("Overworld.14.9.0", 1)] [TestCase("Overworld.15.15.0", 2)] [TestCase("Overworld.2.4.0", 4)]
        [TestCase("Overworld.2.4.2", 5)] [TestCase("Overworld.3.3.1", 5)]
        public void TheTier_IsTheAuthoredTable_PlusOneBelowGround_CappedAtFive(string zoneId, int tier)
        {
            Assert.AreEqual(tier, SariAmbience.TierOf(zoneId));
        }

        [TestCase(null)] [TestCase("")] [TestCase("TestZone")] [TestCase("Overworld.99.99.0")] [TestCase("Overworld.garbage")]
        public void NotAnOverworldChunk_HasNoTier(string zoneId) => Assert.AreEqual(0, SariAmbience.TierOf(zoneId));

        // ════════════════ where it is heard ════════════════

        [TestCase("Overworld.14.9.0")] [TestCase("Overworld.10.10.0")] [TestCase("Overworld.15.15.0")]
        public void OnTierOneOrTwo_ItIsNeverHeard(string zoneId)
        {
            Assert.IsEmpty(Heard(new Zone(zoneId), 0, 20000)); Assert.AreEqual(0, Count("SariHeard"));
        }

        [Test]
        public void OnTierThree_ItIsHeardSometimes_AndNeverCloserThanTheSpacing()
        {
            var at = Heard(new Zone("Overworld.3.6.0"), 0, 20000);
            Assert.Greater(at.Count, 5, "Morrowfast is Grovelands at tier 3: audible");
            Assert.Less(at.Count, 20000 / SariAmbience.Spacing, "and never a flood");
            for (int i = 1; i < at.Count; i++) Assert.GreaterOrEqual(at[i] - at[i - 1], SariAmbience.Spacing);
            StringAssert.Contains("\"reason\":\"chance\"", LastPayload("SariHeard"));
        }

        [Test]
        public void HigherTiers_AreHeardMoreOften()
        {
            int t3 = Heard(new Zone("Overworld.3.6.0"), 0, 40000).Count; SariAmbience.ResetForTests();
            var root = new Zone("Overworld.3.3.0"); SariAmbience.OnPlayerTurnEnded(player, root, -1); // spend the arrival
            int t5 = Heard(root, 0, 40000).Count;
            Assert.Greater(t5, t3);
        }

        [Test]
        public void ArrivingAtATierFivePlace_AlwaysCarriesItOnce()
        {
            var site = new Zone("Overworld.3.5.0");
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(player, site, 100), "on arrival");
            StringAssert.Contains("sari", MessageLog.GetLast()); CollectionAssert.Contains(SariAmbience.Lines, MessageLog.GetLast());
            StringAssert.Contains("\"reason\":\"arrival\"", LastPayload("SariHeard")); StringAssert.Contains("\"variant\":\"plain\"", LastPayload("SariHeard"));
            Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(player, site, 101), "once per arrival, and inside the spacing");
            // A new arrival (another zone object, as after travel) carries it again.
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(player, new Zone("Overworld.3.3.0"), 102));
        }

        [Test]
        public void PacingAcrossATierFiveBorder_DoesNotRepeatTheArrivalLine()
        {
            // Zones are cached per id, so walking back and forth swaps the same two objects.
            var site = new Zone("Overworld.3.5.0"); var root = new Zone("Overworld.3.3.0"); int lines = 0;
            for (int t = 0; t < SariAmbience.ArrivalSpacing; t++) if (SariAmbience.OnPlayerTurnEnded(player, t % 2 == 0 ? site : root, 1000 + t)) lines++;
            Assert.AreEqual(1, lines, "one arrival line inside the arrival spacing, however often the border is crossed");
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(player, root, 1000 + SariAmbience.ArrivalSpacing + 1) || SariAmbience.OnPlayerTurnEnded(player, site, 1000 + SariAmbience.ArrivalSpacing + 2),
                "after the spacing, a fresh arrival carries it again");
        }

        [Test]
        public void ArrivingAtATierFourPlace_IsNotGuaranteed()
        {
            // Counter-check on the arrival rule: tier 4 is chance only.
            var hits = 0; for (int i = 0; i < 50; i++) { SariAmbience.ResetForTests(); if (SariAmbience.OnPlayerTurnEnded(player, new Zone("Overworld.2.4.0"), 10 + i)) hits++; }
            Assert.Less(hits, 50);
        }

        [Test]
        public void OnlyThePlayerHearsIt()
        {
            var npc = new Entity { ID = "npc", BlueprintName = "Villager" };
            Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(npc, new Zone("Overworld.3.5.0"), 1)); Assert.AreEqual(0, Count("SariHeard"));
            Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(null, new Zone("Overworld.3.5.0"), 1));
            Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(player, null, 1));
        }

        // ════════════════ the endings ════════════════

        [TestCase(EndingSpine.VesselPath)] [TestCase(EndingSpine.GatheredPath)]
        public void AfterTheVesselPathOrGathered_ItStops(int path)
        {
            player.SetIntProperty(EndingSpine.EndingProperty, path);
            Assert.IsFalse(SariAmbience.OnPlayerTurnEnded(player, new Zone("Overworld.3.5.0"), 1), "not even on arrival at the circle");
            Assert.AreEqual(1, Count("SariStilled")); Assert.AreEqual(0, Count("SariHeard"));
            Assert.IsEmpty(Heard(new Zone("Overworld.3.3.0"), 2, 20000));
        }

        [Test]
        public void AfterThePracticePath_ItIsHeardWithItsChangedPitch()
        {
            player.SetIntProperty(EndingSpine.EndingProperty, EndingSpine.PracticePath);
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(player, new Zone("Overworld.3.5.0"), 1));
            CollectionAssert.Contains(SariAmbience.ChangedLines, MessageLog.GetLast()); StringAssert.Contains("\"variant\":\"changed\"", LastPayload("SariHeard"));
            Assert.IsTrue(Heard(new Zone("Overworld.3.6.0"), 100, 20000).Count > 0);
            Assert.IsTrue(MessageLog.GetRecent(50).Where(m => m.Contains("sari")).All(m => SariAmbience.ChangedLines.Contains(m)), "never the old sound again");
        }

        [Test]
        public void AfterKept_ItIsHeardAsBefore()
        {
            player.SetIntProperty(EndingSpine.EndingProperty, EndingSpine.KeptPath);
            Assert.IsTrue(SariAmbience.OnPlayerTurnEnded(player, new Zone("Overworld.3.5.0"), 1));
            CollectionAssert.Contains(SariAmbience.Lines, MessageLog.GetLast()); StringAssert.Contains("\"ending\":4", LastPayload("SariHeard"));
        }

        [Test]
        public void TheSameZoneAndTurn_AlwaysAnswerTheSame()
        {
            var a = Heard(new Zone("Overworld.3.6.0"), 0, 5000); SariAmbience.ResetForTests();
            var b = Heard(new Zone("Overworld.3.6.0"), 0, 5000);
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void TheTurnManager_CallsIt_ForThePlayer()
        {
            var tm = new TurnManager(); tm.AddEntity(player);
            var zone = new Zone("Overworld.3.5.0");
            tm.EndTurn(player, zone);
            Assert.AreEqual(1, Count("SariHeard"), "a tier-5 arrival through the real turn end");
        }
    }
}
