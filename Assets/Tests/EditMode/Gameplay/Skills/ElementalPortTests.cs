using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The second (final) elemental batch of the mutations→skills
    /// migration — twelve ported powers across Cryomancy (IceLance,
    /// RimeNova, ChillDraft), Galvanism (ArcBolt, Thunderclap),
    /// Hydromancy (Quench, ConjureWater, ConjureRain, DryingBreeze),
    /// Corrosion (AcidSpray) and Spellcraft (WardGleam, Calm) — plus the
    /// grimoire repoints and the Calm starting-kit flip.
    ///
    /// <para>All casts dispatch through <c>FireEvent</c> with the
    /// InputHandler's exact parameter conventions — never by calling
    /// OnCommand directly (the blind spot that let six rites ship
    /// dead).</para>
    /// </summary>
    public class ElementalPortTests
    {
        private static EntityFactory _factory;

        [OneTimeSetUp]
        public void LoadBlueprintsOnce()
        {
            _factory = new EntityFactory();
            string path = Path.Combine(Application.dataPath,
                "Resources/Content/Blueprints/Objects.json");
            _factory.LoadBlueprints(File.ReadAllText(path));
        }

        [SetUp]
        public void SetUp()
        {
            Diag.ResetAll();
            MessageLog.Clear();
            AsciiFxBus.Clear();
        }

        // ── Fixtures ─────────────────────────────────────────────────

        private static Entity Caster(Zone zone, int x, int y)
        {
            var e = new Entity { ID = "caster", BlueprintName = "Player" };
            e.Tags["Creature"] = "";
            e.Tags["Player"] = "";
            e.AddPart(new ActivatedAbilitiesPart());
            e.AddPart(new SkillsPart());
            zone.AddEntity(e, x, y);
            return e;
        }

        private static T Learn<T>(Entity caster) where T : BaseSkillPart, new()
        {
            var skill = new T();
            Assert.IsTrue(caster.GetPart<SkillsPart>().AddSkill(skill),
                $"fixture: {typeof(T).Name} must attach");
            return skill;
        }

        private static Entity MarlbackScrabbler(Zone zone, int x, int y, int hp = 20)
        {
            var e = new Entity { ID = "marlback" + x + "_" + y, BlueprintName = "MarlbackScrabbler" };
            e.Tags["Creature"] = "";
            e.AddPart(new PhysicsPart { Solid = true });
            e.Statistics["Hitpoints"] = new Stat
            { Owner = e, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
            zone.AddEntity(e, x, y);
            return e;
        }

        /// <summary>A thermally-live prop (a tar seep, a barrel).</summary>
        private static Entity ThermalProp(Zone zone, int x, int y, float temperature = 25f)
        {
            var e = new Entity { ID = "prop" + x + "_" + y, BlueprintName = "TarSeep" };
            e.AddPart(new PhysicsPart { Solid = false });
            e.AddPart(new MaterialPart { MaterialTagsRaw = "Organic", Combustibility = 0.5f });
            e.AddPart(new ThermalPart { Temperature = temperature, HeatCapacity = 1.0f });
            zone.AddEntity(e, x, y);
            return e;
        }

        private static Entity Crate(Zone zone, int x, int y, string materialTags)
        {
            var e = new Entity { ID = "crate" + x + "_" + y, BlueprintName = "Crate" };
            e.AddPart(new PhysicsPart { Solid = false });
            e.AddPart(new DestructiblePart { HP = 10, MaxHP = 10 });
            e.AddPart(new MaterialPart { MaterialTagsRaw = materialTags });
            zone.AddEntity(e, x, y);
            return e;
        }

        private static (bool handled, bool blocks) Cast(
            Entity caster, Zone zone, string command,
            int dx = 0, int dy = 0, Cell targetCell = null, int range = 5)
        {
            var src = zone.GetEntityCell(caster);
            var cmd = GameEvent.New(command);
            cmd.SetParameter("Zone", (object)zone);
            cmd.SetParameter("RNG", (object)new System.Random(11));
            cmd.SetParameter("SourceCell", (object)src);
            cmd.SetParameter("DirectionX", dx);
            cmd.SetParameter("DirectionY", dy);
            cmd.SetParameter("Range", range);
            if (targetCell != null) cmd.SetParameter("TargetCell", (object)targetCell);
            caster.FireEvent(cmd);
            bool handled = cmd.Handled;
            bool blocks = cmd.GetParameter<bool>("BlocksTurnAdvance");
            cmd.Release();
            return (handled, blocks);
        }

        private static ActivatedAbility Ability(Entity caster, string command)
        {
            var abilities = caster.GetPart<ActivatedAbilitiesPart>();
            for (int i = 0; i < abilities.AbilityList.Count; i++)
                if (abilities.AbilityList[i].Command == command)
                    return abilities.AbilityList[i];
            return null;
        }

        // ── Projectiles: the four bolts land their riders ────────────

        [Test]
        public void IceLance_ChillsWhatItImpales()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Cryomancy_IceLance>(caster);
            var target = MarlbackScrabbler(zone, 8, 5);
            target.AddPart(new ThermalPart { Temperature = 25f, HeatCapacity = 1.0f });

            var (handled, _) = Cast(caster, zone, "CommandIceLance", dx: 1, range: 6);

            Assert.IsTrue(handled, "the lance fired");
            Assert.Less(target.GetStatValue("Hitpoints", 20), 20, "1d6 Cold landed");
            Assert.Less(target.GetPart<ThermalPart>().Temperature, 25f,
                "the −300J chill landed through the thermal pipeline");
            Assert.Greater(Ability(caster, "CommandIceLance").CooldownRemaining, 0,
                "a fired lance is a consumed cast");
        }

        [Test]
        public void ArcBoltDelayedKillRewardsCaster()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Galvanism_ArcBolt>(caster);
            caster.Statistics["Experience"] = new Stat { Owner = caster, Name = "Experience", Max = 1000 };
            var target = MarlbackScrabbler(zone, 7, 5, hp: 30);
            target.Statistics["XPValue"] = new Stat { Owner = target, Name = "XPValue", BaseValue = 20, Max = 100 };
            var witness = new FiftyCombatStatusTests.DeathWitness();
            target.AddPart(witness);
            var (handled, _) = Cast(caster, zone, "CommandArcBolt", dx: 1);
            Assert.True(handled);
            Assert.True(target.HasEffect<ElectrifiedEffect>());
            CombatSystem.ApplyDamage(target, target.GetStatValue("Hitpoints") - 1, null, zone);
            Assert.Zero(caster.GetStatValue("Experience"));
            FiftyCombatStatusTests.Tick(target, zone, "BeginTakeAction");
            Assert.AreEqual(1, witness.Deaths);
            Assert.AreSame(caster, witness.Killer);
            Assert.AreEqual(20, caster.GetStatValue("Experience"));
        }

        [Test]
        public void ArcBolt_ElectrifiesTheStruckCreature()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Galvanism_ArcBolt>(caster);
            var target = MarlbackScrabbler(zone, 7, 5, hp: 30);

            var (handled, _) = Cast(caster, zone, "CommandArcBolt", dx: 1);

            Assert.IsTrue(handled);
            Assert.Less(target.GetStatValue("Hitpoints", 30), 30, "1d8 Electric landed");
            Assert.IsTrue(target.HasEffect<ElectrifiedEffect>(),
                "the survivor carries the full charge");
        }

        [Test]
        public void Quench_SoaksAndCoolsTheTarget()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Hydromancy_Quench>(caster);
            var target = MarlbackScrabbler(zone, 7, 5, hp: 30);
            target.AddPart(new ThermalPart { Temperature = 60f, HeatCapacity = 1.0f });

            var (handled, _) = Cast(caster, zone, "CommandQuench", dx: 1);

            Assert.IsTrue(handled);
            Assert.IsTrue(target.HasEffect<WetEffect>(), "the soak is the spell's point");
            Assert.Less(target.GetPart<ThermalPart>().Temperature, 60f,
                "the −150J cooling pulse landed");
        }

        [Test]
        public void AcidSpray_EtchesTheTarget()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Corrosion_AcidSpray>(caster);
            var target = MarlbackScrabbler(zone, 7, 5, hp: 30);

            var (handled, _) = Cast(caster, zone, "CommandAcidSpray", dx: 1, range: 4);

            Assert.IsTrue(handled);
            Assert.IsTrue(target.HasEffect<AcidicEffect>(), "Acidic(0.8) rides the hit");
        }

        // ── Calm: pacify semantics, frozen duration, no damage ───────

        [TestCase("remains")]
        [TestCase("crate")]
        [TestCase("hidden")]
        [TestCase("fog")]
        public void CalmNamesOnlyTheSeenObstacleThatSpentTheCast(string kind)
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Spellcraft_Calm>(caster);
            Reveal(zone);
            var obstacle = kind == "crate" ? Crate(zone, 6, 5, "Wood") : ThermalProp(zone, 6, 5);
            obstacle.AddPart(new RenderPart { DisplayName = "old wood", Visible = kind != "hidden" });
            zone.GetEntityCell(obstacle).IsVisible = kind != "fog";
            var behind = MarlbackScrabbler(zone, 7, 5);
            var brain = new BrainPart();
            behind.AddPart(brain);
            var calm = Ability(caster, "CommandCalm");

            Assert.True(Cast(caster, zone, "CommandCalm", dx: 1, range: 6).handled);
            Assert.False(brain.HasGoal<NoFightGoal>());
            Assert.Greater(calm.CooldownRemaining, 0);
            var messages = MessageLog.GetMessages();
            bool visible = kind == "remains" || kind == "crate";
            Assert.AreEqual(visible ? 1 : 0, messages.FindAll(m => m.Contains("Calm stops at the old wood")).Count);
            if (!visible) Assert.False(messages.Exists(m => m.Contains("old wood")));
        }

        [Test]
        public void CalmCanStopAtAWalkableSprayPoolBeforeTheCreature()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Spellcraft_Calm>(caster);
            Reveal(zone);
            var pool = _factory.CreateEntity("SprayPool");
            Assert.True(zone.AddEntity(pool, 6, 5));
            var behind = MarlbackScrabbler(zone, 7, 5);
            var brain = new BrainPart();
            behind.AddPart(brain);

            Assert.True(Cast(caster, zone, "CommandCalm", dx: 1, range: 6).handled);
            Assert.False(brain.HasGoal<NoFightGoal>());
            Assert.Greater(Ability(caster, "CommandCalm").CooldownRemaining, 0);
            Assert.Contains("Calm stops at the spray pool.", MessageLog.GetMessages());
            Assert.That(GrimoireTooltipData.GetOrDefault("Spellcraft_Calm").Signature, Does.Contain("pools").IgnoreCase);
        }

        [TestCase(false)] [TestCase(true)]
        public void Calm_HiddenImpactRecastAndBreakingPeaceDoNotExposeTheTarget(bool hiddenBody)
        {
            var zone = new Zone("Z"); var caster = Caster(zone, 5, 5);
            Learn<Spellcraft_Calm>(caster);
            var target = MarlbackScrabbler(zone, 8, 5);
            target.AddPart(new RenderPart { Visible = !hiddenBody, DisplayName = "secret scrabbler" });
            zone.GetEntityCell(target).IsVisible = hiddenBody;
            var brain = new BrainPart(); target.AddPart(brain);
            for (int i = 0; i < 2; i++)
            {
                Ability(caster, "CommandCalm").CooldownRemaining = 0;
                Assert.True(Cast(caster, zone, "CommandCalm", dx: 1, range: 6).Item1);
                Assert.True(brain.HasGoal<NoFightGoal>());
            }
            brain.BreakDamageSensitivePeace();
            Assert.False(brain.HasGoal<NoFightGoal>());
            Assert.False(MessageLog.GetMessages().Exists(m => m.Contains("secret scrabbler")
                || m.Contains("becomes peaceful") || m.Contains("already at peace") || m.Contains("calm breaks")));
        }

        [Test]
        public void Calm_PacifiesWithoutDamage_AndDoesNotStack()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Spellcraft_Calm>(caster);
            var target = MarlbackScrabbler(zone, 8, 5);
            zone.GetEntityCell(target).IsVisible = true;
            var brain = new BrainPart();
            target.AddPart(brain);

            var (handled, _) = Cast(caster, zone, "CommandCalm", dx: 1, range: 6);

            Assert.IsTrue(handled, "the pulse fired");
            Assert.AreEqual(20, target.GetStatValue("Hitpoints", 0), "dice \"0\" — no damage");
            Assert.IsTrue(brain.HasGoal<NoFightGoal>(), "the target laid down arms");
            Assert.IsTrue(MessageLog.GetMessages().Exists(m => m.Contains("becomes peaceful")),
                "the pacify message names the change");

            // Second cast: the bolt still flies (consumed) but peace
            // does not stack — the mutation's exact idempotence.
            Ability(caster, "CommandCalm").CooldownRemaining = 0;
            MessageLog.Clear();
            var (handled2, _) = Cast(caster, zone, "CommandCalm", dx: 1, range: 6);
            Assert.IsTrue(handled2);
            Assert.IsTrue(MessageLog.GetMessages().Exists(m => m.Contains("is already at peace")),
                "re-calming reports rather than stacking");
        }

        [Test]
        public void Calm_DurationIsFrozenAtTheLevelOneValue()
        {
            // The level-scaling decision (plan §5): 40 + 1×10, flat.
            Assert.AreEqual(50, Spellcraft_Calm.CALM_DURATION);
        }

        // ── Rime Nova: creatures rime, scenery chills ────────────────

        [Test]
        public void RimeNova_RimesCreaturesAndChillsTheScenery()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Cryomancy_RimeNova>(caster);
            var target = MarlbackScrabbler(zone, 6, 5, hp: 30);
            var prop = ThermalProp(zone, 4, 5, temperature: 25f);

            var (handled, blocks) = Cast(caster, zone, "CommandRimeNova");

            Assert.IsTrue(handled);
            Assert.IsTrue(blocks, "the nova's ring FX gate the turn");
            Assert.Less(target.GetStatValue("Hitpoints", 30), 30, "1d6 Cold landed");
            Assert.IsTrue(target.HasEffect<FrozenEffect>(), "survivors are rimed");
            Assert.Less(prop.GetPart<ThermalPart>().Temperature, 25f,
                "the −200J sweep chills every ThermalPart prop in radius");
        }

        // ── Thunderclap: the conductor sweep goes through the matrix ─

        [Test]
        public void Thunderclap_ChargesConductorsAndRefusesWood()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Galvanism_Thunderclap>(caster);
            var target = MarlbackScrabbler(zone, 6, 5, hp: 40);
            target.ApplyEffect(new WetEffect(0.5f));
            var anvil = Crate(zone, 4, 5, "Metal");
            var woodCrate = Crate(zone, 5, 6, "Wood");

            var (handled, _) = Cast(caster, zone, "CommandThunderclap");

            Assert.IsTrue(handled);
            Assert.Less(target.GetStatValue("Hitpoints", 40), 40, "2d6 Electric landed");
            Assert.IsTrue(target.HasEffect<ElectrifiedEffect>(), "the soaked survivor is charged");
            Assert.IsTrue(anvil.HasEffect<ElectrifiedEffect>(),
                "metal scenery picks up the charge (via ObjectStatusMatrix)");
            Assert.IsFalse(woodCrate.HasEffect<ElectrifiedEffect>(),
                "counter-check: the matrix refuses a charge into wood");
        }

        // ── Utility casts ────────────────────────────────────────────

        [Test]
        public void ChillDraft_CoolsTheNeighborhood_AndAnEmptyCastStillConsumes()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Cryomancy_ChillDraft>(caster);
            var prop = ThermalProp(zone, 6, 5, temperature: 25f);

            var (handled, _) = Cast(caster, zone, "CommandChillDraft");

            Assert.IsTrue(handled);
            Assert.Less(prop.GetPart<ThermalPart>().Temperature, 25f);

            // Empty cast: the draft blew anyway — consumed, like the mutation.
            var zone2 = new Zone("Z2");
            var lonely = Caster(zone2, 5, 5);
            Learn<Cryomancy_ChillDraft>(lonely);
            var (handled2, _) = Cast(lonely, zone2, "CommandChillDraft");
            Assert.IsTrue(handled2, "an empty draft still consumes the cast");
            Assert.Greater(Ability(lonely, "CommandChillDraft").CooldownRemaining, 0);
        }

        [Test]
        public void DryingBreeze_StripsWetAroundAndOnTheCaster()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Hydromancy_DryingBreeze>(caster);
            caster.ApplyEffect(new WetEffect(0.9f));
            var neighbor = MarlbackScrabbler(zone, 6, 5);
            neighbor.ApplyEffect(new WetEffect(0.9f));

            var (handled, _) = Cast(caster, zone, "CommandDryingBreeze");

            Assert.IsTrue(handled);
            Assert.IsFalse(neighbor.HasEffect<WetEffect>(), "the neighbor dried off");
            Assert.IsFalse(caster.HasEffect<WetEffect>(), "the caster dries too");
        }

        [Test]
        public void ConjureRain_WatersTheCrop_AndFindsNoneGracefully()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 10, 10);
            Learn<Hydromancy_ConjureRain>(caster);
            var cropEntity = new Entity { ID = "crop", BlueprintName = "TestCrop" };
            var crop = new CropPart();
            cropEntity.Tags["Crop"] = "";
            cropEntity.AddPart(new PhysicsPart { Solid = false, Takeable = false });
            cropEntity.AddPart(crop);
            Assert.IsTrue(zone.AddEntity(cropEntity, 12, 10));

            var (handled, _) = Cast(caster, zone, "CommandConjureRain");

            Assert.IsTrue(handled);
            Assert.AreEqual(Hydromancy_ConjureRain.MOISTURE_TICKS, crop.MoistureTicks,
                "the crop's moisture topped up to the full 40 ticks");

            // No crops anywhere: the rain was still called — consumed.
            var zone2 = new Zone("Z2");
            var dryCaster = Caster(zone2, 5, 5);
            Learn<Hydromancy_ConjureRain>(dryCaster);
            MessageLog.Clear();
            var (handled2, _) = Cast(dryCaster, zone2, "CommandConjureRain");
            Assert.IsTrue(handled2, "rain with no crops is still a real cast");
            Assert.IsTrue(MessageLog.GetMessages().Exists(m => m.Contains("finds no crops")),
                "the message tells the player what the rain found");
        }

        [Test]
        public void ConjureWater_SpawnsAPuddleAndSoaksTheCell_RefusalIsFree()
        {
            var previousFactory = MaterialReactionResolver.Factory;
            MaterialReactionResolver.Factory = _factory;
            try
            {
                var zone = new Zone("Z");
                var caster = Caster(zone, 5, 5);
                Learn<Hydromancy_ConjureWater>(caster);
                // Non-solid, so the stream walks past it to full range —
                // the furthest passable cell is the landing spot.
                var prop = ThermalProp(zone, 7, 5);

                var (handled, _) = Cast(caster, zone, "CommandConjureWater",
                    dx: 1, range: 2);

                Assert.IsTrue(handled, "the stream landed");
                var landCell = zone.GetCell(7, 5);
                bool puddleThere = false;
                for (int i = 0; i < landCell.Objects.Count; i++)
                    if (landCell.Objects[i].BlueprintName == "WaterPuddle") puddleThere = true;
                Assert.IsTrue(puddleThere, "a WaterPuddle spawned at the landing cell");
                Assert.IsTrue(prop.HasEffect<WetEffect>(), "cell occupants are soaked");

                // Counter-check: no direction is a FREE refusal — no
                // cooldown burned (the F17 keybind bug, now impossible
                // by construction).
                var zone2 = new Zone("Z2");
                var caster2 = Caster(zone2, 5, 5);
                Learn<Hydromancy_ConjureWater>(caster2);
                var (handled2, _) = Cast(caster2, zone2, "CommandConjureWater",
                    dx: 0, dy: 0, range: 2);
                Assert.IsFalse(handled2, "no direction refuses the cast");
                Assert.AreEqual(0, Ability(caster2, "CommandConjureWater").CooldownRemaining,
                    "a refused cast burns no cooldown");
            }
            finally
            {
                MaterialReactionResolver.Factory = previousFactory;
            }
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void WardGleamExplainsWornGearAndPersonalAcidSeparately(bool worn, bool personal)
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Spellcraft_WardGleam>(caster);
            var inventory = new InventoryPart();
            caster.AddPart(inventory);
            var armor = _factory.CreateEntity("LeatherArmor");
            var spare = _factory.CreateEntity("Torch");
            float initial = armor.GetPart<MaterialPart>().Combustibility;
            inventory.AddObject(armor);
            inventory.AddObject(spare);
            Assert.True(inventory.Equip(armor, "Body"));
            if (worn) Assert.True(armor.ApplyEffect(new CharredEffect()));
            if (personal) Assert.True(caster.ApplyEffect(new AcidicEffect()));
            Assert.True(spare.ApplyEffect(new CharredEffect()));
            MessageLog.Clear();

            var (handled, _) = Cast(caster, zone, "CommandWardGleam");
            var lines = MessageLog.GetMessages();
            Assert.AreEqual(worn, handled);
            Assert.AreEqual(worn ? Spellcraft_WardGleam.COOLDOWN : 0, Ability(caster, "CommandWardGleam").CooldownRemaining);
            Assert.AreEqual(personal, caster.HasEffect<AcidicEffect>());
            Assert.True(spare.HasEffect<CharredEffect>());
            Assert.False(armor.HasEffect<CharredEffect>());
            Assert.AreEqual(initial, armor.GetPart<MaterialPart>().Combustibility);
            Assert.False(lines.Exists(line => line.Contains("torch")));
            Assert.AreEqual(worn ? 1 : 0, lines.FindAll(line => line.Contains("leather armor") && line.Contains("charring")).Count);
            Assert.AreEqual(!worn, lines.Exists(line => line.Contains("Nothing to cleanse on equipped gear")));
            Assert.AreEqual(personal, lines.Exists(line => line.Contains("Rinse acid") && line.Contains(AcidRinseActions.WaterCost + " clean water")));
        }

        [TestCase("acid", false, true)]
        [TestCase("oil", false, false)]
        [TestCase("water", false, false)]
        [TestCase("oil", true, true)]
        [TestCase("acid", true, true)]
        public void WardGleamCanPointToARinseWithoutChangingTheLiquid(string liquid, bool corrosion, bool rinse)
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            caster.AddPart(new InventoryPart());
            Learn<Spellcraft_WardGleam>(caster);
            var coat = new LiquidCoveredEffect(liquid, 21);
            Assert.True(caster.ApplyEffect(coat));
            if (corrosion) Assert.True(caster.ApplyEffect(new AcidicEffect()));
            MessageLog.Clear();
            Assert.False(Cast(caster, zone, "CommandWardGleam").Item1);
            var lines = MessageLog.GetMessages();
            Assert.AreEqual(rinse ? 1 : 0, lines.FindAll(line => line.Contains("Rinse acid")).Count);
            Assert.False(lines.Exists(line => line.Contains("coated in acid") && liquid != "acid"));
            Assert.AreSame(coat, caster.GetEffect<LiquidCoveredEffect>());
            Assert.AreEqual(21, coat.Amount);
            Assert.AreEqual(corrosion, caster.HasEffect<AcidicEffect>());
            Assert.AreEqual(0, Ability(caster, "CommandWardGleam").CooldownRemaining);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WardGleamReportsEachRemovedMarkOnceWithoutNamingAnotherWearersGear(bool player)
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            if (!player) caster.Tags.Remove("Player");
            Learn<Spellcraft_WardGleam>(caster);
            var inventory = new InventoryPart();
            caster.AddPart(inventory);
            var tool = _factory.CreateEntity("Torch");
            inventory.AddObject(tool);
            Assert.True(inventory.Equip(tool, "Hand"));
            Assert.True(tool.ApplyEffect(new AcidicEffect()));
            Assert.True(tool.ApplyEffect(new CharredEffect()));
            MessageLog.Clear();
            Assert.True(Cast(caster, zone, "CommandWardGleam").Item1);
            Assert.False(tool.HasEffect<AcidicEffect>() || tool.HasEffect<CharredEffect>());
            var messages = MessageLog.GetMessages().FindAll(line => line.Contains("torch"));
            Assert.AreEqual(player ? 2 : 0, messages.Count);
            Assert.AreEqual(player ? 1 : 0, messages.FindAll(line => line.Contains("charring")).Count);
        }

        [Test]
        public void WardGleam_CleansesEquipment_AndRefusesFreeWhenClean()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Learn<Spellcraft_WardGleam>(caster);
            var inventory = new InventoryPart();
            caster.AddPart(inventory);

            var sword = new Entity { BlueprintName = "Sword" };
            sword.AddPart(new RenderPart { DisplayName = "sword" });
            sword.AddPart(new MaterialPart { MaterialID = "Steel", MaterialTagsRaw = "Metal" });
            sword.ApplyEffect(new AcidicEffect(0.8f));
            sword.ApplyEffect(new CharredEffect());
            inventory.Objects.Add(sword);
            inventory.Equip(sword, "Hand");

            var (handled, _) = Cast(caster, zone, "CommandWardGleam");

            Assert.IsTrue(handled, "the gleam cleansed");
            Assert.IsFalse(sword.HasEffect<AcidicEffect>());
            Assert.IsFalse(sword.HasEffect<CharredEffect>());
            Assert.Greater(Ability(caster, "CommandWardGleam").CooldownRemaining, 0);

            // Nothing left to cleanse: free refusal, no cooldown.
            Ability(caster, "CommandWardGleam").CooldownRemaining = 0;
            MessageLog.Clear();
            var (handled2, _) = Cast(caster, zone, "CommandWardGleam");
            Assert.IsFalse(handled2, "clean gear refuses the cast");
            Assert.AreEqual(0, Ability(caster, "CommandWardGleam").CooldownRemaining,
                "the refusal is free");
            Assert.IsTrue(MessageLog.GetMessages().Exists(m => m.Contains("Nothing to cleanse")));
        }

        // ── Grants: grimoires teach skills, the kit carries Calm ─────

        [TestCase("WardGleamGrimoire")]
        [TestCase("QuillholdLoanWardGleam")]
        public void WardGleamFromEitherBookCleansEquippedGear(string blueprint)
        {
            var zone = new Zone("Z");
            var reader = Caster(zone, 5, 5);
            var inventory = new InventoryPart { MaxWeight = 150 };
            reader.AddPart(inventory);
            var book = _factory.CreateEntity(blueprint);
            inventory.AddObject(book);
            var read = GameEvent.New("InventoryAction");
            read.SetParameter("Command", "ReadGrimoire");
            read.SetParameter("Actor", (object)reader);
            book.FireEvent(read);
            read.Release();
            Assert.True(reader.GetPart<SkillsPart>().HasSkill("Spellcraft_WardGleam"));
            var gear = _factory.CreateEntity("LeatherArmor");
            inventory.AddObject(gear);
            Assert.True(inventory.Equip(gear, "Body"));
            Assert.True(gear.ApplyEffect(new CharredEffect()));
            MessageLog.Clear();
            Assert.True(Cast(reader, zone, "CommandWardGleam").Item1);
            Assert.False(gear.HasEffect<CharredEffect>());
            Assert.AreEqual(1, MessageLog.GetMessages().FindAll(line => line.Contains("charring")).Count);
        }

        [Test]
        public void QuenchGrimoire_TeachesTheSkillOnRead()
        {
            // Representative of the eleven repointed blueprints: the
            // Grimoire part now carries SkillClassName, so DoRead takes
            // the skill branch.
            var zone = new Zone("Z");
            var reader = Caster(zone, 5, 5);
            reader.AddPart(new InventoryPart { MaxWeight = 150 });
            var book = _factory.CreateEntity("QuenchGrimoire");
            Assert.IsNotNull(book, "QuenchGrimoire blueprint must exist");
            reader.GetPart<InventoryPart>().AddObject(book);

            var read = GameEvent.New("InventoryAction");
            read.SetParameter("Command", "ReadGrimoire");
            read.SetParameter("Actor", (object)reader);
            book.FireEvent(read);
            read.Release();

            Assert.IsTrue(reader.GetPart<SkillsPart>().HasSkill("Hydromancy_Quench"),
                "reading the repointed grimoire teaches the skill");
            Assert.IsNotNull(Ability(reader, "CommandQuench"),
                "the taught skill declared its activated ability");
        }

        [Test]
        public void StartingKit_CarriesCalm()
        {
            Assert.Contains("Spellcraft_Calm", StartingSpellKit.SpellClasses,
                "the former StartingMutation moved into the kit");

            var zone = new Zone("Z");
            var player = Caster(zone, 5, 5);
            StartingSpellKit.GrantAll(player);
            Assert.IsTrue(player.GetPart<SkillsPart>().HasSkill("Spellcraft_Calm"));
            Assert.IsNotNull(Ability(player, "CommandCalm"));
        }
        private static LookSnapshot Forecast(Entity caster, Zone zone, ActivatedAbility ability)
        {
            return CavesOfOoo.Rendering.SidebarStateBuilder.BuildSpellFocus(caster, zone, ability);
        }

        private static string ReadAim(Entity caster, Zone zone, ActivatedAbility ability)
        {
            var focus = Forecast(caster, zone, ability);
            Assert.NotNull(focus);
            return string.Join("\n", CavesOfOoo.Rendering.SidebarTextFormatter.FormatFocus(focus, 28, 11));
        }

        private static void Reveal(Zone zone)
        {
            for (int y = 0; y <= 20; y++)
                for (int x = 0; x <= 20; x++)
                    zone.GetCell(x, y).IsVisible = zone.GetCell(x, y).Explored = true;
        }

        [TestCase(typeof(Galvanism_ArcBolt), true)]
        [TestCase(typeof(Hydromancy_Quench), true)]
        [TestCase(typeof(Pyromancy_Kindle), true)]
        [TestCase(typeof(Cryomancy_IceLance), true)]
        [TestCase(typeof(Corrosion_AcidSpray), true)]
        [TestCase(typeof(Spellcraft_Calm), true)]
        [TestCase(typeof(Pyromancy_EmberSpit), false)]
        [TestCase(typeof(Corrosion_CausticDraw), false)]
        public void FirstContact_UsesActualRangeAndEmptyCastPolicy(System.Type type, bool pays)
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 10, 10);
            var skill = (BaseSkillPart)System.Activator.CreateInstance(type);
            Assert.True(caster.GetPart<SkillsPart>().AddSkill(skill));
            var ability = caster.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            Reveal(zone);
            int range = ability.Range;
            var near = MarlbackScrabbler(zone, 10 + range, 10 + range);
            near.AddPart(new RenderPart { DisplayName = "reedfrog" });
            var far = MarlbackScrabbler(zone, 10, 10 - range - 1);
            far.AddPart(new RenderPart { DisplayName = "distant" });
            string text = ReadAim(caster, zone, ability);
            StringAssert.Contains("SE " + range + "  reedfrog", text);
            StringAssert.Contains("N " + (range + 1) + "  distant (too far)", text);
            StringAssert.Contains(type == typeof(Corrosion_CausticDraw) ? "corroding" :
                pays ? "Misses cost a turn" : "No target, no turn", text);
            Assert.AreEqual(0, ability.CooldownRemaining);
            Assert.True(Cast(caster, zone, ability.Command, 0, -1).handled == pays);
            Assert.AreEqual(pays, ability.CooldownRemaining > 0);
            if (pays) Assert.IsNull(Forecast(caster, zone, ability));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FirstContact_UsesTheVisibleBodyEdgeEvenWhenTheAnchorIsInFog(bool creature)
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            var skill = Learn<Galvanism_ArcBolt>(caster);
            var bolt = caster.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            Reveal(zone);
            var far = MarlbackScrabbler(zone, 9, 5);
            far.AddPart(new RenderPart { DisplayName = "visitor" });
            var body = new Entity { ID = "wide" };
            body.AddPart(new RenderPart { DisplayName = "wide body" });
            body.AddPart(new PhysicsPart { Solid = true });
            body.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;0,1" });
            body.Tags["Solid"] = "";
            if (creature) body.Tags["Creature"] = "";
            Assert.True(zone.AddEntity(body, 7, 4));
            zone.GetCell(7, 4).IsVisible = false;
            Assert.True(ThrowTrajectory.IsKnownOwner(zone.GetCell(7, 5), body));
            string text = ReadAim(caster, zone, bolt);
            StringAssert.Contains(creature ? "E 2  wide body" : "E 2  blocked", text);
            StringAssert.DoesNotContain("visitor", text);
            zone.GetCell(7, 5).IsVisible = false;
            zone.GetCell(7, 4).IsVisible = true;
            string dark = ReadAim(caster, zone, bolt);
            StringAssert.DoesNotContain("wide body", dark);
            StringAssert.DoesNotContain("blocked", dark);
            StringAssert.DoesNotContain("visitor", dark);
        }

        [Test]
        public void FirstContact_RechecksMovingVisibleThingsWithoutLeakingHiddenOnes()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            var skill = Learn<Galvanism_ArcBolt>(caster);
            var abilities = caster.GetPart<ActivatedAbilitiesPart>();
            var bolt = abilities.GetAbility(skill.ActivatedAbilityID);
            Reveal(zone);
            var back = MarlbackScrabbler(zone, 8, 5);
            back.AddPart(new RenderPart { DisplayName = "reedfrog" });
            string clear = ReadAim(caster, zone, bolt);
            StringAssert.Contains("E 3  reedfrog", clear);
            var blocker = ThermalProp(zone, 6, 5);
            blocker.Tags["Solid"] = "";
            var render = new RenderPart { DisplayName = "seep", Visible = false };
            blocker.AddPart(render);
            Assert.AreEqual(clear, ReadAim(caster, zone, bolt));
            render.Visible = true;
            string blocked = ReadAim(caster, zone, bolt);
            StringAssert.Contains("E 1  seep", blocked);
            StringAssert.DoesNotContain("reedfrog", blocked);
            Assert.AreSame(blocker, SkillLine.Collect(zone, caster, 5, 5, 1, 0, 5)[0]);
            var front = MarlbackScrabbler(zone, 6, 5);
            front.AddPart(new RenderPart { DisplayName = "visitor" });
            StringAssert.Contains("E 1  visitor", ReadAim(caster, zone, bolt));
            Assert.AreSame(front, SkillLine.Collect(zone, caster, 5, 5, 1, 0, 5)[0]);
            zone.RemoveEntity(front);
            zone.RemoveEntity(blocker);
            Assert.AreEqual(clear, ReadAim(caster, zone, bolt));
            var gap = zone.GetCell(7, 5);
            gap.IsVisible = false;
            StringAssert.DoesNotContain("reedfrog", ReadAim(caster, zone, bolt));
            gap.IsVisible = true;
            gap.Explored = false;
            StringAssert.DoesNotContain("reedfrog", ReadAim(caster, zone, bolt));
            gap.Explored = true;
            Assert.True(zone.MoveEntity(back, 5, 6));
            StringAssert.Contains("S 1  reedfrog", ReadAim(caster, zone, bolt));
            Assert.IsNull(Forecast(caster, new Zone("other"), bolt));
            Assert.IsNull(Forecast(caster, zone, null));
            abilities.RemoveAbility(bolt.ID);
            Assert.IsNull(Forecast(caster, zone, bolt));
        }

        [Test]
        public void FirstContact_DistanceNeverRevealsHiddenTargetsOrPromisesContactBeyondRange()
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var bolt = caster.GetPart<ActivatedAbilitiesPart>().GetAbility(Learn<Galvanism_ArcBolt>(caster).ActivatedAbilityID);
            Reveal(z);
            var frog = MarlbackScrabbler(z, 4, 16);
            var render = new RenderPart { DisplayName = "reedfrog" };
            frog.AddPart(render);
            StringAssert.Contains("SW 6  reedfrog (too far)", ReadAim(caster, z, bolt));
            render.Visible = false;
            StringAssert.DoesNotContain("too far", ReadAim(caster, z, bolt));
            render.Visible = true;
            z.GetCell(4, 16).IsVisible = false;
            StringAssert.DoesNotContain("reedfrog", ReadAim(caster, z, bolt));
            z.GetCell(4, 16).IsVisible = true;
            var obstacle = ThermalProp(z, 8, 12);
            obstacle.AddPart(new RenderPart { DisplayName = "mire" });
            string text = ReadAim(caster, z, bolt);
            StringAssert.Contains("SW 2  mire", text);
            StringAssert.DoesNotContain("reedfrog", text);
            z.RemoveEntity(obstacle);
            Assert.True(z.MoveEntity(frog, 5, 15));
            text = ReadAim(caster, z, bolt);
            StringAssert.Contains("SW 5  reedfrog", text);
            StringAssert.DoesNotContain("too far", text);
        }

        [Test]
        public void FirstContact_EightDirectionsFitWithoutHidingCostOrLaterTargets()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            var skill = Learn<Galvanism_ArcBolt>(caster);
            var bolt = caster.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            Reveal(zone);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        MarlbackScrabbler(zone, 5 + dx, 5 + dy).AddPart(
                            new RenderPart { DisplayName = "especially long creature name" });
            var text = ReadAim(caster, zone, bolt);
            StringAssert.Contains("Misses cost a turn", text);
            foreach (var side in new[] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" })
                StringAssert.Contains("\n" + side + " 1  especially", text);
            Assert.AreEqual(0, bolt.CooldownRemaining);
        }

        private static ActivatedAbility LearnLine(Entity caster, System.Type type)
        {
            var skill = (BaseSkillPart)System.Activator.CreateInstance(type);
            Assert.True(caster.GetPart<SkillsPart>().AddSkill(skill));
            return caster.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
        }

        [TestCase(typeof(Hydromancy_Undertow), false)]
        [TestCase(typeof(Galvanism_RailSpike), false)]
        [TestCase(typeof(Galvanism_GroundSurge), true)]
        [TestCase(typeof(Pyromancy_Oilmark), true)]
        public void WholeLine_ShowsTheSecondPersonAndTheActualEmptyGroundCost(System.Type type, bool spends)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var near = MarlbackScrabbler(z, 11, 10);
            near.AddPart(new RenderPart { DisplayName = "snake" });
            var far = MarlbackScrabbler(z, 10 + spell.Range, 10);
            far.AddPart(new RenderPart { DisplayName = "Dovrin" });
            var beyond = MarlbackScrabbler(z, 11 + spell.Range, 10);
            beyond.AddPart(new RenderPart { DisplayName = "outside" });
            string preview = ReadAim(caster, z, spell);
            StringAssert.Contains("Visible targets by line", preview);
            StringAssert.Contains("E 1  snake", preview);
            StringAssert.Contains("E " + spell.Range + "  Dovrin", preview);
            StringAssert.DoesNotContain("outside", preview);
            StringAssert.DoesNotContain("First visible", preview);
            Assert.AreEqual(spends, preview.Contains("Open ground costs a turn"));
            Assert.AreEqual(0, spell.CooldownRemaining);
            Assert.AreEqual(spends, Cast(caster, z, spell.Command, -1, -1).handled);
            Assert.AreEqual(spends, spell.CooldownRemaining > 0);
            if (spends) Assert.IsNull(Forecast(caster, z, spell));
        }

        [TestCase(typeof(Hydromancy_Undertow))]
        [TestCase(typeof(Galvanism_RailSpike))]
        [TestCase(typeof(Galvanism_GroundSurge))]
        [TestCase(typeof(Pyromancy_Oilmark))]
        public void WholeLine_OnlyVisibleContactsBeforeAGapAndNoEffectsFromAiming(System.Type type)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var visitor = MarlbackScrabbler(z, 8, 8);
            visitor.AddPart(new RenderPart { DisplayName = "visitor" });
            string before = ReadAim(caster, z, spell);
            StringAssert.Contains("SE 3  visitor", before);
            var prop = ThermalProp(z, 7, 7);
            var appearance = new RenderPart { DisplayName = "branch", Visible = false };
            prop.AddPart(appearance);
            prop.Tags["Solid"] = "";
            Assert.AreEqual(before, ReadAim(caster, z, spell));
            appearance.Visible = true;
            string stopped = ReadAim(caster, z, spell);
            StringAssert.Contains("SE 2  branch", stopped);
            StringAssert.DoesNotContain("visitor", stopped);
            z.GetCell(6, 6).Explored = false;
            string dark = ReadAim(caster, z, spell);
            StringAssert.DoesNotContain("branch", dark);
            StringAssert.DoesNotContain("visitor", dark);
            z.GetCell(6, 6).Explored = true;
            z.GetCell(6, 6).IsVisible = false;
            Assert.AreEqual(dark, ReadAim(caster, z, spell));
            z.GetCell(6, 6).IsVisible = true;
            z.RemoveEntity(prop);
            Assert.True(z.MoveEntity(visitor, 7, 5));
            SpellFxBus.Clear();
            using (var fx = new SpellFxCapture("test", z, caster))
            {
                string moved = ReadAim(caster, z, spell);
                StringAssert.Contains("E 2  visitor", moved);
                StringAssert.DoesNotContain("SE 3", moved);
                fx.Commit();
            }
            var records = SpellFxBus.Drain();
            Assert.AreEqual(1, records.Count);
            Assert.IsEmpty(records[0].Path);
            Assert.AreEqual(20, visitor.GetStatValue("Hitpoints"));
            Assert.Zero(spell.CooldownRemaining);
        }

        [TestCase(typeof(Hydromancy_Undertow), true)]
        [TestCase(typeof(Galvanism_RailSpike), true)]
        [TestCase(typeof(Galvanism_GroundSurge), true)]
        [TestCase(typeof(Pyromancy_Oilmark), false)]
        public void WholeLine_AnAdjacentSolidTargetLeavesNoOpenGround(System.Type type, bool canCast)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var obstacle = Crate(z, 5, 4, "Wood");
            obstacle.AddPart(new RenderPart { DisplayName = "crate" });
            obstacle.Tags["Solid"] = "";
            string text = ReadAim(caster, z, spell);
            StringAssert.Contains(canCast ? "N 1  crate" : "N 1  blocked", text);
            Assert.AreEqual(canCast, Cast(caster, z, spell.Command, 0, -1).handled);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void WholeLine_UndertowStillSoaksAndCostsATurnBesideYou(int distance)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, typeof(Hydromancy_Undertow));
            Reveal(z);
            var snake = MarlbackScrabbler(z, 10 + distance, 10);
            snake.AddPart(new RenderPart { DisplayName = "sari-snake" });
            string preview = ReadAim(caster, z, spell);
            StringAssert.Contains("Pulls 1 if clear", preview);
            Assert.AreEqual(distance == 1, preview.Contains("(no pull)"));
            Assert.True(Cast(caster, z, spell.Command, 1, 0).handled);
            Assert.AreEqual(11, z.GetEntityPosition(snake).x);
            Assert.NotNull(snake.GetEffect<WetEffect>());
            Assert.AreEqual(18, snake.GetStatValue("Hitpoints"));
            Assert.Greater(spell.CooldownRemaining, 0);
        }

        [Test]
        public void WholeLine_WideBodiesCountOnceAndRespectTheVisibleEdge()
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            var spell = LearnLine(caster, typeof(Hydromancy_Undertow));
            Reveal(z);
            var wide = new Entity { ID = "wide" };
            wide.Tags["Creature"] = "";
            wide.AddPart(new PhysicsPart());
            wide.AddPart(new RenderPart { DisplayName = "giant" });
            wide.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;0,1;1,1" });
            Assert.True(z.AddEntity(wide, 6, 4));
            z.GetCell(6, 4).IsVisible = false;
            string preview = ReadAim(caster, z, spell);
            StringAssert.Contains("E 1  giant", preview);
            Assert.AreEqual(preview.IndexOf("giant"), preview.LastIndexOf("giant"));
            StringAssert.DoesNotContain("NE 1", preview);
            z.GetCell(6, 5).IsVisible = false;
            StringAssert.DoesNotContain("giant", ReadAim(caster, z, spell));
        }

        [Test]
        public void WholeLine_CrowdsRetainEveryDirectionAndCountVisibleOverflow()
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, typeof(Galvanism_RailSpike));
            Reveal(z);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        for (int i = 1; i <= 3; i++)
                            MarlbackScrabbler(z, 10 + dx * i, 10 + dy * i).AddPart(
                                new RenderPart { DisplayName = "long name for a visible visitor", Visible = i != 3 });
            var preview = ReadAim(caster, z, spell);
            foreach (var side in new[] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" })
                StringAssert.Contains("\n" + side + " 1  ", preview);
            Assert.AreEqual(8, preview.Split(new[] { "+1 more" }, System.StringSplitOptions.None).Length - 1);
        }

        [Test]
        public void WholeLine_CrowdedLineKeepsTheVisibleBystanderInView()
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, typeof(Galvanism_RailSpike));
            Reveal(z);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                    {
                        var snake = MarlbackScrabbler(z, 10 + dx, 10 + dy);
                        snake.AddPart(new RenderPart { DisplayName = "snake" });
                        snake.AddPart(new BrainPart());
                        snake.GetPart<BrainPart>().PersonalEnemies.Add(caster);
                    }
            string before = ReadAim(caster, z, spell);
            var visitor = MarlbackScrabbler(z, 12, 10);
            var appearance = new RenderPart { DisplayName = "Dovrin Ternfold, farmer", Visible = false };
            visitor.AddPart(appearance);
            Assert.AreEqual(before, ReadAim(caster, z, spell));
            appearance.Visible = true;
            string crowded = ReadAim(caster, z, spell);
            StringAssert.Contains("E 2  Dovrin", crowded);
            StringAssert.Contains("+1 more", crowded);
            StringAssert.Contains("NW 1  snake", crowded);
            Assert.True(caster.GetPart<ActivatedAbilitiesPart>().RemoveAbility(spell.ID));
            Assert.IsNull(Forecast(caster, z, spell));
        }

        [TestCase(typeof(Galvanism_GroundSurge))]
        [TestCase(typeof(Pyromancy_Oilmark))]
        public void WholeLine_GroundBeforeAWallCanStillCostATurn(System.Type type)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 10, 10);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var barrier = new Entity { ID = "gate" };
            barrier.Tags["Solid"] = "";
            barrier.AddPart(new RenderPart { DisplayName = "barrier" });
            Assert.True(z.AddEntity(barrier, 8, 10));
            StringAssert.Contains("W  1 open tile", ReadAim(caster, z, spell));
            Assert.True(Cast(caster, z, spell.Command, -1, 0).handled);
            Assert.Greater(spell.CooldownRemaining, 0);
        }

        [TestCase(typeof(Galvanism_ArcBolt), "E 1  Dovrin Ternfold")]
        [TestCase(typeof(Galvanism_RailSpike), "E 1  Dovrin Ternfold")]
        [TestCase(typeof(Hydromancy_Undertow), "E 1  Dovrin T. (no pull)")]
        public void SpellAim_FitsANamedVisitorWithoutHalfAProfession(System.Type type, string expected)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            var spell = LearnLine(caster, type);
            Reveal(z);
            var farmer = MarlbackScrabbler(z, 6, 5);
            farmer.AddPart(new RenderPart { DisplayName = "Dovrin Ternfold, farmer" });
            StringAssert.EndsWith(expected, ReadAim(caster, z, spell));
            Assert.AreEqual("Dovrin Ternfold, farmer", farmer.GetDisplayName());
        }

        [TestCase("you", "You lay a slick of oil across 4 paces.")]
        [TestCase("Dovrin", "Dovrin lays a slick of oil across 4 paces.")]
        public void WholeLine_OilmarkNamesTheCaster(string name, string expected)
        {
            var z = new Zone("Z");
            var caster = Caster(z, 5, 5);
            caster.AddPart(new RenderPart { DisplayName = name });
            if (name != "you") caster.Tags.Remove("Player");
            var spell = LearnLine(caster, typeof(Pyromancy_Oilmark));
            Reveal(z);
            Assert.True(Cast(caster, z, spell.Command, 1, 0).handled);
            CollectionAssert.Contains(MessageLog.GetMessages(), expected);
        }

        [Test]
        public void FirstContact_DoesNotDescribeEveryLineAsAProjectile()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            Reveal(zone);
            var spike = LearnLine(caster, typeof(Galvanism_RailSpike));
            StringAssert.DoesNotContain("First visible", ReadAim(caster, zone, spike));
            foreach (var type in new[] { typeof(Cryomancy_RimeGrip), typeof(Corrosion_CausticTrail),
                typeof(Hydromancy_JetBlast), typeof(Galvanism_Overload), typeof(Pyromancy_EmberVein) })
                Assert.IsNull(Forecast(caster, zone, LearnLine(caster, type)), type.Name);
        }

        [TestCase(typeof(Galvanism_ArcBolt))]
        [TestCase(typeof(Hydromancy_Quench))]
        [TestCase(typeof(Pyromancy_Kindle))]
        [TestCase(typeof(Cryomancy_IceLance))]
        [TestCase(typeof(Corrosion_AcidSpray))]
        public void FirstContact_PlayerImpactNamesTheSpell(System.Type type)
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            var part = (BaseSkillPart)System.Activator.CreateInstance(type);
            Assert.True(caster.GetPart<SkillsPart>().AddSkill(part));
            var ability = caster.GetPart<ActivatedAbilitiesPart>().GetAbility(part.ActivatedAbilityID);
            MarlbackScrabbler(zone, 6, 5, hp: 50).AddPart(new RenderPart { DisplayName = "reedfrog" });
            Reveal(zone);
            Assert.True(Cast(caster, zone, ability.Command, 1, 0).handled);
            Assert.True(MessageLog.GetMessages().Exists(m => m.Contains(ability.DisplayName) && m.Contains("reedfrog") && m.Contains("damage")));
        }
    }
}
