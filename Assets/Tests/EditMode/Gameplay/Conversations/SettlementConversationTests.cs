using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;

namespace CavesOfOoo.Tests
{
    public class SettlementConversationTests
    {
        private const string SettlementId = SettlementSiteDefinitions.StartingVillageZoneId;
        private SettlementManager _manager;
        private Entity _speaker;
        private Entity _listener;
        private EntityFactory _previousConversationFactory;
        private const string ElderDialogue = "Elder_Well_1";

        [SetUp]
        public void SetUp()
        {
            _previousConversationFactory = ConversationActions.Factory;
            MessageLog.Clear();
            ConversationPredicates.Reset();
            ConversationActions.Reset();
            SettlementRuntime.Reset();

            _manager = new SettlementManager(() => 0, _ => new PointOfInterest(POIType.Village, "Sill", "Villagers", 1));
            _manager.GetOrCreateSettlement(SettlementId, new PointOfInterest(POIType.Village, "Sill", "Villagers", 1));

            _speaker = new Entity { BlueprintName = "WellKeeper" };
            _speaker.Properties["SettlementId"] = SettlementId;
            _listener = new Entity { BlueprintName = "Player" };
            _listener.AddPart(new InventoryPart());
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            SettlementManager.ResetCurrent();
            SettlementRuntime.Reset();
            ConversationPredicates.Reset();
            ConversationActions.Reset();
            ConversationActions.Factory = _previousConversationFactory;
        }

        [Test]
        public void IfSettlementSiteStage_UsesSpeakerSettlementContext()
        {
            bool fouled = ConversationPredicates.Evaluate("IfSettlementSiteStage", _speaker, _listener, "MainWell:Fouled");
            bool stable = ConversationPredicates.Evaluate("IfSettlementSiteStage", _speaker, _listener, "MainWell:StableRepair");

            Assert.IsTrue(fouled);
            Assert.IsFalse(stable);
        }

        [TestCase("Sill.FarmerDunned", "SeedNotice")]
        [TestCase("Sill.FarmerDebtCleared", "SeedPaid")]
        public void LocalSeedAccountReplyRequiresTheConditionWhereBothPeopleStand(string condition, string replyId)
        {
            var world = OverworldZoneManager.CreateDetached(null, 64);
            var sill = new Zone(SettlementId);
            var other = new Zone("Overworld.10.14.0");
            var zones = new Dictionary<string, Zone> { { sill.ZoneID, sill }, { other.ZoneID, other } };
            world.ReplaceLoadedState(zones, sill.ZoneID, null);
            world.SettlementManager.GetOrCreateSettlement(sill.ZoneID, new PointOfInterest(POIType.Village, "Sill", "Villagers", 1));
            sill.AddEntity(_speaker, 4, 4);
            sill.AddEntity(_listener, 4, 5);
            var data = UnityEngine.Resources.Load<UnityEngine.TextAsset>("Content/Conversations/FriendlyNPCs");
            var farmer = UnityEngine.JsonUtility.FromJson<ConversationFileData>(data.text).Conversations.Single(c => c.ID == "Farmer_1");
            var reply = farmer.GetStartNode().Choices.SingleOrDefault(c => c.Target == replyId);
            Assert.NotNull(reply, "The farmer should have a response to this outcome.");
            Assert.That(farmer.GetNode(replyId)?.Text, Does.Contain("harvest").IgnoreCase);
            bool Available() => ConversationPredicates.CheckAll(reply.Predicates, _speaker, _listener);
            Assert.False(Available(), "An unresolved account must not disclose its outcome.");
            world.SettlementManager.SetCondition(sill.ZoneID, condition, true);
            Assert.True(Available());
            var alternative = farmer.GetStartNode().Choices.Single(c => c.Target == (replyId == "SeedPaid" ? "SeedNotice" : "SeedPaid"));
            Assert.False(ConversationPredicates.CheckAll(alternative.Predicates, _speaker, _listener));
            sill.RemoveEntity(_speaker);
            other.AddEntity(_speaker, 4, 4);
            Assert.False(Available(), "A speaker elsewhere cannot read this settlement’s outcome.");
            sill.RemoveEntity(_listener);
            other.AddEntity(_listener, 4, 5);
            world.ReplaceLoadedState(zones, other.ZoneID, null);
            Assert.False(Available(), "Travel does not transfer Sill’s conditions to another settlement.");
        }

