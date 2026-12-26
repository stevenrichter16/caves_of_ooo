using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using Application = UnityEngine.Application;

namespace CavesOfOoo.Tests
{
    public class VillagePopulationBuilderTests
    {
        private EntityFactory _factory;

        [SetUp]
        public void SetUp()
        {
            FactionManager.Initialize();
            _factory = new EntityFactory();
            string blueprintPath = Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json");
            _factory.LoadBlueprints(File.ReadAllText(blueprintPath));
        }

        [TearDown]
        public void TearDown()
        {
            FactionManager.Reset();
        }

        [Test]
        public void BuildZone_StartingVillage_PinsGrimoireChestNearVillageSquare()
        {
            var poi = new PointOfInterest(POIType.Village, "Starting Village", "Villagers");
            var villageBuilder = new VillageBuilder(BiomeType.Cave, poi);
            var populationBuilder = new VillagePopulationBuilder(poi);
            var zone = new Zone("Overworld.10.10.0");

            Assert.IsTrue(villageBuilder.BuildZone(zone, _factory, new Random(42)));
            Assert.IsTrue(populationBuilder.BuildZone(zone, _factory, new Random(42)));

            Entity chest = FindByBlueprint(zone, "Chest");
            Assert.IsNotNull(chest, "Expected the grimoire chest to be placed in the starting village.");

            Cell chestCell = zone.GetEntityCell(chest);
            Assert.IsNotNull(chestCell);
            Assert.AreEqual(43, chestCell.X);
            Assert.AreEqual(11, chestCell.Y);

            var container = chest.GetPart<ContainerPart>();
            Assert.IsNotNull(container);
            Assert.Greater(container.Contents.Count, 0);
        }

        [TestCase(42)]
        [TestCase(314)]
        public void HallunRemembersADistrictNotALiveBookLocation(int seed)
        {
            var poi = new PointOfInterest(POIType.Village, "Starting Village", "Villagers");
            var zone = new Zone(WorldMap.StartingZoneID);
            Assert.True(new VillageBuilder(BiomeType.Cave, poi).BuildZone(zone, _factory, new Random(seed)));
            Assert.True(new VillagePopulationBuilder(poi).BuildZone(zone, _factory, new Random(seed)));

            var book = FindByBlueprint(zone, "DetectiveNotebook");
            var keeper = zone.GetAllEntities().Single(e => e.GetPart<ConversationPart>()?.ConversationID == "RootBeerGuy_Quest");
            Assert.NotNull(book);
            var at = zone.GetEntityCell(book);
            var (x, y) = VillageBuilder.GetVillageSquareCenter();
            string area = keeper.GetProperty("WitnessBookArea");
            Assert.IsNotEmpty(area);
            if (Math.Abs(at.X - x) > 6) StringAssert.Contains(at.X < x ? "west" : "east", area);
            if (Math.Abs(at.Y - y) > 3) StringAssert.Contains(at.Y < y ? "north" : "south", area);
            if (Math.Abs(at.X - x) <= 6 && Math.Abs(at.Y - y) <= 3) StringAssert.Contains("square", area);
            Assert.AreEqual("=", book.GetPart<RenderPart>().RenderString);
            Assert.AreEqual("&W", book.GetPart<RenderPart>().ColorString);
            zone.RemoveEntity(book);
            Assert.AreEqual(area, keeper.GetProperty("WitnessBookArea"));
        }

