using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabCutbankVersionTests : FiftyWorldFixture
    {
        [TestCase(32, SoddenDistrictPlan.CrossingZoneID)]
        [TestCase(33, SoddenDistrictPlan.CrossingZoneID)]
        [TestCase(33, SoddenDistrictPlan.StopZoneID)]
        [TestCase(33, SoddenDistrictPlan.WorksZoneID)]
        [TestCase(34, SoddenDistrictPlan.CrossingZoneID)]
        [TestCase(34, SoddenDistrictPlan.StopZoneID)]
        public void RetainedFirstVisitAndColdDestinationsFollowTheSameSavedManifest(int version, string firstSite)
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            var world = SpreadExplorationPlan.BindForSave(manager, null);
            string manifest = world.GetProperty(SpreadExplorationPlan.PropertyKey);
            world.Properties[SpreadExplorationPlan.PropertyKey] = version + manifest.Substring(manifest.IndexOf('|'));
            var restore = typeof(SpreadExplorationPlan).GetMethod("Restore", BindingFlags.Static | BindingFlags.NonPublic);
            typeof(OverworldZoneManager).GetProperty("Exploration").SetValue(manager, restore.Invoke(null, new object[] { manager, world }));

            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(firstSite);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, 10, 12));
            Clock.RestoreSavedState(10, true, Actor, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = Actor, Energy = TurnManager.ActionThreshold }
            });
            var firstNotice = Notice(Zone);
            string firstId = firstNotice.ID;
            string firstText = firstNotice.GetPart<ExaminablePart>().GetDescriptionText();
            if (version == 33 && firstSite == SoddenDistrictPlan.StopZoneID)
                Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenDressingBench").SetTag("CutbankTrackNotice");

            using var bytes = new MemoryStream();
            GameSessionState.Capture("cutbank-versions", "test", manager, Clock, Actor, world: world).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var state = GameSessionState.Load(new SaveReader(bytes, Factory));
            manager = state.ZoneManager;
            TurnManager.World = state.World;
            SettlementRuntime.ActiveZone = manager.ActiveZone;
            Assert.AreEqual(version, manager.Exploration.Version);
            var retained = Notice(manager.ActiveZone);
            Assert.AreEqual(firstId, retained.ID);
            Assert.AreEqual(firstText, retained.GetPart<ExaminablePart>().GetDescriptionText());

            var otherSites = new[] { SoddenDistrictPlan.CrossingZoneID, SoddenDistrictPlan.StopZoneID, SoddenDistrictPlan.WorksZoneID };
            foreach (string cold in otherSites.Where(id => id != firstSite))
                Assert.False(manager.CachedZones.ContainsKey(cold), cold + " must actually be cold at reload");

            var crossing = manager.GetZone(SoddenDistrictPlan.CrossingZoneID);
            var track = crossing.GetCell(40, 17).Objects.Select(e => e.GetPart<WalkingFootingPart>()).SingleOrDefault(p => p != null);
            Assert.AreEqual(version >= 33, track?.RainOnly == true);
            if (track != null) Assert.AreEqual(TurnManager.ActionThreshold / 2, track.ExtraStepEnergy);
            var bed = crossing.GetCell(40, 19);
            Assert.AreEqual(version >= 34, bed.Objects.Any(e => e.BlueprintName == "SumpsieveCrop"));
            Assert.AreEqual(version >= 34, CultivatedSoilPart.IsCultivated(crossing, bed));
            var forks = crossing.GetReadOnlyEntities().Where(e => e.BlueprintName == "SoddenRouteNotice").ToArray();
            Assert.AreEqual(version >= 33 ? 2 : 1, forks.Length);
            foreach (var fork in forks)
            {
                string text = fork.GetPart<ExaminablePart>().GetDescriptionText();
                Assert.AreEqual(version >= 33, text.Contains("A firm spur halfway"));
                Assert.AreEqual(version >= 34, text.Contains("Water the sumpsieve"));
            }

            var shelter = manager.GetZone(SoddenDistrictPlan.StopZoneID);
            var shelterText = Notice(shelter).GetPart<ExaminablePart>().GetDescriptionText();
            Assert.AreEqual(version >= 33, shelterText.StartsWith("Bring a sound hatchet"));
            Assert.AreEqual(version >= 34, shelterText.Contains("Water sumpsieve on the halfway spur"));
            var bench = shelter.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenDressingBench");
            var lines = new List<string>();
            var benchCell = shelter.GetEntityCell(bench);
            benchCell.Explored = benchCell.IsVisible = true;
            Assert.True(UseGuides.Collect(bench, shelter, benchCell, null, lines));
            Assert.AreEqual(version >= 34, string.Join(" ", lines).Contains("Water the sumpsieve"));

            var works = manager.GetZone(SoddenDistrictPlan.WorksZoneID);
            var worksText = Notice(works).GetPart<ExaminablePart>().GetDescriptionText();
            Assert.AreEqual(version == 33, worksText.StartsWith("Bring a sound hatchet"));
            Assert.AreEqual(version >= 34, worksText.Contains("24 moist rounds"));
            Assert.AreEqual(version >= 34, worksText.Contains("world map"));
        }

        static Entity Notice(Zone zone) => zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenRouteNotice"
            && e.GetProperty(SoddenDistrictBuilder.RoleKey) == "notice");
    }
}
