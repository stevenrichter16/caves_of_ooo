using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
    /// W1 (Docs/PLACE-WORK-AND-PROGRESSION.md, content waves): the shipped tier-1 concerns
    /// of Sill, Gantry and Tine played end to end through the real conversation, site,
    /// document, reputation and consequence systems — each approach leaves its own place
    /// behind.
    /// </summary>
    public sealed class W1ContentTests
    {
        static EntityFactory factory;
        StoryletPart storylets;
        Entity player;
        int turn = 10;
        const string SillZone = "Overworld.10.10.0", GantryZone = "Overworld.7.8.0", TineZone = "Overworld.13.7.0", QuillZone = "Overworld.14.9.0";

        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            FactionManager.Initialize(Resources.Load<TextAsset>("Content/Data/Factions").text);
        }
        [SetUp] public void Setup()
        {
            PlaceSiteCatalog.Reset(); PlaceConditionCatalog.Reset(); ReadableDocumentCatalog.ResetForTests();
            StoryletRegistry.Reset(); ConcernRegistry.LoadAll();
            MessageLog.Clear(); Diag.ResetAll(); ConversationActions.Factory = factory; PlayerReputation.Reset();
            storylets = new StoryletPart(); StoryletPart.Current = storylets;
            NarrativeStatePart.Current = new NarrativeStatePart();
            new SettlementManager(() => turn, id => PlaceSiteCatalog.PlaceAt(id) is string name ? new PointOfInterest(POIType.Village, name) : null);
            player = factory.CreateEntity("Player"); StoryletPart.LocalPlayer = player;
            TradeSystem.SetDrams(player, 200);
        }
        [TearDown] public void Cleanup()
        {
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
        void Take(Entity speaker, NodeData n, string text) => Assert.True(ConversationActions.TryExecuteAll(Choice(n, text).Actions, speaker, player), text);
        NodeData Status(Entity owner, string id) => ConcernConversation.BuildNode("status|" + id, owner, player);

        // ════════════════ Tine ════════════════

        private const string TinePerchStamp = "PlaceStock:RebuiltByHand.Weir:LakePerch";
        private const string TineWeirConcern = "tine.weir";
        private const string TineWeirContract = "Tine:Weir:45";

        private (Zone zone, OverworldZoneManager manager, Entity elder, Entity merchant) ActiveTineForWeirStock()
        {
            turn = 10;
            var tine = Place(TineZone, "Elder", "Merchant");
            var manager = new OverworldZoneManager(factory, 64);
            manager.ReplaceLoadedState(new System.Collections.Generic.Dictionary<string, Zone> { { TineZone, tine } }, TineZone, null);
            manager.SetTurnProvider(() => turn);
            return (tine, manager, Who(tine, "Elder"), Who(tine, "Merchant"));
        }

        private static int TinePerchCount(Entity merchant) => ConcernItems.CountCarried(merchant, "LakePerch");

        private Entity PlaceTineWeir(Zone zone)
        {
            var weir = factory.CreateEntity("FishingWeir");
            var site = weir.GetPart<PlaceSiteObjectPart>();
            site.Place = "Tine";
            site.SiteId = "Weir";
            Assert.True(zone.AddEntity(weir, 11, 10));
            var cell = zone.GetEntityCell(weir);
            cell.IsVisible = cell.Explored = true;
            return weir;
        }

        private InventoryAction LastingWeirOffer(Entity weir) => WorldInteractionSystem.GatherActions(weir, player)
            .Single(row => row.Name == "PlaceSiteMend");

        [TestCase(1, true)]
        [TestCase(2, false)]
        public void SoundFieldHaftsCanRebuildTinesWeirAndRestoreOrdinaryFishStock(int rough, bool throughElder)
        {
            var (tine, _, elder, merchant) = ActiveTineForWeirStock();
            var weir = PlaceTineWeir(tine);
            Give("SalvagedTimber", 2);
            Give("OakHaftComponent", 2 - rough);
            Give("FieldHaftComponent", rough);
            Give("Hatchet", 1);
            var pack = player.GetPart<InventoryPart>();
            var hatchet = pack.Objects.Single(item => item.BlueprintName == "Hatchet");
            var bill = pack.Objects.Where(item => item.BlueprintName is "SalvagedTimber" or "OakHaftComponent" or "FieldHaftComponent").ToArray();
            var offer = LastingWeirOffer(weir);
            Assert.False(offer.IsDisabled, offer.DisabledReason);
            StringAssert.Contains("2 stakes", offer.Hint);
            StringAssert.Contains("in any mix", offer.Hint);

            Assert.IsNull(ConcernConversation.Accept(elder, player, TineWeirConcern));
            var status = Status(elder, TineWeirConcern);
            StringAssert.Contains("rough field haft", status.Text);
            if (throughElder) Take(elder, status, "Repair the fishing weir");
            else Assert.True(InventorySystem.PerformAction(player, weir, offer.Command, tine));

            Assert.True(bill.All(item => !pack.Objects.Contains(item)));
            Assert.Contains(hatchet, pack.Objects);
            var repaired = PlaceSites.Site("Tine", "Weir");
            Assert.AreEqual(RepairStage.StableRepair, repaired.Stage);
            Assert.AreEqual(RepairMethodId.ManualRepair, repaired.ResolvedByMethod);
            Assert.IsNull(repaired.RelapseAtTurn);
            Assert.AreEqual(0, TinePerchCount(merchant));
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.AreEqual(4, TinePerchCount(merchant));
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.AreEqual(4, TinePerchCount(merchant));
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "LakePerch"));
        }

        [Test]
        public void AnUnsoundRoughHaftDoesNotCountAsAStake()
        {
            var (tine, _, _, _) = ActiveTineForWeirStock();
            var weir = PlaceTineWeir(tine);
            Give("SalvagedTimber", 2);
            Give("Hatchet", 1);
            Give("OakHaftComponent", 1);
            Give("FieldHaftComponent", 1);
            var rough = player.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "FieldHaftComponent");
            Assert.True(rough.ApplyEffect(new WetEffect(0.75f)));
            var offer = LastingWeirOffer(weir);
            Assert.True(offer.IsDisabled);
            StringAssert.Contains("1 more stake", offer.DisabledReason);
            Assert.False(InventorySystem.PerformAction(player, weir, "PlaceSiteRepair|Lasting", tine));
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "SalvagedTimber"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "OakHaftComponent"));
            Assert.AreEqual(RepairStage.Fouled, PlaceSites.Site("Tine", "Weir").Stage);
        }

        [Test]
        public void AnExistingWeirReadsTheCurrentWoodenConstructionWithoutOverwritingSavedText()
        {
            var (tine, _, _, _) = ActiveTineForWeirStock();
            var examine = PlaceTineWeir(tine).GetPart<ExaminablePart>();
            string current = examine.Text;
            const string legacy = "A line of oak stakes driven across the shallows with a gap woven in for the fish to be driven toward. The perch run along it, or round it when it fails.";
            examine.Text = legacy;
            Assert.AreEqual(current, examine.GetDescriptionText());
            Assert.AreEqual(legacy, examine.Text);

            const string custom = "The keeper tied a bright piece of thread to the last stake.";
            examine.Text = custom;
            Assert.AreEqual(custom, examine.GetDescriptionText());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WeirRepairReturnsTheExactBillIfAContractIsBookedOrTheHatchetLeaves(bool bookContract)
        {
            var (tine, _, elder, merchant) = ActiveTineForWeirStock();
            var weir = PlaceTineWeir(tine);
            Give("SalvagedTimber", 2);
            Give("FieldHaftComponent", 2);
            Give("Hatchet", 1);
            var pack = player.GetPart<InventoryPart>();
            var timber = pack.Objects.Single(item => item.BlueprintName == "SalvagedTimber");
            var rough = pack.Objects.Where(item => item.BlueprintName == "FieldHaftComponent").ToArray();
            var hatchet = pack.Objects.Single(item => item.BlueprintName == "Hatchet");
            var offer = LastingWeirOffer(weir);
            Assert.False(offer.IsDisabled, offer.DisabledReason);
            int purse = TradeSystem.GetDrams(player);
            bool sawDebit = false;
            string bookingResult = "not_called";
            player.AddPart(new AfterWeirRepair { Callback = () =>
            {
                sawDebit = !pack.Objects.Contains(timber) && rough.All(item => !pack.Objects.Contains(item));
                if (bookContract)
                    bookingResult = ConversationActions.ExecuteRequired("ContractPlaceRepair", elder, player, TineWeirContract);
                else
                {
                    Assert.True(pack.RemoveObject(hatchet));
                    Assert.True(tine.AddEntity(hatchet, 10, 11));
                }
            } });

            Assert.False(InventorySystem.PerformAction(player, weir, offer.Command, tine));
            Assert.True(sawDebit);
            Assert.Contains(timber, pack.Objects);
            Assert.AreEqual(2, timber.GetPart<StackerPart>().StackCount);
            Assert.True(rough.All(pack.Objects.Contains));
            Assert.AreEqual(bookContract, pack.Objects.Contains(hatchet));
            Assert.AreEqual(!bookContract, tine.GetCell(10, 11).Objects.Contains(hatchet));
            Assert.AreEqual(purse - (bookContract ? 45 : 0), TradeSystem.GetDrams(player));
            if (bookContract)
            {
                Assert.IsNull(bookingResult);
                Assert.AreEqual("contract_pending", ConversationActions.ExecuteRequired("ContractPlaceRepair", elder, player, TineWeirContract));
            }
            Assert.AreEqual(RepairStage.Fouled, PlaceSites.Site("Tine", "Weir").Stage);
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.AreEqual(0, TinePerchCount(merchant));
        }

        private sealed class AfterWeirRepair : Part
        {
            internal Action Callback;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command") == "PlaceSiteRepair|Lasting")
                    Callback();
                return true;
            }
        }

        private Entity TineOrdinaryTorch(Entity merchant)
        {
            var inventory = merchant.GetPart<InventoryPart>();
            var existing = inventory.Objects.FirstOrDefault(e => e.BlueprintName == "Torch");
            if (existing != null) return existing;
            var torch = factory.CreateEntity("Torch");
            Assert.That(inventory.AddObject(torch), Is.True);
            return torch;
        }

        private void FinishNativeTineWeir(Entity elder, bool contract)
        {
            int resolvedAt = turn + (contract ? WorldClock.DayLengthTicks : 0);
            Assert.That(ConcernConversation.Accept(elder, player, TineWeirConcern), Is.Null);
            Take(elder, Status(elder, TineWeirConcern), contract ? "Book Concord" : "Repair the fishing weir");
            if (contract)
            {
                turn = resolvedAt;
                SettlementManager.Current.AdvanceSettlement(TineZone, turn);
            }
            Tick();
            Assert.That(Approach(TineWeirConcern), Is.EqualTo(contract ? 2 : 1));
            var weir = PlaceSites.Site("Tine", "Weir");
            Assert.That(weir.Stage, Is.EqualTo(RepairStage.StableRepair));
            Assert.That(weir.ResolvedByMethod, Is.EqualTo(contract ? RepairMethodId.Contracted : RepairMethodId.ManualRepair));
            Assert.That(weir.ResolvedAtTurn, Is.EqualTo(resolvedAt));
            Assert.That(weir.RelapseAtTurn, Is.Null);
        }

        private sealed class ContractDebitObserver : Part
        {
            internal Action Reenter;
            internal int Debits;
            internal int Price = 45;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "IntPropertyChanged" && e.GetStringParameter("Name") == TradeSystem.CURRENCY_PROP
                    && e.GetIntParameter("OldValue") - e.GetIntParameter("NewValue") == Price)
                {
                    Debits++;
                    var reenter = Reenter;
                    Reenter = null;
                    reenter?.Invoke();
                }
                return true;
            }
        }

        [Test]
        public void TheTineContractIsPendingBeforePaymentObserversCanBookItAgain()
        {
            var (_, _, elder, _) = ActiveTineForWeirStock();
            int openingPurse = TradeSystem.GetDrams(player);
            string nested = null;
            var observer = new ContractDebitObserver
            {
                Reenter = () => nested = ConversationActions.ExecuteRequired("ContractPlaceRepair", elder, player, TineWeirContract)
            };
            player.AddPart(observer);

            Assert.IsNull(ConversationActions.ExecuteRequired("ContractPlaceRepair", elder, player, TineWeirContract));
            Assert.AreEqual("contract_pending", nested);
            Assert.AreEqual(1, observer.Debits);
            Assert.AreEqual(openingPurse - 45, TradeSystem.GetDrams(player));
            Assert.AreEqual(RepairStage.Fouled, PlaceSites.Site("Tine", "Weir").Stage);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ABookedTineContractPreservesTheWeirUntilThePaidDayCompletes(bool startWithPatch)
        {
            var (tine, manager, elder, merchant) = ActiveTineForWeirStock();
            Give("SalvagedTimber", startWithPatch ? 3 : 2);
            Give("OakHaftComponent", 2);
            Give("Hatchet", 1);
            var weir = PlaceSites.Site("Tine", "Weir");
            if (startWithPatch)
                Assert.IsNull(ConversationActions.ExecuteRequired("RepairPlaceSite", elder, player, "Tine:Weir:Patch"));
            var originalStage = startWithPatch ? RepairStage.TemporarilyPurified : RepairStage.Fouled;
            var originalMethod = startWithPatch ? RepairMethodId.PatchedRepair : RepairMethodId.None;
            int? expiry = weir.RelapseAtTurn;
            int due = turn + WorldClock.DayLengthTicks;
            int drams = TradeSystem.GetDrams(player);
            int xp = player.GetStat("Experience").BaseValue;
            Assert.IsNull(ConcernConversation.Accept(elder, player, TineWeirConcern));
            Take(elder, Status(elder, TineWeirConcern), "Book Concord");
            Tick();

            Assert.AreEqual(originalStage, weir.Stage);
            Assert.AreEqual(originalMethod, weir.ResolvedByMethod);
            Assert.AreEqual(expiry, weir.RelapseAtTurn);
            Assert.AreEqual(drams - 45, TradeSystem.GetDrams(player));
            Assert.AreEqual("contract_pending", ConversationActions.ExecuteRequired("ContractPlaceRepair", elder, player, TineWeirContract));
            Assert.AreEqual("contract_pending", ConversationActions.ExecuteRequired("RepairPlaceSite", elder, player, "Tine:Weir:Lasting"));
            Assert.AreEqual("contract_pending", ConversationActions.ExecuteRequired("RepairPlaceSite", elder, player, "Tine:Weir:Patch"));
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "SalvagedTimber"));
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "OakHaftComponent"));

            if (startWithPatch)
            {
                Assert.That(expiry, Is.Not.Null.And.LessThan(due));
                turn = expiry.Value;
                Assert.False(manager.SettlementManager.AdvanceSettlement(TineZone, turn), "A booked weir patch can fail without invalidating the town cache.");
                Assert.AreEqual(RepairStage.Fouled, weir.Stage);
                Assert.AreEqual("contract_pending", ConversationActions.ExecuteRequired("ContractPlaceRepair", elder, player, TineWeirContract));
            }
            turn = due - 1;
            Assert.False(manager.SettlementManager.AdvanceSettlement(TineZone, turn));
            Tick();
            Assert.AreEqual(RepairStage.Fouled, weir.Stage);
            Assert.AreEqual(RepairMethodId.None, weir.ResolvedByMethod);
            Assert.AreEqual(0, Approach(TineWeirConcern));
            Assert.False(Holds(TineZone, "ConcordContract.Weir"));
            Assert.AreEqual(1.0, PlaceConsequences.PriceModifier(merchant), 1e-9);
            Assert.AreEqual("not_reportable", ConcernConversation.Report(elder, player, TineWeirConcern));
            Assert.AreEqual(drams - 45, TradeSystem.GetDrams(player));
            Assert.AreEqual(xp, player.GetStat("Experience").BaseValue);
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.AreEqual(0, TinePerchCount(merchant));
            Assert.AreEqual(-1, merchant.GetIntProperty(TinePerchStamp, -1));

            turn = due;
            Assert.False(manager.SettlementManager.AdvanceSettlement(TineZone, turn));
            Assert.AreEqual(2, Approach(TineWeirConcern), "the completed work is credited when the crew finishes");
            Tick();
            Assert.AreEqual(RepairStage.StableRepair, weir.Stage);
            Assert.AreEqual(RepairMethodId.Contracted, weir.ResolvedByMethod);
            Assert.AreEqual(due, weir.ResolvedAtTurn);
            Assert.IsNull(weir.RelapseAtTurn);
            Assert.AreEqual(2, Approach(TineWeirConcern));
            Assert.True(Holds(TineZone, "ConcordContract.Weir"));
            Assert.AreEqual(1.04, PlaceConsequences.PriceModifier(merchant), 1e-9);
            Assert.AreEqual(0, TinePerchCount(merchant));
            Assert.AreEqual(drams - 45, TradeSystem.GetDrams(player));
            Assert.IsNull(ConcernConversation.Report(elder, player, TineWeirConcern));
            Assert.AreEqual("not_reportable", ConcernConversation.Report(elder, player, TineWeirConcern));
            Assert.AreEqual(drams - 45 + 15, TradeSystem.GetDrams(player));
            Assert.AreEqual(xp + 60, player.GetStat("Experience").BaseValue);
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.AreEqual(4, TinePerchCount(merchant));
        }

        [Test]
        public void PendingTineContractSurvivesContinueAndKeepsTheOriginalDueTick()
        {
            var (_, manager, elder, _) = ActiveTineForWeirStock();
            int due = turn + WorldClock.DayLengthTicks;
            Assert.IsNull(ConcernConversation.Accept(elder, player, TineWeirConcern));
            Take(elder, Status(elder, TineWeirConcern), "Book Concord");
            int paidPurse = TradeSystem.GetDrams(player);
            turn = due - 1;
            var world = new Entity { ID = "tine-pending-contract-test-world", BlueprintName = "World" };
            world.AddPart(storylets);
            world.AddPart(NarrativeStatePart.Current);
            using var stream = new MemoryStream();
            GameSessionState.Capture("tine-pending-contract", "native-receipt", manager, null, player, world: world).Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, factory));
            loaded.ZoneManager.SetTurnProvider(() => turn);
            player = loaded.Player;
            StoryletPart.LocalPlayer = player;
            StoryletPart.Current = storylets = loaded.World.GetPart<StoryletPart>();
            NarrativeStatePart.Current = loaded.World.GetPart<NarrativeStatePart>();
            var tine = loaded.ZoneManager.ActiveZone;
            elder = Who(tine, "Elder");
            var merchant = Who(tine, "Merchant");
            var weir = PlaceSites.Site("Tine", "Weir");

            Assert.False(loaded.ZoneManager.SettlementManager.AdvanceSettlement(TineZone, turn));
            Tick();
            Assert.AreEqual(RepairStage.Fouled, weir.Stage);
            Assert.AreEqual(0, Approach(TineWeirConcern));
            Assert.AreEqual("contract_pending", ConversationActions.ExecuteRequired("ContractPlaceRepair", elder, player, TineWeirContract));
            Assert.AreEqual(paidPurse, TradeSystem.GetDrams(player));
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.AreEqual(0, TinePerchCount(merchant));

            turn = due + 30;
            Assert.False(loaded.ZoneManager.SettlementManager.AdvanceSettlement(TineZone, turn));
            Tick();
            Assert.AreEqual(RepairMethodId.Contracted, weir.ResolvedByMethod);
            Assert.AreEqual(due, weir.ResolvedAtTurn);
            Assert.AreEqual(2, Approach(TineWeirConcern));
            Assert.AreEqual(paidPurse, TradeSystem.GetDrams(player));
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.AreEqual(4, TinePerchCount(merchant));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BothDurableTineWeirMethodsStockPerchAtTheNormalBoundaryWithoutSharingPrices(bool contract)
        {
            var (tine, _, elder, merchant) = ActiveTineForWeirStock();
            var ordinary = TineOrdinaryTorch(merchant);
            var merchantPack = merchant.GetPart<InventoryPart>();
            Give("SalvagedTimber", 2);
            Give("OakHaftComponent", 2);
            Give("Hatchet", 1);
            int before = TradeSystem.GetDrams(player);

            FinishNativeTineWeir(elder, contract);
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(before - (contract ? 45 : 0)));
            Assert.That(ConcernItems.CountCarried(player, "SalvagedTimber"), Is.EqualTo(contract ? 2 : 0));
            Assert.That(ConcernItems.CountCarried(player, "OakHaftComponent"), Is.EqualTo(contract ? 2 : 0));
            Assert.That(ConcernItems.CountCarried(player, "Hatchet"), Is.EqualTo(1));
            Assert.That(PlaceConsequences.PriceModifier(merchant), Is.EqualTo(contract ? 1.04 : .97).Within(1e-9));
            StringAssert.Contains(contract ? "catch-tax" : "weir's holding", PlaceConsequences.LineFor(TineZone));
            Assert.That(TinePerchCount(merchant), Is.Zero, "Completing the job does not give an immediate stock grant.");
            Assert.That(ConcernItems.CountCarried(player, "LakePerch"), Is.Zero);
            Assert.That(ConversationActions.ExecuteRequired("ContractPlaceRepair", elder, player, "Tine:Weir:45"), Is.EqualTo("already_repaired"));
            Assert.That(ConversationActions.ExecuteRequired("RepairPlaceSite", elder, player, "Tine:Weir:Lasting"), Is.EqualTo("already_repaired"));
            Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(before - (contract ? 45 : 0)));
            Assert.That(ConcernItems.CountCarried(player, "SalvagedTimber"), Is.EqualTo(contract ? 2 : 0));

            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.That(TinePerchCount(merchant), Is.EqualTo(4));
            Assert.That(merchantPack.Objects.Contains(ordinary), Is.True);
            Assert.That(ConcernItems.CountCarried(player, "LakePerch"), Is.Zero, "Perch are paid shop stock.");
        }

        [TestCase("baseline")]
        [TestCase("patch")]
        [TestCase("unfunded")]
        [TestCase("contract-flag-only")]
        [TestCase("hand-flag-only")]
        public void TineKeepsOrdinaryTradeWithoutACompletedDurableWeir(string caseName)
        {
            var (tine, _, elder, merchant) = ActiveTineForWeirStock();
            var ordinary = TineOrdinaryTorch(merchant);
            var sellerPack = merchant.GetPart<InventoryPart>();
            if (caseName == "patch")
            {
                Give("SalvagedTimber", 1);
                Assert.That(ConversationActions.ExecuteRequired("RepairPlaceSite", elder, player, "Tine:Weir:Patch"), Is.Null);
                Assert.That(PlaceSites.Site("Tine", "Weir").Stage, Is.EqualTo(RepairStage.TemporarilyPurified));
            }
            if (caseName == "unfunded")
            {
                Assert.That(ConcernConversation.Accept(elder, player, "tine.weir"), Is.Null);
                TradeSystem.SetDrams(player, 44);
                var offer = Choice(Status(elder, "tine.weir"), "Book Concord");
                Assert.That(ConversationActions.TryExecuteAll(offer.Actions, elder, player), Is.False);
                Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(44));
                Assert.That(PlaceSites.Site("Tine", "Weir").Stage, Is.EqualTo(RepairStage.Fouled));
            }
            if (caseName == "contract-flag-only")
                SettlementManager.Current.SetCondition(TineZone, "ConcordContract.Weir", true);
            if (caseName == "hand-flag-only")
                SettlementManager.Current.SetCondition(TineZone, "RebuiltByHand.Weir", true);

            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.That(TinePerchCount(merchant), Is.Zero);
            var sellerCell = tine.GetEntityCell(merchant);
            Assert.That(tine.MoveEntity(player, sellerCell.X, sellerCell.Y - 1), Is.True);
            int beforeTorches = ConcernItems.CountCarried(player, "Torch");
            int boughtTorches = ordinary.GetPart<StackerPart>()?.StackCount ?? 1;
            Assert.That(TradeSystem.BuyFromTrader(player, merchant, ordinary), Is.True);
            Assert.That(ConcernItems.CountCarried(player, "Torch"), Is.EqualTo(beforeTorches + boughtTorches));
            Assert.That(sellerPack.Objects.Contains(ordinary), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TineWeirStockAndTheSharedRestockWindowSurviveTheSavedWorld(bool contract)
        {
            var (tine, manager, elder, merchant) = ActiveTineForWeirStock();
            if (!contract)
            {
                Give("SalvagedTimber", 2);
                Give("OakHaftComponent", 2);
                Give("Hatchet", 1);
            }
            FinishNativeTineWeir(elder, contract);
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.That(TinePerchCount(merchant), Is.EqualTo(4));
            int firstStock = turn;
            Assert.That(merchant.GetIntProperty(TinePerchStamp, -1), Is.EqualTo(firstStock));
            var stockIds = merchant.GetPart<InventoryPart>().Objects.Select(e => e.ID).ToArray();

            using var stream = new MemoryStream();
            GameSessionState.Capture("tine-weir-stock", "native-receipt", manager, null, player).Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, factory));
            loaded.ZoneManager.SetTurnProvider(() => turn);
            var savedTine = loaded.ZoneManager.ActiveZone;
            var savedMerchant = Who(savedTine, "Merchant");
            var shelf = savedMerchant.GetPart<InventoryPart>();
            Assert.That(savedMerchant.ID, Is.EqualTo(merchant.ID));
            Assert.That(shelf.Objects.Select(e => e.ID), Is.EquivalentTo(stockIds));
            Assert.That(TinePerchCount(savedMerchant), Is.EqualTo(4));
            Assert.That(savedMerchant.GetIntProperty(TinePerchStamp, -1), Is.EqualTo(firstStock));
            Assert.That(PlaceSites.Site("Tine", "Weir").ResolvedByMethod, Is.EqualTo(contract ? RepairMethodId.Contracted : RepairMethodId.ManualRepair));

            var sellerCell = savedTine.GetEntityCell(savedMerchant);
            Assert.That(savedTine.MoveEntity(loaded.Player, sellerCell.X, sellerCell.Y - 1), Is.True);
            var paidFish = shelf.Objects.First(e => e.BlueprintName == "LakePerch");
            int paidUnits = paidFish.GetPart<StackerPart>()?.StackCount ?? 1;
            int drams = TradeSystem.GetDrams(loaded.Player);
            int price = TradeSystem.GetBuyPrice(paidFish, TradeSystem.GetTradePerformance(loaded.Player), savedMerchant);
            Assert.That(TradeSystem.BuyFromTrader(loaded.Player, savedMerchant, paidFish), Is.True);
            Assert.That(TradeSystem.GetDrams(loaded.Player), Is.EqualTo(drams - price));
            Assert.That(ConcernItems.CountCarried(loaded.Player, "LakePerch"), Is.EqualTo(paidUnits));
            turn = firstStock + TraderRestockSystem.RestockIntervalTurns;
            PlaceConsequences.OnZoneEntered(loaded.Player, savedTine, arriving: true);
            PlaceConsequences.OnZoneEntered(loaded.Player, savedTine, arriving: false);
            Assert.That(TinePerchCount(savedMerchant), Is.EqualTo(4 - paidUnits));
            Assert.That(savedMerchant.GetIntProperty(TinePerchStamp, -1), Is.EqualTo(firstStock));

            turn++;
            PlaceConsequences.OnZoneEntered(loaded.Player, savedTine, arriving: true);
            Assert.That(TinePerchCount(savedMerchant), Is.EqualTo(4));
            Assert.That(savedMerchant.GetIntProperty(TinePerchStamp, -1), Is.EqualTo(turn));
            Assert.That(ConcernItems.CountCarried(loaded.Player, "LakePerch"), Is.EqualTo(paidUnits));
        }

        [Test]
        public void ADetachedSameAddressCannotDrawOnTheLiveWorldsWorkingWeir()
        {
            var (tine, _, elder, merchant) = ActiveTineForWeirStock();
            FinishNativeTineWeir(elder, contract: true);

            var detached = new Zone(TineZone);
            var foreignPlayer = factory.CreateEntity("Player");
            var foreignMerchant = factory.CreateEntity("Merchant");
            detached.AddEntity(foreignPlayer, 10, 10);
            detached.AddEntity(foreignMerchant, 12, 10);
            PlaceConsequences.OnZoneEntered(foreignPlayer, detached, arriving: true);
            Assert.That(TinePerchCount(foreignMerchant), Is.Zero);
            Assert.That(foreignMerchant.GetIntProperty(TinePerchStamp, -1), Is.EqualTo(-1));

            PlaceConsequences.OnZoneEntered(foreignPlayer, tine, arriving: true);
            Assert.That(TinePerchCount(merchant), Is.Zero);
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.That(TinePerchCount(merchant), Is.EqualTo(4));
        }

        [Test] public void TheWeirRebuiltByHandFeedsTine()
        {
            var (tine, _, elder, _) = ActiveTineForWeirStock();
            Assert.IsNull(ConcernConversation.Accept(elder, player, "tine.weir"));
            Give("SalvagedTimber", 2); Give("OakHaftComponent", 2); Give("Hatchet", 1);
            Take(elder, Status(elder, "tine.weir"), "Repair the fishing weir");
            Tick(); Assert.AreEqual(1, Approach("tine.weir"));
            Assert.True(Holds(TineZone, "RebuiltByHand.Weir"));
            ConcernWorld.OnZoneEntered(player, tine, arriving: true);
            Assert.AreEqual(4, ConcernItems.CountCarried(Who(tine, "Merchant"), "LakePerch"), "the merchant sells perch again");
            StringAssert.Contains("Tine's weir is mended", PlaceConsequences.LineFor(SillZone), "Sill has heard");
        }

        [Test] public void TheScribeIsHelpedByInkOrByReadingAtQuillhold()
        {
            var tine = Place(TineZone, "Scribe"); var scribe = Who(tine, "Scribe");
            Assert.IsNull(ConcernConversation.Accept(scribe, player, "tine.scribe"));
            var quill = Place(QuillZone, "Scribe");
            ConcernWorld.OnZoneEntered(player, quill, arriving: true);
            ReadPlaced(quill, "codex-01");
            Tick(); Assert.AreEqual(2, Approach("tine.scribe"), "read at Quillhold");
            MoveTo(tine);
            Assert.IsNull(ConcernConversation.Report(scribe, player, "tine.scribe"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "Codex05"), "she gives you her old copy");
            Assert.True(Holds(TineZone, "Tine.ScribeCopyCollated"));
            StringAssert.Contains("third hand", PlaceConsequences.LineFor(QuillZone), "Quillhold has heard");
        }

        private const string TineScribe = "tine.scribe";

        private Entity OpenTineScribe()
        {
            var zone = Place(TineZone, "Scribe");
            var scribe = Who(zone, "Scribe");
            Assert.True(zone.MoveEntity(player, 11, 10));
            foreach (var entity in new[] { scribe, player })
                zone.GetEntityCell(entity).IsVisible = zone.GetEntityCell(entity).Explored = true;
            Assert.IsNull(ConcernConversation.Accept(scribe, player, TineScribe));
            Assert.True(ConversationManager.StartConversation(scribe, player));
            return scribe;
        }

        private Entity WritingInk(int volume, string liquid = "iron-gall-ink")
        {
            var vial = factory.CreateEntity("WritingInkVial");
            var vessel = vial.GetPart<LiquidVesselPart>();
            vessel.Volume = volume;
            vessel.LiquidId = liquid;
            Assert.True(player.GetPart<InventoryPart>().AddObject(vial));
            return vial;
        }

        private ChoiceData[] OpenTineSupply(Entity scribe)
        {
            Assert.IsNull(ConcernConversation.Open(scribe, player, "status|" + TineScribe));
            ConversationManager.RefreshVisibleChoices();
            return ConversationManager.VisibleChoices.Where(row => row.GetAction(HandLiquidSupply) != null).ToArray();
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void TineScribeAcceptsThreeCompleteInkPortionsAndLeavesReusableVials(int sealedVials)
        {
            using var liquids = new CopyDeskLiquidScope();
            var scribe = OpenTineScribe();
            Give("InkVial", sealedVials);
            var vials = Enumerable.Range(0, 3 - sealedVials).Select(_ => WritingInk(25)).ToArray();
            var quote = OpenTineSupply(scribe).Single();
            Assert.That(quote.Text, Does.Contain((25 * vials.Length) + " blots"));
            var wallet = RentalSystem.GetInk(player);
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(quote)));
            Assert.That(ConcernItems.CountCarried(player, "InkVial"), Is.Zero);
            foreach (var vial in vials)
            {
                Assert.That(vial.GetPart<LiquidVesselPart>().Volume, Is.Zero);
                Assert.That(vial.GetPart<LiquidVesselPart>().LiquidId, Is.Empty);
                Assert.That(vial.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
            }
            Assert.That(RentalSystem.GetInk(player), Is.EqualTo(wallet));
            Assert.False(ConversationActions.TryExecuteAll(quote.Actions, scribe, player));
            Tick();
            Assert.That(Approach(TineScribe), Is.EqualTo(1));
            Assert.That(Holds(TineZone, "Tine.ScribeCopyFinished"), Is.True);
            Assert.IsNull(ConcernConversation.Report(scribe, player, TineScribe));
            Assert.That(ConcernItems.CountCarried(player, "Codex05"), Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TineScribeRejectsShortOrWrongInkWithoutSpendingTheSealedVials(bool wrongLiquid)
        {
            using var liquids = new CopyDeskLiquidScope();
            var scribe = OpenTineScribe();
            Give("InkVial", 2);
            WritingInk(wrongLiquid ? 25 : 24, wrongLiquid ? "oil" : "iron-gall-ink");
            WritingInk(1);
            Assert.That(OpenTineSupply(scribe), Is.Empty);
            Assert.That(ConcernItems.CountCarried(player, "InkVial"), Is.EqualTo(2));
            Assert.That(Approach(TineScribe), Is.Zero);
        }

        [Test]
        public void TineScribeRejectsAQuotedBillIfOneOfItsVialsChanges()
        {
            using var liquids = new CopyDeskLiquidScope();
            var scribe = OpenTineScribe();
            Give("InkVial", 1);
            var first = WritingInk(25);
            var changed = WritingInk(25);
            var quote = OpenTineSupply(scribe).Single();
            var quotedNode = ConversationManager.CurrentNode;
            changed.GetPart<LiquidVesselPart>().Volume = 24;
            Assert.False(ConversationActions.TryExecuteAll(quote.Actions, scribe, player));
            Assert.That(ConversationManager.CurrentNode, Is.Not.SameAs(quotedNode));
            Assert.That(ConversationManager.CurrentNode.Choices.Any(row => row.GetAction(HandLiquidSupply) != null), Is.False);
            Assert.That(first.GetPart<LiquidVesselPart>().Volume, Is.EqualTo(25));
            Assert.That(changed.GetPart<LiquidVesselPart>().Volume, Is.EqualTo(24));
            Assert.That(ConcernItems.CountCarried(player, "InkVial"), Is.EqualTo(1));
            Assert.That(NarrativeStatePart.Current.GetFact(ConcernRegistry.DoneFact(TineScribe, "ink")), Is.Zero);
        }

        [TestCase("sound")]
        [TestCase("altered")]
        [TestCase("reserved")]
        public void TineScribeOnlyTakesThreeGenuineAvailableSealedVials(string condition)
        {
            using var liquids = new CopyDeskLiquidScope();
            var scribe = OpenTineScribe();
            Give("InkVial", 3);
            var vial = player.GetPart<InventoryPart>().Objects.First(item => item.BlueprintName == "InkVial");
            if (condition == "altered") vial.GetPart<InkVialPart>().InkAmount = 24;
            if (condition == "reserved") vial.AddPart(new LocalPorterReservationPart());
            var options = OpenTineSupply(scribe);
            Assert.False(ConversationManager.VisibleChoices.Any(row => row.GetAction(ConcernConversation.SupplyAction) != null));
            Assert.That(ConcernConversation.HandSupply(scribe, player, TineScribe + "|ink"), Is.Not.Null);
            Assert.That(ConcernItems.CountCarried(player, "InkVial"), Is.EqualTo(3));
            if (condition != "sound")
            {
                Assert.That(options, Is.Empty);
                Assert.That(Approach(TineScribe), Is.Zero);
                return;
            }
            var quote = options.Single();
            Assert.That(quote.Text, Is.EqualTo("[Give 3 sealed ink vials.]"));
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(quote)));
            Assert.That(ConcernItems.CountCarried(player, "InkVial"), Is.Zero);
            Assert.False(ConversationActions.TryExecuteAll(quote.Actions, scribe, player));
            Tick();
            Assert.That(Approach(TineScribe), Is.EqualTo(1));
        }

        // ════════════════ Gantry ════════════════

        [Test] public void RegistrarExplainsBothSandTermsBeforeTheTravelerCommits()
        {
            var gantry = Place(GantryZone, "GantryRegistrar");
            var pitch = ConcernConversation.BuildNode("pitch|gantry.manifest", Who(gantry, "GantryRegistrar"), player);
            var copy = ReadableDocumentCatalog.Get("gantry-manifest");
            foreach (string term in new[] { "loose measures", "sealed sack", "scales" })
            {
                Assert.That(pitch.Text, Does.Contain(term));
                Assert.That(copy.Text, Does.Contain(term));
            }
            Assert.That(pitch.Text, Does.Contain("intact delivery"));
            Assert.That(pitch.Choices.Any(choice => choice.GetAction(ConcernConversation.RefuseAction) == "gantry.manifest"), Is.True);
            Assert.That(Approach("gantry.manifest"), Is.Zero);
        }

        [Test] public void BackingTheRegistrarAndSigningTheExchangeLeaveDifferentGantrys()
        {
            var gantry = Place(GantryZone, "GantryRegistrar", "Merchant"); var registrar = Who(gantry, "GantryRegistrar");
            Assert.IsNull(ConcernConversation.Accept(registrar, player, "gantry.manifest"));
            ReadPlaced(gantry, "gantry-manifest");
            Tick(); Assert.AreEqual(1, Approach("gantry.manifest"));
            Assert.True(Holds(GantryZone, "Gantry.ManifestEntered")); Assert.False(Holds(GantryZone, "Gantry.ShortCountSigned"));
            Assert.Greater(PlayerReputation.Get("TentRight"), 0); Assert.Less(PlayerReputation.Get("SaccharineConcord"), 0);
        }

        [Test] public void CountersigningTheShortCountWinsTheExchangeAndLowersPrices()
        {
            var gantry = Place(GantryZone, "GantryRegistrar", "Merchant"); var registrar = Who(gantry, "GantryRegistrar");
            var torch = factory.CreateEntity("LongSword"); int before = TradeSystem.GetBuyPrice(torch, 1.0, Who(gantry, "Merchant"));
            Assert.IsNull(ConcernConversation.Accept(registrar, player, "gantry.manifest"));
            Take(registrar, Status(registrar, "gantry.manifest"), "Countersign");
            Tick(); Assert.AreEqual(2, Approach("gantry.manifest"));
            Assert.True(Holds(GantryZone, "Gantry.ShortCountSigned"));
            Assert.Less(TradeSystem.GetBuyPrice(torch, 1.0, Who(gantry, "Merchant")), before, "the exchange is grateful");
            Assert.Less(PlayerReputation.Get("TentRight"), 0, "the cloth remembers");
            StringAssert.Contains("short count", PlaceConsequences.LineFor("Overworld.8.16.0"), "Wellmeet has heard");
        }

        [Test] public void GuestBowlTakesFourRawFruitTogetherAndAcknowledgesOnlyTheBowl()
        {
            var gantry = Place(GantryZone, "TentRightHost"); var host = Who(gantry, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "gantry.cloth"));
            Give("Starapple", 3); Give("RoastedStarapple", 1);
            var terms = Status(host, "gantry.cloth");
            StringAssert.Contains("raw starapples", terms.Text);
            Assert.False(terms.Choices.Any(choice => choice.GetAction(ConcernConversation.SupplyAction) != null));
            Assert.AreEqual("short", ConcernConversation.HandSupply(host, player, "gantry.cloth|bowl"));
            Assert.AreEqual(3, ConcernItems.CountCarried(player, "Starapple"));
            Give("Starapple", 2);
            Take(host, Status(host, "gantry.cloth"), "Hand over 4");
            Assert.AreEqual(2, Approach("gantry.cloth"), "the hand-over itself finishes the bowl");
            Assert.True(Holds(GantryZone, "Gantry.GuestBowlFilled"));
            Assert.False(Holds(GantryZone, "Gantry.GuestClothHung"));
            Assert.AreEqual(RepairStage.Fouled, PlaceSites.Site("Gantry", "GuestPole").Stage);
            StringAssert.DoesNotContain("There is shade", ConversationManager.CurrentNode.Text);
            Assert.NotNull(ConcernConversation.HandSupply(host, player, "gantry.cloth|bowl"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "Starapple"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "RoastedStarapple"));
        }

        [Test] public void GuestClothAcknowledgesTheCommittedRepairBeforeLeavingTheHost()
        {
            var zone = Place(GantryZone, "TentRightHost");
            var manager = new OverworldZoneManager(factory, 64);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { GantryZone, zone } }, GantryZone, null);
            var host = Who(zone, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "gantry.cloth"));
            Give("Cloak", 2); Give("OakHaftComponent", 2);
            int xp = player.GetStat("Experience").BaseValue, standing = PlayerReputation.Get("TentRight");
            var choice = Choice(Status(host, "gantry.cloth"), "Repair the");
            Assert.True(ConversationActions.TryExecuteAll(choice.Actions, host, player));
            Assert.AreEqual(RepairStage.StableRepair, PlaceSites.Site("Gantry", "GuestPole").Stage);
            Assert.AreEqual(1, Approach("gantry.cloth"), "no step is required");
            Assert.True(Holds(GantryZone, "Gantry.GuestClothHung"));
            Assert.False(Holds(GantryZone, "Gantry.GuestBowlFilled"));
            Assert.AreEqual(standing + 5, PlayerReputation.Get("TentRight"));
            Assert.AreEqual(xp, player.GetStat("Experience").BaseValue);
            Assert.False(ConversationActions.TryExecuteAll(choice.Actions, host, player));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "Cloak"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "OakHaftComponent"));
            Tick();
            Assert.AreEqual(standing + 5, PlayerReputation.Get("TentRight"));
            Assert.IsNull(ConcernConversation.Report(host, player, "gantry.cloth"));
            Assert.NotNull(ConcernConversation.Report(host, player, "gantry.cloth"));
            Assert.AreEqual(xp + 40, player.GetStat("Experience").BaseValue);
        }

        [Test] public void HostNamesTheExactCloakAndPegAndLeavesTheWornCloakToItsOwner()
        {
            var zone = Place(GantryZone, "TentRightHost");
            var manager = new OverworldZoneManager(factory, 64);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { GantryZone, zone } }, GantryZone, null);
            var host = Who(zone, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "gantry.cloth"));
            var pack = player.GetPart<InventoryPart>();
            var cloaks = new[] { factory.CreateEntity("Cloak"), factory.CreateEntity("Cloak") };
            cloaks[0].AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Hallun" });
            Assert.True(pack.AddObject(cloaks[0])); Assert.True(pack.AddObject(cloaks[1]));
            Give("OakHaftComponent", 1); Give("FieldHaftComponent", 1);
            var body = player.GetPart<Body>();
            pack.EquippedItems["empty saved slot"] = null;
            Assert.True(pack.EquipToBodyPart(cloaks[0], body.GetParts().First(part => part.Type == "Back" && part.Equipped == null)));
            var status = Status(host, "gantry.cloth");
            StringAssert.Contains("Hallun", status.Text);
            StringAssert.Contains("AV", status.Text);
            StringAssert.Contains("DV", status.Text);
            Assert.False(status.Choices.Any(choice => choice.Text.Contains("Hallun")));
            Assert.True(pack.UnequipFromBodyPart(pack.FindEquippedBodyPart(cloaks[0])));
            var options = Status(host, "gantry.cloth").Choices.Where(choice => choice.GetAction(ConcernConversation.RepairAction) != null).ToArray();
            Assert.AreEqual(4, options.Length);
            var oldMark = options.Single(choice => choice.Text.Contains("Hallun") && choice.Text.Contains("oak haft"));
            cloaks[0].GetPart<StorageLabelPart>().Text = "keep this";
            Assert.False(ConversationActions.TryExecuteAll(oldMark.Actions, host, player), "the named terms changed while the row was open");
            Assert.True(pack.Contains(cloaks[0]));
            cloaks[0].GetPart<StorageLabelPart>().Text = "Hallun";
            options = Status(host, "gantry.cloth").Choices.Where(choice => choice.GetAction(ConcernConversation.RepairAction) != null).ToArray();
            var named = options.Single(choice => choice.Text.Contains("Hallun") && choice.Text.Contains("oak haft"));
            Assert.True(pack.RemoveObject(cloaks[0]));
            Assert.False(ConversationActions.TryExecuteAll(named.Actions, host, player), "a spare is never taken in its place");
            Assert.AreEqual(RepairStage.Fouled, PlaceSites.Site("Gantry", "GuestPole").Stage);
            Assert.True(pack.Contains(cloaks[1]));
            Assert.True(pack.AddObject(cloaks[0]));
            cloaks[1].AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Hallun" });
            var matching = Status(host, "gantry.cloth").Choices.Where(choice => choice.Text.Contains("Hallun")
                && choice.Text.Contains("field haft")).ToArray();
            Assert.AreEqual(2, matching.Length);
            Assert.AreNotEqual(matching[0].Text, matching[1].Text, "identical marks still have distinct rows");
            Assert.AreNotEqual(matching[0].GetAction(ConcernConversation.RepairAction), matching[1].GetAction(ConcernConversation.RepairAction));
            cloaks[1].GetPart<StorageLabelPart>().Text = "spare";
            var chosen = Status(host, "gantry.cloth").Choices.Single(choice => choice.GetAction(ConcernConversation.RepairAction) != null
                && choice.Text.Contains("Hallun") && choice.Text.Contains("field haft"));
            Assert.True(ConversationActions.TryExecuteAll(chosen.Actions, host, player));
            Assert.False(pack.Contains(cloaks[0])); Assert.True(pack.Contains(cloaks[1]));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "OakHaftComponent"));
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "FieldHaftComponent"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RolledBackGuestClothPaymentReturnsBothItemsEvenIfItsMarkChangesBeforeCommit(bool changeMark)
        {
            var zone = Place(GantryZone, "TentRightHost");
            var manager = new OverworldZoneManager(factory, 64);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { GantryZone, zone } }, GantryZone, null);
            Assert.IsNull(ConcernConversation.Accept(Who(zone, "TentRightHost"), player, "gantry.cloth"));
            Give("Cloak", 1); Give("OakHaftComponent", 1);
            var cloak = player.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "Cloak");
            int standing = PlayerReputation.Get("TentRight");
            var pole = factory.CreateEntity("GuestClothPole");
            pole.Properties["SettlementId"] = GantryZone;
            pole.AddPart(new PlaceSiteObjectPart { Place = "Gantry", SiteId = "GuestPole" });
            Assert.True(zone.AddEntity(pole, 11, 10));
            zone.GetEntityCell(pole).IsVisible = true;
            var offer = WorldInteractionSystem.GatherActions(pole, player).First(row => row.Name == "PlaceSiteMend" && !row.IsDisabled);
            var transaction = new InventoryTransaction();
            var action = GameEvent.New("InventoryAction");
            try
            {
                action.SetParameter("Actor", player);
                action.SetParameter("Zone", (object)zone);
                action.SetParameter("Command", offer.Command);
                action.SetParameter("InventoryTransaction", (object)transaction);
                pole.FireEvent(action);
                Assert.True(action.Handled);
                Assert.AreEqual(0, Approach("gantry.cloth"));
                if (changeMark)
                {
                    cloak.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "keep" });
                    Assert.Throws<InvalidOperationException>(transaction.Commit);
                }
            }
            finally { action.Release(); transaction.Rollback(); }
            Assert.True(player.GetPart<InventoryPart>().Contains(cloak));
            if (changeMark) Assert.AreEqual("keep", cloak.GetPart<StorageLabelPart>().Text);
            Assert.AreEqual(RepairStage.Fouled, PlaceSites.Site("Gantry", "GuestPole").Stage);
            Assert.False(Holds(GantryZone, "Gantry.GuestClothHung"));
            Assert.AreEqual(standing, PlayerReputation.Get("TentRight"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "Cloak"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "OakHaftComponent"));
        }

        [Test] public void ContinueCreditsASavedRepairedClothOnceWithoutGivingTheReportReward()
        {
            var zone = Place(GantryZone, "TentRightHost");
            var manager = new OverworldZoneManager(factory, 64);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { GantryZone, zone } }, GantryZone, null);
            Assert.IsNull(ConcernConversation.Accept(Who(zone, "TentRightHost"), player, "gantry.cloth"));
            var pole = PlaceSites.Site("Gantry", "GuestPole");
            pole.Stage = RepairStage.StableRepair;
            pole.ResolvedByMethod = RepairMethodId.ManualRepair;
            var world = new Entity { ID = "gantry-before-credit", BlueprintName = "World" };
            world.AddPart(storylets);
            world.AddPart(NarrativeStatePart.Current);
            using var stream = new MemoryStream();
            GameSessionState.Capture("gantry-before-credit", "ordinary", manager, null, player, world: world).Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, factory));
            player = StoryletPart.LocalPlayer = loaded.Player;
            StoryletPart.Current = storylets = loaded.World.GetPart<StoryletPart>();
            NarrativeStatePart.Current = loaded.World.GetPart<NarrativeStatePart>();
            int xp = player.GetStat("Experience").BaseValue, standing = PlayerReputation.Get("TentRight");
            Assert.AreEqual(0, Approach("gantry.cloth"));
            ConcernRegistry.AcknowledgeRepairs(player);
            ConcernRegistry.AcknowledgeRepairs(player);
            Assert.AreEqual(1, Approach("gantry.cloth"));
            Assert.True(Holds(GantryZone, "Gantry.GuestClothHung"));
            Assert.AreEqual(standing + 5, PlayerReputation.Get("TentRight"));
            Assert.AreEqual(xp, player.GetStat("Experience").BaseValue);
        }

        [Test] public void PaidOvenImmediatelyAcknowledgesTheContractWithoutAdvancingAnotherConcern()
        {
            var zone = Place(SillZone, "Farmer", "WellKeeper");
            var farmer = Who(zone, "Farmer"); var keeper = Who(zone, "WellKeeper");
            Assert.IsNull(ConcernConversation.Accept(keeper, player, "sill.well"));
            var well = PlaceSites.Site("Sill", "MainWell");
            well.Stage = RepairStage.StableRepair;
            well.ResolvedByMethod = RepairMethodId.ManualRepair;
            Assert.IsNull(ConcernConversation.Accept(farmer, player, "sill.oven"));
            int money = TradeSystem.GetDrams(player), rep = PlayerReputation.Get("SaccharineConcord");
            var pay = Choice(Status(farmer, "sill.oven"), "Pay the Concord");
            string nested = null;
            var observer = new ContractDebitObserver
            {
                Price = 50,
                Reenter = () => nested = ConversationActions.ExecuteRequired("ContractPlaceRepair", farmer, player, "Sill:VillageOven:50")
            };
            player.AddPart(observer);
            Assert.True(ConversationActions.TryExecuteAll(pay.Actions, farmer, player));
            Assert.AreEqual("already_repaired", nested);
            Assert.AreEqual(1, observer.Debits);
            Assert.AreEqual(RepairMethodId.Contracted, PlaceSites.Site("Sill", "VillageOven").ResolvedByMethod);
            Assert.AreEqual(2, Approach("sill.oven"));
            Assert.AreEqual(0, Approach("sill.well"));
            Assert.False(Status(farmer, "sill.oven").Choices.Any(choice => choice.Text.Contains("Pay the Concord")));
            Assert.False(ConversationActions.TryExecuteAll(pay.Actions, farmer, player));
            Assert.AreEqual(money - 50, TradeSystem.GetDrams(player));
            Assert.AreEqual(rep + 5, PlayerReputation.Get("SaccharineConcord"));
        }

        // ════════════════ Sill's arc ════════════════

        [Test] public void TheBridgeMoneyFollowsTheWellAndTheLetterStrikesIt()
        {
            var sill = Place(SillZone, "Elder", "WellKeeper"); var elder = Who(sill, "Elder");
            var tithe = ConcernRegistry.Get("sill.tithe");
            Assert.AreEqual(ConcernConversation.State.Hidden, ConcernConversation.StateOf(tithe, elder, player), "after the well");
            var keeper = Who(sill, "WellKeeper");
            Assert.IsNull(ConcernConversation.Accept(keeper, player, "sill.well"));
            var well = PlaceSites.Site("Sill", "MainWell"); well.Stage = RepairStage.StableRepair; well.ResolvedByMethod = RepairMethodId.ManualRepair;
            Tick(); Assert.IsNull(ConcernConversation.Report(keeper, player, "sill.well"));
            Assert.AreEqual(ConcernConversation.State.Offerable, ConcernConversation.StateOf(tithe, elder, player));

            Assert.IsNull(ConcernConversation.Accept(elder, player, "sill.tithe"));
            Take(elder, Status(elder, "sill.tithe"), "I'll carry");
            var gantry = Place(GantryZone, "GantryRegistrar"); var registrar = Who(gantry, "GantryRegistrar");
            Assert.IsNull(ConcernConversation.DeliverCargo(registrar, player, "sill.tithe|letter"));
            Tick(); Assert.AreEqual(1, Approach("sill.tithe"));
            Assert.True(Holds(SillZone, "Sill.TitheStruck"));
            Assert.True(Enumerable.Range(0, 4).Any(i => PlaceConsequences.LineFor(GantryZone, i).Contains("new hand on the roll")),
                "Gantry has heard, beside its other news");
            Assert.True(Enumerable.Range(0, 4).Any(i => PlaceConsequences.LineFor(GantryZone, i).Contains("Sill's well runs clear")), "both pieces of news are told");
        }

        [Test] public void PayingTheBridgeMoneyCostsItAndChangesNothingElse()
        {
            var sill = Place(SillZone, "Elder"); var elder = Who(sill, "Elder");
            storylets.StartQuest(new QuestState { QuestId = ConcernRegistry.QuestIdFor("sill.well") });
            storylets.CompleteQuest(ConcernRegistry.QuestIdFor("sill.well"));
            Assert.IsNull(ConcernConversation.Accept(elder, player, "sill.tithe"));
            TradeSystem.SetDrams(player, 29);
            Assert.False(ConversationActions.TryExecuteAll(Choice(Status(elder, "sill.tithe"), "Pay the bridge money").Actions, elder, player));
            Assert.AreEqual(29, TradeSystem.GetDrams(player)); Tick(); Assert.AreEqual(0, Approach("sill.tithe"), "short: nothing paid, nothing done");
            TradeSystem.SetDrams(player, 30);
            Take(elder, Status(elder, "sill.tithe"), "Pay the bridge money");
            Tick(); Assert.AreEqual(3, Approach("sill.tithe")); Assert.AreEqual(0, TradeSystem.GetDrams(player));
            Assert.True(Holds(SillZone, "Sill.TithePaid")); Assert.False(Holds(SillZone, "Sill.TitheStruck"));
        }

        [Test] public void ShippedTierOneContentLintsAndPinsItsShape()
        {
            Assert.IsEmpty(PlaceSiteCatalog.Lint(factory));
            Assert.IsEmpty(PlaceConditionCatalog.Lint(factory));
            var ids = ConcernRegistry.All.Select(c => c.Id).ToArray();
            CollectionAssert.IsSupersetOf(ids, new[] { "sill.well", "sill.oven", "sill.lantern", "sill.tithe", "gantry.manifest", "gantry.cloth", "tine.weir", "tine.scribe" });
            foreach (var c in ConcernRegistry.All.Where(c => c.Tier == 1))
                Assert.True(c.Approaches.Select(a => a.Kind).Distinct().Count() >= 2 || c.Id.StartsWith("sill.") && c.Id != "sill.tithe",
                    c.Id + ": a new concern offers two different kinds of approach");
        }
        // ════════════════ W1b: Posy, Quillhold, Tally, Marrowstye, Sumphold, Slip ════════════════

        const string PosyZone = "Overworld.5.9.0", TallyZone = "Overworld.10.14.0", MarrowZone = "Overworld.12.12.0",
            VaultZone = "Overworld.15.15.0", SumpZone = "Overworld.15.6.0", SlipZone = "Overworld.16.11.0";

        [Test] public void PosyIsFinishedWithResinOrByStandingInIt()
        {
            var posy = Place(PosyZone, "Elder"); var elder = Who(posy, "Elder");
            Assert.IsNull(ConcernConversation.Accept(elder, player, "posy.composition"));
            Take(elder, Status(elder, "posy.composition"), "Stand where she places you");
            Tick(); Assert.AreEqual(2, Approach("posy.composition"));
            Assert.True(Holds(PosyZone, "Posy.YouWereHeld")); Assert.Greater(PlayerReputation.Get("BowerFolk"), 0);
        }

        [Test] public void QuillholdPaysInInkForLampOil()
        {
            var quill = Place(QuillZone, "Scribe"); var scribe = Who(quill, "Scribe");
            Assert.IsNull(ConcernConversation.Accept(scribe, player, "quillhold.lamps"));
            Give("LampOil", 3); Take(scribe, Status(scribe, "quillhold.lamps"), "Hand over 3");
            Tick(); Assert.AreEqual(1, Approach("quillhold.lamps"));
            int ink = RentalSystem.GetInk(player);
            Assert.IsNull(ConcernConversation.Report(scribe, player, "quillhold.lamps"));
            Assert.AreEqual(ink + 3, RentalSystem.GetInk(player), "paid in ink");
            ConcernWorld.OnZoneEntered(player, quill, arriving: true);
            Assert.AreEqual(3, ConcernItems.CountCarried(scribe, "InkVial"), "the lit desks sell ink");
        }

        const string CopyDesks = "quillhold.lamps";
        const string HandLiquidSupply = "HandConcernLiquidSupply";

        private (Zone zone, Entity scribe) StartCopyDeskSupply()
        {
            var zone = Place(QuillZone, "Scribe");
            var scribe = Who(zone, "Scribe");
            Assert.True(zone.MoveEntity(player, 11, 10));
            zone.GetEntityCell(player).IsVisible = zone.GetEntityCell(player).Explored = true;
            zone.GetEntityCell(scribe).IsVisible = zone.GetEntityCell(scribe).Explored = true;
            Assert.IsNull(ConcernConversation.Accept(scribe, player, CopyDesks));
            Assert.True(ConversationManager.StartConversation(scribe, player));
            return (zone, scribe);
        }

        private Entity SupplyFlask(string liquid, int volume)
        {
            var flask = factory.CreateEntity("LiquidFlask");
            var contents = flask.GetPart<LiquidVesselPart>();
            contents.LiquidId = liquid;
            contents.Volume = volume;
            Assert.True(player.GetPart<InventoryPart>().AddObject(flask));
            return flask;
        }

        private void OpenCopyDeskStatus(Entity scribe)
        {
            Assert.IsNull(ConcernConversation.Open(scribe, player, "status|" + CopyDesks));
            ConversationManager.RefreshVisibleChoices();
        }

        private ChoiceData[] CopyDeskLiquidChoices() => ConversationManager.VisibleChoices
            .Where(choice => choice.GetAction(HandLiquidSupply) != null).ToArray();

        private int CopyDeskDone(string method) => NarrativeStatePart.Current.GetFact(ConcernRegistry.DoneFact(CopyDesks, method));

        [Test]
        public void CopyDesksAcceptABottledMeasureWithTwoMeasuredUnits()
        {
            using var liquids = new CopyDeskLiquidScope();
            var (_, scribe) = StartCopyDeskSupply();
            var flask = SupplyFlask("oil", 2);
            Give("LampOil", 1);
            OpenCopyDeskStatus(scribe);
            var quote = CopyDeskLiquidChoices().Single();
            Assert.That(quote.Text, Does.Contain("give 1 lamp oil"));
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(quote)));
            Assert.AreEqual(0, flask.GetPart<LiquidVesselPart>().Volume);
            Assert.AreSame(player, flask.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "LampOil"));
            Assert.AreEqual(1, CopyDeskDone("oil"));
            Assert.Zero(CopyDeskDone("collate"));
            Tick();
            Assert.AreEqual(1, Approach(CopyDesks));
        }

        [Test]
        public void QuillholdUsesThreeLiquidOilOnceAndReportsTheExistingSupplyApproach()
        {
            using var liquids = new CopyDeskLiquidScope();
            var (zone, scribe) = StartCopyDeskSupply();
            var flask = SupplyFlask("oil", 5);
            var water = SupplyFlask("water", 6);
            Give("LampOil", 3);
            OpenCopyDeskStatus(scribe);
            var choice = CopyDeskLiquidChoices().Single();
            Assert.True(ConversationManager.VisibleChoices.Any(row => row.GetAction(ConcernConversation.SupplyAction) != null));
            int ink = RentalSystem.GetInk(player);

            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(choice)));
            Assert.That(flask.GetPart<LiquidVesselPart>().Volume, Is.EqualTo(2));
            Assert.That(flask.GetPart<LiquidVesselPart>().LiquidId, Is.EqualTo("oil"));
            Assert.That(flask.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
            Assert.True(player.GetPart<InventoryPart>().Contains(flask));
            Assert.That(water.GetPart<LiquidVesselPart>().Volume, Is.EqualTo(6));
            Assert.That(ConcernItems.CountCarried(player, "LampOil"), Is.EqualTo(3));
            Assert.That(CopyDeskDone("oil"), Is.EqualTo(1));
            Assert.Zero(CopyDeskDone("collate"));
            Assert.False(Holds(QuillZone, "Quillhold.DesksLit"));
            Assert.False(ConversationActions.TryExecuteAll(choice.Actions, scribe, player));
            Assert.That(RentalSystem.GetInk(player), Is.EqualTo(ink));

            Tick();
            Assert.That(Approach(CopyDesks), Is.EqualTo(1));
            Assert.True(Holds(QuillZone, "Quillhold.DesksLit"));
            Assert.False(Holds(QuillZone, "Quillhold.ReportCollated"));
            Assert.IsNull(ConcernConversation.Open(scribe, player, "report|" + CopyDesks));
            ConversationManager.RefreshVisibleChoices();
            var report = ConversationManager.VisibleChoices.Single(row => row.GetAction(ConcernConversation.ReportAction) != null);
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(report)));
            Assert.That(RentalSystem.GetInk(player), Is.EqualTo(ink + 3));
            Assert.False(ConversationActions.TryExecuteAll(report.Actions, scribe, player));
            Assert.That(RentalSystem.GetInk(player), Is.EqualTo(ink + 3));
            ConcernWorld.OnZoneEntered(player, zone, arriving: true);
            Assert.That(ConcernItems.CountCarried(scribe, "InkVial"), Is.EqualTo(3));
        }

        [TestCase("changed-volume")]
        [TestCase("replacement-flask")]
        [TestCase("wrong-recipient")]
        public void QuillholdRejectsStaleLiquidOilQuotesWithoutSpendingOrFinishing(string change)
        {
            using var liquids = new CopyDeskLiquidScope();
            var (zone, scribe) = StartCopyDeskSupply();
            var flask = SupplyFlask("oil", 5);
            OpenCopyDeskStatus(scribe);
            var quoted = CopyDeskLiquidChoices().Single();
            var recipient = scribe;
            if (change == "changed-volume") flask.GetPart<LiquidVesselPart>().Volume = 4;
            else if (change == "replacement-flask")
            {
                Assert.True(player.GetPart<InventoryPart>().RemoveObject(flask));
                var replacement = SupplyFlask("oil", 5);
                replacement.ID = flask.ID;
                flask = replacement;
            }
            else
            {
                recipient = factory.CreateEntity("Scribe");
                Assert.True(zone.AddEntity(recipient, 11, 11));
                zone.GetEntityCell(recipient).IsVisible = zone.GetEntityCell(recipient).Explored = true;
            }

            Assert.False(ConversationActions.TryExecuteAll(quoted.Actions, recipient, player));
            if (change == "wrong-recipient")
            {
                var oldNode = ConversationManager.CurrentNode;
                OpenCopyDeskStatus(scribe);
                Assert.AreNotSame(oldNode, ConversationManager.CurrentNode);
                Assert.False(ConversationActions.TryExecuteAll(quoted.Actions, scribe, player));
                var fresh = CopyDeskLiquidChoices().Single();
                Assert.True(zone.MoveEntity(scribe, 15, 10));
                Assert.False(ConversationActions.TryExecuteAll(fresh.Actions, scribe, player));
            }
            Assert.That(flask.GetPart<LiquidVesselPart>().Volume, Is.EqualTo(change == "changed-volume" ? 4 : 5));
            Assert.That(flask.GetPart<LiquidVesselPart>().LiquidId, Is.EqualTo("oil"));
            Assert.That(flask.GetPart<PhysicsPart>().InInventory, Is.SameAs(player));
            Assert.Zero(CopyDeskDone("oil"));
            Tick();
            Assert.Zero(Approach(CopyDesks));
            Assert.False(Holds(QuillZone, "Quillhold.DesksLit"));
        }

        [TestCase("oil", 2)]
        [TestCase("water", 5)]
        public void QuillholdDoesNotOfferTheLiquidSupplyForAnUnderfilledOrDifferentFlask(string liquid, int volume)
        {
            using var liquids = new CopyDeskLiquidScope();
            var (_, scribe) = StartCopyDeskSupply();
            var flask = SupplyFlask(liquid, volume);
            OpenCopyDeskStatus(scribe);
            Assert.That(CopyDeskLiquidChoices(), Is.Empty);
            Assert.That(flask.GetPart<LiquidVesselPart>().Volume, Is.EqualTo(volume));
            Assert.Zero(CopyDeskDone("oil"));
        }

        internal sealed class CopyDeskLiquidScope : IDisposable
        {
            private const BindingFlags RegistryFields = BindingFlags.Static | BindingFlags.NonPublic;
            private readonly Dictionary<string, LiquidDefinition> registry = (Dictionary<string, LiquidDefinition>)
                typeof(LiquidRegistry).GetField("_byId", RegistryFields).GetValue(null);
            private readonly Dictionary<string, LiquidDefinition> saved;
            private readonly bool initialized = LiquidRegistry.IsInitialized;

            public CopyDeskLiquidScope()
            {
                saved = new Dictionary<string, LiquidDefinition>(registry);
                LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(asset => asset.text));
            }

            public void Dispose()
            {
                registry.Clear();
                foreach (var pair in saved) registry.Add(pair.Key, pair.Value);
                typeof(LiquidRegistry).GetField("_initialized", RegistryFields).SetValue(null, initialized);
            }
        }

        [Test] public void TallysAccountIsCarriedPaidOrFormallyDeclined()
        {
            var tally = Place(TallyZone, "Elder"); var factor = Who(tally, "Elder");
            int rep = PlayerReputation.Get("SaccharineConcord");
            Assert.IsNull(ConcernConversation.Refuse(factor, player, "tally.account"));
            Assert.AreEqual(rep - 3, PlayerReputation.Get("SaccharineConcord"), "a formal default costs standing");
            Assert.AreEqual(ClosureState.Refused, storylets.GetClosure(ConcernRegistry.QuestIdFor("tally.account")).State, "and is a clean closure");
        }

        [Test] public void TallysNoticeReachesTheFarmerAtSill()
        {
            var tally = Place(TallyZone, "Elder"); var factor = Who(tally, "Elder");
            Assert.IsNull(ConcernConversation.Accept(factor, player, "tally.account"));
            Take(factor, Status(factor, "tally.account"), "I'll carry");
            var sill = Place(SillZone, "Farmer");
            Assert.IsNull(ConcernConversation.DeliverCargo(Who(sill, "Farmer"), player, "tally.account|notice"));
            Tick(); Assert.AreEqual(1, Approach("tally.account"));
            Assert.True(Holds(SillZone, "Sill.FarmerDunned"));
        }

        [Test] public void MarrowstyesCardsAreRuledVoidAtTheSaltVault()
        {
            var marrow = Place(MarrowZone, "CurationIntakeFiler"); var filer = Who(marrow, "CurationIntakeFiler");
            Assert.IsNull(ConcernConversation.Accept(filer, player, "marrowstye.wing"));
            Take(filer, Status(filer, "marrowstye.wing"), "I'll carry");
            var vault = Place(VaultZone, "StillleafIndexer");
            Assert.IsNull(ConcernConversation.DeliverCargo(Who(vault, "StillleafIndexer"), player, "marrowstye.wing|cards"));
            Tick(); Assert.AreEqual(2, Approach("marrowstye.wing"));
            Assert.True(Holds(MarrowZone, "Marrowstye.CardsVoided"));
        }

        [Test] public void SumpholdsEastCutIsClearedOfItsBandfrogs()
        {
            var sump = Place(SumpZone, "PeatCutter"); var cutter = Who(sump, "PeatCutter");
            Assert.IsNull(ConcernConversation.Accept(cutter, player, "sumphold.cut"));
            Assert.AreEqual("Overworld.16.6.0", ConcernWorld.SiteOf("sumphold.cut", "clear"));
            var cut = new Zone("Overworld.16.6.0"); current.RemoveEntity(player); cut.AddEntity(player, 2, 12); current = cut;
            ConcernWorld.OnZoneEntered(player, cut, arriving: true);
            var frogs = cut.GetAllEntities().Where(e => e.BlueprintName == "Bandfrog").ToList();
            Assert.AreEqual(3, frogs.Count);
            foreach (var f in frogs) f.FireEvent(GameEvent.New("Died"));
            Tick(); Assert.AreEqual(1, Approach("sumphold.cut"));
            Assert.True(Holds(SumpZone, "Sumphold.EastCutCleared"));
        }

        const string SlipEast = "slip.east", SlipLamps = "Slip.EastLampsLit", SlipNames = "Slip.NamesSaid";

        private (Zone zone, Entity warden) SlipLampTown()
        {
            var zone = Place(SlipZone, "Warden");
            var warden = Who(zone, "Warden");
            Assert.True(zone.MoveEntity(player, 11, 10));
            foreach (var cell in new[] { zone.GetEntityCell(player), zone.GetEntityCell(warden) })
                cell.IsVisible = cell.Explored = true;
            return (zone, warden);
        }

        private void OpenSlipLampStatus(Entity warden)
        {
            Assert.IsNull(ConcernConversation.Accept(warden, player, SlipEast));
            Assert.True(ConversationManager.StartConversation(warden, player));
            Assert.IsNull(ConcernConversation.Open(warden, player, "status|" + SlipEast));
            ConversationManager.RefreshVisibleChoices();
        }

        private Entity SettleSlipLampOil(Zone zone)
        {
            var still = factory.CreateEntity("AlchemyStill");
            Assert.True(zone.AddEntity(still, 11, 11));
            Assert.True(zone.AddEntity(factory.CreateEntity("SteamVent"), 9, 11));
            var flask = SupplyFlask("bog-mire", 12);
            var settle = InventorySystem.GetActions(player, still).Single(row => !row.IsDisabled
                && row.Command.StartsWith("SettleLiquid|oil|", StringComparison.Ordinal));
            Assert.True(InventorySystem.PerformAction(player, still, settle.Command, zone));
            Assert.AreEqual("oil", flask.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(3, flask.GetPart<LiquidVesselPart>().Volume);
            return flask;
        }

        [TestCase(true, 3)] [TestCase(true, 5)] [TestCase(false, 5)]
        public void SlipsEastLampsUseMeasuredOilOrThreeLampOilItemsAndPayOnlyOnReport(bool measured, int volume)
        {
            using var liquids = new CopyDeskLiquidScope();
            var (zone, warden) = SlipLampTown();
            var flask = measured && volume == 3 ? SettleSlipLampOil(zone) : SupplyFlask("oil", volume);
            var contents = flask.GetPart<LiquidVesselPart>();
            Give("LampOil", 3);
            OpenSlipLampStatus(warden);
            string action = measured ? HandLiquidSupply : ConcernConversation.SupplyAction;
            var choice = ConversationManager.VisibleChoices.Single(row => row.GetAction(action) != null);
            if (measured) Assert.That(choice.Text, Is.EqualTo("[Pour 3 oil (flask 1, " + volume + "/12). Keep flask.]"));
            Assert.True(ConversationManager.VisibleChoices.Any(row => row.GetAction(ConcernConversation.SupplyAction) != null));
            int drams = TradeSystem.GetDrams(player);
            int xp = player.GetStat("Experience").BaseValue;

            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(choice)));
            Assert.AreSame(contents, flask.GetPart<LiquidVesselPart>());
            Assert.AreSame(player, flask.GetPart<PhysicsPart>().InInventory);
            Assert.True(player.GetPart<InventoryPart>().Contains(flask));
            int remaining = measured ? volume - 3 : volume;
            Assert.AreEqual(remaining, contents.Volume);
            Assert.AreEqual(remaining == 0 ? "" : "oil", contents.LiquidId);
            Assert.AreEqual(measured ? 3 : 0, ConcernItems.CountCarried(player, "LampOil"));
            Assert.AreEqual(1, NarrativeStatePart.Current.GetFact(ConcernRegistry.DoneFact(SlipEast, "lamps")));
            Assert.False(Holds(SlipZone, SlipLamps));
            Assert.False(ConversationActions.TryExecuteAll(choice.Actions, warden, player));

            Tick();
            Assert.AreEqual(1, Approach(SlipEast));
            Assert.True(Holds(SlipZone, SlipLamps));
            Assert.False(Holds(SlipZone, SlipNames));
            Assert.AreEqual(drams, TradeSystem.GetDrams(player));
            Assert.AreEqual(xp, player.GetStat("Experience").BaseValue);
            Assert.IsNull(ConcernConversation.Open(warden, player, "report|" + SlipEast));
            ConversationManager.RefreshVisibleChoices();
            var report = ConversationManager.VisibleChoices.Single(row => row.GetAction(ConcernConversation.ReportAction) != null);
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(report)));
            Assert.False(ConversationActions.TryExecuteAll(report.Actions, warden, player));
            Assert.AreEqual(drams + 10, TradeSystem.GetDrams(player));
            Assert.AreEqual(xp + 60, player.GetStat("Experience").BaseValue);
        }

        [TestCase("two measured")]
        [TestCase("one measured")]
        [TestCase("bottle changed")]
        [TestCase("flask changed")]
        public void SlipCombinesOneOilFlaskWithTheExactBottledRemainder(string situation)
        {
            using var liquids = new CopyDeskLiquidScope();
            var (zone, warden) = SlipLampTown();
            int measured = situation == "one measured" ? 1 : 2;
            int bottled = situation == "one measured" ? 3 : 1;
            var flask = SupplyFlask("oil", measured);
            var other = SupplyFlask("water", 5);
            var vessel = flask.GetPart<LiquidVesselPart>();
            Give("LampOil", bottled);
            var pack = player.GetPart<InventoryPart>();
            var bottle = pack.Objects.Single(item => item.BlueprintName == "LampOil");
            OpenSlipLampStatus(warden);
            var quote = ConversationManager.VisibleChoices.SingleOrDefault(row => row.GetAction(HandLiquidSupply) != null);
            Assert.NotNull(quote, "The warden should quote one physical mixed oil bill.");
            Assert.That(quote.Text, Does.Contain("Pour " + measured + " oil").And.Contain((3 - measured) + " lamp oil"));
            int before = TradeSystem.GetDrams(player);
            if (situation == "bottle changed")
            {
                Assert.True(pack.RemoveObject(bottle));
                Assert.True(zone.AddEntity(bottle, 10, 9));
            }
            if (situation == "flask changed") vessel.Volume = 1;
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().IndexOf(quote)));
            Assert.AreEqual(5, other.GetPart<LiquidVesselPart>().Volume);
            bool expected = situation is "two measured" or "one measured";
            Assert.AreEqual(expected ? 0 : situation == "flask changed" ? 1 : measured, vessel.Volume);
            Assert.AreEqual(expected ? "" : "oil", vessel.LiquidId);
            Assert.AreSame(player, flask.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(situation == "bottle changed" ? 0 : expected ? bottled - (3 - measured) : bottled,
                ConcernItems.CountCarried(player, "LampOil"));
            if (situation == "bottle changed") Assert.AreSame(zone.GetCell(10, 9), zone.GetEntityCell(bottle));
            Assert.AreEqual(expected ? 1 : 0, NarrativeStatePart.Current.GetFact(ConcernRegistry.DoneFact(SlipEast, "lamps")));
            Assert.False(ConversationActions.TryExecuteAll(quote.Actions, warden, player));
            Tick();
            Assert.AreEqual(expected, Holds(SlipZone, SlipLamps));
            Assert.False(Holds(SlipZone, SlipNames));
            Assert.AreEqual(before, TradeSystem.GetDrams(player));
        }

        [TestCase(true)] [TestCase(false)]
        public void SlipsEastLampsRefuseSplitMeasuresAndTheWrongLiquid(bool split)
        {
            using var liquids = new CopyDeskLiquidScope();
            var (_, warden) = SlipLampTown();
            var flasks = split ? new[] { SupplyFlask("oil", 2), SupplyFlask("oil", 2) }
                : new[] { SupplyFlask("water", 5) };
            OpenSlipLampStatus(warden);

            Assert.False(ConversationManager.VisibleChoices.Any(row => row.GetAction(HandLiquidSupply) != null));
            Assert.That(flasks.All(flask => flask.GetPart<LiquidVesselPart>().Volume == (split ? 2 : 5)), Is.True);
            Assert.AreEqual(0, NarrativeStatePart.Current.GetFact(ConcernRegistry.DoneFact(SlipEast, "lamps")));
        }

        [Test]
        public void SlipsEastLampsRejectAnOilFlaskChangedAfterTheWardenQuotesIt()
        {
            using var liquids = new CopyDeskLiquidScope();
            var (_, warden) = SlipLampTown();
            var flask = SupplyFlask("oil", 5);
            OpenSlipLampStatus(warden);
            var quote = ConversationManager.VisibleChoices.Single(row => row.GetAction(HandLiquidSupply) != null);
            int index = ConversationManager.VisibleChoices.ToList().IndexOf(quote);
            int drams = TradeSystem.GetDrams(player);
            int xp = player.GetStat("Experience").BaseValue;
            var status = ConversationManager.CurrentNode;
            flask.GetPart<LiquidVesselPart>().Volume = 4;

            Assert.True(ConversationManager.SelectChoice(index), "a refused handover keeps the conversation open");
            Assert.AreNotSame(status, ConversationManager.CurrentNode, "a stale flask refreshes the available quotes");
            Assert.AreEqual(status.ID, ConversationManager.CurrentNode.ID);
            var refreshed = ConversationManager.VisibleChoices.Single(row => row.GetAction(HandLiquidSupply) != null);
            Assert.That(refreshed.Text, Does.Contain("4/12"));
            Tick();
            Assert.AreEqual(4, flask.GetPart<LiquidVesselPart>().Volume);
            Assert.AreEqual("oil", flask.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreSame(player, flask.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(0, NarrativeStatePart.Current.GetFact(ConcernRegistry.DoneFact(SlipEast, "lamps")));
            Assert.AreEqual(0, Approach(SlipEast));
            Assert.False(Holds(SlipZone, SlipLamps));
            Assert.False(Holds(SlipZone, SlipNames));
            Assert.AreEqual(drams, TradeSystem.GetDrams(player));
            Assert.AreEqual(xp, player.GetStat("Experience").BaseValue);
        }

        const string SlipEastLamp = "SlipEastLamp";
        const string LightTorchAtWick = "LightTorchAtWick";

        private Zone GenerateSlip(OverworldZoneManager manager)
        {
            bool loadLoot = !LootTableRegistry.IsInitialized;
            if (loadLoot) CinderholdCompositionTests.LoadLoot();
            try { return manager.GetZone(SlipZone); }
            finally { if (loadLoot) LootTableRegistry.ResetForTests(); }
        }

        private static IEnumerable<Cell> SlipCardinalNeighbors(Zone zone, Cell cell)
        {
            yield return zone.GetCell(cell.X + 1, cell.Y);
            yield return zone.GetCell(cell.X, cell.Y + 1);
            yield return zone.GetCell(cell.X - 1, cell.Y);
            yield return zone.GetCell(cell.X, cell.Y - 1);
        }

        private static bool DrySlipCell(Zone zone, Cell cell) => cell != null && !cell.IsInterior
            && zone.TileState.Get(cell.X, cell.Y)?.Coatings.Any(layer => layer.Turns > 0) != true
            && !cell.Occupants.Any(entity => entity.GetPart<LiquidPoolPart>() is { Volume: > 0 });

        private (OverworldZoneManager manager, Zone zone, Entity lamp) ApproachSlipEastLamp()
        {
            var manager = new OverworldZoneManager(factory, 65);
            manager.SetTurnProvider(() => turn);
            var zone = GenerateSlip(manager);
            var lamp = Who(zone, SlipEastLamp);
            ApproachSlipFixture(zone, lamp);
            Assert.AreSame(lamp, WorldInteractionSystem.ResolveTarget(zone.GetEntityCell(lamp), player));
            return (manager, zone, lamp);
        }

        private void ApproachSlipFixture(Zone zone, Entity fixture)
        {
            var at = zone.GetEntityCell(fixture);
            var beside = SlipCardinalNeighbors(zone, at).First(cell => cell != null && !cell.BlocksMovement(player)
                && (fixture.BlueprintName != SlipEastLamp || DrySlipCell(zone, cell)));
            if (current != zone) current?.RemoveEntity(player);
            Assert.True(zone.AddEntity(player, beside.X, beside.Y));
            current = zone;
            at.IsVisible = at.Explored = beside.IsVisible = beside.Explored = true;
        }

        private Entity PrepareDarkTorch(Zone zone, bool loose = false)
        {
            var torch = factory.CreateEntity("Torch");
            if (loose)
            {
                var at = zone.GetEntityCell(player);
                Assert.True(zone.AddEntity(torch, at.X, at.Y));
            }
            else
            {
                Assert.True(player.GetPart<InventoryPart>().AddObject(torch));
                Assert.True(InventorySystem.Equip(player, torch));
            }
            Assert.True(InventorySystem.PerformAction(player, torch, "ExtinguishTorch", zone));
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
            return torch;
        }

        private InventoryAction[] SlipWickRows(Zone zone, Entity fixture)
            => WorldInteractionSystem.GatherCellActions(fixture, zone.GetEntityCell(fixture), player)
                .Where(row => row.Name == LightTorchAtWick).ToArray();

        private InventoryAction QuoteSlipWick(Zone zone, Entity lamp)
        {
            var rows = SlipWickRows(zone, lamp);
            Assert.That(rows, Has.Length.EqualTo(1));
            var row = rows[0];
            Assert.False(row.IsDisabled);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            StringAssert.StartsWith(LightTorchAtWick + "|", row.Command);
            return row;
        }

        private InventoryCommandResult UseSlipWick(Zone zone, Entity lamp, InventoryAction row)
            => InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(row.Via ?? lamp, row.Command), player, zone);

        [TestCase(false)]
        [TestCase(true)]
        public void AStockedSlipLampLightsOneEquippedOrLooseTorchWithoutUsingItsFuel(bool loose)
        {
            var (manager, zone, lamp) = ApproachSlipEastLamp();
            var torch = PrepareDarkTorch(zone, loose);
            var fuel = torch.GetPart<FuelPart>();
            float fuelBefore = fuel.FuelMass;
            Assert.IsEmpty(SlipWickRows(zone, lamp));
            manager.SettlementManager.SetCondition(SlipZone, SlipNames, true);
            Assert.IsEmpty(SlipWickRows(zone, lamp));
            manager.SettlementManager.SetCondition(SlipZone, SlipLamps, true);
            var row = QuoteSlipWick(zone, lamp);
            Assert.False(torch.GetPart<LightSourcePart>().Enabled, "asking for the menu does not light the torch");

            Assert.True(UseSlipWick(zone, lamp, row).Success);
            Assert.True(torch.GetPart<TorchLightPart>().ControlledFlameActive);
            Assert.AreEqual(fuelBefore, fuel.FuelMass);
            Assert.True(manager.SettlementManager.HasExistingCondition(SlipZone, SlipLamps));
            Assert.True(lamp.GetPart<LightSourcePart>().Enabled);
            Assert.IsEmpty(SlipWickRows(zone, lamp), "the torch is already lit");
            Assert.False(UseSlipWick(zone, lamp, row).Success);
        }

        [Test]
        public void ASlipWickNeedsTheVisibleLampAndAReadyTorch()
        {
            var (manager, zone, lamp) = ApproachSlipEastLamp();
            manager.SettlementManager.SetCondition(SlipZone, SlipLamps, true);
            var torch = PrepareDarkTorch(zone);
            var ordinary = Who(zone, "WatchLantern");
            ApproachSlipFixture(zone, ordinary);
            Assert.True(ordinary.GetPart<LightSourcePart>().Enabled);
            Assert.IsEmpty(SlipWickRows(zone, ordinary));
            ApproachSlipFixture(zone, lamp);

            Assert.True(InventorySystem.UnequipItem(player, torch));
            Assert.IsEmpty(SlipWickRows(zone, lamp));
            Assert.True(InventorySystem.Equip(player, torch));
            var row = QuoteSlipWick(zone, lamp);
            var lampCell = zone.GetEntityCell(lamp);
            lampCell.IsVisible = false;
            Assert.IsEmpty(SlipWickRows(zone, lamp));
            Assert.False(UseSlipWick(zone, lamp, row).Success);
            lampCell.IsVisible = true;

            Assert.True(torch.ApplyEffect(new WetEffect(0.8f)));
            Assert.IsEmpty(SlipWickRows(zone, lamp));
            Assert.False(UseSlipWick(zone, lamp, row).Success);
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AStaleSlipWickCannotSubstituteACampfireOrStriker(bool moved)
        {
            var (manager, zone, lamp) = ApproachSlipEastLamp();
            manager.SettlementManager.SetCondition(SlipZone, SlipLamps, true);
            var torch = PrepareDarkTorch(zone);
            var row = QuoteSlipWick(zone, lamp);
            var striker = factory.CreateEntity("FlintStriker");
            Assert.True(player.GetPart<InventoryPart>().AddObject(striker));
            var strikes = striker.GetPart<FlintStrikerPart>();
            int strikesBefore = strikes.Strikes;
            if (moved)
            {
                var at = zone.GetEntityCell(player);
                Assert.True(zone.AddEntity(factory.CreateEntity("Campfire"), at.X, at.Y));
                Assert.True(zone.MoveEntity(lamp, at.X, at.Y));
            }
            else
            {
                manager.SettlementManager.SetCondition(SlipZone, SlipLamps, false);
                foreach (var source in zone.GetReadOnlyEntities().Where(entity => SpatialQuery.Distance(zone, player, entity) <= 1))
                    if (source.GetPart<ThermalPart>() is { IsAflame: true } heat)
                        heat.Temperature = heat.AmbientTemperature;
            }

            Assert.IsEmpty(SlipWickRows(zone, lamp));
            Assert.False(UseSlipWick(zone, lamp, row).Success);
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(strikesBefore, strikes.Strikes);
            Assert.True(InventorySystem.PerformAction(player, torch, "LightTorch", zone));
            Assert.AreEqual(moved ? strikesBefore : strikesBefore - 1, strikes.Strikes);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AFailedSlipWickActionRollsBackTheTorchAndLeavesTheLampAvailable(bool conditionLost)
        {
            var (manager, zone, lamp) = ApproachSlipEastLamp();
            manager.SettlementManager.SetCondition(SlipZone, SlipLamps, true);
            var torch = PrepareDarkTorch(zone);
            var thermal = torch.GetPart<ThermalPart>();
            var fuel = torch.GetPart<FuelPart>();
            float temperatureBefore = thermal.Temperature;
            float fuelBefore = fuel.FuelMass;
            var row = QuoteSlipWick(zone, lamp);
            bool sawLit = false;
            var probe = new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID != "AfterInventoryAction" || e.GetStringParameter("Command") != row.Command) return;
                    sawLit = torch.GetPart<TorchLightPart>().ControlledFlameActive;
                    if (conditionLost) manager.SettlementManager.SetCondition(SlipZone, SlipLamps, false);
                    else throw new InvalidOperationException("Slip wick rollback probe");
                }
            };
            player.AddPart(probe);

            Assert.False(UseSlipWick(zone, lamp, row).Success);
            Assert.True(sawLit, "the failure happened after the torch lit");
            Assert.False(torch.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(temperatureBefore, thermal.Temperature);
            Assert.AreEqual(fuelBefore, fuel.FuelMass);
            Assert.AreEqual(!conditionLost, manager.SettlementManager.HasExistingCondition(SlipZone, SlipLamps));

            Assert.True(player.RemovePart(probe));
            if (conditionLost) manager.SettlementManager.SetCondition(SlipZone, SlipLamps, true);
            Assert.True(UseSlipWick(zone, lamp, QuoteSlipWick(zone, lamp)).Success);
        }

        [Test]
        public void SlipsEastLampsAreReachableFixedFixturesInTheGeneratedVillage()
        {
            var manager = new OverworldZoneManager(factory, 65);
            var zone = GenerateSlip(manager);
            var well = zone.GetEntityCell(Who(zone, "Well"));
            var lamps = zone.GetAllEntities().Where(entity => entity.BlueprintName == SlipEastLamp).ToArray();
            Assert.That(lamps, Has.Length.EqualTo(2));
            var square = SlipCardinalNeighbors(zone, well).First(cell => DrySlipCell(zone, cell) && !cell.BlocksMovement());
            var cells = lamps.Select(zone.GetEntityCell).ToArray();
            Assert.AreNotSame(cells[0], cells[1]);
            foreach (var lamp in lamps)
            {
                var cell = zone.GetEntityCell(lamp);
                Assert.Greater(cell.X, well.X);
                Assert.True(DrySlipCell(zone, cell));
                Assert.False(InventorySystem.GetTakeableItemsInCell(cell).Contains(lamp));
                Assert.True(SlipCardinalNeighbors(zone, cell).Any(approach => DrySlipCell(zone, approach)
                    && !approach.BlocksMovement()
                    && FindPath.Search(zone, square.X, square.Y, approach.X, approach.Y, ignoreCreatures: true).Usable));
            }

            Assert.AreSame(zone, manager.GetZone(SlipZone));
            CollectionAssert.AreEquivalent(lamps, zone.GetAllEntities().Where(entity => entity.BlueprintName == SlipEastLamp));
        }

        [Test]
        public void SlipsSuppliedEastLampsBrightenTheRoadOnTheSameMapWhileReadingNamesDoesNot()
        {
            var manager = new OverworldZoneManager(factory, 65);
            manager.SetTurnProvider(() => turn);
            var zone = GenerateSlip(manager);
            var well = zone.GetEntityCell(Who(zone, "Well"));
            var ordinary = zone.GetEntityCell(Who(zone, "WatchLantern"));
            zone.AmbientLevel = 0.1f;
            var light = new LightMap();
            light.Compute(zone);
            float west = light.GetBrightness(well.X - 1, well.Y + 3);
            float ordinaryLight = light.GetBrightness(ordinary.X, ordinary.Y);
            var east = Enumerable.Range(well.X + 1, 11)
                .SelectMany(x => Enumerable.Range(well.Y - 3, 7).Select(y => zone.GetCell(x, y)))
                .Where(cell => DrySlipCell(zone, cell) && !cell.BlocksMovement()).ToArray();
            var before = east.ToDictionary(cell => cell, cell => light.GetBrightness(cell.X, cell.Y));
            Assert.That(east, Is.Not.Empty);

            manager.SettlementManager.SetCondition(SlipZone, SlipNames, true);
            light.Compute(zone);
            Assert.True(east.All(cell => Math.Abs(light.GetBrightness(cell.X, cell.Y) - before[cell]) < 0.0001f));

            manager.SettlementManager.SetCondition(SlipZone, SlipLamps, true);
            light.Compute(zone);
            Assert.True(east.Any(cell => light.GetBrightness(cell.X, cell.Y) > before[cell] + 0.0001f));
            foreach (var lamp in zone.GetAllEntities().Where(entity => entity.BlueprintName == SlipEastLamp))
                Assert.True(SlipCardinalNeighbors(zone, zone.GetEntityCell(lamp)).Any(cell => cell != null
                    && before.TryGetValue(cell, out float dark) && light.GetBrightness(cell.X, cell.Y) > dark + 0.0001f));
            Assert.AreEqual(west, light.GetBrightness(well.X - 1, well.Y + 3), 0.0001f);
            Assert.Greater(ordinaryLight, zone.AmbientLevel);
            Assert.AreEqual(ordinaryLight, light.GetBrightness(ordinary.X, ordinary.Y), 0.0001f);
        }

        private static Zone AttachOlderCachedSlip(OverworldZoneManager manager)
        {
            var zone = new Zone(SlipZone) { AmbientLevel = 0.1f };
            for (int x = 36; x <= 54; x++)
                for (int y = 8; y <= 16; y++)
                    Assert.True(zone.AddEntity(factory.CreateEntity("Grass"), x, y));
            var well = factory.CreateEntity("Well");
            well.Properties["SettlementId"] = SlipZone;
            well.Properties["SettlementSiteId"] = SettlementSiteDefinitions.MainWellSiteId;
            well.AddPart(new WellSitePart { SettlementId = SlipZone, SiteId = SettlementSiteDefinitions.MainWellSiteId });
            Assert.True(zone.AddEntity(well, 40, 12));
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { SlipZone, zone } }, SlipZone, null);
            return zone;
        }

        [Test]
        public void OlderCachedSlipGetsOneLampPairAndCannotBorrowAnotherWorldsOil()
        {
            var supplied = new OverworldZoneManager(factory, 65);
            supplied.SettlementManager.SetCondition(SlipZone, SlipLamps, true);
            var suppliedZone = AttachOlderCachedSlip(supplied);
            Assert.AreSame(suppliedZone, supplied.GetZone(SlipZone));
            var suppliedLamps = suppliedZone.GetAllEntities().Where(entity => entity.BlueprintName == SlipEastLamp).ToArray();
            Assert.That(suppliedLamps, Has.Length.EqualTo(2));
            Assert.AreSame(suppliedZone, supplied.GetZone(SlipZone));
            CollectionAssert.AreEquivalent(suppliedLamps, suppliedZone.GetAllEntities().Where(entity => entity.BlueprintName == SlipEastLamp));

            var other = OverworldZoneManager.CreateDetached(factory, 65, enableExploration: true);
            var otherZone = AttachOlderCachedSlip(other);
            Assert.AreSame(otherZone, other.GetZone(SlipZone));
            Assert.That(otherZone.GetAllEntities().Count(entity => entity.BlueprintName == SlipEastLamp), Is.EqualTo(2));
            Assert.AreSame(supplied.SettlementManager, SettlementManager.Current);
            Assert.False(other.SettlementManager.HasExistingCondition(SlipZone, SlipLamps));

            var sample = suppliedZone.GetEntityCell(suppliedLamps[0]);
            var light = new LightMap();
            light.Compute(suppliedZone);
            Assert.Greater(light.GetBrightness(sample.X, sample.Y), suppliedZone.AmbientLevel);

            var state = supplied.SettlementManager.GetAllSettlementsSnapshot()[SlipZone];
            state.SetCondition(SlipLamps, false);
            light.Compute(suppliedZone);
            Assert.AreEqual(suppliedZone.AmbientLevel, light.GetBrightness(sample.X, sample.Y), 0.0001f);
            state.SetCondition(SlipLamps, true);
            light.Compute(suppliedZone);
            Assert.Greater(light.GetBrightness(sample.X, sample.Y), suppliedZone.AmbientLevel);

            light.Compute(otherZone);
            Assert.AreEqual(otherZone.AmbientLevel, light.GetBrightness(sample.X, sample.Y), 0.0001f);
        }

        [Test] public void SlipsEastWallIsReadAloud()
        {
            var slip = Place(SlipZone, "Warden"); var warden = Who(slip, "Warden");
            Assert.IsNull(ConcernConversation.Accept(warden, player, "slip.east"));
            ReadPlaced(slip, "slip-eastwall");
            Tick(); Assert.AreEqual(2, Approach("slip.east"));
            Assert.True(Holds(SlipZone, "Slip.NamesSaid"));
            Assert.False(Holds(SlipZone, SlipLamps));
            StringAssert.Contains("read out every name", PlaceConsequences.LineFor(SumpZone));
        }
    }
}