        [Test]
        public void ResolveSettlementSite_AppliesRepairMethodThroughDialogueAction()
        {
            _listener.Properties[SettlementSiteDefinitions.StartingVillageKnowledgeProperty] = "true";

            ConversationActions.Execute("ResolveSettlementSite", _speaker, _listener, "MainWell:PurifySpell");

            Assert.AreEqual(RepairStage.TemporarilyPurified, _manager.GetSite(SettlementId, SettlementSiteDefinitions.MainWellSiteId).Stage);
        }

        [TestCase("MainWell", "well", "keeper", "bitter|foul|filtration|ring")]
        [TestCase("VillageOven", "village oven", "farmer", "crack|firebox|cold")]
        [TestCase("VillageLantern", "watch lantern", "warden", "out|dark|unlit|no light")]
        public void TheLocalElderReportsAllFourPhysicalStagesWithoutClaimingWhoDidTheWork(
            string siteId, string subject, string caretaker, string brokenWords)
        {
            var (world, _, _, elder, player) = PlaceLocalElder();
            var site = world.SettlementManager.GetSite(SettlementId, siteId);
            Assert.NotNull(site);
            foreach (var stage in new[] { RepairStage.Fouled, RepairStage.TemporarilyPurified,
                RepairStage.StableRepair, RepairStage.ImprovedWithCaretaker })
            {
                site.Stage = stage;
                site.RelapseAtTurn = stage == RepairStage.TemporarilyPurified ? 80 : null;
                var prior = site.Clone();
                string[] elderProperties = elder.Properties.OrderBy(entry => entry.Key).Select(entry => entry.Key + "=" + entry.Value).ToArray();
                OpenDialogue(elder, player);
                TakeChoice(row => IsFollowUp(row, subject));
                string text = ConversationManager.CurrentText;
                Assert.That(text, Does.Contain(subject.Split(' ').Last()).IgnoreCase);
                if (stage == RepairStage.Fouled) Assert.That(text, Does.Match("(?i)(" + brokenWords + ")"));
                if (stage == RepairStage.TemporarilyPurified)
                    Assert.That(text, Does.Match(@"(?i)\b(for now|temporary|briefly|won't last|only for a while)\b"));
                if (stage == RepairStage.StableRepair)
                    Assert.That(text, Does.Match(@"(?i)\b(stable|steady|lasting|rebuilt|mended|repaired|holding|holds|sound)\b"));
                if (stage == RepairStage.ImprovedWithCaretaker)
                {
                    Assert.That(text, Does.Contain(caretaker).IgnoreCase);
                    Assert.That(text, Does.Match(@"(?i)\b(maintain\w*|tends?|care|upkeep|checks?|looks after|keeps)\b"));
                }
                Assert.That(text, Does.Not.Match(@"(?i)\b(you (fixed|repaired|rebuilt|saved|mended)|your (repair|work|rebuild|mending))\b"));
                Assert.AreEqual((prior.Stage, prior.ResolvedByMethod, prior.ResolvedAtTurn, prior.RelapseAtTurn, prior.OutcomeTier),
                    (site.Stage, site.ResolvedByMethod, site.ResolvedAtTurn, site.RelapseAtTurn, site.OutcomeTier));
                CollectionAssert.AreEqual(elderProperties, elder.Properties.OrderBy(entry => entry.Key).Select(entry => entry.Key + "=" + entry.Value));
                Assert.IsEmpty(player.GetPart<InventoryPart>().Objects, "old repair state needs no paper or personal credit");
            }
        }

