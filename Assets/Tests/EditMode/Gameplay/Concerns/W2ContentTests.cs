using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// W2 (Docs/PLACE-WORK-AND-PROGRESSION.md, content waves): the tier-2 concerns of
    /// Wellmeet, the Salt-Vault, the Drowned Ledger and the Quiet's Door, every approach
    /// played end to end through the real conversation, site, document, cargo, foe,
    /// reputation and consequence systems. Each approach leaves its own place behind.
    /// </summary>
    public sealed class W2ContentTests
    {
        static EntityFactory factory;
        StoryletPart storylets;
        Entity player;
        int turn = 10;
        const string WellmeetZone = "Overworld.8.16.0", FirstTentZone = "Overworld.5.17.0", TallyZone = "Overworld.10.14.0",
            GantryZone = "Overworld.7.8.0", VaultZone = "Overworld.15.15.0", MarrowZone = "Overworld.12.12.0",
            LedgerZone = "Overworld.17.5.0", QuillZone = "Overworld.14.9.0", QuietZone = "Overworld.16.1.0";

        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            FactionManager.Initialize(Resources.Load<TextAsset>("Content/Data/Factions").text);
        }
        [SetUp] public void Setup()
        {
            turn = 10;
            InstallationRegistry.ResetForTests();
            PlaceSiteCatalog.Reset(); PlaceConditionCatalog.Reset(); ReadableDocumentCatalog.ResetForTests();
            StoryletRegistry.Reset(); ConcernRegistry.LoadAll();
            MessageLog.Clear(); Diag.ResetAll(); ConversationActions.Factory = factory; PlayerReputation.Reset();
            FactionManager.Initialize(Resources.Load<TextAsset>("Content/Data/Factions").text); // authored standings: raiders hostile
            storylets = new StoryletPart(); StoryletPart.Current = storylets;
            NarrativeStatePart.Current = new NarrativeStatePart();
            new SettlementManager(() => turn, id => PlaceSiteCatalog.PlaceAt(id) is string name ? new PointOfInterest(POIType.Village, name) : null);
            player = factory.CreateEntity("Player"); StoryletPart.LocalPlayer = player;
            TradeSystem.SetDrams(player, 200);
        }
        [TearDown] public void Cleanup()
        {
            InstallationRegistry.ResetForTests();
            ConversationManager.EndConversation(); PlaceSiteCatalog.Reset(); PlaceConditionCatalog.Reset();
            StoryletRegistry.Reset(); ConcernRegistry.Reset(); StoryletPart.Current = null; StoryletPart.LocalPlayer = null;
            NarrativeStatePart.Current = null; SettlementManager.ResetCurrent(); ConversationActions.Factory = null;
        }

        Zone current;
        Zone Place(string zoneId, params string[] residents)
        {
            var zone = new Zone(zoneId);
            current?.RemoveEntity(player); zone.AddEntity(player, 10, 10); current = zone;
            for (int i = 0; i < residents.Length; i++) zone.AddEntity(factory.CreateEntity(residents[i]), 12 + i, 10);
            return zone;
        }
        void MoveTo(Zone zone) { current.RemoveEntity(player); zone.AddEntity(player, 10, 10); current = zone; }
        Zone Visit(string zoneId)
        {
            var zone = new Zone(zoneId); current.RemoveEntity(player); zone.AddEntity(player, 2, 12); current = zone;
            ConcernWorld.OnZoneEntered(player, zone, arriving: true);
            return zone;
        }
        static Entity Who(Zone z, string bp) => z.GetAllEntities().First(e => e.BlueprintName == bp);
        void Give(string bp, int n) { for (int i = 0; i < n; i++) player.GetPart<InventoryPart>().AddObject(factory.CreateEntity(bp)); }
        void Tick() => storylets.OnTickEnd(NarrativeStatePart.Current);
        int Approach(string id) => NarrativeStatePart.Current.GetFact(ConcernRegistry.ApproachFact(id));
        bool Holds(string zone, string condition) => SettlementManager.Current.HasCondition(zone, condition);
        void ReadPlaced(Zone zone, string documentId)
        {
            var doc = zone.GetAllEntities().First(e => e.GetPart<ReadableDocumentPart>()?.DocumentId == documentId);
            var at = zone.GetEntityPosition(doc); zone.MoveEntity(player, at.x, at.y);
            Assert.True(doc.GetPart<ReadableDocumentPart>().TryRead(player, zone));
        }
        static ChoiceData Choice(NodeData n, string text) => n.Choices.First(c => c.Text.Contains(text));
        static bool HasChoice(NodeData n, string text) => n.Choices.Any(c => c.Text.Contains(text));
        void Take(Entity speaker, NodeData n, string text) => Assert.True(ConversationActions.TryExecuteAll(Choice(n, text).Actions, speaker, player), text);
        NodeData Status(Entity owner, string id) => ConcernConversation.BuildNode("status|" + id, owner, player);
        static Entity[] Foes(Zone zone) => zone.GetAllEntities().Where(e => e.GetProperty(ConcernWorld.FoeProperty) != null).ToArray();
        void KillAll(Zone zone) { foreach (var f in Foes(zone)) f.FireEvent(GameEvent.New("Died")); Tick(); }

        // ════════════════ the wave as a whole ════════════════

        [Test] public void EveryWaveConcernIsTierTwoInItsPlaceAndLintsClean()
        {
            var wave = new[] { "wellmeet.guest", "wellmeet.scales", "saltvault.lastwords", "ledger.stakes", "quiet.dim" };
            foreach (var id in wave)
            {
                var c = ConcernRegistry.Get(id);
                Assert.NotNull(c, id);
                Assert.AreEqual(2, c.Tier, id);
                var place = WorldMapAuthoring.Places.First(p => p.Name == c.Place);
                Assert.AreEqual(2, WorldMapAuthoring.TierAt(place.X, place.Y), id + " sits at a tier-2 place");
                CollectionAssert.IsEmpty(ConcernRegistry.Lint(c, factory), id);
                Assert.GreaterOrEqual(c.Reward.XP, 1000, id + " pays its share of the tier-2 budget");
            }
        }

        // ════════════════ Wellmeet: Under the Cloth ════════════════

        [Test] public void StandingAtTheWashMeetsHarlsKinByName()
        {
            var wellmeet = Place(WellmeetZone, "TentRightHost"); var host = Who(wellmeet, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "wellmeet.guest"));
            Assert.AreEqual("Overworld.8.17.0", ConcernWorld.SiteOf("wellmeet.guest", "stand"), "the dry wash south of town");
            var wash = Visit("Overworld.8.17.0");
            var kin = Foes(wash);
            Assert.AreEqual(3, kin.Length);
            Assert.True(kin.All(k => k.GetDisplayName() == "Harl's kin" && k.BlueprintName == "DesertBandit"));
            Assert.True(kin.All(k => FactionManager.IsHostile(k, player)));
            KillAll(wash);
            Assert.AreEqual(1, Approach("wellmeet.guest"));
            Assert.True(Holds(WellmeetZone, "Wellmeet.KinFaced"));
            Assert.AreEqual(6, PlayerReputation.Get("TentRight"));
            MoveTo(wellmeet);
            int drams = TradeSystem.GetDrams(player);
            Assert.IsNull(ConcernConversation.Report(host, player, "wellmeet.guest"));
            Assert.AreEqual(drams, TradeSystem.GetDrams(player), "the oath is not paid for");
            StringAssert.Contains("dry wash", PlaceConsequences.LineFor(FirstTentZone), "the First Tent has heard");
        }

        [Test] public void AGuestWhoStrikesHarlSKinLosesTheirOwnCloth()
        {
            var wellmeet = Place(WellmeetZone, "TentRightHost"); var host = Who(wellmeet, "TentRightHost");
            StringAssert.Contains("striking another person breaks your own oath", ConcernRegistry.Get("wellmeet.guest").Pitch, "the host warns, as law");
            Assert.IsNull(ConcernConversation.Accept(host, player, "wellmeet.guest"));
            player.ApplyEffect(new UnderTheClothEffect(), host, null);
            var wash = Visit("Overworld.8.17.0");
            var kin = Foes(wash);
            Assert.False(FactionManager.IsHostile(kin[0], player), "under the cloth, the kin hold off");
            var waiting = wash.GetEntityCell(kin[0]);
            waiting.IsVisible = waiting.Explored = true;
            var seen = LookQueryService.BuildSnapshot(player, wash, waiting.X, waiting.Y);
            Assert.That(string.Join(" ", seen.DetailLines), Does.Contain("held by oath").And.Not.Contain("debt paid"));
            Assert.AreNotEqual(CavesOfOoo.Rendering.QudColorParser.BrightRed,
                CavesOfOoo.Rendering.WorldCursorRenderer.GetCursorColor(waiting, player));
            CombatSystem.PerformMeleeAttack(player, kin[0], wash, new System.Random(3));
            Assert.False(player.HasEffect<UnderTheClothEffect>(), "the cloth comes off the one who strikes");
            Assert.AreEqual(UnderTheClothEffect.OathbreakRepLoss, PlayerReputation.Get("TentRight"));
            Assert.True(FactionManager.IsHostile(kin[1], player), "and now they are free to answer");
        }

        [Test] public void WithoutACloth_StrikingTheKinIsNoOathbreak()
        {
            var wellmeet = Place(WellmeetZone, "TentRightHost"); var host = Who(wellmeet, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "wellmeet.guest"));
            var wash = Visit("Overworld.8.17.0");
            CombatSystem.PerformMeleeAttack(player, Foes(wash)[0], wash, new System.Random(3));
            Assert.AreEqual(0, PlayerReputation.Get("TentRight"), "counter-check: no cloth, no oath to break");
        }

        [Test] public void TheBloodPriceIsPaidNotTheOath()
        {
            var wellmeet = Place(WellmeetZone, "TentRightHost"); var host = Who(wellmeet, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "wellmeet.guest"));
            Take(host, Status(host, "wellmeet.guest"), "blood-price");
            Assert.AreEqual(155, TradeSystem.GetDrams(player));
            Tick(); Assert.AreEqual(2, Approach("wellmeet.guest"));
            Assert.True(Holds(WellmeetZone, "Wellmeet.BloodPricePaid")); Assert.False(Holds(WellmeetZone, "Wellmeet.KinFaced"));
            Assert.AreEqual(2, PlayerReputation.Get("TentRight"), "less than standing for her");
            StringAssert.Contains("blood-debt", PlaceConsequences.LineFor(TallyZone), "Tally approves");
        }

        [Test] public void SeenBeforePaymentTheKinStandDownOnlyForTheSettledClaim()
        {
            var home = Place(WellmeetZone, "TentRightHost");
            var host = Who(home, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "wellmeet.guest"));
            var wash = Visit("Overworld.8.17.0");
            var group = Foes(wash);
            Assert.AreEqual(3, group.Length);
            var kin = group[0];
            var here = wash.GetEntityCell(kin);
            here.IsVisible = here.Explored = true;
            var brain = kin.GetPart<BrainPart>();
            brain.CurrentZone = wash;
            var hunt = new KillGoal(player);
            brain.PushGoal(hunt);
            Assert.False(hunt.Finished());
            string Focus() => string.Join(" ", LookQueryService.BuildSnapshot(player, wash, here.X, here.Y).DetailLines);
            string Interact() => string.Join(" ", CavesOfOoo.Rendering.WorldActionMenuUI.BuildStatusLinesFor(kin, here, wash, player, false));
            Assert.That(Focus(), Does.Contain("hostile").And.Contain("tent-right host"));
            Assert.AreEqual(CavesOfOoo.Rendering.QudColorParser.BrightRed,
                CavesOfOoo.Rendering.WorldCursorRenderer.GetCursorColor(here, player));
            Assert.That(Interact(), Does.Contain("blood-price"));
            here.IsVisible = false;
            Assert.IsNull(ConcernWorld.KinNotice(player, kin, wash, here));
            here.IsVisible = true;
            MoveTo(home);
            var menu = Status(host, "wellmeet.guest");
            const string where = "the dry wash south of Wellmeet";
            StringAssert.Contains(where, menu.Text);
            Assert.AreEqual(menu.Text.IndexOf(where), menu.Text.LastIndexOf(where));
            Take(host, menu, "blood-price");
            var receipt = CavesOfOoo.Rendering.QuestLogStateBuilder.Build(StoryletPart.Current);
            Assert.False(receipt.HasRegionalTravel, "The local payment has settled the choice.");
            var pending = receipt.Active.Single();
            Assert.True(pending.WaitingToReport);
            Assert.AreEqual("Payment accepted.", pending.Stages[pending.CurrentStageIndex].Label);
            Assert.That(pending.CurrentObjectives.Single().Text, Does.Contain("after your next turn"));
            Tick();
            Assert.False(CavesOfOoo.Rendering.QuestLogStateBuilder.Build(StoryletPart.Current).Active.Single().WaitingToReport);
            Assert.IsNull(ConcernConversation.Report(host, player, "wellmeet.guest"));
            MoveTo(wash);
            Assert.AreEqual(0, ConcernWorld.OnZoneEntered(player, wash, true));
            Assert.AreEqual(3, Foes(wash).Length);
            Assert.True(hunt.Finished(), "an existing pursuit cannot resume after the debt is settled");
            Assert.True(group.All(k => !FactionManager.IsHostile(k, player) && !FactionManager.IsHostile(player, k)));
            Assert.LessOrEqual(FactionManager.GetFeelingUnfloored(kin, player), FactionManager.HOSTILE_THRESHOLD);
            Assert.That(Focus(), Does.Contain("debt paid").And.Not.Contain("hostile"));
            Assert.That(Interact(), Does.Contain("no quarrel with you"));
            var bandit = factory.CreateEntity("DesertBandit");
            bandit.GetPart<RenderPart>().DisplayName = "Harl's kin";
            Assert.True(wash.AddEntity(bandit, 15, 15));
            Assert.True(FactionManager.IsHostile(bandit, player));
            brain.SetPersonallyHostile(player, false);
            Assert.True(FactionManager.IsHostile(kin, player));
            Assert.That(Focus(), Does.Contain("hostile").And.Contain("quarrel"));
            Assert.False(FactionManager.IsHostile(group[1], player));
        }

        [Test] public void PaymentBeforeFirstVisitDoesNotCreatePursuersEvenBeforeTheNextTick()
        {
            var home = Place(WellmeetZone, "TentRightHost");
            var host = Who(home, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "wellmeet.guest"));
            Take(host, Status(host, "wellmeet.guest"), "blood-price");
            Assert.IsEmpty(Foes(Visit("Overworld.8.17.0")));
        }

        [Test] public void TheBloodPriceCannotBePaidShort()
        {
            var wellmeet = Place(WellmeetZone, "TentRightHost"); var host = Who(wellmeet, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "wellmeet.guest"));
            TradeSystem.SetDrams(player, 44);
            Assert.False(ConversationActions.TryExecuteAll(Choice(Status(host, "wellmeet.guest"), "blood-price").Actions, host, player));
            Tick();
            Assert.AreEqual(0, Approach("wellmeet.guest")); Assert.AreEqual(44, TradeSystem.GetDrams(player), "nothing taken");
        }

        private const string UnderTheCloth = "wellmeet.guest";

        private (Zone wellmeet, Entity host, Zone firstTent, Entity keeper, string receipt) ReturnWithTheFirstTentKeeper(string hostName = null)
        {
            var wellmeet = Place(WellmeetZone, "TentRightHost"); var host = Who(wellmeet, "TentRightHost");
            if (hostName != null) host.GetPart<RenderPart>().DisplayName = hostName;
            Assert.IsNull(ConcernConversation.Accept(host, player, UnderTheCloth));
            Take(host, Status(host, UnderTheCloth), "I'll carry");
            var tent = Place(FirstTentZone, "TentRightHost");
            var firstTentHost = Who(tent, "TentRightHost");
            Assert.IsNull(ConcernConversation.DeliverCargo(firstTentHost, player, UnderTheCloth + "|keepers"));
            string receipt = ConversationManager.CurrentNode.Text;
            Tick(); Assert.AreEqual(3, Approach(UnderTheCloth));
            Assert.True(Holds(WellmeetZone, "Wellmeet.KeepersSent")); Assert.AreEqual(4, PlayerReputation.Get("TentRight"));
            MoveTo(wellmeet);
            var residents = new HashSet<Entity>(wellmeet.GetAllEntities());
            PlaceConsequences.OnZoneEntered(player, wellmeet, arriving: true);
            var keeper = wellmeet.GetAllEntities().Single(entity => !residents.Contains(entity));
            return (wellmeet, host, tent, keeper, receipt);
        }

        private void OpenWellmeetConversation(Entity speaker)
        {
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(speaker, player));
        }

        private static bool AskAboutTheGuest(ChoiceData choice) => choice.Text.Contains("guest's word");

        [Test]
        public void HerWordReachesTheKeepersAndAKeeperComesToWellmeet()
        {
            var (_, host, firstTent, keeper, _) = ReturnWithTheFirstTentKeeper();
            ConversationLoader.LoadAll();
            foreach (var ordinary in new[] { host, Who(firstTent, "TentRightHost") })
            {
                Assert.AreEqual("tent-right host", ordinary.GetDisplayName());
                OpenWellmeetConversation(ordinary);
                Assert.False(ConversationManager.VisibleChoices.Any(AskAboutTheGuest));
                Assert.True(ConversationManager.VisibleChoices.Any(choice => choice.Text.Contains("What does the cloth mean?")));
            }

            Assert.That(keeper.GetDisplayName(), Does.Contain("oath-keeper").And.Contain("First Tent"));
            PlayerReputation.Set("TentRight", PlayerReputation.LIKED_THRESHOLD);
            OpenWellmeetConversation(keeper);
            int question = ConversationManager.VisibleChoices.ToList().FindIndex(AskAboutTheGuest);
            Assert.GreaterOrEqual(question, 0);
            Assert.True(ConversationManager.SelectChoice(question));
            Assert.That(ConversationManager.CurrentText, Does.Contain("Harl's family").And.Contain("day three"));

            OpenWellmeetConversation(keeper);
            int oath = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Text.Contains("swear the oath"));
            Assert.GreaterOrEqual(oath, 0);
            Assert.True(ConversationManager.SelectChoice(oath));
            int swear = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Text.Contains("I swear it"));
            Assert.GreaterOrEqual(swear, 0);
            Assert.True(ConversationManager.SelectChoice(swear));
            Assert.AreEqual(1, NarrativeStatePart.Current.GetFact("TentRight.OathSworn"));

            OpenWellmeetConversation(keeper);
            int hospitality = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Text.Contains("I am your guest"));
            Assert.GreaterOrEqual(hospitality, 0);
            Assert.True(ConversationManager.SelectChoice(hospitality));
            Assert.True(player.HasEffect<UnderTheClothEffect>());
        }

        [Test]
        public void ReturningToWellmeetIdentifiesTheSamePreviouslySavedKeeper()
        {
            var (wellmeet, host, firstTent, keeper, _) = ReturnWithTheFirstTentKeeper();
            string keeperId = keeper.ID;
            var at = wellmeet.GetEntityPosition(keeper);
            // The older arrival stored a stock host with the generated actor's saved identity.
            var legacy = factory.CreateEntity("TentRightHost");
            legacy.ID = keeperId;
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(legacy, factory);
            Assert.True(wellmeet.RemoveEntity(keeper));
            Assert.True(wellmeet.AddEntity(loaded, at.x, at.y));
            MoveTo(firstTent);
            MoveTo(wellmeet);
            PlaceConsequences.OnZoneEntered(player, wellmeet, arriving: true);
            PlaceConsequences.OnZoneEntered(player, wellmeet, arriving: true);

            var present = wellmeet.GetAllEntities().Single(entity => entity.ID == keeperId);
            Assert.AreSame(loaded, present);
            Assert.AreEqual(at, wellmeet.GetEntityPosition(present));
            Assert.AreEqual(2, wellmeet.GetAllEntities().Count(entity => entity.GetPart<ConversationPart>() != null));
            Assert.AreEqual("tent-right host", host.GetDisplayName());
            Assert.That(present.GetDisplayName(), Does.Contain("oath-keeper").And.Contain("First Tent"));
            ConversationLoader.LoadAll();
            OpenWellmeetConversation(present);
            Assert.True(ConversationManager.VisibleChoices.Any(AskAboutTheGuest));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnderTheClothReportBelongsToTheWellmeetHost(bool olderJournal)
        {
            var (wellmeet, host, firstTent, keeper, _) = ReturnWithTheFirstTentKeeper();
            string quest = ConcernRegistry.QuestIdFor(UnderTheCloth);
            if (olderJournal) storylets.SetGiver(quest, null, wellmeet);
            ConversationLoader.LoadAll();
            int TotalExperience() => ProgressionCurve.CumulativeXPToReach(player.GetStatValue("Level"))
                + player.GetStatValue("Experience");
            int experience = TotalExperience();
            OpenWellmeetConversation(keeper);
            Assert.IsNotNull(ConcernConversation.Report(keeper, player, UnderTheCloth));
            Assert.False(ConversationManager.VisibleChoices.Any(choice => choice.Text.ToLowerInvariant().Contains("under the cloth")));
            MoveTo(firstTent);
            Assert.IsNotNull(ConcernConversation.Report(Who(firstTent, "TentRightHost"), player, UnderTheCloth));
            Assert.AreEqual(experience, TotalExperience());

            MoveTo(wellmeet);
            if (!olderJournal)
            {
                var anotherHost = factory.CreateEntity("TentRightHost");
                Assert.True(wellmeet.AddEntity(anotherHost, 13, 10));
                Assert.IsNotNull(ConcernConversation.Report(anotherHost, player, UnderTheCloth));
            }
            OpenWellmeetConversation(host);
            int report = ConversationManager.VisibleChoices.ToList().FindIndex(choice =>
                choice.Text.ToLowerInvariant().Contains("it's done: under the cloth"));
            Assert.GreaterOrEqual(report, 0);
            Assert.True(ConversationManager.SelectChoice(report));
            int collect = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Text.Contains("Collect reward"));
            Assert.GreaterOrEqual(collect, 0);
            ConversationManager.SelectChoice(collect);
            Assert.True(storylets.IsQuestCompleted(quest));
            Assert.AreEqual(experience + 1500, TotalExperience());
            Assert.IsNotNull(ConcernConversation.Report(host, player, UnderTheCloth));
            Assert.AreEqual(experience + 1500, TotalExperience());
        }

        [Test]
        public void UnderTheClothReceiptNamesTheOriginalHost()
        {
            const string hostName = "Nera";
            var (_, _, _, _, receipt) = ReturnWithTheFirstTentKeeper(hostName);
            Assert.That(receipt, Does.Contain("Wellmeet").And.Contain(hostName));
        }

        [TestCase(1, "wash")]
        [TestCase(2, "45 drams")]
        [TestCase(3, "First Tent")]
        public void WellmeetHostRespondsToTheApproachThatActuallyResolvedTheJob(int approach, string expected)
        {
            var wellmeet = Place(WellmeetZone, "TentRightHost");
            var host = Who(wellmeet, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, UnderTheCloth));
            NarrativeStatePart.Current.SetFact(ConcernRegistry.ApproachFact(UnderTheCloth), approach);
            var text = ConcernConversation.BuildNode("report|" + UnderTheCloth, host, player).Text;
            Assert.That(text, Does.Contain(expected));
            Assert.That(text, Does.Not.Contain("went south").And.Not.Contain("ended at dawn"));
        }

        [Test]
        public void AnAlreadyArrivedOathKeeperCannotOfferUnderTheCloth()
        {
            var wellmeet = Place(WellmeetZone, "TentRightHost");
            var host = Who(wellmeet, "TentRightHost");
            SettlementManager.Current.SetCondition(WellmeetZone, "Wellmeet.KeepersSent", true);
            PlaceConsequences.OnZoneEntered(player, wellmeet, arriving: true);
            var keeper = wellmeet.GetAllEntities().Single(entity => entity != player && entity != host);
            ConversationLoader.LoadAll();

            Assert.IsNotNull(ConcernConversation.Accept(keeper, player, UnderTheCloth));
            OpenWellmeetConversation(keeper);
            Assert.False(ConversationManager.VisibleChoices.Any(choice => choice.Text.Contains("Is something wrong here?")));
            Assert.False(storylets.IsQuestActive(ConcernRegistry.QuestIdFor(UnderTheCloth)));
            OpenWellmeetConversation(host);
            Assert.True(ConversationManager.VisibleChoices.Any(choice => choice.Text.Contains("Is something wrong here?")));
            Assert.IsNull(ConcernConversation.Accept(host, player, UnderTheCloth));
        }

        // ════════════════ Wellmeet: Short Weight ════════════════

        [Test]
        public void AScaleInspectionLeadsToTheRightPersonAndOnlyALastingRepairSettlesTheJob()
        {
            var (_, home, scales, _) = OpenWellmeetScales();
            var master = Who(home, "SaltMaster");
            var part = scales.GetPart<PlaceSiteObjectPart>();
            var at = home.GetEntityCell(scales);
            string Menu()
            {
                var lines = new List<string>();
                part.AppendMenuStatus(new DescribeContext { Owner = scales, Cell = at, Zone = home, Viewer = player }, lines);
                return string.Join(" ", lines);
            }
            StringAssert.Contains("salt-master", Menu());
            var bill = RepairExamine.Section(scales, player, home).Text;
            StringAssert.Contains("salt-master", bill);
            StringAssert.Contains("2 iron spikes (used) · have 0", bill);
            Assert.That(bill, Does.Contain("Neither repair needs tools.").And.Not.Contain("Tools and machines"));
            int patchLine = bill.IndexOf("Temporary patch (18 hours)", System.StringComparison.Ordinal);
            Assert.Greater(patchLine, bill.IndexOf("salt-master", System.StringComparison.Ordinal));
            Assert.That(RepairExamine.Section(scales, null, home).Text, Does.Not.Contain("· have "));

            StringAssert.Contains("the pan scales", WorldInteractionSystem.ObservationSentence(scales, true));
            foreach (string buy in PlaceDemandPart.PointerLines(home, player, part.SiteId))
            {
                StringAssert.Contains(buy, Menu());
                StringAssert.Contains(buy, bill);
                Assert.Greater(bill.IndexOf(buy, System.StringComparison.Ordinal), patchLine,
                    "Distinguish the buying lead from the explanation of the damage.");
            }
            var doc = ExamineDocumentBuilder.BuildWorld(scales, home, at, player);
            var how = doc.Sections.Single(s => s.Heading == "How to use").Text;
            Assert.That(how, Does.Contain("direction").And.Contain("beside").And.Not.Contain("iron spike"));
            StringAssert.DoesNotContain("guest-right", Menu());
            Assert.IsFalse(storylets.IsQuestActive(ConcernRegistry.QuestIdFor(ShortWeight)));
            var pitch = ConcernConversation.BuildNode("pitch|" + ShortWeight, master, player);
            Assert.That(pitch.Text, Does.Contain("One approach").And.Contain("tinker").And.Contain("iron spikes").And.Contain("tare-book").And.Not.Contain("charge for"));
            Assert.IsNull(ConcernConversation.Accept(master, player, ShortWeight));
            var journal = CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Active.Single();
            Assert.That(journal.Stages.Single(row => row.StageId == "report").Label, Does.Contain("Wellmeet").And.Contain("salt"));
            Assert.That(TareObjective(), Does.Contain("Tally (2 east, 2 north of Wellmeet)").And.Contain("salt-master"));
            Assert.True(CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).HasRegionalTravel);
            StringAssert.Contains("Short Weight", Menu());
            var mend = journal.CurrentObjectives.Single(o => o.ObjectiveId == "true").Text;
            Assert.That(mend, Does.Contain("2 iron spikes").And.Contain("1 leather binding").And.Contain("job open"));
            StringAssert.Contains(mend, Status(master, ShortWeight).Text);
            Give("SilverSand", 2);
            var patch = Choice(Status(master, ShortWeight), "Patch the pan scales");
            Assert.That(patch.Text, Does.Contain("18 hours").And.Contain("stays open"));
            Assert.True(InventorySystem.PerformAction(player, scales, "PlaceSiteRepair|Patch", home));
            Assert.That(MessageLog.GetPendingAnnouncementsSnapshot().Last(), Does.Contain("Short Weight").And.Contain("stays open"));
            Tick();
            Assert.Zero(Approach(ShortWeight));
            StringAssert.Contains("A patch won't settle it", Menu());
            Give("IronSpikeComponent", 2); Give("LeatherBindingComponent", 1);
            Assert.True(InventorySystem.PerformAction(player, scales, "PlaceSiteRepair|Lasting", home));
            Tick();
            Assert.AreEqual(1, Approach(ShortWeight));
            Assert.IsNull(ConcernConversation.Report(master, player, ShortWeight));
            StringAssert.DoesNotContain("Short Weight", Menu());
            Assert.That(CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Completed.Single(),
                Does.Contain("Short Weight").And.Contain("scales").And.Not.Contain("deduction"));
            StringAssert.DoesNotContain("salt-master", Menu());
        }

        [Test]
        public void MendingFirstIsRecognizedWithoutInventingAnotherCrack()
        {
            var (_, home, scales, _) = OpenWellmeetScales();
            var master = Who(home, "SaltMaster");
            Give("IronSpikeComponent", 2); Give("LeatherBindingComponent", 1);
            Assert.True(InventorySystem.PerformAction(player, scales, "PlaceSiteRepair|Lasting", home));
            StringAssert.DoesNotContain("Short Weight stays open", MessageLog.GetPendingAnnouncementsSnapshot().Last());
            string pitch = ConcernConversation.BuildNode("pitch|" + ShortWeight, master, player).Text;
            Assert.That(pitch, Does.Contain("already").And.Not.Contain("is cracked").And.Not.Contain("tare-book"));
            Assert.IsNull(ConcernConversation.Accept(master, player, ShortWeight));
            Tick();
            Assert.AreEqual(1, Approach(ShortWeight));
            Assert.IsNull(ConcernConversation.Report(master, player, ShortWeight));
        }

        [Test] public void TheScalesTrueForGoodOnlyWithIron()
        {
            var (_, wellmeet, _, merchant) = OpenWellmeetScales();
            var master = Who(wellmeet, "SaltMaster");
            Assert.IsNull(ConcernConversation.Accept(master, player, "wellmeet.scales"));
            Give("SilverSand", 2);
            Take(master, Status(master, "wellmeet.scales"), "Patch the pan scales");
            Tick(); Assert.AreEqual(0, Approach("wellmeet.scales"), "sand holds for now; it is not true");
            Give("IronSpikeComponent", 2); Give("LeatherBindingComponent", 1);
            Take(master, Status(master, "wellmeet.scales"), "Repair the pan scales");
            Tick(); Assert.AreEqual(1, Approach("wellmeet.scales"));
            var report = CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Active.Single();
            Assert.That(report.Stages.Single(row => row.StageId == "work").Label, Does.Contain("mended").And.Not.Contain("deduction"));
            Assert.True(Holds(WellmeetZone, "Wellmeet.ScalesTrue"));
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(merchant), 1e-9);
            Assert.IsNull(ConcernConversation.Report(master, player, "wellmeet.scales"));
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "PaleSalt"), "paid in Pale-Salt");
        }

        [Test]
        public void AHostileOfficeExplainsWhyAnActiveJobCannotBeReportedWithoutLeakingAnOffer()
        {
            var (_, home, _, _) = OpenWellmeetScales();
            var master = Who(home, "SaltMaster");
            ConversationLoader.LoadAll();
            master.GetPart<BrainPart>().SetPersonallyHostile(player, false);
            Assert.False(ConversationManager.StartConversation(master, player));
            StringAssert.DoesNotContain("Short Weight", MessageLog.GetLast());
            // Simulate an already accepted job, then try the very same person again.
            Assert.IsNull(ConcernConversation.Accept(master, player, ShortWeight));
            Assert.False(ConversationManager.StartConversation(master, player));
            Assert.That(MessageLog.GetLast(), Does.Contain("Short Weight").And.Contain("hostile").And.Contain("report"));
            Assert.True(storylets.IsQuestActive(ConcernRegistry.QuestIdFor(ShortWeight)));
        }

        [Test]
        public void AskingForPartsReflectsTheCurrentPackAndNeverAcceptsOrRevealsTheLedger()
        {
            var (manager, home, _, merchant) = OpenWellmeetScales();
            var master = Who(home, "SaltMaster");
            var key = "parts|" + ShortWeight;
            var id = ConcernRegistry.QuestIdFor(ShortWeight);
            int cached = manager.CachedZones.Count;
            var pitch = ConcernConversation.BuildNode("pitch|" + ShortWeight, master, player);
            Assert.That(pitch.Choices[2].Text, Is.EqualTo("[Back]"));
            Assert.That(pitch.Choices[1].GetAction(ConcernConversation.OpenAction), Is.EqualTo(key));
            Assert.That(pitch.Text, Does.Not.Contain("Cinderhold"));
            Assert.Null(ConcernConversation.BuildNode(key, merchant, player));
            var answer = ConcernConversation.BuildNode(key, master, player);
            Assert.That(answer.Text, Does.Contain("2 iron spikes").And.Contain("1 leather binding")
                .And.Contain("quartermaster").And.Contain("Cinderhold").And.Contain("cured leather offcut")
                .And.Not.Contain("charge for").And.Not.Contain("guest-right"));
            Assert.AreEqual("pitch|" + ShortWeight, answer.Choices[0].GetAction(ConcernConversation.OpenAction));
            Assert.False(storylets.IsQuestActive(id));
            Assert.That(ConcernWorld.ReadingNotes(player), Is.Empty);
            Assert.AreEqual(cached, manager.CachedZones.Count);
            Assert.IsNull(ConcernConversation.Accept(master, player, ShortWeight));
            Give("IronSpikeComponent", 1);
            var progress = Status(master, ShortWeight);
            Assert.AreEqual("[Back]", progress.Choices[0].Text);
            Assert.True(progress.Choices.Any(option => option.GetAction(ConcernConversation.OpenAction) == key));
            answer = ConcernConversation.BuildNode(key, master, player);
            Assert.That(answer.Text, Does.Contain("1 more iron spike"));
            Assert.AreEqual("status|" + ShortWeight, answer.Choices[0].GetAction(ConcernConversation.OpenAction));
            Give("IronSpikeComponent", 1);
            Give("LeatherBindingComponent", 1);
            Assert.Null(ConcernConversation.BuildNode(key, master, player));
            var ready = Status(master, ShortWeight);
            Assert.AreEqual("[Back]", ready.Choices[0].Text);
            Assert.True(ready.Choices.Any(option => option.GetAction(ConcernConversation.RepairAction) != null));
            Assert.False(ready.Choices.Any(option => option.GetAction(ConcernConversation.OpenAction) == key));
            Assert.True(storylets.IsQuestActive(id));
            Assert.Zero(Approach(ShortWeight));
            Assert.AreEqual(cached, manager.CachedZones.Count);
        }

        [Test]
        public void CheckingAnUnfinishedJobNeverHighlightsAnIrreversibleReply()
        {
            var home = Place(WellmeetZone, "TentRightHost");
            var host = Who(home, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, UnderTheCloth));
            var menu = Status(host, UnderTheCloth);
            Assert.AreEqual("[Back]", menu.Choices[0].Text);
            Assert.AreEqual("Start", menu.Choices[0].Target);
            Assert.True(menu.Choices.Any(c => c.GetAction(ConcernConversation.RefuseAction) == UnderTheCloth));
        }

        private (OverworldZoneManager manager, Zone zone, Entity scales, Entity merchant) OpenWellmeetScales()
        {
            var manager = OverworldZoneManager.CreateDetached(factory, 2, true);
            manager.SetTurnProvider(() => turn);
            typeof(SettlementManager).GetProperty("Current").SetValue(null, manager.SettlementManager);
            // Exercise the site and market contract without relying on terrain placement.
            var zone = new Zone(WellmeetZone);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { WellmeetZone, zone } }, WellmeetZone,
                new Dictionary<string, List<ZoneConnection>>());
            var spec = InstallationRegistry.For("Wellmeet").Single(row => row.Site == "Scales");
            var scales = factory.CreateEntity(spec.Blueprint);
            var sitePart = scales.GetPart<PlaceSiteObjectPart>();
            sitePart.Place = spec.Place;
            sitePart.SiteId = spec.Site;
            scales.AddPart(new InstallationMarkerPart { InstallationId = spec.Id, Revision = spec.Revision, RetainZone = spec.Retain });
            var merchant = factory.CreateEntity("Merchant");
            Assert.True(zone.AddEntity(scales, 11, 10));
            Assert.True(zone.AddEntity(player, 10, 10));
            Assert.True(zone.AddEntity(merchant, 9, 10));
            Assert.True(zone.AddEntity(factory.CreateEntity("SaltMaster"), 10, 9));
            var at = zone.GetEntityCell(scales);
            at.Explored = at.IsVisible = true;
            return (manager, zone, scales, merchant);
        }

        [Test]
        public void WorkingSandPatchedScalesUseTheTradeFactorOnlyUntilExactExpiry()
        {
            var (manager, zone, scales, merchant) = OpenWellmeetScales();
            Assert.AreEqual(1.0, PlaceConsequences.PriceModifier(merchant));
            var tonic = factory.CreateEntity("HealingTonic");
            string faction = FactionManager.GetFaction(merchant);
            int baselineReputation = PlayerReputation.Get(faction);
            const double typicalPerformance = 0.70;
            int normalBuy = TradeSystem.GetBuyPrice(tonic, typicalPerformance, merchant, 12);
            int normalSell = TradeSystem.GetSellPrice(tonic, typicalPerformance, merchant, 12);

            Give("SilverSand", 2);
            Assert.True(InventorySystem.PerformAction(player, scales, "PlaceSiteRepair|Patch", zone));
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "SilverSand"));
            Assert.True(manager.SettlementManager.TryGetExistingSite(zone.ZoneID, "Scales", out var site));
            Assert.AreEqual(RepairStage.TemporarilyPurified, site.Stage);
            Assert.AreEqual(turn + WorldClock.DayLengthTicks * 3 / 4, site.RelapseAtTurn);
            Assert.False(manager.SettlementManager.HasExistingCondition(zone.ZoneID, "Wellmeet.ScalesTrue"));
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(merchant), 1e-9);
            Assert.Less(TradeSystem.GetBuyPrice(tonic, typicalPerformance, merchant, 12), normalBuy);
            Assert.Greater(TradeSystem.GetSellPrice(tonic, typicalPerformance, merchant, 12), normalSell);
            PlayerReputation.Set(faction, PlayerReputation.LOVED_THRESHOLD);
            Assert.AreEqual(0.85, TradeSystem.GetFactionModifier(merchant), 1e-9);
            Assert.GreaterOrEqual(TradeSystem.GetBuyPrice(tonic, 0.84, merchant, 12),
                TradeSystem.GetSellPrice(tonic, 0.84, merchant, 12),
                "A stacked reputation and active scale rate cannot pay more for the same goods than they cost.");
            manager.SettlementManager.SetCondition(zone.ZoneID, "Wellmeet.TareRead", true);
            Assert.AreEqual(0.97 * 0.95, PlaceConsequences.PriceModifier(merchant), 1e-9);
            var paleSalt = factory.CreateEntity("PaleSalt");
            Assert.GreaterOrEqual(TradeSystem.GetBuyPrice(paleSalt, 0.95, merchant, 12),
                TradeSystem.GetSellPrice(paleSalt, 0.95, merchant, 12));
            manager.SettlementManager.SetCondition(zone.ZoneID, "Wellmeet.TareRead", false);
            PlayerReputation.Set(faction, baselineReputation);

            var marker = scales.GetPart<InstallationMarkerPart>();
            scales.RemovePart(marker);
            Assert.AreEqual(1.0, PlaceConsequences.PriceModifier(merchant), "A saved patch needs its own live physical installation.");
            scales.AddPart(marker);
            manager.SettlementManager.SetCondition(zone.ZoneID, "Wellmeet.ScalesTrue", true);
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(merchant), 1e-9, "A recorded condition and site never multiply the same factor twice.");
            manager.SettlementManager.SetCondition(zone.ZoneID, "Wellmeet.ScalesTrue", false);

            int expiry = site.RelapseAtTurn.Value;
            turn = expiry - 1;
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(merchant), 1e-9);
            turn = expiry;
            Assert.AreEqual(1.0, PlaceConsequences.PriceModifier(merchant));
            Assert.AreEqual(normalBuy, TradeSystem.GetBuyPrice(tonic, typicalPerformance, merchant, 12));
            Assert.AreEqual(normalSell, TradeSystem.GetSellPrice(tonic, typicalPerformance, merchant, 12));
            PlayerReputation.Set(faction, PlayerReputation.LOVED_THRESHOLD);
            Assert.GreaterOrEqual(TradeSystem.GetBuyPrice(tonic, 0.95, merchant, 12),
                TradeSystem.GetSellPrice(tonic, 0.95, merchant, 12),
                "Expiry cannot create a reversed spread at this market.");
            PlayerReputation.Set(faction, baselineReputation);
            Assert.AreEqual(RepairStage.TemporarilyPurified, site.Stage, "Pricing reads expiry without advancing or mutating the settlement.");

            Give("IronSpikeComponent", 2);
            Give("LeatherBindingComponent", 1);
            Assert.True(InventorySystem.PerformAction(player, scales, "PlaceSiteRepair|Lasting", zone));
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(merchant), 1e-9);
            Assert.False(manager.SettlementManager.HasExistingCondition(zone.ZoneID, "Wellmeet.ScalesTrue"),
                "Mending the body enables the same service without claiming a concern outcome.");
        }

        [TestCase(1, 1)]
        [TestCase(0, 2)]
        [TestCase(0, 3)]
        public void LooseBallastCanBeMixedOrDrawnFromOneExactStack(int sand, int grit)
        {
            var (manager, zone, scales, merchant) = OpenWellmeetScales();
            Give("SilverSand", sand);
            Give("CoarseGrit", grit);
            var pack = player.GetPart<InventoryPart>();
            var coarse = pack.Objects.Single(item => item.BlueprintName == "CoarseGrit");
            var offer = WorldInteractionSystem.GatherActions(scales, player)
                .Single(row => row.Display.Contains("patch the pan scales"));
            Assert.False(offer.IsDisabled);
            StringAssert.Contains("in any mix", offer.Hint);
            Assert.True(InventorySystem.PerformAction(player, scales, offer.Command, zone));
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "SilverSand"));
            Assert.AreEqual(sand + grit - 2, ConcernItems.CountCarried(player, "CoarseGrit"));
            Assert.AreEqual(sand + grit > 2, pack.Objects.Contains(coarse));
            Assert.True(manager.SettlementManager.TryGetExistingSite(zone.ZoneID, "Scales", out var site));
            Assert.AreEqual(RepairStage.TemporarilyPurified, site.Stage);
            Assert.AreEqual(turn + WorldClock.DayLengthTicks * 3 / 4, site.RelapseAtTurn);
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(merchant), 1e-9);
            Assert.False(manager.SettlementManager.HasExistingCondition(zone.ZoneID, "Wellmeet.ScalesTrue"));
        }

        [Test]
        public void WetGritDoesNotCountTowardTheScalesPatch()
        {
            var (manager, zone, scales, merchant) = OpenWellmeetScales();
            Give("SilverSand", 1);
            Give("CoarseGrit", 1);
            var coarse = player.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "CoarseGrit");
            Assert.True(coarse.ApplyEffect(new WetEffect(0.75f)));
            var offer = WorldInteractionSystem.GatherActions(scales, player)
                .Single(row => row.Display.Contains("patch the pan scales"));
            Assert.True(offer.IsDisabled);
            StringAssert.Contains("1 more measure", offer.DisabledReason);
            Assert.False(InventorySystem.PerformAction(player, scales, "PlaceSiteRepair|Patch", zone));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "SilverSand"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "CoarseGrit"));
            Assert.AreEqual(1.0, PlaceConsequences.PriceModifier(merchant));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ARejectedScalesPatchRefundsBothUnitsToTheSameEntity(bool holderDies)
        {
            var (manager, zone, scales, _) = OpenWellmeetScales();
            Give("CoarseGrit", 2);
            var pack = player.GetPart<InventoryPart>();
            var coarse = pack.Objects.Single(item => item.BlueprintName == "CoarseGrit");
            var at = zone.GetEntityCell(player);
            bool sawDebit = false;
            player.AddPart(new AfterScalesPatch { Callback = () =>
            {
                sawDebit = !pack.Objects.Contains(coarse);
                if (holderDies) player.GetStat("Hitpoints").BaseValue = 0;
                else zone.MoveEntity(player, at.X, at.Y + 1);
            } });
            Assert.False(InventorySystem.PerformAction(player, scales, "PlaceSiteRepair|Patch", zone));
            Assert.True(sawDebit);
            Assert.AreEqual(2, coarse.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(holderDies, at.Objects.Contains(coarse));
            Assert.AreEqual(!holderDies, pack.Objects.Contains(coarse));
            if (holderDies) Assert.AreEqual(0, player.GetStatValue("Hitpoints"));
            Assert.AreEqual(RepairStage.Fouled, manager.SettlementManager.GetSite(WellmeetZone, "Scales").Stage);
        }

        private sealed class AfterScalesPatch : Part
        {
            public System.Action Callback;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command") == "PlaceSiteRepair|Patch") Callback();
                return true;
            }
        }

        const string ShortWeight = "wellmeet.scales";
        const string TellMaster = ShortWeight + "|book";
        string TareObjective() => CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Active
            .Single(e => e.QuestId == ConcernRegistry.QuestIdFor(ShortWeight)).CurrentObjectives
            .Single(o => o.ObjectiveId == "book").Text;

        void StillPrivate(Zone wellmeet)
        {
            Assert.Zero(Approach(ShortWeight));
            Assert.False(Holds(WellmeetZone, "Wellmeet.TareRead"));
            Assert.False(Holds(WellmeetZone, "Wellmeet.ScalesTrue"));
            Assert.Zero(PlayerReputation.Get("TentRight"));
            Assert.Zero(PlayerReputation.Get("SaccharineConcord"));
            Assert.AreEqual(1.0, PlaceConsequences.PriceModifier(Who(wellmeet, "Merchant")), 1e-9);
            Assert.Zero(ConcernItems.CountCarried(player, "PaleSalt"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheTareBookIsEvidenceInEitherTravelOrderButOnlySpeakingMakesItPublic(bool bookFirst)
        {
            var wellmeet = Place(WellmeetZone, "SaltMaster", "Merchant");
            var master = Who(wellmeet, "SaltMaster");
            if (!bookFirst)
            {
                Assert.IsNull(ConcernConversation.Accept(master, player, ShortWeight));
                StringAssert.Contains("Tally", TareObjective());
                Assert.IsFalse(HasChoice(Status(master, ShortWeight), "Show the"));
                Assert.IsNotNull(ConcernConversation.TakeOffer(master, player, TellMaster));
            }
            var tally = Place(TallyZone, "Elder");
            ConcernWorld.OnZoneEntered(player, tally, arriving: true);
            var book = Who(tally, "WellmeetTareBook");
            Assert.IsEmpty(ConcernWorld.ReadingNotes(player));
            Assert.False(book.GetPart<PhysicsPart>().Takeable);
            ConcernWorld.OnZoneEntered(player, tally, arriving: true);
            Assert.AreSame(book, tally.GetAllEntities().Single(e => e.BlueprintName == "WellmeetTareBook"));
            Assert.False(tally.GetAllEntities().Any(e => e.BlueprintName == "GantryManifestCopy"));
            ReadPlaced(tally, "wellmeet-tarebook");
            Assert.That(ConcernWorld.ReadingNotes(player).Single(), Does.Contain("salt-master"));
            Assert.IsEmpty(ConcernWorld.ReadingNotes(master));
            Assert.IsNull(ConcernWorld.Amendment(book));
            if (!bookFirst) StringAssert.Contains("salt-master", TareObjective());
            Tick(); Tick();
            Assert.NotNull(ConcernConversation.TakeOffer(master, player, TellMaster));
            Assert.NotNull(ConcernConversation.TakeOffer(Who(tally, "Elder"), player, TellMaster));
            MoveTo(wellmeet);
            StillPrivate(wellmeet);
            if (bookFirst)
            {
                var prior = ConcernConversation.BuildNode("pitch|" + ShortWeight, master, player);
                Assert.That(prior.Text, Does.Contain("Tell the salt-master what you read").And.Contain("private").And.Not.Contain("Check the carters"));
                StillPrivate(wellmeet);
                Assert.IsFalse(storylets.IsQuestActive(ConcernRegistry.QuestIdFor(ShortWeight)));
                Assert.IsNull(ConcernConversation.Accept(master, player, ShortWeight));
                Tick();
            }
            StringAssert.Contains("salt-master", TareObjective());
            Assert.IsNotNull(ConcernConversation.Report(master, player, ShortWeight));
            Assert.IsNotNull(ConcernConversation.TakeOffer(Who(wellmeet, "Merchant"), player, TellMaster));
            var menu = Status(master, ShortWeight);
            var disclose = menu.Choices.Single(c => c.GetAction(ConcernConversation.OfferAction) == TellMaster);
            Assert.That(disclose.Text, Does.Contain("carters").And.Not.Contain("]]"));
            Assert.That(TareObjective(), Does.Contain("Tell the salt-master what you read").And.Contain("Tally"));
            StillPrivate(wellmeet);
            Assert.True(ConversationActions.TryExecuteAll(disclose.Actions, master, player));
            StringAssert.Contains("cracked counterweight", ConversationManager.CurrentNode.Text);
            Assert.AreEqual(2, Approach(ShortWeight));
            Assert.IsNotNull(ConcernConversation.TakeOffer(master, player, TellMaster));
            Assert.IsNotNull(ConcernConversation.Refuse(master, player, ShortWeight));
            Assert.IsNull(ConcernConversation.Report(master, player, ShortWeight));
            Assert.IsNotNull(ConcernConversation.Report(master, player, ShortWeight));
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "PaleSalt"));
            Tick();
            StringAssert.Contains("salt-master knows", ConcernWorld.Amendment(book));
            Assert.That(NarrativeStatePart.Current.EventLog.Last(), Does.Contain("cracked counterweight").And.Not.Contain("True to the grain"));
            Assert.True(Holds(WellmeetZone, "Wellmeet.TareRead")); Assert.False(Holds(WellmeetZone, "Wellmeet.ScalesTrue"));
            Assert.AreEqual(4, PlayerReputation.Get("TentRight")); Assert.AreEqual(-3, PlayerReputation.Get("SaccharineConcord"));
            Assert.AreEqual(0.95, PlaceConsequences.PriceModifier(Who(wellmeet, "Merchant")), 1e-9);
            StringAssert.Contains("tare-book", PlaceConsequences.LineFor(GantryZone), "Gantry has heard");
            Assert.That(CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Completed.Single(),
                Does.Contain("Short Weight").And.Contain("deduction").And.Not.Contain("mended"));
            Assert.That(CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets, new NarrativeStatePart()).Completed.Single(),
                Is.EqualTo("Short Weight"), "A missing receipt cannot be inferred from another world's history.");
            StringAssert.Contains("guest-right", ReadableDocumentCatalog.Get("wellmeet-tarebook").Text);
        }

        [Test]
        public void AfterReadingTheBookYouCanStillMendTheScalesButCannotDoubleClaim()
        {
            var (_, home, _, _) = OpenWellmeetScales();
            current = home;
            var master = Who(home, "SaltMaster");
            Assert.IsNull(ConcernConversation.Accept(master, player, ShortWeight));
            var tally = Place(TallyZone);
            ConcernWorld.OnZoneEntered(player, tally, arriving: true);
            ReadPlaced(tally, "wellmeet-tarebook");
            Tick();
            Assert.True(CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).HasRegionalTravel, "Still in Tally.");
            MoveTo(home);
            Assert.False(CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).HasRegionalTravel,
                "Both remaining choices are local, and neither was chosen for the player.");
            Give("IronSpikeComponent", 2); Give("LeatherBindingComponent", 1);
            var options = Status(master, ShortWeight);
            Assert.True(options.Choices.Any(c => c.GetAction(ConcernConversation.OfferAction) == TellMaster));
            Take(master, options, "Repair the pan scales");
            Assert.IsNotNull(ConcernConversation.TakeOffer(master, player, TellMaster), "a repair already made wins before the tick");
            Tick();
            Assert.AreEqual(1, Approach(ShortWeight));
            Assert.IsNull(ConcernConversation.Report(master, player, ShortWeight));
            Assert.IsNotNull(ConcernConversation.TakeOffer(master, player, TellMaster));
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "PaleSalt"));
            Assert.True(Holds(WellmeetZone, "Wellmeet.ScalesTrue"));
            Assert.False(Holds(WellmeetZone, "Wellmeet.TareRead"));
            Assert.Zero(PlayerReputation.Get("SaccharineConcord"));
        }

        [TestCase("wellmeet.scales", "book", "True to the grain")] [TestCase("ledger.stakes", "tenth", "where they were driven")]
        public void ReadingIsNotThankedAsMending(string concern, string approach, string mended)
        {
            var c = ConcernRegistry.Get(concern); StringAssert.Contains(mended, c.Thanks);
            string said = c.Approaches.Single(a => a.Id == approach).ReportThanks;
            Assert.IsNotEmpty(said ?? ""); StringAssert.DoesNotContain(mended, said);
        }

        [Test] public void TheElderDoesNotSendYouToSomebodyWhoIsGone()
        {
            var zone = Place(WellmeetZone, "SaltMaster", "Elder"); var elder = Who(zone, "Elder");
            StringAssert.Contains("Short Weight (ask the salt master)", ConcernConversation.BuildNode("list|Wellmeet", elder, player).Text, "counter-check: here");
            zone.RemoveEntity(Who(zone, "SaltMaster"));
            StringAssert.Contains("Short Weight (the salt master is gone)", ConcernConversation.BuildNode("list|Wellmeet", elder, player).Text);
        }

        [Test] public void APlaceSpeaksOfEverythingThatHappenedToIt()
        {
            Place(WellmeetZone);
            foreach (string condition in new[] { "Wellmeet.KinFaced", "Wellmeet.ScalesTrue" })
                SettlementManager.Current.SetCondition(WellmeetZone, condition, true);
            var said = Enumerable.Range(0, 12).Select(i => PlaceConsequences.LineFor(WellmeetZone, i)).ToHashSet();
            Assert.True(said.Any(line => line.Contains("dry wash"))); Assert.True(said.Any(line => line.Contains("scales are true")));
            StringAssert.Contains("dry wash", PlaceConsequences.LineFor(WellmeetZone));
        }

        // ════════════════ the Salt-Vault: Unrecorded ════════════════

        [TestCase(true)]
        [TestCase(false)]
        public void ReadingTheSlateWithTheCardStillLeavesTheChoiceToTheBearer(bool askInnkeeper)
        {
            const string id = "saltvault.lastwords";
            var vault = Place(VaultZone, "StillleafIndexer");
            var indexer = Who(vault, "StillleafIndexer");
            Assert.IsNull(ConcernConversation.Accept(indexer, player, id));
            Take(indexer, Status(indexer, id), "I'll carry");
            var wellmeet = Place(WellmeetZone, "Innkeeper");
            ConcernWorld.OnZoneEntered(player, wellmeet, arriving: true);
            ReadPlaced(wellmeet, "saltvault-lodgingslate");
            Tick();
            Assert.Zero(Approach(id), "looking at the slate shouldn't quietly take away the interview");
            var entry = CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Active
                .Single(e => e.QuestId == ConcernRegistry.QuestIdFor(id));
            Assert.True(entry.ChooseOneApproach);
            Assert.That(entry.CurrentObjectives.Single(o => o.ObjectiveId == "slate").Text, Does.Contain("what you read"));
            Assert.That(entry.CurrentObjectives.Single(o => o.ObjectiveId == "witness").Text, Does.Contain("Show the intake card"));
            MoveTo(vault);
            Tick();
            var preview = ConcernConversation.BuildNode("report|" + id, indexer, player);
            StringAssert.Contains("ends the delivery", preview.Text);
            StringAssert.Contains("own chalk", preview.Text);
            Assert.True(HasChoice(preview, "Report what I read"));
            Assert.Zero(Approach(id), "previewing the report makes no choice");
            Assert.Zero(PlayerReputation.Get("PaleCuration"));
            if (askInnkeeper)
            {
                MoveTo(wellmeet);
                ConversationLoader.LoadAll();
                OpenWellmeetConversation(Who(wellmeet, "Innkeeper"));
                int option = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text.Contains("indexer asks"));
                Assert.GreaterOrEqual(option, 0);
                ConversationManager.SelectChoice(option);
                ConversationManager.EndConversation();
                Tick();
                Assert.AreEqual(2, Approach(id));
                MoveTo(vault);
                StringAssert.Contains("innkeeper's account", ConcernConversation.BuildNode("report|" + id, indexer, player).Text);
                Assert.IsNull(ConcernConversation.Report(indexer, player, id));
            }
            else Take(indexer, preview, "Report what I read");
            Tick();
            Assert.AreEqual(askInnkeeper ? 2 : 1, Approach(id));
            Assert.AreEqual(askInnkeeper, Holds(VaultZone, "SaltVault.FiledSpoken"));
            Assert.AreEqual(!askInnkeeper, Holds(VaultZone, "SaltVault.FiledWritten"));
            Assert.AreEqual(askInnkeeper ? 5 : 3, PlayerReputation.Get("PaleCuration"));
            Assert.NotNull(ConcernConversation.Report(indexer, player, id));
            Assert.AreEqual(230, TradeSystem.GetDrams(player));
        }

        [Test] public void SheIsFiledUnderWhatSheWroteAtWellmeet()
        {
            var vault = Place(VaultZone, "StillleafIndexer"); var indexer = Who(vault, "StillleafIndexer");
            Assert.IsNull(ConcernConversation.Accept(indexer, player, "saltvault.lastwords"));
            var wellmeet = Place(WellmeetZone, "Innkeeper");
            ConcernWorld.OnZoneEntered(player, wellmeet, arriving: true);
            ReadPlaced(wellmeet, "saltvault-lodgingslate");
            Tick(); Assert.AreEqual(1, Approach("saltvault.lastwords"));
            Assert.True(Holds(VaultZone, "SaltVault.FiledWritten")); Assert.False(Holds(VaultZone, "SaltVault.FiledSpoken"));
            Assert.AreEqual(3, PlayerReputation.Get("PaleCuration"));
        }

        [Test] public void OrUnderWhatSheSaidToTheInnkeeper()
        {
            var vault = Place(VaultZone, "StillleafIndexer"); var indexer = Who(vault, "StillleafIndexer");
            Assert.IsNull(ConcernConversation.Accept(indexer, player, "saltvault.lastwords"));
            Take(indexer, Status(indexer, "saltvault.lastwords"), "I'll carry");
            var wellmeet = Place(WellmeetZone, "Innkeeper");
            Assert.IsNull(ConcernConversation.DeliverCargo(Who(wellmeet, "Innkeeper"), player, "saltvault.lastwords|witness"));
            Tick(); Assert.AreEqual(2, Approach("saltvault.lastwords"));
            Assert.True(Holds(VaultZone, "SaltVault.FiledSpoken")); Assert.AreEqual(5, PlayerReputation.Get("PaleCuration"));
            StringAssert.Contains("last words", PlaceConsequences.LineFor(MarrowZone), "Marrowstye has heard");
        }

        // ════════════════ the Drowned Ledger: Between the Lines ════════════════

        [Test] public void TheSurveyLineIsRedrivenWithOakNotWillow()
        {
            var ledger = Place(LedgerZone, "CurationSorter"); var sorter = Who(ledger, "CurationSorter");
            Assert.IsNull(ConcernConversation.Accept(sorter, player, "ledger.stakes"));
            Give("WillowHaftComponent", 2);
            Take(sorter, Status(sorter, "ledger.stakes"), "Patch the survey line");
            Tick(); Assert.AreEqual(0, Approach("ledger.stakes"), "willow bends back");
            Give("OakHaftComponent", 3); Give("LeatherBindingComponent", 1);
            Take(sorter, Status(sorter, "ledger.stakes"), "Repair the survey line");
            Tick(); Assert.AreEqual(1, Approach("ledger.stakes"));
            Assert.True(Holds(LedgerZone, "Ledger.LineRedriven"));
        }

        [Test] public void TheMawToadsInTheCutAreWhatHeavesThePeat()
        {
            var ledger = Place(LedgerZone, "CurationSorter"); var sorter = Who(ledger, "CurationSorter");
            Assert.IsNull(ConcernConversation.Accept(sorter, player, "ledger.stakes"));
            Assert.AreEqual("Overworld.16.5.0", ConcernWorld.SiteOf("ledger.stakes", "cut"));
            var cut = Visit("Overworld.16.5.0");
            Assert.AreEqual(2, Foes(cut).Count(f => f.BlueprintName == "MawToad"));
            KillAll(cut);
            Assert.AreEqual(2, Approach("ledger.stakes"));
            Assert.True(Holds(LedgerZone, "Ledger.CutQuiet"));
            StringAssert.Contains("the flooded cut west of the Drowned Ledger", Status(sorter, "ledger.stakes").Text);
        }

        [Test] public void TheLineIsSetByTheTenthsSheetAndQuillholdHears()
        {
            var ledger = Place(LedgerZone, "CurationSorter"); var sorter = Who(ledger, "CurationSorter");
            Assert.IsNull(ConcernConversation.Accept(sorter, player, "ledger.stakes"));
            ConcernWorld.OnZoneEntered(player, ledger, arriving: true);
            ReadPlaced(ledger, "ledger-tenthsurvey");
            Tick(); Assert.AreEqual(3, Approach("ledger.stakes"));
            Assert.True(Holds(LedgerZone, "Ledger.SetByTenth")); Assert.AreEqual(4, PlayerReputation.Get("Palimpsest"));
            StringAssert.Contains("tenth recension", PlaceConsequences.LineFor(QuillZone));
        }

        // ════════════════ the Quiet's Door: Before the Dim ════════════════

        [Test] public void TheQuietWithholdTheirTroubleFromStrangers()
        {
            var quiet = Place(QuietZone, "Elder"); var elder = Who(quiet, "Elder");
            var c = ConcernRegistry.Get("quiet.dim");
            Assert.AreEqual(ConcernConversation.State.Withheld, ConcernConversation.StateOf(c, elder, player));
            var directions = ConcernConversation.BuildNode("withheld|quiet.dim", elder, player).Text;
            StringAssert.Contains("Olderdeep", directions);
            StringAssert.Contains("founding-wall tender", directions);
            StringAssert.Contains("tepuibone", directions);
            var cinderhold = WorldMapAuthoring.Places.Single(place => place.Name == "Cinderhold");
            var mouth = SinkholeSites.All.Single(site => site.Name == "Olderdeep");
            Assert.AreEqual((cinderhold.X - 2, cinderhold.Y), (mouth.X, mouth.Y));
            StringAssert.Contains("two atlas squares west of Cinderhold", directions);
            StringAssert.Contains("Grovelands", directions);
            Assert.AreEqual(0, PlayerReputation.Get("CatacombFolk"), "asking for directions earns no standing");
            Assert.AreEqual(QuestCueState.None, ConcernConversation.CueFor(elder, quiet, player));
            Assert.AreEqual("not_offerable", ConcernConversation.Accept(elder, player, "quiet.dim"));

            PlayerReputation.Set("CatacombFolk", PlayerReputation.LIKED_THRESHOLD);
            Assert.AreEqual(QuestCueState.Available, ConcernConversation.CueFor(elder, quiet, player), "counter-check: liked, it is offered");
            Assert.IsNull(ConcernConversation.Accept(elder, player, "quiet.dim"));
        }

        [Test] public void UpstairsOilServesTheDim()
        {
            PlayerReputation.Set("CatacombFolk", PlayerReputation.LIKED_THRESHOLD);
            var quiet = Place(QuietZone, "Elder"); var elder = Who(quiet, "Elder");
            Assert.IsNull(ConcernConversation.Accept(elder, player, "quiet.dim"));
            Give("WardOil", 3); Take(elder, Status(elder, "quiet.dim"), "Hand over 3");
            Tick(); Assert.AreEqual(2, Approach("quiet.dim"));
            Assert.True(Holds(QuietZone, "Quiet.WardFromOil"));
            Assert.AreEqual(PlayerReputation.LIKED_THRESHOLD + 3, PlayerReputation.Get("CatacombFolk"));
        }

        [Test] public void AcceptedWardOilIsAcknowledgedBeforeTickAndCannotBeAbandoned()
        {
            const string concern = "quiet.dim";
            PlayerReputation.Set("CatacombFolk", PlayerReputation.LIKED_THRESHOLD);
            var quiet = Place(QuietZone, "Elder"); var elder = Who(quiet, "Elder");
            Assert.IsNull(ConcernConversation.Accept(elder, player, concern));
            Give("WardOil", 2);
            var partial = Status(elder, concern);
            StringAssert.Contains("[ ] Bring the Quiet three portions of ward oil (you carry 2 of 3)", partial.Text);
            Assert.False(HasChoice(partial, "Hand over 3"));
            var staleAbandon = Choice(partial, "giving this up");

            Give("WardOil", 4);
            var before = Status(elder, concern);
            var stalePayment = Choice(before, "Hand over 3");
            Take(elder, before, "Hand over 3");
            Assert.AreEqual(3, ConcernItems.CountCarried(player, "WardOil"));
            Assert.AreEqual(0, Approach(concern), "acknowledgement does not advance game time or apply the outcome");
            Assert.AreEqual("not_reportable", ConcernConversation.Report(elder, player, concern));
            var accepted = ConversationManager.CurrentNode;
            StringAssert.Contains("[x] Bring the Quiet three portions of ward oil", accepted.Text);
            StringAssert.Contains("your next turn", accepted.Text);
            Assert.False(HasChoice(accepted, "giving this up"));
            Assert.False(HasChoice(accepted, "Hand over 3"));
            Assert.False(ConversationActions.TryExecuteAll(staleAbandon.Actions, elder, player));
            Assert.False(ConversationActions.TryExecuteAll(stalePayment.Actions, elder, player));
            Assert.AreEqual(3, ConcernItems.CountCarried(player, "WardOil"));

            Tick();
            Assert.AreEqual(2, Approach(concern));
            Assert.True(Holds(QuietZone, "Quiet.WardFromOil"));
            Assert.False(ConversationActions.TryExecuteAll(staleAbandon.Actions, elder, player));
            Assert.IsNull(ConcernConversation.Report(elder, player, concern));
            Assert.True(storylets.IsQuestCompleted(ConcernRegistry.QuestIdFor(concern)));
        }

        [Test] public void AcceptedCompositionResinBlocksStaleAlternativeOffer()
        {
            const string concern = "posy.composition", posyZone = "Overworld.5.9.0";
            var posy = Place(posyZone, "Elder"); var elder = Who(posy, "Elder");
            Assert.IsNull(ConcernConversation.Accept(elder, player, concern));
            Give("PitchpodResin", 2);
            var before = Status(elder, concern);
            var staleAlternative = Choice(before, "Stand where she places you");
            Take(elder, before, "Hand over 2");
            Assert.False(HasChoice(ConversationManager.CurrentNode, "Stand where she places you"));
            Assert.False(ConversationActions.TryExecuteAll(staleAlternative.Actions, elder, player));
            Tick();
            Assert.AreEqual(1, Approach(concern));
            Assert.True(Holds(posyZone, "Posy.CompositionSealed"));
            Assert.False(Holds(posyZone, "Posy.YouWereHeld"));
        }

        [Test] public void SuppliedPumpConcernBlocksItsStaleRepairUntilReported()
        {
            const string concern = "cinderhold.pump";
            var town = Place(CinderholdCompositionPlan.ZoneID, "Elder"); var elder = Who(town, "Elder");
            Assert.True(town.MoveEntity(player, 11, 10));
            foreach (var resident in new[] { player, elder })
            {
                var cell = town.GetEntityCell(resident);
                cell.IsVisible = cell.Explored = true;
            }
            Assert.IsNull(ConcernConversation.Accept(elder, player, concern));
            Give("FireClay", 4);
            Give("IronSpikeComponent", 2);
            Give("OakHaftComponent", 1);
            Give("LeatherBindingComponent", 1);
            ConversationLoader.LoadAll();
            Assert.True(ConversationManager.StartConversation(elder, player));
            Assert.IsNull(ConcernConversation.Open(elder, player, "status|" + concern));
            var before = ConversationManager.CurrentNode;
            var staleRepair = Choice(before, "Repair the mine pump");
            Take(elder, before, "Give 4");
            Assert.IsFalse(HasChoice(ConversationManager.CurrentNode, "Repair the mine pump"));
            Assert.False(ConversationActions.TryExecuteAll(staleRepair.Actions, elder, player));
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "IronSpikeComponent"));
            Assert.AreEqual(RepairStage.Fouled, PlaceSites.Site("Cinderhold", "Pump").Stage);

            Tick();
            Assert.AreEqual(3, Approach(concern));
            Assert.False(ConversationActions.TryExecuteAll(staleRepair.Actions, elder, player));
            Assert.IsNull(ConcernConversation.Report(elder, player, concern));
            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(elder, player));
            Assert.IsNull(ConversationActions.ExecuteRequired(ConcernConversation.RepairAction, elder, player, "Cinderhold:Pump:Lasting"));
            Assert.AreEqual(RepairStage.StableRepair, PlaceSites.Site("Cinderhold", "Pump").Stage);
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "IronSpikeComponent"));
        }

        [Test] public void TheSariAtTheLipGiveProperWard()
        {
            PlayerReputation.Set("CatacombFolk", PlayerReputation.LIKED_THRESHOLD);
            var quiet = Place(QuietZone, "Elder"); var elder = Who(quiet, "Elder");
            Assert.IsNull(ConcernConversation.Accept(elder, player, "quiet.dim"));
            Assert.AreEqual("Overworld.17.1.0", ConcernWorld.SiteOf("quiet.dim", "venom"));
            var lip = Visit("Overworld.17.1.0");
            Assert.AreEqual(3, Foes(lip).Count(f => f.BlueprintName == "SariSnake"));
            KillAll(lip);
            Assert.AreEqual(1, Approach("quiet.dim"));
            Assert.True(Holds(QuietZone, "Quiet.WardFromVenom"));
            Assert.AreEqual(PlayerReputation.LIKED_THRESHOLD + 8, PlayerReputation.Get("CatacombFolk"));
        }
    }
}
