using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;
using Application = UnityEngine.Application;

namespace CavesOfOoo.Tests
{
    public sealed class HouseDramaContinueTests
    {
        private EntityFactory _factory;
        private TurnManager _turns;
        private Entity _world;
        private SettlementManager _settlements;
        private Dictionary<string, int> _reputation;
        private List<MessageLog.Entry> _log;
        private List<string> _announcements;
        private int _flash, _serial;

        [SetUp]
        public void SetUp()
        {
            _turns = TurnManager.Active;
            _world = TurnManager.World;
            _settlements = SettlementManager.Current;
            _reputation = PlayerReputation.GetAll();
            _log = MessageLog.GetAllEntries();
            _announcements = MessageLog.GetPendingAnnouncementsSnapshot();
            _flash = MessageLog.FlashStamp;
            _serial = MessageLog.NextSerialValue;
            FactionManager.Initialize();
            ConversationManager.EndConversation();
            ConversationActions.Reset();
            ConversationPredicates.Reset();
            ConversationLoader.LoadAll();
            _factory = new EntityFactory();
            _factory.LoadBlueprints(File.ReadAllText(Path.Combine(
                Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            Bootstrap();
        }

        [TearDown]
        public void TearDown()
        {
            ConversationManager.EndConversation();
            ConversationLoader.Reset();
            HouseDramaRuntime.Reset();
            HouseDramaLoader.Reset();
            PlayerReputation.Restore(_reputation);
            MessageLog.Restore(_log, _announcements, _flash, _serial);
            TurnManager.World = _world;
            typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, _turns);
            typeof(SettlementManager).GetProperty(nameof(SettlementManager.Current)).SetValue(null, _settlements);
        }

        // Cold launch registers definitions. Only the village builder or a
        // restored session should supply active families and learned facts.
        private static void Bootstrap()
        {
            HouseDramaRuntime.Reset();
            HouseDramaLoader.LoadAll();
            foreach (var drama in HouseDramaLoader.GetAll())
                HouseDramaRuntime.RegisterDrama(drama);
        }

        private GameSessionState Fresh(string house = "Vex")
        {
            var village = new Zone("family-village");
            var player = new Entity { ID = "traveler", BlueprintName = "Player" };
            player.SetTag("Player");
            player.SetTag("Creature");
            player.AddPart(new RenderPart { DisplayName = "you" });
            player.AddPart(new InventoryPart());
            foreach (var stat in new[] { "Hitpoints", "Speed" })
                player.Statistics[stat] = new Stat { Owner = player, Name = stat, BaseValue = 100, Max = 100 };
            Assert.True(village.AddEntity(player, 1, 1));
            if (house != null)
            {
                Assert.True(new HouseDramaZoneBuilder(house).BuildZone(village, _factory, new System.Random(42)));
                Assert.True(HouseDramaRuntime.IsDramaActive(house));
            }
            var manager = new OverworldZoneManager(_factory, 42);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { village.ZoneID, village } },
                village.ZoneID, new Dictionary<string, List<ZoneConnection>>());
            var turns = new TurnManager();
            turns.RestoreSavedState(1, true, player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = player, Energy = 1000 } });
            var world = new Entity { ID = "world-" + house, BlueprintName = "World" };
            world.SetTag("WorldEntity");
            TurnManager.World = world;
            return GameSessionState.Capture(house ?? "plain", "test", manager, turns, player, world: world);
        }

        [Test]
        public void LoadingAnUnpopulatedWorldCannotIntroduceFamiliesItNeverRegistered()
        {
            HouseDramaRuntime.Reset();
            var empty = Write(Fresh(null));
            Bootstrap();
            Read(empty);
            Assert.IsEmpty(HouseDramaRuntime.GetAllDramaIds());
        }

        [TestCase(739046980, false)]
        [TestCase(739046980, true)]
        [TestCase(65, true)]
        public void EachNamedResidentHasOneHomeRegardlessOfVillageGenerationOrder(int seed, bool reverse)
        {
            var map = OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(), seed, true);
            var towns = new[] { "Overworld.10.10.0", "Overworld.12.12.0", "Overworld.7.8.0",
                "Overworld.8.16.0", "Overworld.10.14.0", "Overworld.14.9.0", "Overworld.6.6.0" };
            var families = HouseDramaRuntime.GetAllDramaIds();
            int first = ((seed ^ towns[0].GetHashCode()) & int.MaxValue) % families.Count;
            foreach (string town in reverse ? towns.Reverse() : towns.AsEnumerable()) map.GetZone(town);
            var members = towns.SelectMany(town => map.GetZone(town).GetReadOnlyEntitiesWithPart<HouseDramaPart>())
                .Select(e => e.GetPart<HouseDramaPart>()).ToList();
            CollectionAssert.AreEquivalent(families,members.Select(m => m.DramaID).Distinct());
            CollectionAssert.AllItemsAreUnique(members.Select(m => m.DramaID + "/" + m.NpcId));
            foreach (string id in families)
            {
                var residents = members.Where(m => m.DramaID == id).ToList();
                Assert.AreEqual(1,residents.Select(m => m.ParentEntity.SpatialZone).Distinct().Count());
                CollectionAssert.AreEquivalent(HouseDramaLoader.Get(id).NpcRoles.Where(r => r.Alive)
                    .Select(r => r.Id), residents.Select(m => m.NpcId));
            }
            Assert.AreEqual(families[first], map.GetZone(towns[0]).GetReadOnlyEntitiesWithPart<HouseDramaPart>()
                .First().GetPart<HouseDramaPart>().DramaID, "Preserve the existing opening family for this seed");
        }

        [Test]
        public void EarlierHouseholdsStayWhereTheyWereAndDoNotAcquireAnotherHome()
        {
            var factory = GrovelandsCompositionTests.Factory();
            var map = OverworldZoneManager.CreateDetached(factory, 64, true);
            const string earlier = "Overworld.10.14.0";
            var town = map.GetZone(earlier);
            string family = HouseDramaRuntime.HomeAt(map, TradeFounding.Sill);
            Assert.NotNull(family);
            Assert.True(new HouseDramaZoneBuilder(family).BuildZone(town,factory,new System.Random(42)));
            var existing = town.GetReadOnlyEntitiesWithPart<HouseDramaPart>().ToArray();
            Assert.IsNotEmpty(existing);
            map.UnloadZone(earlier);
            Assert.AreSame(town,map.GetZone(earlier));
            Assert.IsEmpty(map.GetZone(TradeFounding.Sill).GetReadOnlyEntitiesWithPart<HouseDramaPart>());
            CollectionAssert.AreEquivalent(existing,town.GetReadOnlyEntitiesWithPart<HouseDramaPart>());
            var second = map.GetZone(TradeFounding.Wellmeet);
            foreach (var actor in second.GetReadOnlyEntitiesWithPart<HouseDramaPart>().ToList())
                Assert.True(second.RemoveEntity(actor));
            map.UnloadZone(TradeFounding.Wellmeet);
            Assert.AreSame(second,map.GetZone(TradeFounding.Wellmeet));
            Assert.IsEmpty(second.GetReadOnlyEntitiesWithPart<HouseDramaPart>(), "An empty home cannot grow another family");
        }

        [Test]
        public void OnlyTheLoadedMapCanSeedItsFamilies()
        {
            var saved = Write(Fresh());
            Bootstrap();
            var resumed = Read(saved);
            var other = OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(), 64, true);
            const string town = "Overworld.8.16.0";
            Assert.False(other.GetZone(town).GetAllEntities().Any(e => e.HasPart<HouseDramaPart>()));
            Assert.True(resumed.ZoneManager.GetZone(town).GetAllEntities().Any(e => e.HasPart<HouseDramaPart>()));
        }

        private static byte[] Write(GameSessionState state, bool legacy = false)
        {
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream);
            if (!legacy) state.Save(writer);
            else
            {
                // Real graph and session envelope, deliberately before the world
                // binding step. A modern save with false flags is not a legacy save.
                writer.WriteHeader(state.GameVersion);
                writer.WriteCheck("GameSession.Begin");
                writer.Write(SaveWriter.FormatVersion);
                writer.WriteString(state.GameID);
                writer.WriteString(state.GameVersion);
                writer.Write(state.WorldSeed);
                writer.WriteString(state.ActiveZoneID);
                writer.Write(state.SelectedHotbarSlot);
                writer.WriteCheck("Player"); writer.WriteEntityReference(state.Player);
                writer.WriteCheck("World"); writer.WriteEntityReference(state.World);
                writer.WriteCheck("ZoneManager"); SaveGraphSerializer.SaveOverworldZoneManager(state.ZoneManager, writer);
                writer.WriteCheck("TurnManager"); SaveGraphSerializer.SaveTurnManager(state.TurnManager, writer);
                writer.WriteCheck("MessageLog"); SaveGraphSerializer.SaveMessageLog(writer);
                writer.WriteCheck("PlayerReputation"); SaveGraphSerializer.SavePlayerReputation(writer);
                writer.WriteQueuedEntityBodies();
                writer.WriteCheck("GameSession.End");
            }
            return stream.ToArray();
        }

        private GameSessionState Read(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            return GameSessionState.Load(new SaveReader(stream, _factory));
        }

        private static void Talk(GameSessionState state, string npc, params string[] path)
        {
            var speaker = state.ZoneManager.ActiveZone.GetAllEntities().Single(
                e => e.GetPart<HouseDramaPart>()?.NpcId == npc);
            Assert.True(ConversationManager.StartConversation(speaker, state.Player), npc);
            foreach (var next in path)
            {
                int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == next);
                Assert.GreaterOrEqual(index, 0, npc + " → " + next);
                Assert.AreEqual(next != "End", ConversationManager.SelectChoice(index), next);
            }
        }

        private static Entity Relative(GameSessionState state, string id) =>
            state.ZoneManager.ActiveZone.GetAllEntities().Single(e => e.GetPart<HouseDramaPart>()?.NpcId == id);

        private GameSessionState Carrier()
        {
            var state = Fresh();
            state.Player.Statistics["Strength"] = new Stat { Owner = state.Player, Name = "Strength", BaseValue = 18, Max = 30 };
            state.Player.GetPart<InventoryPart>().MaxWeight = 250;
            return state;
        }

        private static void Take(GameSessionState state, Entity item)
        {
            var result = InventorySystem.ExecuteCommand(new PickupCommand(item), state.Player, state.ZoneManager.ActiveZone);
            Assert.True(result.Success, result.ErrorMessage);
        }

        private Entity Remains(GameSessionState state, string id)
        {
            var zone = state.ZoneManager.ActiveZone;
            var person = Relative(state, id);
            var spawner = person.GetPart<CorpsePart>();
            Assert.NotNull(spawner);
            var prior = CorpsePart.Factory;
            try
            {
                CorpsePart.Factory = _factory;
                spawner.BuildCorpseChance = spawner.CorpseChance = 100;
                person.GetStat("Hitpoints").BaseValue = 0;
                CombatSystem.HandleDeath(person, null, zone);
            }
            finally { CorpsePart.Factory = prior; }
            Assert.NotNull(spawner.CreatedCorpse);
            Assert.AreEqual(person.ID, spawner.CreatedCorpse.GetProperty("SourceID"));
            Assert.True(zone.MoveEntity(spawner.CreatedCorpse, 1, 1));
            return spawner.CreatedCorpse;
        }

        [Test]
        public void OnlyARealEncounterWithTheCouriersRemainsLetsMeBringTheNewsAndOnlyTellingChangesTheron()
        {
            var state = Carrier();
            var zone = state.ZoneManager.ActiveZone;
            var player = state.Player;
            var pack = player.GetPart<InventoryPart>();
            var elder = Relative(state, "theron");
            var body = Remains(state, "sael");
            var copy = _factory.CreateEntity(body.BlueprintName);
            copy.GetPart<RenderPart>().DisplayName = body.GetDisplayName();
            copy.Properties["CreatureName"] = body.GetProperty("CreatureName");
            Assert.True(zone.AddEntity(copy, 1, 1));
            Take(state, copy);
            pack.MaxWeight = 1;
            Assert.False(InventorySystem.ExecuteCommand(new PickupCommand(body), player, zone).Success);
            Talk(state, "theron");
            Assert.False(Offers("SaelLost"));
            ConversationManager.EndConversation();
            pack.MaxWeight = 250;
            Take(state, body);
            var actual = elder.ID;
            elder.ID = "a different Theron";
            Talk(state, "theron");
            Assert.False(Offers("SaelLost"));
            ConversationManager.EndConversation();
            elder.ID = actual;
            Talk(state, "theron");
            Assert.True(Offers("SaelLost"));
            Assert.False(Offers("NylaLost"));
            ConversationManager.EndConversation();
            Talk(state, "theron", "TheronWeight", "PressTheron");
            Assert.True(Offers("SaelLost"));
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Text == "I'll speak with her."));
            ConversationManager.EndConversation();

            var grave = _factory.CreateEntity("Graveyard");
            Assert.True(zone.AddEntity(grave, 1, 2));
            Assert.True(InventorySystem.ExecuteCommand(new PutInContainerCommand(grave, body), player, zone).Success);
            var resumed = Read(Write(state));
            Talk(resumed, "theron", "SaelLost");
            Assert.True(HouseConversationNotes.Read(resumed.Player).Any(n => n.Contains("told Theron") && n.Contains("Sael")));
            Assert.False(resumed.Player.GetPart<KnowledgePart>().Knows("vex.sael.war-camps", 3));
            CollectionAssert.Contains(resumed.ZoneManager.ActiveZone.GetAllEntities().Single(e => e.ID == grave.ID)
                .GetPart<ContainerPart>().Contents.Select(e => e.ID).ToList(), body.ID);
            ConversationManager.EndConversation();
            var after = Read(Write(resumed));
            Talk(after, "theron");
            Assert.False(Offers("SaelLost"));
            Assert.False(Offers("WarlordTruth"));
            Assert.False(Offers("FinalChoice"));
            ConversationManager.EndConversation();
            Talk(after, "theron", "TheronWeight");
            Assert.False(Offers("PressTheron"));
            Assert.True(Offers("AfterSael"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TwoNamedLossesCanBeReportedInEitherOrderWithoutForcingAnEnding(bool courierFirst)
        {
            var state = Carrier();
            foreach (string id in new[] { "nyla", "sael" }) Take(state, Remains(state, id));
            Talk(state, "theron", courierFirst ? "SaelLost" : "NylaLost", "Start");
            Assert.AreEqual(!courierFirst, Offers("SaelLost"));
            Assert.AreEqual(courierFirst, Offers("NylaLost"));
            ConversationManager.EndConversation();
            Talk(state, "theron", courierFirst ? "NylaLost" : "SaelLost", "Start");
            Assert.False(Offers("SaelLost"));
            Assert.False(Offers("NylaLost"));
            ConversationManager.EndConversation();
            Talk(state, "theron", "LyraGrief");
            Assert.False(Offers("LyraSecret"));
            Assert.True(Offers("LyraRemembered"));
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Vex", "PoisonMerchant"));
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Vex", "FounderLetter"));
            Assert.AreEqual(2, HouseConversationNotes.Read(state.Player).Count(n => n.Contains("told Theron")));
        }

        [Test]
        public void NewsBeforeTheLetterDoesNotGiveAwayItsContentsOrPromiseASuccessor()
        {
            var state = Carrier();
            Hear(state);
            Take(state, Remains(state, "nyla"));
            Talk(state, "theron", "NylaLost", "Start");
            Assert.False(Offers("FinalChoice"));
            ConversationManager.EndConversation();
            Talk(state, "theron", "WarlordTruth", "TheronResolve", "AskLetter");
            Assert.False(Offers("LetterShared"));
            Assert.True(Offers("LetterRemembered"));
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == "LetterRemembered")));
            ConversationManager.EndConversation();
            Talk(Read(Write(state)), "theron", "FinalChoice");
            Assert.True(Offers("ResolvedSever"));
            Assert.True(Offers("ResolvedCompromise"));
            Assert.False(Offers("ResolvedRebuild"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void NylaCanBeLostBeforeOrAfterTakingTheFamilyBench(bool tookBench)
        {
            var state = Carrier();
            Hear(state);
            Talk(state, "theron", "WarlordTruth", "TheronResolve", "AskLetter", "LetterShared");
            ConversationManager.EndConversation();
            Talk(state, "nyla", "Confrontation", "Awakened");
            ConversationManager.EndConversation();
            if (tookBench)
            {
                Talk(state, "theron", "FinalChoice", "ResolvedRebuild");
                ConversationManager.EndConversation();
            }
            Take(state, Remains(state, "nyla"));
            if (!tookBench)
            {
                Talk(state, "theron", "FinalChoice");
                Assert.True(Offers("NylaLost"));
                Assert.False(Offers("ResolvedRebuild"));
                ConversationManager.EndConversation();
            }
            Talk(state, "theron", "NylaLost", "Start");
            Assert.False(Offers("AfterRebuild"));
            Assert.AreEqual(tookBench, Offers("AfterNyla"));
            Assert.AreEqual(!tookBench, Offers("FinalChoice"));
        }

        [Test]
        public void KessAnswersARefusalWithoutGivingAwayHisBuyers()
        {
            var state = Fresh();
            Talk(state, "kess", "Business", "BusinessPressed", "NoSale");
            StringAssert.Contains("my turn to say no", ConversationManager.CurrentText);
            Assert.IsFalse(state.Player.GetPart<KnowledgePart>()?.Knows("vex.sael.war-camps", 3) == true);
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Vex", "PoisonMerchant"));
        }

        [Test]
        public void CorvinAnswersTheQuestionAboutSaltWithoutGivingAwayTheCellar()
        {
            var state = Fresh("Thresker");
            Talk(state, "corvin", "CraftDecline", "AlternativeSalt", "SecondSource");
            StringAssert.Contains("thread broke", ConversationManager.CurrentText);
            Assert.IsFalse(state.Player.GetPart<KnowledgePart>()?.Knows("thresker.holt.salt-sales", 3) == true);
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "PressCorvin"));
        }

        private static bool Offers(string target) => ConversationManager.VisibleChoices.Any(c => c.Target == target);

        private static void HearHolt(GameSessionState state)
        {
            Talk(state, "holt", "HoltDeflects", "HoltEdge", "HoltOpening", "HoltBreaks", "HoltAfter");
            ConversationManager.EndConversation();
        }

        [Test]
        public void OnlyReportingTheSalesToCorvinGivesHimTheStory()
        {
            var s = Fresh("Thresker");
            Talk(s, "corvin", "CraftDecline", "PressCorvin");
            Assert.False(Offers("CorvinCracks"));
            ConversationManager.EndConversation();
            Talk(s, "holt", "HoltOpening", "HoltBreaks", "HoltAfter", "End");
            Assert.False(HouseDramaRuntime.WitnessKnows("Thresker", "corvin", "salt_stores_intact"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Thresker", "corvin", "maren_diverting"));
            Talk(s, "maren", "MarenConfronted", "MarenVulnerable", "MarenOffer", "MarenChangedPath");
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "InheritanceHinge"));
            Assert.True(HouseConversationNotes.Read(s.Player).Any(x => x.Contains("Maren") && x.Contains("merchant")));
            ConversationManager.EndConversation();
            Talk(s, "corvin", "LedgerReveal", "ThreeSeasons");
            StringAssert.Contains("Three seasons", ConversationManager.CurrentText);
            Assert.False(Offers("OpenTerms"));
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "InheritanceHinge"));
            Assert.True(ConversationManager.SelectChoice(ConversationManager.VisibleChoices.ToList()
                .FindIndex(c => c.Target == "CorvinConfrontsResolved")));
            Assert.True(HouseDramaRuntime.WitnessKnows("Thresker", "corvin", "salt_stores_intact"));
            Assert.True(HouseDramaRuntime.WitnessKnows("Thresker", "corvin", "maren_diverting"));
            Assert.AreEqual("CorvinConfronts", HouseDramaRuntime.GetPathTaken("Thresker", "InheritanceHinge"));
            Assert.True(Offers("OpenTerms"));
            ConversationManager.EndConversation();
            Talk(s, "petra", "PetraLearns", "PetraAfter");
            Assert.True(Offers("PetraTold"));
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Text.Contains("needs to know")));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AConditionalOfferCanTravelInEitherOrderWithoutNegotiatingTwice(bool marenFirst)
        {
            var s = Fresh("Thresker");
            HearHolt(s);
            void Terms()
            {
                Talk(s, "maren", "MarenConfronted", "MarenVulnerable", "MarenOffer", "MarenChangedPath", "End");
                Talk(s, "maren");
                Assert.False(Offers("MarenConfronted"));
                Assert.False(Offers("MerchantReply"));
                ConversationManager.EndConversation();
            }
            if (marenFirst) Terms();
            Talk(s, "corvin", "CraftDecline", "PressCorvin", "CorvinCracks");
            StringAssert.Contains("I don't", ConversationManager.CurrentText);
            ConversationManager.EndConversation();
            Talk(s, "corvin", "LedgerReveal", "ThreeSeasons", "CorvinConfrontsResolved", "End");
            if (!marenFirst) Terms();
            var saved = Write(s);
            Bootstrap();
            s = Read(saved);
            Talk(s, "corvin");
            Assert.False(Offers("LedgerReveal"));
            Assert.False(Offers("CraftDecline"));
            ConversationManager.EndConversation();
            Talk(s, "corvin", "OpenTerms", "End");
            Talk(s, "maren", "MerchantReply", "End");
            Assert.AreEqual("CorvinConfronts", HouseDramaRuntime.GetPathTaken("Thresker", "InheritanceHinge"));
            Talk(s, "maren");
            Assert.False(Offers("MerchantReply"));
            ConversationManager.EndConversation();
            Talk(s, "corvin");
            Assert.False(Offers("OpenTerms"));
            Assert.True(HouseConversationNotes.Read(s.Player).Any(x => x.Contains("Maren") && x.Contains("agreed")));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SennaLedgerAndTheFamilyLessonSurviveAColdContinueInEitherOrder(bool petraFirst)
        {
            var s = Fresh("Thresker");
            Talk(s, "holt");
            Assert.False(Offers("Satchel"));
            ConversationManager.EndConversation();
            HearHolt(s);
            Talk(s, "holt", "Satchel");
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "SennaLedger"));
            ConversationManager.EndConversation();
            Talk(s, "petra", "PetraLearns", "PetraAfter");
            Assert.False(Offers("PetraTold"));
            Assert.False(Offers("SennaCount"));
            ConversationManager.EndConversation();
            void Ledger()
            {
                Talk(s, "holt", "Satchel", "SennaPage", "End");
                Assert.AreEqual("LedgerRevealed", HouseDramaRuntime.GetPathTaken("Thresker", "SennaLedger"));
                Assert.AreEqual(!petraFirst, HouseDramaRuntime.WitnessKnows("Thresker", "corvin", "salt_stores_intact"));
                Assert.False(HouseDramaRuntime.WitnessKnows("Thresker", "petra", "senna_journal"));
                Talk(s, "petra", "SennaCount", "End");
                Assert.True(HouseDramaRuntime.WitnessKnows("Thresker", "petra", "senna_journal"));
            }
            if (petraFirst) Ledger();
            Talk(s, "corvin");
            Assert.False(Offers("HoldWarp"));
            ConversationManager.EndConversation();
            Talk(s, "corvin", "LedgerReveal", "ThreeSeasons", "CorvinConfrontsResolved", "End");
            if (!petraFirst) Ledger();
            Talk(s, "petra", "PetraTold", "End");
            Talk(s, "corvin", "HoldWarp", "End");
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "CraftWound"));
            var save = Write(s);
            Bootstrap();
            var resumed = Read(save);
            Talk(resumed, "petra", "TeachingPact", "End");
            Assert.AreEqual("TeachingPact", HouseDramaRuntime.GetPathTaken("Thresker", "CraftWound"));
            Assert.AreEqual("Restored", HouseDramaRuntime.EvaluateEndState("Thresker"));
            Assert.True(HouseConversationNotes.Read(resumed.Player).Any(x => x.Contains("Petra") && x.Contains("warp")));
            Talk(resumed, "petra");
            Assert.False(Offers("TeachingPact"));
            Assert.False(Offers("PetraLearns"));
            Assert.False(Offers("PetraWorry"));
            Assert.False(Offers("SennaCount"));
        }

        [Test]
        public void LeavingEarlyLetsThePlayerResumeWithoutKnowingTheNextStep()
        {
            var s = Fresh("Thresker");
            KnowledgePart.Teach(s.Player, "thresker.holt.salt-sales", 2);
            Talk(s, "maren");
            Assert.False(Offers("MarenConfronted"));
            Assert.IsEmpty(HouseConversationNotes.Read(s.Player));
            ConversationManager.EndConversation();
            Talk(s, "holt", "HoltDeflects", "HoltEdge", "HoltOpening", "HoltBreaks");
            ConversationManager.EndConversation();
            Talk(s, "holt");
            Assert.False(Offers("Satchel"));
            Assert.True(Offers("HoltAfter"));
            ConversationManager.EndConversation();
            Talk(s, "holt", "HoltAfter", "Satchel", "End");
            Assert.False(HouseConversationNotes.Read(s.Player).Any(x => x.Contains("learner")));
            Talk(s, "corvin", "LedgerReveal", "ThreeSeasons", "End");
            Assert.False(HouseDramaRuntime.WitnessKnows("Thresker", "corvin", "maren_diverting"));
            Talk(s, "petra", "PetraLearns", "PetraAfter");
            Assert.False(Offers("PetraTold"));
            ConversationManager.EndConversation();
            Talk(s, "corvin", "LedgerReveal", "ThreeSeasons", "CorvinConfrontsResolved", "End");
            Talk(s, "corvin", "PetraHope");
            Assert.False(Offers("CraftDecline"));
            ConversationManager.EndConversation();
            Talk(s, "holt", "Satchel", "SennaPage", "End");
            Talk(s, "petra", "SennaCount", "End");
            Talk(s, "corvin", "HoldWarp", "End");
            Talk(s, "petra");
            Assert.False(Offers("PetraTold"));
            Assert.True(Offers("TeachingPact"));
        }

        [Test]
        public void TestimonyCannotReopenALostLedgerOrAnUnrelatedResolution()
        {
            var s = Fresh("Thresker");
            HouseDramaRuntime.AdvancePressurePoint("Thresker", "SennaLedger", "failed", "LedgerBurned");
            HouseDramaRuntime.AdvancePressurePoint("Thresker", "InheritanceHinge", "failed");
            HearHolt(s);
            Talk(s, "holt");
            Assert.False(Offers("Satchel") || Offers("SennaPage"));
            ConversationManager.EndConversation();
            Talk(s, "corvin", "LedgerReveal", "ThreeSeasons");
            Assert.False(Offers("CorvinConfrontsResolved"));
            Assert.True(Offers("End"));
            ConversationManager.EndConversation();
            Talk(s, "maren", "MarenConfronted", "MarenVulnerable", "MarenCornered", "End");
            Assert.AreEqual("failed", HouseDramaRuntime.GetPressurePointState("Thresker", "InheritanceHinge"));
            Assert.AreEqual("LedgerBurned", HouseDramaRuntime.GetPathTaken("Thresker", "SennaLedger"));
        }

        [Test]
        public void ThreskerLegacyWitnessesCannotTellPetraOrConcludeAnOfferForThePlayer()
        {
            var s = Fresh("Thresker");
            HouseDramaRuntime.RevealWitnessFact("Thresker", "corvin", "salt_stores_intact");
            HouseDramaRuntime.RevealWitnessFact("Thresker", "corvin", "maren_diverting");
            HouseDramaRuntime.AdvancePressurePoint("Thresker", "InheritanceHinge", "resolved", "CorvinConfronts");
            Assert.IsEmpty(HouseConversationNotes.Read(s.Player));
            Talk(s, "petra");
            Assert.False(Offers("PetraTold") || Offers("PetraLearns") || Offers("SennaCount"));
            ConversationManager.EndConversation();
            KnowledgePart.Teach(s.Player, "thresker.holt.salt-sales", 3);
            Talk(s, "petra", "PetraLearns", "PetraAfter");
            Assert.False(Offers("PetraTold"));
            ConversationManager.EndConversation();
            Talk(s, "corvin");
            Assert.False(Offers("OpenTerms"));
            Assert.True(Offers("LedgerReveal"));
        }

        private static void Hear(GameSessionState state, int through = 3)
        {
            if (through == 0) return;
            Talk(state, "sael", new[] { "Deflects", "Edge", "Opening", "Breaks", "After", "Terms" }
                .Take(through + 3).ToArray());
            ConversationManager.EndConversation();
        }

        private static void Choices(GameSessionState state, bool camps, bool offer)
        {
            void Check(string target, bool expected) =>
                Assert.AreEqual(expected, ConversationManager.VisibleChoices.Any(c => c.Target == target), target);
            Talk(state, "theron");
            Check("LyraGrief", true);
            Check("WarlordTruth", camps);
            ConversationManager.EndConversation();
            Talk(state, "kess");
            Check("Confronted", camps);
            Check("ValdrisOffer", offer);
            ConversationManager.EndConversation();
            Talk(state, "nyla");
            Check("Confrontation", camps && offer);
            ConversationManager.EndConversation();
        }

        [Test]
        public void FieldNotesRecallOnlyTheAccountThisTravelerHasHeard()
        {
            var state = Fresh();
            var player = state.Player;
            KnowledgePart.Teach(player, "vex.valdris.offer", 2);
            Assert.IsEmpty(HouseConversationNotes.Read(player), "a suspicion cannot name a buyer");
            Hear(state, 1);
            Assert.That(HouseConversationNotes.Read(player).Single(), Does.Contain("Sael").And.Contain("spear racks"));
            var saved = Write(state);
            Bootstrap();
            var back = Read(saved);
            CollectionAssert.AreEqual(HouseConversationNotes.Read(player), HouseConversationNotes.Read(back.Player));
            Assert.False(back.Player.GetPart<KnowledgePart>().Knows("vex.valdris.offer", 3));
            Assert.AreEqual(1, HouseConversationNotes.Read(back.Player).Count);
            Assert.IsEmpty(HouseConversationNotes.Read(new Entity()));
        }

        [Test]
        public void EarnedTestimonyAndBothDecisionsSurviveColdContinue()
        {
            var state = Fresh();
            Choices(state, false, false);
            Hear(state);
            Choices(state, true, true);
            var testimony = Write(state);
            Bootstrap();
            var back = Read(testimony);
            Choices(back, true, true);
            Assert.True(HouseConversationNotes.Read(back.Player).Any(s => s.Contains("Valdris")));
            Talk(back, "nyla", "Confrontation", "Awakened");
            ConversationManager.EndConversation();
            Talk(back, "kess", "ValdrisOffer", "DealStruck");
            ConversationManager.EndConversation();
            int cost = HouseDramaRuntime.GetCorruption("Vex");
            Assert.Greater(cost, 0);
            var decisions = Write(back);
            Bootstrap();
            var resumed = Read(decisions);
            Assert.AreEqual("NylaAwakens", HouseDramaRuntime.GetPathTaken("Vex", "TaintedHeir"));
            Assert.AreEqual("SeverKess", HouseDramaRuntime.GetPathTaken("Vex", "PoisonMerchant"));
            Assert.AreEqual(cost, HouseDramaRuntime.GetCorruption("Vex"));
            Talk(resumed, "theron");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "WarlordTruth"));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "AfterSever"));
            ConversationManager.EndConversation();
            Talk(resumed, "kess");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "ValdrisOffer" || c.Target == "Confronted"));
            ConversationManager.EndConversation();
            Talk(resumed, "nyla");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Confrontation"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void ARejectedLoadAndAnotherSlotCannotReplaceOrInheritTheLivingHouse()
        {
            var state = Fresh();
            Hear(state);
            HouseDramaRuntime.AdvancePressurePoint("Vex", "VenomVault", "active", substate: "pending");
            HouseDramaRuntime.ClosePath("Vex", "FounderLetter", "LetterBurned");
            var first = Write(state);
            Bootstrap();
            var other = Write(Fresh("Thresker"));
            var restored = Read(first);
            Assert.True(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.False(HouseDramaRuntime.IsDramaActive("Thresker"));
            var corrupt = (byte[])other.Clone();
            corrupt[corrupt.Length - 1] ^= 1;
            Assert.Catch<System.Exception>(() => Read(corrupt));
            Choices(restored, true, true);
            Read(other);
            Assert.True(HouseDramaRuntime.IsDramaActive("Thresker"));
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.False(HouseDramaRuntime.IsPathClosed("Vex", "FounderLetter", "LetterBurned"));
            var detached = Write(restored);
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"), "Saving a detached world cannot switch slots.");
            var again = Read(detached);
            Assert.AreEqual("pending", HouseDramaRuntime.GetPressurePointSubstate("Vex", "VenomVault"));
            Assert.True(HouseDramaRuntime.IsPathClosed("Vex", "FounderLetter", "LetterBurned"));
            Choices(again, true, true);
        }

        [TestCase("ResolvedSever", "AfterSever", "This morning")]
        [TestCase("ResolvedCompromise", "AfterCompromise", "every morning")]
        [TestCase("ResolvedRebuild", "AfterRebuild", "first batch went")]
        public void ImmediateReturnKeepsTheDecisionWithoutAssumingTimeHasPassed(string ending, string reply, string timeSkip)
        {
            var state = Fresh();
            Hear(state);
            Talk(state, "theron", "WarlordTruth", "TheronResolve", "AskLetter", "LetterShared");
            ConversationManager.EndConversation();
            Talk(state, "nyla", "Confrontation", "Awakened");
            ConversationManager.EndConversation();
            Talk(state, "theron", "FinalChoice", ending);
            ConversationManager.EndConversation();
            int cost = HouseDramaRuntime.GetCorruption("Vex");
            var checkpoint = Write(state);
            Bootstrap();
            var back = Read(checkpoint);
            Talk(back, "theron", reply);
            Assert.That(ConversationManager.CurrentNode.Text, Does.Not.Contain(timeSkip));
            Assert.AreEqual(cost, HouseDramaRuntime.GetCorruption("Vex"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void SeveringBeforeSpeakingToNylaDoesNotInviteRenegotiation()
        {
            var state = Fresh();
            Hear(state);
            Talk(state, "kess", "ValdrisOffer", "DealStruck");
            ConversationManager.EndConversation();
            Talk(state, "nyla");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Confrontation" || c.Target == "NeedsTerms"));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "NewLedger"));
            ConversationManager.EndConversation();
            Talk(state, "kess");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Business" || c.Target == "JungleFear"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void AfterAnInterruptedOfferNylaCanAskForTermsAndSaelCanRepeatThem()
        {
            var state = Fresh();
            Hear(state, 2);
            Talk(state, "theron", "CraftExplain", "VorusLegacy", "AskLetter", "LetterShared");
            ConversationManager.EndConversation();
            var paused = Write(state);
            Bootstrap();
            var back = Read(paused);
            Talk(back, "nyla", "NeedsTerms");
            Assert.That(ConversationManager.CurrentNode.Text, Does.Contain("Sael"));
            ConversationManager.EndConversation();
            Talk(back, "sael", "Terms");
            ConversationManager.EndConversation();
            Talk(back, "nyla");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "NeedsTerms"));
            Assert.True(ConversationManager.VisibleChoices.Any(c => c.Target == "Confrontation"));
            ConversationManager.EndConversation();
            Talk(back, "nyla", "Confrontation", "Awakened");
            ConversationManager.EndConversation();
            Talk(back, "nyla", "Ambition");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "KessDoubt"));
            ConversationManager.EndConversation();
            Talk(back, "theron", "FinalChoice", "ResolvedRebuild");
            ConversationManager.EndConversation();
            var settled = Write(back);
            Bootstrap();
            var returned = Read(settled);
            Talk(returned, "theron", "AfterRebuild");
            ConversationManager.EndConversation();
            Talk(returned, "nyla");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Sideshift" || c.Target == "KessView"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void LegacyReadingProvesTheLetterWasUncoveredWithoutMakingTheFinalChoice()
        {
            var state = Fresh();
            Hear(state);
            Talk(state, "theron", "CraftExplain", "VorusLegacy", "AskLetter", "LetterShared");
            ConversationManager.EndConversation();
            var old = Write(state, legacy: true);
            Bootstrap();
            var back = Read(old);
            Assert.True(back.Player.GetPart<KnowledgePart>().Knows("vex.vorus.letter", 3));
            Assert.AreEqual("LetterUncovered", HouseDramaRuntime.GetPathTaken("Vex", "FounderLetter"));
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Vex", "PoisonMerchant"));
            Talk(back, "theron", "FinalChoice");
            ConversationManager.EndConversation();
            Talk(back, "kess", "Confronted");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Burned"));
            ConversationManager.EndConversation();
        }

        [Test]
        public void ResolvedHarvestProtectsTheLetterFromKess()
        {
            var state = Fresh();
            Hear(state);
            Talk(state, "theron", "CraftExplain", "KessDemand", "HarvestRefused");
            ConversationManager.EndConversation();
            Assert.True(HouseDramaRuntime.IsPathClosed("Vex", "FounderLetter", "LetterBurned"));
            Talk(state, "kess", "Confronted");
            Assert.False(ConversationManager.VisibleChoices.Any(c => c.Target == "Burned"));
            ConversationManager.EndConversation();
        }

        [TestCase(0)] // Never spoke.
        [TestCase(1)] // Left on Breaks without acknowledging the camps.
        [TestCase(2)] // Reached After but may not have taken its final reply.
        public void LegacyResidentsReturnWithOnlyProvableTestimony(int through)
        {
            var state = Fresh();
            Hear(state, through);
            var old = Write(state, legacy: true);
            Bootstrap();
            var back = Read(old);
            var knowledge = back.Player.GetPart<KnowledgePart>();
            Assert.AreEqual(through >= 1, knowledge?.Knows("vex.sael.war-camps", 3) == true);
            Assert.AreEqual(through >= 2, knowledge?.Knows("vex.valdris.offer", 3) == true);
            Assert.False(HouseDramaRuntime.IsDramaActive("Thresker"));
            Assert.AreEqual(through == 2, HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "competing_merchant_valdris"));
            Choices(back, through == 2, false);
            Hear(back);
            Choices(back, true, true);
        }
    }
}
