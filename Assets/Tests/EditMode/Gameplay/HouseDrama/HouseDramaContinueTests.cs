using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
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

        private GameSessionState Fresh(string house = "Vex", bool playable = false)
        {
            var village = new Zone("family-village");
            var player = playable ? _factory.CreateEntity("Player") : new Entity { ID = "traveler", BlueprintName = "Player" };
            if (!playable)
            {
                player.SetTag("Player");
                player.SetTag("Creature");
                player.AddPart(new RenderPart { DisplayName = "you" });
                player.AddPart(new InventoryPart());
                foreach (var stat in new[] { "Hitpoints", "Speed" })
                    player.Statistics[stat] = new Stat { Owner = player, Name = stat, BaseValue = 100, Max = 100 };
            }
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

        [TestCase(42, false)]
        [TestCase(42, true)]
        [TestCase(4, false)]
        [TestCase(4, true)]
        public void OneCastPerFamilyWithTheSameHomesInEitherTravelOrder(int seed, bool reverse)
        {
            var map = new OverworldZoneManager(_factory, seed);
            const string wellmeet = "Overworld.8.16.0", firstTent = "Overworld.5.17.0";
            const string tine = "Overworld.13.7.0", marrowstye = "Overworld.12.12.0", sumphold = "Overworld.15.6.0";
            var road = new[] { wellmeet, firstTent, tine, marrowstye, sumphold };
            if (reverse) System.Array.Reverse(road);
            var seen = new Dictionary<string, string>();
            foreach (string address in road)
            {
                var zone = map.GetZone(address);
                Assert.AreSame(zone, map.GetZone(address));
                var people = zone.GetAllEntities();
                Assert.True(people.Any(e => e.BlueprintName == "Merchant" && !e.HasPart<HouseDramaPart>()),
                    "Keep local trade in " + address);
                foreach (var person in people.Where(e => e.HasPart<HouseDramaPart>()))
                {
                    var cell = zone.GetEntityCell(person);
                    Assert.False(zone.GenReservedCells.Contains((cell.X, cell.Y)), address + " " + person.GetDisplayName());
                    var identity = person.GetPart<HouseDramaPart>();
                    Assert.False(seen.ContainsKey(identity.NpcId), "A second " + identity.NpcId + " at " + address);
                    seen.Add(identity.NpcId, address);
                }
            }
            Assert.AreEqual(8, seen.Count);
            foreach (string name in new[] { "corvin", "petra", "maren", "holt" })
                Assert.AreEqual(seed == 42 ? wellmeet : tine, seen[name], name);
            foreach (string name in new[] { "theron", "nyla", "sael", "kess" })
                Assert.AreEqual(seed == 42 ? marrowstye : sumphold, seen[name], name);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnplacedHouseUsesItsOtherHomeWithoutRewritingAnExistingVillage(bool legacy)
        {
            var state = Fresh();
            const string preferred = "Overworld.8.16.0";
            const string spare = "Overworld.13.7.0";
            var original = new Zone(preferred);
            var statue = _factory.CreateEntity("StoneWall");
            Assert.True(original.AddEntity(statue, 10, 10));
            state.ZoneManager.CachedZones.Add(preferred, original);
            var bytes = Write(state, legacy);
            Bootstrap();
            var back = Read(bytes);
            var saved = back.ZoneManager.GetZone(preferred);
            Assert.True(saved.GetCell(10, 10).Objects.Any(e => e.BlueprintName == "StoneWall"));
            Assert.False(saved.GetAllEntities().Any(e => e.HasPart<HouseDramaPart>()));
            Assert.False(HouseDramaRuntime.IsDramaActive("Thresker"));
            var family = back.ZoneManager.GetZone(spare).GetAllEntities()
                .Where(e => e.HasPart<HouseDramaPart>()).Select(e => e.GetPart<HouseDramaPart>().NpcId);
            CollectionAssert.AreEquivalent(new[] { "corvin", "petra", "maren", "holt" }, family);
            Assert.False(saved.GetAllEntities().Any(e => e.HasPart<HouseDramaPart>()));
        }

        [Test]
        public void MissingPreferredTownDoesNotRemoveAnUnplacedHouse()
        {
            var map = new OverworldZoneManager(_factory, 42);
            map.WorldMap.POIs[8, 16] = null;
            var people = map.GetZone("Overworld.13.7.0").GetAllEntities();
            Assert.AreEqual(4, people.Count(e => e.GetPart<HouseDramaPart>()?.DramaID == "Thresker"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReturningToTheHouseAfterAWaterRiteKeepsItsSurvivingResidents(bool unload)
        {
            const string id = "Overworld.8.16.0";
            HouseDramaRuntime.Reset();
            HouseDramaRuntime.RegisterDrama(HouseDramaLoader.Get("Thresker"));
            var map = new OverworldZoneManager(_factory, 42);
            int now = 5;
            map.SetTurnProvider(() => now);
            var village = map.GetZone(id);
            var people = village.GetAllEntities();
            var corvin = people.Single(e => e.GetPart<HouseDramaPart>()?.NpcId == "corvin");
            var holt = people.Single(e => e.GetPart<HouseDramaPart>()?.NpcId == "holt");
            Assert.True(village.RemoveEntity(holt));
            var token = new Entity { ID = "keepsake" };
            Assert.True(village.AddEntity(token, 42, 12));
            var traveler = _factory.CreateEntity("Player");
            traveler.Properties[SettlementSiteDefinitions.StartingVillageKnowledgeProperty] = "true";
            var caretaker = map.SettlementManager;
            const string well = SettlementSiteDefinitions.MainWellSiteId;
            Assert.True(caretaker.ApplyRepairMethod(id, well, RepairMethodId.PurifySpell, traveler));
            now = caretaker.GetSite(id, well).RelapseAtTurn.Value + 1;
            if (unload) map.UnloadZone(id);
            var home = map.GetZone(id);
            Assert.AreEqual(RepairStage.Fouled, caretaker.GetSite(id, well).Stage);
            CollectionAssert.Contains(home.GetReadOnlyEntities(), corvin);
            CollectionAssert.Contains(home.GetReadOnlyEntities(), token);
            Assert.False(home.GetAllEntities().Any(e => e.GetPart<HouseDramaPart>()?.NpcId == "holt"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AFamilyAlreadyLivingElsewhereCannotReplaceItsMissingWitnessOnContinue(bool legacy)
        {
            var state = Fresh("Thresker");
            var home = state.ZoneManager.ActiveZone;
            var holt = home.GetAllEntities().Single(e => e.GetPart<HouseDramaPart>()?.NpcId == "holt");
            Assert.True(home.RemoveEntity(holt));
            var bytes = Write(state, legacy);
            Bootstrap();
            var back = Read(bytes);
            Assert.True(HouseDramaRuntime.IsDramaActive("Thresker"));
            foreach (var id in new[] { "Overworld.8.16.0", "Overworld.13.7.0", "Overworld.5.17.0", "Overworld.12.12.0" })
                Assert.False(back.ZoneManager.GetZone(id).GetAllEntities()
                    .Any(e => e.GetPart<HouseDramaPart>()?.DramaID == "Thresker"), id);
            var family = back.ZoneManager.GetZone(home.ZoneID).GetAllEntities()
                .Where(e => e.HasPart<HouseDramaPart>()).Select(e => e.GetPart<HouseDramaPart>().NpcId);
            CollectionAssert.AreEquivalent(new[] { "corvin", "petra", "maren" }, family);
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

        private static bool Offered(string target) =>
            ConversationManager.VisibleChoices.Any(c => c.Target == target);

        private static void HearHolt(GameSessionState state)
        {
            Talk(state, "holt", "HoltDeflects", "HoltEdge", "HoltOpening", "HoltBreaks", "HoltAfter");
            ConversationManager.EndConversation();
            Assert.AreEqual("HoltConfides", HouseDramaRuntime.GetPathTaken("Thresker", "HoltSilenced"));
        }

        [TestCase(true)][TestCase(false)]
        public void OnlyCorvinCanAgreeToMarensProposal(bool interrupt)
        {
            var state = Fresh("Thresker");
            Talk(state, "corvin");
            Assert.False(Offered("TradeProposal") || Offered("LedgerReveal"));
            ConversationManager.EndConversation();
            HearHolt(state);
            Talk(state, "maren", "MarenConfronted", "MarenVulnerable", "MarenOffer");
            if (interrupt)
            {
                ConversationManager.EndConversation();
                Talk(state, "corvin");
                Assert.False(Offered("TradeProposal"));
                ConversationManager.EndConversation();
                Talk(state, "maren", "MarenConfronted", "MarenVulnerable", "MarenOffer");
            }
            Assert.True(ConversationManager.SelectChoice(
                ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == "MarenChangedPath")));
            ConversationManager.EndConversation();
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "InheritanceHinge"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Thresker", "maren", "senna_journal"));
            var promised = Write(state);
            Bootstrap();
            var back = Read(promised);
            Talk(back, "maren");
            Assert.True(Offered("WaitingForCorvin"));
            Assert.False(Offered("MarenConfronted"));
            ConversationManager.EndConversation();
            Talk(back, "corvin", "TradeProposal", "End");
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "InheritanceHinge"));
            Talk(back, "corvin", "TradeProposal", "OpenTable");
            ConversationManager.EndConversation();
            int cost = HouseDramaRuntime.GetCorruption("Thresker");
            var agreed = Write(back);
            Bootstrap();
            var resumed = Read(agreed);
            Assert.AreEqual("CorvinConfronts", HouseDramaRuntime.GetPathTaken("Thresker", "InheritanceHinge"));
            Talk(resumed, "corvin");
            Assert.True(Offered("OpenTableAfter"));
            Assert.False(Offered("TradeProposal") || Offered("LedgerReveal"));
            ConversationManager.EndConversation();
            Talk(resumed, "maren", "TradeAccepted", "End");
            Assert.AreEqual(cost, HouseDramaRuntime.GetCorruption("Thresker"));
        }

        [Test]
        public void ASpokenAccountStillWorksWithoutTheBookOrProposalAndOnlySettlesOnce()
        {
            var state = Fresh("Thresker");
            HearHolt(state);
            Talk(state, "corvin", "LedgerReveal", "CorvinCracks");
            ConversationManager.EndConversation();
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "InheritanceHinge"));
            Talk(state, "corvin", "LedgerReveal", "CorvinCracks", "CorvinConfrontsResolved", "End");
            Assert.AreEqual("CorvinConfronts", HouseDramaRuntime.GetPathTaken("Thresker", "InheritanceHinge"));
            Talk(state, "corvin");
            Assert.True(Offered("CorvinAftermath"));
            Assert.False(Offered("LedgerReveal") || Offered("OpenTableAfter"));
            ConversationManager.EndConversation();
            Talk(state, "maren");
            Assert.False(Offered("MarenConfronted") || Offered("TradeAccepted"));
        }

        [Test]
        public void AnOlderVillageCanStillGiveTestimonyWithoutPromisingAnUnstockedKey()
        {
            var state = Fresh("Thresker");
            var village = state.ZoneManager.ActiveZone;
            foreach (var name in new[] { "Senna's satchel", "Maren's account box" })
                Assert.True(village.RemoveEntity(village.GetAllEntities().Single(e => e.GetDisplayName() == name)));
            var old = Write(state, legacy: true);
            Bootstrap();
            var back = Read(old);
            Assert.False(HouseDramaRuntime.WitnessKnows("Thresker", "holt", "satchel_key"));
            Talk(back, "holt", "HoltDeflects", "HoltEdge", "HoltOpening", "HoltBreaks", "HoltAfter");
            Assert.False(Offered("SatchelLead"));
            ConversationManager.EndConversation();
            Talk(back, "holt");
            Assert.False(Offered("SatchelLead") || Offered("HoltOpening"));
            ConversationManager.EndConversation();
            Talk(back, "holt", "HoltNervous", "HoltWatching", "HoltEdge");
            Assert.False(Offered("HoltOpening"));
            ConversationManager.EndConversation();
            Talk(back, "corvin");
            Assert.True(Offered("LedgerReveal"));
            Assert.False(Offered("WrittenAccount"));
        }

        [TestCase(42, "Overworld.8.16.0", "Overworld.13.7.0")]
        [TestCase(4, "Overworld.13.7.0", "Overworld.8.16.0")]
        public void OneSatchelAndAccountBoxInTheHouseholdsOwnVillage(int seed, string host, string other)
        {
            var map = new OverworldZoneManager(_factory, seed);
            var away = map.GetZone(other);
            var village = map.GetZone(host);
            Assert.True(village.GetAllEntities().Any(e => e.GetPart<HouseDramaPart>()?.NpcId == "holt"));
            foreach (var name in new[] { "Senna's satchel", "Maren's account box" })
            {
                Assert.False(away.GetAllEntities().Any(e => e.GetDisplayName() == name));
                var holder = village.GetAllEntities().Single(e => e.GetDisplayName() == name);
                var cell = village.GetEntityCell(holder);
                Assert.False(village.GenReservedCells.Contains((cell.X, cell.Y)));
                Assert.False(cell.BlocksMovement());
                Assert.AreEqual(1, holder.GetPart<ContainerPart>().Contents.Count);
                Assert.False(cell.HasObjectWithPart<BrainPart>());
            }
        }

        [TestCase(false, false)][TestCase(false, true)]
        [TestCase(true, false)][TestCase(true, true)]
        public void WrittenEvidenceNeedsAnActualReadAndSurvivesTheLossOfItsWitness(bool heardHolt, bool takeBook)
        {
            using var globals = new HotbarSaveFixture(false, false);
            var back = ReadHouseholdAccount(heardHolt, takeBook, true);
            CheckDirectReport(back, heardHolt);
        }

        private GameSessionState ReadHouseholdAccount(bool heardHolt, bool takeBook, bool removeHolt)
        {
            var state = Fresh("Thresker", playable: true);
            state.World.AddPart(new NarrativeStatePart());
            if (takeBook)
            {
                var untouched = Write(state);
                Bootstrap();
                state = Read(untouched);
            }
            NarrativeStatePart.Current = state.World.GetPart<NarrativeStatePart>();
            if (heardHolt)
            {
                HearHolt(state);
                Talk(state, "holt", "SatchelLead", "End");
            }

            var village = state.ZoneManager.ActiveZone;
            var all = village.GetAllEntities();
            var holt = all.Single(e => e.GetPart<HouseDramaPart>()?.NpcId == "holt");
            if (removeHolt) Assert.True(village.RemoveEntity(holt));
            var bag = all.Single(e => e.GetDisplayName() == "Senna's satchel");
            var chest = all.Single(e => e.GetDisplayName() == "Maren's account box");
            var key = bag.GetPart<ContainerPart>().Contents.Single();
            var book = chest.GetPart<ContainerPart>().Contents.Single();
            Assert.AreEqual("SennaLedger", book.BlueprintName);
            Assert.AreEqual(chest.GetPart<LockPart>().KeyId, key.GetPart<KeyPart>().KeyId);
            var reader = state.Player;
            var pack = reader.GetPart<InventoryPart>();
            void At(Entity container)
            {
                var cell = village.GetEntityCell(container);
                cell.IsVisible = cell.Explored = true;
                if (village.GetEntityCell(reader) != cell) Assert.True(village.MoveEntity(reader, cell.X, cell.Y));
            }
            void TryKey()
            {
                var row = WorldInteractionSystem.GatherActions(chest, reader).Single(a => a.Command == "Unlock");
                InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(chest, row.Command), reader, village);
            }
            At(chest);
            Assert.True(pack.AddObject(_factory.CreateEntity("IronKey")));
            TryKey();
            Assert.True(chest.GetPart<ContainerPart>().IsLocked);
            Assert.Null(ReadableDocumentPart.OfferStoredRead(reader, village, chest, book));
            Assert.False(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(chest, book), reader, village).Success);
            At(bag);
            var taking = InventorySystem.ExecuteCommand(new TakeFromContainerCommand(bag, key), reader, village);
            Assert.True(taking.Success, taking.ErrorMessage);
            At(chest);
            TryKey();
            Assert.False(chest.GetPart<ContainerPart>().IsLocked);
            if (takeBook)
                Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(chest, book), reader, village).Success);
            Talk(state, "corvin");
            Assert.False(Offered("WrittenAccount"));
            Assert.AreEqual(heardHolt, Offered("LedgerReveal"));
            ConversationManager.EndConversation();
            Talk(state, "maren");
            Assert.False(Offered("MarenVulnerable"));
            ConversationManager.EndConversation();
            var read = takeBook ? new PerformInventoryActionCommand(book, "ReadDocument")
                : ReadableDocumentPart.OfferStoredRead(reader, village, chest, book);
            Assert.NotNull(read);
            var outcome = InventorySystem.ExecuteCommand(read, reader, village);
            Assert.True(outcome.Success, outcome.ErrorMessage);
            Assert.AreEqual(1, NarrativeStatePart.Current.GetFact(ReadableDocumentPart.ReadFact("thresker-salt")));
            Assert.AreEqual(takeBook, pack.Contains(book));
            var page = Write(state);
            Bootstrap();
            var back = Read(page);
            NarrativeStatePart.Current = back.World.GetPart<NarrativeStatePart>();
            return back;
        }

        private static void CheckDirectReport(GameSessionState back, bool heardHolt)
        {
            Assert.False(back.ZoneManager.ActiveZone.GetAllEntities().Any(e => e.GetPart<HouseDramaPart>()?.NpcId == "holt"));
            Talk(back, "corvin", "WrittenAccount", "End");
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "InheritanceHinge"));
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "SennaLedger"));
            Talk(back, "corvin", "WrittenAccount", "CorvinConfrontsResolved", "End");
            Assert.AreEqual("LedgerRevealed", HouseDramaRuntime.GetPathTaken("Thresker", "SennaLedger"));
            Assert.AreEqual(heardHolt ? "HoltConfides" : "BypassHolt", HouseDramaRuntime.GetPathTaken("Thresker", "HoltSilenced"));
            Assert.AreEqual("CorvinConfronts", HouseDramaRuntime.GetPathTaken("Thresker", "InheritanceHinge"));
            Assert.AreEqual(heardHolt ? 0 : 2, HouseDramaRuntime.GetCorruption("Thresker"));
            Talk(back, "corvin");
            Assert.True(Offered("CorvinAftermath"));
            Assert.False(Offered("WrittenAccount") || Offered("LedgerReveal"));
        }

        [TestCase("gone", true)]
        [TestCase("before", true)]
        [TestCase("before", false)]
        [TestCase("after", true)]
        [TestCase("after", false)]
        [TestCase("unasked", true)]
        [TestCase("interrupted", true)]
        public void MarenCanNegotiateFromHerBookAndCorvinHearsOnlyTheChosenEvidence(string witness, bool citeBook)
        {
            using var globals = new HotbarSaveFixture(false, false);
            var state = ReadHouseholdAccount(witness == "before", witness == "gone", witness == "gone");
            Talk(state, "maren", "MarenVulnerable", "MarenOffer");
            ConversationManager.EndConversation();
            Talk(state, "corvin");
            Assert.False(Offered("TradeProposal"));
            ConversationManager.EndConversation();
            Talk(state, "maren", "MarenVulnerable", "MarenOffer", "MarenChangedPath", "End");
            var promised = Write(state);
            Bootstrap();
            var back = Read(promised);
            NarrativeStatePart.Current = back.World.GetPart<NarrativeStatePart>();
            Talk(back, "maren");
            Assert.True(Offered("WaitingForCorvin"));
            Assert.False(Offered("TradeAccepted") || Offered("MarenVulnerable"));
            ConversationManager.EndConversation();
            if (witness == "after") HearHolt(back);
            if (witness == "interrupted")
            {
                Talk(back, "holt", "HoltDeflects", "HoltEdge", "HoltOpening", "HoltBreaks");
                ConversationManager.EndConversation();
            }
            Talk(back, "corvin", "TradeProposal", "End");
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "SennaLedger"));
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Thresker", "InheritanceHinge"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Thresker", "corvin", "open_table"));
            Assert.AreEqual(0, HouseDramaRuntime.GetCorruption("Thresker"));
            Talk(back, "corvin", "TradeProposal");
            bool thanked = witness == "before" || witness == "after";
            var responses = ConversationManager.VisibleChoices.ToList();
            Assert.AreEqual(thanked ? 2 : 1, responses.Count(c => c.Target == "OpenTable"));
            bool CitesBook(ChoiceData c) => c.Actions.Any(a => a.Key == "AdvancePressurePoint"
                && a.Value == "Thresker:SennaLedger:resolved:LedgerRevealed");
            int index = responses.FindIndex(c => c.Target == "OpenTable" && CitesBook(c) == citeBook);
            Assert.GreaterOrEqual(index, 0);
            Assert.That(responses[index].Text, Does.Contain(citeBook ? "figures" : "night sales"));
            Assert.True(ConversationManager.SelectChoice(index));
            ConversationManager.EndConversation();
            Assert.AreEqual("CorvinConfronts", HouseDramaRuntime.GetPathTaken("Thresker", "InheritanceHinge"));
            Assert.AreEqual(citeBook ? "resolved" : "active", HouseDramaRuntime.GetPressurePointState("Thresker", "SennaLedger"));
            Assert.AreEqual(thanked ? "HoltConfides" : "BypassHolt", HouseDramaRuntime.GetPathTaken("Thresker", "HoltSilenced"));
            Assert.True(HouseDramaRuntime.WitnessKnows("Thresker", "corvin", "open_table"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Thresker", "maren", "senna_journal"));
            Talk(back, "maren", "TradeAccepted", "End");
            Talk(back, "maren");
            Assert.True(Offered("MarenTally"));
            Assert.False(Offered("TradeAccepted") || Offered("MarenVulnerable") || Offered("MarenConfronted"));
            ConversationManager.EndConversation();
            Talk(back, "corvin");
            Assert.True(Offered("OpenTableAfter"));
            Assert.False(Offered("TradeProposal") || Offered("WrittenAccount") || Offered("LedgerReveal"));
            Assert.AreEqual(thanked ? 0 : 2, HouseDramaRuntime.GetCorruption("Thresker"));
        }

        [Test]
        public void CitingTheBookDirectlyDoesNotBindCorvinToAnUnansweredProposal()
        {
            using var globals = new HotbarSaveFixture(false, false);
            var state = ReadHouseholdAccount(false, false, false);
            Talk(state, "maren", "MarenVulnerable", "MarenOffer", "MarenChangedPath", "End");
            Talk(state, "corvin", "WrittenAccount", "CorvinConfrontsResolved", "End");
            Talk(state, "maren");
            Assert.False(Offered("WaitingForCorvin") || Offered("TradeAccepted") || Offered("MarenTally") || Offered("MarenVulnerable"));
            ConversationManager.EndConversation();
            Talk(state, "corvin");
            Assert.True(Offered("CorvinAftermath"));
            Assert.False(Offered("OpenTableAfter"));
            Assert.AreEqual(2, HouseDramaRuntime.GetCorruption("Thresker"));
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
