using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Rendering;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Discovery regression: the villages already generate, but the displayed
    /// controls describe only stairs. Both help surfaces must teach the actual
    /// surface-to-map-to-settlement journey without prescribing one exact copy.
    /// Native travel/arrival correctness belongs to the separate world audit.
    /// </summary>
    [TestFixture]
    public class NavigationDiscoveryTests
    {
        private static List<string> Read(bool bootSummary)
        {
            var lines = new List<string>();
            if (bootSummary) ControlsReference.PrintBootSummary(lines.Add);
            else ControlsReference.PrintHelp(lines.Add);
            return lines.Select(line => line.ToLowerInvariant()).ToList();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HelpTeachesThatSurfaceAscendOpensTheWorldMap(bool bootSummary)
        {
            Assert.IsTrue(Read(bootSummary).Any(line => line.Contains("<")
                && line.Contains("surface") && line.Contains("world map")),
                "A player roaming ground chunks needs to learn that < opens the world map from the surface, not just that it uses stairs.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HelpDescribesEnteringTheTravelersOccupiedCell(bool bootSummary)
        {
            Assert.IsTrue(Read(bootSummary).Any(line => line.Contains(">")
                && (line.Contains("enter") || line.Contains("descend"))
                && (line.Contains("your cell") || line.Contains("under your traveler"))),
                "Looking at a remote village must not imply that > will enter it.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HelpExplainsTheSettlementMarkerPlayersShouldLookFor(bool bootSummary)
        {
            Assert.IsTrue(Read(bootSummary).Any(line => line.Contains("!") && line.Contains("roof")
                && (line.Contains("settlement") || line.Contains("town") || line.Contains("village"))),
                "Teach the roof and the compact ! marker together.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HelpMakesThePhysicalShiftCommaAndShiftPeriodKeysDiscoverable(bool bootSummary)
        {
            string text = string.Join(" ", Read(bootSummary));
            Assert.IsTrue(text.Contains("shift+,") || text.Contains("shift + ,")
                || text.Contains("shift+comma") || text.Contains("shift + comma"),
                "< requires Shift+comma on the actual input path.");
            Assert.IsTrue(text.Contains("shift+.") || text.Contains("shift + .")
                || text.Contains("shift+period") || text.Contains("shift + period"),
                "> requires Shift+period on the actual input path.");
        }

        [Test]
        public void SidebarControlsFollowTheActiveZoneAndInputOwner()
        {
            using var f = new WorldAffordanceUiTests.Fixture();
            var manager = OverworldZoneManager.CreateDetached(null, 84, true);
            var zone = f.Core.Zone;
            var input = f.Input;
            input.ZoneManager = manager;
            string Hint() => input.QueryTravelHint(zone, f.Core.Player);

            zone.ZoneID = "Overworld.7.8.0";
            manager.SetActiveZone(zone);
            StringAssert.Contains("world map", Hint().ToLowerInvariant());
            zone.ZoneID = "Overworld.7.8.1";
            Assert.IsNull(Hint());
            zone.ZoneID = "Overworld.-1.8.0";
            Assert.IsNull(Hint());
            zone.ZoneID = WorldMap.WorldMapZoneID;
            StringAssert.Contains("Cyan = you", Hint());
            StringAssert.Contains("[Shift+period] Enter your cell", Hint());
            StringAssert.Contains("3 marks", Hint());
            StringAssert.Contains("fixed slots by type", Hint());
            StringAssert.Contains("[Shift+V] World terrain & towns", Hint());
            f.State("LookMode");
            StringAssert.Contains("Yellow = cursor", Hint());
            StringAssert.Contains("Cyan = you", Hint());
            StringAssert.Contains("travel", Hint().ToLowerInvariant());
            StringAssert.Contains("anywhere", Hint());
            StringAssert.DoesNotContain("enter", Hint().ToLowerInvariant());
            f.State("InventoryOpen");
            Assert.IsNull(Hint());
            f.State("Normal");
            Assert.True(input.TryActivateBootMenu(true));
            Assert.IsNull(Hint(), "The Continue prompt owns the controls.");
        }

        [Test]
        public void FullHelpExplainsCrowdedAndSparseTerrain()
        {
            string guide = ControlsReference.BuildReaderText();
            StringAssert.Contains("cyan outline marks your cell", guide);
            StringAssert.Contains("yellow outline marks the cell you are inspecting", guide);
            StringAssert.Contains("yellow sits inside cyan", guide);
            StringAssert.Contains("up to three terrain marks", guide);
            StringAssert.Contains("Look lists all major terrain", guide);
            StringAssert.Contains("Shift+V", guide);
            StringAssert.Contains("whole overworld", guide);
            StringAssert.Contains("fixed slot", guide);
            StringAssert.Contains("anywhere in the chunk", guide);
            StringAssert.Contains("crop rows", guide);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DetailedTravelAndLookExplainSurveyedGroundWithinOneSidebarLine(bool looking)
        {
            using var f = new WorldAffordanceUiTests.Fixture();
            var manager = OverworldZoneManager.CreateDetached(null, 84, true);
            var chart = f.Core.Zone;
            chart.ZoneID = WorldMap.WorldMapZoneID;
            manager.SetActiveZone(chart);
            f.Input.ZoneManager = manager;
            f.Input.CameraFollow = f.Root.AddComponent<CameraFollow>();
            f.Input.CameraFollow.CurrentZone = chart;
            if (looking) f.State("LookMode");
            string Hint() => f.Input.QueryTravelHint(chart, f.Core.Player);
            string regionalLine = Hint().Split('\n').Single(line => line.Contains("on foot"));
            StringAssert.Contains("Bright", regionalLine);
            StringAssert.Contains("Hatch", regionalLine);
            StringAssert.Contains("uncharted", regionalLine);
            Assert.LessOrEqual(regionalLine.Length, 31);
            f.Input.CameraFollow.ToggleDetailedOverworld();
            CollectionAssert.Contains(Hint().Split('\n'), regionalLine);
            f.Input.CameraFollow.ToggleMapOverview();
            StringAssert.DoesNotContain(regionalLine, Hint());
        }

        [Test]
        public void FullHelpAllowsAnAbsentOutputSink()
        {
            Assert.DoesNotThrow(() => ControlsReference.PrintHelp(null));
        }

        [Test]
        public void BootSummaryAllowsAnAbsentOutputSink()
        {
            Assert.DoesNotThrow(() => ControlsReference.PrintBootSummary(null));
        }
    }
}
