using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Docs/SYSTEMIC-DEPTH.md §S1-S3. A theory learned with one spell should
    /// hold for the next: a bolt touches the ground where it lands, metal on
    /// the ground carries charge as it does in a hand, and a body on fire is
    /// a flame to the oil it stands in.
    /// </summary>
    public class ElementGroundContactTests
    {
        [SetUp] public void SetUp()
        {
            SpellCastFixture.Reset(); Diag.ResetAll();
            LiquidRegistry.ResetForTests();
            LiquidRegistry.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(Application.dataPath,
                "Resources/Content/Data/LiquidDefinitions"), "*.json").Select(File.ReadAllText).ToList());
            TileReactionSystem.ResetForTests();
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Data/TileReactions/Reactions.json")));
        }
        [TearDown] public void TearDown()
        {
            TileReactionSystem.ResetForTests(); LiquidRegistry.ResetForTests();
            ResonanceSystem.ResetForTests(); SpellCastFixture.RestoreRuntime();
        }

        static void Coat(Zone zone, string liquid, int x0, int x1, int y = 5)
        { for (int x = x0; x <= x1; x++) zone.TileState.WriteCoating(x, y, liquid, 20); }
        static int Lost(Entity e) => 200 - e.GetStatValue("Hitpoints");
        static Entity Thing(Zone zone, string name, int x, int y, string tags, float conductivity = 0.8f)
        {
            var e = new Entity { ID = name + x, BlueprintName = name };
            e.AddPart(new RenderPart { DisplayName = name }); e.AddPart(new PhysicsPart { Takeable = true });
            var m = new MaterialPart { MaterialID = "Iron", MaterialTagsRaw = tags, Conductivity = conductivity };
            e.AddPart(m); m.Initialize();
            Assert.True(zone.AddEntity(e, x, y)); return e;
        }

        // ── S1: bolts land somewhere ─────────────────────────────

        [Test] public void ArcBolt_IntoAPuddle_ReachesTheOtherBodyStandingInIt()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "water", 7, 9);
            f.Creature("struck", 7, 5); var other = f.Creature("other", 9, 5);
            Assert.True(f.Cast(f.Learn<Galvanism_ArcBolt>()));
            Assert.AreEqual(5, Lost(other)); Assert.True(other.HasEffect<ElectrifiedEffect>());
        }
        [Test] public void ArcBolt_OnDryGround_ReachesOnlyItsTarget()
        {
            var f = new SpellCastFixture(); f.Creature("struck", 7, 5); var other = f.Creature("other", 9, 5);
            Assert.True(f.Cast(f.Learn<Galvanism_ArcBolt>()));
            Assert.AreEqual(0, Lost(other)); Assert.False(other.HasEffect<ElectrifiedEffect>());
        }
        [Test] public void ArcBolt_DoesNotShockACasterOutsideTheWater()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "water", 6, 9); f.Creature("struck", 7, 5);
            Assert.True(f.Cast(f.Learn<Galvanism_ArcBolt>()));
            Assert.AreEqual(0, Lost(f.Actor));
        }
        [Test] public void ArcBolt_ShocksACasterStandingInTheSameWater()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "water", 5, 7); f.Creature("struck", 7, 5);
            Assert.True(f.Cast(f.Learn<Galvanism_ArcBolt>()));
            Assert.AreEqual(5, Lost(f.Actor), "The rule is the same for everyone in the water.");
        }
        [Test] public void Kindle_LightsTheOilUnderItsTarget_AndSpreads()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "oil", 7, 8);
            f.Creature("struck", 7, 5); var other = f.Creature("other", 8, 5);
            Assert.True(f.Cast(f.Learn<Pyromancy_Kindle>()));
            Assert.False(f.Zone.TileState.HasCoating(7, 5, "oil"));
            Assert.AreEqual(8, Lost(other));
        }
        [TestCase("visible")]
        [TestCase("hidden")]
        [TestCase("unexplored")]
        [TestCase("out of view")]
        [TestCase("two blockers")]
        [TestCase("hidden gate")]
        public void AStoppedBoltNamesOnlyOneClearlyVisibleObstacle(string view)
        {
            using var content = new HaulingContentScope();
            var f = new SpellCastFixture();
            var light = content.Factory.CreateEntity("WatchLantern");
            light.GetPart<RenderPart>().Visible = view != "hidden";
            Assert.True(f.Zone.AddEntity(light, 7, 5));
            var at = f.Zone.GetCell(7, 5);
            at.IsVisible = view != "out of view";
            at.Explored = view != "unexplored";
            if (view is "two blockers" or "hidden gate")
            {
                var gate = new Entity();
                gate.SetTag("Solid");
                gate.AddPart(new RenderPart { Visible = view == "two blockers", DisplayName = "gate" });
                Assert.True(f.Zone.AddEntity(gate, 7, 5));
            }
            Assert.True(f.Cast(f.Learn<Pyromancy_Kindle>()));
            var entry = CombatHistory.At(CombatHistory.Count - 1);
            string card = CombatLogView.Heading(entry, true) + " " +
                string.Join(" ", CombatLogView.Summary(entry, 3, 24).Select(row => row.Text));
            string log = string.Join(" ", MessageLog.GetRecent(10));
            Assert.That(card, Does.Contain("Kindle"));
            Assert.True(entry.Facts.Any(fact => fact.Kind == CombatChange.Block));
            foreach (var output in new[] { card, log })
                if (view is "visible" or "hidden gate")
                    Assert.That(output, Does.Contain("watch lantern").IgnoreCase.And.Not.Contain("gate"));
                else Assert.That(output, Does.Contain("obstacle").And.Not.Contain("lantern").And.Not.Contain("gate"));
        }

        [Test] public void Kindle_LeavesDryGroundUnlit()
        {
            var f = new SpellCastFixture(); f.Creature("struck", 7, 5); var other = f.Creature("other", 8, 5);
            Assert.True(f.Cast(f.Learn<Pyromancy_Kindle>()));
            Assert.False(f.Zone.TileState.HasResidue(7, 5, "embers")); Assert.AreEqual(0, Lost(other));
        }
        [Test] public void BoltsThatHitNobody_LandAtTheEndOfTheirReach()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "oil", 10, 10);
            Assert.True(f.Cast(f.Learn<Pyromancy_Kindle>())); // range 5: 6..10
            Assert.False(f.Zone.TileState.HasCoating(10, 5, "oil"));

            f = new SpellCastFixture(); Coat(f.Zone, "water", 11, 11);
            Assert.True(f.Cast(f.Learn<Cryomancy_IceLance>())); // range 6: 6..11
            Assert.True(f.Zone.TileState.HasCoating(11, 5, "ice"));
        }
        [TestCase(1)] [TestCase(500)]
        public void IceLance_IcesTheGroundWhetherOrNotItsTargetLives(int hp)
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "water", 7, 7); var struck = f.Creature("struck", 7, 5);
            struck.Statistics["Hitpoints"].BaseValue = hp;
            Assert.True(f.Cast(f.Learn<Cryomancy_IceLance>()));
            Assert.AreEqual(hp == 1, struck.GetStatValue("Hitpoints", 0) <= 0);
            Assert.True(f.Zone.TileState.HasCoating(7, 5, "ice"));
        }
        [Test] public void ABoltPassesOverTheGroundItDoesNotLandOn()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "oil", 7, 7); f.Creature("struck", 9, 5);
            Assert.True(f.Cast(f.Learn<Pyromancy_Kindle>()));
            Assert.True(f.Zone.TileState.HasCoating(7, 5, "oil"));
        }
        [TestCase(typeof(Pyromancy_EmberVein))] [TestCase(typeof(Pyromancy_Conflagration))]
        public void FireThatSweepsTheGround_LightsTheOilItCrosses(System.Type spell)
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "oil", 7, 7); Coat(f.Zone, "water", 6, 6);
            var bystander = f.Creature("beyond", 7, 9);
            Assert.True(f.Cast(f.Learn(spell)));
            Assert.False(f.Zone.TileState.HasCoating(7, 5, "oil"));
            Assert.False(f.Zone.TileState.HasCoating(6, 5, "water"), "flame boils water off, as every other fire does");
            Assert.AreEqual(0, Lost(bystander)); Assert.AreEqual(0, Lost(f.Actor));

            f = new SpellCastFixture(); Coat(f.Zone, "oil", 15, 15);
            Assert.True(f.Cast(f.Learn(spell)));
            Assert.True(f.Zone.TileState.HasCoating(15, 5, "oil"), "out of reach");
        }
        [Test] public void Thunderclap_ChargesTheWaterInItsBlast_AndTheWaterCarriesIt()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "water", 7, 9);
            var wader = f.Creature("wader", 9, 5); var onDryGround = f.Creature("dry", 9, 8);
            Assert.True(f.Cast(f.Learn<Galvanism_Thunderclap>()));
            Assert.True(wader.HasEffect<ElectrifiedEffect>(), "outside the blast, but in the same water");
            Assert.False(onDryGround.HasEffect<ElectrifiedEffect>()); Assert.False(f.Actor.HasEffect<ElectrifiedEffect>());

            // Charge steps to conductive ground next door, so a pool must clear the blast by a tile.
            f = new SpellCastFixture(); Coat(f.Zone, "water", 9, 10);
            wader = f.Creature("wader", 10, 5);
            Assert.True(f.Cast(f.Learn<Galvanism_Thunderclap>()));
            Assert.False(wader.HasEffect<ElectrifiedEffect>(), "the blast never reached that water");
        }
        [Test] public void Conflagration_DoesNotLightTheOilUnderItsCaster()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "oil", 5, 5);
            Assert.True(f.Cast(f.Learn<Pyromancy_Conflagration>()));
            Assert.True(f.Zone.TileState.HasCoating(5, 5, "oil"));
        }
        [Test] public void Calm_AndQuench_WriteNoEnergyToTheGround()
        {
            foreach (var type in new[] { typeof(Spellcraft_Calm), typeof(Hydromancy_Quench) })
            {
                var f = new SpellCastFixture(); f.Creature("struck", 7, 5); f.Cast(f.Learn(type));
                Assert.AreEqual(0, f.Zone.TileState.Heat(7, 5) + f.Zone.TileState.Cold(7, 5) + f.Zone.TileState.Charge(7, 5), type.Name);
            }
        }

        // ── S2: metal is metal ───────────────────────────────────

        [TestCase("Metal", true)] [TestCase("Conductor", true)] [TestCase("Wood", false)]
        public void AThingLyingBetweenTwoPuddles_CarriesTheChargeOnlyIfItIsMetal(string tag, bool carries)
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "water", 7, 7); Coat(f.Zone, "water", 9, 9);
            f.Creature("struck", 7, 5); var far = f.Creature("far", 9, 5);
            Thing(f.Zone, "dropped", 8, 5, tag);
            Assert.True(f.Cast(f.Learn<Galvanism_ArcBolt>()));
            Assert.AreEqual(carries ? 5 : 0, Lost(far));
        }

        // ── S3: a burning body is a flame ────────────────────────

        static void Tick(Entity e, Zone zone)
        {
            var ev = GameEvent.New("BeginTakeAction"); ev.SetParameter("Zone", (object)zone);
            e.GetEffect<BurningEffect>().OnTurnStart(e, ev); ev.Release();
        }
        [Test] public void ABurningBodyLightsTheOilItStandsIn()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "oil", 7, 8);
            var alight = f.Creature("alight", 7, 5); var other = f.Creature("other", 8, 5);
            Assert.True(alight.ApplyEffect(new BurningEffect(2f), f.Actor, f.Zone));
            Tick(alight, f.Zone);
            Assert.False(f.Zone.TileState.HasCoating(7, 5, "oil")); Assert.AreEqual(8, Lost(other));
        }
        [Test] public void ABurningBodyDoesNotBoilTheWaterOrMarkBareGround()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "water", 7, 7);
            var alight = f.Creature("alight", 7, 5); var bare = f.Creature("bare", 12, 5);
            alight.ApplyEffect(new BurningEffect(2f), f.Actor, f.Zone); bare.ApplyEffect(new BurningEffect(2f), f.Actor, f.Zone);
            Tick(alight, f.Zone); Tick(bare, f.Zone);
            Assert.True(f.Zone.TileState.HasCoating(7, 5, "water"));
            Assert.AreEqual(0, f.Zone.TileState.Heat(12, 5)); Assert.False(f.Zone.TileState.HasResidue(12, 5, "embers"));
        }
        [Test] public void ALethalOilFireStopsTheBurningTurnCleanly()
        {
            var f = new SpellCastFixture(); Coat(f.Zone, "oil", 7, 7); var alight = f.Creature("alight", 7, 5);
            alight.GetStat("Hitpoints").BaseValue = 9;
            alight.ApplyEffect(new BurningEffect(0.5f), f.Actor, f.Zone);
            Assert.DoesNotThrow(() => Tick(alight, f.Zone));
            Assert.LessOrEqual(alight.GetStatValue("Hitpoints"), 0); Assert.IsNull(f.Zone.GetEntityCell(alight));
        }

        // ── S4: heat that falls short says so ────────────────────

        [TestCase(true)] [TestCase(false)] public void Kindle_ThatDoesNotIgnite_SaysTheHeatFellShortWhereItIsSeen(bool visible)
        {
            var f = new SpellCastFixture(); var target = f.Creature("target", 7, 5);
            target.AddPart(new MaterialPart { MaterialID = "Flesh", Combustibility = 1f });
            var thermal = new ThermalPart { FlameTemperature = 500f, HeatCapacity = 2f }; target.AddPart(thermal);
            var bolt = f.Learn<Pyromancy_Kindle>();
            f.Zone.GetCell(7, 5).IsVisible = visible;
            f.Zone.GetCell(7, 5).Explored = true;
            Assert.True(f.Cast(bolt)); Assert.False(target.HasEffect<BurningEffect>());
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            if (!visible)
            {
                StringAssert.DoesNotContain("not hot enough", string.Join("\n", MessageLog.GetRecent(10)));
                Assert.False(cast.Facts.Any(fact => fact.Text.Contains("hot enough") || fact.Subject == "target"));
                return;
            }
            StringAssert.Contains("not hot enough to catch", string.Join("\n", MessageLog.GetRecent(10)));
            var lines = CombatLogView.Summary(cast, 3, 24).Select(line => line.Text).ToArray();
            Assert.That(lines, Does.Contain("Kindle"));
            Assert.True(lines.Any(text => text.Contains("HP")));
            Assert.That(lines, Does.Contain("Not hot enough to burn"));
            MessageLog.Clear(); thermal.Temperature = 325f;
            f.Actor.GetPart<ActivatedAbilitiesPart>().AbilityList.ForEach(a => a.CooldownRemaining = 0);
            Assert.True(f.Cast(bolt)); Assert.True(target.HasEffect<BurningEffect>());
            StringAssert.DoesNotContain("not hot enough", string.Join("\n", MessageLog.GetRecent(10)));
            Assert.False(CombatHistory.At(CombatHistory.Count - 1).Facts.Any(fact => fact.Text.Contains("hot enough")));
        }

        [Test] public void Kindle_OnADrenchedTarget_ExplainsTheFailedIgnitionBesideTheDamage()
        {
            var f = new SpellCastFixture();
            var target = f.Creature("scrabbler", 7, 5);
            f.Zone.GetCell(7, 5).IsVisible = f.Zone.GetCell(7, 5).Explored = true;
            target.AddPart(new MaterialPart { MaterialID = "Flesh", Combustibility = 1f });
            target.AddPart(new ThermalPart { FlameTemperature = 350f, HeatCapacity = 1f });
            Assert.True(target.ApplyEffect(new WetEffect(), f.Actor, f.Zone));
            Assert.True(f.Cast(f.Learn<Pyromancy_Kindle>()));
            Assert.False(target.HasEffect<BurningEffect>());
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            var summary = CombatLogView.Summary(cast, 3, 24).Select(line => line.Text).ToArray();
            Assert.That(summary, Does.Contain("Too wet to catch fire").And.Not.Contain("Not hot enough to burn"));
            Assert.True(summary.Any(text => text.Contains("HP")));
            Assert.True(cast.Facts.Any(fact => fact.Text == "Too wet to catch fire" && fact.Subject == "scrabbler"));
        }

        // ── S10: one grip, one rule about what freezes ───────────

        // With a body in the line the grip already iced brine and mire. An
        // empty line used to accept fresh water only.
        [TestCase("water", true), TestCase("brine", true), TestCase("bog-mire", true)]
        [TestCase("oil", false), TestCase("honey", false), TestCase("ice", false)]
        public void RimeGrip_OnAnEmptyLine_FreezesWhateverColdFreezes(string liquid, bool freezes)
        {
            var f = new SpellCastFixture(); Coat(f.Zone, liquid, 8, 8);
            Assert.AreEqual(freezes, f.Cast(f.Learn<Cryomancy_RimeGrip>()));
            Assert.AreEqual(freezes || liquid == "ice", f.Zone.TileState.HasCoating(8, 5, "ice"));
            Assert.AreEqual(freezes || liquid == "ice" ? 0 : 20, f.Zone.TileState.CoatingTurns(8, 5, liquid == "ice" ? "water" : liquid));
            Assert.AreEqual(0, f.Zone.TileState.Cold(7, 5), "dry ground on the way is not chilled");
        }
    }
}
