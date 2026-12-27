using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S7-S9: readers say what the simulation
    /// will actually do, on real blueprints.</summary>
    public sealed class WorldFactsTests : FiftyWorldFixture
    {
        // ── material behaviour ───────────────────────────────────
        [TestCase("DryBrush", "catches fire easily")] [TestCase("Bush", "catches fire easily")]
        [TestCase("Chest", "burns")] [TestCase("Tree", "burns, but slow to catch")]
        [TestCase("LongSword", "carries electricity")] [TestCase("CopperPipe", "carries electricity")]
        [TestCase("StoneWall", null)] [TestCase("Campfire", null)] [TestCase("MarlbackScrabbler", null)] [TestCase("Player", null)]
        public void BehaviourIsReadFromTheRulesThatDecideIt(string blueprint, string expected)
        {
            var thing = Factory.CreateEntity(blueprint); Assert.NotNull(thing, blueprint);
            Assert.AreEqual(expected, MaterialBehaviour.Describe(thing));
        }
        [Test] public void EverythingSaidToBurnTakesFire_AndEverythingElseRefuses()
        {
            int burns = 0, refuses = 0;
            foreach (var name in Factory.Blueprints.Keys.ToArray())
            {
                var thing = Factory.CreateEntity(name); if (thing?.GetPart<MaterialPart>() == null || thing.GetPart<ThermalPart>() == null
                    || thing.HasTag("Creature") || thing.HasTag("Player") || thing.HasEffect<BurningEffect>()) continue;
                bool said = MaterialBehaviour.Describe(thing)?.Contains("burns") == true || MaterialBehaviour.Describe(thing)?.Contains("fire") == true;
                var heat = GameEvent.New("ApplyHeat"); heat.SetParameter("Joules", 60000f); heat.SetParameter("Radiant", false);
                thing.FireEvent(heat); heat.Release();
                Assert.AreEqual(said, thing.HasEffect<BurningEffect>(), name);
                if (said) burns++; else refuses++;
            }
            Assert.Greater(burns, 20); Assert.Greater(refuses, 20);
        }
        [Test] public void ExamineCarriesTheBehaviourAndKeepsTheMaterial()
        {
            var chest = Place("Chest"); var cell = Zone.GetCell(11, 10); cell.IsVisible = cell.Explored = true;
            if (!chest.HasPart<ExaminablePart>()) chest.AddPart(new ExaminablePart());
            var facts = ExamineDocumentBuilder.BuildWorld(chest, Zone, cell, Actor).Facts;
            Assert.AreEqual("Wood", facts.Single(f => f.Label == "Material").Value);
            Assert.AreEqual("burns", facts.Single(f => f.Label == "Behaviour").Value);
        }

        // ── acid keeps its author ────────────────────────────────
        [Test] public void ACreatureFinishedByAcidIsCreditedToWhoeverAppliedIt()
        {
            var victim = Factory.CreateEntity("MarlbackScrabbler"); Assert.True(Zone.AddEntity(victim, 12, 10));
            if (victim.GetPart<MaterialPart>()?.HasMaterialTag("Organic") != true) Assert.Fail("fixture needs organic flesh");
            victim.GetStat("Hitpoints").BaseValue = 1; int xp = Actor.GetStatValue("Experience", 0);
            Assert.True(victim.ApplyEffect(new AcidicEffect(1f), Actor, Zone));
            var turn = GameEvent.New("BeginTakeAction"); turn.SetParameter("Zone", (object)Zone);
            victim.GetEffect<AcidicEffect>().OnTurnStart(victim, turn); turn.Release();
            Assert.LessOrEqual(victim.GetStatValue("Hitpoints"), 0); Assert.Greater(Actor.GetStatValue("Experience", 0), xp);
        }

        // ── the bed says what is wrong with it ───────────────────
        string Growth(Entity crop)
        { var cell = Zone.GetEntityCell(crop); cell.IsVisible = true; return crop.GetPart<CropPart>().DescribeGrowth(Zone, cell); }
        [Test] public void AFloodedBedSaysItIsFlooded()
        {
            var crop = Crop(); StringAssert.Contains("Use a vessel of clean water", Growth(crop));
            var pool = Pool(11); string flooded = Growth(crop);
            StringAssert.Contains("flooded", flooded); StringAssert.DoesNotContain("no prepared bed", flooded);
            Assert.That(flooded, Does.Contain("ordinary rain").And.Contain("Conjure Rain still"));
            Zone.RemoveEntity(pool); StringAssert.DoesNotContain("flooded", Growth(crop));
        }
        [Test] public void ConjuredRainReachesTheRootsEvenWhenAStandingPoolBlocksHandWatering()
        {
            var crop = Crop();
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            var flask = Flask();
            bool CanWater() => Actions(flask).Any(row => CropWateringService.IsPackCommand(row.Command));
            Assert.True(CanWater());
            Pool();
            Assert.False(CanWater());
            var skills = Actor.GetPart<SkillsPart>();
            if (skills == null) Actor.AddPart(skills = new SkillsPart());
            if (!Actor.HasPart<ActivatedAbilitiesPart>()) Actor.AddPart(new ActivatedAbilitiesPart());
            var rain = new Hydromancy_ConjureRain();
            Assert.True(skills.AddSkill(rain));
            Assert.True(rain.Cast(Zone, Zone.GetCell(10, 10)));
            Assert.AreEqual(Hydromancy_ConjureRain.MOISTURE_TICKS, crop.GetPart<CropPart>().MoistureTicks);
            StringAssert.Contains("Enough water", Growth(crop));
        }

        [Test] public void BareGroundStillSaysThereIsNoPreparedBed()
        {
            var crop = Crop(prepared: false); StringAssert.Contains("no prepared bed", Growth(crop));
            Pool(11); StringAssert.Contains("no prepared bed", Growth(crop));
        }
    }
}
