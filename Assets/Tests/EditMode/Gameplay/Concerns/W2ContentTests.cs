using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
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
            Assert.That(ConversationManager.CurrentText, Does.Contain("she owes no answers till day three")
                .And.Contain("Harl's family deserves a fair hearing"));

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
            Assert.True(Holds(WellmeetZone, "Wellmeet.ScalesTrue"));
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(merchant), 1e-9);
            Assert.IsNull(ConcernConversation.Report(master, player, "wellmeet.scales"));
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "PaleSalt"), "paid in Pale-Salt");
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

        // Starts at tick ten. The scale patch lasts three quarters of a day.
        const int ScalePatchExpiry = 10 + WorldClock.DayLengthTicks * 3 / 4;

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
            Assert.AreEqual(ScalePatchExpiry, site.RelapseAtTurn);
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

            turn = ScalePatchExpiry - 1;
            Assert.AreEqual(0.97, PlaceConsequences.PriceModifier(merchant), 1e-9);
            turn = ScalePatchExpiry;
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
            Assert.AreEqual(ScalePatchExpiry, site.RelapseAtTurn);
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

        [Test] public void TheTareBookAtTallyValuesTheGuestRight()
        {
            var wellmeet = Place(WellmeetZone, "SaltMaster", "Merchant"); var master = Who(wellmeet, "SaltMaster");
            Assert.IsNull(ConcernConversation.Accept(master, player, "wellmeet.scales"));
            var tally = Place(TallyZone, "Elder");
            ConcernWorld.OnZoneEntered(player, tally, arriving: true);
            ReadPlaced(tally, "wellmeet-tarebook");
            Tick(); Assert.AreEqual(2, Approach("wellmeet.scales"));
            Assert.True(Holds(WellmeetZone, "Wellmeet.TareRead")); Assert.False(Holds(WellmeetZone, "Wellmeet.ScalesTrue"));
            Assert.AreEqual(4, PlayerReputation.Get("TentRight")); Assert.AreEqual(-3, PlayerReputation.Get("SaccharineConcord"));
            Assert.AreEqual(0.95, PlaceConsequences.PriceModifier(Who(wellmeet, "Merchant")), 1e-9);
            StringAssert.Contains("tare-book", PlaceConsequences.LineFor(GantryZone), "Gantry has heard");
            StringAssert.Contains("guest-right", ReadableDocumentCatalog.Get("wellmeet-tarebook").Text);
        }

        // ════════════════ the Salt-Vault: Unrecorded ════════════════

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

        Zone SurveyCamp(int seed, out Entity sorter, out Entity table)
        {
            var ledger = new Zone(LedgerZone);
            var build = new DrownedLedgerCompositionBuilder(seed);
            var rng = new System.Random(seed);
            Assert.True(build.BuildZone(ledger, factory, rng));
            Assert.True(new DrownedLedgerProfileBuilder(build).BuildZone(ledger, factory, rng));
            sorter = Who(ledger, "CurationSorter");
            table = Who(ledger, "ReadingTable");
            var start = ledger.GetEntityCell(sorter);
            Assert.True(ledger.AddEntity(player, start.X - 1, start.Y));
            return ledger;
        }

        [TestCase(64)]
        [TestCase(1729)]
        public void SurveySheetCanBeReadOnTheActualReadingTable(int seed)
        {
            var ledger = SurveyCamp(seed, out var sorter, out var table);
            var desk = ledger.GetEntityCell(table);
            var body = ledger.GetAllEntities().Single(e => e.BlueprintName == "PreFellingBody" && ledger.GetEntityCell(e).IsInterior);
            var witness = ledger.GetEntityCell(body);
            Assert.AreEqual(0, ledger.GetAllEntities().Count(e => e.BlueprintName == "LedgerSurveySheet"));
            Assert.IsNull(ConcernConversation.Accept(sorter, player, "ledger.stakes"));
            var sheet = ledger.GetAllEntities().Single(e => e.BlueprintName == "LedgerSurveySheet");
            var at = ledger.GetEntityCell(sheet);
            Assert.AreSame(desk, at, $"Expected the reading table at {desk.X},{desk.Y}. Found the sheet at {at.X},{at.Y}.");
            Assert.AreSame(witness, ledger.GetEntityCell(body));
            Assert.True(desk.BlocksMovement(player));
            Assert.AreEqual(ConcernWorld.DocumentEntityId("ledger.stakes", "tenth"), sheet.ID);
            ConcernWorld.OnZoneEntered(player, ledger);
            Assert.AreSame(sheet, ledger.GetAllEntities().Single(e => e.BlueprintName == "LedgerSurveySheet"));
            desk.IsVisible = desk.Explored = true;
            var near = ledger.GetCell(desk.X - 1, desk.Y);
            Assert.False(near.BlocksMovement(player));
            Assert.True(ledger.MoveEntity(player, near.X, near.Y));
            var rows = WorldInteractionSystem.BuildTargetPickerActions(desk, player);
            Assert.True(rows.Any(r => r.Command == WorldInteractionSystem.PickTargetCommandPrefix + table.ID));
            Assert.True(rows.Any(r => r.Command == WorldInteractionSystem.PickTargetCommandPrefix + sheet.ID));
            var read = WorldInteractionSystem.GatherCellActions(sheet, desk, player).Single(r => r.Command == "ReadDocument");
            Assert.AreEqual(ActionTime.Free, read.Time);
            var pile = WorldMenuLayout.Pile(desk, player);
            Assert.True(pile.Any(a => a.Command == WorldInteractionSystem.PickCellCommand));
            Assert.True(pile.Any(a => a.Command == "Examine"));
            var quick = pile.Single(r => r.Command == read.Command);
            Assert.AreSame(sheet, quick.Via);
            Assert.AreSame(sheet, quick.VisibleWorldTarget);
            Assert.AreEqual(read.Key, quick.Key);
            Assert.AreEqual(read.Time, quick.Time);
            Assert.That(quick.Display, Does.Contain("survey sheet"));
            Assert.False(Holds(LedgerZone, "Ledger.SetByTenth"));
            var chosen = seed == 64 ? quick : read;
            Assert.True(InventorySystem.ExecuteCommand(
                new PerformInventoryActionCommand(chosen.Via ?? sheet, chosen.Command, desk), player, ledger).Success);
            Tick();
            Assert.AreEqual(3, Approach("ledger.stakes"));
            Assert.True(Holds(LedgerZone, "Ledger.SetByTenth"));
            Assert.AreEqual(4, PlayerReputation.Get("Palimpsest"));
            Assert.AreSame(sheet, ledger.GetAllEntities().Single(e => e.BlueprintName == "LedgerSurveySheet"));
        }


        [Test]
        public void OnlyOneVisibleDocumentOnAReadingTableGetsAnExactShortcut()
        {
            var ledger = SurveyCamp(64, out var sorter, out var table);
            var desk = ledger.GetEntityCell(table);
            Assert.IsNull(ConcernConversation.Accept(sorter, player, "ledger.stakes"));
            var sheet = ledger.GetAllEntities().Single(e => e.BlueprintName == "LedgerSurveySheet");
            Assert.True(ledger.MoveEntity(player, desk.X - 1, desk.Y));
            desk.IsVisible = desk.Explored = true;
            InventoryAction Direct() => WorldMenuLayout.Pile(desk, player).SingleOrDefault(a => a.Command == "ReadDocument");
            var old = Direct();
            Assert.NotNull(old);
            table.GetPart<RenderPart>().Visible = false;
            Assert.IsNull(Direct());
            table.GetPart<RenderPart>().Visible = true;
            desk.IsVisible = false;
            Assert.IsNull(Direct());
            desk.IsVisible = true;
            var other = factory.CreateEntity("LedgerSurveySheet");
            Assert.True(ledger.AddEntity(other, desk.X, desk.Y));
            Assert.IsNull(Direct(), "The picker resolves two visible sheets.");
            sheet.GetPart<RenderPart>().Visible = false;
            Assert.False(old.IsWorldTargetAvailable(ledger, desk));
            Assert.AreSame(other, Direct().Via);
            ledger.RemoveEntity(sheet);
            Assert.False(old.IsWorldTargetAvailable(ledger, desk));
            var dagger = factory.CreateEntity("Dagger");
            Assert.True(ledger.AddEntity(dagger, desk.X, desk.Y));
            var rows = WorldMenuLayout.Pile(desk, player);
            Assert.Less(rows.FindIndex(r => r.Command == WorldInteractionSystem.ViewPileCommand),
                rows.FindIndex(r => r.Command == "ReadDocument"));
            Assert.True(rows.Any(r => r.Command == WorldInteractionSystem.ViewPileCommand));
            ledger.RemoveEntity(table);
            Assert.IsNull(Direct());
            Assert.False(Holds(LedgerZone, "Ledger.SetByTenth"));
        }

        [TestCase("missing")]
        [TestCase("hidden")]
        [TestCase("blocked")]
        [TestCase("unrelated")]
        [TestCase("crowded")]
        [TestCase("ambiguous")]
        public void SurveySheetUsesOrdinaryGroundAndStaysThereWhenTheTableReturns(string problem)
        {
            var ledger = SurveyCamp(64, out var sorter, out var table);
            var desk = ledger.GetEntityCell(table);
            var obstacles = new List<Entity>();
            void Put(string type, int x, int y)
            {
                var prop = factory.CreateEntity(type);
                Assert.True(ledger.AddEntity(prop, x, y));
                obstacles.Add(prop);
            }
            switch (problem)
            {
                case "missing": Assert.True(ledger.RemoveEntity(table)); break;
                case "hidden": table.GetPart<RenderPart>().Visible = false; break;
                case "unrelated": table.Properties["SettlementId"] = WellmeetZone; break;
                case "crowded": Put("InkVial", desk.X, desk.Y); break;
                case "ambiguous": Put("ReadingTable", desk.X - 1, desk.Y); break;
                case "blocked":
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (dx != 0 || dy != 0) Put("TentWall", desk.X + dx, desk.Y + dy);
                    break;
            }
            Assert.IsNull(ConcernConversation.Accept(sorter, player, "ledger.stakes"));
            var original = ledger.GetAllEntities().Single(e => e.BlueprintName == "LedgerSurveySheet");
            var ground = ledger.GetEntityCell(original);
            Assert.AreNotSame(desk, ground);
            Assert.False(ground.BlocksMovement(player));
            foreach (var prop in obstacles) Assert.True(ledger.RemoveEntity(prop));
            if (problem == "missing") Assert.True(ledger.AddEntity(table, desk.X, desk.Y));
            table.GetPart<RenderPart>().Visible = true;
            table.Properties["SettlementId"] = LedgerZone;
            ConcernWorld.OnZoneEntered(player, ledger);
            Assert.AreSame(original, ledger.GetAllEntities().Single(e => e.BlueprintName == "LedgerSurveySheet"));
            Assert.AreSame(ground, ledger.GetEntityCell(original));
            ReadPlaced(ledger, "ledger-tenthsurvey");
            Tick();
            Assert.AreEqual(3, Approach("ledger.stakes"));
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