        [TestCase("MainWell", "well", "GiveManual", "AlreadyGaveManual", "WellMaintenanceManual", "ElderGaveWellManual")]
        [TestCase("VillageOven", "village oven", "OvenHint", "AlreadyGaveOvenGuide", "OvenBuildersGuide", "ElderGaveOvenGuide")]
        [TestCase("VillageLantern", "watch lantern", "LanternHint", "AlreadyGaveLanternRecipe", "LanternOilRecipe", "ElderGaveLanternRecipe")]
        public void TheElderOffersEachOriginalOnceDuringTemporaryRepairAndHidesSupplyPromptsAfterLastingWork(
            string siteId, string subject, string original, string reminder, string itemBlueprint, string givenProperty)
        {
            var (world, _, _, elder, player) = PlaceLocalElder();
            var site = world.SettlementManager.GetSite(SettlementId, siteId);
            OpenDialogue(elder, player);
            Assert.True(ConversationManager.VisibleChoices.Any(row => row.Target == original), "the first offer remains while broken");
            if (siteId == "VillageOven")
            {
                var offer = ConversationManager.VisibleChoices.Single(row => row.Target == original);
                Assert.That(offer.Text, Does.Contain("oven").And.Contain("guide"));
                Assert.True(ConversationManager.VisibleChoices.Any(row => IsFollowUp(row, subject)));
            }
            site.Stage = RepairStage.TemporarilyPurified;
            site.OutcomeTier = RepairOutcomeTier.Temporary;
            site.RelapseAtTurn = 80; // the lantern's temporary state is valid independent of current weather
            OpenDialogue(elder, player);
            TakeChoice(row => row.Target == original);
            TakeChoice(row => row.GetAction("GiveItem") == itemBlueprint);

            var pack = player.GetPart<InventoryPart>();
            var paper = pack.Objects.Single(item => item.BlueprintName == itemBlueprint);
            Assert.AreEqual(1, paper.GetPart<StackerPart>()?.StackCount ?? 1);
            Assert.True(elder.Properties.ContainsKey(givenProperty));
            Assert.True(pack.RemoveObject(paper));
            OpenDialogue(elder, player);
            Assert.False(ConversationManager.VisibleChoices.Any(row => row.Target == original), "losing the original does not create a replacement");
            Assert.True(ConversationManager.VisibleChoices.Any(row => row.Target == reminder), "while temporary the materials may still help");

            foreach (var stage in new[] { RepairStage.StableRepair, RepairStage.ImprovedWithCaretaker })
            {
                site.Stage = stage;
                site.RelapseAtTurn = null;
                OpenDialogue(elder, player);
                Assert.False(ConversationManager.VisibleChoices.Any(row => row.Target == original || row.Target == reminder));
                Assert.True(ConversationManager.VisibleChoices.Any(row => IsFollowUp(row, subject)));
                Assert.True(elder.Properties.ContainsKey(givenProperty), "the older handover is retained as history");
                Assert.IsEmpty(pack.Objects);
            }
        }

        [TestCase("listener elsewhere")]
        [TestCase("inactive village")]
        [TestCase("wrong elder stamp")]
        public void ElderFollowUpDoesNotDiscloseAnotherLocalContext(string change)
        {
            var (world, village, other, elder, player) = PlaceLocalElder();
            world.SettlementManager.GetSite(SettlementId, "MainWell").Stage = RepairStage.StableRepair;
            OpenDialogue(elder, player);
            Assert.True(ConversationManager.VisibleChoices.Any(row => IsFollowUp(row, "well")));
            switch (change)
            {
                case "listener elsewhere":
                    Assert.True(village.RemoveEntity(player));
                    Assert.True(other.AddEntity(player, 10, 10));
                    break;
                case "inactive village": world.SetActiveZone(other); break;
                case "wrong elder stamp": elder.Properties["SettlementId"] = other.ZoneID; break;
            }
            OpenDialogue(elder, player);
            Assert.False(new[] { "well", "village oven", "watch lantern" }
                .Any(subject => ConversationManager.VisibleChoices.Any(row => IsFollowUp(row, subject))));
        }

        [TestCase("PurifyWaterGrimoire", "KnowsPurifyWater", "WellKeeper_1", "keeper", "well", "MainWell", "AfterPurify")]
        [TestCase("MendingRiteGrimoire", "KnowsMendingRite", "Farmer_1", "farmer", "oven", "VillageOven", "AfterOvenMend")]
        [TestCase("KindleRiteGrimoire", "KnowsKindleRite", "Warden_Lantern_1", "warden", "lantern", "VillageLantern", "AfterKindle")]
        public void ReadingARitePointsToTheConversationWhereItBuysTime(string blueprint, string property,
            string conversation, string role, string objectName, string siteId, string next)
        {
            var factory = new EntityFactory();
            factory.LoadBlueprints(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Content/Blueprints/Objects").text);
            ConversationActions.Factory = factory;
            ConversationLoader.LoadAll();
            var world = new OverworldZoneManager(factory, 64);
            world.SetTurnProvider(() => 20);
            var place = world.GetZone(SettlementId);
            world.SetActiveZone(place);
            var speaker = place.GetAllEntities().Single(e => e.GetPart<ConversationPart>()?.ConversationID == conversation);
            var cell = place.GetEntityCell(speaker);
            var player = factory.CreateEntity("Player");
            Assert.True(place.AddEntity(player, cell.X, cell.Y + 1));
            var book = factory.CreateEntity(blueprint);
            Assert.True(player.GetPart<InventoryPart>().AddObject(book));
            var site = world.SettlementManager.GetSite(SettlementId, siteId);
            var water = siteId == "MainWell";
            var offer = water ? next : siteId == "VillageOven" ? "OvenMendingRite" : "KindleRite";
            OpenDialogue(speaker, player);
            if (water) TakeChoice(row => row.Target == "Fouled");
            Assert.False(ConversationManager.VisibleChoices.Any(row => row.Target == offer));
            ConversationManager.EndConversation();

            var read = new PerformInventoryActionCommand(book, "ReadGrimoire");
            Assert.True(InventorySystem.ExecuteCommand(read, player, place).Success);
            Assert.True(player.Properties.ContainsKey(property));
            Assert.AreEqual(RepairStage.Fouled, site.Stage);
            var announced = MessageLog.GetPendingAnnouncementsSnapshot().Last();
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(book, "ReadGrimoire"), player, place).Success);
            var reread = MessageLog.GetLast();
            OpenDialogue(speaker, player);
            if (water) TakeChoice(row => row.Target == "Fouled");
            else TakeChoice(row => row.Target == offer);
            TakeChoice(row => row.Target == next);
            Assert.AreEqual(RepairStage.TemporarilyPurified, site.Stage);
            Assert.Greater(site.RelapseAtTurn, 20);
            StringAssert.Contains(role, announced);
            StringAssert.Contains(objectName, announced);
            StringAssert.Contains(role, reread);
            StringAssert.Contains(objectName, reread);
            StringAssert.Contains(objectName, book.GetPart<ExaminablePart>()?.GetDescriptionText());
        }

