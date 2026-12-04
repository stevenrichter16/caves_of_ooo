using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class PosyPitchpodDirectionsTests
    {
        const string Posy = "Overworld.5.9.0";
        const string Ask = "AskPosyPitchpodGround", Remember = "RememberPosyPitchpodGround";
        EntityFactory factory;
        OverworldZoneManager manager;
        Zone town, previous;
        Entity elder, player;

        [OneTimeSetUp] public void Load()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            ConversationLoader.LoadAll();
        }

        [SetUp] public void Arrive()
        {
            previous = SettlementRuntime.ActiveZone;
            manager = OverworldZoneManager.CreateDetached(factory, 65);
            town = new Zone(Posy);
            Activate(town);
            elder = factory.CreateEntity("Elder");
            elder.Properties["SettlementId"] = Posy;
            player = factory.CreateEntity("Player");
            Assert.True(town.AddEntity(player, 10, 10));
            Assert.True(town.AddEntity(elder, 11, 10));
            Assert.True(ConversationManager.StartConversation(elder, player));
        }

        [TearDown] public void Leave()
        {
            ConversationManager.EndConversation();
            SettlementRuntime.ActiveZone = previous;
        }

        void Activate(Zone zone) { manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone; }
        ChoiceData Row(string action) => ConversationManager.VisibleChoices.SingleOrDefault(c => c.Actions?.Any(a => a.Key == action) == true);
        void Select(ChoiceData row)
        {
            Assert.NotNull(row, "expected a real dialogue choice");
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(row)));
        }
        void Open() { Select(Row(Ask)); Assert.AreEqual("PosyPitchpodGround", ConversationManager.CurrentNode.ID); }

        [Test] public void UnvisitedHabitatIsQualifiedAndOnlyAnExplicitNoteSurvivesSaving()
        {
            int before = manager.CachedZoneCount;
            Open();
            StringAssert.Contains("Possible pitchpod ground", ConversationManager.CurrentText);
            StringAssert.Contains("turn up nothing", ConversationManager.CurrentText);
            Assert.IsEmpty(RegionalTravelNotes.Read(player));
            var row = Row(Remember);
            string id = row.Actions.Single().Value;
            var site = BiomeCropPlan.ForZone(manager, id);
            Assert.AreEqual("PitchpodCrop", BiomeCropCatalog.ForBiome(site.Biome)[site.SpeciesIndex].CropBlueprint);
            Select(row); Select(Row(Remember));
            Assert.AreEqual(1, RegionalTravelNotes.Read(player).Count);
            Assert.AreEqual(before, manager.CachedZoneCount);
            using var stream = new MemoryStream();
            SaveGraphSerializer.SaveEntityBody(player, new SaveWriter(stream));
            stream.Position = 0;
            var carried = new Entity();
            SaveGraphSerializer.LoadEntityBody(carried, new SaveReader(stream, factory));
            CollectionAssert.AreEqual(RegionalTravelNotes.Read(player), RegionalTravelNotes.Read(carried));
        }

        [Test] public void KnownHarvestedBedBeatsUnvisitedGroundAndReusesThatDestinationNote()
        {
            Open(); var row = Row(Remember); string id = row.Actions.Single().Value; Select(row);
            var site = BiomeCropPlan.ForZone(manager, id);
            var field = new Zone(id);
            var record = new Entity { ID = site.Key, BlueprintName = "BiomeCropPatchRecord" };
            record.AddPart(new BiomeCropPatchPart { CropBlueprint = "PitchpodCrop", SiteKey = site.Key });
            Assert.True(field.AddEntity(record, 14, 8));
            Activate(field); Activate(town);
            Select(ConversationManager.VisibleChoices.Single(c => c.Target == "Start"));
            Open();
            StringAssert.Contains("Recorded pitchpod bed", ConversationManager.CurrentText);
            StringAssert.Contains("already have gathered", ConversationManager.CurrentText);
            Select(Row(Remember));
            Assert.AreEqual(1, RegionalTravelNotes.Read(player).Count);
            StringAssert.Contains("Recorded pitchpod bed", RegionalTravelNotes.Read(player).Single());
            Assert.IsEmpty(field.GetReadOnlyEntitiesWithPart<CropPart>());
        }

        [Test] public void AnAlreadyVisitedEmptyPatchInvalidatesTheQuotedDestination()
        {
            Open(); var row = Row(Remember); string id = row.Actions.Single().Value;
            Activate(new Zone(id)); Activate(town);
            Assert.False(ConversationActions.TryExecuteAll(row.Actions, elder, player));
            Assert.IsEmpty(RegionalTravelNotes.Read(player));
            Select(ConversationManager.VisibleChoices.Single(c => c.Target == "Start"));
            Open();
            Assert.AreNotEqual(id, Row(Remember)?.Actions.Single().Value);
        }

        [TestCase("unbound")] [TestCase("distant")] [TestCase("dead")] [TestCase("other-node")]
        public void StaleSpeakerOrTopicCannotRecord(string change)
        {
            Open(); var row = Row(Remember);
            if (change == "unbound") elder.Properties.Remove("SettlementId");
            if (change == "distant") Assert.True(town.MoveEntity(elder, 16, 10));
            if (change == "dead") elder.GetStat("Hitpoints").BaseValue = 0;
            if (change == "other-node") Select(ConversationManager.VisibleChoices.Single(c => c.Target == "Start"));
            Assert.False(ConversationActions.TryExecuteAll(row.Actions, elder, player));
            Assert.IsEmpty(RegionalTravelNotes.Read(player));
        }

        [Test] public void VisitingElderAndOtherSettlementsKeepTheirUsualTravelChoices()
        {
            elder.Properties.Remove("SettlementId"); ConversationManager.RefreshVisibleChoices();
            Assert.IsNull(Row(Ask));
            Assert.True(town.RemoveEntity(elder)); Assert.True(town.RemoveEntity(player));
            var elsewhere = new Zone("Overworld.6.6.0");
            Activate(elsewhere);
            Assert.True(elsewhere.AddEntity(player, 10, 10)); Assert.True(elsewhere.AddEntity(elder, 11, 10));
            elder.Properties["SettlementId"] = elsewhere.ZoneID;
            ConversationManager.RefreshVisibleChoices();
            Assert.IsNull(Row(Ask)); Assert.IsEmpty(RegionalTravelNotes.Read(player));
        }
    }
}