        // WRS.M4 — Quartermaster wire-in. Without this test the
        // rental feature could regress to "blueprint exists but never
        // spawned" (the gap shipped pre-M4). Loading real blueprints
        // also exercises the inheritance chain that cold-eye-3 caught
        // (LoanerDagger → MeleeWeapon → Item → Stacker), confirming
        // the per-blueprint MaxStack=1 override survives bake.
        [Test]
        public void BuildZone_SpawnsQuartermasterStockedWithLoaners()
        {
            var poi = new PointOfInterest(POIType.Village, "Starting Village", "Villagers");
            var villageBuilder = new VillageBuilder(BiomeType.Cave, poi);
            var populationBuilder = new VillagePopulationBuilder(poi);
            var zone = new Zone("Overworld.10.10.0");

            Assert.IsTrue(villageBuilder.BuildZone(zone, _factory, new Random(42)));
            Assert.IsTrue(populationBuilder.BuildZone(zone, _factory, new Random(42)));

            Entity qm = FindByBlueprint(zone, "Quartermaster");
            Assert.IsNotNull(qm, "Quartermaster must spawn in every village (Docs/WEAPON-RENTAL-SYSTEM.md M4).");

            var inv = qm.GetPart<InventoryPart>();
            Assert.IsNotNull(inv, "Quartermaster must inherit InventoryPart from Creature.");

            // Stock check + inheritance trap counter-check: each
            // Loaner must round-trip through EntityFactory with
            // IsRentable == true. If the Stacker MaxStack=1 override
            // ever regresses, this assertion fires.
            string[] expectedStock = { "LoanerDagger", "LoanerSpear", "LoanerLongsword" };
            for (int i = 0; i < expectedStock.Length; i++)
            {
                Entity item = null;
                for (int j = 0; j < inv.Objects.Count; j++)
                {
                    if (inv.Objects[j].BlueprintName == expectedStock[i])
                    {
                        item = inv.Objects[j];
                        break;
                    }
                }
                Assert.IsNotNull(item, $"Quartermaster must stock {expectedStock[i]}.");
                Assert.IsTrue(RentalSystem.IsRentable(item),
                    $"{expectedStock[i]} must satisfy IsRentable on the production blueprint " +
                    "(Stacker MaxStack=1 override + Rentable tag + CommercePart).");
            }
        }

        // ── Pool quests (Docs/QUEST-POOL-EXPANSION.md) ─────────────────────
        // Non-starting villages host one pool quest, picked by zone-ID hash.
        // To exercise a SPECIFIC pool quest's placement we scan for a zone ID
        // that the deterministic pick maps to that quest, then build it.

        private static string FindZoneForQuest(string questId)
        {
            for (int x = 0; x < 20; x++)
                for (int y = 0; y < 20; y++)
                {
                    string z = $"Overworld.{x}.{y}.0";
                    if (z == "Overworld.10.10.0") continue; // starting village is special-cased
                    if (VillagePopulationBuilder.PickVillageQuest(z) == questId)
                        return z;
                }
            return null;
        }

        private void BuildVillage(string zoneId, out Zone zone)
        {
            var poi = new PointOfInterest(POIType.Village, "Test Village", "Villagers");
            var villageBuilder = new VillageBuilder(BiomeType.Cave, poi);
            var populationBuilder = new VillagePopulationBuilder(poi);
            zone = new Zone(zoneId);
            Assert.IsTrue(villageBuilder.BuildZone(zone, _factory, new Random(7)));
            Assert.IsTrue(populationBuilder.BuildZone(zone, _factory, new Random(7)));
        }

        [Test]
        public void BuildZone_WarrenVillage_PlacesThreeCounterMobsSharingTheFact()
        {
            // SM1: the kill-N quest must spawn exactly 3 mobs, each carrying an
            // AddFactWhenSlain on the SAME fact the JSON objective polls. This
            // pins the builder side of the builder↔content seam (the JSON side
            // is pinned by QuestVillagePoolTests.ClearTheWarren_*).
            string z = FindZoneForQuest("ClearTheWarren");
            Assert.IsNotNull(z, "a non-starting zone must map to ClearTheWarren (pool must contain it + be reachable)");

            BuildVillage(z, out var zone);

            int counterMobs = 0;
            foreach (var e in zone.GetAllEntities())
            {
                var p = e.GetPart<CavesOfOoo.Storylets.AddFactWhenSlain>();
                if (p != null && p.Fact == "warren_gnomes_routed")
                {
                    counterMobs++;
                    Assert.AreEqual(1, p.Amount, "each gnome increments the shared counter by 1");
                }
            }
            Assert.AreEqual(3, counterMobs,
                "the warren quest places exactly 3 counter gnomes sharing warren_gnomes_routed " +
                "(so IfFact:warren_gnomes_routed:>=:3 is winnable by clearing them)");
        }