        [Test]
        public void FarmerWithdrawsTheRebuildOfferOnceTheVillageOvenIsAlreadyStable()
        {
            var (world, village, _, _, player) = PlaceLocalElder();
            var farmer = ConversationActions.Factory.CreateEntity("Farmer");
            farmer.Properties["SettlementId"] = SettlementId;
            Assert.True(village.AddEntity(farmer, 10, 11));
            var pack = player.GetPart<InventoryPart>();
            Assert.True(pack.AddObject(ConversationActions.Factory.CreateEntity("OvenBuildersGuide")));
            Assert.True(pack.AddObject(ConversationActions.Factory.CreateEntity("FireClay")));
            OpenDialogue(farmer, player);
            Assert.True(ConversationManager.VisibleChoices.Any(row => row.Target == "OvenRebuild"));

            world.SettlementManager.GetSite(SettlementId, "VillageOven").Stage = RepairStage.StableRepair;
            OpenDialogue(farmer, player);
            Assert.False(ConversationManager.VisibleChoices.Any(row => row.Target == "OvenRebuild"));
            Assert.AreEqual(2, pack.Objects.Count);
        }

        private static (OverworldZoneManager world, Zone village, Zone other, Entity elder, Entity player) PlaceLocalElder()
        {
            var factory = new EntityFactory();
            factory.LoadBlueprints(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Content/Blueprints/Objects").text);
            ConversationActions.Factory = factory;
            ConversationLoader.LoadAll();
            var world = new OverworldZoneManager(factory, 64);
            var village = new Zone(SettlementId);
            var other = new Zone("Overworld.10.14.0");
            world.ReplaceLoadedState(new Dictionary<string, Zone> { { village.ZoneID, village }, { other.ZoneID, other } }, village.ZoneID, null);
            world.SetTurnProvider(() => 10);
            world.SettlementManager.GetOrCreateSettlement(village.ZoneID, new PointOfInterest(POIType.Village, "Sill", "Villagers", 1));
            var elder = factory.CreateEntity("Elder");
            var player = factory.CreateEntity("Player");
            elder.GetPart<ConversationPart>().ConversationID = ElderDialogue;
            elder.Properties["SettlementId"] = village.ZoneID;
            Assert.True(village.AddEntity(elder, 11, 10));
            Assert.True(village.AddEntity(player, 10, 10));
            return (world, village, other, elder, player);
        }

        private static bool IsFollowUp(ChoiceData row, string subject)
            => row.Text?.IndexOf("How is the " + subject + " holding up?", StringComparison.OrdinalIgnoreCase) >= 0;

        private static void OpenDialogue(Entity speaker, Entity listener)
        {
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(speaker, listener));
        }

        private static void TakeChoice(Func<ChoiceData, bool> predicate)
        {
            int index = ConversationManager.VisibleChoices.ToList().FindIndex(row => predicate(row));
            Assert.GreaterOrEqual(index, 0, "the player's ordinary dialogue must offer the choice");
            Assert.True(ConversationManager.SelectChoice(index));
        }
    }
}
