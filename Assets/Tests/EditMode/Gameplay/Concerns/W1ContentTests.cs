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
using CavesOfOoo.Rendering;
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
            turn = 10;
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

        [TestCase(false)]
        [TestCase(true)]
        public void TineElderExplainsPerchPricesBeforeChoosingHowToRepair(bool alreadyAccepted)
        {
            var (_, _, elder, _) = ActiveTineForWeirStock();
            if (alreadyAccepted) Assert.IsNull(ConcernConversation.Accept(elder, player, TineWeirConcern));
            var node = ConcernConversation.BuildNode((alreadyAccepted ? "status|" : "pitch|") + TineWeirConcern, elder, player);
            Assert.That(node.Text, Does.Contain("fresh lake or cutlass perch").And.Contain("usual price"));
            Assert.That(node.Text.IndexOf("usual price", StringComparison.Ordinal), Is.LessThan(
                node.Text.IndexOf(alreadyAccepted ? "[ ]" : "The weir's gone", StringComparison.Ordinal)));
            Assert.That(node.Choices.Any(choice => choice.Text.Contains(alreadyAccepted ? "Book Concord" : "I'll see to it")), Is.True);
        }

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

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(2, false)]
        public void WeirAndElderQuoteTheSelectedStakesEvenWithSpareHafts(int oak, bool throughElder)
        {
            var (tine, _, elder, _) = ActiveTineForWeirStock();
            var weir = PlaceTineWeir(tine);
            Give("SalvagedTimber", 2);
            Give("FieldHaftComponent", 2);
            Give("OakHaftComponent", oak);
            Give("Hatchet", 1);
            Assert.IsNull(ConcernConversation.Accept(elder, player, TineWeirConcern));

            var offer = LastingWeirOffer(weir);
            string hint = string.Join(" ", WorldActionMenuUI.WrapHint(offer.Hint, 44, WorldActionMenuUI.MaxHintRows));
            var status = Status(elder, TineWeirConcern);
            foreach (var text in new[] { hint, status.Text + " " + Choice(status, "Repair the fishing weir").Text })
            {
                StringAssert.Contains("2 salvaged timber", text);
                if (oak > 0) StringAssert.Contains(oak + " oak haft", text);
                if (oak < 2) StringAssert.Contains((2 - oak) + " rough field haft", text);
                Assert.That(text, Does.Contain("hatchet").And.Contain("pack").And.Not.Contain("~"));
            }
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "FieldHaftComponent"));
            if (throughElder) Take(elder, status, "Repair the fishing weir");
            else Assert.True(InventorySystem.PerformAction(player, weir, offer.Command, tine));
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "OakHaftComponent"));
            Assert.AreEqual(oak, ConcernItems.CountCarried(player, "FieldHaftComponent"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "Hatchet"));
        }

        [Test]
        public void WeirAndElderShowTheOneDayBillBeforePatching()
        {
            var (tine, _, elder, _) = ActiveTineForWeirStock();
            var weir = PlaceTineWeir(tine);
            Give("SalvagedTimber", 1);
            Assert.IsNull(ConcernConversation.Accept(elder, player, TineWeirConcern));
            var status = Status(elder, TineWeirConcern);
            var patch = WorldInteractionSystem.GatherActions(weir, player).Single(row => row.Name == "PlaceSitePatch");
            foreach (var text in new[] { patch.Hint, Choice(status, "Patch the fishing weir").Text })
                Assert.That(text, Does.Contain("1 salvaged timber").And.Contain("one day").And.Not.Contain("hatchet"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "SalvagedTimber"));
            Take(elder, status, "Patch the fishing weir");
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "SalvagedTimber"));
            Assert.AreEqual(turn + WorldClock.DayLengthTicks, PlaceSites.Site("Tine", "Weir").RelapseAtTurn);
        }

        [Test]
        public void WeirMissingToolHintPointsToThePack()
        {
            var (tine, _, _, _) = ActiveTineForWeirStock();
            var weir = PlaceTineWeir(tine);
            Give("SalvagedTimber", 2);
            Give("FieldHaftComponent", 2);
            var offer = LastingWeirOffer(weir);
            Assert.True(offer.IsDisabled);
            Assert.That(offer.DisabledReason, Does.Contain("hatchet").And.Contain("pack"));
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

        private sealed class TineDebitObserver : Part
        {
            internal Action Reenter;
            internal int Debits;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "IntPropertyChanged" && e.GetStringParameter("Name") == TradeSystem.CURRENCY_PROP
                    && e.GetIntParameter("OldValue") - e.GetIntParameter("NewValue") == 45)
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
            var observer = new TineDebitObserver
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
            {
                Assert.IsNull(ConversationActions.ExecuteRequired("RepairPlaceSite", elder, player, "Tine:Weir:Patch"));
                turn += 10; // Book after the patch so it expires before the crew is due.
            }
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

        [TestCase(false)]
        [TestCase(true)]
        public void TineScribeNamesTheInkDeskAndSearcherWhileTheChoiceIsOpen(bool accepted)
        {
            var scribe = Who(Place(TineZone, "Scribe"), "Scribe");
            if (accepted) Assert.IsNull(ConcernConversation.Accept(scribe, player, TineScribe));
            var node = ConcernConversation.BuildNode((accepted ? "status|" : "pitch|") + TineScribe, scribe, player);
            var desk = factory.CreateEntity("BotanicalInkDesk").GetDisplayName();
            var searcher = factory.CreateEntity(StillleafArchiveContent.SearcherBlueprint).GetDisplayName();
            Assert.That(node.Text, Does.Contain("Marrowstye").And.Contain(desk).And.Contain("writing ink")
                .And.Contain("25 blots").And.Contain("Quillhold").And.Contain(searcher));
            if (!accepted)
                Assert.That(node.Text, Does.Contain("sealed vial").And.Contain("gap").And.Contain("margin"));
            Assert.Zero(Approach(TineScribe));
            Assert.False(storylets.IsQuestActive(StillleafArchiveContent.QuestId));
        }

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

        // The document is known to its reader first. Opening a report is still reversible.
        private Entity BringBackTineReading()
        {
            var scribe = OpenTineScribe();
            var tine = scribe.SpatialZone;
            ConversationManager.EndConversation();
            var quill = Place(QuillZone, "Scribe");
            ConcernWorld.OnZoneEntered(player, quill, arriving: true);
            ReadPlaced(quill, "codex-01");
            Tick();
            Assert.AreEqual(2, Approach(TineScribe));
            MoveTo(tine);
            Assert.True(tine.MoveEntity(player, 11, 10));
            return scribe;
        }

        [Test]
        public void TineScribeReadingOnlyReachesTownWhenThePlayerFinishesTheReport()
        {
            var scribe = BringBackTineReading();
            const string condition = "Tine.ScribeCopyCollated";
            string quest = ConcernRegistry.QuestIdFor(TineScribe);
            var entry = CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Active.Single(e => e.QuestId == quest);
            Assert.AreEqual("report", entry.CurrentStageId);
            StringAssert.Contains("Tine", entry.Stages[entry.CurrentStageIndex].Label);
            StringAssert.Contains(storylets.GetClosure(quest).GiverName, entry.Stages[entry.CurrentStageIndex].Label);
            void StillCarryingTheReading()
            {
                Assert.False(Holds(TineZone, condition));
                Assert.IsNull(PlaceConsequences.LineFor(QuillZone), "No word has come back from Tine.");
                Assert.AreEqual(ClosureState.Open, storylets.GetClosure(quest).State);
                Assert.Zero(NarrativeStatePart.Current.GetFact(ConcernRegistry.ReportedFact(TineScribe)));
                Assert.Zero(ConcernItems.CountCarried(player, "Codex05"));
            }
            void OpenReport()
            {
                Assert.True(ConversationManager.StartConversation(scribe, player));
                int index = ConversationManager.VisibleChoices.ToList().FindIndex(row =>
                    row.GetAction(ConcernConversation.OpenAction) == "report|" + TineScribe);
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                Assert.True(ConversationManager.SelectChoice(index));
            }

            StillCarryingTheReading();
            OpenReport();
            ConversationManager.EndConversation();
            Tick();
            StillCarryingTheReading();

            OpenReport();
            int submit = ConversationManager.VisibleChoices.ToList().FindIndex(row =>
                row.GetAction(ConcernConversation.ReportAction) == TineScribe);
            Assert.That(submit, Is.GreaterThanOrEqualTo(0));
            StringAssert.Contains("Report", ConversationManager.VisibleChoices[submit].Text);
            ConversationManager.SelectChoice(submit);
            Assert.True(Holds(TineZone, condition));
            StringAssert.Contains("third hand", ConversationManager.CurrentText);
            Assert.False(Holds(TineZone, "Tine.ScribeCopyFinished"));
            StringAssert.Contains("margin", PlaceConsequences.LineFor(TineZone));
            Assert.IsNotEmpty(PlaceConsequences.LineFor(QuillZone));
            Assert.AreEqual(ClosureState.Closed, storylets.GetClosure(quest).State);
            Assert.AreEqual(scribe.ID, storylets.GetClosure(quest).GiverId);
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "Codex05"));
            Assert.IsNotNull(ConcernConversation.Report(scribe, player, TineScribe));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "Codex05"), "A repeated report pays nothing.");
        }

        [Test]
        public void TineScribeReadingCannotBeReportedToAnotherCopyistWithTheSameName()
        {
            var scribe = BringBackTineReading();
            var other = factory.CreateEntity("Scribe");
            other.GetPart<RenderPart>().DisplayName = scribe.GetPart<RenderPart>().DisplayName;
            Assert.AreNotEqual(scribe.ID, other.ID);
            var tine = scribe.SpatialZone;
            Assert.True(tine.AddEntity(other, 11, 11));
            tine.GetEntityCell(other).IsVisible = tine.GetEntityCell(other).Explored = true;
            Assert.AreEqual(scribe.ID, storylets.GetClosure(ConcernRegistry.QuestIdFor(TineScribe)).GiverId);
            Assert.True(ConversationManager.StartConversation(other, player));
            Assert.False(ConversationManager.VisibleChoices.Any(row =>
                row.GetAction(ConcernConversation.OpenAction) == "report|" + TineScribe));
            ConversationManager.EndConversation();
            Assert.IsNotNull(ConcernConversation.Report(other, player, TineScribe));
            Assert.False(Holds(TineZone, "Tine.ScribeCopyCollated"));
            Assert.Zero(ConcernItems.CountCarried(player, "Codex05"));
            Assert.IsNull(ConcernConversation.Report(scribe, player, TineScribe));
            Assert.True(Holds(TineZone, "Tine.ScribeCopyCollated"));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "Codex05"));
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
            StringAssert.Contains("gap", PlaceConsequences.LineFor(TineZone));
            Assert.IsNull(PlaceConsequences.LineFor(QuillZone));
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

        [TestCase(false)]
        [TestCase(true)]
        public void GantryPostsOneReadableCopyBesideBothDirectionsOfTraffic(bool noOtherSpot)
        {
            var prior = TurnManager.World;
            try
            {
                var zone = Place(GantryZone, "GantryRegistrar");
                var roads = new EstablishedRoadPart();
                TurnManager.World = new Entity { ID = "road" };
                TurnManager.World.AddPart(roads);
                TravelPoint P(int x, int y) => new TravelPoint(GantryZone, x, y);
                var there = new[] { P(39,12), P(40,12), P(41,12) };
                var back = new[] { P(41,12), P(41,11), P(40,11), P(39,11), P(39,12) };
                Assert.True(roads.Add(new EstablishedRoad("traffic", 64, WalkPlan.PolicyVersion, there, back)));
                if (noOtherSpot)
                    for (int x = 2; x < Zone.Width - 2; x++)
                        for (int y = 2; y < Zone.Height - 2; y++)
                            if (x != 40 || y != 12) zone.GenReservedCells.Add((x,y));

                Assert.IsNull(ConcernConversation.Accept(Who(zone, "GantryRegistrar"), player, "gantry.manifest"));
                ConcernWorld.OnZoneEntered(player, zone);
                var page = zone.GetAllEntities().Single(e => e.BlueprintName == "GantryManifestCopy");
                var at = zone.GetEntityCell(page);
                if (noOtherSpot) Assert.AreEqual((40,12), (at.X, at.Y));
                else
                {
                    Assert.False(there.Contains(P(at.X,at.Y)) || back.Contains(P(at.X,at.Y)));
                    Assert.AreEqual(1, AIHelpers.ChebyshevDistance(at.X,at.Y,40,12));
                }
                ConcernWorld.OnZoneEntered(player, zone);
                Assert.AreSame(page, zone.GetAllEntities().Single(e => e.BlueprintName == "GantryManifestCopy"));
                Assert.AreSame(at, zone.GetEntityCell(page));
                ReadPlaced(zone, "gantry-manifest");
            }
            finally { TurnManager.World = prior; }
        }

        [Test] public void BackingTheRegistrarAndSigningTheExchangeLeaveDifferentGantrys()
        {
            var gantry = Place(GantryZone, "GantryRegistrar", "Merchant"); var registrar = Who(gantry, "GantryRegistrar");
            Assert.IsNull(ConcernConversation.Accept(registrar, player, "gantry.manifest"));
            ReadPlaced(gantry, "gantry-manifest");
            var manifest = CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Active
                .Single(e => e.QuestId == ConcernRegistry.QuestIdFor("gantry.manifest"));
            StringAssert.Contains("back six", manifest.CurrentObjectives.Single(o => o.ObjectiveId == "read").Text);
            Tick();
            Assert.Zero(Approach("gantry.manifest"), "Reading the exchange's evidence is not an endorsement.");
            Assert.False(Holds(GantryZone, "Gantry.ManifestEntered"));
            Assert.Zero(PlayerReputation.Get("TentRight"));
            Assert.Zero(PlayerReputation.Get("SaccharineConcord"));
            Take(registrar, Status(registrar, "gantry.manifest"), "Back six");
            Tick(); Assert.AreEqual(1, Approach("gantry.manifest"));
            Assert.True(Holds(GantryZone, "Gantry.ManifestEntered")); Assert.False(Holds(GantryZone, "Gantry.ShortCountSigned"));
            Assert.Greater(PlayerReputation.Get("TentRight"), 0); Assert.Less(PlayerReputation.Get("SaccharineConcord"), 0);
        }

        [Test] public void CountersigningTheShortCountWinsTheExchangeAndLowersPrices()
        {
            var gantry = Place(GantryZone, "GantryRegistrar", "Merchant"); var registrar = Who(gantry, "GantryRegistrar");
            // A quote is only ever asked for at a performance GetTradePerformance can
            // return, which tops out at 0.95. Above that the shared rule holds the
            // effective modifier at the performance, so a local rate under it cannot
            // reverse the spread — and a 1.0 fixture would read as no discount at all.
            double perf = TradeSystem.GetTradePerformance(player);
            var torch = factory.CreateEntity("LongSword"); int before = TradeSystem.GetBuyPrice(torch, perf, Who(gantry, "Merchant"));
            Assert.IsNull(ConcernConversation.Accept(registrar, player, "gantry.manifest"));
            ReadPlaced(gantry, "gantry-manifest");
            Tick();
            Take(registrar, Status(registrar, "gantry.manifest"), "Countersign");
            Tick(); Assert.AreEqual(2, Approach("gantry.manifest"));
            Assert.True(Holds(GantryZone, "Gantry.ShortCountSigned"));
            Assert.Less(TradeSystem.GetBuyPrice(torch, perf, Who(gantry, "Merchant")), before, "the exchange is grateful");
            Assert.Less(PlayerReputation.Get("TentRight"), 0, "the cloth remembers");
            StringAssert.Contains("short count", PlaceConsequences.LineFor("Overworld.8.16.0"), "Wellmeet has heard");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheManifestNeedsNoEndorsementToReadAndNoReadingToCountersign(bool signFirst)
        {
            const string id = "gantry.manifest";
            var gantry = Place(GantryZone, "GantryRegistrar");
            var registrar = Who(gantry, "GantryRegistrar");
            Assert.IsNull(ConcernConversation.Accept(registrar, player, id));
            var before = Status(registrar, id);
            Assert.False(before.Choices.Any(c => c.GetAction(ConcernConversation.OfferAction) == id + "|read"));
            Assert.AreEqual("no_offer", ConcernConversation.TakeOffer(registrar, player, id + "|read"));
            if (signFirst) Take(registrar, before, "Countersign");
            ReadPlaced(gantry, "gantry-manifest");
            Tick();
            Assert.AreEqual(signFirst ? 2 : 0, Approach(id));
            if (!signFirst)
            {
                Assert.IsNull(ConcernConversation.Refuse(registrar, player, id));
                Tick();
                Assert.Zero(Approach(id));
                Assert.False(ConversationActions.TryExecuteAll(Choice(before, "Countersign").Actions, registrar, player));
            }
        }

        [TestCase(true, "six", "No duty")]
        [TestCase(false, "five", "Duty assessed")]
        public void OneSignedCountSurvivesContinueAndMarksOnlyThePostedManifest(bool six, string count, string entry)
        {
            const string id = "gantry.manifest";
            var gantry = Place(GantryZone, "GantryRegistrar");
            var registrar = Who(gantry, "GantryRegistrar");
            Assert.IsNull(ConcernConversation.Accept(registrar, player, id));
            var page = Who(gantry, "GantryManifestCopy");
            var at = gantry.GetEntityCell(page);
            at.IsVisible = at.Explored = true;
            Assert.IsNull(ConcernWorld.Amendment(page));
            ReadPlaced(gantry, "gantry-manifest");
            var options = Status(registrar, id);
            var picked = Choice(options, six ? "Back six" : "Countersign");
            var stale = Choice(options, six ? "Countersign" : "Back six");
            Assert.AreEqual("", picked.Target);
            Assert.True(ConversationActions.TryExecuteAll(picked.Actions, registrar, player));
            Assert.That(ConversationManager.CurrentNode.Text, Does.Contain(count).IgnoreCase.And.Not.Contain("Payment"));
            Assert.IsNotNull(ConcernConversation.Report(registrar, player, id));

            var world = new Entity { ID = "manifest-test", BlueprintName = "World" };
            world.AddPart(storylets);
            world.AddPart(NarrativeStatePart.Current);
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(world, factory);
            StoryletPart.Current = storylets = loaded.GetPart<StoryletPart>();
            NarrativeStatePart.Current = loaded.GetPart<NarrativeStatePart>();
            foreach (var wait in new[] { false, true })
            {
                if (wait) Tick();
                Assert.False(ConversationActions.TryExecuteAll(stale.Actions, registrar, player));
                Assert.False(ConversationActions.TryExecuteAll(picked.Actions, registrar, player));
                Assert.IsNotNull(ConcernConversation.Refuse(registrar, player, id));
            }
            Assert.AreEqual(six ? 1 : 2, Approach(id));
            Assert.AreEqual(six, Holds(GantryZone, "Gantry.ManifestEntered"));
            Assert.AreEqual(!six, Holds(GantryZone, "Gantry.ShortCountSigned"));
            Assert.AreEqual(200, TradeSystem.GetDrams(player));
            Assert.IsNull(ConcernConversation.Report(registrar, player, id));
            Assert.IsNotNull(ConcernConversation.Report(registrar, player, id));
            Assert.AreEqual(210, TradeSystem.GetDrams(player));

            while (MessageLog.HasPendingAnnouncement) MessageLog.ConsumeAnnouncement();
            Assert.True(page.GetPart<ReadableDocumentPart>().TryRead(player, gantry));
            var text = MessageLog.ConsumeAnnouncement();
            Assert.That(text, Does.Contain(entry).And.Not.Contain("pending"));
            Assert.That(page.GetPart<ExaminablePart>().BuildWorldExamineLine(gantry, at, player), Does.Contain(entry));
            var copy = factory.CreateEntity("GantryManifestCopy");
            Assert.True(gantry.AddEntity(copy, at.X - 1, at.Y));
            Assert.IsNull(ConcernWorld.Amendment(copy));
        }

        [Test] public void TheGuestClothIsRehungOrTheBowlFilled()
        {
            var gantry = Place(GantryZone, "TentRightHost"); var host = Who(gantry, "TentRightHost");
            Assert.True(gantry.MoveEntity(player, 11, 10));
            foreach (var owner in new[] { player, host })
            {
                var cell = gantry.GetEntityCell(owner);
                cell.IsVisible = cell.Explored = true;
            }
            Assert.IsNull(ConcernConversation.Accept(host, player, "gantry.cloth"));
            Give("Starapple", 4);
            Assert.True(ConversationManager.StartConversation(host, player));
            Assert.IsNull(ConcernConversation.Open(host, player, "status|gantry.cloth"));
            ConversationManager.RefreshVisibleChoices();
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList()
                .FindIndex(choice => choice.Text.Contains("Hand over 4"))));
            Tick(); Assert.AreEqual(2, Approach("gantry.cloth"));
            Assert.True(Holds(GantryZone, "Gantry.GuestBowlFilled"));
            Assert.AreEqual(RepairStage.Fouled, PlaceSites.Site("Gantry", "GuestPole").Stage, "the cloth is still down: a different place");
        }

        // ════════════════ Sill's arc ════════════════

        private const string SillLanternConcern = "sill.lantern";

        private Zone PlaceSillWithLocalServices(params string[] residents)
        {
            var world = new OverworldZoneManager(factory, 64);
            world.SetTurnProvider(() => turn);
            var sill = Place(SillZone, residents);
            world.ReplaceLoadedState(new Dictionary<string, Zone> { { SillZone, sill } }, SillZone, null);
            world.SettlementManager.GetOrCreateSettlement(SillZone, new PointOfInterest(POIType.Village, "Sill", "Villagers", 1));
            return sill;
        }

        private void OpenSillLanternDialogue(Entity speaker, string conversation)
        {
            ConversationManager.EndConversation();
            ConversationLoader.LoadAll();
            speaker.GetPart<ConversationPart>().ConversationID = conversation;
            speaker.Properties["SettlementId"] = SillZone;
            Assert.True(ConversationManager.StartConversation(speaker, player));
        }

        private static void ChooseSillLanternDialogue(Func<ChoiceData, bool> predicate)
        {
            int index = ConversationManager.VisibleChoices.ToList().FindIndex(choice => predicate(choice));
            Assert.GreaterOrEqual(index, 0);
            Assert.True(ConversationManager.SelectChoice(index));
        }

        private static void AssertWardOilDirections(string text, bool includeMerchant = true)
        {
            Assert.That(text, Does.Match(@"(?i)\b(?:one|1)\s+(?:(?:portion|measure|flask|dose|unit)\s+of\s+)?ward[ -]oil\b"));
            Assert.That(text, Does.Match(@"(?i)\brecipe\b"));
            if (includeMerchant)
                Assert.That(text, Does.Match(@"(?i)\bmerchant\b"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SillLanternElderExplainsTheOilOnFirstAndRepeatVisits(bool alreadyGiven)
        {
            var sill = PlaceSillWithLocalServices("Elder");
            var elder = Who(sill, "Elder");
            OpenSillLanternDialogue(elder, "Elder_Well_1");
            ChooseSillLanternDialogue(choice => choice.Target == "LanternHint");
            if (!alreadyGiven)
            {
                AssertWardOilDirections(ConversationManager.CurrentText);
                Assert.That(ConversationManager.CurrentText, Does.Match(@"(?i)\bkindle\b"));
                return;
            }
            ChooseSillLanternDialogue(choice => choice.GetAction("GiveItem") == "LanternOilRecipe");
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "LanternOilRecipe"));
            Assert.False(ConversationManager.VisibleChoices.Any(choice => choice.Target == "LanternHint"));
            ChooseSillLanternDialogue(choice => choice.Target == "AlreadyGaveLanternRecipe");
            AssertWardOilDirections(ConversationManager.CurrentText);
        }

        [Test]
        public void SillLanternWardenExplainsTheOilBeforeThePlayerHasIt()
        {
            var sill = Place(SillZone, "Warden");
            OpenSillLanternDialogue(Who(sill, "Warden"), "Warden_Lantern_1");
            Assert.False(ConversationManager.VisibleChoices.Any(choice => choice.Target == "LanternReforge"));
            ChooseSillLanternDialogue(choice => choice.Target == "LanternTrouble");
            AssertWardOilDirections(ConversationManager.CurrentText);
            Assert.That(ConversationManager.CurrentText, Does.Match(@"(?i)\belder\b"));
        }

        [TestCase(RepairStage.Fouled, true)]
        [TestCase(RepairStage.TemporarilyPurified, true)]
        [TestCase(RepairStage.StableRepair, false)]
        [TestCase(RepairStage.ImprovedWithCaretaker, false)]
        public void SillWardenOffersOilOnlyWhileItCanHelp(RepairStage stage, bool canReforge)
        {
            var sill = PlaceSillWithLocalServices("Warden");
            Give("LanternOilRecipe", 1);
            Give("WardOil", 1);
            PlaceSites.Site("Sill", "VillageLantern").Stage = stage;
            OpenSillLanternDialogue(Who(sill, "Warden"), "Warden_Lantern_1");
            Assert.That(ConversationManager.VisibleChoices.Any(c => c.Target == "LanternReforge"), Is.EqualTo(canReforge));
            if (stage != RepairStage.Fouled)
                Assert.That(ConversationManager.CurrentText, Does.Not.Contain("lantern is out"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SillLanternConcernExplainsTheChoiceBeforeAndAfterAcceptance(bool accepted)
        {
            var sill = Place(SillZone, "Warden");
            var warden = Who(sill, "Warden");
            warden.Properties["SettlementId"] = SillZone;
            if (accepted) Assert.IsNull(ConcernConversation.Accept(warden, player, SillLanternConcern));
            var node = accepted ? Status(warden, SillLanternConcern)
                : ConcernConversation.BuildNode("pitch|" + SillLanternConcern, warden, player);
            AssertWardOilDirections(node.Text, includeMerchant: !accepted);
            if (!accepted) Assert.That(node.Text, Does.Match(@"(?i)\belder\b"));
        }

        [TestCase(SillZone, SillLanternConcern)]
        [TestCase(SlipZone, SlipEast)]
        public void TheLocalWatchStillIssuesItsJobInTheGeneratedTown(string zoneId, string job)
        {
            var manager = new OverworldZoneManager(factory, 64);
            manager.SetTurnProvider(() => turn);
            var town = manager.GetZone(zoneId);
            var resident = town.GetAllEntities().Single(e => e.BlueprintName == "Warden"
                && e.GetProperty("SettlementId") == zoneId && !e.HasPart<HouseDramaPart>());
            var seat = town.Cells.Cast<Cell>().First(c => !c.BlocksMovement());
            Assert.True(town.AddEntity(player, seat.X, seat.Y));
            Assert.AreEqual(QuestCueState.Available, ConcernConversation.CueFor(resident, town, player));
            Assert.IsNotNull(ConcernConversation.BuildNode("pitch|" + job, resident, player));
            Assert.IsNull(ConcernConversation.Accept(resident, player, job));
            Assert.AreEqual(QuestCueState.Active, ConcernConversation.CueFor(resident, town, player));
        }

        [TestCase(SillZone, SillLanternConcern)]
        [TestCase(SlipZone, SlipEast)]
        public void AGuardFromAMerchantCampDoesNotAcquireTheVillagesOffice(string place, string job)
        {
            var camp = new Zone("Overworld.8.12.0");
            Assert.True(new CaveBuilder().BuildZone(camp, factory, new System.Random(7)));
            new LandmarkBuilder(BiomeType.Cave, 1, new List<StructureStamp> { StampCatalog.MerchantCamp(BiomeType.Cave) })
                .BuildZone(camp, factory, new System.Random(7));
            var guard = Who(camp, "Warden");
            var town = Place(place, "Warden");
            var resident = Who(town, "Warden");
            resident.Properties["SettlementId"] = place;
            Assert.True(guard.GetPart<BrainPart>().SetPartyLeader(player));
            Assert.True(camp.TryTransferEntityTo(guard, town, 11, 10));
            var stock = guard.GetPart<TraderPart>();
            Assert.NotNull(stock);
            var purse = TradeSystem.GetDrams(player);
            foreach (bool recruited in new[] { true, false })
            {
                if (!recruited) Assert.True(guard.GetPart<BrainPart>().SetPartyLeader(null));
                Assert.AreEqual(QuestCueState.None, ConcernConversation.CueFor(guard, town, player));
                Assert.IsNull(ConcernConversation.BuildNode("pitch|" + job, guard, player));
                Assert.AreEqual("wrong_giver", ConcernConversation.Accept(guard, player, job));
                Assert.AreEqual("wrong_giver", ConcernConversation.Refuse(guard, player, job));
                Assert.IsNull(storylets.GetClosure(ConcernRegistry.QuestIdFor(job)));
            }
            ConversationLoader.LoadAll();
            Assert.True(ConversationManager.StartConversation(guard, player));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Actions?.Any(a => a.Key == "StartTrade") == true));
            ConversationManager.EndConversation();
            Assert.AreEqual(QuestCueState.Available, ConcernConversation.CueFor(resident, town, player));
            Assert.IsNull(ConcernConversation.Accept(resident, player, job));
            Assert.AreEqual(QuestCueState.Active, ConcernConversation.CueFor(resident, town, player));
            Assert.AreEqual(QuestCueState.None, ConcernConversation.CueFor(guard, town, player));
            Assert.IsNull(Status(guard, job));
            if (place == SillZone)
                Assert.AreEqual("wrong_giver", ConcernConversation.TakeOffer(guard, player, job + "|contract"));
            Assert.AreEqual("wrong_giver", ConcernConversation.Report(guard, player, job));
            Assert.AreEqual(purse, TradeSystem.GetDrams(player));
            Assert.AreSame(stock, guard.GetPart<TraderPart>());
            Assert.IsTrue(storylets.IsQuestActive(ConcernRegistry.QuestIdFor(job)));
        }

        [Test]
        public void ALocalWardenCanFinishAWatchLanternAcceptedFromAVisitorInAnOldSave()
        {
            var town = PlaceSillWithLocalServices("Warden", "Warden");
            var visitor = Who(town, "Warden");
            visitor.Properties.Remove("SettlementId");
            var local = town.GetAllEntities().Single(e => e.BlueprintName == "Warden" && e != visitor);
            local.Properties["SettlementId"] = SillZone;
            Assert.IsNull(ConcernConversation.Accept(local, player, SillLanternConcern));
            var id = ConcernRegistry.QuestIdFor(SillLanternConcern);
            storylets.SetGiver(id, visitor, town);
            Give("WardOil", 1);
            Give("LanternOilRecipe", 1);
            var purse = TradeSystem.GetDrams(player);
            Assert.IsNull(Status(visitor, SillLanternConcern));
            Assert.IsNotNull(Status(local, SillLanternConcern));
            OpenSillLanternDialogue(local, "Warden_Lantern_1");
            ChooseSillLanternDialogue(choice => choice.Target == "LanternReforge");
            ChooseSillLanternDialogue(choice => choice.GetAction("ResolveSettlementSite") == "VillageLantern:LanternReforge");
            Tick();
            Assert.AreEqual("wrong_giver", ConcernConversation.Report(visitor, player, SillLanternConcern));
            Assert.IsNull(ConcernConversation.Report(local, player, SillLanternConcern));
            Assert.AreEqual(ClosureState.Closed, storylets.GetClosure(id).State);
            Assert.AreEqual(purse + 10, TradeSystem.GetDrams(player));
            Assert.AreEqual("not_reportable", ConcernConversation.Report(local, player, SillLanternConcern));
            Assert.AreEqual(purse + 10, TradeSystem.GetDrams(player));
        }

        [TestCase(SillZone, SillLanternConcern)]
        [TestCase(SlipZone, SlipEast)]
        public void OnlyALivingHolderOfThePostKeepsOldWorkOpen(string place, string job)
        {
            var previous = SettlementRuntime.ActiveZone;
            try
            {
                var world = new OverworldZoneManager(factory, 64);
                var town = Place(place, "Warden", "Warden", "Warden");
                world.ReplaceLoadedState(new Dictionary<string, Zone> { { place, town } }, place, null);
                SettlementRuntime.ActiveZone = town;
                var guards = town.GetAllEntities().Where(e => e.BlueprintName == "Warden").ToList();
                var visitor = guards[0];
                visitor.Properties.Remove("SettlementId");
                var local = guards[1];
                local.Properties["SettlementId"] = place;
                var other = guards[2];
                other.Properties["SettlementId"] = place == SillZone ? SlipZone : SillZone;

                Assert.IsNull(ConcernConversation.Accept(local, player, job));
                string id = ConcernRegistry.QuestIdFor(job);
                storylets.SetGiver(id, visitor, town);
                var entry = storylets.GetClosure(id);
                entry.GiverName = "Visitor";
                Assert.True(town.RemoveEntity(visitor));
                Assert.That(storylets.Describe(entry), Does.Contain("warden").And.Not.Contain("Visitor"));
                Assert.False(storylets.IsLost(entry), "a local can still complete this job");
                Assert.AreEqual(0, storylets.RenounceLost(player));

                var away = Place("Overworld.12.12.0");
                world.SetActiveZone(away);
                SettlementRuntime.ActiveZone = away;
                Assert.True(town.TryTransferEntityTo(local, away, 11, 10));
                Assert.False(storylets.IsLost(entry), "the local can return");
                Assert.AreEqual(0, QuestLogStateBuilder.Build(storylets).LostCount);
                Assert.True(town.AddEntity(visitor, 10, 10));
                Assert.True(away.RemoveEntity(local));
                Assert.True(storylets.IsLost(entry), "only a visitor and a different town's warden remain");
                Assert.AreEqual(1, QuestLogStateBuilder.Build(storylets).LostCount);
                Assert.That(storylets.Describe(entry), Does.Contain("warden").And.Not.Contain("Visitor"));
                other.Properties["SettlementId"] = place;
                Assert.False(storylets.IsLost(entry), "a new holder can take over");
                other.SetStatValue("Hitpoints", 0);
                Assert.True(storylets.IsLost(entry), "the replacement died");
                Assert.AreEqual(1, storylets.RenounceLost(player));
                Assert.AreEqual(0, storylets.RenounceLost(player));
                Assert.AreEqual(ClosureState.Refused, entry.State);
                Assert.AreEqual(visitor.ID, entry.GiverId, "keep the history intact");
            }
            finally { SettlementRuntime.ActiveZone = previous; }
        }

        [Test]
        public void TheLanternTravelsInTheJournalButCanOnlyBeRepairedAtHome()
        {
            var previous = SettlementRuntime.ActiveZone;
            try
            {
                var sill = PlaceSillWithLocalServices("Warden");
                var manager = WorldLocationContext.For(sill);
                SettlementRuntime.ActiveZone = sill;
                var warden = Who(sill, "Warden");
                warden.Properties["SettlementId"] = SillZone;
                Assert.IsNull(ConcernConversation.Accept(warden, player, SillLanternConcern));
                var act = storylets.GetClosure(ConcernRegistry.QuestIdFor(SillLanternConcern));
                Assert.AreEqual(warden.ID, act.GiverId);
                Give("WardOil", 1);
                Give("LanternOilRecipe", 1);

                var away = Place("Overworld.12.12.0");
                manager.SetActiveZone(away);
                SettlementRuntime.ActiveZone = away;
                Assert.True(sill.TryTransferEntityTo(warden, away, 11, 10));
                Assert.IsNull(Status(warden, SillLanternConcern));
                OpenSillLanternDialogue(warden, "Warden_Lantern_1");
                Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "LanternReforge"));
                ConversationManager.EndConversation();
                Assert.AreEqual("wrong_giver", ConcernConversation.Report(warden, player, SillLanternConcern));
                Assert.AreEqual(0, QuestLogStateBuilder.Build(storylets).LostCount);
                Assert.AreEqual(0, storylets.RenounceLost(player));
                Assert.AreEqual(1, ConcernItems.CountCarried(player, "WardOil"));

                MoveTo(sill);
                manager.SetActiveZone(sill);
                SettlementRuntime.ActiveZone = sill;
                Assert.True(away.TryTransferEntityTo(warden, sill, 11, 10));
                Assert.IsNotNull(Status(warden, SillLanternConcern));
                OpenSillLanternDialogue(warden, "Warden_Lantern_1");
                ChooseSillLanternDialogue(choice => choice.Target == "LanternReforge");
                ChooseSillLanternDialogue(choice => choice.GetAction("ResolveSettlementSite") == "VillageLantern:LanternReforge");
                Assert.AreEqual(0, ConcernItems.CountCarried(player, "WardOil"));
                Assert.AreEqual(1, ConcernItems.CountCarried(player, "LanternOilRecipe"));
                Assert.AreEqual(RepairStage.StableRepair, PlaceSites.Site("Sill", "VillageLantern").Stage);
                Tick();
                Assert.IsNull(ConcernConversation.Report(warden, player, SillLanternConcern));
                Assert.AreEqual(ClosureState.Closed, act.State);
            }
            finally { SettlementRuntime.ActiveZone = previous; }
        }

        [Test]
        public void SillLanternUsesTheVillageMerchantsOneWardOilAndKeepsTheEldersRecipe()
        {
            var sill = PlaceSillWithLocalServices();
            var population = new VillagePopulationBuilder(
                new PointOfInterest(POIType.Village, "Sill", "Villagers", 1), SettlementManager.Current);
            Assert.True(population.BuildZone(sill, factory, new System.Random(64)));
            var elder = Who(sill, "Elder");
            var warden = Who(sill, "Warden");
            Assert.IsNull(ConcernConversation.Accept(warden, player, SillLanternConcern));
            OpenSillLanternDialogue(elder, "Elder_Well_1");
            ChooseSillLanternDialogue(choice => choice.Target == "LanternHint");
            ChooseSillLanternDialogue(choice => choice.GetAction("GiveItem") == "LanternOilRecipe");
            var inventory = player.GetPart<InventoryPart>();
            var recipe = inventory.Objects.Single(item => item.BlueprintName == "LanternOilRecipe");
            var merchant = Who(sill, "Merchant");
            var oil = TradeSystem.GetTraderStock(merchant).Single(item => item.BlueprintName == "WardOil");
            int price = TradeSystem.GetBuyPrice(oil, TradeSystem.GetTradePerformance(player), merchant);
            int purse = TradeSystem.GetDrams(player);
            Assert.Positive(price);
            Assert.True(TradeSystem.BuyFromTrader(player, merchant, oil, out var reason), reason);
            Assert.AreEqual(purse - price, TradeSystem.GetDrams(player));
            Assert.AreEqual(1, ConcernItems.CountCarried(player, "WardOil"));
            CollectionAssert.Contains(inventory.Objects, oil);

            OpenSillLanternDialogue(warden, "Warden_Lantern_1");
            ChooseSillLanternDialogue(choice => choice.Target == "LanternReforge");
            ChooseSillLanternDialogue(choice => choice.GetAction("ResolveSettlementSite") == "VillageLantern:LanternReforge");
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "WardOil"));
            CollectionAssert.Contains(inventory.Objects, recipe);
            Assert.AreEqual(RepairMethodId.LanternReforge, PlaceSites.Site("Sill", "VillageLantern").ResolvedByMethod);
            Assert.AreEqual(RepairStage.StableRepair, PlaceSites.Site("Sill", "VillageLantern").Stage);
            Tick();
            Assert.AreEqual(1, Approach(SillLanternConcern));
        }

        [Test]
        public void SillLanternKindleAndContractRemainSeparateFromWardOil()
        {
            var sill = Place(SillZone, "Warden");
            var warden = Who(sill, "Warden");
            warden.Properties["SettlementId"] = SillZone;
            Assert.IsNull(ConcernConversation.Accept(warden, player, SillLanternConcern));
            player.Properties["KnowsKindleRite"] = "true";
            OpenSillLanternDialogue(warden, "Warden_Lantern_1");
            ChooseSillLanternDialogue(choice => choice.Target == "KindleRite");
            ChooseSillLanternDialogue(choice => choice.GetAction("ResolveSettlementSite") == "VillageLantern:KindleRite");
            var site = PlaceSites.Site("Sill", "VillageLantern");
            Assert.AreEqual(RepairStage.TemporarilyPurified, site.Stage);
            Assert.AreEqual(turn + SettlementRepairDefinitions.KindleRelapseTurns, site.RelapseAtTurn);
            Tick();
            Assert.AreEqual(0, Approach(SillLanternConcern));
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "WardOil"));
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "LanternOilRecipe"));
            var authoredContract = ConcernRegistry.Get(SillLanternConcern).Approaches
                .Single(approach => approach.Id == "contract").Offer
                .Single(action => action.Key == "ContractPlaceRepair");
            Assert.AreEqual("Sill:VillageLantern:40", authoredContract.Value);
            var contract = Status(warden, SillLanternConcern).Choices.Single(choice =>
                choice.GetAction(ConcernConversation.OfferAction) == SillLanternConcern + "|contract");
            int purse = TradeSystem.GetDrams(player);
            Assert.True(ConversationActions.TryExecuteAll(contract.Actions, warden, player));
            Assert.AreEqual(purse - 40, TradeSystem.GetDrams(player));
            Assert.AreEqual(RepairStage.StableRepair, site.Stage);
            Assert.AreEqual(RepairMethodId.Contracted, site.ResolvedByMethod);
            Tick();
            Assert.AreEqual(2, Approach(SillLanternConcern));
        }

        private const string WardOilRecipeId = "make_ward_oil";

        private void WithWardOilCatalogue(Action test)
        {
            var oldForge = ForgePart.Factory;
            var oldStill = AlchemyStillPart.Factory;
            var oldHarvest = HarvestablePart.Factory;
            try
            {
                ForgePart.Factory = AlchemyStillPart.Factory = HarvestablePart.Factory = factory;
                MaterialProcessRegistry.ResetForTests();
                MaterialProcessRegistry.LoadDefaults();
                test();
            }
            finally
            {
                ForgePart.Factory = oldForge;
                AlchemyStillPart.Factory = oldStill;
                HarvestablePart.Factory = oldHarvest;
                MaterialProcessRegistry.ResetForTests();
            }
        }

        private (Zone zone, Entity still) SillWardOilStill(string blueprint = "AlchemyStill")
        {
            var zone = Place(SillZone, blueprint);
            var still = Who(zone, blueprint);
            Assert.True(zone.MoveEntity(still, 11, 10));
            zone.GetCell(11, 10).IsVisible = zone.GetCell(11, 10).Explored = true;
            return (zone, still);
        }

        private static Entity LegacyWardOilOwner(Entity item, Part laterPart)
        {
            if (laterPart != null) Assert.True(item.RemovePart(laterPart));
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(item, factory);
            Assert.AreEqual(item.ID, loaded.ID);
            return loaded;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SillWardOilPaperTeachesOnlyItsBatchAndTheStillSpendsExactlyOneOfEachInput(bool legacy)
        {
            WithWardOilCatalogue(() =>
            {
                var (zone, still) = SillWardOilStill();
                var inventory = player.GetPart<InventoryPart>();
                var paper = factory.CreateEntity("LanternOilRecipe");
                var oil = factory.CreateEntity("LampOil");
                oil.GetPart<StackerPart>().StackCount = 2;
                if (legacy)
                {
                    paper = LegacyWardOilOwner(paper, paper.GetPart<RecipeBookPart>());
                    oil = LegacyWardOilOwner(oil, oil.GetPart<MaterialProcessInputPart>());
                }
                Assert.True(inventory.AddObject(paper));
                Assert.True(inventory.AddObject(oil));
                Give("FireMoss", 2);
                Give("PaleSalt", 2);

                var read = InventorySystem.GetActions(player, paper)
                    .SingleOrDefault(row => row.Name == RecipeBookPart.ReadCommand && !row.IsDisabled);
                Assert.NotNull(read, "the physical lantern paper teaches the ward oil process");
                Assert.True(InventorySystem.PerformAction(player, paper, read.Command, zone));
                var knowledge = player.GetPart<RecipeKnowledgePart>();
                Assert.False(knowledge.KnowsAll);
                CollectionAssert.AreEqual(new[] { WardOilRecipeId }, knowledge.KnownIds);
                CollectionAssert.Contains(inventory.Objects, paper);

                var work = InventorySystem.GetActions(player, oil)
                    .Single(row => row.RecipeId == WardOilRecipeId && !row.IsDisabled);
                Assert.AreEqual(PackRecipeCategory.AlchemySupplies, work.RecipeCategory);
                Assert.That(work.Command, Does.Contain("|" + still.ID + "|"));
                Assert.That(work.Display + " " + work.Hint, Does.Contain("ward oil").IgnoreCase);
                if (legacy)
                {
                    var worldWork = WorldInteractionSystem.GatherCellActions(still, zone.GetEntityCell(still), player)
                        .Single(row => row.RecipeId == WardOilRecipeId && !row.IsDisabled);
                    Assert.AreSame(oil, worldWork.Via);
                    Assert.AreEqual(work.Command, worldWork.Command);
                    work = worldWork;
                }
                Assert.True(InventorySystem.PerformAction(player, work.Via ?? oil, work.Command, zone));
                Assert.AreEqual(1, ConcernItems.CountCarried(player, "WardOil"));
                Assert.AreEqual(1, ConcernItems.CountCarried(player, "LampOil"));
                Assert.AreEqual(1, oil.GetPart<StackerPart>().StackCount);
                CollectionAssert.Contains(inventory.Objects, oil);
                Assert.AreEqual(1, ConcernItems.CountCarried(player, "FireMoss"));
                Assert.AreEqual(1, ConcernItems.CountCarried(player, "PaleSalt"));
                CollectionAssert.Contains(inventory.Objects, paper);
            });
        }

        [TestCase("FireMoss")]
        [TestCase("PaleSalt")]
        [TestCase("still")]
        [TestCase("loose still")]
        [TestCase("late")]
        public void SillWardOilRefusesStaleWorkWithoutLosingTheRemainingInputs(string interruption)
        {
            WithWardOilCatalogue(() =>
            {
                var (zone, still) = SillWardOilStill();
                Give("LampOil", 1);
                Give("FireMoss", 1);
                Give("PaleSalt", 1);
                var inventory = player.GetPart<InventoryPart>();
                var oil = inventory.Objects.Single(item => item.BlueprintName == "LampOil");
                var order = InventorySystem.GetActions(player, oil)
                    .SingleOrDefault(row => row.RecipeId == WardOilRecipeId && !row.IsDisabled);
                Assert.NotNull(order, "the prepared traveler originally had a valid still quote");
                var observer = new AfterWardOilWork { Interrupt = () => Assert.True(zone.RemoveEntity(still)) };
                if (interruption == "late") player.AddPart(observer);
                else if (interruption == "still") Assert.True(zone.RemoveEntity(still));
                else if (interruption == "loose still") still.AddPart(new InstallablePart { State = InstallablePart.Loose });
                else Assert.True(inventory.RemoveObject(inventory.Objects.Single(item => item.BlueprintName == interruption)));
                var remaining = inventory.Objects.ToArray();

                Assert.False(InventorySystem.PerformAction(player, oil, order.Command, zone));
                CollectionAssert.AreEquivalent(remaining, inventory.Objects);
                Assert.AreEqual(0, ConcernItems.CountCarried(player, "WardOil"));
                Assert.False(InventorySystem.GetActions(player, oil).Any(row => row.RecipeId == WardOilRecipeId && !row.IsDisabled));
                if (interruption == "late") Assert.True(observer.Ran, "the actual action had reached the late observer");
            });
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SillWardOilMenuPlacesOneBoundRecipeBesideBrewing(bool portable)
        {
            WithWardOilCatalogue(() =>
            {
                var (zone, still) = SillWardOilStill(portable ? "CampStill" : "AlchemyStill");
                if (portable)
                {
                    still.AddPart(new InstallablePart { Mode = InstallablePart.Portable, State = InstallablePart.Installed });
                    still.AddPart(new InstallationMarkerPart { Origin = HeldFixtureActions.PlayerOrigin });
                    still.GetPart<PhysicsPart>().Takeable = false;
                }
                Give("LampOil", 1);
                Give("FireMoss", 1);
                Give("PaleSalt", 1);
                var inventory = player.GetPart<InventoryPart>();
                var oil = inventory.Objects.Single(item => item.BlueprintName == "LampOil");
                var fireMoss = inventory.Objects.Single(item => item.BlueprintName == "FireMoss");
                var tile = zone.GetEntityCell(still);
                Entity second = null;
                if (!portable)
                {
                    second = factory.CreateEntity("AlchemyStill");
                    Assert.True(zone.AddEntity(second, tile.X, tile.Y));
                }
                var quote = InventorySystem.GetActions(player, oil)
                    .Single(row => row.RecipeId == WardOilRecipeId && !row.IsDisabled);
                if (second != null && quote.Command.Split('|')[2] == second.ID)
                    (still, second) = (second, still);

                var rows = WorldMenuLayout.Target(still, tile, player);
                var work = rows.Single(row => row.RecipeId == WardOilRecipeId && !row.IsDisabled);
                Assert.AreSame(oil, work.Via);
                Assert.AreEqual(quote.Command, work.Command);
                Assert.That(work.Command, Does.Contain("|" + still.ID + "|"));
                int brew = portable
                    ? rows.FindIndex(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == WorldMenuLayout.Brew)
                    : rows.FindLastIndex(row => row.Name is "Brew" or "BrewBatch");
                Assert.GreaterOrEqual(brew, 0);
                Assert.AreEqual(brew + 1, rows.IndexOf(work));

                string toggle = CraftingMarkPart.ToggleCommandPrefix + fireMoss.ID;
                if (portable)
                {
                    Assert.True(WorldMenuLayout.Children(tile, player, WorldMenuLayout.Brew, still, pile: false)
                        .Any(row => row.Command == toggle));
                    Assert.False(WorldMenuLayout.Children(tile, player, WorldMenuLayout.Carried, still, pile: false)
                        .Any(row => row.RecipeId == WardOilRecipeId));
                }
                else
                {
                    Assert.Greater(rows.FindIndex(row => row.Command == toggle), rows.IndexOf(work));
                    Assert.False(WorldMenuLayout.Target(second, tile, player)
                        .Any(row => row.RecipeId == WardOilRecipeId));
                    Assert.True(zone.RemoveEntity(second));
                }

                var chest = factory.CreateEntity("Chest");
                Assert.True(zone.AddEntity(chest, 10, 11));
                var chestCell = zone.GetEntityCell(chest);
                chestCell.IsVisible = chestCell.Explored = true;
                var chestRows = WorldMenuLayout.Target(chest, chestCell, player);
                Assert.True(chestRows.Any(row => row.Command == "OpenContainer"));
                Assert.False(chestRows.Any(row => row.RecipeId == WardOilRecipeId));

                still.GetPart<RenderPart>().Visible = false;
                Assert.False(WorldMenuLayout.Target(still, tile, player)
                    .Any(row => row.RecipeId == WardOilRecipeId && !row.IsDisabled));
                Assert.AreEqual(1, ConcernItems.CountCarried(player, "LampOil"));
                Assert.AreEqual(0, ConcernItems.CountCarried(player, "WardOil"));
            });
        }

        private sealed class AfterWardOilWork : Part
        {
            internal Action Interrupt;
            internal bool Ran;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command")?.StartsWith(
                    "MaterialProcess|" + WardOilRecipeId + "|", StringComparison.Ordinal) == true)
                {
                    Ran = true;
                    Interrupt();
                }
                return true;
            }
        }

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

        [Test]
        public void BridgeOfferAnswersTheEldersQuestionAboutTheBend()
        {
            var sill = Place(SillZone, "Elder");
            var elder = Who(sill, "Elder");
            storylets.StartQuest(new QuestState { QuestId = ConcernRegistry.QuestIdFor("sill.well") });
            Assert.True(storylets.CompleteQuest(ConcernRegistry.QuestIdFor("sill.well")));
            Assert.True(sill.MoveEntity(player, 11, 10));
            foreach (var actor in new[] { player, elder })
                sill.GetEntityCell(actor).IsVisible = sill.GetEntityCell(actor).Explored = true;
            Assert.True(ConversationManager.StartConversation(elder, player));
            int bridge = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Text.Contains("bridge"));
            Assert.GreaterOrEqual(bridge, 0);
            Assert.True(ConversationManager.SelectChoice(bridge));
            var offer = ConversationManager.CurrentNode.Text;
            Assert.That(offer, Does.Contain("grandmother").And.Contain("letter").And.Contain("roll").And.Contain("30 drams"));
            ConversationManager.EndConversation();
        }

        [TestCase("deliver")]
        [TestCase("report")]
        [TestCase("pay")]
        public void CrossingSillWithoutReportingKeepsTheLetterLive(string choice)
        {
            const string id = "sill.tithe", key = id + "|letter";
            var sill = Place(SillZone, "Elder");
            var elder = Who(sill, "Elder");
            storylets.StartQuest(new QuestState { QuestId = ConcernRegistry.QuestIdFor("sill.well") });
            Assert.True(storylets.CompleteQuest(ConcernRegistry.QuestIdFor("sill.well")));
            Assert.IsNull(ConcernConversation.Accept(elder, player, id));
            Assert.IsNull(ConcernConversation.IssueCargo(elder, player, key));
            var letter = ConcernItems.FindCargo(player, "SealedLetter", key);
            Assert.NotNull(letter);
            var gantry = Place(GantryZone, "GantryRegistrar");
            ConcernWorld.OnZoneEntered(player, gantry);
            ReadPlaced(gantry, "gantry-tithe");
            Tick();
            MoveTo(sill);
            Assert.True(sill.MoveEntity(player, 11, 10));
            Tick();
            Assert.Zero(Approach(id));
            Assert.False(Holds(SillZone, "Sill.TitheRefused"));
            var row = CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Active
                .Single(e => e.QuestId == ConcernRegistry.QuestIdFor(id)).CurrentObjectives.Single(o => o.ObjectiveId == "roll");
            StringAssert.Contains("what you read", row.Text);
            Assert.NotNull(Choice(Status(elder, id), "report what I read"));
            var preview = ConcernConversation.BuildNode("report|" + id, elder, player);
            StringAssert.Contains("ends the delivery", preview.Text);
            Assert.Zero(Approach(id));
            var registrar = Who(gantry, "GantryRegistrar");
            var bystander = factory.CreateEntity("Elder");
            Assert.True(sill.AddEntity(bystander, 11, 11));
            Assert.AreEqual("wrong_giver", ConcernConversation.Report(bystander, player, id));
            Assert.Zero(Approach(id));
            if (choice == "pay")
            {
                Take(elder, Status(elder, id), "Pay the bridge money");
                Assert.NotNull(ConcernConversation.Report(elder, player, id), "a stale reading cannot replace the payment");
                Tick();
                Assert.IsNull(ConcernConversation.Report(elder, player, id));
                Assert.AreEqual(3, Approach(id));
                Assert.True(Holds(SillZone, "Sill.TithePaid"));
                Assert.False(Holds(SillZone, "Sill.TitheRefused"));
                Assert.False(Holds(SillZone, "Sill.TitheStruck"));
                Assert.AreSame(letter, ConcernItems.FindCargo(player, "SealedLetter", key));
            }
            else if (choice == "deliver")
            {
                MoveTo(gantry);
                Assert.True(gantry.MoveEntity(player, 11, 10));
                Assert.IsNull(ConcernConversation.DeliverCargo(registrar, player, key));
                Tick();
                Assert.AreEqual(1, Approach(id));
                Assert.True(Holds(SillZone, "Sill.TitheStruck"));
                Assert.IsNull(ConcernItems.FindCargo(player, "SealedLetter", key));
            }
            else
            {
                Assert.IsNull(ConcernConversation.Report(elder, player, id));
                Assert.AreEqual(2, Approach(id));
                Assert.True(Holds(SillZone, "Sill.TitheRefused"));
                Assert.NotNull(ConcernConversation.Report(elder, player, id));
                MoveTo(gantry);
                Assert.True(gantry.MoveEntity(player, 11, 10));
                Assert.NotNull(ConcernConversation.DeliverCargo(registrar, player, key));
                Assert.AreSame(letter, ConcernItems.FindCargo(player, "SealedLetter", key));
                Assert.False(Holds(SillZone, "Sill.TitheStruck"));
            }
        }

        [Test]
        public void BridgeMoneyReadingTheRollDoesNotSpeakForSill()
        {
            const string id = "sill.tithe";
            var sill = Place(SillZone, "Elder");
            var elder = Who(sill, "Elder");
            storylets.StartQuest(new QuestState { QuestId = ConcernRegistry.QuestIdFor("sill.well") });
            Assert.True(storylets.CompleteQuest(ConcernRegistry.QuestIdFor("sill.well")));
            Assert.IsNull(ConcernConversation.Accept(elder, player, id));

            var gantry = Place(GantryZone, "GantryRegistrar");
            ConcernWorld.OnZoneEntered(player, gantry);
            var roll = Who(gantry, "GantryTitheRoll");
            var at = gantry.GetEntityPosition(roll);
            Assert.True(gantry.MoveEntity(player, at.x - 1, at.y));
            Assert.True(roll.GetPart<ReadableDocumentPart>().TryRead(player, gantry));
            Tick();
            Assert.AreEqual(2, Approach(id));
            Assert.False(Holds(SillZone, "Sill.TitheRefused"), "The elder has not heard what the roll says.");

            MoveTo(sill);
            Assert.True(sill.MoveEntity(player, 11, 10));
            Assert.IsNull(ConcernConversation.Report(elder, player, id));
            Assert.True(Holds(SillZone, "Sill.TitheRefused"));
            Assert.False(Holds(SillZone, "Sill.TitheStruck"));
            Assert.False(Holds(SillZone, "Sill.TithePaid"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BridgeMoneyTheRegistrarsFifthHandStaysOnTheActualRoll(bool readFirst)
        {
            const string id = "sill.tithe", cargo = id + "|letter";
            var sill = Place(SillZone, "Elder");
            var elder = Who(sill, "Elder");
            storylets.StartQuest(new QuestState { QuestId = ConcernRegistry.QuestIdFor("sill.well") });
            Assert.True(storylets.CompleteQuest(ConcernRegistry.QuestIdFor("sill.well")));
            Assert.IsNull(ConcernConversation.Accept(elder, player, id));
            Assert.IsNull(ConcernConversation.IssueCargo(elder, player, cargo));

            var gantry = Place(GantryZone, "GantryRegistrar");
            ConcernWorld.OnZoneEntered(player, gantry);
            var roll = Who(gantry, "GantryTitheRoll");
            var at = gantry.GetEntityCell(roll);
            at.IsVisible = at.Explored = true;
            string Examine() => roll.GetPart<ExaminablePart>().BuildWorldExamineLine(gantry, at, player);
            string Read(Entity page)
            {
                while (MessageLog.HasPendingAnnouncement) MessageLog.ConsumeAnnouncement();
                Assert.True(page.GetPart<ReadableDocumentPart>().TryRead(player, gantry));
                return MessageLog.ConsumeAnnouncement();
            }
            Assert.True(gantry.MoveEntity(player, at.X - 1, at.Y));
            Assert.That(Examine(), Does.Not.Contain("fifth").IgnoreCase);
            if (readFirst)
            {
                Assert.That(Read(roll), Does.Contain("owing").IgnoreCase);
                Tick();
            }

            Assert.True(gantry.MoveEntity(player, 11, 10));
            var registrar = Who(gantry, "GantryRegistrar");
            foreach (var actor in new[] { player, registrar })
                gantry.GetEntityCell(actor).IsVisible = gantry.GetEntityCell(actor).Explored = true;
            Assert.True(ConversationManager.StartConversation(registrar, player));
            int deliver = ConversationManager.VisibleChoices.ToList().FindIndex(choice =>
                choice.GetAction(ConcernConversation.DeliverCargoAction) == cargo);
            Assert.GreaterOrEqual(deliver, 0, "Reading the roll should leave the elder's sealed letter deliverable.");
            Assert.True(ConversationManager.SelectChoice(deliver));
            ConversationManager.EndConversation();
            Assert.IsNull(ConcernItems.FindCargo(player, "SealedLetter", cargo));
            Tick();
            Assert.AreEqual(1, Approach(id));
            Assert.True(Holds(SillZone, "Sill.TitheStruck"));

            Assert.True(gantry.MoveEntity(player, at.X - 1, at.Y));
            string revised = Read(roll);
            Assert.That(revised, Does.Contain("fifth").IgnoreCase);
            Assert.That(revised, Does.Match(@"(?i)no tithe|nothing (?:owing|owed|due)|struck|no longer owe"));
            Assert.That(Examine(), Does.Contain("fifth").IgnoreCase);
            var copy = factory.CreateEntity("GantryTitheRoll");
            Assert.True(gantry.AddEntity(copy, at.X - 2, at.Y));
            Assert.That(Read(copy), Does.Not.Contain("fifth").IgnoreCase);
            MoveTo(sill);
            Assert.IsNull(ConcernConversation.Report(elder, player, id));
            Assert.False(Holds(SillZone, "Sill.TitheRefused"));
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
            var job = ConcernRegistry.Get("posy.composition");
            var pose = job.Approaches.Single(a => a.Id == "held");
            Assert.That(pose.Label, Does.Contain("moment"));
            Assert.That(pose.Objective, Does.Contain("outline"));
            Assert.IsNull(ConcernConversation.Accept(elder, player, job.Id));
            Take(elder, Status(elder, job.Id), "Stand where she places you while she traces");
            Tick(); Assert.AreEqual(2, Approach("posy.composition"));
            Assert.True(Holds(PosyZone, "Posy.YouWereHeld")); Assert.Greater(PlayerReputation.Get("BowerFolk"), 0);
            Assert.False(Holds(PosyZone, "Posy.CompositionSealed"));
            Assert.That(PlaceConsequences.LineFor(PosyZone, 0), Does.Contain("where you stood"));
            Assert.That(PlaceConsequences.LineFor(PosyZone, 1), Does.Contain("charcoal"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CopyDesksExplainWhenTheReportWinsAndWhereToLook(bool working)
        {
            var zone = Place(QuillZone, "Scribe");
            var scribe = Who(zone, "Scribe");
            if (working) Assert.IsNull(ConcernConversation.Accept(scribe, player, CopyDesks));
            var node = working ? Status(scribe, CopyDesks) : ConcernConversation.BuildNode("pitch|" + CopyDesks, scribe, player);
            Assert.That(node.Text, Does.Contain("next turn").And.Contain("middle of Quillhold")
                .And.Contain("First Account").And.Contain("stay dark"));
            Assert.That(node.Text, Does.Not.Contain("one flask"));
            if (!working) Assert.That(node.Text, Does.Contain("flasks").And.Contain("3 Ink (currency)"));
            Assert.That(ConcernRegistry.Get(CopyDesks).Approaches.Single(a => a.Id == "collate").Objective,
                Does.Contain("middle of Quillhold").And.Contain("Next turn"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CopyDesksCreditOnlyOneJobEvenWithAReadReportAndEnoughOil(bool payBeforeTurn)
        {
            var zone = Place(QuillZone, "Scribe");
            var scribe = Who(zone, "Scribe");
            Give("LampOil", 5);
            Assert.IsNull(ConcernConversation.Accept(scribe, player, CopyDesks));
            ReadPlaced(zone, "codex-13");
            Assert.Zero(Approach(CopyDesks));
            Assert.True(zone.MoveEntity(player, 11, 10));
            if (payBeforeTurn) Take(scribe, Status(scribe, CopyDesks), "Hand over 3");
            Tick();
            Assert.AreEqual(payBeforeTurn ? 1 : 2, Approach(CopyDesks));
            Assert.AreEqual(payBeforeTurn, Holds(QuillZone, "Quillhold.DesksLit"));
            Assert.AreEqual(!payBeforeTurn, Holds(QuillZone, "Quillhold.ReportCollated"));
            Assert.AreEqual(payBeforeTurn ? 2 : 5, ConcernItems.CountCarried(player, "LampOil"));
            var response = ConcernConversation.BuildNode("report|" + CopyDesks, scribe, player);
            Assert.That(response.Text, Does.Contain(payBeforeTurn ? "flame" : "knife"));
            int ink = RentalSystem.GetInk(player);
            Assert.IsNull(ConcernConversation.Report(scribe, player, CopyDesks));
            Assert.NotNull(ConcernConversation.Report(scribe, player, CopyDesks));
            Assert.AreEqual(ink + 3, RentalSystem.GetInk(player));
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

        private Entity SupplyFlask(string liquid, int volume, string blueprint = "LiquidFlask")
        {
            var flask = factory.CreateEntity(blueprint);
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

        private sealed class CopyDeskLiquidScope : IDisposable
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

        [Test] public void TallyExplainsTheSeparatePickupBeforeTheWalkToSill()
        {
            var elder = Who(Place(TallyZone, "Elder"), "Elder");
            var pitch = ConcernConversation.BuildNode("pitch|" + TallySeedAccount, elder, player);
            Assert.That(pitch.Text, Does.Contain("about the account again").And.Contain("notice in your pack")
                .And.Contain("25 drams").And.Contain("prices"));
            Take(elder, pitch, "I'll see to it");
            Assert.IsNull(SeedNotice());
            var rows = QuestLogStateBuilder.Build(storylets).Active
                .Single(e => e.QuestId == ConcernRegistry.QuestIdFor(TallySeedAccount)).CurrentObjectives;
            Assert.That(rows.Single(o => o.ObjectiveId == "notice").Text,
                Does.Contain("Collect the notice from Tally's elder").And.Contain("Sill's farmer"));
            Assert.That(rows.Single(o => o.ObjectiveId == "settle").Text, Does.Contain("25 drams"));
            var status = Status(elder, TallySeedAccount);
            Assert.That(status.Text, Does.Contain("notice in your pack").And.Contain("debt"));
            Take(elder, status, "I'll carry");
            var pickedUp = ConversationManager.CurrentNode;
            Assert.That(pickedUp.Choices.First().Target, Is.EqualTo("Start"), "Confirm after pickup should not pay or abandon.");
            Assert.True(pickedUp.Choices.Any(c => c.GetAction(ConcernConversation.OfferAction) == TallySeedPayment));
            string Goal() => QuestLogStateBuilder.Build(storylets).Active
                .Single(e => e.QuestId == ConcernRegistry.QuestIdFor(TallySeedAccount))
                .CurrentObjectives.Single(o => o.ObjectiveId == "notice").Text;
            Assert.That(Goal(), Does.Contain("sealed notice in your pack").And.Not.Contain("Collect"));
            Assert.That(Status(elder, TallySeedAccount).Text, Does.Contain(Goal()));
            Assert.NotNull(SeedNotice());
            Assert.False(Status(elder, TallySeedAccount).Choices.Any(c => c.GetAction(ConcernConversation.IssueCargoAction) == TallySeedNotice));
            Assert.True(player.GetPart<InventoryPart>().RemoveObject(SeedNotice()));
            Give("SealedLetter", 1);
            Assert.That(Goal(), Does.Contain("Collect the notice"), "An unrelated letter cannot stand in for the notice.");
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

        private const string TallySeedAccount = "tally.account";
        private const string TallySeedNotice = TallySeedAccount + "|notice";
        private const string TallySeedPayment = TallySeedAccount + "|settle";

        private Entity OpenTallySeedAccount()
        {
            var factor = Who(Place(TallyZone, "Elder"), "Elder");
            Assert.IsNull(ConcernConversation.Accept(factor, player, TallySeedAccount));
            return factor;
        }

        private ChoiceData TallyAccountChoice(Entity factor, string action, string value)
            => Status(factor, TallySeedAccount).Choices.Single(choice => choice.GetAction(action) == value);

        private Entity SeedNotice() => ConcernItems.FindCargo(player, "SealedLetter", TallySeedNotice);

        private void AssertOneTallyAccountReport(Entity factor, int purse, int experience)
        {
            Assert.IsNull(ConcernConversation.Report(factor, player, TallySeedAccount));
            Assert.IsNotNull(ConcernConversation.Report(factor, player, TallySeedAccount));
            Assert.AreEqual(purse + 10, TradeSystem.GetDrams(player));
            Assert.AreEqual(experience + 40, player.GetStat("Experience").BaseValue);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TallyNoticeStaysSeparateWhileOrdinaryLettersStack(bool ordinaryFirst)
        {
            var factor = OpenTallySeedAccount();
            var inventory = player.GetPart<InventoryPart>();
            var ordinary = factory.CreateEntity("SealedLetter");
            var second = factory.CreateEntity("SealedLetter");
            string noticeName = ConcernRegistry.Get(TallySeedAccount).Approaches.Single(approach => approach.Id == "notice").Carry.ItemName;
            ordinary.GetPart<RenderPart>().DisplayName = second.GetPart<RenderPart>().DisplayName = noticeName;
            if (ordinaryFirst) Assert.True(inventory.AddObject(ordinary));
            Assert.IsNull(ConcernConversation.IssueCargo(factor, player, TallySeedNotice));
            if (!ordinaryFirst) Assert.True(inventory.AddObject(ordinary));
            Assert.True(inventory.AddObject(second));

            var notice = SeedNotice();
            Assert.NotNull(notice);
            Assert.AreNotSame(ordinary, notice);
            CollectionAssert.Contains(inventory.Objects, ordinary);
            Assert.AreEqual(1, notice.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, ordinary.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(3, ConcernItems.CountCarried(player, "SealedLetter"));
        }

        [Test]
        public void TallyNoticeAndSillBridgeLetterRemainDistinctActiveConsignments()
        {
            const string bridgeLetter = "sill.tithe|letter";
            var factor = OpenTallySeedAccount();
            Assert.IsNull(ConcernConversation.IssueCargo(factor, player, TallySeedNotice));
            var notice = SeedNotice();
            Assert.NotNull(notice);

            var sill = Place(SillZone, "Elder", "Farmer");
            var elder = Who(sill, "Elder");
            storylets.StartQuest(new QuestState { QuestId = ConcernRegistry.QuestIdFor("sill.well") });
            storylets.CompleteQuest(ConcernRegistry.QuestIdFor("sill.well"));
            Assert.IsNull(ConcernConversation.Accept(elder, player, "sill.tithe"));
            notice.GetPart<RenderPart>().DisplayName = ConcernRegistry.Get("sill.tithe").Approaches
                .Single(approach => approach.Id == "letter").Carry.ItemName;
            Assert.IsNull(ConcernConversation.IssueCargo(elder, player, bridgeLetter));
            var letter = ConcernItems.FindCargo(player, "SealedLetter", bridgeLetter);
            Assert.NotNull(letter);
            Assert.AreNotSame(notice, letter);
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "SealedLetter"));

            Assert.IsNull(ConcernConversation.DeliverCargo(Who(sill, "Farmer"), player, TallySeedNotice));
            Assert.AreSame(letter, ConcernItems.FindCargo(player, "SealedLetter", bridgeLetter));
            var gantry = Place(GantryZone, "GantryRegistrar");
            Assert.IsNull(ConcernConversation.DeliverCargo(Who(gantry, "GantryRegistrar"), player, bridgeLetter));
            Assert.AreEqual(0, ConcernItems.CountCarried(player, "SealedLetter"));
            Tick();
            Assert.True(Holds(SillZone, "Sill.FarmerDunned"));
            Assert.True(Holds(SillZone, "Sill.TitheStruck"));
        }

        [Test]
        public void LegacyMergedNoticeCannotBeSplitIntoTwoCopiesOfTheConsignment()
        {
            var factor = OpenTallySeedAccount();
            Assert.IsNull(ConcernConversation.IssueCargo(factor, player, TallySeedNotice));
            var stack = SeedNotice().GetPart<StackerPart>();
            stack.StackCount = 2;

            Assert.False(stack.CanSplit());
            Assert.IsNull(stack.SplitStack(1));
            Assert.IsNull(stack.RemoveOne());
            Assert.AreEqual(2, stack.StackCount);
        }

        [Test]
        public void DeliveringALegacyMergedTallyNoticePreservesTheOtherLetters()
        {
            var factor = OpenTallySeedAccount();
            var tally = current;
            Assert.IsNull(ConcernConversation.IssueCargo(factor, player, TallySeedNotice));
            var notice = SeedNotice();
            Assert.NotNull(notice);
            // Older inventories could save ordinary units in the issued notice's stack.
            notice.GetPart<StackerPart>().StackCount = 3;
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(notice, factory);
            var inventory = player.GetPart<InventoryPart>();
            Assert.True(inventory.RemoveObject(notice));
            Assert.True(inventory.AddObject(loaded));
            Assert.AreSame(loaded, SeedNotice());
            Assert.AreEqual(3, ConcernItems.CountCarried(player, "SealedLetter"));

            var farmer = Who(Place(SillZone, "Farmer"), "Farmer");
            Assert.IsNull(ConcernConversation.DeliverCargo(farmer, player, TallySeedNotice));
            Assert.IsNull(SeedNotice());
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "SealedLetter"));
            Assert.IsNotNull(ConcernConversation.DeliverCargo(farmer, player, TallySeedNotice));
            Assert.AreEqual(2, ConcernItems.CountCarried(player, "SealedLetter"));

            MoveTo(tally);
            int purse = TradeSystem.GetDrams(player), experience = player.GetStat("Experience").BaseValue;
            Tick();
            Assert.True(Holds(SillZone, "Sill.FarmerDunned"));
            AssertOneTallyAccountReport(factor, purse, experience);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TallyPaidSeedAccountRejectsStaleAbandonmentAndIssue(bool afterTick)
        {
            var factor = OpenTallySeedAccount();
            var pay = TallyAccountChoice(factor, ConcernConversation.OfferAction, TallySeedPayment);
            var issue = TallyAccountChoice(factor, ConcernConversation.IssueCargoAction, TallySeedNotice);
            var abandon = TallyAccountChoice(factor, ConcernConversation.RefuseAction, TallySeedAccount);
            int purse = TradeSystem.GetDrams(player), experience = player.GetStat("Experience").BaseValue;
            Assert.True(ConversationActions.TryExecuteAll(pay.Actions, factor, player));
            Assert.AreEqual(purse - 25, TradeSystem.GetDrams(player));
            if (afterTick) Tick();

            bool issued = ConversationActions.TryExecuteAll(issue.Actions, factor, player);
            bool abandoned = ConversationActions.TryExecuteAll(abandon.Actions, factor, player);
            Assert.False(issued || abandoned, $"Stale issue accepted: {issued}. Stale abandonment accepted: {abandoned}.");
            Assert.False(ConversationActions.TryExecuteAll(pay.Actions, factor, player));
            Assert.IsNull(SeedNotice());
            Assert.AreEqual(purse - 25, TradeSystem.GetDrams(player));

            if (!afterTick)
            {
                Assert.IsNotNull(ConcernConversation.Report(factor, player, TallySeedAccount));
                Tick();
            }
            Assert.AreEqual(2, Approach(TallySeedAccount));
            Assert.True(Holds(SillZone, "Sill.FarmerDebtCleared"));
            Assert.False(Holds(SillZone, "Sill.FarmerDunned"));
            AssertOneTallyAccountReport(factor, purse - 25, experience);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TallyHeldSeedNoticeDoesNotCommitAndShortPaymentPreservesIt(bool shortPayment)
        {
            var factor = OpenTallySeedAccount();
            var tally = current;
            Assert.IsNull(ConcernConversation.IssueCargo(factor, player, TallySeedNotice));
            var notice = SeedNotice();
            Assert.NotNull(notice);
            var inventory = player.GetPart<InventoryPart>();
            var lookalike = factory.CreateEntity("SealedLetter");
            lookalike.GetPart<RenderPart>().DisplayName = notice.GetPart<RenderPart>().DisplayName;
            Assert.True(inventory.AddObject(lookalike));

            var sill = Place(SillZone, "Farmer", "Merchant");
            var farmer = Who(sill, "Farmer");
            var merchant = Who(sill, "Merchant");
            var good = factory.CreateEntity("WardedCloak");
            Assert.True(merchant.GetPart<InventoryPart>().AddObject(good));
            double performance = TradeSystem.GetTradePerformance(player);
            int before = TradeSystem.GetBuyPrice(good, performance, merchant);
            MoveTo(tally);
            int purse = shortPayment ? 24 : 25;
            TradeSystem.SetDrams(player, purse);
            int experience = player.GetStat("Experience").BaseValue;
            var pay = TallyAccountChoice(factor, ConcernConversation.OfferAction, TallySeedPayment);
            Assert.AreEqual(!shortPayment, ConversationActions.TryExecuteAll(pay.Actions, factor, player));
            Assert.AreSame(notice, SeedNotice());
            CollectionAssert.Contains(inventory.Objects, lookalike);
            if (shortPayment)
            {
                Assert.AreEqual(purse, TradeSystem.GetDrams(player));
                MoveTo(sill);
                Assert.True(inventory.RemoveObject(notice));
                Assert.IsNotNull(ConcernConversation.DeliverCargo(farmer, player, TallySeedNotice),
                    "a letter with the same display name is not the issued notice");
                Assert.True(inventory.AddObject(notice));
                Assert.IsNull(ConcernConversation.DeliverCargo(farmer, player, TallySeedNotice));
                CollectionAssert.DoesNotContain(inventory.Objects, notice);
                CollectionAssert.Contains(inventory.Objects, lookalike);
                MoveTo(tally);
            }
            else
            {
                Assert.AreEqual(0, TradeSystem.GetDrams(player));
                var pending = QuestLogStateBuilder.Build(storylets).Active
                    .Single(e => e.QuestId == ConcernRegistry.QuestIdFor(TallySeedAccount)).CurrentObjectives;
                Assert.That(pending.Single().Text, Does.Contain("Report").And.Contain("next turn").And.Contain("Tally"));
                MoveTo(sill);
                Assert.IsNotNull(ConcernConversation.DeliverCargo(farmer, player, TallySeedNotice));
                Assert.AreSame(notice, SeedNotice());
                MoveTo(tally);
            }

            Tick();
            Assert.AreEqual(shortPayment ? 1 : 2, Approach(TallySeedAccount));
            Assert.AreEqual(shortPayment, Holds(SillZone, "Sill.FarmerDunned"));
            Assert.AreEqual(!shortPayment, Holds(SillZone, "Sill.FarmerDebtCleared"));
            int after = TradeSystem.GetBuyPrice(good, performance, merchant);
            if (shortPayment) Assert.AreEqual(before, after);
            else Assert.Less(after, before);
            AssertOneTallyAccountReport(factor, shortPayment ? purse : 0, experience);
            if (!shortPayment) Assert.AreSame(notice, SeedNotice());
            CollectionAssert.Contains(inventory.Objects, lookalike);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TallyDeliveredSeedNoticeRejectsStalePaymentEvenOnContinue(bool continueBeforeTick)
        {
            var factor = OpenTallySeedAccount();
            var tally = current;
            var pay = TallyAccountChoice(factor, ConcernConversation.OfferAction, TallySeedPayment);
            Assert.IsNull(ConcernConversation.IssueCargo(factor, player, TallySeedNotice));
            var sill = Place(SillZone, "Farmer");
            var farmer = Who(sill, "Farmer");
            Assert.IsNull(ConcernConversation.DeliverCargo(farmer, player, TallySeedNotice));
            Assert.IsNull(SeedNotice());
            if (continueBeforeTick)
            {
                var world = new Entity { ID = "tally-notice-test", BlueprintName = "World" };
                world.AddPart(storylets);
                world.AddPart(NarrativeStatePart.Current);
                var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(world, factory);
                StoryletPart.Current = storylets = loaded.GetPart<StoryletPart>();
                NarrativeStatePart.Current = loaded.GetPart<NarrativeStatePart>();
            }
            MoveTo(tally);
            int purse = TradeSystem.GetDrams(player), experience = player.GetStat("Experience").BaseValue;
            Assert.False(ConversationActions.TryExecuteAll(pay.Actions, factor, player));
            Assert.AreEqual(purse, TradeSystem.GetDrams(player));
            Tick();
            Assert.False(ConversationActions.TryExecuteAll(pay.Actions, factor, player));
            Assert.AreEqual(1, Approach(TallySeedAccount));
            Assert.True(Holds(SillZone, "Sill.FarmerDunned"));
            Assert.False(Holds(SillZone, "Sill.FarmerDebtCleared"));
            AssertOneTallyAccountReport(factor, purse, experience);
        }

        [Test]
        public void TallySeedPaymentLeavesAnotherUncommittedDeliveryReversible()
        {
            var factor = OpenTallySeedAccount();
            var pay = TallyAccountChoice(factor, ConcernConversation.OfferAction, TallySeedPayment);
            Assert.True(ConversationActions.TryExecuteAll(pay.Actions, factor, player));
            var filer = Who(Place(MarrowZone, "CurationIntakeFiler"), "CurationIntakeFiler");
            Assert.IsNull(ConcernConversation.Accept(filer, player, "marrowstye.wing"));
            Take(filer, Status(filer, "marrowstye.wing"), "I'll carry");
            Assert.IsNull(ConcernConversation.Refuse(filer, player, "marrowstye.wing"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TallySeedOfferDistinguishesTheOutstandingDebtFromPayment(bool accepted)
        {
            var factor = Who(Place(TallyZone, "Elder"), "Elder");
            if (accepted) Assert.IsNull(ConcernConversation.Accept(factor, player, TallySeedAccount));
            var node = ConcernConversation.BuildNode((accepted ? "status|" : "pitch|") + TallySeedAccount, factor, player);
            Assert.That(node.Text, Does.Contain("notice").IgnoreCase);
            Assert.That(node.Text, Does.Match(@"(?i)\b(?:still\s+(?:owes?|has\s+to\s+pay|must\s+pay)|unpaid|remains?\s+(?:due|open|outstanding)|(?:stays?|leaves?)\s+(?:the\s+)?debt|(?:debt|account)\s+(?:remains?|stays?)|(?:doesn.t|does\s+not|won.t)\s+(?:pay|clear|settle))\b"));
            Assert.That(node.Text, Does.Match(@"(?i)\b(?:25|twenty.five)\s+drams\b"));
            Assert.That(node.Text, Does.Match(@"(?i)\b(?:clear(?:s|ed)?|pay\s+off|settle(?:s|d)?)\b"));
            Assert.That(node.Text, Does.Match(@"(?i)\b(?:prices?|(?:shop|trade)\s+rates?)\b"));
            if (!accepted)
            {
                Assert.That(node.Text, Does.Contain("10 drams").IgnoreCase);
                Assert.That(node.Text, Does.Contain("40 XP").IgnoreCase);
            }
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void OneFreeReadIsVisibleBeforeTheNextTurnWithoutGivingAwayTheCards(bool carryBook, bool carryCards)
        {
            const string id = "marrowstye.wing", cargo = id + "|cards";
            var marrow = Place(MarrowZone, "CurationIntakeFiler");
            var filer = Who(marrow, "CurationIntakeFiler");
            Assert.IsNull(ConcernConversation.Accept(filer, player, id));
            if (carryCards) Assert.IsNull(ConcernConversation.IssueCargo(filer, player, cargo));
            var pamphlet = Who(marrow, "Codex08");
            var at = marrow.GetEntityPosition(pamphlet);
            Assert.True(marrow.MoveEntity(player, at.x, at.y));
            var floor = marrow.GetEntityCell(pamphlet);
            floor.IsVisible = floor.Explored = true;
            if (carryBook) Assert.True(InventorySystem.Pickup(player, pamphlet, marrow));
            Tick();
            string quest = ConcernRegistry.QuestIdFor(id);
            string Reading(NarrativeStatePart facts = null) =>
                CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets, facts).Active
                    .Single(e => e.QuestId == quest).CurrentObjectives.Single(o => o.ObjectiveId == "pamphlet").Text;
            StringAssert.Contains("Read the pamphlet", Reading());
            int money = TradeSystem.GetDrams(player);
            var row = WorldInteractionSystem.GatherActions(pamphlet, player).Single(a => a.Command == "ReadDocument");
            Assert.AreEqual(ActionTime.Free, row.Time);
            Assert.True(InventorySystem.PerformAction(player, pamphlet, row.Command, marrow));
            Assert.AreEqual(1, NarrativeStatePart.Current.GetFact(ReadableDocumentPart.ReadFact("codex-08")));
            string immediately = Reading();
            Assert.AreEqual(immediately, Reading());
            Assert.AreEqual(0, Approach(id));
            StringAssert.Contains("Read the pamphlet", Reading(new NarrativeStatePart()));
            Assert.AreEqual(carryBook, player.GetPart<InventoryPart>().Contains(pamphlet));
            if (!carryBook) Assert.AreSame(floor, marrow.GetEntityCell(pamphlet));

            Tick(); // No pickup, second reading or report.
            Assert.AreEqual(carryCards ? 0 : 1, Approach(id));
            Assert.AreEqual(carryCards, ConcernItems.FindCargo(player, "SealedParcel", cargo) != null);
            Assert.False(Holds(MarrowZone, "Marrowstye.TenantsNamed") || Holds(MarrowZone, "Marrowstye.CardsVoided"));
            Assert.AreEqual(money, TradeSystem.GetDrams(player));
            if (carryCards)
            {
                StringAssert.Contains("what you read", immediately);
                StringAssert.DoesNotContain("next turn", immediately);
                Assert.AreEqual(immediately, Reading());
            }
            else
            {
                StringAssert.Contains("Already read", immediately);
                StringAssert.Contains("next turn", immediately);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WingJournalDistinguishesTheChosenReadingFromCardsStillInHand(bool getCards)
        {
            const string id = "marrowstye.wing", cargo = id + "|cards";
            var marrow = Place(MarrowZone, "CurationIntakeFiler");
            var filer = Who(marrow, "CurationIntakeFiler");
            Assert.IsNull(ConcernConversation.Accept(filer, player, id));
            CavesOfOoo.Rendering.QuestLogActiveEntry Journal() =>
                CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Active
                    .Single(e => e.QuestId == ConcernRegistry.QuestIdFor(id));
            string Cards() => Journal().CurrentObjectives.Single(o => o.ObjectiveId == "cards").Text;
            string offer = Cards();
            string work = Journal().Stages[0].Label;
            if (getCards) Assert.IsNull(ConcernConversation.IssueCargo(filer, player, cargo));
            ReadPlaced(marrow, "codex-08");
            Tick();
            Assert.True(marrow.MoveEntity(player, 11, 10));
            if (getCards)
            {
                Assert.AreEqual("work", Journal().CurrentStageId);
                StringAssert.Contains("what you read", Journal().CurrentObjectives.Single(o => o.ObjectiveId == "pamphlet").Text);
                Assert.That(Cards(), Does.Contain("in your pack").And.Contain("indexer"));
                Assert.AreEqual("already_carried", ConcernConversation.IssueCargo(filer, player, cargo));
            }
            else
            {
                Assert.AreEqual("report", Journal().CurrentStageId);
                Assert.AreEqual("not_working", ConcernConversation.IssueCargo(filer, player, cargo));
                StringAssert.Contains("HAVE YOU THOUGHT ABOUT BEING KEPT?", Journal().Stages[0].Label);
                StringAssert.Contains(filer.GetDisplayName(), Journal().Stages[1].Label);
            }
            StringAssert.Contains("one approach is enough", work);
            Assert.That(offer, Does.Contain("filer").And.Contain("cards").And.Contain("Salt-Vault"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MarrowstyePamphletOnlyBecomesNewsWhenReported(bool refuse)
        {
            const string id = "marrowstye.wing";
            var marrow = Place(MarrowZone, "CurationIntakeFiler");
            var filer = Who(marrow, "CurationIntakeFiler");
            Assert.IsNull(ConcernConversation.Accept(filer, player, id));
            ReadPlaced(marrow, "codex-08");
            Tick();
            Assert.AreEqual(1, Approach(id));
            Assert.False(Holds(MarrowZone, "Marrowstye.TenantsNamed"), "Only the reader knows so far.");
            Assert.IsNull(PlaceConsequences.LineFor(MarrowZone));
            Assert.IsNull(PlaceConsequences.LineFor(VaultZone));

            Assert.True(marrow.MoveEntity(player, 11, 10));
            int purse = TradeSystem.GetDrams(player);
            if (refuse)
            {
                Assert.IsNull(ConcernConversation.Refuse(filer, player, id));
                Assert.AreEqual(ClosureState.Refused, storylets.GetClosure(ConcernRegistry.QuestIdFor(id)).State);
                Tick();
                Assert.IsNotNull(ConcernConversation.Report(filer, player, id));
                Assert.False(Holds(MarrowZone, "Marrowstye.TenantsNamed"));
                Assert.IsNull(PlaceConsequences.LineFor(VaultZone));
                Assert.AreEqual(purse, TradeSystem.GetDrams(player));
            }
            else
            {
                var report = ConcernConversation.BuildNode("report|" + id, filer, player);
                Assert.NotNull(report);
                Assert.False(Holds(MarrowZone, "Marrowstye.TenantsNamed"), "Previewing the report commits nothing.");
                Take(filer, report, "Report what I read");
                Assert.True(Holds(MarrowZone, "Marrowstye.TenantsNamed"));
                StringAssert.Contains("Catcher", PlaceConsequences.LineFor(MarrowZone));
                StringAssert.Contains("Catcher", PlaceConsequences.LineFor(VaultZone));
                Assert.IsNotNull(ConcernConversation.Report(filer, player, id));
                Assert.AreEqual(purse + ConcernRegistry.Get(id).Reward.Drams, TradeSystem.GetDrams(player));
            }
            Assert.False(Holds(MarrowZone, "Marrowstye.CardsVoided"), "No cards were handed to the indexer.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MarrowstyeRulingSurvivesReadingThePamphletOnTheSameTurn(bool readFirst)
        {
            const string id = "marrowstye.wing", cargo = id + "|cards";
            var marrow = Place(MarrowZone, "CurationIntakeFiler");
            var filer = Who(marrow, "CurationIntakeFiler");
            Assert.IsNull(ConcernConversation.Accept(filer, player, id));
            Assert.IsNull(ConcernConversation.IssueCargo(filer, player, cargo));
            var pamphlet = Who(marrow, "Codex08");
            var at = marrow.GetEntityPosition(pamphlet);
            Assert.True(marrow.MoveEntity(player, at.x, at.y));
            Assert.True(InventorySystem.Pickup(player, pamphlet, marrow));
            Tick();
            Assert.AreEqual(0, Approach(id), "Carrying a pamphlet is not reading it.");

            var vault = Place(VaultZone, "StillleafIndexer");
            Assert.True(vault.MoveEntity(player, 11, 10));
            var indexer = Who(vault, "StillleafIndexer");
            var page = pamphlet.GetPart<ReadableDocumentPart>();
            if (readFirst) Assert.True(page.TryRead(player, vault));
            Assert.IsNull(ConcernConversation.DeliverCargo(indexer, player, cargo));
            Assert.IsNull(ConcernItems.FindCargo(player, "SealedParcel", cargo));
            if (!readFirst) Assert.True(page.TryRead(player, vault));
            Tick();
            Assert.AreEqual(2, Approach(id), "The indexer has already accepted the cards and issued a ruling.");
            Assert.True(Holds(MarrowZone, "Marrowstye.CardsVoided"));
            Assert.False(Holds(MarrowZone, "Marrowstye.TenantsNamed"));

            MoveTo(marrow);
            Assert.True(marrow.MoveEntity(player, 11, 10));
            Assert.IsNull(ConcernConversation.Report(filer, player, id));
            Assert.False(Holds(MarrowZone, "Marrowstye.TenantsNamed"), "Report only the approach that settled the case.");
            Assert.True(Holds(MarrowZone, "Marrowstye.CardsVoided"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MarrowstyeReadingBeforeDepartureLeavesTheBearerAChoice(bool seekRuling)
        {
            const string id = "marrowstye.wing", cargo = id + "|cards";
            var marrow = Place(MarrowZone, "CurationIntakeFiler");
            var filer = Who(marrow, "CurationIntakeFiler");
            Assert.IsNull(ConcernConversation.Accept(filer, player, id));
            Assert.IsNull(ConcernConversation.IssueCargo(filer, player, cargo));
            var cards = ConcernItems.FindCargo(player, "SealedParcel", cargo);
            Assert.NotNull(cards);
            string quest = ConcernRegistry.QuestIdFor(id);
            string Reading() => CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets).Active
                .Single(e => e.QuestId == quest).CurrentObjectives.Single(o => o.ObjectiveId == "pamphlet").Text;
            StringAssert.Contains("Read the pamphlet", Reading());
            ReadPlaced(marrow, "codex-08");
            Tick();
            StringAssert.Contains(storylets.GetClosure(quest).GiverName, Reading());
            StringAssert.Contains("Marrowstye", Reading());
            StringAssert.DoesNotContain("Read the pamphlet", Reading());
            Assert.True(marrow.MoveEntity(player, 11, 10));
            Assert.NotNull(ConcernConversation.BuildNode("report|" + id, filer, player));
            Tick();
            Assert.False(Holds(MarrowZone, "Marrowstye.TenantsNamed"));
            Assert.False(Holds(MarrowZone, "Marrowstye.CardsVoided"));
            Assert.AreSame(cards, ConcernItems.FindCargo(player, "SealedParcel", cargo));

            int purse = TradeSystem.GetDrams(player);
            if (seekRuling)
            {
                var vault = Place(VaultZone, "StillleafIndexer");
                Assert.True(vault.MoveEntity(player, 11, 10));
                var indexer = Who(vault, "StillleafIndexer");
                foreach (var actor in new[] { player, indexer })
                    vault.GetEntityCell(actor).IsVisible = vault.GetEntityCell(actor).Explored = true;
                Assert.True(ConversationManager.StartConversation(indexer, player));
                int deliver = ConversationManager.VisibleChoices.ToList().FindIndex(choice =>
                    choice.GetAction(ConcernConversation.DeliverCargoAction) == cargo);
                Assert.GreaterOrEqual(deliver, 0, "Reading the pamphlet in the yard did not notify intake.");
                Assert.True(ConversationManager.SelectChoice(deliver));
                ConversationManager.EndConversation();
                Assert.IsNull(ConcernItems.FindCargo(player, "SealedParcel", cargo));
                Tick();
                Assert.True(Holds(MarrowZone, "Marrowstye.CardsVoided"));
                Assert.False(Holds(MarrowZone, "Marrowstye.TenantsNamed"));
                Assert.AreEqual(purse, TradeSystem.GetDrams(player));
                MoveTo(marrow);
                Assert.True(marrow.MoveEntity(player, 11, 10));
                Assert.IsNull(ConcernConversation.Report(filer, player, id));
            }
            else
            {
                foreach (var actor in new[] { player, filer })
                    marrow.GetEntityCell(actor).IsVisible = marrow.GetEntityCell(actor).Explored = true;
                Assert.True(ConversationManager.StartConversation(filer, player));
                void Choose(string key, string value)
                {
                    int choice = ConversationManager.VisibleChoices.ToList().FindIndex(row => row.GetAction(key) == value);
                    Assert.GreaterOrEqual(choice, 0, value);
                    Assert.True(ConversationManager.SelectChoice(choice));
                }
                Choose(ConcernConversation.OpenAction, "status|" + id);
                Choose(ConcernConversation.OpenAction, "report|" + id);
                Assert.True(ConversationManager.VisibleChoices.Any(row => row.Target == "Start" &&
                    row.GetAction(ConcernConversation.ReportAction) == null), "Preview can be declined.");
                Assert.AreEqual(0, Approach(id));
                Assert.False(Holds(MarrowZone, "Marrowstye.TenantsNamed"));
                Choose(ConcernConversation.ReportAction, id);
                ConversationManager.EndConversation();
                Assert.AreSame(cards, ConcernItems.FindCargo(player, "SealedParcel", cargo));
            }

            Tick();
            Assert.AreEqual(seekRuling ? 2 : 1, Approach(id));
            Assert.AreEqual(seekRuling, Holds(MarrowZone, "Marrowstye.CardsVoided"));
            Assert.AreEqual(!seekRuling, Holds(MarrowZone, "Marrowstye.TenantsNamed"));
            Assert.IsNotNull(ConcernConversation.Report(filer, player, id));
            Assert.AreEqual(purse + ConcernRegistry.Get(id).Reward.Drams, TradeSystem.GetDrams(player));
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
            MoveTo(sump);
            PlaceConsequences.OnZoneEntered(player, sump, arriving: true);
            Assert.AreEqual(2, ConcernItems.CountCarried(cutter, "DriedPeatBrick"));
        }

        [Test]
        public void SumpholdsPaidPestOfferCannotBeTakenTwiceBeforeTheNextTick()
        {
            const string concern = "sumphold.cut";
            const string offer = concern + "|pest";
            var sump = Place(SumpZone, "PeatCutter");
            var cutter = Who(sump, "PeatCutter");
            Assert.True(sump.MoveEntity(player, 11, 10));
            Assert.IsNull(ConcernConversation.Accept(cutter, player, concern));
            int originalTurn = turn;
            int purse = TradeSystem.GetDrams(player);
            Assert.GreaterOrEqual(purse, 60);

            void OpenStatus()
            {
                Assert.True(ConversationManager.StartConversation(cutter, player));
                var openRows = ConversationManager.VisibleChoices.ToList();
                int index = openRows.FindIndex(row => row.GetAction(ConcernConversation.OpenAction) == "status|" + concern);
                Assert.GreaterOrEqual(index, 0);
                Assert.True(ConversationManager.SelectChoice(index));
            }

            OpenStatus();
            var offerRows = ConversationManager.VisibleChoices.ToList();
            var quotedPayment = offerRows.Single(row => row.GetAction(ConcernConversation.OfferAction) == offer);
            Assert.True(ConversationManager.SelectChoice(offerRows.IndexOf(quotedPayment)));
            Assert.AreEqual(purse - 30, TradeSystem.GetDrams(player));
            Assert.AreEqual(1, NarrativeStatePart.Current.GetFact(ConcernRegistry.DoneFact(concern, "pest")));

            ConversationManager.EndConversation();
            OpenStatus();
            bool offeredAgain = ConversationManager.VisibleChoices.Any(row => row.GetAction(ConcernConversation.OfferAction) == offer);
            string refusal = ConcernConversation.TakeOffer(cutter, player, quotedPayment.GetAction(ConcernConversation.OfferAction));
            Assert.AreEqual((false, true, purse - 30, originalTurn),
                (offeredAgain, refusal != null, TradeSystem.GetDrams(player), turn),
                "Reopened payment row, stale-offer refusal, remaining purse and unchanged turn.");
            ConversationManager.EndConversation();
            Tick();
            Assert.True(Holds(SumpZone, "Sumphold.PestContract"));
            sump.GetEntityCell(cutter).Explored = sump.GetEntityCell(cutter).IsVisible = true;
            var host = new GameObject("Paid cutter trade");
            var counter = host.AddComponent<CavesOfOoo.Rendering.TradeUI>();
            try
            {
                counter.CurrentZone = sump;
                counter.PlayerEntity = player;
                counter.Open(cutter);
                Assert.AreEqual(1, ConcernItems.CountCarried(cutter, "DriedPeatBrick"));
            }
            finally
            {
                counter.Close();
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        const string SlipEast = "slip.east", SlipLamps = "Slip.EastLampsLit", SlipNames = "Slip.NamesSaid";

        private (Zone zone, Entity warden) SlipLampTown()
        {
            var zone = Place(SlipZone, "Warden");
            var warden = Who(zone, "Warden");
            warden.Properties["SettlementId"] = SlipZone;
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

        [TestCase("Slip", false)] [TestCase("Slip", true)]
        [TestCase("Quillhold", false)] [TestCase("Quillhold", true)]
        public void TwoDifferentFlasksCanShareAnOilHandoverWhenTheTravelerAgrees(string town, bool changed)
        {
            using var liquids = new CopyDeskLiquidScope();
            Entity owner = town == "Slip" ? SlipLampTown().warden : StartCopyDeskSupply().scribe;
            var clay = SupplyFlask("oil", 2, "ClayFlask").GetPart<LiquidVesselPart>();
            var glass = SupplyFlask("oil", 1, "TonicFlask").GetPart<LiquidVesselPart>();
            var water = SupplyFlask("water", 4).GetPart<LiquidVesselPart>();
            if (town == "Slip") OpenSlipLampStatus(owner); else OpenCopyDeskStatus(owner);
            var option = ConversationManager.VisibleChoices.Single(row => row.GetAction(HandLiquidSupply) != null);
            StringAssert.Contains("clay flask", option.Text);
            StringAssert.Contains("tonic flask", option.Text);
            Assert.AreEqual(2, clay.Volume);
            if (changed) glass.Volume = 0;
            bool worked = ConversationActions.TryExecuteAll(option.Actions, owner, player);
            Assert.AreEqual(!changed, worked);
            Assert.AreEqual(changed ? 2 : 0, clay.Volume);
            Assert.AreEqual(0, glass.Volume);
            Assert.AreEqual(4, water.Volume);
            Assert.True(player.GetPart<InventoryPart>().Contains(clay.ParentEntity));
            Assert.True(player.GetPart<InventoryPart>().Contains(glass.ParentEntity));
            string fact = town == "Slip" ? ConcernRegistry.DoneFact(SlipEast, "lamps") : ConcernRegistry.DoneFact(CopyDesks, "oil");
            Assert.AreEqual(changed ? 0 : 1, NarrativeStatePart.Current.GetFact(fact));
            Assert.False(ConversationActions.TryExecuteAll(option.Actions, owner, player));
        }

        [Test] public void SlipsEastLampsRefuseTheWrongLiquid()
        {
            using var liquids = new CopyDeskLiquidScope();
            var (_, warden) = SlipLampTown();
            var flask = SupplyFlask("water", 5);
            OpenSlipLampStatus(warden);
            Assert.False(ConversationManager.VisibleChoices.Any(row => row.GetAction(HandLiquidSupply) != null));
            Assert.AreEqual(5, flask.GetPart<LiquidVesselPart>().Volume);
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

        [TestCase(false)]
        [TestCase(true)]
        public void ASlipWickNamesTheCandleFromBothEnds(bool loose)
        {
            var (manager, zone, lamp) = ApproachSlipEastLamp();
            manager.SettlementManager.SetCondition(SlipZone, SlipLamps, true);
            var candle = factory.CreateEntity("WickrushCandle");
            if (loose)
            {
                var at = zone.GetEntityCell(player);
                Assert.True(zone.AddEntity(candle, at.X, at.Y));
            }
            else
            {
                Assert.True(player.GetPart<InventoryPart>().AddObject(candle));
                Assert.True(InventorySystem.Equip(player, candle));
            }
            float fuel = candle.GetPart<FuelPart>().FuelMass;
            var lampRow = QuoteSlipWick(zone, lamp);
            var itemRow = InventorySystem.GetActions(player, candle).Single(r => r.Name == LightTorchAtWick
                && r.Command.EndsWith("|" + Uri.EscapeDataString(lamp.ID), StringComparison.Ordinal));
            foreach (var row in new[] { lampRow, itemRow })
            {
                StringAssert.Contains("wickrush candle", row.Display);
                StringAssert.DoesNotContain("torch", row.Hint);
            }
            if (loose) Assert.True(UseSlipWick(zone, lamp, lampRow).Success);
            else Assert.True(InventorySystem.PerformAction(player, candle, itemRow.Command, zone));
            Assert.True(candle.GetPart<TorchLightPart>().ControlledFlameActive);
            Assert.AreEqual(fuel, candle.GetPart<FuelPart>().FuelMass);
            Assert.True(lamp.GetPart<LightSourcePart>().Enabled);
            CollectionAssert.Contains(MessageLog.GetRecent(5), "You light the wickrush candle from the lamp.");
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

        [Test] public void SlipWarnsAboutTheWallBeforeAcceptanceAndInTheActiveJournal()
        {
            var (zone, warden) = SlipLampTown();
            var pitch = ConcernConversation.BuildNode("pitch|" + SlipEast, warden, player);
            Assert.That(pitch.Text, Does.Contain("Oil or names").And.Contain("our bargain is kept")
                .And.Contain("lamps stay dark").And.Contain("lamp oil").And.Contain("settled oil"));
            Assert.That(pitch.Text, Does.Not.Contain("one flask"));
            Take(warden, pitch, "I'll see to it");
            Assert.That(Status(warden, SlipEast).Text, Does.Contain("our bargain is kept").And.Contain("lamps stay dark"));
            var rows = QuestLogStateBuilder.Build(storylets).Active
                .Single(e => e.QuestId == ConcernRegistry.QuestIdFor(SlipEast)).CurrentObjectives;
            Assert.That(rows.Single(o => o.ObjectiveId == "names").Text.ToLowerInvariant(),
                Does.Contain("chalked wall").And.Contain("next turn").And.Contain("dark"));
            Assert.That(rows.Single(o => o.ObjectiveId == "lamps").Text, Does.Contain("warden").And.Contain("settled oil"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SlipThanksThePlayerForTheChoiceThatActuallySettledTheJob(bool oilFirst)
        {
            var (zone, warden) = SlipLampTown();
            Give("LampOil", 3);
            Assert.IsNull(ConcernConversation.Accept(warden, player, SlipEast));
            ReadPlaced(zone, "slip-eastwall");
            Assert.Zero(Approach(SlipEast));
            Assert.True(zone.MoveEntity(player, 11, 10));
            if (oilFirst) Take(warden, Status(warden, SlipEast), "Hand over 3");
            Tick();
            Assert.AreEqual(oilFirst ? 1 : 2, Approach(SlipEast));
            Assert.AreEqual(oilFirst, Holds(SlipZone, SlipLamps));
            Assert.AreEqual(!oilFirst, Holds(SlipZone, SlipNames));
            Assert.AreEqual(oilFirst ? 0 : 3, ConcernItems.CountCarried(player, "LampOil"));
            var report = ConcernConversation.BuildNode("report|" + SlipEast, warden, player);
            Assert.That(report.Text, Does.Contain(oilFirst ? "lamps are lit" : "lamps are still dark"));
        }

        [Test] public void SlipsEastWallIsReadAloud()
        {
            var slip = Place(SlipZone, "Warden"); var warden = Who(slip, "Warden");
            warden.Properties["SettlementId"] = SlipZone;
            Assert.IsNull(ConcernConversation.Accept(warden, player, "slip.east"));
            ReadPlaced(slip, "slip-eastwall");
            Tick(); Assert.AreEqual(2, Approach("slip.east"));
            Assert.True(Holds(SlipZone, "Slip.NamesSaid"));
            Assert.False(Holds(SlipZone, SlipLamps));
            StringAssert.Contains("read out every name", PlaceConsequences.LineFor(SumpZone));
        }
    }
}
