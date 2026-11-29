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

        [Test] public void AForgeShowsThePackActionBeforeTheExactColdWorkRecipes()
        {
            var forge = Place("TinkersForge");
            var document = ExamineStation(forge);
            var overview = document.Sections.Single(s => s.Heading == UseGuides.Heading).OverviewText;
            StringAssert.Contains("choose an action on the item in your pack", overview);
            var notes = document.Sections.Single(s => s.Heading == UseGuides.NotesHeading);
            Assert.That(notes.DetailsOnly, Is.True);
            foreach (var recipe in MaterialProcessRegistry.ForWorkKind("ForgeCold"))
            {
                StringAssert.DoesNotContain(recipe.ActionText, overview);
                StringAssert.Contains(recipe.ActionText, notes.Text);
            }
            StringAssert.Contains("released extraction tool", notes.Text);
            StringAssert.Contains("recovered iron blank", notes.Text);
            StringAssert.Contains("1 iron spike + 2 fire clay + 2 leather binding → 1 hand pump", notes.Text);
            var quick = forge.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, Zone.GetEntityCell(forge), Actor);
            Assert.That(quick, Does.Contain("choose an action on the item in your pack").And.Not.Contain("recovered iron blank"));
        }

        [Test] public void HandCuttingRowsAreNotListedAtAForge_Counter()
        {
            var line = ExamineStation(Place("TinkersForge")).Sections.Single(s => s.Heading == UseGuides.NotesHeading).Text;
            foreach (var d in MaterialProcessRegistry.ForWorkKind("HandCutting")) StringAssert.DoesNotContain(d.ActionText, line);
        }

        [Test] public void TheCampBenchKeepsThePublicForgeCatalogue()
        {
            var bench = Place("CampBench", 12, 10);
            bench.AddPart(new InstallablePart { Mode = InstallablePart.Portable, State = InstallablePart.Installed });
            var forge = Place("TinkersForge", 14, 10);
            var forgeNotes = ExamineStation(forge).Sections.Single(s => s.Heading == UseGuides.NotesHeading).Text;
            var benchNotes = ExamineStation(bench).Sections.Single(s => s.Heading == UseGuides.NotesHeading).Text;
            foreach (var recipe in MaterialProcessRegistry.ForWorkKind("ForgeCold"))
                Assert.AreEqual(forgeNotes.Split('\n').Single(s => s.StartsWith(recipe.ActionText + " ·")),
                    benchNotes.Split('\n').Single(s => s.StartsWith(recipe.ActionText + " ·")));
        }

        AnnouncementDocument ExamineStation(Entity station)
        {
            var cell = Zone.GetEntityCell(station);
            cell.IsVisible = cell.Explored = true;
            return ExamineDocumentBuilder.BuildWorld(station, Zone, cell, Actor);
        }

        [Test] public void AReadyRigShowsWorkAndPermanentCostsBeforeOptionalRecipesAndLore()
        {
            var rig = Place("AbandonedFieldWorkRig");
            rig.GetPart<RepairablePart>().Repaired = true;
            var document = ExamineStation(rig);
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
            var document = ExamineStation(rig);
            Assert.That(document.Sections.First().Heading, Is.EqualTo("Needs repair"));
            Assert.That(document.Sections.First().Text, Does.Contain("fire clay or prepared lining clay"));
            Assert.That(document.Sections.Single(s => s.Heading == "How to use").Text, Does.StartWith("After repair"));
            Assert.That(CellMenu(11, 10).Any(row => row.Command == "CraftKit"), Is.False);

            rig.GetPart<RepairablePart>().Repaired = true;
            rig.AddPart(new DraggedPart());
            document = ExamineStation(rig);
            Assert.That(document.Sections.Single(s => s.Heading == "Current state").Text, Does.Contain("Release the rig before working."));
            Assert.That(document.Sections.Single(s => s.Heading == "How to use").Text, Does.StartWith("Once released"));
            Assert.That(CellMenu(11, 10).Any(row => row.Command == "CraftKit"), Is.False);
        }

        [Test] public void NoLoadedRowsMeansNoLineAndAnObjectWithoutAForgeHasNone_Counter()
        {
            MaterialProcessRegistry.InitializeFromJson("{\"Processes\":[]}");
            var forge = ExamineStation(Place("TinkersForge"));
            StringAssert.DoesNotContain("choose an action on the item in your pack", forge.Sections.Single(s => s.Heading == UseGuides.Heading).Text);
            Assert.IsEmpty(Lines(Place("Chest", 15, 10), false));
        }
    }
}
