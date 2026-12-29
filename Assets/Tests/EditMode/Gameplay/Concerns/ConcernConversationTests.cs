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
    /// C2 (Docs/PLACE-WORK-AND-PROGRESSION.md §2): a concern is raised by its owner in its
    /// own place, accepted or refused aloud, followed up, and reported, entirely inside the
    /// resident's existing conversation. Exercised through ConversationManager on Sill's
    /// shipped well concern, with the real settlement repair site and the Concord contract.
    /// </summary>
    public sealed class ConcernConversationTests
    {
        static EntityFactory factory;
        StoryletPart storylets;
        Entity player, keeper;
        Zone sill;

        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }
        [SetUp] public void Setup()
        {
            StoryletRegistry.Reset(); ConcernRegistry.LoadAll(); MessageLog.Clear(); Diag.ResetAll();
            storylets = new StoryletPart(); StoryletPart.Current = storylets;
            NarrativeStatePart.Current = new NarrativeStatePart();
            var poi = new PointOfInterest(POIType.Village, "Sill");
            new SettlementManager(() => 5, id => id == "Overworld.10.10.0" ? poi : null);
            sill = new Zone("Overworld.10.10.0");
            player = factory.CreateEntity("Player"); StoryletPart.LocalPlayer = player;
            keeper = factory.CreateEntity("WellKeeper");
            sill.AddEntity(player, 10, 10); sill.AddEntity(keeper, 11, 10);
            TradeSystem.SetDrams(player, 100);
        }
        [TearDown] public void Cleanup()
        {
            ConversationManager.EndConversation();
            StoryletRegistry.Reset(); ConcernRegistry.Reset(); StoryletPart.Current = null; StoryletPart.LocalPlayer = null;
            NarrativeStatePart.Current = null; SettlementManager.ResetCurrent();
        }

        void Talk(Entity speaker)
        {
            ConversationManager.Speaker = speaker; ConversationManager.Listener = player;
            var start = new NodeData { ID = "Start", Text = "authored" };
            start.Choices.Add(new ChoiceData { Text = "[Leave]", Target = "End" });
            ConversationManager.CurrentConversation = new ConversationData { ID = "Probe", Nodes = { start } };
            ConversationManager.CurrentNode = start;
            ConversationManager.RefreshVisibleChoices();
        }
        static int Index(string text)
        {
            var list = ConversationManager.VisibleChoices;
            for (int i = 0; i < list.Count; i++) if (list[i].Text.Contains(text)) return i;
            Assert.Fail("no choice containing '" + text + "' in: " + string.Join(" | ", list.Select(c => c.Text)));
            return -1;
        }
        static bool Has(string text) => ConversationManager.VisibleChoices.Any(c => c.Text.Contains(text));
        static string Q => ConcernRegistry.QuestIdFor("sill.well");

        [TestCase("quillhold.lamps", "3 Ink (currency)", "50 XP")]
        [TestCase("posy.composition", "20 drams", "50 XP")]
        [TestCase("wellmeet.scales", "2 × pale-salt", "1300 XP")]
        [TestCase("tine.scribe", "copy of Readings from a plaque-wall", "50 XP")]
        [TestCase("sill.well", "10 drams", "60 XP")]
        public void WorkNamesTheAgreedRewardBeforeAcceptanceAndWhenReporting(string id, string payment, string experience)
        {
            var previousFactory = ConversationActions.Factory;
            try
            {
                ConversationActions.Factory = factory;
                CheckRewardOffer(id, payment, experience);
            }
            finally { ConversationActions.Factory = previousFactory; }
        }

        void CheckRewardOffer(string id, string payment, string experience)
        {
            // Personal work can only be discussed with the right person in their own town.
            var speaker = keeper;
            if (id == "tine.scribe")
            {
                var tine = new Zone(TineCompositionPlan.ZoneID);
                speaker = factory.CreateEntity("Scribe");
                Assert.True(sill.RemoveEntity(player));
                Assert.True(tine.AddEntity(player, 10, 10));
                Assert.True(tine.AddEntity(speaker, 11, 10));
            }
            int purse = TradeSystem.GetDrams(player);
            int xp = player.GetStat("Experience").BaseValue;
            int carried = player.GetPart<InventoryPart>().Objects.Count;
            foreach (var stage in new[] { "pitch", "report" })
            {
                string text = ConcernConversation.BuildNode(stage + "|" + id, speaker, player).Text;
                StringAssert.Contains(payment, text);
                StringAssert.Contains(experience, text);
                StringAssert.DoesNotContain("GiveItem", text);
                StringAssert.DoesNotContain("Codex05", text);
            }
            Assert.AreEqual(purse, TradeSystem.GetDrams(player));
            Assert.AreEqual(xp, player.GetStat("Experience").BaseValue);
            Assert.AreEqual(carried, player.GetPart<InventoryPart>().Objects.Count);
            Assert.False(storylets.IsQuestActive(ConcernRegistry.QuestIdFor(id)));
        }

        // ════════════════ who raises it, where ════════════════

        [Test] public void TheWellKeeperInSillRaisesTheWell()
        {
            Talk(keeper);
            Assert.True(Has("Is something wrong here?"));
        }

        [Test] public void ANonOwnerOrTheOwnerElsewhereDoesNot()
        {
            var farmer = factory.CreateEntity("Villager"); sill.AddEntity(farmer, 12, 10);
            Talk(farmer); Assert.False(Has("Is something wrong here?"), "not the owner");
            var elsewhere = new Zone("Overworld.7.8.0"); var other = factory.CreateEntity("WellKeeper"); elsewhere.AddEntity(other, 5, 5);
            Talk(other); Assert.False(Has("Is something wrong here?"), "the owner role in another place");
        }

        [Test] public void OnlyOnTheAuthoredStartNode()
        {
            Talk(keeper);
            var deeper = new NodeData { ID = "Deeper", Text = "x" };
            ConversationManager.CurrentConversation.Nodes.Add(deeper); ConversationManager.CurrentNode = deeper;
            ConversationManager.RefreshVisibleChoices();
            Assert.False(Has("Is something wrong here?"));
        }

        // ════════════════ accept, refuse ════════════════

        [Test] public void AcceptingOpensTheActWithItsGiver()
        {
            Talk(keeper); ConversationManager.SelectChoice(Index("Is something wrong here?"));
            StringAssert.Contains("filtration ring", ConversationManager.CurrentText);
            ConversationManager.SelectChoice(Index("I'll see to it."));
            Assert.True(storylets.IsQuestActive(Q));
            Assert.AreEqual("10 drams · 60 XP", CavesOfOoo.Rendering.QuestLogStateBuilder.Build(storylets)
                .Active.Single(entry => entry.QuestId == Q).PaymentOnReturn);
            var entry = storylets.GetClosure(Q);
            Assert.AreEqual(ClosureState.Open, entry.State); Assert.AreEqual(keeper.ID, entry.GiverId);
            Assert.True(Has("About the bitter well"), "now it is followed up, not offered");
            Assert.False(Has("Is something wrong here?"));
        }

        sealed class RefusalWitness : Part
        {
            public override string Name => "RefusalWitness";
            public string QuestId, GiverAtRefusal;
            public readonly List<string> Events = new List<string>();
            public override bool WantEvent(int eventID) => true;
            public override bool HandleEvent(GameEvent e)
            {
                if ((e.ID == "QuestStarted" || e.ID == "QuestRefused") && e.GetStringParameter("QuestId") == QuestId)
                {
                    Events.Add(e.ID);
                    if (e.ID == "QuestRefused") GiverAtRefusal = StoryletPart.Current.GetClosure(QuestId)?.GiverId;
                }
                return true;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RefusingTheDisusedWingOnlySignalsAcceptanceIfActuallyTaken(bool accepted)
        {
            const string id = "marrowstye.wing";
            string q = ConcernRegistry.QuestIdFor(id);
            var zone = new Zone(MarrowstyeCompositionPlan.ZoneID);
            var filer = factory.CreateEntity("CurationIntakeFiler");
            Assert.True(sill.RemoveEntity(player));
            Assert.True(zone.AddEntity(player, 10, 10));
            Assert.True(zone.AddEntity(filer, 11, 10));
            var witness = new RefusalWitness { QuestId = q };
            player.AddPart(witness);

            Talk(filer);
            ConversationManager.SelectChoice(Index("Is something wrong here?"));
            if (accepted)
            {
                ConversationManager.SelectChoice(Index("I'll see to it."));
                ConversationManager.SelectChoice(Index("About the disused wing"));
                ConversationManager.SelectChoice(Index("giving this up"));
            }
            else ConversationManager.SelectChoice(Index("I can't take this on"));

            StringAssert.Contains(ConcernRegistry.Get(id).Refusal.Reply, ConversationManager.CurrentText);
            Assert.AreEqual("nothing_to_refuse", ConcernConversation.Refuse(filer, player, id));
            Assert.False(storylets.IsQuestActive(q) || storylets.IsQuestFailed(q) || storylets.IsQuestCompleted(q));
            var entry = storylets.GetClosure(q);
            Assert.AreEqual(ClosureState.Refused, entry.State);
            Assert.True(entry.Spoken && entry.EndedTurn >= 0 && storylets.ReadLedger().Clean);
            Assert.AreEqual(filer.ID, witness.GiverAtRefusal);
            Assert.AreEqual(filer.GetDisplayName(), entry.GiverName);
            Assert.AreEqual(zone.ZoneID, entry.Where);
            CollectionAssert.AreEqual(accepted ? new[] { "QuestStarted", "QuestRefused" } : new[] { "QuestRefused" }, witness.Events);
            Assert.AreEqual(accepted ? 1 : 0, DiagQuery.Apply(new DiagQuery.Filter { Category = "closure", Kind = "Undertaken", Limit = 5 }).Records.Count);
            var messages = MessageLog.GetMessages().Where(m => m.Contains("The Disused Wing")).ToList();
            Assert.AreEqual(accepted ? 1 : 0, messages.Count(m => m.Contains("Quest accepted")));
            Assert.True(messages.Any(m => accepted ? m.Contains("Ended aloud") : m.ToLowerInvariant().Contains("declin")));
        }

        [Test] public void RefusingAloudEndsItRefusedAndItIsNotOfferedAgain()
        {
            Talk(keeper); ConversationManager.SelectChoice(Index("Is something wrong here?"));
            ConversationManager.SelectChoice(Index("I can't take this on"));
            StringAssert.Contains("Better said than left hanging", ConversationManager.CurrentText);
            Assert.AreEqual(ClosureState.Refused, storylets.GetClosure(Q).State);
            Assert.True(storylets.ReadLedger().Clean, "a spoken no is a closure");
            Talk(keeper); Assert.False(Has("Is something wrong here?"));
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "concern", Kind = "Refused", Limit = 5 }).Records.Count);
        }

        [Test] public void GivingUpAnAcceptedConcernIsAlsoSpoken()
        {
            Talk(keeper); ConversationManager.SelectChoice(Index("Is something wrong here?")); ConversationManager.SelectChoice(Index("I'll see to it."));
            ConversationManager.SelectChoice(Index("About the bitter well"));
            ConversationManager.SelectChoice(Index("giving this up"));
            Assert.AreEqual(ClosureState.Refused, storylets.GetClosure(Q).State);
        }

        // ════════════════ the Concord's offer, the work and the report ════════════════

        [Test] public void TheConcordContractRepairsTheWellAndTheOwnerHearsIt()
        {
            Talk(keeper); ConversationManager.SelectChoice(Index("Is something wrong here?")); ConversationManager.SelectChoice(Index("I'll see to it."));
            int rep = PlayerReputation.Get("SaccharineConcord");
            ConversationManager.SelectChoice(Index("About the bitter well"));
            ConversationManager.SelectChoice(Index("Pay the Concord for a mason"));
            Assert.AreEqual(40, TradeSystem.GetDrams(player), "60 drams paid");
            Assert.AreEqual(rep + 5, PlayerReputation.Get("SaccharineConcord"));
            var site = PlaceSites.Site("Sill", "MainWell");
            Assert.AreEqual(RepairStage.StableRepair, site.Stage); Assert.AreEqual(RepairMethodId.Contracted, site.ResolvedByMethod);
            Assert.True(SettlementManager.Current.HasCondition("Overworld.10.10.0", SettlementManager.ContractCondition("MainWell")));

            storylets.OnTickEnd(NarrativeStatePart.Current);
            Assert.True(storylets.GetQuestState(Q).CurrentStageIndex >= 1, "the contract approach finished the work");
            Assert.AreEqual(2, NarrativeStatePart.Current.GetFact(ConcernRegistry.ApproachFact("sill.well")), "contract was approach 2");

            int xp = player.GetStatValue("Experience", 0);
            Talk(keeper); ConversationManager.SelectChoice(Index("It's done"));
            ConversationManager.SelectChoice(Index("Collect reward"));
            Assert.True(storylets.IsQuestCompleted(Q));
            Assert.AreEqual(ClosureState.Closed, storylets.GetClosure(Q).State);
            Assert.AreEqual(50, TradeSystem.GetDrams(player), "10 drams reward");
            Assert.AreEqual(xp + 60, player.GetStatValue("Experience", 0), "the concern's 60 XP");
            Talk(keeper); Assert.False(Has("It's done") || Has("Is something wrong here?") || Has("About the bitter well"), "done is done");
        }

        [TestCase("contract")]
        [TestCase("manual")]
        [TestCase("unsigned")]
        [TestCase("refused")]
        public void BitterWellTeachingBeforeTheFirstTickPreservesTheActualRepairAndAgreement(string route)
        {
            bool paid = route == "contract";
            bool accepted = paid || route == "manual";
            var pack = player.GetPart<InventoryPart>();
            var manual = factory.CreateEntity("WellMaintenanceManual");
            var sand = factory.CreateEntity("SilverSand");
            Assert.True(pack.AddObject(manual));
            Assert.True(pack.AddObject(sand));
            keeper.Properties["SettlementId"] = sill.ZoneID;
            ConversationLoader.LoadAll();
            Assert.True(ConversationManager.StartConversation(keeper, player));
            void Choose(string words) => Assert.True(ConversationManager.SelectChoice(Index(words)));
            if (route != "unsigned")
            {
                Choose("Is something wrong here?");
                if (route == "refused")
                {
                    Choose("I can't take this on");
                    Choose("Back");
                }
                else Choose("I'll see to it.");
            }
            if (paid)
            {
                Choose("About the bitter well");
                Choose("Pay the Concord for a mason");
            }
            else
            {
                Choose("Tell me what the well is doing");
                Choose("rebuild the ring properly");
                Choose("Good. Keep watch on it.");
            }

            var site = PlaceSites.Site("Sill", "MainWell");
            var manager = SettlementManager.Current;
            Assert.AreEqual(RepairStage.StableRepair, site.Stage);
            Assert.AreEqual(paid ? RepairMethodId.Contracted : RepairMethodId.ManualRepair, site.ResolvedByMethod);
            Assert.AreEqual(paid ? 40 : 100, TradeSystem.GetDrams(player));
            Assert.True(pack.Objects.Contains(manual));
            Assert.AreEqual(paid, pack.Objects.Contains(sand), "Only the manual repair spends silver sand.");

            // These choices spend no turn. The journal first sees an improved well.
            Choose("Want me to show you");
            Choose("teach you the maintenance cycle");
            Assert.AreEqual(RepairStage.ImprovedWithCaretaker, site.Stage);
            Assert.AreEqual(paid, manager.HasCondition(sill.ZoneID, SettlementManager.ContractCondition("MainWell")));
            Assert.True(manager.HasCondition(sill.ZoneID, SettlementSiteDefinitions.ImprovedWellCondition));
            ConversationManager.EndConversation();
            if (accepted)
            {
                Assert.True(ConversationManager.StartConversation(keeper, player));
                Choose("About the bitter well");
                Assert.False(Has("giving this up"), "A finished job cannot be abandoned while waiting on the journal.");
                StringAssert.Contains("next turn", ConversationManager.CurrentNode.Text);
                Assert.AreEqual("already_repaired", ConcernConversation.Refuse(keeper, player, "sill.well"));
                ConversationManager.EndConversation();
            }
            var narrative = NarrativeStatePart.Current;
            storylets.OnTickEnd(narrative);

            Assert.AreEqual(paid ? 2 : accepted ? 1 : 0, narrative.GetFact(ConcernRegistry.ApproachFact("sill.well")));
            Assert.AreEqual(paid ? 1 : 0, narrative.GetFact("sill_well_contracted"));
            Assert.AreEqual(route == "manual" ? 1 : 0, narrative.GetFact("sill_well_rebuilt_by_hand"));
            Assert.AreEqual(route == "manual", manager.HasCondition(sill.ZoneID, "RebuiltByHand.MainWell"));
            if (!accepted)
            {
                Assert.False(storylets.IsQuestActive(Q) || storylets.IsQuestCompleted(Q));
                if (route == "refused") Assert.AreEqual(ClosureState.Refused, storylets.GetClosure(Q).State);
                return;
            }
            Assert.True(ConversationManager.StartConversation(keeper, player));
            Choose("It's done");
            ConversationManager.SelectChoice(Index("Collect reward"));
            Assert.True(storylets.IsQuestCompleted(Q));
            Assert.AreEqual(paid ? 50 : 110, TradeSystem.GetDrams(player));
        }

        [Test] public void AnUnaffordableContractChargesNothing()
        {
            Talk(keeper); ConversationManager.SelectChoice(Index("Is something wrong here?")); ConversationManager.SelectChoice(Index("I'll see to it."));
            TradeSystem.SetDrams(player, 20);
            ConversationManager.SelectChoice(Index("About the bitter well"));
            ConversationManager.SelectChoice(Index("Pay the Concord for a mason"));
            Assert.AreEqual(20, TradeSystem.GetDrams(player));
            Assert.AreEqual(RepairStage.Fouled, PlaceSites.Site("Sill", "MainWell").Stage);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BitterWellRequiresALivingLocalKeeperButAnotherLocalCanHelp(bool dead)
        {
            var away = SettlementManager.Current.GetOrCreateSettlement(WellmeetCompositionPlan.ZoneID,
                new PointOfInterest(POIType.Village, "Wellmeet", profile: "TentCamp")).GetSite("MainWell");
            var here = PlaceSites.Site("Sill", "MainWell");
            var pack = player.GetPart<InventoryPart>();
            var sand = factory.CreateEntity("SilverSand");
            Assert.True(pack.AddObject(factory.CreateEntity("WellMaintenanceManual")));
            Assert.True(pack.AddObject(sand));
            keeper.Properties["SettlementId"] = sill.ZoneID;
            Assert.IsNull(ConcernConversation.Accept(keeper, player, "sill.well"));

            var other = factory.CreateEntity("WellKeeper");
            other.Properties["SettlementId"] = dead ? sill.ZoneID : WellmeetCompositionPlan.ZoneID;
            Assert.True(sill.AddEntity(other, 10, 11));
            if (dead) other.GetStat("Hitpoints").BaseValue = 0;
            Assert.NotNull(ConcernConversation.TakeOffer(other, player, "sill.well|rebuild"));
            Assert.NotNull(ConcernConversation.TakeOffer(other, player, "sill.well|contract"));
            Assert.False(ConversationActions.TryExecute("ResolveSettlementSite", other, player, "MainWell:ManualRepair"));
            Assert.False(ConversationPredicates.Evaluate("IfSettlementSiteStage", other, player, "MainWell:Fouled"));
            Talk(other);
            Assert.False(Has("About the bitter well"));
            Assert.True(pack.Objects.Contains(sand));
            Assert.AreEqual(100, TradeSystem.GetDrams(player));
            Assert.AreEqual(RepairStage.Fouled, here.Stage);
            Assert.AreEqual(RepairStage.Fouled, away.Stage);

            var local = factory.CreateEntity("WellKeeper");
            local.Properties["SettlementId"] = sill.ZoneID;
            Assert.True(sill.AddEntity(local, 9, 10));
            Talk(local);
            Assert.True(Has("About the bitter well"));
            Assert.IsNull(ConcernConversation.TakeOffer(local, player, "sill.well|rebuild"));
            Assert.False(pack.Objects.Contains(sand));
            Assert.AreEqual(RepairStage.StableRepair, here.Stage);
            Assert.AreEqual(RepairStage.Fouled, away.Stage);
        }

        [Test]
        public void BitterWellOffersTheHandRepairBesideTheContractAndRechecksTheBill()
        {
            var pack = player.GetPart<InventoryPart>();
            var manual = factory.CreateEntity("WellMaintenanceManual");
            var sand = factory.CreateEntity("SilverSand");
            Assert.True(pack.AddObject(manual));
            keeper.Properties["SettlementId"] = sill.ZoneID;
            ConversationLoader.LoadAll();
            Assert.True(ConversationManager.StartConversation(keeper, player));
            void Choose(string words) => Assert.True(ConversationManager.SelectChoice(Index(words)));
            Choose("Is something wrong here?");
            Choose("I'll see to it.");
            Choose("About the bitter well");
            Assert.False(Has("Pack the ring"));
            Choose("Back");
            Assert.True(pack.AddObject(sand));
            Choose("About the bitter well");
            Assert.True(Has("Pay the Concord for a mason"));
            Assert.True(Has("Pack the ring"));
            var site = PlaceSites.Site("Sill", "MainWell");
            Assert.True(pack.RemoveObject(manual));
            Assert.IsNotNull(ConcernConversation.TakeOffer(keeper, player, "sill.well|rebuild"));
            Assert.AreEqual(RepairStage.Fouled, site.Stage);
            Assert.True(pack.Objects.Contains(sand));
            Assert.True(pack.AddObject(manual));
            Choose("Pack the ring");
            Choose("About the bitter well");
            Assert.False(Has("Pay the Concord for a mason"), "This well has already been rebuilt.");
            Assert.False(Has("Pack the ring"));
            Assert.False(Has("giving this up"));
            StringAssert.Contains("next turn", ConversationManager.CurrentNode.Text);
            Assert.IsNotNull(ConcernConversation.TakeOffer(keeper, player, "sill.well|contract"));
            Assert.AreEqual(RepairStage.StableRepair, site.Stage);
            Assert.AreEqual(RepairMethodId.ManualRepair, site.ResolvedByMethod);
            Assert.True(pack.Objects.Contains(manual));
            Assert.False(pack.Objects.Contains(sand));
            Assert.AreEqual(100, TradeSystem.GetDrams(player));
            Assert.IsNotNull(ConcernConversation.TakeOffer(keeper, player, "sill.well|rebuild"));
            storylets.OnTickEnd(NarrativeStatePart.Current);
            Assert.AreEqual(1, NarrativeStatePart.Current.GetFact(ConcernRegistry.ApproachFact("sill.well")));
        }

        [Test] public void RebuildingByHandFinishesTheOtherApproach()
        {
            Talk(keeper); ConversationManager.SelectChoice(Index("Is something wrong here?")); ConversationManager.SelectChoice(Index("I'll see to it."));
            var site = PlaceSites.Site("Sill", "MainWell");
            site.Stage = RepairStage.StableRepair; site.ResolvedByMethod = RepairMethodId.ManualRepair;
            storylets.OnTickEnd(NarrativeStatePart.Current);
            Assert.AreEqual(1, NarrativeStatePart.Current.GetFact(ConcernRegistry.ApproachFact("sill.well")), "by hand was approach 1");
            Assert.AreEqual(1, NarrativeStatePart.Current.GetFact("sill_well_rebuilt_by_hand"));
            Assert.True(SettlementManager.Current.HasCondition("Overworld.10.10.0", "RebuiltByHand.MainWell"), "the place remembers how");
            Assert.False(SettlementManager.Current.HasCondition("Overworld.10.10.0", SettlementManager.ContractCondition("MainWell")), "counter-check");
        }

        // ════════════════ discoverability ════════════════

        [Test] public void TheOwnerCarriesAQuestCueUntilTheConcernIsDone()
        {
            Assert.AreEqual(QuestCueState.Available, QuestCueStateQuery.Evaluate(keeper, sill, player));
            var villager = factory.CreateEntity("Villager"); sill.AddEntity(villager, 12, 10);
            Assert.AreEqual(QuestCueState.None, QuestCueStateQuery.Evaluate(villager, sill, player), "counter-check: not an owner");
            Assert.IsNull(ConcernConversation.Accept(keeper, player, "sill.well"));
            Assert.AreEqual(QuestCueState.Active, QuestCueStateQuery.Evaluate(keeper, sill, player));
            Assert.IsNull(ConcernConversation.Refuse(keeper, player, "sill.well"));
            Assert.AreEqual(QuestCueState.None, QuestCueStateQuery.Evaluate(keeper, sill, player), "a spoken no clears the cue");
        }

        // ════════════════ the Elder ════════════════

        [Test] public void TheElderNamesWhatTroublesSill()
        {
            var elder = factory.CreateEntity("Elder"); sill.AddEntity(elder, 9, 10);
            Talk(elder); ConversationManager.SelectChoice(Index("What troubles this place?"));
            string text = ConversationManager.CurrentText;
            StringAssert.Contains("The Bitter Well", text); StringAssert.Contains("well keeper", text);
            StringAssert.Contains("The Watch Lantern", text);
        }
    }
}
