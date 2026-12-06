using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class HouseDramaPersistenceTests
    {
        private const string Key = "HouseDrama.Runtime.v1";
        private readonly Dictionary<string, ActiveDrama> previous = new Dictionary<string, ActiveDrama>();
        private List<HouseDramaData> definitions;
        private HotbarSaveFixture globals;
        private EntityFactory factory;
        private OverworldZoneManager manager;

        [SetUp]
        public void SetUp()
        {
            globals = new HotbarSaveFixture(false, false);
            definitions = HouseDramaLoader.GetAll();
            previous.Clear();
            foreach (var id in HouseDramaRuntime.GetAllDramaIds()) previous[id] = HouseDramaRuntime.GetDrama(id);
            HouseDramaLoader.LoadAll();
            HouseDramaRuntime.Reset();
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            manager = OverworldZoneManager.CreateDetached(factory, 64);
        }

        [TearDown]
        public void TearDown()
        {
            HouseDramaLoader.Reset();
            foreach (var drama in definitions) HouseDramaLoader.Register(drama);
            HouseDramaRuntime.Reset();
            var registry = (Dictionary<string, ActiveDrama>)typeof(HouseDramaRuntime)
                .GetField("_dramas", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            foreach (var pair in previous) registry.Add(pair.Key, pair.Value);
            globals.Dispose();
        }

        private void Register(string id) => HouseDramaRuntime.RegisterDrama(HouseDramaLoader.Get(id));

        private byte[] Save(out Entity world)
        {
            using var stream = new MemoryStream();
            var state = GameSessionState.Capture("house", "fixture", manager, null, null);
            state.Save(new SaveWriter(stream));
            world = state.World;
            return stream.ToArray();
        }

        private GameSessionState Load(byte[] save)
        {
            using var stream = new MemoryStream(save);
            return GameSessionState.Load(new SaveReader(stream, factory));
        }

        [Test]
        public void ColdLoadAndSwitchPreserveRegistrationOrderAndProgressWithoutReplayingEffects()
        {
            Register("Vex");
            Register("Thresker");
            HouseDramaRuntime.ActivateDrama("Vex");
            HouseDramaRuntime.RevealWitnessFact("Vex", "theron", "poisons_reach_warlords");
            HouseDramaRuntime.AdvancePressurePoint("Vex", "VenomVault", "resolved", "Overharvest", "after-harvest");
            HouseDramaRuntime.ClosePath("Vex", "PoisonMerchant", "SeverKess");
            HouseDramaRuntime.AddCorruption("Vex", 3);
            int corruption = HouseDramaRuntime.GetCorruption("Vex");
            byte[] earlier = Save(out var world);
            Assert.That(world.GetProperty(Key), Does.Not.Contain("\"Data\"").And.Not.Contain("Crossovers")
                .And.Not.Contain("SelfDeception").And.Not.Contain("PressurePointsData"));

            HouseDramaRuntime.Reset();
            Register("Thresker");
            Register("Vex");
            HouseDramaRuntime.ActivateDrama("Thresker");
            byte[] other = Save(out _);
            HouseDramaLoader.Register(new HouseDramaData { ID = "AfterTheSave" });
            HouseDramaRuntime.Reset();
            Load(earlier);
            CollectionAssert.AreEqual(new[] { "Vex", "Thresker" }, HouseDramaRuntime.GetAllDramaIds().Take(2));
            Assert.True(HouseDramaRuntime.IsDramaRegistered("AfterTheSave"));
            Assert.False(HouseDramaRuntime.IsDramaActive("AfterTheSave"));
            Assert.True(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.False(HouseDramaRuntime.IsDramaActive("Thresker"));
            Assert.True(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.AreEqual("resolved", HouseDramaRuntime.GetPressurePointState("Vex", "VenomVault"));
            Assert.AreEqual("after-harvest", HouseDramaRuntime.GetPressurePointSubstate("Vex", "VenomVault"));
            Assert.AreEqual("Overharvest", HouseDramaRuntime.GetPathTaken("Vex", "VenomVault"));
            Assert.True(HouseDramaRuntime.IsPathClosed("Vex", "PoisonMerchant", "SeverKess"));
            Assert.AreEqual(corruption, HouseDramaRuntime.GetCorruption("Vex"));
            Assert.AreSame(HouseDramaLoader.Get("Vex"), HouseDramaRuntime.GetDrama("Vex").Data);

            Load(other);
            CollectionAssert.AreEqual(new[] { "Thresker", "Vex" }, HouseDramaRuntime.GetAllDramaIds().Take(2));
            Assert.True(HouseDramaRuntime.IsDramaActive("Thresker"));
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.IsNull(HouseDramaRuntime.GetPathTaken("Vex", "VenomVault"));
            Assert.False(HouseDramaRuntime.IsPathClosed("Vex", "PoisonMerchant", "SeverKess"));
            Assert.AreEqual(0, HouseDramaRuntime.GetCorruption("Vex"));
        }

        private void RestoreProgress(Entity world)
        {
            typeof(HouseDramaRuntime).GetMethod("Restore", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { manager, world });
        }

        [TestCase("null-sets")]
        [TestCase("bad-state")]
        [TestCase("missing-facts")]
        [TestCase("counter")]
        public void MalformedHouseLeavesItsNeighborsIntactAndCannotSupplyTestimony(string damage)
        {
            Register("Vex"); Register("Thresker");
            HouseDramaRuntime.ActivateDrama("Thresker");
            HouseDramaRuntime.ActivateDrama("Vex");
            HouseDramaRuntime.RevealWitnessFact("Vex", "theron", "poisons_reach_warlords");
            Save(out var world);
            var document = JObject.Parse(world.GetProperty(Key));
            var house = (JObject)document["Vex"];
            if (damage == "null-sets") house["ClosedPaths"] = JValue.CreateNull();
            if (damage == "bad-state") house["PressurePoints"]["VenomVault"]["State"] = "unheard";
            if (damage == "missing-facts") house.Remove("WitnessKnowledge");
            if (damage == "counter") house["CorruptionScore"] = int.MaxValue;
            world.Properties[Key] = document.ToString();
            RestoreProgress(world);
            Assert.True(HouseDramaRuntime.IsDramaActive("Thresker"));
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
        }

        [Test]
        public void MarkerlessLegacyCastNeedsTwoDistinctLocalRolesInADiscoveredVillage()
        {
            var village = new Zone(TineCompositionPlan.ZoneID);
            manager.CachedZones[village.ZoneID] = village;
            Entity AddMember(string blueprint, string role, string id, int x)
            {
                var npc = factory.CreateEntity(blueprint);
                npc.AddPart(new HouseDramaPart { DramaID = "Vex", NpcRole = role, NpcId = id });
                npc.GetPart<ConversationPart>().ConversationID = "Drama_Vex_" + role;
                Assert.True(village.AddEntity(npc, x, 4));
                return npc;
            }
            var theron = AddMember("Elder", "DiminishedHead", "theron", 3);
            var sael = AddMember("Scribe", "SilencedHelper", "sael", 4);
            RestoreProgress(null);
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"), "Unexplored cached ground is not evidence of the player's household.");
            manager.SetActiveZone(village);
            sael.GetPart<BrainPart>().PartyLeader = theron;
            RestoreProgress(null);
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"), "One unplaced elder and a traveling actor cannot establish the household.");
            sael.GetPart<BrainPart>().PartyLeader = null;
            sael.Properties["HouseDramaHomeZone"] = "Overworld.5.9.0";
            RestoreProgress(null);
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"), "A visitor from a different household cannot corroborate this one.");
            sael.Properties.Remove("HouseDramaHomeZone");
            RestoreProgress(null);
            Assert.True(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.AreEqual(1, manager.CachedZoneCount);
        }

        private GameSessionState LoadArchive(string relativePath)
        {
            string path = Path.Combine(Application.dataPath, "../Docs/DesignLab/evidence", relativePath, "Quick.sav.gz");
            // The headless harness compiles game types into its executable; the real save
            // refers to generic type arguments in Unity's CavesOfOoo assembly.
            Assembly ResolveGameAssembly(object sender, ResolveEventArgs args) =>
                args.Name.StartsWith("CavesOfOoo,", StringComparison.Ordinal) ? typeof(Entity).Assembly : null;
            AppDomain.CurrentDomain.AssemblyResolve += ResolveGameAssembly;
            try { return SaveGameService.LoadState(path, factory); }
            finally { AppDomain.CurrentDomain.AssemblyResolve -= ResolveGameAssembly; }
        }

        [TestCase("DL-047/what-followed-the-bell/back-beside-nerrel/6eae7f1e4f6d4c22b0b4b9a20bc221c2", 12230, true)]
        [TestCase("DL-025/region-journeys/carrier-replay/at-distillery/a063e2811939474dbc35d354fae2057f", 940, false)]
        public void ArchivedNylasCanShowTheirWorkWithoutClaimingAnUnrecordedPersonalExchange(
            string archive, int expectedTick, bool oldHouseFact)
        {
            var restored = LoadArchive(archive);
            Assert.AreEqual(expectedTick, restored.TurnManager.TickCount);
            Assert.AreEqual(oldHouseFact, HouseDramaRuntime.WitnessKnows("Vex", "nyla", "lyra_tragedy_details"));
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Conversations/HouseVex.json")));
            var heirs = (from zone in restored.ZoneManager.CachedZones.Values
                         from person in zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>()
                         where person.GetPart<HouseDramaPart>().NpcId == "nyla"
                         select (zone, person)).ToList();
            Assert.That(heirs.Count, Is.GreaterThanOrEqualTo(oldHouseFact ? 2 : 1));

            foreach (var (zone, nyla) in heirs)
            {
                var cell = zone.GetEntityCell(nyla);
                var player = restored.Player;
                var adjacent = Enumerable.Range(0, 8).Select(i => zone.GetCellInDirection(cell.X, cell.Y, i))
                    .First(candidate => candidate != null && !candidate.BlocksMovement(player));
                Assert.True(restored.ZoneManager.ActiveZone.RemoveEntity(player));
                Assert.True(zone.AddEntity(player, adjacent.X, adjacent.Y));
                restored.ZoneManager.SetActiveZone(zone);
                SettlementRuntime.ActiveZone = zone;
                Assert.True(ConversationManager.StartConversation(nyla, player));
                Assert.False(ConversationManager.VisibleChoices.Any(choice => choice.Target == "LyraRemembered"),
                    "The aggregate legacy fact has no recipient identity.");
                var choices = ConversationManager.VisibleChoices.ToList();
                int ask = choices.FindIndex(choice => choice.Target == "LyraQuestion");
                Assert.GreaterOrEqual(ask, 0);
                Assert.True(ConversationManager.SelectChoice(ask));
                Assert.False(ConversationManager.VisibleChoices.Any(choice => choice.Target == "LyraTruth"),
                    "Neither the old house fact nor a player's journal supplies Theron's words.");
                int checkBottle = ConversationManager.VisibleChoices.ToList().FindIndex(choice => choice.Text.Contains("check a bottle"));
                Assert.GreaterOrEqual(checkBottle, 0);
                Assert.True(ConversationManager.SelectChoice(checkBottle));
                Assert.That(ConversationManager.CurrentText, Does.Contain("read").And.Not.Contain("you told me"));
                ConversationManager.EndConversation();
            }
            Assert.AreEqual(oldHouseFact, HouseDramaRuntime.WitnessKnows("Vex", "nyla", "lyra_tragedy_details"));
        }

        [Test]
        public void OldTineArrivalRestoresItsSeededHouseButCannotInventALaterDecision()
        {
            var restored = LoadArchive("DL-036/borrowed-story/entered-tine/9ba2c3d179134acc9f898addede41f94");
            manager = restored.ZoneManager;
            Assert.AreEqual(5016, restored.TurnManager.TickCount);
            Assert.AreEqual(TineCompositionPlan.ZoneID, manager.ActiveZone.ZoneID);
            Assert.False(restored.World.Properties.ContainsKey(Key));
            Assert.True(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.AreEqual("active", HouseDramaRuntime.GetPressurePointState("Vex", "PoisonMerchant"));
            Assert.False(HouseDramaRuntime.WitnessKnows("Vex", "theron", "poisons_reach_warlords"));
            Assert.IsNull(HouseDramaRuntime.GetPathTaken("Vex", "FounderLetter"));
            Assert.AreEqual(0, HouseDramaRuntime.GetCorruption("Vex"));

            int cached = manager.CachedZoneCount;
            restored.World.Properties[Key] = "{}";
            RestoreProgress(restored.World);
            Assert.True(HouseDramaRuntime.IsDramaRegistered("Vex"));
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"), "Recorded empty state has precedence over legacy evidence.");
            restored.World.Properties[Key] = "{broken";
            RestoreProgress(restored.World);
            Assert.False(HouseDramaRuntime.IsDramaActive("Vex"));
            Assert.AreEqual(cached, manager.CachedZoneCount);
        }
    }
}
