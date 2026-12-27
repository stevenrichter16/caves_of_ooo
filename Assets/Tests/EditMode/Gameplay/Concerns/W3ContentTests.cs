using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// W3 (Docs/PLACE-WORK-AND-PROGRESSION.md, content waves): the tier-3 concerns of the
    /// First Tent, the Last Counter and Cinderhold, every approach played end to end
    /// through the real conversation, cloth, site, document, foe, supply and consequence
    /// systems. The First Tent's Host approach is settled by the sworn player's own cloth.
    /// </summary>
    public sealed class W3ContentTests
    {
        static EntityFactory factory;
        StoryletPart storylets;
        Entity player;
        int turn = 10;
        internal const string FirstTentZone = "Overworld.5.17.0", WellmeetZone = "Overworld.8.16.0", TallyZone = "Overworld.10.14.0",
            CounterZone = "Overworld.18.18.0", OldCounterZone = "Overworld.19.18.0", CinderZone = "Overworld.6.6.0",
            NorthFieldZone = "Overworld.6.5.0", MorrowfastZone = "Overworld.3.6.0";

        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }
        [SetUp] public void Setup()
        {
            PlaceSiteCatalog.Reset(); PlaceConditionCatalog.Reset(); ReadableDocumentCatalog.ResetForTests();
            StoryletRegistry.Reset(); ConcernRegistry.LoadAll();
            MessageLog.Clear(); Diag.ResetAll(); ConversationActions.Factory = factory; PlayerReputation.Reset();
            FactionManager.Initialize(Resources.Load<TextAsset>("Content/Data/Factions").text);
            SkillRegistry.ResetForTests(); SkillRegistry.EnsureInitialized();
            storylets = new StoryletPart(); StoryletPart.Current = storylets;
            NarrativeStatePart.Current = new NarrativeStatePart();
            new SettlementManager(() => turn, id => PlaceSiteCatalog.PlaceAt(id) is string name ? new PointOfInterest(POIType.Village, name) : null);
            player = factory.CreateEntity("Player"); StoryletPart.LocalPlayer = player;
            TradeSystem.SetDrams(player, 300);
        }
        [TearDown] public void Cleanup()
        {
            ConversationManager.EndConversation(); PlaceSiteCatalog.Reset(); PlaceConditionCatalog.Reset();
            StoryletRegistry.Reset(); ConcernRegistry.Reset(); StoryletPart.Current = null; StoryletPart.LocalPlayer = null;
            NarrativeStatePart.Current = null; SettlementManager.ResetCurrent(); ConversationActions.Factory = null;
            SkillRegistry.ResetForTests();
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
        void Take(Entity speaker, NodeData n, string text) => Assert.True(ConversationActions.TryExecuteAll(Choice(n, text).Actions, speaker, player), text);
        NodeData Status(Entity owner, string id) => ConcernConversation.BuildNode("status|" + id, owner, player);
        static Entity[] Foes(Zone zone) => zone.GetAllEntities().Where(e => e.GetProperty(ConcernWorld.FoeProperty) != null).ToArray();
        void KillAll(Zone zone) { foreach (var f in Foes(zone)) f.FireEvent(GameEvent.New("Died")); Tick(); }
        static Entity Guest(Zone zone) => zone.GetAllEntities().FirstOrDefault(e => e.GetProperty(ConcernWorld.GuestProperty) != null);
        void Swear(Entity host) { H1OathTests.Like("TentRight"); Assert.IsNull(TentRightOath.Swear(player, host)); }
        bool Extend(Zone zone, Entity target)
        {
            var at = zone.GetEntityPosition(target);
            zone.MoveEntity(player, at.x - 1 >= 2 ? at.x - 1 : at.x + 1, at.y);
            var skill = player.GetPart<SkillsPart>().GetSkill(TentRightOath.PowerClass)
                ?? (BaseSkillPart)new Hospitality_ExtendCloth();
            if (!player.GetPart<SkillsPart>().HasSkill(TentRightOath.PowerClass)) player.GetPart<SkillsPart>().AddSkill(skill);
            return skill.OnCommand(new SkillEventContext { Attacker = player, Zone = zone, TargetCell = zone.GetEntityCell(target) });
        }

        // ════════════════ the wave as a whole ════════════════

        [Test] public void EveryWaveConcernIsTierThreeInItsPlaceAndLintsClean()
        {
            foreach (var id in new[] { "firsttent.clan", "lastcounter.retreat", "cinderhold.pump" })
            {
                var c = ConcernRegistry.Get(id);
                Assert.NotNull(c, id);
                Assert.AreEqual(3, c.Tier, id);
                var place = WorldMapAuthoring.Places.First(p => p.Name == c.Place);
                Assert.AreEqual(3, WorldMapAuthoring.TierAt(place.X, place.Y), id + " sits at a tier-3 place");
                CollectionAssert.IsEmpty(ConcernRegistry.Lint(c, factory), id);
                Assert.GreaterOrEqual(c.Reward.XP, 2000, id + " pays its share of the tier-3 budget");
            }
        }

        // ════════════════ the First Tent: the clan at the poles ════════════════

        sealed class DeclineCloth : Part
        {
            public override string Name => "DeclineCloth";
            public override bool HandleEvent(GameEvent e) =>
                e.ID != "BeforeApplyEffect" || !(e.GetParameter<Effect>("Effect") is UnderTheClothEffect);
        }

        [Test] public void TheCarrierIsPresentWhenTheTravelerAgreesAndHasNoPreviousClock()
        {
            var tent = Place(FirstTentZone, "TentRightHost");
            var host = Who(tent, "TentRightHost");
            Assert.IsNull(Guest(tent));
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            var carrier = Guest(tent);
            Assert.NotNull(carrier, "No trip out of town should be required");
            Assert.IsNull(carrier.GetEffect<UnderTheClothEffect>());
            Assert.AreSame(tent, carrier.GetPart<BrainPart>().CurrentZone);
            var at = tent.GetEntityCell(carrier);
            Assert.LessOrEqual(Math.Max(Math.Abs(at.X - 12), Math.Abs(at.Y - 10)), 1);
            var work = ConcernRegistry.Get("firsttent.clan");
            var approach = work.Approaches.Single(a => a.HasHost);
            StringAssert.Contains("Extend the Cloth", approach.Label);
            StringAssert.Contains("Extend the Cloth", approach.Objective);
            StringAssert.DoesNotContain("when mine ends", approach.Label);
            StringAssert.DoesNotContain("four days ago", work.Pitch);
            StringAssert.DoesNotContain("third day ends", approach.Objective);
            ConcernWorld.OnZoneEntered(player, tent);
            Assert.AreSame(carrier, tent.GetAllEntities().Single(e => e.GetProperty(ConcernWorld.GuestProperty) != null));
        }

        [Test] public void OlderOpenWorkGetsOneScheduledGuestAndNeverReplacesHer()
        {
            var tent = Place(FirstTentZone, "TentRightHost");
            var host = Who(tent, "TentRightHost");
            var turns = new TurnManager();
            turns.AddEntity(player);
            // Simulate a save made after accepting but before an arrival placed the carrier.
            ConversationActions.Factory = null;
            try { Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan")); }
            finally { ConversationActions.Factory = factory; }
            Assert.IsNull(Guest(tent));
            Assert.AreEqual(0, ConcernWorld.RestoreWaitingGuests(player, new Zone(WellmeetZone), turns));
            Assert.AreEqual(1, ConcernWorld.RestoreWaitingGuests(player, tent, turns));
            var guest = Guest(tent);
            Assert.NotNull(guest);
            Assert.True(turns.IsRegistered(guest));
            Assert.AreSame(tent, guest.GetPart<BrainPart>().CurrentZone);
            Assert.AreEqual(0, ConcernWorld.RestoreWaitingGuests(player, tent, turns));
            Assert.AreSame(guest, Guest(tent));
            tent.RemoveEntity(guest);
            turns.RemoveEntity(guest);
            Assert.AreEqual(0, ConcernWorld.RestoreWaitingGuests(player, tent, turns));
            Assert.IsNull(Guest(tent));
        }

        [Test] public void ARefusedOathCannotSettleTheJobOrPromiseProtection()
        {
            var tent = Place(FirstTentZone, "TentRightHost");
            var host = Who(tent, "TentRightHost");
            Swear(host);
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            ConcernWorld.OnZoneEntered(player, tent);
            var guest = Guest(tent);
            var veto = new DeclineCloth();
            guest.AddPart(veto);
            int before = PlayerReputation.Get("TentRight");
            MessageLog.Clear();
            Assert.False(Extend(tent, guest));
            Assert.IsNull(guest.GetEffect<UnderTheClothEffect>());
            Assert.False(MessageLog.GetRecent(5).Any(m => m.Contains("takes the hem")));
            Assert.AreEqual(0, NarrativeStatePart.Current.GetFact(ConcernRegistry.HostedFact("firsttent.clan", "host")));
            Tick();
            Assert.AreEqual(0, Approach("firsttent.clan"));
            Assert.AreEqual(before, PlayerReputation.Get("TentRight"));
            guest.RemovePart(veto);
            Assert.True(Extend(tent, guest));
            Tick();
            Assert.AreEqual(1, Approach("firsttent.clan"));
            Assert.AreEqual(before + 10, PlayerReputation.Get("TentRight"));
        }

        [Test] public void ASwornHostTakesTheCarrierUnderTheirOwnCloth()
        {
            var tent = Place(FirstTentZone, "TentRightHost"); var host = Who(tent, "TentRightHost");
            Swear(host);
            int standing = PlayerReputation.Get("TentRight");
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            Assert.NotNull(Guest(tent), "the carrier is present before leaving the conversation");
            ConcernWorld.OnZoneEntered(player, tent, arriving: true);
            var carrier = Guest(tent);
            Assert.NotNull(carrier);
            Assert.AreEqual("the salt-carrier", carrier.GetDisplayName());
            Assert.True(Extend(tent, carrier));
            Assert.AreEqual(player.ID, carrier.GetEffect<UnderTheClothEffect>().HostId);
            Tick(); Assert.AreEqual(1, Approach("firsttent.clan"));
            Assert.True(Holds(FirstTentZone, "FirstTent.CarriedOut"));
            Assert.AreEqual(standing + 10, PlayerReputation.Get("TentRight"));
            Assert.IsNull(ConcernConversation.Report(host, player, "firsttent.clan"));
            Assert.AreEqual(standing + 20, PlayerReputation.Get("TentRight"), "and the reward's standing on top");
            StringAssert.Contains("second cloth", PlaceConsequences.LineFor(WellmeetZone), "Wellmeet has heard");
        }

        [Test] public void AnUnswornPlayerCannotTakeHerAndNoOtherGuestCounts()
        {
            var tent = Place(FirstTentZone, "TentRightHost", "Villager"); var host = Who(tent, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            ConcernWorld.OnZoneEntered(player, tent, arriving: true);
            var carrier = Guest(tent);
            Assert.False(Extend(tent, carrier), "counter-check: the power without the oath is empty");
            Tick(); Assert.AreEqual(0, Approach("firsttent.clan"));
            Swear(host);
            var stranger = tent.GetAllEntities().First(e => e.BlueprintName == "Villager" && e != carrier);
            Assert.True(Extend(tent, stranger));
            Tick(); Assert.AreEqual(0, Approach("firsttent.clan"), "counter-check: hosting someone else settles nothing");
        }

        [Test] public void TheCarrierIsPlacedOnceAndNotReplacedIfSheDies()
        {
            var tent = Place(FirstTentZone, "TentRightHost"); var host = Who(tent, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            ConcernWorld.OnZoneEntered(player, tent, arriving: true);
            ConcernWorld.OnZoneEntered(player, tent, arriving: true);
            Assert.AreEqual(1, tent.GetAllEntities().Count(e => e.GetProperty(ConcernWorld.GuestProperty) != null), "one carrier, however often you arrive");
            tent.RemoveEntity(Guest(tent));
            ConcernWorld.OnZoneEntered(player, tent, arriving: true);
            Assert.IsNull(Guest(tent), "a carrier who is gone stays gone; the other ways remain");
        }

        [Test] public void TheClanIsPaidForTheSalt()
        {
            var tent = Place(FirstTentZone, "TentRightHost"); var host = Who(tent, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            Take(host, Status(host, "firsttent.clan"), "120 drams");
            Assert.AreEqual(180, TradeSystem.GetDrams(player));
            Tick(); Assert.AreEqual(2, Approach("firsttent.clan"));
            Assert.True(Holds(FirstTentZone, "FirstTent.ContractPaid")); Assert.False(Holds(FirstTentZone, "FirstTent.CarriedOut"));
            StringAssert.Contains("noted the rate", PlaceConsequences.LineFor(TallyZone), "Tally approves, in its way");
        }

        [Test] public void TheClanCannotBePaidShort()
        {
            var tent = Place(FirstTentZone, "TentRightHost"); var host = Who(tent, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            TradeSystem.SetDrams(player, 119);
            Assert.False(ConversationActions.TryExecuteAll(Choice(Status(host, "firsttent.clan"), "120 drams").Actions, host, player));
            Tick(); Assert.AreEqual(0, Approach("firsttent.clan")); Assert.AreEqual(119, TradeSystem.GetDrams(player));
        }

        [Test] public void TheFirstCordIsReadToTheClan()
        {
            var tent = Place(FirstTentZone, "TentRightHost"); var host = Who(tent, "TentRightHost");
            Assert.IsNull(ConcernConversation.Accept(host, player, "firsttent.clan"));
            ConcernWorld.OnZoneEntered(player, tent, arriving: true);
            ReadPlaced(tent, "firsttent-cord");
            Tick(); Assert.AreEqual(3, Approach("firsttent.clan"));
            Assert.True(Holds(FirstTentZone, "FirstTent.PrecedentRead"));
            StringAssert.Contains("brother", ReadableDocumentCatalog.Get("firsttent-cord").Text, "the precedent is the oath over blood");
        }

        // ════════════════ the Last Counter: the third retreat ════════════════

        [Test] public void TheFirstCountersLedgerLiesInTheEmptyPostNotAtTheCounter()
        {
            var counter = Place(CounterZone, "SaccharineEnvoy"); var envoy = Who(counter, "SaccharineEnvoy");
            Assert.IsNull(ConcernConversation.Accept(envoy, player, "lastcounter.retreat"));
            ConcernWorld.OnZoneEntered(player, counter, arriving: true);
            Assert.False(counter.GetAllEntities().Any(e => e.GetPart<ReadableDocumentPart>()?.DocumentId == "lastcounter-ledger"),
                "counter-check: the ledger is not at the Counter itself");
            var old = Visit(OldCounterZone);
            ReadPlaced(old, "lastcounter-ledger");
            Tick(); Assert.AreEqual(1, Approach("lastcounter.retreat"));
            Assert.True(Holds(CounterZone, "LastCounter.LedgerRead"));
            MoveTo(counter);
            string line = ConcernConversation.BuildNode("report|lastcounter.retreat", envoy, player).Text;
            StringAssert.Contains("ledger", line);
            StringAssert.Contains("usual rates", line);
            StringAssert.DoesNotContain("150 drams", line);
            StringAssert.DoesNotContain("paid", line);
            Assert.AreEqual(1.0, PlaceConsequences.PriceModifier(envoy), 1e-9);
            StringAssert.Contains("rate is under review", PlaceConsequences.LineFor(TallyZone));
        }

        [Test] public void WhatNestsInTheFirstCounterIsCleared()
        {
            var counter = Place(CounterZone, "SaccharineEnvoy"); var envoy = Who(counter, "SaccharineEnvoy");
            var pitch = ConcernConversation.BuildNode("pitch|lastcounter.retreat", envoy, player);
            StringAssert.Contains("buy panacea or a warded cloak here", pitch.Text);
            Assert.IsNull(ConcernConversation.Accept(envoy, player, "lastcounter.retreat"));
            StringAssert.Contains("buy panacea or a warded cloak here", Status(envoy, "lastcounter.retreat").Text);
            Assert.AreEqual(OldCounterZone, ConcernWorld.SiteOf("lastcounter.retreat", "road"), "it nests in the first abandoned counter");
            var old = Visit(OldCounterZone);
            Assert.AreEqual(2, Foes(old).Count(f => f.BlueprintName == "DuneLurker"));
            Assert.AreEqual(1, Foes(old).Count(f => f.BlueprintName == "BrittleHound"));
            KillAll(old);
            Assert.AreEqual(2, Approach("lastcounter.retreat"));
            Assert.True(Holds(CounterZone, "LastCounter.Held"));
            MoveTo(counter);
            PlaceConsequences.OnZoneEntered(player, counter, arriving: true);
            string line = ConcernConversation.BuildNode("report|lastcounter.retreat", envoy, player).Text;
            StringAssert.Contains("cleared", line);
            StringAssert.Contains("panacea", line);
            StringAssert.DoesNotContain("150 drams", line);
            Assert.GreaterOrEqual(ConcernItems.CountCarried(envoy, "Panacea"), 1, "expedition goods on the shelf");
            Assert.GreaterOrEqual(ConcernItems.CountCarried(envoy, "WardedCloak"), 1);
            Assert.AreEqual(0.95, PlaceConsequences.PriceModifier(envoy), 1e-9);
        }

        [Test] public void TheCounterCanBePaidToStayAndPassesTheSurchargeOn()
        {
            var counter = Place(CounterZone, "SaccharineEnvoy"); var envoy = Who(counter, "SaccharineEnvoy");
            Assert.IsNull(ConcernConversation.Accept(envoy, player, "lastcounter.retreat"));
            Take(envoy, Status(envoy, "lastcounter.retreat"), "continuity surcharge");
            Assert.AreEqual(150, TradeSystem.GetDrams(player));
            Tick(); Assert.AreEqual(3, Approach("lastcounter.retreat"));
            Assert.True(Holds(CounterZone, "LastCounter.Underwritten"));
            string line = ConcernConversation.BuildNode("report|lastcounter.retreat", envoy, player).Text;
            StringAssert.Contains("150 drams", line);
            StringAssert.Contains("10%", line);
            Assert.AreEqual(1.1, PlaceConsequences.PriceModifier(envoy), 1e-9, "you paid for it, so you pay for it");
        }

        [Test] public void TheCounterDisclosesTheHigherLocalRateBeforeAnyPayment()
        {
            const string job = "lastcounter.retreat";
            var counter = Place(CounterZone, "SaccharineEnvoy");
            var envoy = Who(counter, "SaccharineEnvoy");
            var pitch = ConcernConversation.BuildNode("pitch|" + job, envoy, player);
            StringAssert.Contains("150 drams", pitch.Text);
            StringAssert.Contains("10%", pitch.Text);
            Assert.IsNull(ConcernConversation.Accept(envoy, player, job));
            var payment = Choice(Status(envoy, job), "continuity surcharge");
            StringAssert.Contains("150 drams", payment.Text);
            StringAssert.Contains("higher shop prices", payment.Text);
            TradeSystem.SetDrams(player, 149);
            Assert.IsFalse(ConversationActions.TryExecuteAll(payment.Actions, envoy, player));
            Tick();
            Assert.AreEqual(149, TradeSystem.GetDrams(player));
            Assert.False(Holds(CounterZone, "LastCounter.Underwritten"));
            Assert.AreEqual(1.0, PlaceConsequences.PriceModifier(envoy), 1e-9);
        }

        // ════════════════ Cinderhold: the drowned level ════════════════

        [Test] public void ThePumpTurnsForGoodOnlyWithIronAndOak()
        {
            var town = Place(CinderZone, "Elder", "Quartermaster"); var elder = Who(town, "Elder");
            Assert.IsNull(ConcernConversation.Accept(elder, player, "cinderhold.pump"));
            Give("FireClay", 2);
            Take(elder, Status(elder, "cinderhold.pump"), "Patch the mine pump");
            Tick(); Assert.AreEqual(0, Approach("cinderhold.pump"), "clay turns it for now; it is not mended");
            Give("IronSpikeComponent", 2); Give("OakHaftComponent", 1); Give("LeatherBindingComponent", 1);
            Take(elder, Status(elder, "cinderhold.pump"), "Repair the mine pump");
            Tick(); Assert.AreEqual(1, Approach("cinderhold.pump"));
            Assert.True(Holds(CinderZone, "Cinderhold.PumpRunning"));
            Assert.AreEqual(0.95, PlaceConsequences.PriceModifier(Who(town, "Quartermaster")), 1e-9);
        }

        [Test] public void WhatCameUpAfterTheLadsIsInTheNorthField()
        {
            var town = Place(CinderZone, "Elder"); var elder = Who(town, "Elder");
            Assert.IsNull(ConcernConversation.Accept(elder, player, "cinderhold.pump"));
            Assert.AreEqual(NorthFieldZone, ConcernWorld.SiteOf("cinderhold.pump", "field"));
            var field = Visit(NorthFieldZone);
            Assert.AreEqual(3, Foes(field).Length);
            KillAll(field);
            Assert.AreEqual(2, Approach("cinderhold.pump"));
            Assert.True(Holds(CinderZone, "Cinderhold.LevelCleared"));
        }

        [Test] public void ClayingTheSeepDriesTheGroveSpringAndTheChoirNotices()
        {
            var town = Place(CinderZone, "Elder"); var elder = Who(town, "Elder");
            Assert.IsNull(ConcernConversation.Accept(elder, player, "cinderhold.pump"));
            Give("FireClay", 4);
            Assert.True(town.MoveEntity(player, 11, 10));
            Assert.True(ConversationManager.StartConversation(elder, player));
            Assert.IsNull(ConcernConversation.Open(elder, player, "status|cinderhold.pump"));
            ConversationManager.RefreshVisibleChoices();
            int choice = ConversationManager.VisibleChoices.ToList().FindIndex(row => row.Text.Contains("Give 4 fire clay"));
            Assert.That(choice, Is.GreaterThanOrEqualTo(0));
            Assert.True(ConversationManager.SelectChoice(choice));
            Tick(); Assert.AreEqual(3, Approach("cinderhold.pump"));
            Assert.True(Holds(CinderZone, "Cinderhold.Sealed"));
            Assert.AreEqual(-3, PlayerReputation.Get("RotChoir"));
            StringAssert.Contains("trickle", PlaceConsequences.LineFor(MorrowfastZone), "Morrowfast has heard");
        }

        [Test]
        public void MixedLiningClaySealsTheSameSeepWithoutReplacingTheSmithsCurrentLot()
        {
            var previousTraderFactory = TraderPart.Factory;
            var previousRestockFactory = TraderRestockSystem.Factory;
            try
            {
                TraderPart.Factory = null;
                TraderRestockSystem.Factory = factory;
                var town = Place(CinderZone, "Elder", "Weaponsmith");
                var elder = Who(town, "Elder");
                var smith = Who(town, "Weaponsmith");
                TradeSystem.SetDrams(smith, 100);
                Assert.True(MerchantStockService.Reconcile(smith, town, turn));
                var lot = smith.GetPart<MerchantStockPart>();
                var openingSpecials = lot.Specials.ToArray();
                int openingTick = lot.LastSpecialTick;
                Assert.That(openingSpecials, Has.Length.EqualTo(2));
                Assert.False(lot.BonusApplied);

                Assert.True(town.MoveEntity(player, 11, 10));
                foreach (var owner in new[] { player, elder })
                {
                    var cell = town.GetEntityCell(owner);
                    cell.IsVisible = cell.Explored = true;
                }
                Assert.IsNull(ConcernConversation.Accept(elder, player, "cinderhold.pump"));
                var pack = player.GetPart<InventoryPart>();
                var fireClay = factory.CreateEntity("FireClay");
                var preparedClay = factory.CreateEntity("PreparedLiningClay");
                fireClay.GetPart<StackerPart>().StackCount = 2;
                preparedClay.GetPart<StackerPart>().StackCount = 2;
                Assert.True(pack.AddObject(fireClay));
                Assert.True(pack.AddObject(preparedClay));
                Assert.True(ConversationManager.StartConversation(elder, player));
                Assert.IsNull(ConcernConversation.Open(elder, player, "status|cinderhold.pump"));
                ConversationManager.RefreshVisibleChoices();

                var choices = ConversationManager.VisibleChoices.ToList();
                int handover = choices.FindIndex(choice => choice.Text.Contains("Give 2 fire clay + 2 prepared lining clay"));
                Assert.That(handover, Is.GreaterThanOrEqualTo(0), "The two grades together meet the hand-seal bill.");
                Assert.True(ConversationManager.SelectChoice(handover));
                Assert.False(pack.Contains(fireClay));
                Assert.False(pack.Contains(preparedClay));
                Assert.IsNull(fireClay.GetPart<PhysicsPart>().InInventory);
                Assert.IsNull(preparedClay.GetPart<PhysicsPart>().InInventory);
                Assert.False(Holds(CinderZone, "Cinderhold.Sealed"));

                Tick();
                Assert.AreEqual(3, Approach("cinderhold.pump"));
                Assert.True(Holds(CinderZone, "Cinderhold.Sealed"));
                Assert.AreEqual(-3, PlayerReputation.Get("RotChoir"));
                Assert.AreSame(lot, smith.GetPart<MerchantStockPart>());
                Assert.AreEqual(openingTick, lot.LastSpecialTick);
                CollectionAssert.AreEqual(openingSpecials, lot.Specials);
                Assert.False(lot.BonusApplied);
            }
            finally
            {
                TraderPart.Factory = previousTraderFactory;
                TraderRestockSystem.Factory = previousRestockFactory;
            }
        }

        [Test]
        public void ASeepQuoteRejectsAReplacementOfOneExactStackAndCanBeQuotedAgain()
        {
            var town = Place(CinderZone, "Elder");
            var elder = Who(town, "Elder");
            Assert.True(town.MoveEntity(player, 11, 10));
            foreach (var owner in new[] { player, elder })
            {
                var cell = town.GetEntityCell(owner);
                cell.IsVisible = cell.Explored = true;
            }
            Assert.IsNull(ConcernConversation.Accept(elder, player, "cinderhold.pump"));
            var pack = player.GetPart<InventoryPart>();
            var fireClay = factory.CreateEntity("FireClay");
            var preparedClay = factory.CreateEntity("PreparedLiningClay");
            var replacement = factory.CreateEntity("PreparedLiningClay");
            foreach (var stack in new[] { fireClay, preparedClay, replacement })
                stack.GetPart<StackerPart>().StackCount = 2;
            Assert.True(pack.AddObject(fireClay));
            Assert.True(pack.AddObject(preparedClay));
            Assert.True(ConversationManager.StartConversation(elder, player));
            OpenStatus();
            var oldQuote = ConversationManager.VisibleChoices.Single(IsMaterialQuote);
            string oldToken = oldQuote.Actions.Single(action => action.Key == ConcernConversation.MaterialSupplyAction).Value;

            Assert.True(pack.RemoveObject(preparedClay));
            replacement.ID = preparedClay.ID;
            Assert.True(pack.AddObject(replacement));
            Assert.False(ConversationActions.TryExecuteAll(oldQuote.Actions, elder, player));
            CollectionAssert.IsSubsetOf(new[] { fireClay, replacement }, pack.Objects);
            Assert.AreEqual(2, fireClay.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, replacement.GetPart<StackerPart>().StackCount);
            Assert.IsNull(preparedClay.GetPart<PhysicsPart>().InInventory);
            Tick();
            Assert.AreEqual(0, Approach("cinderhold.pump"));
            Assert.False(Holds(CinderZone, "Cinderhold.Sealed"));

            OpenStatus();
            var visible = ConversationManager.VisibleChoices.ToList();
            int freshIndex = visible.FindIndex(IsMaterialQuote);
            Assert.That(freshIndex, Is.GreaterThanOrEqualTo(0));
            string freshToken = visible[freshIndex].Actions.Single(action => action.Key == ConcernConversation.MaterialSupplyAction).Value;
            Assert.AreNotEqual(oldToken, freshToken);
            Assert.True(ConversationManager.SelectChoice(freshIndex));
            Assert.False(pack.Contains(fireClay));
            Assert.False(pack.Contains(replacement));
            Tick();
            Assert.AreEqual(3, Approach("cinderhold.pump"));
            Assert.True(Holds(CinderZone, "Cinderhold.Sealed"));

            void OpenStatus()
            {
                Assert.IsNull(ConcernConversation.Open(elder, player, "status|cinderhold.pump"));
                ConversationManager.RefreshVisibleChoices();
            }

            static bool IsMaterialQuote(ChoiceData choice)
                => choice.Actions?.Any(action => action.Key == ConcernConversation.MaterialSupplyAction) == true;
        }

        const string GantryBowlZone = "Overworld.7.8.0", GantryBowlConcern = "gantry.cloth";
        const string GantryBowlFilled = "Gantry.GuestBowlFilled";

        [TestCase(false)]
        [TestCase(true)]
        public void GantryGuestBowlAcceptsAQuotedMixOrFourApplesAndPaysOnlyOnce(bool allApples)
        {
            var (host, manager) = EnterGantryBowl();
            var pack = player.GetPart<InventoryPart>();
            var first = GiveBowlFood(allApples ? "Starapple" : "Emberwheat", allApples ? 4 : 2);
            var second = allApples ? null : GiveBowlFood("DriedMeat", 2);
            var kept = GiveBowlFood("RawMeat", 2);
            int experience = player.GetStat("Experience").BaseValue, drams = TradeSystem.GetDrams(player);
            var concern = ConcernRegistry.Get(GantryBowlConcern);
            OpenBowl(host);
            var quote = ConversationManager.VisibleChoices.Single(IsHandover);
            if (allApples) Assert.That(quote.Text, Does.Contain("4 starapple").IgnoreCase);
            else Assert.That(quote.Text, Does.Contain("2 emberwheat").And.Contain("2 dried meat").IgnoreCase);

            SelectBowlChoice(IsHandover);
            Assert.That(pack.Objects, Has.No.Member(first));
            if (second != null) Assert.That(pack.Objects, Has.No.Member(second));
            Assert.That(pack.Objects, Has.Member(kept));
            Assert.That(kept.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(player.GetStat("Experience").BaseValue, Is.EqualTo(experience));
            Tick();
            Assert.That(Approach(GantryBowlConcern), Is.EqualTo(2));
            Assert.True(Holds(GantryBowlZone, GantryBowlFilled));
            Assert.That(PlaceSites.Site("Gantry", "GuestPole").Stage, Is.EqualTo(RepairStage.Fouled));
            Assert.IsNull(ConcernConversation.Open(host, player, "report|" + GantryBowlConcern));
            ConversationManager.RefreshVisibleChoices();
            SelectBowlChoice(choice => choice.Actions?.Any(action => action.Key == ConcernConversation.ReportAction) == true);
            AssertPaidOnce(host);

            if (allApples) return;
            ConversationManager.EndConversation();
            var world = new Entity { ID = "gantry-bowl-native-world", BlueprintName = "World" };
            world.AddPart(storylets);
            world.AddPart(NarrativeStatePart.Current);
            using var stream = new MemoryStream();
            GameSessionState.Capture("gantry-bowl", "native", manager, null, player, world: world).Save(new SaveWriter(stream));
            stream.Position = 0;
            var saved = GameSessionState.Load(new SaveReader(stream, factory));
            player = saved.Player;
            current = saved.ZoneManager.ActiveZone;
            StoryletPart.LocalPlayer = player;
            StoryletPart.Current = storylets = saved.World.GetPart<StoryletPart>();
            NarrativeStatePart.Current = saved.World.GetPart<NarrativeStatePart>();
            host = Who(current, "TentRightHost");
            Assert.That(Approach(GantryBowlConcern), Is.EqualTo(2));
            Assert.True(Holds(GantryBowlZone, GantryBowlFilled));
            Assert.That(ConcernItems.CountCarried(player, "Emberwheat") + ConcernItems.CountCarried(player, "DriedMeat"), Is.Zero);
            Assert.That(ConcernItems.CountCarried(player, "RawMeat"), Is.EqualTo(2));
            AssertPaidOnce(host);

            void AssertPaidOnce(Entity speaker)
            {
                Assert.That(ConcernConversation.StateOf(concern, speaker, player), Is.EqualTo(ConcernConversation.State.Done));
                Assert.That(ConcernConversation.Report(speaker, player, GantryBowlConcern), Is.EqualTo("not_reportable"));
                Assert.That(player.GetStat("Experience").BaseValue, Is.EqualTo(experience + concern.Reward.XP));
                Assert.That(TradeSystem.GetDrams(player), Is.EqualTo(drams + concern.Reward.Drams));
            }
        }

        [TestCase("raw meat")]
        [TestCase("unsafe meal")]
        [TestCase("reserved meal")]
        [TestCase("contaminated meal")]
        public void GantryGuestBowlCountsOnlySafeUnreservedFood(string excluded)
        {
            var (host, _) = EnterGantryBowl();
            GiveBowlFood("Starapple", 3);
            var other = GiveBowlFood(excluded == "raw meat" ? "RawMeat" : "DriedMeat", 1);
            if (excluded == "unsafe meal") other.GetPart<FoodPart>().Healing = "-1d4";
            if (excluded == "reserved meal") other.AddPart(new LocalPorterReservationPart { OrderID = "existing-order" });
            if (excluded == "contaminated meal") Assert.True(other.ApplyEffect(new AcidicEffect(.4f), player, current));

            OpenBowl(host);
            Assert.That(ConversationManager.VisibleChoices.Any(IsHandover), Is.False);
            Assert.That(ConversationManager.CurrentNode.Text, Does.Contain("3 of 4"));
            Assert.That(player.GetPart<InventoryPart>().Objects, Has.Member(other));
            Assert.False(Holds(GantryBowlZone, GantryBowlFilled));
        }

        [TestCase("")]
        [TestCase("1d6+1")]
        public void GantryGuestBowlQuotesAnOlderMealWithAHarmlessHealingValue(string healing)
        {
            var (host, _) = EnterGantryBowl();
            GiveBowlFood("Starapple", 3);
            var meal = GiveBowlFood("DriedMeat", 1);
            meal.GetPart<FoodPart>().Healing = healing;

            OpenBowl(host);
            Assert.That(ConversationManager.VisibleChoices.Single(IsHandover).Text, Does.Contain("1 dried meat"));
            SelectBowlChoice(IsHandover);
            Assert.That(player.GetPart<InventoryPart>().Objects, Has.No.Member(meal));
            Tick();
            Assert.True(Holds(GantryBowlZone, GantryBowlFilled));
        }

        [Test]
        public void GantryGuestBowlTakesALabelledPreparedMealWithoutApplyingItsBuff()
        {
            var (host, _) = EnterGantryBowl();
            GiveBowlFood("Starapple", 3);
            var meal = GiveBowlFood("RoastedHearthbulb", 1);
            meal.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Guest" });
            var health = player.GetStat("Hitpoints");
            health.BaseValue = health.Max - 10;
            int hpBefore = health.Value;
            int coldBefore = player.GetStatValue("ColdResistance");

            OpenBowl(host);
            Assert.That(ConversationManager.VisibleChoices.Single(IsHandover).Text, Does.Contain("1 roasted hearthbulb"));
            SelectBowlChoice(IsHandover);
            Assert.That(player.GetPart<InventoryPart>().Objects, Has.No.Member(meal));
            Assert.That(health.Value, Is.EqualTo(hpBefore));
            Assert.That(player.GetStatValue("ColdResistance"), Is.EqualTo(coldBefore));
            Assert.False(player.HasEffect<PreparedMealEffect>());
            Tick();
            Assert.True(Holds(GantryBowlZone, GantryBowlFilled));
        }

        [Test]
        public void GantryGuestBowlRejectsAnExactStackReplacementThenAcceptsAFreshQuote()
        {
            var (host, _) = EnterGantryBowl();
            var pack = player.GetPart<InventoryPart>();
            var grain = GiveBowlFood("Emberwheat", 2);
            var meat = GiveBowlFood("DriedMeat", 2);
            OpenBowl(host);
            var obsolete = ConversationManager.VisibleChoices.Single(IsHandover);
            Assert.True(pack.RemoveObject(meat));
            var replacement = factory.CreateEntity("DriedMeat");
            replacement.ID = meat.ID;
            replacement.GetPart<StackerPart>().StackCount = 2;
            Assert.True(pack.AddObject(replacement));

            Assert.False(ConversationActions.TryExecuteAll(obsolete.Actions, host, player));
            Assert.That(pack.Objects, Has.Member(grain));
            Assert.That(pack.Objects, Has.Member(replacement));
            Assert.That(grain.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(replacement.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Tick();
            Assert.That(Approach(GantryBowlConcern), Is.Zero);
            Assert.False(Holds(GantryBowlZone, GantryBowlFilled));

            OpenBowl(host);
            SelectBowlChoice(IsHandover);
            Assert.That(pack.Objects, Has.No.Member(grain));
            Assert.That(pack.Objects, Has.No.Member(replacement));
            Tick();
            Assert.True(Holds(GantryBowlZone, GantryBowlFilled));
        }

        [Test]
        public void ARehungGuestClothInvalidatesAnOlderBowlQuoteWithoutTakingFood()
        {
            var (host, _) = EnterGantryBowl();
            GiveBowlFood("Emberwheat", 2);
            GiveBowlFood("DriedMeat", 2);
            OpenBowl(host);
            var obsolete = ConversationManager.VisibleChoices.Single(IsHandover);
            PlaceSites.Site("Gantry", "GuestPole").Stage = RepairStage.StableRepair;

            Assert.False(ConversationActions.TryExecuteAll(obsolete.Actions, host, player));
            OpenBowl(host);
            Assert.That(ConversationManager.VisibleChoices.Any(IsHandover), Is.False);
            Assert.That(ConcernItems.CountCarried(player, "Emberwheat"), Is.EqualTo(2));
            Assert.That(ConcernItems.CountCarried(player, "DriedMeat"), Is.EqualTo(2));
            Assert.False(Holds(GantryBowlZone, GantryBowlFilled));
        }

        (Entity Host, OverworldZoneManager Manager) EnterGantryBowl()
        {
            var place = Place(GantryBowlZone, "TentRightHost");
            var manager = new OverworldZoneManager(factory, 64);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { GantryBowlZone, place } }, GantryBowlZone, null);
            manager.SetTurnProvider(() => turn);
            var host = Who(place, "TentRightHost");
            Assert.True(place.MoveEntity(player, 11, 10));
            foreach (var owner in new[] { player, host })
            {
                var cell = place.GetEntityCell(owner);
                cell.IsVisible = cell.Explored = true;
            }
            Assert.IsNull(ConcernConversation.Accept(host, player, GantryBowlConcern));
            Assert.True(ConversationManager.StartConversation(host, player));
            return (host, manager);
        }

        void OpenBowl(Entity host)
        {
            Assert.IsNull(ConcernConversation.Open(host, player, "status|" + GantryBowlConcern));
            ConversationManager.RefreshVisibleChoices();
        }

        Entity GiveBowlFood(string blueprint, int count)
        {
            var item = factory.CreateEntity(blueprint);
            item.GetPart<StackerPart>().StackCount = count;
            Assert.True(player.GetPart<InventoryPart>().AddObject(item));
            return item;
        }

        static bool IsHandover(ChoiceData choice)
            => choice.Actions?.Any(action => action.Key.StartsWith("HandConcern", StringComparison.Ordinal)) == true;

        static void SelectBowlChoice(Predicate<ChoiceData> choice)
            => Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().FindIndex(choice)));
    }
}