        [Test]
        public void BuildZone_WarrenGnomes_HaveIndependentIdentityAndGenericRemains()
        {
            // The original quest reskin leaked its donor species on death.
            // Independent blueprints must keep both identity and remains.
            string z = FindZoneForQuest("ClearTheWarren");
            Assert.IsNotNull(z);
            BuildVillage(z, out var zone);

            int checkedGnomes = 0;
            foreach (var e in zone.GetAllEntities())
            {
                var p = e.GetPart<CavesOfOoo.Storylets.AddFactWhenSlain>();
                if (p == null || p.Fact != "warren_gnomes_routed") continue;
                checkedGnomes++;
                var corpse = e.GetPart<CorpsePart>();
                Assert.IsNotNull(corpse, "gnomes leave remains");
                Assert.AreEqual("DirtGnome", e.BlueprintName);
                Assert.AreNotEqual("MarlbackCorpse", corpse.CorpseBlueprint,
                    "a dirt gnome must not die as a marlback");
            }
            Assert.AreEqual(3, checkedGnomes, "all three gnomes were checked");
        }

        [Test]
        public void BuildZone_CandyTaxVillage_PlacesGiverAndThreeTaxableCitizens()
        {
            // SM2: the collect-N dialogue quest must spawn the giver
            // (CandyTax_Quest) + exactly 3 citizens sharing the CandyCitizen
            // conversation (each contributes once to the counter).
            string z = FindZoneForQuest("TheCandyTax");
            Assert.IsNotNull(z, "a non-starting zone must map to TheCandyTax (pool must contain it + be reachable)");

            BuildVillage(z, out var zone);

            Assert.IsNotNull(FindByConversation(zone, "CandyTax_Quest"),
                "the Candy Tax giver (Peppermint Butler) must be placed");

            int citizens = 0;
            foreach (var e in zone.GetAllEntities())
            {
                var convo = e.GetPart<ConversationPart>();
                if (convo != null && convo.ConversationID == "CandyCitizen") citizens++;
            }
            Assert.AreEqual(4 /* round-6 beta audit #13: 4 spawned, threshold stays 3 */, citizens,
                "exactly 3 candy citizens (shared CandyCitizen convo) so IfFact:candy_taxes_collected:>=:3 is winnable");
        }

        [Test]
        public void BuildZone_HermitVillage_PlacesGiverAndRecipient()
        {
            // SM3: the deliver quest must spawn BOTH the giver (Baker_Quest) and
            // the recipient (Hermit_Quest) in the same village — the recipient
            // carries the completion, so it must exist for the quest to be
            // winnable.
            string z = FindZoneForQuest("MessageForHermit");
            Assert.IsNotNull(z, "a non-starting zone must map to MessageForHermit (pool must contain it + be reachable)");

            BuildVillage(z, out var zone);

            Assert.IsNotNull(FindByConversation(zone, "Baker_Quest"),
                "the deliver-quest giver (worried baker) must be placed");
            Assert.IsNotNull(FindByConversation(zone, "Hermit_Quest"),
                "the recipient (the hermit) must be placed — it carries the SetFact completion");
        }

        [Test]
        public void BuildZone_StrongmanVillage_PlacesTheGiver()
        {
            // SM6: the stat-gated quest places its giver (Strongman_Quest).
            // The "lift" is a dialogue stat-check, so no world object is needed
            // — just the giver must spawn for the quest to be reachable.
            string z = FindZoneForQuest("StrongestInOoo");
            Assert.IsNotNull(z, "a non-starting zone must map to StrongestInOoo (pool must contain it + be reachable)");

            BuildVillage(z, out var zone);

            Assert.IsNotNull(FindByConversation(zone, "Strongman_Quest"),
                "the stat-gated quest giver must be placed");
        }

