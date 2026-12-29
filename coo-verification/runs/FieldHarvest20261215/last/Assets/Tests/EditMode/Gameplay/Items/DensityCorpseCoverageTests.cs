using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public class DensityCorpseCoverageTests
    {
        DensityLootTestScope scope; EntityFactory oldCorpse,oldHarvest;
        [SetUp] public void Setup(){scope=new DensityLootTestScope();oldCorpse=CorpsePart.Factory;oldHarvest=HarvestablePart.Factory;CorpsePart.Factory=HarvestablePart.Factory=scope.Factory;}
        [TearDown] public void Cleanup(){CorpsePart.Factory=oldCorpse;HarvestablePart.Factory=oldHarvest;scope.Dispose();}
        [TestCase("SariSnake","VenomGland")] [TestCase("SunStriker","RawMeat")] [TestCase("SporeShambler","ShamblerSporeSac")]
        public void AuthoredBiologicalFamilyDeathProducesARealHarvestableProduct(string species,string product)
        {
            var zone=new Zone("family");var actor=scope.Factory.CreateEntity("Player");var creature=scope.Factory.CreateEntity(species);zone.AddEntity(actor,10,10);zone.AddEntity(creature,11,10);
            CombatSystem.HandleDeath(creature,actor,zone);
            var corpse=zone.GetAllEntities().Single(e=>e.GetProperty("SourceID")==creature.ID);
            Assert.NotNull(corpse.GetPart<HarvestablePart>(),species);Assert.AreEqual(product,corpse.GetPart<HarvestablePart>().YieldBlueprint);
            Assert.True(DensityHarvestSecurityTests.Act(corpse,actor,zone));Assert.True(actor.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName==product));Assert.IsNull(zone.GetEntityCell(corpse));
        }
        Entity Remains(Zone zone, string species)
        {
            var creature = scope.Factory.CreateEntity(species);
            Assert.True(zone.AddEntity(creature, 11, 10));
            var part = creature.GetPart<CorpsePart>();
            var died = GameEvent.New("Died");
            died.SetParameter("Zone", zone);
            try { part.HandleEvent(died); }
            finally { died.Release(); }
            zone.RemoveEntity(creature);
            Assert.NotNull(part.CreatedCorpse, species);
            return part.CreatedCorpse;
        }

        static string Read(Entity owner, Entity viewer, Zone zone)
        {
            var lines = new System.Collections.Generic.List<string>();
            StateReader.Collect(owner, true, zone, zone.GetEntityCell(owner), viewer, lines);
            return string.Join(" ", lines);
        }

        [Test]
        public void EveryAuthoredHarvestableCorpseShowsItsSavedYieldBeforeAndAfterPickup()
        {
            var factory = scope.Factory;
            var sources = factory.Blueprints.Values.Where(b => b.Parts.TryGetValue("Corpse", out var p)
                && p.TryGetValue("HarvestBlueprint", out string product) && !string.IsNullOrEmpty(product)).ToArray();
            Assert.That(sources.Length, Is.GreaterThanOrEqualTo(21));
            foreach (var b in sources)
            {
                var zone = new Zone("forage");
                var actor = factory.CreateEntity("Player");
                Assert.True(zone.AddEntity(actor, 10, 10));
                var corpse = Remains(zone, b.Name);
                zone.GetCell(11, 10).IsVisible = zone.GetCell(11, 10).Explored = true;
                var harvest = corpse.GetPart<HarvestablePart>();
                string product = factory.GetBlueprintDisplayName(harvest.YieldBlueprint);
                string range = harvest.YieldMin == harvest.YieldMax ? harvest.YieldMin.ToString() : $"{harvest.YieldMin}–{harvest.YieldMax}";
                string ground = WorldInteractionSystem.GatherActions(corpse, actor).Single(a => a.Command == "Harvest").Hint;
                Assert.That(ground, Does.Contain(product).And.Contain("×" + range).And.Contain("Uses up the remains"), b.Name);
                if (harvest.YieldChance < 100)
                    Assert.That(ground, Does.Contain(harvest.YieldChance + "%").And.Contain("either way"), b.Name);
                else Assert.That(ground, Does.Not.Contain("%").And.Not.Contain("either way"), b.Name);
                Assert.That(Read(corpse, actor, zone), Does.Contain(ground), b.Name);
                zone.RemoveEntity(corpse);
                Assert.True(actor.GetPart<InventoryPart>().AddObject(corpse));
                Assert.AreEqual(ground, InventorySystem.GetActions(actor, corpse).Single(a => a.Command == "Harvest").Hint, b.Name);
                Assert.That(Read(corpse, actor, zone), Does.Contain(ground), b.Name);
                Assert.False(harvest.Harvested);
                Assert.AreSame(corpse, actor.GetPart<InventoryPart>().Objects.Single(e => e == corpse));
            }
        }

        [Test]
        public void AnOlderCorpseUsesOnlyItsOwnSavedHarvestTerms()
        {
            var zone = new Zone("saved-body");
            var actor = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor, 10, 10));
            var corpse = Remains(zone, "Reedfrog");
            zone.GetCell(11, 10).IsVisible = zone.GetCell(11, 10).Explored = true;
            var harvest = corpse.GetPart<HarvestablePart>();
            harvest.YieldBlueprint = "Bone";
            harvest.YieldMin = harvest.YieldMax = 3;
            harvest.YieldChance = 55;
            Assert.That(Read(corpse, actor, zone), Does.Contain("bone ×3").And.Contain("55%").And.Not.Contain("frog oil"));
            harvest.YieldChance = 0;
            Assert.That(Read(corpse, actor, zone), Does.Contain("nothing").IgnoreCase.And.Not.Contain("bone"));
            Assert.True(DensityHarvestSecurityTests.Act(corpse, actor, zone));
            Assert.True(harvest.Harvested);
            Assert.That(Read(corpse, actor, zone), Does.Not.Contain("Uses up"));
            Assert.False(DensityHarvestSecurityTests.Act(corpse, actor, zone));
        }

        [TestCase("fog")] [TestCase("unexplored")] [TestCase("invisible")] [TestCase("other pack")]
        [TestCase("spent")] [TestCase("bad yield")] [TestCase("unknown product")] [TestCase("missing tag")]
        [TestCase("no viewer")] [TestCase("living")] [TestCase("container")] [TestCase("currency")]
        public void NoHarvestForecastForHiddenOrUnusableRemains(string reason)
        {
            var zone = new Zone("disclosure");
            var actor = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor, 10, 10));
            var corpse = Remains(zone, "Reedfrog");
            zone.GetCell(11, 10).IsVisible = reason != "fog";
            zone.GetCell(11, 10).Explored = reason != "unexplored";
            var harvest = corpse.GetPart<HarvestablePart>();
            if (reason == "invisible") corpse.GetPart<RenderPart>().Visible = false;
            if (reason == "other pack")
            {
                zone.RemoveEntity(corpse);
                Assert.True(scope.Factory.CreateEntity("Player").GetPart<InventoryPart>().AddObject(corpse));
            }
            if (reason == "spent") harvest.Harvested = true;
            if (reason == "bad yield") harvest.YieldMax = 0;
            if (reason == "unknown product") harvest.YieldBlueprint = "UnknownProduct";
            if (reason == "missing tag") corpse.Tags.Remove("Corpse");
            if (reason == "living") corpse.SetTag("Creature");
            if (reason == "container") corpse.AddPart(new ContainerPart());
            if (reason == "currency") harvest.YieldBlueprint = "GoldCoin";
            var viewer = reason == "no viewer" ? null : actor;
            Assert.That(Read(corpse, viewer, zone), Does.Not.Contain("frog oil").And.Not.Contain("Uses up"));
            foreach (var row in WorldInteractionSystem.GatherActions(corpse, viewer).Where(a => a.Command == "Harvest"))
                Assert.IsEmpty(row.Hint);
        }

        [Test] public void CleanBoneSceneryYieldsExistingBoneWithoutRemovingOtherOccupants()
        {
            var zone=new Zone("bones");var actor=scope.Factory.CreateEntity("Player");var bones=scope.Factory.CreateEntity("Bones");var floor=scope.Factory.CreateEntity("Floor");zone.AddEntity(actor,10,10);zone.AddEntity(bones,11,10);zone.AddEntity(floor,11,10);
            Assert.True(WorldInteractionSystem.GatherActions(bones,actor).Any(a=>a.Command=="Harvest"));Assert.True(DensityHarvestSecurityTests.Act(bones,actor,zone));
            Assert.True(actor.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName=="Bone"));Assert.IsNull(zone.GetEntityCell(bones));Assert.NotNull(zone.GetEntityCell(floor));
        }
        [TestCase("Villager")] [TestCase("VillageChild")] [TestCase("PetDog")] [TestCase("GlassScorpion")] [TestCase("GinFrog")] [TestCase("Mogu")]
        public void ProtectedPeopleAndUnresolvedFamiliesDoNotAcquireMeatRewards(string species)
        {Assert.IsNull(scope.Factory.CreateEntity(species).GetPart<CorpsePart>()?.HarvestBlueprint);}
        [Test] public void AuthoredBogBodyRemainsUntouchedAndConstructSalvageStaysMineral()
        {Assert.IsNull(scope.Factory.CreateEntity("BogTakenBody").GetPart<HarvestablePart>());Assert.AreEqual("GlowQuartz",scope.Factory.CreateEntity("StoneGolem").GetPart<CorpsePart>().HarvestBlueprint);}
    }
}
