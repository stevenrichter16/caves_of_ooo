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

        [TestCase("Farmer_1", "VillageOven", "TeachBaker", "AfterTeachBaker", 1)]
        [TestCase("Farmer_1", "VillageOven", "TeachBaker", "AfterTeachBaker", 3)]
        [TestCase("Warden_Lantern_1", "VillageLantern", "TeachWarden", "AfterTeachWarden", 1)]
        [TestCase("Warden_Lantern_1", "VillageLantern", "TeachWarden", "AfterTeachWarden", 3)]
        public void AuthoredTeaching_ImprovesAndSpendsExactlyOneCopy(string conversation, string site, string confirmation, string success, int count)
        {
            _manager.GetSite(SettlementId, site).Stage = RepairStage.StableRepair;
            var copy = Carry("GrimoireCopy", count);
            Assert.IsTrue(ConversationManager.StartConversation(Speaker(conversation), _player));
            ChooseTarget(confirmation); ChooseTarget(success);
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

        void CopyMenu()
        {
            Assert.True(ConversationManager.StartConversation(Speaker("Scribe_1"), _player));
            ChooseTarget("CopyConfirm");
        }

        ChoiceData[] CopyOffers() => ConversationManager.VisibleChoices.Where(c => c.Target == "AfterCopy").ToArray();

        void SelectBook(ChoiceData choice)
        {
            int index = ConversationManager.VisibleChoices.ToList().IndexOf(choice);
            Assert.GreaterOrEqual(index, 0);
            ConversationManager.SelectChoice(index);
        }

        [Test]
        public void ScribeNamesEachOriginalAndCanCopyTheThirdWithoutMovingTheOthers()
        {
            var originals = new[] { "ShatteredRimeGrimoire", "RenderedSteamGrimoire", "HangingBoltGrimoire", "StormAnvilGrimoire" }
                .Select(bp => Carry(bp)).ToList();
            var chosen = originals[2];
            chosen.GetPart<GrimoireChargePart>().Charges = 1;
            var blank = Carry("GrimoireCopy");
            int drams = TradeSystem.GetDrams(_player);
            CopyMenu();
            var choices = CopyOffers();
            Assert.AreEqual(4, choices.Length);
            StringAssert.DoesNotContain("first original", ConversationManager.CurrentText);
            foreach (var book in originals)
                Assert.AreEqual(1, choices.Count(c => c.Text.Contains(book.GetDisplayName())));
            var selected = choices.Single(c => c.Text.Contains("Hanging Bolt"));
            Assert.True(Inventory.RemoveObject(originals[0]));
            Assert.True(Inventory.AddObject(originals[0]));
            SelectBook(selected);
            Assert.AreEqual("AfterCopy", ConversationManager.CurrentNode.ID);
            Assert.True(originals.All(Inventory.Contains));
            Assert.True(Inventory.Contains(blank));
            Assert.AreEqual(1, chosen.GetPart<GrimoireChargePart>().Charges);
            Assert.AreEqual(drams, TradeSystem.GetDrams(_player));
            var copy = Inventory.Objects.Single(e => e.HasTag("StudyCopy"));
            Assert.AreEqual("study copy of Rite of the Hanging Bolt", copy.GetDisplayName());
            Assert.AreEqual("Rites_HangingBolt", copy.GetPart<GrimoirePart>().SkillClassName);
            Assert.False(copy.HasPart<GrimoireChargePart>());
            Assert.False(copy.HasPart<CommercePart>());
            ChooseTarget("Start"); ChooseTarget("CopyConfirm");
            Assert.AreEqual(4, CopyOffers().Length, "Do not offer a copy of a copy");
            ChooseTarget("Start");
            Assert.AreEqual(1, Inventory.Objects.Count(e => e.HasTag("StudyCopy")));
        }

        [TestCase("removed")] [TestCase("renamed")] [TestCase("replaced")] [TestCase("lesson")]
        [TestCase("repeat-id")] [TestCase("made-copy")] [TestCase("unavailable")]
        public void ScribeNeverFallsBackToAnotherBookWhenTheDisplayedOfferChanges(string fault)
        {
            var first = Carry("PurifyWaterGrimoire");
            var second = Carry("HangingBoltGrimoire");
            CopyMenu();
            var selected = CopyOffers().Last();
            switch (fault)
            {
                case "removed": Inventory.RemoveObject(second); break;
                case "replaced":
                    Inventory.RemoveObject(second);
                    Carry("HangingBoltGrimoire").ID = second.ID;
                    break;
                case "repeat-id": first.ID = second.ID; break;
                case "renamed": second.GetPart<RenderPart>().DisplayName = "restored volume"; break;
                case "lesson": second.GetPart<GrimoirePart>().SkillClassName = "Rites_StormAnvil"; break;
                case "made-copy": second.SetTag("GrimoireCopy"); break;
                case "unavailable": second.GetPart<PhysicsPart>().InInventory = null; break;
            }
            SelectBook(selected);
            Assert.AreEqual("CopyConfirm", ConversationManager.CurrentNode.ID);
            Assert.False(Inventory.Objects.Concat(_zone.GetAllEntities()).Any(e => e.HasTag("StudyCopy")));
            Assert.True(Inventory.Contains(first));
            Assert.False(_messages.Any(m => m.Contains("You receive")));
            ChooseTarget("Start");
        }

        [Test]
        public void ScribeHonorsAnExactEscapedIdAndRefusesASpentReferenceEvenWithAnOriginalLeft()
        {
            var first = Carry("PurifyWaterGrimoire");
            var second = Carry("HangingBoltGrimoire");
            second.ID = "copy %20 +/#1";
            CopyMenu();
            string id = CopyOffers().Last().GetAction("CopyGrimoire");
            Assert.AreEqual(System.Uri.EscapeDataString(second.ID), id);
            Assert.True(ConversationActions.TryExecute("CopyGrimoire", null, _player, id));
            Assert.True(Inventory.RemoveObject(second));
            Assert.False(ConversationActions.TryExecute("CopyGrimoire", null, _player, id));
            Assert.True(Inventory.Contains(first));
            Assert.AreEqual("Rites_HangingBolt", Inventory.Objects.Single(e => e.HasTag("StudyCopy")).GetPart<GrimoirePart>().SkillClassName);
        }

        [Test]
        public void ScribeHidesTheOfferWhenOnlyCopiesAndEmptyStacksRemain()
        {
            Carry("GrimoireCopy");
            var book = Carry("PurifyWaterGrimoire");
            if (!book.HasPart<StackerPart>()) book.AddPart(new StackerPart());
            book.GetPart<StackerPart>().StackCount = 0;
            Assert.True(ConversationManager.StartConversation(Speaker("Scribe_1"), _player));
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "CopyConfirm"));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "Explain"));
            Assert.False(ConversationActions.TryExecute("CopyGrimoire", null, _player, null));
        }

        [Test]
        public void ScribeKeepsDistinctMarksOnLikeTitlesAndDoesNotMutateAuthoredChoices()
        {
            var a = Carry("HangingBoltGrimoire");
            a.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Mine" });
            var b = Carry("HangingBoltGrimoire");
            b.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Gift" });
            CopyMenu();
            var offers = CopyOffers();
            Assert.AreEqual(2, offers.Length);
            Assert.That(offers[0].Text, Does.Contain("Mine"));
            Assert.That(offers[1].Text, Does.Contain("Gift"));
            Assert.AreEqual(2, ConversationManager.CurrentNode.Choices.Count);
            Assert.AreEqual("", ConversationManager.CurrentNode.Choices[0].GetAction("CopyGrimoire"));
            Inventory.RemoveObject(a);
            SelectBook(offers[1]);
            Assert.AreEqual("AfterCopy", ConversationManager.CurrentNode.ID);
            var copy = Inventory.Objects.Single(e => e.HasTag("StudyCopy"));
            Assert.False(copy.HasPart<StorageLabelPart>());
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
            var original = Carry("PurifyWaterGrimoire");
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
            Assert.True(_player.Properties.ContainsKey("KnowsPurifyWater"));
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
