using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    public class SettlementConversationTests
    {
        private const string SettlementId = SettlementSiteDefinitions.StartingVillageZoneId;
        private SettlementManager _manager;
        private Entity _speaker;
        private Entity _listener;

        [SetUp]
        public void SetUp()
        {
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
            SettlementManager.ResetCurrent();
            SettlementRuntime.Reset();
            ConversationPredicates.Reset();
            ConversationActions.Reset();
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
    }
}
