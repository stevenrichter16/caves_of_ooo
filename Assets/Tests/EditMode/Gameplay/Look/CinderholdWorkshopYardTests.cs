using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CinderholdWorkshopYardTests
    {
        [TestCase(84)]
        [TestCase(137)]
        public void LookAndExamineRecognizeTheEasternYardAndOnlyVisibleGrowth(int seed)
        {
            var manager = OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(), seed, true);
            var town = manager.GetZone(CinderholdCompositionPlan.ZoneID);
            manager.SetActiveZone(town);
            var patch = town.GetReadOnlyEntities().Single(e => e.BlueprintName == "CinderholdFireMossPatch");
            var bed = town.GetEntityCell(patch);
            var apron = town.GetCell(bed.X - 2, bed.Y + 1);
            var road = apron.Objects.Single(e => e.BlueprintName == "RoadStone");
            apron.Explored = apron.IsVisible = true;
            bed.Explored = bed.IsVisible = true;
            string Look() => string.Join("\n", LookQueryService.BuildSnapshot(null, town, apron.X, apron.Y).DetailLines);
            string Examine() => road.GetPart<ExaminablePart>().BuildWorldExamineLine(town, apron);

            StringAssert.Contains("Three mats of fire-moss", Look());
            StringAssert.Contains("Eastern forge yard. Three mats", Examine());
            bed.IsVisible = false;
            StringAssert.Contains("Follow the paving", Look());
            StringAssert.DoesNotContain("Three mats", Examine());
            Assert.True(town.RemoveEntity(patch));
            StringAssert.DoesNotContain("No fire-moss", Look(), "A bed in fog cannot establish that it is bare.");
            bed.IsVisible = true;
            StringAssert.Contains("No fire-moss is visible", Look());
            StringAssert.Contains("No fire-moss is visible", Examine());
            Assert.IsFalse(bed.Objects.Contains(patch));
            apron.IsVisible = false;
            StringAssert.DoesNotContain("forge yard", CellStatusReadout.GroundLine(town, apron) ?? "");
        }

        [Test]
        public void OrdinaryPavingAndMissingWorkshopAnchorsDoNotAcquireTheLabel()
        {
            var manager = OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(), 84, true);
            var town = manager.GetZone(CinderholdCompositionPlan.ZoneID);
            manager.SetActiveZone(town);
            var patch = town.GetReadOnlyEntities().Single(e => e.BlueprintName == "CinderholdFireMossPatch");
            var bed = town.GetEntityCell(patch);
            var outside = town.GetCell(bed.X + 2, bed.Y);
            outside.Explored = outside.IsVisible = bed.Explored = bed.IsVisible = true;
            StringAssert.DoesNotContain("forge yard", CellStatusReadout.GroundLine(town, outside) ?? "");
            Assert.True(town.RemoveEntity(town.GetReadOnlyEntities().Single(e => e.BlueprintName == "SmithAnvil")));
            StringAssert.DoesNotContain("forge yard", CellStatusReadout.GroundLine(town, bed) ?? "");
        }
    }
}
