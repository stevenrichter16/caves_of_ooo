using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // Player-facing failure and journal contracts, independent of transactional
    // correctness gates. Staged outside Assets until the actual RED run.
    public sealed class RegionalSituationUsabilityTests
    {
        private const int Seed=64;
        private HotbarSaveFixture scope;
        private EntityFactory factory;
        private OverworldZoneManager manager;
        private Entity player;
        private Zone playerZone;
        [SetUp] public void SetUp()
        {
            scope=new HotbarSaveFixture(false,false); playerZone=null;
            CinderholdCompositionTests.LoadLoot(); factory=GrovelandsCompositionTests.Factory();
            manager=OverworldZoneManager.CreateDetached(factory,Seed); player=factory.CreateEntity("Player");
            player.GetPart<InventoryPart>().MaxWeight=-1;
            StoryletPart.Current=new StoryletPart(); StoryletPart.LocalPlayer=player;
            NarrativeStatePart.Current=new NarrativeStatePart(); MorrowfastContent.EnsureRegistered();
        }
        [TearDown] public void TearDown()
        {
            ConversationManager.EndConversation(); scope?.Dispose(); LootTableRegistry.ResetForTests();
        }

        // A visible failed action must explain the actual quantity and native
        // item name. The opposite case proves that this is actionable guidance.
        [Test]
        public void SaltMasterOffersLocalTradeLeadsWithoutFindingATraderThroughWalls()
        {
            var (zone, merchant, request) = Bind("wellmeet-filters");
            var master = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SaltMaster");
            StandBy(zone, master);
            const string conversation = "SaltMaster_1";
            var link = new ChoiceData { Text = "Salt?", Target = "TheChain" };
            var question = FirstHourGuidance.PresentChoice(master, player, conversation, "Start", link);
            StringAssert.Contains("Who trades", question.Text);
            Assert.AreEqual(link.Target, question.Target);
            Assert.AreEqual("Salt?", link.Text);
            string Reply() => FirstHourGuidance.Describe(master, player, conversation, "TheChain", "Concord wagons.");
            int before = manager.CachedZones.Count;
            var at = zone.GetEntityCell(merchant);
            at.IsVisible = at.Explored = true;
            string name = merchant.GetDisplayName();
            Assert.That(Reply(), Does.Contain(name).And.Contain("Ask to trade").And.Contain("Concord wagons"));
            at.IsVisible = false;
            Assert.That(Reply(), Does.Not.Contain(name).And.Contain("either side of the square"));
            at.IsVisible = true;
            at.Explored = false;
            Assert.That(Reply(), Does.Not.Contain(name));
            Assert.AreEqual(before, manager.CachedZones.Count);
            Assert.False(request.Accepted);
            Assert.IsEmpty(RegionalSituationNotes.Read(player));

            // The same conversation also belongs to a different settlement.
            zone = manager.GetZone(FirstTentCompositionPlan.ZoneID);
            master = zone.GetReadOnlyEntities().First(e => e.BlueprintName == "SaltMaster");
            StandBy(zone, master);
            Assert.AreEqual("Concord wagons.", Reply());
            Assert.AreSame(link, FirstHourGuidance.PresentChoice(master, player, conversation, "Start", link));
        }

        [Test] public void OneGrainExplainsTwoUnitRequirementAndSecondUnitThenWorks()
        {
            var b=Bind("gantry-grain"); StandBy(b.zone,b.recipient);
            Assert.IsTrue(b.request.TryAct(player,b.zone,"accept")); Carry("Emberwheat",1); MessageLog.Clear();
            Assert.IsFalse(b.request.TryAct(player,b.zone,"deliver"));
            string text=string.Join(" ",MessageLog.GetMessages()).ToLowerInvariant();
            Assert.IsNotEmpty(text,"The refusal must reach the player, not only diagnostics.");
            StringAssert.Contains(Display("Emberwheat"),text);
            Assert.IsTrue(text.Contains("2")||text.Contains("two"),"State the complete required quantity.");
            Assert.AreEqual(1,Units(player,"Emberwheat")); Assert.IsFalse(b.request.Completed);
            Carry("Emberwheat",1); Assert.IsTrue(b.request.TryAct(player,b.zone,"deliver"));
        }

        // Ordinary stock cannot satisfy a marked recovery; the refusal must say
        // which physical parcel to recover and where to look, preserving goods.
        [Test] public void WrongCargoExplainsSealedConsignmentAndActualSource()
        {
            foreach(string id in new[]{"sumphold-oil","wellmeet-filters"})
            {
                var d=RegionalSituations.Find(id); var b=Bind(id); StandBy(b.zone,b.recipient);
                Assert.IsTrue(b.request.TryAct(player,b.zone,"accept")); Carry(d.ItemBlueprint,d.ItemCount); Carry("Sack",1);
                int before=Units(player,d.ItemBlueprint); MessageLog.Clear();
                Assert.IsFalse(b.request.TryAct(player,b.zone,"deliver"));
                string text=string.Join(" ",MessageLog.GetMessages()).ToLowerInvariant();
                Assert.IsNotEmpty(text); StringAssert.Contains("sealed",text);
                Assert.IsTrue(text.Contains("consignment")||text.Contains("cargo")||text.Contains("parcel"));
                var at=WorldMap.FromZoneID(d.SourceZoneId);
                StringAssert.Contains(at.x+","+at.y,text.Replace(" ",""));
                Assert.AreEqual(before,Units(player,d.ItemBlueprint)); Assert.IsFalse(b.request.Completed);
            }
        }

        private static QuestLogActiveEntry OnlyDelivery(string stage, bool travel = true)
        {
            var page = QuestLogStateBuilder.Build(StoryletPart.Current);
            Assert.AreEqual(travel, page.HasRegionalTravel, "Only show travel controls while a trip can still be needed.");
            Assert.AreEqual(0, page.UnspokenCount);
            Assert.AreEqual(1, page.ClosureOpen);
            var job = page.Active.Single();
            Assert.AreEqual(stage, job.CurrentStageId);
            Assert.AreEqual(stage, job.Stages.Single(row => row.Status == QuestLogStageStatus.Current).StageId);
            Assert.That(job.DisplayTitle, Does.Not.Contain("regional:"));
            return job;
        }

        [Test]
        public void BulkDeliveryFollowsEligibleUnitsAndLeavesActiveOnReleaseOrDelivery()
        {
            var b = Bind("gantry-grain");
            StandBy(b.zone, b.recipient);
            Assert.True(b.request.TryAct(player, b.zone, "accept"));
            Carry("Emberwheat", 1);
            Assert.That(OnlyDelivery("find").Stages[0].Label, Does.Contain("1/2").And.Contain("Any source"));
            Assert.That(RegionalSituationNotes.ReadForJournal(player).Single(), Does.Contain("1/2"));
            Assert.True(b.request.TryAct(player, b.zone, "release"));
            var released = QuestLogStateBuilder.Build(StoryletPart.Current);
            Assert.Zero(released.ActiveCount);
            Assert.AreEqual(1, released.ClosureRefused);
            Assert.That(RegionalSituationNotes.ReadForJournal(player), Is.EqualTo(RegionalSituationNotes.Read(player)));
            Carry("Emberwheat", 1);
            Assert.True(b.request.TryAct(player, b.zone, "accept"));
            Assert.That(OnlyDelivery("deliver", travel: false).Stages[0].Label, Does.Contain("2/2"));
            Assert.True(b.request.TryAct(player, b.zone, "deliver"));
            var done = QuestLogStateBuilder.Build(StoryletPart.Current);
            Assert.Zero(done.ActiveCount);
            Assert.Zero(done.UnspokenCount);
            Assert.AreEqual(1, done.ClosureClosed);
            Assert.That(RegionalSituationNotes.ReadForJournal(player), Is.EqualTo(RegionalSituationNotes.Read(player)));
        }

        [Test]
        public void ADetachedLedgerOrAMissingRecipientCannotBorrowLiveDirections()
        {
            var b = Bind("wellmeet-filters");
            StandBy(b.zone, b.recipient);
            Assert.True(b.request.TryAct(player, b.zone, "accept"));
            var job = OnlyDelivery("find");
            var foreign = new StoryletPart();
            foreign.UndertakeAct(job.QuestId, job.DisplayTitle, b.recipient, b.zone);
            var other = QuestLogStateBuilder.Build(foreign);
            Assert.Zero(other.ActiveCount);
            Assert.AreEqual(1, other.UnspokenCount);
            Assert.True(b.zone.RemoveEntity(b.recipient));
            var lost = QuestLogStateBuilder.Build(StoryletPart.Current);
            Assert.Zero(lost.ActiveCount);
            Assert.AreEqual(1, lost.LostCount);
            Assert.AreEqual(1, lost.UnspokenCount);
            Assert.That(RegionalSituationNotes.ReadForJournal(player), Is.EqualTo(RegionalSituationNotes.Read(player)));
        }

        [TestCase("wellmeet-filters")]
        [TestCase("sumphold-oil")]
        public void ParcelPinFollowsOnlyTheVisibleAcceptedOriginal(string id)
        {
            var b = Bind(id);
            var d = RegionalSituations.Find(id);
            var source = manager.GetZone(d.SourceZoneId);
            var parcel = Source(source, id);
            var cell = source.GetEntityCell(parcel);
            MovePlayer(source, cell.X - 1, cell.Y);
            cell.IsVisible = cell.Explored = true;
            var root = new UnityEngine.GameObject("Parcel cue test");
            try
            {
                var layer = root.AddComponent<FlatQuestCueLayer>();
                layer.Init(null, () => source, () => true);
                int Pins(bool force = false)
                {
                    layer.Sync(force);
                    return root.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true)
                        .Count(r => r.enabled && r.sprite?.name == "quest_cue_parcel");
                }
                Assert.Zero(Pins(true));
                StandBy(b.zone, b.recipient);
                Assert.True(b.request.TryAct(player, b.zone, "accept"));
                MovePlayer(source, cell.X - 1, cell.Y);
                int zones = manager.CachedZones.Count;
                Assert.AreEqual(1, Pins(true));
                cell.IsVisible = false;
                Assert.Zero(Pins());
                cell.IsVisible = true;
                string tag = parcel.GetProperty(RegionalSituations.CargoInstance);
                parcel.Properties[RegionalSituations.CargoInstance] = "unrelated";
                Assert.Zero(Pins());
                parcel.Properties[RegionalSituations.CargoInstance] = tag;
                Assert.AreEqual(1, Pins());
                Assert.True(source.MoveEntity(player, cell.X, cell.Y));
                Assert.Zero(Pins(), "the player now covers the sack");
                Assert.True(RegionalCargoPart.VisibleJob(player, parcel, source, cell), "underfoot guide");
                Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(parcel), player, source).Success);
                Assert.False(RegionalCargoPart.VisibleJob(player, parcel, source, cell));
                Assert.Zero(Pins());
                Assert.True(InventorySystem.ExecuteCommand(new DropCommand(parcel), player, source).Success);
                Assert.True(source.MoveEntity(player, cell.X - 1, cell.Y));
                Assert.AreEqual(1, Pins(true));
                StandBy(b.zone, b.recipient);
                Assert.True(b.request.TryAct(player, b.zone, "release"));
                MovePlayer(source, cell.X - 1, cell.Y);
                Assert.Zero(Pins(true));
                Assert.AreEqual(zones, manager.CachedZones.Count);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void VisibleBearingsReserveCloseByForAnActionableNeighbor()
        {
            var (zone, merchant, request) = Bind("wellmeet-filters");
            var at = zone.GetEntityCell(merchant);
            int x = at.X + 3 < Zone.Width ? 1 : -1;
            int y = at.Y + 3 < Zone.Height ? 1 : -1;
            string way = (y == 1 ? "north" : "south") + (x == 1 ? "west" : "east");
            string Bearing(int dx, int dy)
            {
                MovePlayer(zone, at.X + dx * x, at.Y + dy * y);
                at.Explored = at.IsVisible = true;
                return RegionalGuidance.VisibleBearing(player, merchant);
            }
            Assert.AreEqual(way, Bearing(2, 3));
            Assert.AreEqual(way, Bearing(2, 1));
            Assert.False(request.CanAct(player, zone, "read"));
            Assert.AreEqual(x == 1 ? "west" : "east", Bearing(3, 0));
            Assert.AreEqual("close by", Bearing(1, 1));
            Assert.True(request.CanAct(player, zone, "read"));
            at.IsVisible = false;
            Assert.IsEmpty(RegionalGuidance.VisibleBearing(player, merchant));
        }

        [Test]
        public void RegionalRemindersUseTownCompassAndLeaveUnknownLocationsBlank()
        {
            Assert.Zero(RegionalSituationNotes.MeetingSector(null));
            Assert.Zero(RegionalSituationNotes.MeetingSector(new Cell(-1, 0)));
            Assert.AreEqual(1, RegionalSituationNotes.MeetingSector(new Cell(0, 0)));
            Assert.AreEqual(5, RegionalSituationNotes.MeetingSector(new Cell(39, 11)));
            Assert.AreEqual(7, RegionalSituationNotes.MeetingSector(new Cell(15, 18)));
            Assert.AreEqual(9, RegionalSituationNotes.MeetingSector(new Cell(79, 24)));
        }

        [Test]
        public void WellmeetDeliveryPreviewRequiresTheOriginalParcelAndNamesItsPayment()
        {
            var b = Bind("wellmeet-filters");
            StandBy(b.zone, b.recipient);
            Assert.True(b.request.TryAct(player, b.zone, "accept"));
            string key = RegionalSituationNotes.MeetingKey(b.request.InstanceId);
            int meeting = RegionalSituationNotes.MeetingSector(b.zone.GetEntityCell(player));
            Assert.AreEqual(meeting, player.GetIntProperty(key));
            Carry("SilverSand", 2);
            Carry("Sack", 1);
            int money = TradeSystem.GetDrams(player);
            string note = RegionalSituationNotes.Read(player).Single();

            int zones = manager.CachedZones.Count;
            var find = OnlyDelivery("find");
            Assert.AreEqual(RegionalSituations.Find("wellmeet-filters").Title, find.DisplayTitle);
            Assert.That(find.PaymentOnReturn, Does.Contain("12 drams").And.Contain(Display("FireClay")));
            Assert.That(find.Stages[0].Label, Does.Contain("original sealed").And.Contain("\nOrigin · (8,17), 1 south of Wellmeet"));
            Assert.That(RegionalSituationNotes.ReadForJournal(player).Single(), Does.StartWith(find.Stages[0].Label));
            Assert.That(find.Stages[1].Label, Does.Contain(b.recipient.GetDisplayName()).And.Contain("Wellmeet"));
            Assert.That(RegionalSituationNotes.ReadForJournal(player).Single(), Does.StartWith("Recover the original"));
            Assert.AreEqual(zones, manager.CachedZones.Count);
            var blocked = DeliveryRow(b.recipient);
            Assert.That(blocked.Display, Does.Contain("sealed filter-sand consignment"));
            Assert.True(blocked.IsDisabled);
            Assert.That(blocked.DisabledReason, Does.Contain("8,17").And.Contain("12 drams"));

            var source = manager.GetZone(RegionalSituations.Find("wellmeet-filters").SourceZoneId);
            var cargo = Source(source, "wellmeet-filters");
            var at = source.GetEntityPosition(cargo);
            MovePlayer(source, at.x, at.y);
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(cargo), player, source).Success);
            Assert.That(OnlyDelivery("deliver").Stages[0].Label, Does.Contain("In pack"));
            Assert.That(OnlyDelivery("deliver").Stages[1].Label, Does.Not.Contain("You met"));
            Assert.That(RegionalSituationNotes.ReadForJournal(player).Single(),
                Does.StartWith("In pack").And.Contain("\nAt acceptance").And.Contain(note));
            StandBy(b.zone, b.recipient);
            var cell = b.zone.GetEntityCell(b.recipient);
            cell.IsVisible = cell.Explored = true;
            string Directions() => OnlyDelivery("deliver", travel: false).Stages[1].Label;
            Assert.That(Directions(), Does.Contain("\nNow in sight · close by").And.Not.Contain("You met"));
            cell.IsVisible = false;
            string hidden = Directions();
            Assert.That(hidden, Does.Not.Contain("in sight").And.Contain("You met").And.Contain("may have moved"));
            Assert.That(RegionalSituationNotes.ReadForJournal(player).Single(), Does.Contain(hidden));
            Assert.True(player.IntProperties.Remove(key));
            Assert.That(Directions(), Does.Not.Contain("You met"), "Old save with no meeting.");
            player.IntProperties[key] = 99;
            Assert.That(Directions(), Does.Not.Contain("You met"));
            player.IntProperties[key] = meeting;
            MovePlayer(b.zone, meeting == 1 ? 76 : 2, 2);
            cell.IsVisible = false;
            Assert.AreEqual(hidden, Directions(), "Walking around does not move the place we agreed.");
            StandBy(b.zone, b.recipient);
            cell.IsVisible = true;

            var ready = DeliveryRow(b.recipient);
            Assert.False(ready.IsDisabled);
            Assert.AreEqual("RegionalRequest:deliver", ready.Command);
            Assert.That(ready.Hint, Does.Contain("12 drams").And.Contain(Display("FireClay"))
                .And.Contain($"2 {Display("SilverSand")}").And.Contain("trade stock"));
            Assert.AreEqual(note, RegionalSituationNotes.Read(player).Single());
            Assert.AreEqual(money, TradeSystem.GetDrams(player));
            Assert.True(player.GetPart<InventoryPart>().RemoveObject(cargo));
            Assert.That(OnlyDelivery("find").Stages[0].Label, Does.Contain("original"));
            Assert.False(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(b.recipient, ready.Command), player, b.zone).Success);
            Assert.AreEqual(2, Units(player, "SilverSand"));
            Assert.AreEqual(money, TradeSystem.GetDrams(player));
            Assert.True(b.request.Accepted);
        }

        [Test]
        public void SupplyDeliveryPreviewCountsOnlyTheCarriedUnitsItCanUse()
        {
            var b = Bind("gantry-grain");
            StandBy(b.zone, b.recipient);
            Assert.True(b.request.TryAct(player, b.zone, "accept"));
            Carry("Emberwheat", 1);

            var blocked = DeliveryRow(b.recipient);
            Assert.True(blocked.IsDisabled);
            Assert.That(blocked.DisabledReason, Does.Contain("1 of 2").And.Contain(Display("Emberwheat")));
            Carry("Emberwheat", 1);
            var ready = DeliveryRow(b.recipient);
            Assert.False(ready.IsDisabled);
            Assert.That(ready.Display, Does.Contain($"2 {Display("Emberwheat")}"));
            Assert.True(b.request.TryAct(player, b.zone, "deliver"));
            Assert.AreEqual(0, Units(player, "Emberwheat"));
        }

        [TestCase("morrowfast-iron")]
        [TestCase("cinderhold-iron")]
        [TestCase("gantry-grain")]
        public void SupplyOfferReadsTheCurrentPackBeforeAcceptance(string id)
        {
            var d = RegionalSituations.Find(id);
            var b = Bind(id);
            StandBy(b.zone, b.recipient);
            bool knewSource = manager.CachedZones.ContainsKey(d.SourceZoneId);
            Assert.False(knewSource, "Reading this offer must work before visiting its marked source.");
            int drams = TradeSystem.GetDrams(player);
            Carry("SilverSand", 1);
            var offer = AcceptRow(b.recipient);
            Assert.False(offer.IsDisabled);
            Assert.That(offer.Hint, Does.Contain($"0 of {d.ItemCount}").And.Contain(Display(d.ItemBlueprint)));
            if (d.ItemCount > 1)
            {
                Carry(d.ItemBlueprint, d.ItemCount - 1);
                Assert.That(AcceptRow(b.recipient).Hint, Does.Contain($"1 of {d.ItemCount}"));
            }
            Carry(d.ItemBlueprint, 1);
            string ready = $"You have the full order in your pack ({d.ItemCount} × {Display(d.ItemBlueprint)}).";
            Assert.That(AcceptRow(b.recipient).Hint, Does.StartWith(ready)
                .And.Contain($"{d.RewardDrams} drams").And.Contain(Display(d.RewardBlueprint)));
            MessageLog.Clear();
            Assert.True(b.request.TryAct(player, b.zone, "read"));
            Assert.That(MessageLog.GetMessages().Last(), Does.StartWith(ready).And.Contain("The marked source is optional."));
            var item = player.GetPart<InventoryPart>().Objects.First(o => o.BlueprintName == d.ItemBlueprint);
            item.GetPart<PhysicsPart>().Equipped = player;
            Assert.That(AcceptRow(b.recipient).Hint, Does.Contain("of " + d.ItemCount));
            Assert.AreEqual(knewSource, manager.CachedZones.ContainsKey(d.SourceZoneId));
            Assert.AreEqual(drams, TradeSystem.GetDrams(player));
            Assert.IsEmpty(RegionalSituationNotes.Read(player));
            Assert.False(b.request.Accepted);
            Assert.True(b.request.TryAct(player, b.zone, "accept"));
        }

        [TestCase("sumphold-oil", "sealed lamp-oil consignment", true)]
        [TestCase("wellmeet-filters", "sealed filter-sand consignment", false)]
        public void RecoveryOffersQuoteTheNamedParcelPaymentAndHardPackSpaceBeforeAcceptance(string id, string name, bool bankBonus)
        {
            var definition = RegionalSituations.Find(id);
            var b = Bind(id);
            StandBy(b.zone, b.recipient);
            Carry(definition.ItemBlueprint, definition.ItemCount);
            var pack = player.GetPart<InventoryPart>();
            int weight = pack.GetCarriedWeight();
            int cached = manager.CachedZoneCount;
            int drams = TradeSystem.GetDrams(player);
            var possessions = pack.Objects.ToArray();
            var stock = b.recipient.GetPart<InventoryPart>().Objects.ToArray();
            var properties = player.Properties.ToArray();
            var intProperties = player.IntProperties.ToArray();
            var knowledge = player.GetPart<KnowledgePart>();
            var events = NarrativeStatePart.Current.EventLog.ToArray();
            Assert.False(manager.CachedZones.ContainsKey(definition.SourceZoneId));

            foreach (int free in new[] { -1, 7, 6, 5 })
            {
                pack.MaxWeight = free < 0 ? -1 : weight + free;
                var offer = AcceptRow(b.recipient);
                Assert.False(offer.IsDisabled, "Understanding that cargo will be heavy need not prevent accepting the work.");
                Assert.AreEqual("RegionalRequest:accept", offer.Command);
                foreach (string rendered in new[] { offer.Display + " " + offer.Hint, ReadOffer(b.request, b.zone) })
                {
                    string text = rendered.ToLowerInvariant();
                    AssertRecoveryTerms(text, definition, name, bankBonus);
                    Assert.That(text, Does.Not.Contain("already carry"), "Loose goods cannot stand in for the real parcel.");
                    if (free >= 0) Assert.That(text, Does.Contain($"{free} lb free"));
                    if (free == 5) Assert.That(text, Does.Contain("need 1 lb").And.Not.Contain("room for the parcel"));
                    else Assert.That(text, Does.Contain("room for the parcel").And.Not.Contain("need 1 lb"));
                }
            }

            Assert.False(b.request.Accepted || b.request.Completed);
            Assert.IsNull(StoryletPart.Current.GetClosure("regional:" + b.request.InstanceId));
            Assert.IsEmpty(RegionalSituationNotes.Read(player));
            Assert.AreEqual(cached, manager.CachedZoneCount);
            Assert.False(manager.CachedZones.ContainsKey(definition.SourceZoneId));
            Assert.AreSame(knowledge, player.GetPart<KnowledgePart>());
            CollectionAssert.AreEquivalent(properties, player.Properties);
            CollectionAssert.AreEquivalent(intProperties, player.IntProperties);
            CollectionAssert.AreEqual(events, NarrativeStatePart.Current.EventLog);
            CollectionAssert.AreEqual(possessions, pack.Objects);
            CollectionAssert.AreEqual(stock, b.recipient.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(definition.ItemCount, Units(player, definition.ItemBlueprint));
            Assert.AreEqual(weight, pack.GetCarriedWeight());
            Assert.AreEqual(drams, TradeSystem.GetDrams(player));
        }

        [TestCase("sumphold-oil", "sealed lamp-oil consignment", true)]
        [TestCase("wellmeet-filters", "sealed filter-sand consignment", false)]
        public void RecoveryOffersRecognizeAlreadyCarryingTheExactParcelWithAFullPack(string id, string name, bool bankBonus)
        {
            var definition = RegionalSituations.Find(id);
            var b = Bind(id);
            var source = manager.GetZone(definition.SourceZoneId);
            var cargo = Source(source, id);
            Assert.AreEqual(6, InventoryPart.GetItemWeight(cargo));
            Assert.AreEqual(4, HandlingService.GetLiftStrengthRequirement(cargo));
            var at = source.GetEntityPosition(cargo);
            MovePlayer(source, at.x, at.y);
            var pack = player.GetPart<InventoryPart>();
            int weight = pack.GetCarriedWeight();
            pack.MaxWeight = weight + 5;
            Assert.False(InventorySystem.ExecuteCommand(new PickupCommand(cargo), player, source).Success);
            Assert.AreEqual(at, source.GetEntityPosition(cargo));
            pack.MaxWeight = weight + 6;
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(cargo), player, source).Success);
            Assert.AreEqual(pack.MaxWeight, pack.GetCarriedWeight());
            StandBy(b.zone, b.recipient);
            int cached = manager.CachedZoneCount;
            int drams = TradeSystem.GetDrams(player);

            var offer = AcceptRow(b.recipient);
            Assert.False(offer.IsDisabled);
            foreach (string rendered in new[] { offer.Display + " " + offer.Hint, ReadOffer(b.request, b.zone) })
            {
                string text = rendered.ToLowerInvariant();
                AssertRecoveryTerms(text, definition, name, bankBonus);
                Assert.That(text, Does.Contain("already carry").And.Not.Contain("lb free").And.Not.Contain("need 6 lb")
                    .And.Not.Contain("source is currently available"));
            }
            Assert.AreSame(player, cargo.GetPart<PhysicsPart>().InInventory);
            Assert.That(pack.Objects.Count(item => item == cargo), Is.EqualTo(1));
            Assert.IsNull(source.GetEntityCell(cargo));
            Assert.AreEqual(cached, manager.CachedZoneCount);
            Assert.AreEqual(drams, TradeSystem.GetDrams(player));
            Assert.False(b.request.Accepted || b.request.Completed);
            Assert.IsEmpty(RegionalSituationNotes.Read(player));
        }

        [TestCase("sumphold-oil")]
        [TestCase("wellmeet-filters")]
        public void RecoveryOfferDistinguishesRoomInThePackFromLiftingAndWalking(string id)
        {
            var b = Bind(id);
            StandBy(b.zone, b.recipient);
            var pack = player.GetPart<InventoryPart>();
            var strength = player.GetStat("Strength");
            strength.BaseValue = 3;
            int original = pack.GetCarriedWeight();
            pack.MaxWeight = original + 6;
            var offer = AcceptRow(b.recipient);
            Assert.False(offer.IsDisabled);
            foreach (string text in new[] { offer.Hint, ReadOffer(b.request, b.zone) })
                Assert.That(text, Does.Contain("6 lb free").And.Contain("Strength 4 to lift").And.Not.Contain("cannot walk").IgnoreCase);

            strength.BaseValue = 4;
            pack.MaxWeight = -1;
            int softLimit = pack.GetMaxCarryWeight();
            Carry("SalvagedTimber", softLimit - original - 5);
            Assert.AreEqual(softLimit - 5, pack.GetCarriedWeight());
            pack.MaxWeight = pack.GetCarriedWeight() + 6;
            offer = AcceptRow(b.recipient);
            Assert.False(offer.IsDisabled);
            foreach (string text in new[] { offer.Hint, ReadOffer(b.request, b.zone) })
                Assert.That(text, Does.Contain("6 lb free").And.Contain("cannot walk").IgnoreCase);
            Assert.False(manager.CachedZones.ContainsKey(RegionalSituations.Find(id).SourceZoneId));
            Assert.False(b.request.Accepted);
            Assert.IsEmpty(RegionalSituationNotes.Read(player));
        }

        private string ReadOffer(RegionalRequestPart request, Zone zone)
        {
            MessageLog.Clear();
            Assert.True(request.TryAct(player, zone, "read"));
            return MessageLog.GetMessages().Last();
        }

        private void AssertRecoveryTerms(string text, RegionalSituationDefinition definition, string name, bool bankBonus)
        {
            Assert.That(text, Does.Contain(name).And.Contain("6 lb")
                .And.Contain($"{definition.RewardDrams} drams").And.Contain(Display(definition.RewardBlueprint)));
            if (bankBonus) Assert.That(text, Does.Contain("3 extra drams if both marked banks stay intact"));
            else Assert.That(text, Does.Not.Contain("marked bank").And.Not.Contain("extra drams"));
        }

        [Test]
        public void SumpholdDeliveryPreviewKeepsTheBankBonusConditional()
        {
            var b = Bind("sumphold-oil");
            StandBy(b.zone, b.recipient);
            Assert.True(b.request.TryAct(player, b.zone, "accept"));

            var blocked = DeliveryRow(b.recipient);
            Assert.That(blocked.DisabledReason, Does.Contain("12 drams").And.Contain("3 extra drams")
                .And.Contain("if both marked banks"));
            Assert.That(blocked.Display, Does.Contain("sealed lamp-oil consignment"));
        }

        // Extraction is optional. Once the one-shot local source is gone the
        // request stays playable with outside goods, but must not promise a vein.
        [Test] public void RemovedSupplySourceGetsTruthfulNoteAndBroughtGoodsStillComplete()
        {
            var d=RegionalSituations.Find("morrowfast-iron"); var source=manager.GetZone(d.SourceZoneId);
            Assert.IsTrue(source.RemoveEntity(Source(source,d.Id)));
            var b=Bind(d.Id); StandBy(b.zone,b.recipient); MessageLog.Clear();
            Assert.IsTrue(b.request.TryAct(player,b.zone,"accept"));
            string note=string.Join(" ",RegionalSituationNotes.Read(player)).ToLowerInvariant();
            Assert.IsTrue(note.Contains("exhausted")||note.Contains("unavailable")||note.Contains("gone")||note.Contains("no longer"),
                "The note must disclose that the recorded local source is gone.");
            Assert.That(OnlyDelivery("find").Stages[0].Label, Does.Contain("Any source").And.Not.Contain("Try "));
            Assert.IsTrue(note.Contains("bought")||note.Contains("traded")||note.Contains("already carried"));
            Assert.IsFalse(source.GetAllEntities().Any(e=>e.ID==RegionalSituations.SourceId(d,Seed)));
            Carry(d.ItemBlueprint,d.ItemCount); Assert.IsTrue(b.request.TryAct(player,b.zone,"deliver"));
        }

        // Coordinates complement actual names rather than blueprint identifiers.
        // Display strings are sourced from real native owners/items, not invented
        // spelling. A generic merchant's own native display name is acceptable.
        [Test] public void NotesNameNativeGoodsActualRecipientAndDestinationTown()
        {
            foreach(var d in RegionalSituations.Definitions)
            {
                var b=Bind(d.Id); StandBy(b.zone,b.recipient);
                Assert.IsTrue(b.request.TryAct(player,b.zone,"accept"));
                string note=RegionalSituationNotes.Read(player).Single(n=>n.StartsWith(d.Title,StringComparison.Ordinal));
                string lower=note.ToLowerInvariant();
                StringAssert.Contains(b.recipient.GetDisplayName().ToLowerInvariant(),lower,d.Id+" recipient");
                var at=WorldMap.FromZoneID(d.RecipientZoneId); var town=manager.WorldMap.GetPOI(at.x,at.y);
                StringAssert.Contains(town.Name.ToLowerInvariant(),lower,d.Id+" town");
                StringAssert.Contains(Display(d.RewardBlueprint),lower,d.Id+" reward");
                if(d.Kind==RegionalSituationKind.Supply)StringAssert.Contains(Display(d.ItemBlueprint),lower,d.Id+" goods");
                Assert.IsFalse(note.Contains(d.RewardBlueprint),"Do not show internal reward blueprint IDs.");
            }
        }

        // Transaction failure after the Part handled delivery rolls back real
        // payment. A success message/diagnostic must not survive that rollback.
        // The successful control pins that committed work still gets its receipt.
        [TestCase(false)][TestCase(true)]
        public void PostActionFailureCannotPublishSuccessfulDeliveryReceipt(bool throws)
        {
            var b=Bind("gantry-grain"); StandBy(b.zone,b.recipient);
            Assert.IsTrue(b.request.TryAct(player,b.zone,"accept")); Carry("Emberwheat",2);
            var hook=new ReceiptProbe{Throw=throws}; player.AddPart(hook);
            MessageLog.Clear(); Diag.ResetAll(); Diag.SetChannel("quest",true);
            var result=InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(b.recipient,"RegionalRequest:deliver"),player,b.zone);
            Assert.AreEqual(!throws,result.Success); Assert.AreEqual(1,hook.Calls);
            int applied=DiagQuery.Count(new DiagQuery.Filter{Category="quest",Kind="RegionalRequestApplied",Actor=player.ID,Target=b.recipient.ID}).Count;
            Assert.AreEqual(throws?0:1,applied,"Only committed actions may publish an applied receipt.");
            bool announced=MessageLog.GetMessages().Any(m=>m.IndexOf("Delivered:",StringComparison.OrdinalIgnoreCase)>=0);
            Assert.AreEqual(!throws,announced,"The player must not be told that a rolled-back delivery succeeded.");
            Assert.AreEqual(throws?2:0,Units(player,"Emberwheat")); Assert.AreEqual(!throws,b.request.Completed);
        }
        private sealed class ReceiptProbe:Part
        {
            public override string Name=>"RegionalReceiptProbe";
            public bool Throw; public int Calls;
            public override bool HandleEvent(GameEvent e)
            {
                if(e.ID=="AfterInventoryAction") { Calls++; if(Throw)throw new InvalidOperationException("Regional receipt probe"); }
                return true;
            }
        }
        private string Display(string blueprint)=>factory.CreateEntity(blueprint).GetPart<RenderPart>().DisplayName.ToLowerInvariant();
        private InventoryAction DeliveryRow(Entity recipient) => WorldInteractionSystem.GatherActions(recipient, player)
            .Single(action => action.Name == "RegionalRequestDeliver");
        private InventoryAction AcceptRow(Entity recipient) => WorldInteractionSystem.GatherActions(recipient, player)
            .Single(action => action.Name == "RegionalRequestAccept");
        private (Zone zone, Entity recipient, RegionalRequestPart request) Bind(string id)
        {
            var d = RegionalSituations.Find(id); Assert.NotNull(d, id);
            var z = manager.GetZone(d.RecipientZoneId);
            var matches = z.GetAllEntities().Where(e => e.GetPart<RegionalRequestPart>()?.DefinitionId == id).ToArray();
            Assert.AreEqual(1, matches.Length, "Native recipient binding " + id);
            return (z, matches[0], matches[0].GetPart<RegionalRequestPart>());
        }

        private static Entity Source(Zone zone, string id)
        {
            string sourceId = RegionalSituations.SourceId(RegionalSituations.Find(id), Seed);
            var owners = zone.GetAllEntities().Where(e => e.ID == sourceId).ToArray();
            Assert.AreEqual(1, owners.Length, "Actual generated primary source for " + id);
            return owners[0];
        }

        private void StandBy(Zone zone, Entity owner)
        {
            var at = zone.GetEntityCell(owner); Assert.NotNull(at);
            var standing = CinderholdCompositionTests.Neighbors(at.X, at.Y)
                .Select(p => zone.GetCell(p.x, p.y)).FirstOrDefault(c => c != null && !c.BlocksMovement());
            Assert.NotNull(standing, "Native recipient needs a standing frontage.");
            MovePlayer(zone, standing.X, standing.Y);
        }

        private void MovePlayer(Zone zone, int x, int y)
        {
            if (playerZone != null) Assert.IsTrue(playerZone.RemoveEntity(player));
            Assert.IsTrue(zone.AddEntity(player, x, y)); playerZone = zone;
            manager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
        }

        private void Carry(string blueprint, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var item = factory.CreateEntity(blueprint); Assert.NotNull(item, blueprint);
                Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(item), blueprint);
            }
        }

        private static int Units(Entity owner, string blueprint) => owner.GetPart<InventoryPart>().Objects
            .Where(e => e.BlueprintName == blueprint && ReferenceEquals(e.GetPart<PhysicsPart>()?.InInventory, owner))
            .Sum(e => Math.Max(0, e.GetPart<StackerPart>()?.StackCount ?? 1));
    }
}
