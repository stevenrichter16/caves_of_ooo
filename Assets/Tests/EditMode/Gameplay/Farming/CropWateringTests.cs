using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Crops SM3 — ConjureRainMutation + the WateringGrimoire.
    /// See <c>Docs/CROPS-WATERING-GRIMOIRE.md §2.4</c>.
    ///
    /// Honesty bounds: these tests verify the script-observable half —
    /// moisture/bg state, diag records, and the FX REQUESTS enqueued on
    /// SpellFxBus (via Drain()). How the rain looks in motion is the
    /// showcase scenario's job (SM4).
    /// </summary>
    [TestFixture]
    public class CropWateringTests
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
        public void Setup()
        {
            MessageLog.Clear();
            Diag.ResetAll();
            AsciiFxBus.Clear();
            SpellFxBus.Clear();
        }

        // ── Helpers ──────────────────────────────────────────────

        private static Entity CreateCaster(Zone zone, int x, int y)
        {
            var e = new Entity { ID = "caster", BlueprintName = "TestCaster" };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat { Owner = e, Name = "Hitpoints", BaseValue = 50, Min = 0, Max = 50 };
            e.AddPart(new RenderPart { DisplayName = "caster" });
            e.AddPart(new PhysicsPart { Solid = true });
            e.AddPart(new ActivatedAbilitiesPart());
            e.AddPart(new CavesOfOoo.Skills.SkillsPart());
            zone.AddEntity(e, x, y);
            return e;
        }

        private static CavesOfOoo.Skills.Hydromancy_ConjureRain GrantRain(Entity caster)
        {
            var rain = new CavesOfOoo.Skills.Hydromancy_ConjureRain();
            caster.GetPart<CavesOfOoo.Skills.SkillsPart>().AddSkill(rain);
            return rain;
        }

        private static Entity PlantCrop(Zone zone, int x, int y, string blueprint = "CandyCarrotCrop")
        {
            var crop = _factory.CreateEntity(blueprint);
            Assert.IsNotNull(crop);
            zone.AddEntity(crop, x, y);
            return crop;
        }

        private static bool LobEast(Entity actor, Zone zone)
        {
            var lob = new CavesOfOoo.Skills.Hydromancy_DrenchLob();
            actor.GetPart<CavesOfOoo.Skills.SkillsPart>().AddSkill(lob);
            return lob.OnCommand(new CavesOfOoo.Skills.SkillEventContext
                { Attacker = actor, Zone = zone, DirectionX = 1 });
        }

        [Test]
        public void SpellsOnAnUpperWalkwayLeaveTheFieldBelowAlone()
        {
            var zone = new Zone("field");
            var bridge = new UpperLevelLayout();
            Assert.True(bridge.TryAddSurface(10, 10, UpperSupport.Span));
            Assert.True(bridge.TryAddSurface(11, 10, UpperSupport.Span));
            Assert.True(zone.TryInstallUpperLevel(bridge));
            var caster = CreateCaster(zone, 10, 10);
            caster.SetTag("Player");
            Assert.True(zone.RemoveEntity(caster));
            Assert.True(zone.AddEntity(caster, 10, 10, WalkLevel.Upper));
            var near = PlantCrop(zone, 11, 10);
            var far = PlantCrop(zone, 16, 10);
            foreach (var plant in new[] { near, far })
                zone.GetEntityCell(plant).IsVisible = zone.GetEntityCell(plant).Explored = true;
            var ctx = new CavesOfOoo.Skills.SkillEventContext
                { Attacker = caster, Zone = zone, SourceCell = zone.GetEntityCell(caster), DirectionX = 1 };

            Assert.False(LobEast(caster, zone));
            Assert.False(new CavesOfOoo.Skills.Hydromancy_JetBlast().OnCommand(ctx));
            Assert.False(GrantRain(caster).OnCommand(ctx));
            Assert.False(ctx.BlocksTurnAdvance);
            Assert.Zero(near.GetPart<CropPart>().MoistureTicks);
            Assert.Zero(far.GetPart<CropPart>().MoistureTicks);
            Assert.False(zone.TileState.HasCoating(11, 10, "water"));
            Assert.False(zone.TileState.HasCoating(16, 10, "water"));

            var flames = new CavesOfOoo.Skills.Pyromancy_FlamingHands();
            ctx.Rng = new System.Random(31);
            ctx.TargetCell = zone.GetCell(11, 10);
            Assert.False(flames.OnCommand(ctx));
            ctx.TargetCell = zone.GetCell(11, 10, WalkLevel.Upper);
            Assert.True(flames.OnCommand(ctx));
            Assert.AreSame(zone.GetCell(11, 10), zone.GetEntityCell(near), "Fire above cannot burn the crop below.");
        }

        [Test]
        public void DrenchLob_WatersWhereItBurstsAndLeavesTheFlightPathDry()
        {
            var zone = new Zone("field");
            var caster = CreateCaster(zone, 10, 10);
            caster.SetTag("Player");
            var near = PlantCrop(zone, 11, 10);
            var landing = PlantCrop(zone, 16, 10);
            var edge = PlantCrop(zone, 18, 12);
            var beyond = PlantCrop(zone, 19, 10);
            foreach (var crop in new[] { near, landing, edge, beyond })
                zone.GetEntityCell(crop).IsVisible = zone.GetEntityCell(crop).Explored = true;

            bool cast = LobEast(caster, zone);

            Assert.Zero(near.GetPart<CropPart>().MoistureTicks, "The sphere passes over the seed.");
            Assert.False(zone.TileState.HasCoating(11, 10, "water"));
            Assert.True(zone.TileState.HasCoating(16, 10, "water"));
            Assert.False(zone.TileState.HasCoating(18, 12, "water"), "The outer spray wets roots, not floor tiles.");
            Assert.Zero(beyond.GetPart<CropPart>().MoistureTicks);
            Assert.AreEqual(10, landing.GetPart<CropPart>().MoistureTicks);
            Assert.AreEqual(10, edge.GetPart<CropPart>().MoistureTicks);
            Assert.AreEqual(CropPart.WET_SOIL_BG, landing.GetPart<RenderPart>().BackgroundColor);
            Assert.True(cast, "A useful crop-only cast must cost an action.");
            StringAssert.Contains("2 crop", MessageLog.GetLast());
        }

        [TestCase(0, true, 10)]
        [TestCase(6, true, 10)]
        [TestCase(10, false, 10)]
        [TestCase(40, false, 40)]
        public void ImpactIsPaidButOnlyAVisibleTopUpReportsWatering(int initial, bool helped, int final)
        {
            var zone = new Zone("field");
            var caster = CreateCaster(zone, 10, 10);
            var crop = PlantCrop(zone, 16, 10).GetPart<CropPart>();
            var cell = zone.GetCell(16, 10);
            cell.IsVisible = cell.Explored = true;
            crop.Water(initial);
            Assert.True(LobEast(caster, zone), "Even on soaked roots the impact delivers a real water film.");
            Assert.True(zone.TileState.HasCoating(16, 10, "water"));
            Assert.AreEqual(helped, MessageLog.GetLast().Contains("Soil darkens"));
            Assert.AreEqual(final, crop.MoistureTicks);
            Assert.Zero(crop.TicksInStage);
            Assert.AreEqual(-1, crop.LastNaturalRainWorldTick);
            Assert.False(crop.ParentEntity.HasEffect<WetEffect>(), "Soil water is distinct from a creature's Wet status.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnobservedRootsCannotRevealThemselvesOrSustainAFreeCast(bool creature)
        {
            var zone = new Zone("field");
            var caster = CreateCaster(zone, 10, 10);
            caster.SetTag("Player");
            var plant = PlantCrop(zone, 16, 10);
            var landing = zone.GetCell(16, 10);
            landing.IsVisible = landing.Explored = true;
            plant.GetPart<RenderPart>().Visible = false;
            if (creature)
            {
                var body = new Entity { ID = "visitor" };
                body.SetTag("Creature");
                body.AddPart(new RenderPart { DisplayName = "visitor" });
                body.AddPart(new StatusEffectsPart());
                zone.AddEntity(body, 16, 10);
            }

            Assert.True(LobEast(caster, zone));
            Assert.AreEqual(10, plant.GetPart<CropPart>().MoistureTicks, "A paid splash also reaches unseen roots.");
            StringAssert.DoesNotContain("crop", MessageLog.GetLast());
        }

        [Test]
        public void BodyStopsTheLobAndVisibleSoilReceivesTheSameBurst()
        {
            var zone = new Zone("field");
            var caster = CreateCaster(zone, 10, 10);
            caster.SetTag("Player");
            var body = new Entity { ID = "visitor" };
            body.SetTag("Creature");
            body.AddPart(new RenderPart { DisplayName = "visitor" });
            body.AddPart(new StatusEffectsPart());
            zone.AddEntity(body, 12, 10);
            var hit = PlantCrop(zone, 11, 10);
            var missed = PlantCrop(zone, 16, 10);
            foreach (int x in new[] { 11, 12, 16 })
                zone.GetCell(x, 10).IsVisible = zone.GetCell(x, 10).Explored = true;

            Assert.True(LobEast(caster, zone));
            Assert.True(body.HasEffect<WetEffect>());
            Assert.AreEqual(10, hit.GetPart<CropPart>().MoistureTicks);
            Assert.Zero(missed.GetPart<CropPart>().MoistureTicks);
            StringAssert.Contains("2 cells away", MessageLog.GetLast());
            StringAssert.Contains("1 crop", MessageLog.GetLast());

            Assert.True(GrantRain(caster).Cast(zone, zone.GetCell(10, 10)));
            Assert.AreEqual(40, hit.GetPart<CropPart>().MoistureTicks);
        }

        [TestCase(true, false)]
        [TestCase(false, false)]
        [TestCase(true, true)]
        [TestCase(false, true)]
        public void BurstReportsOnlyVisibleContacts(bool visible, bool wall)
        {
            var zone = new Zone("field");
            var caster = CreateCaster(zone, 10, 10);
            caster.SetTag("Player");
            for (int x = 11; x <= 16; x++)
                zone.GetCell(x, 10).IsVisible = zone.GetCell(x, 10).Explored = true;
            var stop = new Entity { ID = "stop" };
            stop.SetTag(wall ? "Solid" : "Creature");
            stop.AddPart(new RenderPart { DisplayName = "stop", Visible = visible });
            stop.AddPart(new StatusEffectsPart());
            zone.AddEntity(stop, 13, 10);
            var near = PlantCrop(zone, 11, 10);
            var far = PlantCrop(zone, 16, 10);

            Assert.True(LobEast(caster, zone));
            Assert.AreEqual(10, near.GetPart<CropPart>().MoistureTicks);
            Assert.Zero(far.GetPart<CropPart>().MoistureTicks);
            Assert.AreEqual(!wall, stop.HasEffect<WetEffect>());
            string result = MessageLog.GetLast();
            Assert.AreEqual(visible, result.Contains("cells away"), result);
            Assert.AreEqual(visible && !wall, result.Contains("1 target"), result);
            if (visible) StringAssert.Contains(wall ? "2 cells away" : "3 cells away", result);
        }

        [Test]
        public void SplashCannotRefreshRipeOrAlreadyProvisionedPlants()
        {
            var zone = new Zone("field");
            var caster = CreateCaster(zone, 10, 10);
            var ripe = PlantCrop(zone, 16, 10).GetPart<CropPart>();
            ripe.HarvestAtMaturity = true;
            ripe.GrowthStage = 2;
            var close = PlantCrop(zone, 16, 11).GetPart<CropPart>();
            close.GrowthStage = 1;
            close.TicksInStage = close.TicksPerStage - 2;
            close.Water(2);
            foreach (int y in new[] { 10, 11 })
                zone.GetCell(16, y).IsVisible = zone.GetCell(16, y).Explored = true;
            Assert.True(LobEast(caster, zone));
            StringAssert.DoesNotContain("crop", MessageLog.GetLast());
            Assert.Zero(ripe.MoistureTicks);
            Assert.AreEqual(2, close.MoistureTicks);
        }

        // ── Watering ─────────────────────────────────────────────

        [Test]
        public void Cast_WatersCropInRadius_SetsMoistureAndWetBg()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 10, 10);
            var rain = GrantRain(caster);
            var cropEntity = PlantCrop(zone, 12, 10); // Chebyshev 2 <= RADIUS 3

            bool cast = rain.Cast(zone, zone.GetCell(10, 10));

            Assert.IsTrue(cast);
            var crop = cropEntity.GetPart<CropPart>();
            Assert.AreEqual(CavesOfOoo.Skills.Hydromancy_ConjureRain.MOISTURE_TICKS, crop.MoistureTicks);
            Assert.AreEqual(CropPart.WET_SOIL_BG,
                cropEntity.GetPart<RenderPart>().BackgroundColor,
                "watered crop's soil darkens (wet bg block)");
        }

        [Test]
        public void Cast_RadiusBoundary_ThreeWatered_FourNot()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 10, 10);
            var rain = GrantRain(caster);
            var inside = PlantCrop(zone, 13, 10);  // Chebyshev 3: watered
            var outside = PlantCrop(zone, 14, 10); // Chebyshev 4: NOT watered

            rain.Cast(zone, zone.GetCell(10, 10));

            Assert.Greater(inside.GetPart<CropPart>().MoistureTicks, 0,
                "crop at exactly radius 3 is watered");
            Assert.AreEqual(0, outside.GetPart<CropPart>().MoistureTicks,
                "crop at radius 4 is untouched (counter-check)");
        }

        [Test]
        public void Cast_MultipleCrops_AllWatered_DiagCountsThem()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 10, 10);
            var rain = GrantRain(caster);
            PlantCrop(zone, 9, 9);
            PlantCrop(zone, 11, 11);
            PlantCrop(zone, 10, 12);

            rain.Cast(zone, zone.GetCell(10, 10));

            var recs = DiagQuery.Apply(new DiagQuery.Filter
            { Category = "crop", Kind = "RainConjured", Limit = 5 }).Records;
            Assert.AreEqual(1, recs.Count);
            StringAssert.Contains("\"cropsWatered\":3", recs[0].PayloadJson);
        }

        [Test]
        public void Cast_Twice_TopUpNotAdditive()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 10, 10);
            var rain = GrantRain(caster);
            var crop = PlantCrop(zone, 11, 10).GetPart<CropPart>();

            rain.Cast(zone, zone.GetCell(10, 10));
            rain.Cast(zone, zone.GetCell(10, 10));

            Assert.AreEqual(CavesOfOoo.Skills.Hydromancy_ConjureRain.MOISTURE_TICKS, crop.MoistureTicks,
                "double-cast tops up to the cap, never stacks additively");
        }

        [Test]
        public void Cast_NoCropsNearby_StillSucceeds_ZeroWateredDiag_NoFx()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 10, 10);
            var rain = GrantRain(caster);

            bool cast = rain.Cast(zone, zone.GetCell(10, 10));

            Assert.IsTrue(cast, "spell still casts (and cools down) with no crops — DryingBreeze convention");
            var recs = DiagQuery.Apply(new DiagQuery.Filter
            { Category = "crop", Kind = "RainConjured", Limit = 5 }).Records;
            Assert.AreEqual(1, recs.Count);
            StringAssert.Contains("\"cropsWatered\":0", recs[0].PayloadJson);
            Assert.AreEqual(0, AsciiFxBus.Drain().Count, "no rain FX when nothing was watered");
        }

        [Test]
        public void Cast_NullZoneOrCell_ReturnsFalse_NoCrash()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 10, 10);
            var rain = GrantRain(caster);

            Assert.IsFalse(rain.Cast(null, zone.GetCell(10, 10)));
            Assert.IsFalse(rain.Cast(zone, null));
        }

        // ── Rain FX (script-observable half) ─────────────────────

        [TestCase("empty")]
        [TestCase("fog")]
        [TestCase("concealed")]
        [TestCase("visible")]
        public void RainDisclosesOnlyVisibleCropsButStillWatersHiddenRoots(string situation)
        {
            var zone = new Zone("field");
            var caster = CreateCaster(zone, 10, 10);
            caster.SetTag("Player");
            var rain = GrantRain(caster);
            var cell = zone.GetCell(11, 10);
            cell.IsVisible = situation != "fog";
            cell.Explored = true;
            var plant = situation == "empty" ? null : PlantCrop(zone, 11, 10);
            if (situation == "concealed") plant.GetPart<RenderPart>().Visible = false;

            Assert.True(rain.Cast(zone, zone.GetEntityCell(caster)));
            Assert.AreEqual(situation == "visible" ? "Conjured rain patters down over the crops."
                : "Conjured rain finds no crops in sight.",
                MessageLog.GetMessages().Single(line => line.StartsWith("Conjured rain ")));
            if (plant != null) Assert.AreEqual(CavesOfOoo.Skills.Hydromancy_ConjureRain.MOISTURE_TICKS,
                plant.GetPart<CropPart>().MoistureTicks);

            // The playback contract preserves a fogged target for a possible
            // reveal at contact. A hidden owner must leave no crop marker.
            var shot = SpellFxBus.Drain()[0];
            bool captured = situation == "visible" || situation == "fog";
            Assert.AreEqual(captured ? 1 : 0, shot.Targets.Count);
            Assert.AreEqual(captured ? new Point(11, 10) : shot.Source, shot.AffectedCells[0]);
        }

        [Test]
        public void Cast_EmitsOneResolvedRainSequence_PerWateredCell()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 10, 10);
            var rain = GrantRain(caster);
            PlantCrop(zone, 12, 10);

            rain.Cast(zone, zone.GetCell(10, 10));

            var sequences = SpellFxBus.Drain();
            Assert.AreEqual(1, sequences.Count);
            Assert.AreEqual("Hydromancy_ConjureRain", sequences[0].SpellId);
            Assert.AreEqual(1, sequences[0].AffectedCells.Count);
            Assert.AreEqual(12, sequences[0].AffectedCells[0].X);
            Assert.AreEqual(10, sequences[0].AffectedCells[0].Y);
            Assert.AreEqual(0, AsciiFxBus.Drain().Count, "the coordinator owns fallback emission");
        }

        [Test]
        public void Cast_TwoCrops_FxScalesPerCell()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 10, 10);
            var rain = GrantRain(caster);
            PlantCrop(zone, 9, 10);
            PlantCrop(zone, 11, 10);

            rain.Cast(zone, zone.GetCell(10, 10));

            var sequences = SpellFxBus.Drain();
            Assert.AreEqual(1, sequences.Count, "one cast owns both watered cells");
            Assert.AreEqual(2, sequences[0].AffectedCells.Count);
            Assert.AreEqual(9, sequences[0].AffectedCells[0].X);
            Assert.AreEqual(11, sequences[0].AffectedCells[1].X);
        }

        // ── The grimoire itself ──────────────────────────────────

        [Test]
        public void Content_WateringGrimoire_TeachesConjureRain_OnRead()
        {
            // Migration: the grimoire teaches the Hydromancy_ConjureRain
            // SKILL now (mutations→skills port); same read flow.
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 5, 5);
            caster.AddPart(new InventoryPart { MaxWeight = 150 });
            caster.AddPart(new CavesOfOoo.Skills.SkillsPart());
            var grimoire = _factory.CreateEntity("WateringGrimoire");
            Assert.IsNotNull(grimoire, "WateringGrimoire blueprint must exist");
            caster.GetPart<InventoryPart>().AddObject(grimoire);

            var result = InventorySystem.ExecuteCommand(
                new PerformInventoryActionCommand(grimoire, "ReadGrimoire"), caster, zone);

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.IsTrue(caster.GetPart<CavesOfOoo.Skills.SkillsPart>()
                    .HasSkill("Hydromancy_ConjureRain"),
                "reading the grimoire teaches Conjure Rain");
            Assert.IsTrue(caster.GetPart<InventoryPart>().Objects.Contains(grimoire),
                "grimoires are never consumed on read");
        }

        [Test]
        public void Content_WateringGrimoire_SecondRead_AlreadyKnown_NoDuplicate()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 5, 5);
            caster.AddPart(new InventoryPart { MaxWeight = 150 });
            caster.AddPart(new CavesOfOoo.Skills.SkillsPart());
            var grimoire = _factory.CreateEntity("WateringGrimoire");
            caster.GetPart<InventoryPart>().AddObject(grimoire);

            InventorySystem.ExecuteCommand(
                new PerformInventoryActionCommand(grimoire, "ReadGrimoire"), caster, zone);
            InventorySystem.ExecuteCommand(
                new PerformInventoryActionCommand(grimoire, "ReadGrimoire"), caster, zone);

            int count = 0;
            var skillList = caster.GetPart<CavesOfOoo.Skills.SkillsPart>().SkillList;
            for (int i = 0; i < skillList.Count; i++)
                if (skillList[i] is CavesOfOoo.Skills.Hydromancy_ConjureRain) count++;
            Assert.AreEqual(1, count, "re-reading must not grant a second instance");
        }

        [Test]
        public void ConjureRain_RegisteredAsGrimoireSpell_SelfCenteredRadius3()
        {
            var zone = new Zone("z");
            var caster = CreateCaster(zone, 5, 5);
            GrantRain(caster);

            var abilities = caster.GetPart<ActivatedAbilitiesPart>();
            ActivatedAbility rainAbility = null;
            for (int i = 0; i < abilities.AbilityList.Count; i++)
                if (abilities.AbilityList[i].Command == "CommandConjureRain")
                    rainAbility = abilities.AbilityList[i];

            Assert.IsNotNull(rainAbility, "Conjure Rain appears as an activated ability");
            Assert.AreEqual("Hydromancy", rainAbility.Class);
            Assert.AreEqual(AbilityTargetingMode.SelfCentered, rainAbility.TargetingMode);
        }
    }

    /// <summary>Migration M4: Conjure Rain is a skill. This adapter keeps
    /// the mutation-era `rain.Cast(zone, cell)` call sites verbatim while
    /// routing through the dispatcher with the InputHandler's parameter
    /// shapes (cooldown zeroed first — the old direct-Cast path never
    /// checked its own cooldown either).</summary>
    internal static class ConjureRainTestCast
    {
        public static bool Cast(this CavesOfOoo.Skills.Hydromancy_ConjureRain rain,
            Zone zone, Cell sourceCell)
        {
            var caster = rain.ParentEntity;
            var abilities = caster.GetPart<ActivatedAbilitiesPart>();
            for (int i = 0; i < abilities.AbilityList.Count; i++)
                if (abilities.AbilityList[i].Command == "CommandConjureRain")
                    abilities.AbilityList[i].CooldownRemaining = 0;
            var cmd = GameEvent.New("CommandConjureRain");
            cmd.SetParameter("Zone", (object)zone);
            cmd.SetParameter("SourceCell", (object)sourceCell);
            caster.FireEvent(cmd);
            bool handled = cmd.Handled;
            cmd.Release();
            return handled;
        }
    }
}
