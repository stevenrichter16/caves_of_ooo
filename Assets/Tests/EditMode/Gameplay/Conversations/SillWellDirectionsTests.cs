using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SillWellDirectionsTests
    {
        private HotbarSaveFixture scope;
        private OverworldZoneManager world;
        private Zone town;
        private EntityFactory factory;
        private Entity player, scribe, keeper, elder;
        private StoryletPart acts;
        private static string Quest => ConcernRegistry.QuestIdFor("sill.well");

        [SetUp]
        public void SetUp()
        {
            scope = new HotbarSaveFixture(false, false);
            factory = GrovelandsCompositionTests.Factory();
            ConversationActions.Factory = factory;
            world = new OverworldZoneManager(factory, 65);
            town = world.GetZone(WorldMap.StartingZoneID);
            world.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            ConversationLoader.LoadAll();
            player = factory.CreateEntity("Player");
            StoryletPart.LocalPlayer = player;
            StoryletPart.Current = acts = new StoryletPart();
            NarrativeStatePart.Current = new NarrativeStatePart();
            scribe = Resident("Scribe", "Scribe_1");
            keeper = Resident("WellKeeper", "WellKeeper_1");
            elder = Resident("Elder", "Elder_Well_1");
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            scope.Dispose();
        }

        private Entity Resident(string blueprint, string dialogue) =>
            town.GetReadOnlyEntitiesWithPart<ConversationPart>().Single(e => e.BlueprintName == blueprint
                && e.GetPart<ConversationPart>().ConversationID == dialogue && e.GetProperty("SettlementId") == town.ZoneID);

        private void Visit(Entity speaker)
        {
            ConversationManager.EndConversation();
            if (town.GetEntityCell(player) != null) Assert.True(town.RemoveEntity(player));
            var cell = town.GetEntityCell(speaker);
            Assert.True(town.AddEntity(player, cell.X == Zone.Width - 1 ? cell.X - 1 : cell.X + 1, cell.Y));
            Assert.True(ConversationManager.StartConversation(speaker, player));
        }

        private void Accept()
        {
            acts.StartQuest(new QuestState { QuestId = Quest });
            acts.SetGiver(Quest, keeper, town);
        }

        private static int DirectionRow() => ConversationManager.VisibleChoices.ToList().FindIndex(
            choice => choice.GetAction("AskSillWellDirections") != null);

        private static void Go(string target)
        {
            int row = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Target == target);
            Assert.GreaterOrEqual(row, 0, target);
            Assert.True(ConversationManager.SelectChoice(row));
        }

        private static string Ask()
        {
            int row = DirectionRow();
            Assert.GreaterOrEqual(row, 0);
            Assert.True(ConversationManager.SelectChoice(row));
            Assert.AreEqual("SillWellDirections", ConversationManager.CurrentNode.ID);
            return ConversationManager.CurrentNode.Text;
        }

        private static string ReadTopic(string topic)
        {
            Go(topic);
            string text = ConversationManager.CurrentText;
            Go("Start");
            return text;
        }

        [TestCase("Fields")]
        [TestCase("WellClue")]
        public void FarmerDistinguishesTheCurrentWellFromTheGeneralFieldsAccount(string topic)
        {
            var farmer = Resident("Farmer", "Farmer_1");
            Visit(farmer);
            var site = world.SettlementManager.GetSite(town.ZoneID, "MainWell");
            Assert.AreEqual(RepairStage.Fouled, site.Stage);
            string fouled = ReadTopic(topic);
            Assert.That(fouled, Does.Contain("heard").And.Contain("cistern").And.Contain("don't know where"));
            Assert.That(fouled, Does.Contain("bitter").And.Contain("square").And.Contain("crack"));
            site.Stage = RepairStage.TemporarilyPurified;
            Assert.That(ReadTopic(topic), Does.Contain("sweet").And.Contain("crack"));
            site.Stage = RepairStage.StableRepair;
            Assert.That(ReadTopic(topic), Does.Contain("rebuilt"));
            site.Stage = RepairStage.ImprovedWithCaretaker;
            Assert.That(ReadTopic(topic), Does.Contain("keeper").And.Contain("rebuilt"));
            Assert.IsEmpty(SillWellDirections.Read(player));

            // A different resident using these shared nodes cannot speak for Sill's well.
            Accept();
            site.Stage = RepairStage.Fouled;
            scribe.GetPart<ConversationPart>().ConversationID = "Farmer_1";
            Visit(scribe);
            Assert.AreEqual(-1, DirectionRow());
            Go(topic);
            Assert.AreEqual(ConversationManager.CurrentNode.Text, ConversationManager.CurrentText);
            Assert.That(ConversationManager.CurrentText, Is.Not.Empty.And.Not.EqualTo(fouled));
            Assert.That(ConversationManager.CurrentText.ToLowerInvariant(), Does.Not.Contain("cistern"));
            Assert.False(ConversationManager.VisibleChoices.Any(choice => choice.Text.Contains("starts uphill")),
                "The listener can acknowledge a crop observation without confirming a source uphill.");
        }

        [Test]
        public void ReturningListenerCanAskTheFarmerForRecordsWithoutRepeatingTheFieldsAccount()
        {
            player.Properties["HeardWellSeep"] = "true";
            player = PartRoundTripHelper.RoundTripEntityViaTokenGraph(player);
            StoryletPart.LocalPlayer = player;
            var farmer = Resident("Farmer", "Farmer_1");
            Visit(farmer);
            Assert.AreEqual(-1, DirectionRow());
            Assert.That(ReadTopic("OvenTrouble"), Does.Contain("oven"));
            Accept();
            Visit(farmer);
            Assert.IsEmpty(SillWellDirections.Read(player));
            string directions = Ask();
            Assert.That(directions, Does.Contain("village elder").And.Contain("builders' well records"));
            Assert.That(SillWellDirections.Read(player).Single(), Does.Contain(farmer.GetDisplayName()).And.Contain(directions));
            Assert.AreEqual("true", player.GetProperty("HeardWellSeep"));
            Assert.False(elder.Properties.ContainsKey("ElderGaveWellManual"));
            Assert.False(ConversationPredicates.Evaluate("IfHaveItem", elder, player, "WellMaintenanceManual"));
            Assert.AreEqual(0, acts.GetQuestState(Quest).CurrentStageIndex);
        }

        [Test]
        public void FarmerCannotSendTheListenerToWorkOnAMissingOrRepairedWell()
        {
            var farmer = Resident("Farmer", "Farmer_1");
            Accept();
            Visit(farmer);
            var site = world.SettlementManager.GetSite(town.ZoneID, "MainWell");
            site.Stage = RepairStage.ImprovedWithCaretaker;
            ConversationManager.RefreshVisibleChoices();
            Assert.AreEqual(-1, DirectionRow());
            site.Stage = RepairStage.TemporarilyPurified;
            ConversationManager.RefreshVisibleChoices();
            int row = DirectionRow();
            Assert.GreaterOrEqual(row, 0);
            var well = town.GetReadOnlyEntitiesWithPart<WellSitePart>().Single(e =>
                e.GetPart<WellSitePart>().SiteId == "MainWell");
            Assert.True(town.RemoveEntity(well));
            Assert.True(ConversationManager.SelectChoice(row));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, DirectionRow());
            Assert.IsEmpty(SillWellDirections.Read(player));
        }

        [Test]
        public void OriginalScribeRecordsAnAskedForLeadWithoutIssuingTheBook()
        {
            Visit(scribe);
            Assert.AreEqual(-1, DirectionRow());
            Assert.IsEmpty(SillWellDirections.Read(player));
            Accept();
            ConversationManager.RefreshVisibleChoices();
            Assert.True(ConversationManager.VisibleChoices.Any(row => row.Target == "RegionOverview"));
            Assert.IsEmpty(SillWellDirections.Read(player));
            string text = Ask();
            Assert.That(text, Does.Contain("village elder").And.Contain("builders' well records").And.Contain("village merchant"));
            Assert.That(SillWellDirections.Read(player).Single(), Does.Contain(text));
            Assert.False(elder.Properties.ContainsKey("ElderGaveWellManual"));
            Assert.False(ConversationPredicates.Evaluate("IfHaveItem", elder, player, "WellMaintenanceManual"));
            Assert.AreEqual(0, acts.GetQuestState(Quest).CurrentStageIndex);
            Assert.That(SillWellDirections.Read(PartRoundTripHelper.RoundTripEntityViaTokenGraph(player)), Is.EqualTo(SillWellDirections.Read(player)));
        }

        [Test]
        public void KeeperAnswersFromPartsDiscussionAndPaidOrRepairedSiteRevokesTheLead()
        {
            Accept();
            Visit(keeper);
            Assert.AreEqual(-1, DirectionRow());
            Go("Fouled");
            Go("NeedRepair");
            string text = Ask();
            Assert.That(text, Does.Contain("builders' well records"));
            Visit(scribe);
            int row = DirectionRow();
            Assert.GreaterOrEqual(row, 0);
            world.SettlementManager.GetSite(town.ZoneID, "MainWell").Stage = RepairStage.StableRepair;
            Assert.True(ConversationManager.SelectChoice(row));
            Assert.AreEqual("Start", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(-1, DirectionRow());
            Assert.That(SillWellDirections.Read(player).Single(), Does.Contain(keeper.GetDisplayName()));
        }

        [TestCase("Scribe", "Scribe_1")]
        [TestCase("Farmer", "Farmer_1")]
        public void OnceGivenHandbookIsNeverOfferedByProxyOrAttributedToAHouseholdElder(string role, string dialogue)
        {
            var guide = Resident(role, dialogue);
            Accept();
            Visit(elder);
            Go("GiveManual");
            Go("Start");
            Assert.True(ConversationPredicates.Evaluate("IfHaveItem", elder, player, "WellMaintenanceManual"));
            Visit(guide);
            Assert.That(Ask(), Does.Contain("manual you have").And.Not.Contain("Ask the village elder"));
            var inventory = player.GetPart<InventoryPart>();
            Assert.True(inventory.TryConsumeOne(inventory.Objects.Single(e => e.BlueprintName == "WellMaintenanceManual")));
            Visit(guide);
            Assert.That(Ask(), Does.Contain("already gone out").And.Not.Contain("Ask the village elder"));

            Assert.True(town.RemoveEntity(elder));
            var houseElder = factory.CreateEntity("Elder");
            houseElder.Properties["SettlementId"] = town.ZoneID;
            houseElder.AddPart(new HouseDramaPart { DramaID = "Vex", NpcId = "theron", NpcRole = "DiminishedHead" });
            houseElder.GetPart<ConversationPart>().ConversationID = "Drama_Vex_DiminishedHead";
            Assert.True(town.AddEntity(houseElder, 1, 1));
            Visit(guide);
            Assert.That(Ask(), Does.Contain("couldn't tell you where").And.Not.Contain("Ask the village elder"));
        }

        [Test]
        public void LegacyCaretakerWithUnknownRepairerDiscussesCareWithoutAssigningOwnership()
        {
            var site = world.SettlementManager.GetSite(town.ZoneID, "MainWell");
            site.Stage = RepairStage.ImprovedWithCaretaker;
            site.ResolvedByMethod = RepairMethodId.TeachCaretaker;
            Visit(keeper);
            Go("Improved");
            Assert.That(ConversationManager.CurrentText, Does.Contain("maintenance cycle")
                .And.Not.Contain("Sill's hands").And.Not.Contain("contract"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FreeDailyMaintenanceKeepsTheActualRepairAgreement(bool contracted)
        {
            var site = world.SettlementManager.GetSite(town.ZoneID, "MainWell");
            site.Stage = RepairStage.StableRepair;
            site.ResolvedByMethod = contracted ? RepairMethodId.Contracted : RepairMethodId.ManualRepair;
            if (contracted) world.SettlementManager.SetCondition(town.ZoneID, SettlementManager.ContractCondition("MainWell"), true);
            string agreement = contracted ? "still holds the contract" : "stays in Sill's hands";
            Visit(keeper);
            Assert.That(ConversationManager.CurrentText, Does.Not.Contain("bitterness"));
            Go("Stable");
            Assert.That(ConversationManager.CurrentText, Does.Contain(agreement));
            int money = TradeSystem.GetDrams(player);
            Go("AfterTeach");
            Assert.That(ConversationManager.CurrentText, Does.Contain(agreement).And.Contain("myself"));
            Assert.AreEqual(money, TradeSystem.GetDrams(player));
            Assert.AreEqual(RepairStage.ImprovedWithCaretaker, site.Stage);
            Go("Start");
            Go("Improved");
            Assert.That(ConversationManager.CurrentText, Does.Contain(agreement));
        }
    }
}
