using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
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

        [TestCase("Quartermaster", false)]
        [TestCase("Tinker", false)]
        [TestCase("Tinker", true)]
        public void WorkshopResidentDirectsToPublicBuildingsEvenWhenTheSmithIsGone(string role, bool askAboutArea)
        {
            using var scope = new HotbarSaveFixture(false, false);
            var factory = GrovelandsCompositionTests.Factory();
            var manager = OverworldZoneManager.CreateDetached(factory, 137, true);
            var town = manager.GetZone(CinderholdCompositionPlan.ZoneID);
            manager.SetActiveZone(town);
            var plan = CinderholdCompositionPlan.Create(town.ZoneID, manager.WorldSeed);
            var forge = plan.Rooms.Single(room => room.Role == "ForgeWorkshop");
            var rest = plan.Rooms.Single(room => room.Role == "RestHouse");
            var visitor = factory.CreateEntity("Player");
            var speaker = factory.CreateEntity(role);
            speaker.Properties["SettlementId"] = town.ZoneID;
            Assert.True(town.AddEntity(speaker, forge.X + 4, forge.Y + 4));
            Assert.True(town.AddEntity(visitor, forge.X + 3, forge.Y + 4));
            foreach (var smith in town.GetReadOnlyEntities().Where(e => e.BlueprintName == "Weaponsmith").ToArray())
                Assert.True(town.RemoveEntity(smith));

            ConversationLoader.LoadAll();
            try
            {
                Assert.True(ConversationManager.StartConversation(speaker, visitor));
                if (askAboutArea)
                {
                    int area = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == "AreaInfo");
                    Assert.That(area, Is.GreaterThanOrEqualTo(0));
                    Assert.True(ConversationManager.SelectChoice(area));
                }
                int Row() => ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == "CinderholdWeaponsmith");
                int option = Row();
                Assert.That(option, Is.GreaterThanOrEqualTo(0));
                Assert.True(ConversationManager.SelectChoice(option));
                StringAssert.Contains("weaponsmith", ConversationManager.CurrentText);
                StringAssert.Contains("paved yard", ConversationManager.CurrentText);
                StringAssert.Contains("rest house", ConversationManager.CurrentText);
                Assert.True(ConversationManager.SelectChoice(0)); // Back to the counter.
                option = Row();
                Assert.That(option, Is.GreaterThanOrEqualTo(0));
                var bed = town.GetCell(rest.X + 2, rest.Y + 2).Objects.Single(e => e.BlueprintName == "Bed");
                Assert.True(town.RemoveEntity(bed));
                Assert.True(ConversationManager.SelectChoice(option));
                Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
                Assert.AreEqual(-1, Row(), "The old selection cannot promise a missing physical destination.");
            }
            finally { ConversationManager.EndConversation(); }
        }

        [TestCase("Quartermaster")]
        [TestCase("Tinker")]
        public void OffDutyLocalKeepsTheDirectionsButAVisitorFromAnotherTownCannotGiveThem(string role)
        {
            using var scope = new HotbarSaveFixture(false, false);
            var factory = GrovelandsCompositionTests.Factory();
            var world = OverworldZoneManager.CreateDetached(factory, 137, true);
            var town = world.GetZone(CinderholdCompositionPlan.ZoneID);
            world.SetActiveZone(town);
            var resident = town.GetReadOnlyEntitiesWithPart<ConversationPart>().First(actor =>
                actor.BlueprintName == role && actor.GetProperty("SettlementId") == town.ZoneID);
            var player = factory.CreateEntity("Player");
            Assert.True(town.MoveEntity(resident, 40, 13));
            Assert.True(town.AddEntity(player, 41, 13));
            Assert.False(town.GetEntityCell(resident).IsInterior);
            ConversationLoader.LoadAll();
            try
            {
                Assert.True(ConversationManager.StartConversation(resident, player));
                int Row() => ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == "CinderholdWeaponsmith");
                int row = Row();
                Assert.That(row, Is.GreaterThanOrEqualTo(0), "A resident by the well can explain the public buildings.");
                Assert.True(ConversationManager.SelectChoice(row));
                StringAssert.Contains("weaponsmith", ConversationManager.CurrentText);
                Assert.True(ConversationManager.SelectChoice(0));
                row = Row();
                Assert.That(row, Is.GreaterThanOrEqualTo(0));
                resident.Properties["SettlementId"] = WorldMap.StartingZoneID;
                Assert.True(ConversationManager.SelectChoice(row));
                Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
                Assert.AreEqual(-1, Row());
            }
            finally { ConversationManager.EndConversation(); }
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
