using System.IO;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>A17/A18: real authored handovers spend one unit and must succeed before dialogue advances.</summary>
    public class GameAuditHandoverTests
    {
        private const string SettlementId = SettlementSiteDefinitions.StartingVillageZoneId;
        private EntityFactory _factory;
        private Entity _player;
        private Zone _zone;
        private SettlementManager _manager;
        private int _changes, _dirty;
        private readonly List<string> _messages = new List<string>();
        private InventoryPart Inventory => _player.GetPart<InventoryPart>();

        [OneTimeSetUp]
        public void Load()
        {
            _factory = new EntityFactory();
            _factory.LoadBlueprints(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
        }
        [SetUp]
        public void SetUp()
        {
            FactionManager.Initialize(); PlayerReputation.Reset();
            ConversationManager.EndConversation(); ConversationLoader.Reset();
            ConversationActions.Reset(); ConversationPredicates.Reset(); SettlementRuntime.Reset();
            ConversationActions.Factory = _factory;
            foreach (string file in new[] { "FriendlyNPCs.json", "Wardens.json" })
                ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                    "Resources/Content/Conversations", file)), file);
            _player = new Entity { BlueprintName = "AuditHandoverPlayer" };
            _player.AddPart(new InventoryPart()); _player.AddPart(new PhysicsPart());
            _zone = new Zone(SettlementId); _zone.AddEntity(_player, 10, 10);
            SettlementRuntime.ActiveZone = _zone;
            var world = new OverworldZoneManager(_factory, 64);
            world.ReplaceLoadedState(new Dictionary<string, Zone> { { SettlementId, _zone } }, SettlementId, null);
            world.SetTurnProvider(() => 17);
            _manager = world.SettlementManager;
            _manager.GetOrCreateSettlement(SettlementId, new PointOfInterest(POIType.Village, "Sill", "Villagers", 1));
            _changes = _dirty = 0;
            _manager.SiteStateChanged += (_, __) => _changes++;
            SettlementRuntime.ZoneDirtyCallback = () => _dirty++;
            MessageLog.Clear(); _messages.Clear(); MessageLog.OnMessage = m => _messages.Add(m);
        }
        [TearDown]
        public void TearDown()
        {
            MessageLog.OnMessage = null;
            ConversationManager.EndConversation(); ConversationLoader.Reset();
            ConversationActions.Reset(); ConversationPredicates.Reset(); ConversationActions.Factory = null;
            SettlementRuntime.Reset(); SettlementManager.ResetCurrent(); PlayerReputation.Reset(); FactionManager.Reset();
        }
        private Entity Carry(string bp, int count = 1)
        {
            var item = _factory.CreateEntity(bp); Assert.NotNull(item, bp);
            if (count != 1) { Assert.NotNull(item.GetPart<StackerPart>(), bp + " must really stack"); item.GetPart<StackerPart>().StackCount = count; }
            Assert.IsTrue(Inventory.AddObject(item)); return item;
        }
        private Entity Speaker(string conversation)
        {
            var npc = new Entity(); npc.AddPart(new ConversationPart { ConversationID = conversation });
            npc.Properties["SettlementId"] = SettlementId; _zone.AddEntity(npc, 11, 10); return npc;
        }
        private static void ChooseTarget(string target)
        {
            int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == target);
            Assert.GreaterOrEqual(index, 0, "Actual authored choice must be visible: " + target);
            ConversationManager.SelectChoice(index);
        }
        private void SpentOne(Entity item, int count)
        {
            Assert.AreEqual(count > 1, Inventory.Objects.Contains(item));
            Assert.AreEqual(count > 1 ? count - 1 : 1, item.GetPart<StackerPart>().StackCount);
            if (count > 1) Assert.AreSame(_player, item.GetPart<PhysicsPart>().InInventory);
            else Assert.IsNull(item.GetPart<PhysicsPart>().InInventory);
            Assert.IsFalse(_messages.Any(m => m.StartsWith("You hand over ") && m.Contains("(x")),
                "Handover prose describes one unit, not the remaining stack.");
        }

        [TestCase("MainWell", RepairMethodId.ManualRepair, "WellMaintenanceManual", "SilverSand", 1)]
        [TestCase("MainWell", RepairMethodId.ManualRepair, "WellMaintenanceManual", "SilverSand", 3)]
        [TestCase("VillageOven", RepairMethodId.OvenRebuild, "OvenBuildersGuide", "FireClay", 1)]
        [TestCase("VillageOven", RepairMethodId.OvenRebuild, "OvenBuildersGuide", "FireClay", 3)]
        [TestCase("VillageLantern", RepairMethodId.LanternReforge, "LanternOilRecipe", "WardOil", 1)]
        [TestCase("VillageLantern", RepairMethodId.LanternReforge, "LanternOilRecipe", "WardOil", 3)]
        public void ActualRepair_SpendsOneMaterialAndRetainsManual(string site, RepairMethodId method, string manual, string material, int count)
        {
            Entity book = Carry(manual), item = Carry(material, count);
            Assert.IsTrue(_manager.ApplyRepairMethod(SettlementId, site, method, _player));
            Assert.AreEqual(RepairStage.StableRepair, _manager.GetSite(SettlementId, site).Stage);
            Assert.AreEqual(1, _changes); Assert.IsTrue(Inventory.Objects.Contains(book)); SpentOne(item, count);
        }

        [TestCase("TakeItem", "SilverSand", "SilverSand", 1)]
        [TestCase("TakeItem", "SilverSand", "SilverSand", 3)]
        [TestCase("TakeItemWithTag", "GrimoireCopy", "GrimoireCopy", 1)]
        [TestCase("TakeItemWithTag", "GrimoireCopy", "GrimoireCopy", 3)]
        public void ConversationDonation_SpendsOne(string action, string bp, string argument, int count)
        {
            var item = Carry(bp, count);
            ConversationActions.Execute(action, null, _player, argument); SpentOne(item, count);
        }

        [TestCase("Farmer_1", "VillageOven", "OvenRebuild", "AfterOvenRebuild", "OvenBuildersGuide", "FireClay", false)]
        [TestCase("Farmer_1", "VillageOven", "OvenRebuild", "AfterOvenRebuild", "OvenBuildersGuide", "FireClay", true)]
        [TestCase("Warden_Lantern_1", "VillageLantern", "LanternReforge", "AfterReforge", "LanternOilRecipe", "WardOil", false)]
        [TestCase("Warden_Lantern_1", "VillageLantern", "LanternReforge", "AfterReforge", "LanternOilRecipe", "WardOil", true)]
        public void StaleRepairConfirmation_DoesNotEnterSuccessNode(string conversation, string site, string confirmation, string success, string manual, string material, bool removeMaterial)
        {
            Carry(manual); var item = Carry(material, 3);
            Assert.IsTrue(ConversationManager.StartConversation(Speaker(conversation), _player));
            ChooseTarget(confirmation);
            if (removeMaterial) Inventory.RemoveObject(item);
            else _manager.GetSite(SettlementId, site).Stage = RepairStage.StableRepair;
            ChooseTarget(success);
            Assert.AreEqual(confirmation, ConversationManager.CurrentNode.ID,
                "Required repair refusal must not enter the congratulatory/reward node.");
            Assert.AreEqual(0, _changes); Assert.AreEqual(0, _dirty);
            Assert.AreEqual(3, item.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void ProvisionerExplainsRoadsideCustomsWithoutRequiringOrSpendingTheKit()
        {
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Conversations/Shopkeepers.json")), "Shopkeepers.json");
            int count = Inventory.Objects.Count;
            Assert.True(ConversationManager.StartConversation(Speaker("Shop_Provisioner"), _player));
            ChooseTarget("Roadside");
            Assert.That(ConversationManager.CurrentText, Does.Contain("dried meat").And.Contain("offer").And.Contain("injured"));
            ChooseTarget("LookAfterBox");
            Assert.That(ConversationManager.CurrentText, Does.Contain("guard frame").And.Contain("assign"));
            ChooseTarget("Start");
            Assert.AreEqual(count, Inventory.Objects.Count);
            Assert.AreEqual(0, _changes);
        }

        [Test]
        public void ScribeCopiesTheNamedOriginalEvenIfItIsNotFirstAndNeverSubstitutes()
        {
            var other = Carry("ShatteredRimeGrimoire");
            var kindle = Carry("KindleRiteGrimoire");
            var mending = Carry("MendingRiteGrimoire");
            Assert.True(ConversationManager.StartConversation(Speaker("Scribe_1"), _player));
            ChooseTarget("CopyConfirm");
            int Index() => ConversationManager.VisibleChoices.ToList()
                .FindIndex(c => c.Target == "AfterCopy" && c.Text.Contains("Lantern Rite"));
            Assert.GreaterOrEqual(Index(), 0);
            Inventory.Objects.Reverse();
            ConversationManager.SelectChoice(Index());
            var copy = Inventory.Objects.Single(o => o.HasTag("GrimoireCopy"));
            Assert.AreEqual("KnowsKindleRite", copy.GetPart<GrimoirePart>().KnowledgeProperty);
            Assert.True(copy.HasTag("StudyCopy"));
            Assert.True(Inventory.Objects.Contains(other) && Inventory.Objects.Contains(kindle) && Inventory.Objects.Contains(mending));
            ChooseTarget("Start");
            ChooseTarget("CopyConfirm");
            int stale = Index();
            Assert.GreaterOrEqual(stale, 0);
            Inventory.RemoveObject(kindle);
            ConversationManager.SelectChoice(stale);
            Assert.AreEqual("CopyConfirm", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, Index());
            Assert.AreEqual(1, Inventory.Objects.Where(o => o.HasTag("GrimoireCopy")).Sum(o => o.GetPart<StackerPart>().StackCount));
        }

        [TestCase("Farmer_1", "VillageOven", "TeachBaker", "KnowsMendingRite")]
        [TestCase("Warden_Lantern_1", "VillageLantern", "TeachWarden", "KnowsKindleRite")]
        public void TheLessonUsesTheSelectedCopyNotTheFirstLooseBook(string talk, string siteId, string method, string topic)
        {
            var site = _manager.GetSite(SettlementId, siteId);
            site.Stage = RepairStage.StableRepair;
            var wrong = Carry("GrimoireCopy");
            wrong.GetPart<GrimoirePart>().SkillClassName = "Rites_ShatteredRime";
            wrong.GetPart<RenderPart>().DisplayName = "copy of Shattered Rime";
            var intended = (RepairMethodId)System.Enum.Parse(typeof(RepairMethodId), method);
            Assert.False(_manager.ApplyRepairMethod(SettlementId, siteId, intended, _player));
            var blank = Carry("GrimoireCopy");
            blank.GetPart<RenderPart>().DisplayName = "a blank book";
            var lesson = Carry("GrimoireCopy");
            lesson.GetPart<GrimoirePart>().KnowledgeProperty = topic;
            lesson.GetPart<RenderPart>().DisplayName = "My notes";
            Assert.True(ConversationManager.StartConversation(Speaker(talk), _player));
            ChooseTarget(method);
            int Find(string fragment) => ConversationManager.VisibleChoices.ToList().FindIndex(c =>
                c.Target == "After" + method && c.Text.Contains(fragment));
            Assert.AreEqual(-1, Find("Shattered"));
            Assert.GreaterOrEqual(Find("blank"), 0);
            int selected = Find("My notes");
            Assert.GreaterOrEqual(selected, 0);
            Inventory.Objects.Reverse();
            ConversationManager.SelectChoice(selected);
            Assert.AreEqual(RepairStage.ImprovedWithCaretaker, site.Stage);
            Assert.True(Inventory.Objects.Contains(wrong) && Inventory.Objects.Contains(blank));
            Assert.False(Inventory.Objects.Contains(lesson));
            Assert.AreEqual(1, _changes);
        }

        [Test]
        public void WrongRitesAndOnlyCopiesOfferNeitherAnOriginalNorAnUnrelatedLesson()
        {
            var copy = Carry("GrimoireCopy");
            copy.GetPart<GrimoirePart>().KnowledgeProperty = "KnowsPurifyWater";
            Assert.True(ConversationManager.StartConversation(Speaker("Scribe_1"), _player));
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "CopyConfirm"));
            ConversationManager.EndConversation();

            _manager.GetSite(SettlementId, "VillageOven").Stage = RepairStage.StableRepair;
            Assert.True(ConversationManager.StartConversation(Speaker("Farmer_1"), _player));
            ChooseTarget("TeachBaker");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "AfterTeachBaker"));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "Start"));
            Assert.False(_manager.ApplyRepairMethod(SettlementId, "VillageOven", RepairMethodId.TeachBaker, _player));
            copy.GetPart<GrimoirePart>().KnowledgeProperty = "KnowsKindleRite";
            Assert.False(_manager.ApplyRepairMethod(SettlementId, "VillageOven", RepairMethodId.TeachWarden, _player));
            Assert.True(Inventory.Objects.Contains(copy));
            Assert.AreEqual(0, _changes);
        }

        [Test]
        public void AChangedBookCannotPayForAWickLessonAndCannotSpendASpareInstead()
        {
            var site = _manager.GetSite(SettlementId, "VillageLantern");
            site.Stage = RepairStage.StableRepair;
            var selected = Carry("GrimoireCopy");
            Assert.True(ConversationManager.StartConversation(Speaker("Warden_Lantern_1"), _player));
            ChooseTarget("TeachWarden");
            selected.GetPart<GrimoirePart>().KnowledgeProperty = "KnowsMendingRite";
            var spare = Carry("GrimoireCopy");
            ChooseTarget("AfterTeachWarden");
            Assert.AreEqual("TeachWarden", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(RepairStage.StableRepair, site.Stage);
            Assert.True(Inventory.Objects.Contains(selected) && Inventory.Objects.Contains(spare));
            Assert.AreEqual(0, _changes);
        }

        [TestCase("Farmer_1", "VillageOven", "TeachBaker", "AfterTeachBaker", 1)]
        [TestCase("Farmer_1", "VillageOven", "TeachBaker", "AfterTeachBaker", 3)]
        [TestCase("Warden_Lantern_1", "VillageLantern", "TeachWarden", "AfterTeachWarden", 1)]
        [TestCase("Warden_Lantern_1", "VillageLantern", "TeachWarden", "AfterTeachWarden", 3)]
        public void AuthoredTeaching_ImprovesAndSpendsExactlyOneCopy(string conversation, string site, string confirmation, string success, int count)
        {
            _manager.GetSite(SettlementId, site).Stage = RepairStage.StableRepair;
            var copy = Carry("GrimoireCopy", count);
            Assert.IsTrue(ConversationManager.StartConversation(Speaker(conversation), _player));
            ChooseTarget(confirmation);
            Assert.That(ConversationManager.VisibleChoices.Single(c => c.Target == success).Text,
                Does.Contain("Write").And.Contain("blank grimoire copy"));
            ChooseTarget(success);
            Assert.AreEqual(success, ConversationManager.CurrentNode.ID);
            Assert.AreEqual(RepairStage.ImprovedWithCaretaker, _manager.GetSite(SettlementId, site).Stage);
            Assert.AreEqual(1, _changes); Assert.AreEqual(1, _dirty); SpentOne(copy, count);
        }

        [TestCase("Farmer_1", "VillageOven", "TeachBaker", "AfterTeachBaker")]
        [TestCase("Warden_Lantern_1", "VillageLantern", "TeachWarden", "AfterTeachWarden")]
        public void MissingCopyAfterConfirmation_ChangesNeitherSiteNorSuccessNode(string conversation, string site, string confirmation, string success)
        {
            _manager.GetSite(SettlementId, site).Stage = RepairStage.StableRepair;
            var copy = Carry("GrimoireCopy");
            Assert.IsTrue(ConversationManager.StartConversation(Speaker(conversation), _player));
            ChooseTarget(confirmation); Inventory.RemoveObject(copy); ChooseTarget(success);
            Assert.AreEqual(RepairStage.StableRepair, _manager.GetSite(SettlementId, site).Stage);
            Assert.AreEqual(confirmation, ConversationManager.CurrentNode.ID);
            Assert.AreEqual(0, _changes); Assert.AreEqual(0, _dirty);
        }

        [TestCase(false, true)] [TestCase(true, true)] [TestCase(true, false)]
        public void AuthoredScribeCopy_ReportsOnlyActualDelivery(bool full, bool hasGround)
        {
            var original = Carry("WateringGrimoire");
            if (full) Inventory.MaxWeight = Inventory.GetCarriedWeight();
            Assert.IsTrue(ConversationManager.StartConversation(Speaker("Scribe_1"), _player));
            ChooseTarget("CopyConfirm");
            if (!hasGround) SettlementRuntime.ActiveZone = null;
            ChooseTarget("AfterCopy");
            bool allowed = !full || hasGround;
            var copies = Inventory.Objects.Concat(_zone.GetAllEntities()).Where(e => e.BlueprintName == "GrimoireCopy").ToList();
            Assert.AreEqual(allowed ? 1 : 0, copies.Count);
            Assert.AreEqual(allowed ? "AfterCopy" : "CopyConfirm", ConversationManager.CurrentNode.ID);
            Assert.IsTrue(Inventory.Objects.Contains(original));
            if (allowed)
            {
                Assert.AreEqual("Hydromancy_ConjureRain", copies[0].GetPart<GrimoirePart>().SkillClassName);
                Assert.AreEqual(full, _zone.GetEntityCell(copies[0]) != null);
                if (full)
                {
                    Assert.IsTrue(_messages.Any(m => m.Contains("at your feet")));
                    Inventory.MaxWeight = -1;
                    _player.Statistics["Strength"] = new Stat { Name = "Strength", BaseValue = 16, Min = 1, Max = 50 };
                    Assert.True(InventorySystem.Pickup(_player, copies[0], _zone));
                }
                Assert.False(TradeSystem.CanBeTraded(copies[0], _player, Speaker("Scribe_1"), "Sell"));
            }
            else Assert.IsFalse(_messages.Any(m => m.Contains("You receive")));
        }
        [Test]
        public void FreeStudyCopiesCanBeReadAndTaughtButCannotFundTheNextPurchase()
        {
            var original = Carry("MendingRiteGrimoire");
            Assert.True(ConversationManager.StartConversation(Speaker("Scribe_1"), _player));
            ChooseTarget("CopyConfirm"); ChooseTarget("AfterCopy"); ChooseTarget("Start");
            ChooseTarget("CopyConfirm"); ChooseTarget("AfterCopy");
            ConversationManager.EndConversation();
            var copies = Inventory.Objects.Where(i => i.HasTag("GrimoireCopy")).ToArray();
            Assert.AreEqual(2, copies.Sum(i => i.GetPart<StackerPart>().StackCount));
            var merchant = _factory.CreateEntity("Merchant");
            TradeSystem.SetDrams(merchant, 200);
            var deal = new BarterDeal(_player, merchant);
            Assert.True(deal.SetGive(original, 1));
            foreach (var copy in copies)
            {
                Assert.False(SecondExplorationActions.Special(copy), "A study copy can still change hands outside a sale.");
                Assert.True(ItemExamineService.TryDescribeDetails(copy, out string details));
                StringAssert.Contains("study mark", details);
                Assert.False(deal.SetGive(copy, 1));
                Assert.False(TradeSystem.SellToTrader(_player, merchant, copy));
                Assert.True(Inventory.Objects.Contains(copy));
                Assert.False(TradeSystem.CanBeTraded(PartRoundTripHelper.RoundTripEntity(copy), _player, merchant, "Sell"));
            }
            Assert.AreEqual(200, TradeSystem.GetDrams(merchant));
            Assert.True(InventorySystem.PerformAction(_player, copies[0], "ReadGrimoire", _zone));
            Assert.True(_player.Properties.ContainsKey("KnowsMendingRite"));
            _manager.GetSite(SettlementId, "VillageOven").Stage = RepairStage.StableRepair;
            Assert.True(ConversationManager.StartConversation(Speaker("Farmer_1"), _player));
            ChooseTarget("TeachBaker"); ChooseTarget("AfterTeachBaker");
            Assert.AreEqual(RepairStage.ImprovedWithCaretaker, _manager.GetSite(SettlementId, "VillageOven").Stage);
            Assert.AreEqual(1, Inventory.Objects.Single(i => i.HasTag("GrimoireCopy")).GetPart<StackerPart>().StackCount);
            Assert.True(Inventory.Objects.Contains(original));
        }

        [TestCase("IfHaveItem", "SilverSand", "SilverSand", 0)]
        [TestCase("IfHaveItem", "SilverSand", "SilverSand", 1)]
        [TestCase("IfHaveItemWithTag", "GrimoireCopy", "GrimoireCopy", 0)]
        [TestCase("IfHaveItemWithTag", "GrimoireCopy", "GrimoireCopy", 1)]
        public void ItemPredicates_RequireAPositiveCarriedUnit(string predicate, string bp, string argument, int count)
        {
            var item = Carry(bp); item.GetPart<StackerPart>().StackCount = count;
            Assert.AreEqual(count > 0, ConversationPredicates.Evaluate(predicate, null, _player, argument));
        }

        [TestCase("CurationSorter_1", "Carriage", "BogBodyCourier", "SealedBogTakenBody", false)]
        [TestCase("CurationSorter_1", "Carriage", "BogBodyCourier", "SealedBogTakenBody", true)]
        [TestCase("ConcordFactor_1", "Contract", "PruningContract", "PruningWrit", false)]
        [TestCase("ConcordFactor_1", "Contract", "PruningContract", "PruningWrit", true)]
        public void AuthoredQuestOffer_RequiresActualCargoDeliveryBeforeStarting(string conversation, string confirmation, string quest, string cargo, bool ground)
        {
            StoryletRegistry.Reset(); StoryletPart.Current = new StoryletPart();
            NarrativeStatePart.Current = new NarrativeStatePart();
            try
            {
                StoryletRegistry.LoadFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                    "Resources/Content/Data/Storylets", quest + ".json")));
                Inventory.MaxWeight = 0;
                Assert.IsTrue(ConversationManager.StartConversation(Speaker(conversation), _player));
                ChooseTarget(confirmation);
                if (!ground) SettlementRuntime.ActiveZone = null;
                ChooseTarget("Accepted");
                Assert.AreEqual(ground, StoryletPart.Current.IsQuestActive(quest));
                Assert.AreEqual(ground ? "Accepted" : confirmation, ConversationManager.CurrentNode.ID);
                Assert.AreEqual(ground ? 1 : 0, _zone.GetAllEntities().Count(e => e.BlueprintName == cargo));
                Assert.IsFalse(Inventory.Objects.Any(e => e.BlueprintName == cargo));
            }
            finally
            {
                StoryletRegistry.Reset(); StoryletPart.Current = null;
                StoryletPart.LocalPlayer = null; NarrativeStatePart.Current = null;
            }
        }
    }
}
