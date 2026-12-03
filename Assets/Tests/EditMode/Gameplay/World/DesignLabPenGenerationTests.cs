using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabPenGenerationTests : FiftyWorldFixture
    {
        private const string RoleKey = SecondExplorationSites.RoleKey;
        private const string PenZone = SecondExplorationSites.PenZone;

        [TestCase(0, 600)]
        [TestCase(599, 600)]
        [TestCase(600, 600)]
        [TestCase(601, 1800)]
        [TestCase(1200, 1800)]
        public void FirstGenerationBindsTheDuskOnsetAndLaterLookupsKeepIt(int tick, int due)
        {
            Clock.AdvanceClock(tick);
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            var zone = manager.GetZone(PenZone);
            var worker = Role(zone, "pen-seed-gleaner");
            var role = worker.GetPart<PenSeedGleanerPart>();
            Assert.AreEqual(due, role.EarliestTick);
            Clock.AdvanceClock(2 * WorldClock.DayLengthTicks);
            Assert.AreSame(worker, Role(manager.GetZone(PenZone), "pen-seed-gleaner"));
            Assert.AreEqual(due, role.EarliestTick);
            Assert.False(role.Finished, "A cache read after dusk must not perform an absent actor's work.");
            Assert.False(role.Row.GetPart<FieldHarvestPart>().Harvested);
        }

        [Test]
        public void ColdGenerationOfAnUnvisitedV31PenPreservesItsOriginalActorsRowsAndSeededManifest()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            var current = manager.Exploration.Entries.Select(e => (e.ZoneID, e.ActorSeed, e.RewardSeed, e.Family, e.Topology)).ToArray();
            var world = SpreadExplorationPlan.BindForSave(manager, null);
            string wire = world.GetProperty(SpreadExplorationPlan.PropertyKey);
            world.Properties[SpreadExplorationPlan.PropertyKey] = "31" + wire.Substring(wire.IndexOf('|'));
            var restore = typeof(SpreadExplorationPlan).GetMethod("Restore", BindingFlags.Static | BindingFlags.NonPublic);
            var saved = (SpreadExplorationPlan)restore.Invoke(null, new object[] { manager, world });
            typeof(OverworldZoneManager).GetProperty("Exploration").SetValue(manager, saved);
            Assert.AreEqual(31, manager.Exploration.Version);
            CollectionAssert.AreEqual(current, saved.Entries.Select(e => (e.ZoneID, e.ActorSeed, e.RewardSeed, e.Family, e.Topology)));
            var zone = manager.GetZone(PenZone);
            var grazer = Role(zone, "pen-grazer").GetPart<SpreadGrazerPart>();
            Assert.True(Role(zone, "pen-gate").GetPart<DoorPart>().IsClosed);
            Assert.AreSame(Role(zone, "pen-forage"), grazer.Food);
            Assert.AreSame(Role(zone, "pen-reserved-row"), grazer.ReservedRow);
            Assert.False(zone.GetReadOnlyEntities().Any(e => e.HasPart<PenSeedGleanerPart>()
                || e.GetProperty(RoleKey) == "pen-seed-gleaner"));
            Assert.False(Role(zone, "pen-gate").GetPart<ExaminablePart>().Text.Contains("dusk"));
        }

        [Test]
        public void OptionalAcceptedPensGiveTheGleanerItsOwnApproachAndIdentifyTheTravellersRow()
        {
            int accepted = 0;
            for (int seed = 61; seed <= 68; seed++)
            {
                var manager = OverworldZoneManager.CreateDetached(Factory, seed, true);
                var zone = manager.GetZone(PenZone);
                bool placed = zone.GetReadOnlyEntities().Any(e => e.GetProperty(RoleKey) == "pen-gate");
                TestContext.Out.WriteLine($"seed {seed}, pen admitted {placed}");
                if (!placed)
                {
                    Assert.False(zone.GetReadOnlyEntities().Any(e => e.HasPart<PenSeedGleanerPart>()));
                    continue;
                }
                accepted++;
                var worker = Role(zone, "pen-seed-gleaner");
                var gleaner = worker.GetPart<PenSeedGleanerPart>();
                var grazer = Role(zone, "pen-grazer");
                var target = Role(zone, "pen-forage");
                var reserve = Role(zone, "pen-reserved-row");
                Assert.AreSame(target, gleaner.Row);
                Assert.AreSame(grazer, gleaner.Grazer);
                Assert.AreSame(reserve, grazer.GetPart<SpreadGrazerPart>().ReservedRow);
                Assert.AreNotSame(target, reserve);
                var from = zone.GetEntityPosition(worker);
                var to = zone.GetEntityPosition(target);
                var home = zone.GetEntityPosition(grazer);
                // The grazer may stand on either side of the direct walk from
                // its pen to the heads. A waiting villager frightens it within three tiles.
                for (int x = home.x; x <= to.x + 1; x++)
                    for (int y = to.y - 1; y <= to.y + 1; y++)
                        Assert.Greater(AIHelpers.ChebyshevDistance(from.x, from.y, x, y), 3);
                var path = FindPath.Search(zone, from.x, from.y, to.x, to.y, maxNodes: 192, actor: worker, contactTarget: target);
                Assert.True(path.Usable);
                Assert.GreaterOrEqual(path.Steps.Count, 4, "The worker must walk to the heads from the waiting spot.");
                TestContext.Out.WriteLine($"seed {seed}, pen centre {home}, worker {from}, steps to harvesting position {path.Steps.Count}");
                Assert.True(worker.GetPart<BrainPart>().Passive);
                Assert.AreEqual("pen-side emberwheat row", target.GetPart<RenderPart>().DisplayName);
                Assert.AreEqual("travellers' emberwheat row", reserve.GetPart<RenderPart>().DisplayName);
                StringAssert.Contains("dusk", Role(zone, "pen-gate").GetPart<ExaminablePart>().Text);
            }
            Assert.Greater(accepted, 0, "This bounded seed screen must exercise an actual generated pen.");
        }

        private static Entity Role(Zone zone, string key) =>
            zone.GetReadOnlyEntities().Single(e => e.GetProperty(RoleKey) == key);
    }
}