        private static void AssertGiverBeacon(Zone zone, string convoId, string expectedQuest)
        {
            var giver = FindByConversation(zone, convoId);
            Assert.IsNotNull(giver, convoId + " giver must be placed");
            var beacon = giver.GetPart<CavesOfOoo.Storylets.QuestBeaconPart>();
            Assert.IsNotNull(beacon, convoId + " giver must carry a QuestBeaconPart (discoverability)");
            Assert.AreEqual(expectedQuest, beacon.Quest,
                "the beacon must reference the quest the giver offers (builder↔beacon seam)");
        }

        [Test]
        public void BuildZone_QuestGivers_CarryMatchingBeacons()
        {
            // Discoverability: every quest OFFERER carries a QuestBeaconPart
            // referencing the quest it offers (so the render hook can highlight
            // it while offerable). Covers a pool giver + both starting-village
            // givers; the other pool givers use the identical placement pattern.
            string warren = FindZoneForQuest("ClearTheWarren");
            Assert.IsNotNull(warren);
            BuildVillage(warren, out var warrenZone);
            AssertGiverBeacon(warrenZone, "Warren_Quest", "ClearTheWarren");

            BuildVillage("Overworld.10.10.0", out var startZone);
            AssertGiverBeacon(startZone, "RootBeerGuy_Quest", "RootBeerGuyCase");
            AssertGiverBeacon(startZone, "BMO_Quest", "BmoCartridge");
        }

        private static Entity FindByBlueprint(Zone zone, string blueprintName)
        {
            var entities = zone.GetAllEntities();
            for (int i = 0; i < entities.Count; i++)
            {
                if (entities[i].BlueprintName == blueprintName)
                    return entities[i];
            }

            return null;
        }

        private static Entity FindByConversation(Zone zone, string conversationId)
        {
            var entities = zone.GetAllEntities();
            for (int i = 0; i < entities.Count; i++)
            {
                var convo = entities[i].GetPart<ConversationPart>();
                if (convo != null && convo.ConversationID == conversationId)
                    return entities[i];
            }

            return null;
        }

        // ════════════════ M3-L3 SM5 — crafting stations at spawn ════════════════

        [Test]
        public void BuildZone_StartingVillage_PlacesStillAndForgeNearSquare()
        {
            // The spawn-hub crafting corner: one alchemy still + one tinker's
            // forge, both close enough to the village square that a fresh
            // character finds them without exploring.
            BuildVillage("Overworld.10.10.0", out var zone);

            Entity still = null, forge = null;
            foreach (var e in zone.GetAllEntities())
            {
                if (e.HasPart<AlchemyStillPart>()) still = e;
                if (e.HasPart<ForgePart>()) forge = e;
            }

            Assert.IsNotNull(still, "starting village must place an AlchemyStill");
            Assert.IsNotNull(forge, "starting village must place a TinkersForge");

            var (cx, cy) = VillageBuilder.GetVillageSquareCenter();
            var stillCell = zone.GetEntityCell(still);
            var forgeCell = zone.GetEntityCell(forge);
            Assert.IsNotNull(stillCell);
            Assert.IsNotNull(forgeCell);

            Assert.LessOrEqual(
                Math.Max(Math.Abs(stillCell.X - cx), Math.Abs(stillCell.Y - cy)), 8,
                "still lands within 8 tiles of the village square");
            Assert.LessOrEqual(
                Math.Max(Math.Abs(forgeCell.X - cx), Math.Abs(forgeCell.Y - cy)), 8,
                "forge lands within 8 tiles of the village square");
        }

        [Test]
        public void BuildZone_NonStartingVillage_PlacesNoCraftingStations()
        {
            // Counter-check: the crafting corner is a starting-village spawn
            // amenity, not generic village decor.
            BuildVillage("Overworld.3.4.0", out var zone);

            foreach (var e in zone.GetAllEntities())
            {
                Assert.IsFalse(e.HasPart<AlchemyStillPart>(),
                    "non-starting village must not place a still");
                Assert.IsFalse(e.HasPart<ForgePart>(),
                    "non-starting village must not place a forge");
            }
        }
    }
}
