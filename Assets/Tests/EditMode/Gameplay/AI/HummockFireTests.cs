using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class HummockFireTests : BeastFixture
    {
        // Isolate the fire from the rest of the waysite. The world test below uses the complete camp.
        WaysiteBuilder Camp(Zone zone, out Entity fire)
        {
            zone.ForEachCell((c, x, y) => zone.AddEntity(Factory.CreateEntity("Grass"), x, y));
            var kind = new WaysiteKind
            {
                Id = "DryHummockCamp",
                Stamp = new StructureStamp { Name = "Test", Rows = new[] { "f" },
                    Legend = new Dictionary<char, string> { { 'f', "Campfire" } }, Chance = 100 }
            };
            var sites = new WaysiteBuilder(BiomeType.Sodden, 1, 64, new[] { kind });
            Assert.True(sites.BuildZone(zone, Factory, new Random(3)));
            fire = zone.GetAllEntities().Single(e => e.BlueprintName == "Campfire");
            return sites;
        }

        Entity Populate(Zone zone, WaysiteBuilder sites, Random random)
        {
            var table = new PopulationTable { Name = "Hummock" };
            table.Entries.Add(new PopulationEntry { BlueprintName = "Reedfrog", MinCount = 1, MaxCount = 1 });
            table.Entries.Add(new PopulationEntry { BlueprintName = "Viper", MinCount = 1, MaxCount = 1 });
            var fire = zone.GetEntityCell(zone.GetAllEntities().Single(e => e.BlueprintName == "Campfire"));
            var population = new PopulationBuilder(table) { Waysites = sites,
                HabitatFilter = (name, cell) => StumpFaunaHabitat.Allows(name, cell) && (name != "Reedfrog"
                    || AIHelpers.ChebyshevDistance(fire.X, fire.Y, cell.X, cell.Y) <= 12) };
            Assert.True(population.BuildZone(zone, Factory, random));
            return zone.GetAllEntities().Single(e => e.BlueprintName == "Reedfrog");
        }

        [TestCase("lit")]
        [TestCase("cold")]
        [TestCase("reserved")]
        public void OnlyTheRolledFrogCanSettleOnAnOpenBank(string condition)
        {
            var plain = new Zone("test-bank");
            var bank = new Zone("test-bank");
            Camp(plain, out var original);
            var sites = Camp(bank, out var fire);
            if (condition == "cold") fire.GetPart<FuelPart>().FuelMass = 0;
            if (condition == "reserved")
                foreach (var zone in new[] { plain, bank })
                {
                    var at = zone.GetEntityCell(zone == bank ? fire : original);
                    foreach (var c in zone.Cells)
                        if (AIHelpers.ChebyshevDistance(c.X, c.Y, at.X, at.Y) == 3)
                            zone.GenReservedCells.Add((c.X, c.Y));
                }
            var first = new Random(67);
            var second = new Random(67);
            var a = Populate(plain, null, first);
            var b = Populate(bank, sites, second);
            Assert.AreEqual(first.Next(), second.Next());
            (int, int) Viper(Zone zone) => zone.GetEntityPosition(zone.GetAllEntities().Single(e => e.BlueprintName == "Viper"));
            Assert.AreEqual(Viper(plain), Viper(bank));
            if (condition == "lit") Assert.AreEqual(3, SpatialQuery.Distance(bank, b, fire));
            else Assert.AreEqual(plain.GetEntityPosition(a), bank.GetEntityPosition(b));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AChangeOfCourseNeedsAWitness(bool visible)
        {
            var sites = Camp(Zone, out var fire);
            var frog = Populate(Zone, sites, new Random(67));
            Assert.AreEqual(3, Gap(frog, fire));
            var brain = frog.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            Zone.GetEntityCell(fire).IsVisible = visible;
            frog.GetPart<RenderPart>().Visible = true;
            // Pick an ordinary wander roll that would turn toward this fire.
            int seed = Enumerable.Range(0, 100).First(i =>
            {
                AIHelpers.RandomPassableDirection(frog, Zone, new Random(i), out var avoided);
                return avoided == fire;
            });
            brain.Rng = new Random(seed);
            var start = Zone.GetEntityCell(frog);
            Assert.IsEmpty(Notes);
            Act(frog);
            Assert.AreNotSame(start, Zone.GetEntityCell(frog));
            Assert.GreaterOrEqual(Gap(frog, fire), 3);
            Assert.IsNull(brain.Target);
            if (visible) CollectionAssert.AreEqual(new[] { "You notice: the reedfrog keeps clear of an open flame." }, Notes);
            else Assert.IsEmpty(Notes);
        }

        [Test] public void APassingFrogDoesNotSpoilRestButAFightStillDoes()
        {
            var frog = Beast("Reedfrog", 14);
            Assert.True(FactionManager.IsHostile(frog, Actor));
            Assert.IsNull(RestSystem.HostileNear(Actor, Zone));
            var brain = frog.GetPart<BrainPart>();
            brain.SetPersonallyHostile(Actor);
            brain.Target = null;
            Assert.AreSame(frog, RestSystem.HostileNear(Actor, Zone));
            brain.PersonalEnemies.Remove(Actor);
            brain.Target = Actor;
            Assert.AreSame(frog, RestSystem.HostileNear(Actor, Zone));
            brain.Target = null;
            var hound = Beast("BrittleHound", 15);
            Wound(hound);
            Assert.AreSame(hound, RestSystem.HostileNear(Actor, Zone));
        }

        [Test] public void WildSoddenCampsOfferAnEncounterWithoutAddingAnAnimal()
        {
            using var content = new DensityLootTestScope();
            var manager = OverworldZoneManager.CreateDetached(content.Factory, 64, enableExploration: true);
            int visited = 0, camps = 0, encounters = 0;
            for (int x = 0; x < WorldMap.Width && visited < 24; x++)
                for (int y = 0; y < WorldMap.Height && visited < 24; y++)
                {
                    string id = WorldMap.ToZoneID(x, y, 0);
                    if (WorldMapAuthoring.BiomeAt(x, y) != BiomeType.Sodden || !WaysitePlan.IsEligible(manager, id)) continue;
                    var zone = manager.GetZone(id);
                    visited++;
                    foreach (var fire in zone.GetReadOnlyEntitiesWithPart<CampfirePart>())
                    {
                        var at = zone.GetEntityCell(fire);
                        if (!StumpFaunaHabitat.Contains(zone.GetCell(at.X + 1, at.Y), "Bedroll")
                            || !StumpFaunaHabitat.Contains(zone.GetCell(at.X + 2, at.Y), "WovenBasket")) continue;
                        camps++;
                        if (zone.GetReadOnlyEntitiesWithPart<BrainPart>().Any(e => e.BlueprintName == "Reedfrog"
                            && e.GetPart<BrainPart>().Passive && !FireShy.Hurt(e) && SpatialQuery.Distance(zone, e, fire) == 3
                            && AIHelpers.HasLineOfSight(zone, at.X, at.Y, zone.GetEntityCell(e).X, zone.GetEntityCell(e).Y)))
                            encounters++;
                    }
                }
            TestContext.WriteLine($"Seed 64, {visited} zones, {camps} dry camps, {encounters} with a reedfrog at the firelight edge.");
            Assert.Greater(encounters, 0);
            Assert.Less(encounters, camps, "Some dry camps should be quiet.");
        }
    }
}
