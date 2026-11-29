using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// "Works here" (Docs/MACHINE-READERS.md): a forge or bench says what cold work it supports, from the shipped process data, so a player learns it before carrying a find.
    /// </summary>
    public sealed class StationReaderTests : FiftyWorldFixture
    {
        EntityFactory oldForge;
        [SetUp] public void SetupReader() { oldForge = ForgePart.Factory; ForgePart.Factory = Factory; MaterialProcessRegistry.ResetForTests(); }
        [TearDown] public void RestoreReader() { ForgePart.Factory = oldForge; MaterialProcessRegistry.ResetForTests(); }

        List<string> Lines(Entity e, bool full) { var into = new List<string>(); StateReader.Collect(e, full, Zone, Zone.GetEntityCell(e), Actor, into); return into; }

        [Test] public void AForgeNamesEveryColdWorkProcessAndWhatItNeedsInBothReaders()
        {
            var forge = Place("TinkersForge");
            foreach (bool full in new[] { false, true })
            {
                var line = Lines(forge, full).Single(l => l.StartsWith("Cold work here:"));
                foreach (var d in MaterialProcessRegistry.ForWorkKind("ForgeCold")) StringAssert.Contains(d.ActionText, line);
                StringAssert.Contains("released extraction tool", line); StringAssert.Contains("recovered iron blank", line); StringAssert.Contains("in your pack", line);
            }
        }

        [Test] public void HandCuttingRowsAreNotListedAtAForge_Counter()
        {
            var line = Lines(Place("TinkersForge"), false).Single(l => l.StartsWith("Cold work here:"));
            foreach (var d in MaterialProcessRegistry.ForWorkKind("HandCutting")) StringAssert.DoesNotContain(d.ActionText, line);
        }

        [Test] public void TheCampBenchKeepsThePublicForgeCatalogue()
        {
            var bench = Place("CampBench", 12, 10);
            Assert.AreEqual(Lines(Place("TinkersForge", 14, 10), false).Single(l => l.StartsWith("Cold work here:")), Lines(bench, false).Single(l => l.StartsWith("Cold work here:")));
        }

        AnnouncementDocument ExamineRig(Entity rig)
        {
            var cell = Zone.GetEntityCell(rig);
            cell.IsVisible = cell.Explored = true;
            return ExamineDocumentBuilder.BuildWorld(rig, Zone, cell, Actor);
        }

        [Test] public void AReadyRigShowsWorkAndPermanentCostsBeforeOptionalRecipesAndLore()
        {
            var rig = Place("AbandonedFieldWorkRig");
            rig.GetPart<RepairablePart>().Repaired = true;
            var document = ExamineRig(rig);
            string overview = string.Join("\n", document.Sections.Where(s => !s.DetailsOnly).Select(s => s.Text));
            Assert.That(overview, Does.Contain("The rig is ready to use.").And.Contain("Press C").And.Contain("your pack")
                .And.Contain("2 salvaged timber").And.Contain("permanently").And.Contain("Repair clay stays spent.")
                .And.Not.Contain("make hand pump"));
            var description = document.Sections.Single(s => s.Heading == "Description");
            Assert.That(description.DetailsOnly, Is.True);
            Assert.That(description.Text, Does.Contain("weathered plate").And.Contain("two hauling rounds"));
            var recipes = document.Sections.Single(s => s.Heading == "Use notes");
            Assert.That(recipes.DetailsOnly, Is.True);
            Assert.That(recipes.Text, Does.Contain("Crafting → Forge for batches")
                .And.Contain("1 iron spike + 2 fire clay + 2 leather binding").And.Contain("1 hand pump"));
            foreach (var recipe in MaterialProcessRegistry.ForWorkKind("ForgeCold"))
                Assert.That(recipes.Text, Does.Contain(recipe.ActionText));
            string quick = rig.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, Zone.GetEntityCell(rig), Actor);
            Assert.That(quick, Does.Contain("The rig is ready to use.").And.Contain("Repair clay stays spent.")
                .And.Not.Contain("make hand pump").And.Not.Contain("weathered plate"));
            Assert.That(CellMenu(11, 10).Any(row => row.Command == "CraftKit"), Is.True);
            Assert.That(Clock.TickCount, Is.EqualTo(0));
        }

        [Test] public void ABlockedRigKeepsItsRepairBillAndSaysWhenItMustBeReleased()
        {
            var rig = Place("AbandonedFieldWorkRig");
            var document = ExamineRig(rig);
            Assert.That(document.Sections.First().Heading, Is.EqualTo("Needs repair"));
            Assert.That(document.Sections.First().Text, Does.Contain("fire clay or prepared lining clay"));
            Assert.That(document.Sections.Single(s => s.Heading == "How to use").Text, Does.StartWith("After repair"));
            Assert.That(CellMenu(11, 10).Any(row => row.Command == "CraftKit"), Is.False);

            rig.GetPart<RepairablePart>().Repaired = true;
            rig.AddPart(new DraggedPart());
            document = ExamineRig(rig);
            Assert.That(document.Sections.Single(s => s.Heading == "Current state").Text, Does.Contain("Release the rig before working."));
            Assert.That(document.Sections.Single(s => s.Heading == "How to use").Text, Does.StartWith("Once released"));
            Assert.That(CellMenu(11, 10).Any(row => row.Command == "CraftKit"), Is.False);
        }

        [Test] public void NoLoadedRowsMeansNoLineAndAnObjectWithoutAForgeHasNone_Counter()
        {
            MaterialProcessRegistry.InitializeFromJson("{\"Processes\":[]}"); Assert.IsNull(ForgePart.ColdWorkLine(Factory)); Assert.IsEmpty(Lines(Place("TinkersForge"), false).Where(l => l.StartsWith("Cold work here:")));
            Assert.IsEmpty(Lines(Place("Chest", 15, 10), false));
        }
    }
}
