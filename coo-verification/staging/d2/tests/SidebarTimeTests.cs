using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Day to day D.2 (Docs/DAY-TO-DAY.md): the sidebar shows the time of day. The world
    /// clock already had four bands a day (and the Beating's glare already keyed on one),
    /// but nothing showed them; the fifth vitals line reads "TM Height | DY 1", in the
    /// catacomb vocabulary below ground.
    /// </summary>
    public sealed class SidebarTimeTests
    {
        private TurnManager tm;
        [SetUp] public void SetUp() { MessageLog.Clear(); FactionManager.Initialize(); tm = new TurnManager(); }
        [TearDown] public void TearDown() { MessageLog.Clear(); FactionManager.Reset(); }

        [TestCase(0, "TM Dawn | DY 1")] [TestCase(350, "TM Height | DY 1")] [TestCase(650, "TM Dusk | DY 1")] [TestCase(950, "TM Dark | DY 1")] [TestCase(1250, "TM Dawn | DY 2")] [TestCase(3700, "TM Dawn | DY 4")]
        public void TheTimeLine_NamesTheBandAndTheDay(int ticks, string expected)
        {
            tm.AdvanceClock(ticks);
            Assert.AreEqual(expected, SidebarStateBuilder.TimeLine(new Zone("Overworld.10.10.0")));
        }

        [Test]
        public void BelowGround_TheCatacombVocabularyIsUsed()
        {
            tm.AdvanceClock(350);
            Assert.AreEqual("TM Half-Bright | DY 1", SidebarStateBuilder.TimeLine(new Zone("Overworld.2.4.2")));
        }

        [Test]
        public void NoZone_ReadsAsTheSurface()
        {
            tm.AdvanceClock(650); Assert.AreEqual("TM Dusk | DY 1", SidebarStateBuilder.TimeLine(null));
        }

        [Test]
        public void TheSnapshotCarriesTheTimeAsItsFifthVitalLine_AndTheRendererHasRoomForIt()
        {
            tm.AdvanceClock(350);
            var snap = SidebarStateBuilder.Build(null, new Zone("Overworld.3.6.0"), null);
            Assert.AreEqual(5, snap.VitalLines.Count); Assert.AreEqual("TM Height | DY 1", snap.VitalLines[4]);
            var lines = SidebarTextFormatter.FormatVitals(snap, 40, 8);
            Assert.AreEqual("TM Height | DY 1", lines[4]); StringAssert.StartsWith("ST ", lines[5], "the status line still follows");
        }

        [Test]
        public void ABandChange_ChangesTheSnapshot()
        {
            // The renderer skips work when the snapshot is unchanged; the time line must change it.
            var a = SidebarStateBuilder.Build(null, null, null).VitalLines[4]; tm.AdvanceClock(300);
            var b = SidebarStateBuilder.Build(null, null, null).VitalLines[4];
            Assert.AreNotEqual(a, b);
        }
    }
}
