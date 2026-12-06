using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public class CinderholdGroveReferralTests
    {
        const string Ask = "Who can tell me the Choir's law on digging iron?";
        const string Elsewhere = "Is there another place I could ask?";
        const string Buy = "Where could I buy loose choir-iron?";
        EntityFactory factory;
        OverworldZoneManager manager;
        Zone town;
        Entity player, smith;
        RegionalRequestPart request;
        HotbarSaveFixture scope;

        [OneTimeSetUp]
        public void Load()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            ConversationLoader.LoadAll();
        }

        [SetUp]
        public void AtTheForge()
        {
            scope = new HotbarSaveFixture(false, false);
            LootTableRegistry.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot/LootTables.json")));
            manager = OverworldZoneManager.CreateDetached(factory, 64);
            town = manager.GetZone("Overworld.6.6.0");
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            smith = town.GetReadOnlyEntitiesWithPart<RegionalRequestPart>().Single(e => e.GetPart<RegionalRequestPart>().DefinitionId == "cinderhold-iron");
            request = smith.GetPart<RegionalRequestPart>();
            player = factory.CreateEntity("Player");
            StoryletPart.LocalPlayer = player;
            var at = town.GetEntityCell(smith);
            var frontage = Enumerable.Range(0, 8).Select(d => town.GetCellInDirection(at.X, at.Y, d)).First(c => c != null && !c.BlocksMovement());
            Assert.True(town.AddEntity(player, frontage.X, frontage.Y));
        }

        [TearDown]
        public void Leave()
        {
            ConversationManager.EndConversation();
            scope?.Dispose();
            LootTableRegistry.ResetForTests();
        }

        int Row(string text) => ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text == text);
        void Chat(Entity speaker) => Assert.True(ConversationManager.StartConversation(speaker, player));
        void AskQuestion(string text)
        {
            int row = Row(text);
            Assert.GreaterOrEqual(row, 0, text);
            Assert.True(ConversationManager.SelectChoice(row));
        }

        void ClearCounterOre()
        {
            var shelf = smith.GetPart<InventoryPart>();
            foreach (var ore in shelf.Objects.Where(item => item.BlueprintName == "ChoirIron").ToArray())
                Assert.True(shelf.RemoveObject(ore));
        }

        [TestCase(false, false)] [TestCase(true, false)] [TestCase(false, true)]
        public void StepAsideKeepsItsKeyBesideChatAndTheSmithsRequest(bool accepted, bool blocked)
        {
            // This fixture's detached map omits the resident services normally installed in Cinderhold.
            if (!smith.HasPart<CivilianCourtesyPart>()) smith.AddPart(new CivilianCourtesyPart());
            if (accepted) Assert.True(request.TryAct(player, town, "accept"));
            var at = town.GetEntityCell(smith);
            for (int y = at.Y - 1; y <= at.Y + 1; y++)
                for (int x = at.X - 1; x <= at.X + 1; x++)
                    if (town.GetCell(x, y) is { } cell)
                        cell.IsVisible = cell.Explored = !blocked || cell == at;

            var rows = WorldInteractionSystem.GatherCellActions(smith, at, player);
            var step = rows.Single(row => row.Key == 's');
            Assert.AreEqual("StepAside", step.Name);
            Assert.AreEqual(blocked, step.IsDisabled);
            Assert.AreEqual("Chat", rows.Single(row => row.Key == 'c').Command);
            Assert.AreEqual("RegionalRequest:read", rows.Single(row => row.Key == 'q').Command);
            Assert.AreEqual(accepted ? "RegionalRequest:release" : "RegionalRequest:accept",
                rows.Single(row => row.Key == (accepted ? 'u' : 'a')).Command);
        }

        [TestCase(false)] [TestCase(true)]
        public void ActualSmithAnswersBeforeTheJobAndAfterDeliveringLooseOre(bool delivered)
        {
            if (delivered)
            {
                Assert.True(request.TryAct(player, town, "accept"));
                Assert.True(player.GetPart<InventoryPart>().AddObject(factory.CreateEntity("ChoirIron")));
                Assert.True(request.TryAct(player, town, "deliver"));
            }
            int areas = manager.CachedZoneCount, funds = TradeSystem.GetDrams(player), standing = PlayerReputation.Get("RotChoir");
            var notes = player.Properties.Where(p => p.Key.StartsWith("RegionalSituationNote:")).ToArray();
            Chat(smith);
            Assert.GreaterOrEqual(Row("What should I carry out there?"), 0);
            AskQuestion(Buy);
            Assert.That(ConversationManager.CurrentText, Does.Contain("arcanist in Sill").And.Contain("sometimes").And.Contain("shelf today"));
            if (delivered) StringAssert.StartsWith("I have loose choir-iron here.", ConversationManager.CurrentText);
            AskQuestion("Back to the forge.");
            AskQuestion(Ask);
            Assert.That(ConversationManager.CurrentText, Does.Contain("fire in the fungal fields").And.Contain("plenty of fields have none").And.Contain("trade for a piece"));
            AskQuestion(Elsewhere);
            Assert.That(ConversationManager.CurrentText, Does.Contain("(5,4) on the world map").And.Contain("down once to the ledges and again to the vault").And.Contain("dangerous"));
            AskQuestion("Back to the forge.");
            AskQuestion(Ask);
            Assert.False(ConversationManager.SelectChoice(Row("I'll leave the ground alone. Farewell.")));
            Assert.AreEqual(delivered, request.Completed);
            CollectionAssert.AreEqual(notes, player.Properties.Where(p => p.Key.StartsWith("RegionalSituationNote:")).ToArray());
            Assert.AreEqual(areas, manager.CachedZoneCount);
            Assert.AreEqual(funds, TradeSystem.GetDrams(player));
            Assert.AreEqual(standing, PlayerReputation.Get("RotChoir"));
        }

        [Test]
        public void AcceptedEditionTwoRequestHasABuyingLeadWithoutGeneratingOrInspectingSill()
        {
            typeof(WorldMap).GetMethod("SetSpreadGeographyVersion", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(manager.WorldMap, new object[] { 2 });
            Assert.True(request.TryAct(player, town, "accept"));
            manager.WorldMap.SetPOI(5, 6, new PointOfInterest(POIType.Village, "Elsewhere"));
            Assert.False(manager.CachedZones.ContainsKey(WorldMap.StartingZoneID));
            Chat(smith);
            Assert.AreEqual(-1, Row(Ask));
            AskQuestion(Buy);
            Assert.AreEqual("LooseIron", ConversationManager.CurrentNode.ID);
            Assert.True(request.Accepted);
            Assert.False(request.Completed);
            Assert.False(manager.CachedZones.ContainsKey(WorldMap.StartingZoneID));
        }

        [TestCase(false)] [TestCase(true)]
        public void BuyingLeadRechecksSillOnSelection(bool replaced)
        {
            ClearCounterOre();
            Chat(smith);
            int row = Row(Buy);
            Assert.GreaterOrEqual(row, 0);
            manager.WorldMap.SetPOI(10, 10, replaced ? new PointOfInterest(POIType.Village, "Elsewhere") : null);
            Assert.True(ConversationManager.SelectChoice(row));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, Row(Buy));
            Assert.GreaterOrEqual(Row(Ask), 0);
        }

        [TestCase(false)] [TestCase(true)]
        public void TheSmithCanShowHisActualOreInTradeThenStopOfferingIt(bool sill)
        {
            ClearCounterOre();
            if (!sill) manager.WorldMap.SetPOI(10, 10, null);
            var ore = factory.CreateEntity("ChoirIron");
            Assert.True(smith.GetPart<InventoryPart>().AddObject(ore));
            TradeSystem.SetDrams(player, 3);
            var tick = WorldClock.CurrentTick;
            int areas = manager.CachedZoneCount;
            Chat(smith);
            AskQuestion(Buy);
            StringAssert.StartsWith("I have loose choir-iron here.", ConversationManager.CurrentText);
            Assert.AreEqual(sill, ConversationManager.CurrentText.Contains("arcanist in Sill"));
            Assert.AreEqual(3, TradeSystem.GetDrams(player));
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            Assert.False(request.Accepted);
            Assert.AreSame(smith, ore.GetPart<PhysicsPart>().InInventory);
            Assert.False(ConversationManager.SelectChoice(Row("[Let's trade.]")));
            try { Assert.AreSame(smith, ConversationManager.PendingTradePartner); }
            finally { ConversationManager.PendingTradePartner = null; }
            CollectionAssert.Contains(TradeSystem.GetTraderStock(smith), ore);

            TradeSystem.SetDrams(player, TradeSystem.GetBuyPrice(ore, TradeSystem.GetTradePerformance(player), smith));
            Assert.True(TradeSystem.BuyFromTrader(player, smith, ore, out var reason), reason);
            Assert.AreSame(player, ore.GetPart<PhysicsPart>().InInventory);
            Chat(smith);
            if (sill)
            {
                AskQuestion(Buy);
                StringAssert.StartsWith("I'd ask for the arcanist in Sill.", ConversationManager.CurrentText);
            }
            else Assert.AreEqual(-1, Row(Buy));
            Assert.AreEqual(areas, manager.CachedZoneCount);
        }

        [TestCase("reserved")] [TestCase("no trade")] [TestCase("foreign owner")] [TestCase("special")]
        public void TheLocalAnswerUsesSaleableOwnedStock(string condition)
        {
            ClearCounterOre();
            var ore = factory.CreateEntity("ChoirIron");
            Assert.True(smith.GetPart<InventoryPart>().AddObject(ore));
            switch (condition)
            {
                case "reserved": ore.AddPart(new LocalPorterReservationPart()); break;
                case "no trade": ore.Tags["NoTrade"] = ""; break;
                case "foreign owner": ore.GetPart<PhysicsPart>().InInventory = player; break;
                case "special":
                    var stock = smith.GetPart<MerchantStockPart>() ?? new MerchantStockPart();
                    if (stock.ParentEntity == null) smith.AddPart(stock);
                    stock.Specials.Clear();
                    stock.SpecialKeys.Clear();
                    stock.Specials.Add(ore);
                    stock.SpecialKeys.Add(null);
                    Assert.True(MerchantStockService.IsSpecial(smith, ore));
                    break;
            }
            Chat(smith);
            AskQuestion(Buy);
            Assert.AreEqual(condition == "special", ConversationManager.CurrentText.StartsWith("I have loose choir-iron here."));
            StringAssert.Contains("arcanist in Sill", ConversationManager.CurrentText);
        }

        [TestCase(false)] [TestCase(true)]
        public void AbsentOrReplacedMouthDropsOnlyTheCathedralReferral(bool replacement)
        {
            Chat(smith);
            AskQuestion(Ask);
            int row = Row(Elsewhere);
            Assert.GreaterOrEqual(row, 0);
            manager.WorldMap.SetPOI(5, 4, replacement ? new PointOfInterest(POIType.Sinkhole, "Lampwell") : null);
            Assert.True(ConversationManager.SelectChoice(row));
            Assert.AreEqual("GroveFires", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, Row(Elsewhere));
            AskQuestion("Back to the forge.");
            AskQuestion(Ask);
            Assert.AreEqual(-1, Row(Elsewhere));
        }

        [Test]
        public void SecondWeaponsmithWithCopiedRequestCannotGiveTheReferral()
        {
            var other = factory.CreateEntity("Weaponsmith");
            var at = town.GetEntityCell(smith);
            Assert.True(town.RemoveEntity(smith));
            Assert.True(town.AddEntity(other, at.X, at.Y));
            other.AddPart(new RegionalRequestPart { DefinitionId = request.DefinitionId, InstanceId = request.InstanceId, RecipientId = other.ID });
            Chat(other);
            Assert.GreaterOrEqual(Row("What should I carry out there?"), 0);
            Assert.AreEqual(-1, Row(Ask));
            Assert.AreEqual(-1, Row(Buy));
        }

        [TestCase("distance")] [TestCase("dead")] [TestCase("field")] [TestCase("inactive")]
        public void ChoosingTheQuestionRechecksTheRealEncounter(string change)
        {
            Chat(smith);
            int ask = Row(Ask);
            Assert.GreaterOrEqual(ask, 0);
            if (change == "distance")
            {
                Assert.True(town.RemoveEntity(player));
                Assert.True(town.AddEntity(player, 0, 0));
            }
            if (change == "dead") smith.GetStat("Hitpoints").BaseValue = 0;
            if (change == "field") manager.WorldMap.SetPOI(5, 6, new PointOfInterest(POIType.Village, "Elsewhere"));
            if (change == "inactive") manager.SetActiveZone(new Zone("Elsewhere"));
            Assert.True(ConversationManager.SelectChoice(ask));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, Row(Ask));
            if (change != "field") Assert.AreEqual(-1, Row(Buy));
        }
    }
}
