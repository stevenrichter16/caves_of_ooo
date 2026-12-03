using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class FirstTentReplacementCarriageTests
    {
        const string Concern = "firsttent.clan";
        const string GuestId = "concernguest:firsttent.clan:host";
        const string Regional = "wellmeet-filters";
        const string Instance = "regional:65:wellmeet-filters";
        const string Offered = "concern.firsttent.clan.carriage.offered";
        const string Done = "concern.firsttent.clan.carriage.done";
        const string Consent = "SaltCarrierCarriageFor";
        const string Receipt = "SaltCarrierCarriageReceipt";
        const string Delivery = "RegionalRequest:deliver-carrier";
        HotbarSaveFixture scope;
        EntityFactory factory;
        GameSessionState game;
        Entity player, carrier, host, merchant, parcel;
        Zone tent, town;
        RegionalRequestPart request;
        string merchantId;
        static string PathInAssets(string path) => Path.Combine(Application.dataPath, path);
        static int Fact(string name) => NarrativeStatePart.Current.GetFact(name);
        static int Money(Entity who) => TradeSystem.GetDrams(who);
        static int Amount(Entity who, string blueprint) => who.GetPart<InventoryPart>().Objects
            .Where(e => e.BlueprintName == blueprint && e.GetPart<PhysicsPart>()?.InInventory == who)
            .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
        static bool Owns(Entity who, Entity item) => who.GetPart<InventoryPart>().Objects.Contains(item)
            && item.GetPart<PhysicsPart>()?.InInventory == who;
        ConcernConversation.State State => ConcernConversation.StateOf(ConcernRegistry.Get(Concern), host, player);

        [SetUp]
        public void StartFromUnmodifiedWorkingSave()
        {
            scope = new HotbarSaveFixture(false, false);
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(PathInAssets("Resources/Content/Blueprints/Objects.json")));
            LootTableRegistry.Initialize(File.ReadAllText(PathInAssets("Resources/Content/Data/Loot/LootTables.json")));
            ConversationActions.Factory = LoadoutPart.Factory = TraderPart.Factory = ContainerPlacementService.Factory = factory;
            ConversationManager.EndConversation();
            ConversationLoader.LoadAll();
            StoryletRegistry.Reset(); ConcernRegistry.LoadAll();
            string path = PathInAssets("../Docs/DesignLab/evidence/2026-12-03-salt-carrier/campaign-salt-working.sav.gz");
            using (var file = File.OpenRead(path))
            using (var gzip = new GZipStream(file, CompressionMode.Decompress))
                Bind(GameSessionState.Load(new SaveReader(gzip, factory)));
            Assert.AreEqual(1220, game.TurnManager.TickCount);
            Assert.AreEqual(ConcernConversation.State.Working, State);
        }

        [TearDown]
        public void Cleanup()
        {
            ConversationManager.EndConversation();
            ConcernRegistry.Reset(); StoryletRegistry.Reset();
            LootTableRegistry.ResetForTests();
            scope?.Dispose();
        }

        void Bind(GameSessionState state)
        {
            game = state; player = state.Player;
            TurnManager.World = state.World;
            NarrativeStatePart.Current = state.World.GetPart<NarrativeStatePart>();
            StoryletPart.Current = state.World.GetPart<StoryletPart>();
            StoryletPart.LocalPlayer = player;
            var active = state.ZoneManager.GetZone(state.ActiveZoneID);
            state.ZoneManager.SetActiveZone(active); SettlementRuntime.ActiveZone = active;
            tent = state.ZoneManager.GetZone(FirstTentCompositionPlan.ZoneID);
            host = tent.GetReadOnlyEntities().Single(e => e.ID == "9620");
            carrier = state.ZoneManager.CachedZones.Values.SelectMany(z => z.GetReadOnlyEntities()).Single(e => e.ID == GuestId);
            if (merchantId != null)
            {
                town = state.ZoneManager.GetZone(WellmeetCompositionPlan.ZoneID);
                merchant = town.GetReadOnlyEntities().Single(e => e.ID == merchantId);
                request = merchant.GetPart<RegionalRequestPart>();
                parcel = carrier.GetPart<InventoryPart>().Objects.Concat(player.GetPart<InventoryPart>().Objects)
                    .SingleOrDefault(e => e.ID == Instance + ":source");
            }
        }

        void RoundTrip()
        {
            ConversationManager.EndConversation();
            var state = GameSessionState.Capture(game.GameID, game.GameVersion, game.ZoneManager, game.TurnManager, player,
                world: game.World);
            using (var stream = new MemoryStream())
            {
                state.Save(new SaveWriter(stream)); stream.Position = 0;
                Bind(GameSessionState.Load(new SaveReader(stream, factory)));
            }
        }

        Zone Location(Entity actor) => game.ZoneManager.CachedZones.Values.SingleOrDefault(z => z.GetEntityCell(actor) != null);

        void Place(Entity who, Zone zone, Cell cell)
        {
            var old = Location(who);
            if (old == null) Assert.True(zone.AddEntity(who, cell.X, cell.Y));
            else if (old == zone)
            {
                if (zone.GetEntityCell(who) != cell) Assert.True(zone.MoveEntity(who, cell.X, cell.Y));
            }
            else Assert.True(old.TryTransferEntityTo(who, zone, cell.X, cell.Y));
            if (who.GetPart<BrainPart>() is BrainPart brain) brain.CurrentZone = zone;
            if (who == player)
            {
                game.ZoneManager.SetActiveZone(zone); SettlementRuntime.ActiveZone = zone;
                FieldOfView.Compute(zone, cell.X, cell.Y, 12);
            }
        }

        Cell Near(Zone zone, Entity anchor, Entity mover, Entity alsoNear = null)
        {
            var at = zone.GetEntityCell(anchor);
            return zone.Cells.Cast<Cell>().First(c => Math.Max(Math.Abs(c.X - at.X), Math.Abs(c.Y - at.Y)) == 1
                && zone.CanPlaceFootprint(mover, c.X, c.Y)
                && !c.Occupants.Any(e => e != mover && e.HasTag("Creature"))
                && (alsoNear == null || SpatialQuery.DistanceToCell(zone, alsoNear, c.X, c.Y) <= 1));
        }

        void Talk(Entity speaker)
        {
            ConversationManager.EndConversation();
            var site = Location(speaker);
            Place(player, site, Near(site, speaker, player));
            Assert.True(ConversationManager.StartConversation(speaker, player), speaker.GetDisplayName());
        }

        static bool ChoiceHas(ChoiceData c, string action, string value) =>
            c.Actions != null && c.Actions.Any(a => a.Key == action && a.Value == value);
        static bool OfferedChoice(string action, string value) =>
            ConversationManager.VisibleChoices.Any(c => ChoiceHas(c, action, value));
        static void Select(string action, string value)
        {
            var choices = ConversationManager.VisibleChoices.ToList();
            int index = choices.FindIndex(c => ChoiceHas(c, action, value));
            Assert.GreaterOrEqual(index, 0, action + "/" + value + " among " + string.Join(" | ", choices.Select(c => c.Text)));
            ConversationManager.SelectChoice(index);
        }

        void HearTerms()
        {
            Talk(host);
            Select(ConcernConversation.OpenAction, "status|" + Concern);
            Select(ConcernConversation.OpenAction, "carriage-offer|" + Concern);
            Select("SaltCarrierAgreement", "terms");
            Assert.AreEqual(1, Fact(Offered));
            ConversationManager.EndConversation();
        }

        void Recruit() => carrier.ApplyEffect(new RecruitedEffect(player), player, null);

        void Agree()
        {
            HearTerms(); Recruit(); Talk(carrier);
            Select(ConcernConversation.OpenAction, "carriage-worker|" + Concern);
            Select("SaltCarrierAgreement", "agree");
            Assert.AreEqual(player.ID, carrier.GetProperty(Consent));
            ConversationManager.EndConversation();
        }

        bool Act(Entity target, string command) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(target, command), player, Location(player)).Success;

        bool CanPayCarrier() => WorldInteractionSystem.GatherActions(merchant, player)
            .Any(a => a.Command == Delivery && !a.IsDisabled);

        void GiveParcelTo(Entity worker)
        {
            var row = WorldInteractionSystem.GatherActions(worker, player).Single(a => !a.IsDisabled
                && a.Command.StartsWith("CompanionGive|", StringComparison.Ordinal)
                && a.Command.Contains(Uri.EscapeDataString(parcel.ID)));
            Assert.True(Act(worker, row.Command));
            Assert.True(Owns(worker, parcel));
        }

        void LoadShipment()
        {
            var d = RegionalSituations.Find(Regional);
            town = game.ZoneManager.GetZone(d.RecipientZoneId);
            merchant = town.GetReadOnlyEntities().Single(e => e.GetPart<RegionalRequestPart>()?.DefinitionId == Regional);
            merchantId = merchant.ID; request = merchant.GetPart<RegionalRequestPart>();
            Place(player, town, Near(town, merchant, player));
            Assert.True(Act(merchant, "RegionalRequest:accept"));
            var pan = game.ZoneManager.GetZone(d.SourceZoneId);
            parcel = pan.GetReadOnlyEntities().Single(e => e.ID == Instance + ":source");
            Place(player, pan, pan.GetEntityCell(parcel));
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(parcel), player, pan).Success);
            Place(player, town, Near(town, merchant, player));
            Place(carrier, town, Near(town, merchant, carrier, player));
            FieldOfView.Compute(town, town.GetEntityCell(player).X, town.GetEntityCell(player).Y, 12);
            GiveParcelTo(carrier);
        }

        [Test]
        public void OldWorkingSaveRequiresBothTheHostTermsAndTheCarriersOwnAnswer()
        {
            Assert.AreEqual(0, Fact(Offered)); Assert.AreEqual(0, Fact(Done));
            Assert.IsNull(carrier.GetProperty(Consent));
            Recruit(); Talk(carrier);
            Assert.False(OfferedChoice(ConcernConversation.OpenAction, "carriage-worker|" + Concern));
            HearTerms(); Talk(carrier);
            Select(ConcernConversation.OpenAction, "carriage-worker|" + Concern);
            Assert.True(OfferedChoice("SaltCarrierAgreement", "agree"));
            Assert.IsNull(carrier.GetProperty(Consent), "opening her terms leaves her free to decline");
            ConversationManager.EndConversation(); LoadShipment();
            Assert.False(CanPayCarrier()); Assert.False(Act(merchant, Delivery)); Assert.True(Owns(carrier, parcel));
            Assert.AreEqual(0, Fact(Done)); Assert.IsFalse(request.Completed);
        }

        [Test]
        public void SignedCarrierGetsWagesAndClayOnceThenOriginalHostAcceptsTheReport()
        {
            Agree(); RoundTrip();
            Assert.AreEqual(1, Fact(Offered)); Assert.AreEqual(player.ID, carrier.GetProperty(Consent));
            Assert.AreSame(player, carrier.GetPart<BrainPart>().PartyLeader);
            LoadShipment(); Assert.True(CanPayCarrier());
            int purse = Money(player), wage = Money(carrier), sand = Amount(merchant, "SilverSand"),
                playerClay = Amount(player, "FireClay"), clay = Amount(carrier, "FireClay"), merchantMoney = Money(merchant);
            var provisions = carrier.GetPart<InventoryPart>().Objects.Where(e => e != parcel).Select(e => e.ID).ToArray();
            Assert.True(Act(merchant, Delivery));
            Assert.AreEqual(wage + 12, Money(carrier)); Assert.AreEqual(clay + 1, Amount(carrier, "FireClay"));
            Assert.AreEqual(purse, Money(player)); Assert.AreEqual(playerClay, Amount(player, "FireClay"));
            Assert.AreEqual(merchantMoney, Money(merchant)); Assert.AreEqual(sand + 2, Amount(merchant, "SilverSand"));
            CollectionAssert.IsSubsetOf(provisions, carrier.GetPart<InventoryPart>().Objects.Select(e => e.ID).ToArray());
            Assert.False(Owns(carrier, parcel)); Assert.True(request.Completed); Assert.AreEqual(1, Fact(Done));
            Assert.AreEqual(Instance, carrier.GetProperty(Receipt));
            Assert.False(CanPayCarrier()); Assert.False(Act(merchant, Delivery)); Assert.False(Act(merchant, "RegionalRequest:deliver"));
            Assert.AreEqual(wage + 12, Money(carrier)); Assert.AreEqual(sand + 2, Amount(merchant, "SilverSand"));
            RoundTrip(); Assert.True(request.Completed); Assert.AreEqual(Instance, carrier.GetProperty(Receipt));
            Assert.AreEqual(wage + 12, Money(carrier)); Assert.AreEqual(clay + 1, Amount(carrier, "FireClay"));
            Assert.AreEqual(1, Fact(Done)); Assert.IsNull(parcel); Assert.AreEqual(sand + 2, Amount(merchant, "SilverSand"));
            StoryletPart.Current.OnTickEnd(NarrativeStatePart.Current);
            Assert.AreEqual(ConcernConversation.State.Reportable, State); Assert.AreEqual(4, Fact(ConcernRegistry.ApproachFact(Concern)));
            Talk(host); Select(ConcernConversation.OpenAction, "report|" + Concern); Select(ConcernConversation.ReportAction, Concern);
            Assert.AreEqual(ConcernConversation.State.Done, State);
        }

        [TestCase("missing")] [TestCase("distant")] [TestCase("dismissed")]
        [TestCase("dead")] [TestCase("wrong carrier")] [TestCase("duplicate id")]
        public void HandoverRequiresTheLivingAgreedWorkerAndHerPhysicalParcel(string change)
        {
            Agree(); LoadShipment(); Assert.True(CanPayCarrier());
            int wage = Money(carrier), purse = Money(player), sand = Amount(merchant, "SilverSand");
            Entity cargoOwner = carrier;
            if (change == "missing") Assert.True(town.RemoveEntity(carrier));
            if (change == "distant") Place(carrier, town, town.Cells.Cast<Cell>().First(c => SpatialQuery.DistanceToCell(town, merchant, c.X, c.Y) > 8
                && town.CanPlaceFootprint(carrier, c.X, c.Y)));
            if (change == "dismissed") Assert.True(carrier.RemoveEffect(typeof(RecruitedEffect)));
            if (change == "dead") carrier.GetStat("Hitpoints").BaseValue = 0;
            if (change == "wrong carrier" || change == "duplicate id")
            {
                var other = factory.CreateEntity("Villager");
                other.Properties[ConcernWorld.GuestProperty] = "firsttent.clan|host";
                if (change == "duplicate id")
                {
                    other.ID = GuestId;
                    Place(other, tent, Near(tent, host, other));
                }
                else
                {
                    var take = WorldInteractionSystem.GatherActions(carrier, player).Single(a => a.Command.StartsWith("CompanionTake|")
                        && a.Command.Contains(Uri.EscapeDataString(parcel.ID)));
                    Assert.True(Act(carrier, take.Command));
                    Place(carrier, tent, Near(tent, host, carrier));
                    Place(other, town, Near(town, merchant, other, player));
                    other.ApplyEffect(new RecruitedEffect(player), player, null);
                    other.Properties[Consent] = player.ID;
                    GiveParcelTo(other); cargoOwner = other;
                }
            }
            Assert.False(CanPayCarrier()); Assert.False(Act(merchant, Delivery));
            Assert.True(Owns(cargoOwner, parcel)); Assert.AreEqual(purse, Money(player));
            Assert.AreEqual(wage, Money(carrier)); Assert.AreEqual(sand, Amount(merchant, "SilverSand"));
            Assert.AreEqual(0, Fact(Done)); Assert.False(request.Completed);
        }

        void OppositeSidesOfMerchant()
        {
            var counter = town.GetEntityCell(merchant);
            var places = new[] { (1, 0), (0, 1), (1, 1), (1, -1), (-1, 0), (0, -1), (-1, -1), (-1, 1) }
                .Select(d => (traveler: town.GetCell(counter.X + d.Item1, counter.Y + d.Item2),
                    worker: town.GetCell(counter.X - d.Item1, counter.Y - d.Item2)))
                .First(pair => Open(pair.traveler, player) && Open(pair.worker, carrier));
            Place(player, town, places.traveler); Place(carrier, town, places.worker);
            Assert.AreEqual(2, SpatialQuery.Distance(town, player, carrier));
            Assert.AreEqual(1, SpatialQuery.Distance(town, player, merchant));
            Assert.AreEqual(1, SpatialQuery.Distance(town, carrier, merchant));

            bool Open(Cell cell, Entity actor) => cell != null && town.CanPlaceFootprint(actor, cell.X, cell.Y)
                && !cell.Occupants.Any(e => e != actor && e.HasTag("Creature"));
        }

        [Test]
        public void OppositeSidesOfParritPermitHandoverButTheCarrierMustHearConsentDirectly()
        {
            HearTerms(); Recruit(); LoadShipment(); OppositeSidesOfMerchant();
            Assert.True(ConversationManager.StartConversation(carrier, player));
            Assert.False(OfferedChoice(ConcernConversation.OpenAction, "carriage-worker|" + Concern));
            Assert.IsNotNull(ConversationActions.ExecuteRequired("SaltCarrierAgreement", carrier, player, "agree"));
            Assert.IsNull(carrier.GetProperty(Consent)); Assert.False(CanPayCarrier());

            Talk(carrier); Select(ConcernConversation.OpenAction, "carriage-worker|" + Concern);
            Select("SaltCarrierAgreement", "agree"); ConversationManager.EndConversation();
            OppositeSidesOfMerchant();
            RoundTrip();
            Assert.True(Owns(carrier, parcel)); Assert.AreEqual(2, SpatialQuery.Distance(town, player, carrier));
            Assert.True(WorldInteractionSystem.GatherActions(merchant, player).Single(a => a.Name == "RegionalRequestDeliver").IsDisabled);
            Assert.True(CanPayCarrier());
            int purse = Money(player), wages = Money(carrier), stock = Amount(merchant, "SilverSand");
            Assert.True(Act(merchant, Delivery));
            Assert.AreEqual(wages + 12, Money(carrier)); Assert.AreEqual(purse, Money(player));
            Assert.AreEqual(stock + 2, Amount(merchant, "SilverSand")); Assert.AreEqual(1, Fact(Done));
        }

        sealed class VetoPayment : Part
        {
            public int Calls;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") { Calls++; throw new InvalidOperationException("refused replacement handover"); }
                return true;
            }
        }

        [Test]
        public void LateVetoRollsBackParcelStockWagesAndPerformanceBeforeRealRetry()
        {
            Agree(); LoadShipment(); Assert.True(CanPayCarrier());
            int wage = Money(carrier), purse = Money(player), sand = Amount(merchant, "SilverSand"), clay = Amount(carrier, "FireClay");
            string note = RegionalSituationNotes.Read(player).Single(n => n.Contains("filter-sand"));
            var observer = new VetoPayment(); player.AddPart(observer);
            try { Assert.False(Act(merchant, Delivery)); Assert.AreEqual(1, observer.Calls); }
            finally { player.RemovePart(observer); }
            Assert.True(Owns(carrier, parcel)); Assert.AreEqual(wage, Money(carrier)); Assert.AreEqual(purse, Money(player));
            Assert.AreEqual(sand, Amount(merchant, "SilverSand")); Assert.AreEqual(clay, Amount(carrier, "FireClay"));
            Assert.True(request.Accepted); Assert.False(request.Completed); Assert.AreEqual(0, Fact(Done));
            Assert.IsNull(carrier.GetProperty(Receipt)); Assert.AreEqual(ConcernConversation.State.Working, State);
            CollectionAssert.Contains(RegionalSituationNotes.Read(player), note);
            Assert.True(CanPayCarrier()); Assert.True(Act(merchant, Delivery));
            Assert.AreEqual(wage + 12, Money(carrier)); Assert.AreEqual(1, Fact(Done));
        }
    }
}
