using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Tests
{
    public sealed class FiniteHearthCoolingTests : FiftyWorldFixture
    {
        Entity Hearth(float temperature = 450f, bool owned = true)
        {
            var h = Place("CampHearth");
            var cell = Zone.GetEntityCell(h);
            cell.IsVisible = cell.Explored = true;
            if (owned) { h.AddPart(new InstallationMarkerPart { InstallationId = "player:" + h.ID, Origin = HeldFixtureActions.PlayerOrigin, RetainZone = true });
                var i = h.GetPart<InstallablePart>() ?? new InstallablePart(); if (h.GetPart<InstallablePart>() == null) h.AddPart(i); i.State = InstallablePart.Installed; i.Mode = InstallablePart.Portable; }
            h.GetPart<ThermalPart>().Temperature = temperature;
            h.GetPart<ThermalPart>().AmbientTemperature = 25f;
            h.GetPart<FuelPart>().FuelMass = 10f;
            h.GetPart<LightSourcePart>().Enabled = temperature >= 150f;
            return h;
        }
        InventoryAction PourRow(Entity f, bool one = false) => Actions(f).Single(a => a.Name == (one ? "PourOneLiquid" : "PourLiquid") && (a.Display.EndsWith(" east") || a.Display.Contains(" east (")));
        float Temp(Entity h) => h.GetPart<ThermalPart>().Temperature;
        [SetUp] public void SetupCooling() { Pack.MaxWeight = 400; PackableFixtureRegistry.ResetForTests(); }
        [TearDown] public void CleanupCooling() { PackableFixtureRegistry.ResetForTests(); }

        InventoryAction Measured(Entity vessel) => Actions(vessel).Single(a => a.Name == "CoolFire");

        Entity FieldFire(float temperature = 441.5f)
        {
            var h = Place("FieldCampfire");
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            h.GetPart<ThermalPart>().Temperature = temperature;
            h.GetPart<FuelPart>().FuelMass = 10;
            h.GetPart<LightSourcePart>().Enabled = true;
            return h;
        }

        void JetEast() => CastEast(new CavesOfOoo.Skills.Hydromancy_JetBlast());
        void CastKindleEast() => CastEast(new CavesOfOoo.Skills.Pyromancy_Kindle());

        void CastEast(CavesOfOoo.Skills.SpellSkillPart spell, Cell cell = null)
        {
            var skills = Actor.GetPart<CavesOfOoo.Skills.SkillsPart>();
            if (skills == null)
            {
                skills = new CavesOfOoo.Skills.SkillsPart();
                Actor.AddPart(skills);
            }
            skills.AddSkill(spell);
            var command = new CavesOfOoo.Skills.SkillEventContext
            {
                Attacker = Actor, Zone = Zone, DirectionX = 1, TargetCell = cell, Rng = new Random(42)
            };
            MessageLog.Clear();
            Assert.True(spell.OnCommand(command));
            Assert.True(command.BlocksTurnAdvance);
        }

        [TestCase(true)] [TestCase(false)]
        public void JetWithoutABodyReportsOnlyTheWaterInSight(bool visible)
        {
            for (int x = 11; x <= 12; ++x)
                for (int y = 9; y <= 11; ++y)
                    Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = visible && x == 11;
            JetEast();
            Assert.True(Zone.TileState.HasCoating(12, 10, "water"));
            Assert.AreEqual(visible, MessageLog.GetLast().Contains("water on the ground"));
            if (visible)
            {
                var cast = CombatHistory.At(CombatHistory.Count - 1);
                Assert.AreEqual(nameof(CavesOfOoo.Skills.Hydromancy_JetBlast), cast.Power);
                Assert.AreEqual("Water on 1 tile", cast.Facts.Single(f => f.Kind == CombatChange.Ground).Text);
            }
            else Assert.Zero(CombatHistory.Count, "The cast starts with an empty history and has no visible effect.");
        }

        [Test]
        public void QuenchContactsHotAshWithoutClaimingToWetOrCoolIt()
        {
            var ash = Place("AshBed");
            var cell = Zone.GetEntityCell(ash);
            cell.IsVisible = cell.Explored = true;
            float heat = Temp(ash);
            CastEast(new Hydromancy_Quench());
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            Assert.IsTrue(cast.Facts.Any(f => f.Kind == CombatChange.Contact && f.Text == "Hit"));
            Assert.False(cast.Facts.Any(f => f.Kind == CombatChange.Applied));
            Assert.AreEqual(heat, Temp(ash));
            Assert.False(ash.HasEffect<WetEffect>());
            Assert.False(Zone.TileState.HasCoating(11, 10, "water"));
            string log = string.Join(" ", MessageLog.GetRecent(8));
            Assert.That(log, Does.Contain("hits").And.Not.Contain("drenches").And.Not.Contain("0 damage"));
        }

        [Test]
        public void QuenchOnlyReportsTheCoolingThatReachedAWorkingFire()
        {
            var fire = FieldFire();
            float heat = Temp(fire);
            CastEast(new Hydromancy_Quench());
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            Assert.AreEqual(Temp(fire) < heat, cast.Facts.Any(f => f.Text == "Cooled"));
            Assert.False(Zone.TileState.HasCoating(11, 10, "water"));
            Assert.That(string.Join(" ", MessageLog.GetRecent(8)), Does.Not.Contain("drenches"));
        }

        [Test]
        public void QuenchSeparatesContactFromActualWettingAndCooling()
        {
            var target = Place("MarlbackScrabbler", 12, 10);
            var body = target.GetPart<ThermalPart>();
            if (body == null) target.AddPart(body = new ThermalPart());
            body.Temperature = 70;
            for (int x = 11; x <= 12; ++x)
                Zone.GetCell(x, 10).IsVisible = Zone.GetCell(x, 10).Explored = true;
            CastEast(new Hydromancy_Quench());
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            Assert.That(body.Temperature, Is.LessThan(70));
            Assert.True(target.HasEffect<WetEffect>());
            Assert.True(cast.Facts.Any(f => f.Kind == CombatChange.Applied && f.Text.StartsWith("Wet")));
            Assert.True(cast.Facts.Any(f => f.Text == "Cooled"));
        }

        [Test]
        public void LobReportsTheCreatureAndTheRootInOneCompactEntry()
        {
            var target = Place("MarlbackScrabbler", 12, 10);
            var crop = Crop(moisture: 0, x: 12, y: 9).GetPart<CropPart>();
            for (int x = 11; x <= 12; x++)
                for (int y = 9; y <= 10; y++)
                    Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = true;
            CastEast(new Hydromancy_DrenchLob());
            Assert.True(target.HasEffect<WetEffect>());
            Assert.AreEqual(10, crop.MoistureTicks);
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            var text = string.Join(" / ", CombatLogView.Summary(cast, 3, 26).Select(l => l.Text));
            Assert.That(text, Does.Contain("Watered 1 crop").And.Contain("Wet"));
        }

        [TestCase(true, 0, true)] [TestCase(true, 100, false)] [TestCase(false, 0, false)]
        public void JetShowsOnlyAVisibleMoistureGainInTheLiveCombatPanel(bool seen, int moisture, bool reported)
        {
            var root = Crop(moisture: moisture, x: 12, y: 10).GetPart<CropPart>();
            for (int x = 11; x <= 12; x++)
                for (int y = 9; y <= 11; y++)
                    Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = seen || x == 11;
            JetEast();
            Assert.AreEqual(Math.Max(moisture, CropWateringService.SplashRounds), root.MoistureTicks);
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            Assert.AreEqual(reported ? 1 : 0, cast.Facts.Count(f => f.Kind == CombatChange.Ground && f.Subject == "Soil"));
            Assert.AreEqual(reported, CombatLogView.Summary(cast, 3, 26).Any(l => l.Text == "Watered 1 crop"));
            Assert.AreEqual(reported, MessageLog.GetRecent(8).Any(l => l.Contains("Soil darkens")));
        }

        [TestCase(450, true)]
        [TestCase(160, false)]
        public void JetSpendsOneCoolingDosePerContactAndNoFuel(int initial, bool stillLit)
        {
            var fire = FieldFire(initial);
            var flask = Flask(3);
            JetEast();
            Assert.AreEqual(initial - FireDouse.DegreesPerUnit, Temp(fire));
            Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(stillLit, fire.GetPart<LightSourcePart>().Enabled);
            Assert.True(Zone.TileState.HasCoating(11, 10, "water"));
            Assert.Zero(PoolUnits());
            Assert.AreEqual(3, Units(flask));
            string log = string.Join(" ", MessageLog.GetRecent(8));
            StringAssert.Contains(stillLit ? "burns lower" : "goes out", log);
            StringAssert.DoesNotContain("bare ground", log);
            ZoneTileStateSystem.ResolveWorld(Zone);
            Assert.AreEqual(initial - FireDouse.DegreesPerUnit, Temp(fire));
        }

        [Test]
        public void OneJetOnANewlyKindledFieldFireLeavesTheNextCookingTurnAvailable()
        {
            var fire = FieldFire(25);
            var light = fire.GetPart<LightSourcePart>();
            var fuel = fire.GetPart<FuelPart>();
            light.Enabled = false;

            void FinishTurn()
            {
                var turn = GameEvent.New("EndTurn");
                turn.SetParameter("Zone", (object)Zone);
                try { fire.FireEvent(turn); }
                finally { turn.Release(); }
            }

            CastKindleEast();
            FinishTurn();
            Assert.AreEqual(9.5f, fuel.FuelMass);
            float hot = Temp(fire);
            JetEast();
            Assert.AreEqual(hot - FireDouse.DegreesPerUnit, Temp(fire), 0.01f);
            Assert.AreEqual(9.5f, fuel.FuelMass);
            FinishTurn();
            Assert.AreEqual(9f, fuel.FuelMass);
            Assert.True(light.Enabled);
            Assert.GreaterOrEqual(Temp(fire), CookingService.MinimumFiniteCookingTemperature);
        }

        [TestCase("public")]
        [TestCase("hidden")]
        [TestCase("occluded")]
        [TestCase("owned")]
        public void JetRespectsFixtureAndDisclosureBoundaries(string which)
        {
            var fire = Hearth(450, which != "public");
            if (which == "hidden") Zone.GetEntityCell(fire).IsVisible = false;
            if (which == "occluded")
            {
                Zone.MoveEntity(fire, 12, 10);
                Zone.GetCell(12, 10).IsVisible = Zone.GetCell(12, 10).Explored = true;
                Place("WoodenBarrel").SetTag("Solid");
            }
            JetEast();
            bool touched = which == "owned" || which == "hidden";
            Assert.AreEqual(touched ? 410 : 450, Temp(fire));
            Assert.AreEqual(which == "owned", string.Join(" ", MessageLog.GetRecent(8)).Contains("hearth"));
            if (which == "occluded") Assert.False(Zone.TileState.HasCoating(12, 10, "water"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void JetWatersExposedRootsInTheFanWithoutRefillingMoistSoil(bool wall)
        {
            var root = Crop(x: 12, y: 9, prepared: false).GetPart<CropPart>();
            var wet = Crop(moisture: 30, x: 12, y: 10).GetPart<CropPart>();
            var far = Crop(x: 13, y: 10).GetPart<CropPart>();
            Zone.GetCell(12, 9).IsVisible = Zone.GetCell(12, 9).Explored = true;
            if (wall) Place("WoodenBarrel").SetTag("Solid");
            JetEast();
            Assert.AreEqual(wall ? 0 : CavesOfOoo.Skills.Hydromancy_DrenchLob.SOIL_ROUNDS, root.MoistureTicks);
            Assert.AreEqual(30, wet.MoistureTicks);
            Assert.Zero(far.MoistureTicks);
            Assert.AreEqual(!wall, string.Join(" ", MessageLog.GetRecent(8)).Contains("1 crop"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void KindleBoltCanLightLaidFuelWithoutCreatingAny(bool fueled)
        {
            var fire = FieldFire(25);
            fire.GetPart<LightSourcePart>().Enabled = false;
            float fuel = fueled ? 10f : 0f;
            fire.GetPart<FuelPart>().FuelMass = fuel;
            CastKindleEast();
            Assert.AreEqual(fueled, Temp(fire) >= CookingService.MinimumFiniteCookingTemperature);
            Assert.AreEqual(fuel, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(fueled, fire.GetPart<LightSourcePart>().Enabled);
            Assert.False(fire.HasEffect<BurningEffect>(), "Only the fuel should catch.");
            string result = fueled ? "coals catch" : "no fuel";
            StringAssert.Contains(result, MessageLog.GetLast());
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            Assert.AreEqual(nameof(CavesOfOoo.Skills.Pyromancy_Kindle), cast.Power);
            Assert.AreEqual("You -> campfire", CavesOfOoo.Rendering.CombatLogView.Heading(cast));
            Assert.True(cast.Facts.Any(f => f.Kind == CombatChange.Contact && f.Text.Contains(result)));
            Assert.False(cast.Facts.Any(f => f.Kind == CombatChange.Damage));
        }

        [TestCase(false, 30)]
        [TestCase(true, 30)]
        [TestCase(false, 0)]
        [TestCase(true, 0)]
        public void KindleSeesTheHearthOnTheIceRegardlessOfInsertionOrder(bool hearthFirst, int fuel)
        {
            var ice = hearthFirst ? null : Place("IceSheet");
            var fire = FieldFire(25);
            if (hearthFirst) ice = Place("IceSheet");
            float iceTemp = Temp(ice);
            fire.GetPart<FuelPart>().FuelMass = fuel;
            fire.GetPart<LightSourcePart>().Enabled = false;
            var spell = new CavesOfOoo.Skills.Pyromancy_Kindle();
            string aim = AimEast(spell);
            CastKnownEast(spell);
            StringAssert.Contains(fuel > 0 ? "coals catch" : "no fuel", string.Join(" ", MessageLog.GetRecent(8)), aim);
            Assert.AreEqual(fuel > 0 ? 450 : 25, Temp(fire));
            Assert.AreEqual(fuel > 0, fire.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(fuel, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(iceTemp, Temp(ice));
            Assert.False(fire.HasEffect<BurningEffect>());
            StringAssert.Contains("E 1  campfire", aim);
            StringAssert.DoesNotContain("sheet ice", aim);
        }

        [TestCase("near ice")]
        [TestCase("creature")]
        [TestCase("wall")]
        [TestCase("unseen")]
        [TestCase("new target")]
        public void KindleReadsTheVisibleLineAndRechecksTheActualObstacles(string obstacle)
        {
            var ice = Place("IceSheet");
            var fire = FieldFire(25);
            if (obstacle == "near ice") Assert.True(Zone.MoveEntity(fire, 12, 10));
            if (obstacle == "wall") Assert.True(Zone.MoveEntity(fire, 13, 10));
            if (obstacle == "wall")
            {
                Assert.True(Zone.MoveEntity(ice, 13, 10));
                Place("StoneWall");
            }
            if (obstacle == "creature") Place("MarlbackScrabbler");
            if (obstacle == "unseen") Zone.GetEntityCell(fire).IsVisible = false;
            var spell = new CavesOfOoo.Skills.Pyromancy_Kindle();
            string aim = AimEast(spell);
            if (obstacle == "new target") Place("MarlbackScrabbler");
            CastKnownEast(spell);
            string log = string.Join(" ", MessageLog.GetRecent(8));
            if (obstacle == "new target") StringAssert.Contains("E 1  campfire", aim);
            else StringAssert.DoesNotContain("campfire", aim);
            if (obstacle == "near ice")
            {
                StringAssert.Contains("E 1  sheet ice", aim);
                StringAssert.Contains("sears sheet ice", log);
            }
            if (obstacle == "creature" || obstacle == "new target") StringAssert.Contains("sears marlback", log.ToLowerInvariant());
            if (obstacle == "unseen") StringAssert.DoesNotContain("sheet ice", aim);
            StringAssert.DoesNotContain("campfire", log);
            StringAssert.DoesNotContain("coals", log);
            Assert.AreEqual(obstacle == "unseen" ? 450 : 25, Temp(fire));
        }

        [TestCase("BrinePool", true)]
        [TestCase("PeatBog", false)]
        [TestCase("TarSeep", false)]
        public void OnlyInertGroundYieldsToExposedCoals(string terrain, bool reachesFire)
        {
            Place(terrain);
            var fire = FieldFire(25);
            var spell = new CavesOfOoo.Skills.Pyromancy_Kindle();
            string aim = AimEast(spell);
            CastKnownEast(spell);
            Assert.AreEqual(reachesFire, aim.Contains("E 1  campfire"), aim);
            Assert.AreEqual(reachesFire, Temp(fire) >= CookingService.MinimumFiniteCookingTemperature);
            Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ConcealedHearthOrADifferentBoltLeavesIceInTheForecast(bool hidden)
        {
            Place("IceSheet");
            var fire = FieldFire(25);
            fire.GetPart<RenderPart>().Visible = !hidden;
            CavesOfOoo.Skills.SpellSkillPart spell = hidden
                ? new CavesOfOoo.Skills.Pyromancy_Kindle()
                : new CavesOfOoo.Skills.Galvanism_ArcBolt();
            string aim = AimEast(spell);
            StringAssert.Contains("E 1  sheet ice", aim);
            StringAssert.DoesNotContain("campfire", aim);
            CastKnownEast(spell);
            string log = string.Join(" ", MessageLog.GetRecent(8));
            StringAssert.DoesNotContain("campfire", log);
            StringAssert.DoesNotContain("coals", log);
            if (!hidden) StringAssert.Contains("sheet ice", log);
            Assert.AreEqual(hidden ? 450 : 25, Temp(fire));
        }

        string AimEast(CavesOfOoo.Skills.SpellSkillPart spell)
        {
            var here = Zone.GetEntityCell(Actor);
            here.IsVisible = here.Explored = true;
            if (!Actor.HasPart<ActivatedAbilitiesPart>()) Actor.AddPart(new ActivatedAbilitiesPart());
            if (!Actor.HasPart<CavesOfOoo.Skills.SkillsPart>()) Actor.AddPart(new CavesOfOoo.Skills.SkillsPart());
            Assert.True(Actor.GetPart<CavesOfOoo.Skills.SkillsPart>().AddSkill(spell));
            var ability = Actor.GetPart<ActivatedAbilitiesPart>().GetAbility(spell.ActivatedAbilityID);
            var focus = CavesOfOoo.Rendering.SidebarStateBuilder.BuildSpellFocus(Actor, Zone, ability);
            Assert.NotNull(focus);
            return string.Join("\n", CavesOfOoo.Rendering.SidebarTextFormatter.FormatFocus(focus, 28, 11));
        }

        void CastKnownEast(CavesOfOoo.Skills.SpellSkillPart spell)
        {
            var ability = Actor.GetPart<ActivatedAbilitiesPart>().GetAbility(spell.ActivatedAbilityID);
            MessageLog.Clear();
            var cmd = GameEvent.New(ability.Command);
            try
            {
                cmd.SetParameter("Zone", (object)Zone);
                cmd.SetParameter("RNG", (object)new Random(11));
                cmd.SetParameter("SourceCell", (object)Zone.GetEntityCell(Actor));
                cmd.SetParameter("DirectionX", 1);
                cmd.SetParameter("DirectionY", 0);
                cmd.SetParameter("Range", ability.Range);
                Actor.FireEvent(cmd);
                Assert.True(cmd.Handled);
                Assert.True(cmd.GetParameter<bool>("BlocksTurnAdvance"));
                Assert.Positive(ability.CooldownRemaining);
            }
            finally { cmd.Release(); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DistantCoalsRequireAnUnobstructedBolt(bool obstruction)
        {
            var fire = FieldFire(25);
            Zone.MoveEntity(fire, 15, 10);
            Assert.AreEqual(Zone.GetCell(15, 10), Zone.GetEntityCell(fire));
            if (obstruction) Place("WoodenBarrel", 12, 10);
            CastKindleEast();
            Assert.AreEqual(obstruction ? 25 : 450, Temp(fire));
        }

        [TestCase("hot")]
        [TestCase("kit")]
        [TestCase("invalid")]
        [TestCase("broken")]
        public void KindleCannotRefreshOrRepairACookingFire(string condition)
        {
            var fire = FieldFire(condition == "hot" ? 195 : 25);
            if (condition == "kit") fire.GetPart<PhysicsPart>().Takeable = true;
            if (condition == "invalid") fire.GetPart<FuelPart>().BurnRate = float.NaN;
            if (condition == "broken") Assert.True(fire.ApplyEffect(new BrokenEffect()));
            float before = Temp(fire);
            CastKindleEast();
            Assert.AreEqual(before, Temp(fire));
            Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
        }

        [Test]
        public void WetCoalsInAnInstalledHearthWorkLikeManualRelighting()
        {
            var fire = Hearth(25);
            // HeldFixtureActions anchors the portable kit when setting it down.
            fire.GetPart<PhysicsPart>().Takeable = false;
            Assert.True(fire.ApplyEffect(new WetEffect(1f)));
            CastKindleEast();
            Assert.AreEqual(450, Temp(fire));
            Assert.True(fire.GetPart<LightSourcePart>().Enabled);
            Assert.True(fire.HasEffect<WetEffect>());
            Assert.False(fire.HasEffect<BurningEffect>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KindleDirectlyContactsTarWithoutSpendingThePoolOrFiringThroughIt(bool soaked)
        {
            var seep = Place("TarSeep");
            var other = Place("TarSeep", 12, 10);
            var cell = Zone.GetEntityCell(seep);
            cell.IsVisible = cell.Explored = true;
            if (soaked) Assert.True(seep.ApplyEffect(new WetEffect(1f)));
            int volume = seep.GetPart<LiquidPoolPart>().Volume;
            Assert.AreEqual(!soaked, MaterialFieldActions.CanKindle(seep));
            CastKindleEast();
            Assert.AreEqual(!soaked, seep.HasEffect<BurningEffect>());
            Assert.False(other.HasEffect<BurningEffect>());
            Assert.AreEqual(volume, seep.GetPart<LiquidPoolPart>().Volume);
            string log = string.Join(" ", MessageLog.GetRecent(8));
            StringAssert.DoesNotContain("0 damage", log);
            StringAssert.Contains(soaked ? "too wet" : "catches fire", log);
        }

        [Test]
        public void ContactWithUnseenCoalsDoesNotAnnounceTheHearth()
        {
            var fire = FieldFire(25);
            Zone.GetEntityCell(fire).IsVisible = false;
            MessageLog.Clear();
            CastKindleEast();
            Assert.AreEqual(450, Temp(fire));
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            string text = string.Join(" ", MessageLog.GetRecent(8))
                + string.Join(" ", cast.Facts.Select(f => f.Subject + " " + f.Text));
            StringAssert.DoesNotContain("coals", text);
            StringAssert.DoesNotContain("campfire", text);
            StringAssert.Contains("Lost sight", text);
        }

        [TestCase("LiquidFlask")] [TestCase("ClayFlask")] [TestCase("TonicFlask")]
        [TestCase("GreybladderCup")] [TestCase("WritingInkVial")] [TestCase("Waterskin")]
        public void LastUnitExtinguishesAWeakFireAndLeavesAnEmptyVessel(string blueprint)
        {
            var h = FieldFire(160);
            var vessel = blueprint == "Waterskin" ? Skin(1) : Carry(blueprint);
            var liquid = vessel.GetPart<LiquidVesselPart>();
            if (liquid != null)
            {
                if (liquid.Volume > 0) Assert.False(Actions(vessel).Any(a => a.Name == "CoolFire"));
                liquid.Volume = 1;
                liquid.LiquidId = "water";
            }
            Assert.True(Act(vessel, Measured(vessel).Command));
            Assert.True(Pack.Contains(vessel));
            Assert.AreEqual(0, Units(vessel));
            if (liquid != null) Assert.IsEmpty(liquid.LiquidId);
            Assert.AreEqual(120, Temp(h));
            Assert.Zero(PoolUnits());
        }

        [Test] public void GroupShowsWhichVesselCanPutItOutAndWhichCanOnlyCool()
        {
            var h = FieldFire();
            var flask = Flask(12);
            var skin = Skin(3);
            var cell = Zone.GetCell(11,10);
            var menu = WorldMenuLayout.Target(h, cell, Actor);
            Assert.True(menu.Any(a => WorldInteractionSystem.ToolGroupHeading(a.Command) == ToolGroups.CoolFire));
            var group = WorldMenuLayout.Children(cell, Actor, ToolGroups.CoolFire, h, false);
            var enough = group.Single(a => a.Via == flask);
            var partial = group.Single(a => a.Via == skin);
            StringAssert.Contains("put out", enough.WorldMenuAside);
            StringAssert.Contains("8 water", enough.WorldMenuAside);
            StringAssert.Contains("cool", partial.WorldMenuAside);
            StringAssert.Contains("3 water", partial.WorldMenuAside);
            Assert.True(ChooseRow(enough, 11, 10));
            Assert.AreEqual(4, Units(flask));
            Assert.AreEqual(3, Units(skin));
        }

        [TestCase(false)] [TestCase(true)]
        public void ControlledLightingAndSpreadingFireHaveDistinctPreviews(bool portable)
        {
            var h = portable ? Hearth(25) : FieldFire(25);
            h.GetPart<PhysicsPart>().Takeable = false;
            h.GetPart<LightSourcePart>().Enabled = false;
            var moss = Carry("FireMoss");
            var open = Actions(moss).SingleOrDefault(a => a.Command.StartsWith("MaterialField|Kindle|"));
            if (portable) Assert.IsNull(open, "The portable hearth is metal. Only its fuel can burn.");
            else
            {
                StringAssert.Contains("ablaze", open.Display);
                StringAssert.Contains("spread", open.Hint);
            }
            var controlled = Actions(h).Single(a => a.Name == "KindleFuel");
            StringAssert.Contains("coals", controlled.Display);
            StringAssert.Contains("cooking", controlled.Hint);
            var torch = Carry("Torch");
            var cell = Zone.GetEntityCell(h);
            var choices = WorldMenuLayout.Children(cell, Actor, ToolGroups.Ignite, h, false);
            foreach (var item in new[] { moss, torch })
            {
                var fire = choices.SingleOrDefault(a => a.Via == item);
                if (portable) Assert.IsNull(fire);
                else
                {
                    Assert.AreEqual("can spread", fire.WorldMenuAside);
                    StringAssert.Contains("spread", fire.Hint);
                }
                var safe = choices.Single(a => a.Command.StartsWith(item == moss ? "KindleWithMoss|" : "KindleFrom|"));
                StringAssert.Contains("coals", safe.WorldMenuAside);
                StringAssert.Contains("cooking", safe.Hint);
            }
        }

        [Test] public void ASpreadingBlazeKeepsEmergencyDouseAndOrdinaryCoalsKeepMeasuredCooling()
        {
            var h = FieldFire();
            var f = Flask(12);
            var earlier = Measured(f).Command;
            Assert.False(Actions(f).Any(a => a.Name == "DouseWorld"));
            Assert.True(h.ApplyEffect(new BurningEffect(1)));
            Assert.False(Act(f, earlier));
            Assert.AreEqual(12, Units(f));
            Assert.False(Actions(f).Any(a => a.Name == "CoolFire"));
            var row = Actions(f).Single(a => a.Name == "DouseWorld");
            Assert.True(Act(f, row.Command));
            Assert.False(h.HasEffect<BurningEffect>());
            Assert.True(h.HasEffect<WetEffect>());
            Assert.AreEqual(11, Units(f));
            Assert.AreEqual(25, Temp(h));
            Assert.False(Act(f, row.Command));
            Assert.AreEqual(11, Units(f));
        }

        [Test] public void HeatingAProtectedMetalHearthDoesNotGiveItASpreadingBlaze()
        {
            var hearth = Hearth();
            var f = Flask(12);
            Assert.False(hearth.ApplyEffect(new BurningEffect(1)));
            Assert.False(Actions(f).Any(a => a.Name == "DouseWorld"));
            Assert.True(Act(f, Measured(f).Command));
            Assert.AreEqual(4, Units(f));
        }

        [Test] public void NoDoseForACampfireThatHasNotBeenLitOrAHandedOverHearth()
        {
            var fire = FieldFire(25);
            var f = Flask(12);
            Assert.False(Actions(f).Any(a => a.Name == "CoolFire"));
            Zone.RemoveEntity(fire);
            var other = Hearth(450, false);
            Assert.False(Actions(f).Any(a => a.Name == "CoolFire"));
            Assert.True(Act(f, PourRow(f).Command));
            Assert.AreEqual(450, Temp(other));
            Assert.AreEqual(12, PoolUnits());
        }

        [Test] public void SelectionIsBoundToVesselAndNoWaterReturnsAfterAForcedDrop()
        {
            var h = FieldFire();
            var f = Flask(12);
            var other = Carry("ClayFlask");
            var part = other.GetPart<LiquidVesselPart>();
            part.LiquidId = "water"; part.Volume = 12;
            var command = Measured(f).Command;
            Assert.False(Act(other, command));
            Assert.AreEqual(12, Units(other));
            int hp = Actor.GetStat("Hitpoints").Value;
            Actor.AddPart(new CoolingProbePart { OnAfter = () => {
                Actor.GetStat("Hitpoints").BaseValue--;
                Pack.RemoveObject(f);
                Zone.AddEntity(f, 10, 10);
            } });
            Assert.False(Act(f, command));
            Assert.AreEqual(hp - 1, Actor.GetStat("Hitpoints").Value);
            Assert.False(Pack.Contains(f));
            Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(f));
            Assert.AreEqual(12, Units(f));
            Assert.AreEqual(441.5f, Temp(h));
        }

        [TestCase(150f, 1)] [TestCase(189.9f, 1)] [TestCase(190f, 2)]
        [TestCase(270f, 4)] [TestCase(441.5f, 8)] [TestCase(450f, 8)]
        public void PutOutUsesOnlyTheFirstDoseBelowCookingHeat(float start, int spent)
        {
            var h = Hearth(start);
            var flask = Flask(12);
            var row = Measured(flask);
            StringAssert.Contains("put out", row.Display);
            StringAssert.Contains($"{spent} water", row.Display);
            StringAssert.Contains($"{12 - spent} left", row.Hint);
            var world = CellMenu(11, 10).Single(a => a.Name == row.Name);
            Assert.AreEqual(row.Command, world.Command);
            Assert.AreSame(flask, world.Via);
            Assert.True(ChooseRow(world, 11, 10));
            Assert.AreEqual(12 - spent, Units(flask));
            Assert.AreEqual(start - spent * 40, Temp(h), .01);
            Assert.Less(Temp(h), CookingService.MinimumFiniteCookingTemperature);
            Assert.False(h.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(10f, h.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(0, PoolUnits());
            Assert.False(Act(flask, row.Command));
        }

        [TestCase("brine", true, false)]
        [TestCase("brine", false, false)]
        [TestCase("brine", true, true)]
        [TestCase("oil", true, false)]
        [TestCase("empty", true, false)]
        [TestCase("target", true, false)]
        [TestCase("target", false, false)]
        public void FlamingHandsReportsOnlyANewVisibleSurfaceChange(string kind, bool see, bool alreadySteam)
        {
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            if (kind == "target") Place("MarlbackScrabbler");
            if (kind == "brine")
            {
                var f = Flask(12, "brine");
                Assert.True(Act(f, PourRow(f).Command));
                Assert.Zero(Units(f));
                Assert.True(Zone.TileState.HasCoating(11, 10, "brine"));
            }
            if (kind == "oil") Zone.TileState.WriteCoating(11, 10, "oil", 6);
            if (alreadySteam) Zone.TileState.WriteCloud(11, 10, "steam", 3);
            cell.IsVisible = see;
            bool prior = TileReactionSystem.IsInitialized;
            try
            {
                TileReactionSystem.EnsureInitialized();
                Assert.True(TileReactionSystem.IsInitialized);
                CastEast(new CavesOfOoo.Skills.Pyromancy_FlamingHands(), cell);
                string log = string.Join(" ", MessageLog.GetRecent(8));
                if (kind == "brine")
                {
                    Assert.AreEqual("steam", Zone.TileState.Cloud(11, 10));
                    Assert.False(Zone.TileState.HasCoating(11, 10, "brine"));
                    Assert.AreEqual(12, PoolUnits());
                    Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "BrineCrust"));
                }
                if (kind == "oil") Assert.True(Zone.TileState.HasResidue(11, 10, "embers"));
                Assert.That(log, Does.Not.Contain("empty space").And.Not.Contain("You blasts"));
                Assert.AreEqual(kind == "brine" && see && !alreadySteam, log.Contains("Steam rises"));
                Assert.AreEqual(kind == "oil", log.Contains("Embers"));
                if (kind == "target")
                    Assert.AreEqual(see, log.Contains("You blast") && log.Contains("damage"), log);
            }
            finally { if (!prior) TileReactionSystem.ResetForTests(); }
        }

        [TestCase("water", "water", true)]
        [TestCase("brine", "brine", true)]
        [TestCase("brine", "brine", false)]
        [TestCase("bog-mire", "bog mire", false)]
        public void CoolingNamesTheDoseThatWasActuallySpent(string liquid, string label, bool enough)
        {
            var fire = FieldFire();
            var f = Flask(enough ? 12 : 4, liquid);
            var dose = Measured(f);
            MessageLog.Clear();
            Assert.True(Act(f, dose.Command));
            string text = string.Join(" ", MessageLog.GetRecent(6));
            Assert.That(text, Does.Contain("The " + label + " hisses"));
            Assert.That(text, Does.Contain(enough ? "goes out" : "burns lower"));
            Assert.AreEqual(enough ? 4 : 0, Units(f));
            Assert.AreEqual(enough ? 121.5f : 281.5f, Temp(fire), .01);
            Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
            Assert.Zero(PoolUnits());
        }

        [Test]
        public void CoolingCannotSpendAReplacedDoseOrAnnounceTheOldOne()
        {
            var fire = FieldFire();
            var f = Flask(4, "brine");
            var dose = Measured(f);
            f.GetPart<LiquidVesselPart>().LiquidId = "water";
            MessageLog.Clear();
            Assert.False(Act(f, dose.Command));
            Assert.That(string.Join(" ", MessageLog.GetRecent(6)), Does.Not.Contain("hisses"));
            Assert.AreEqual(4, Units(f));
            Assert.AreEqual(441.5f, Temp(fire), .01);
        }

        [Test]
        public void KindlePassesOverThePourAndMeetsTheDistantBrinePool()
        {
            var near = Zone.GetCell(11, 10);
            near.IsVisible = near.Explored = true;
            var f = Flask(4, "brine");
            Assert.True(Act(f, PourRow(f, true).Command));
            var pour = near.Occupants.Single(e => e.BlueprintName == "PouredLiquidPool");
            var pool = Place("BrinePool", 13, 10);
            var far = Zone.GetEntityCell(pool);
            far.IsVisible = far.Explored = true;
            float before = Temp(pool);
            var path = CavesOfOoo.Skills.SkillLine.Collect(Zone, Actor, 10, 10, 1, 0, 5);
            Assert.AreSame(pool, path.First());
            CastKindleEast();
            Assert.AreEqual(before, Temp(pool));
            Assert.AreEqual(1, pour.GetPart<LiquidPoolPart>().Volume);
            Assert.True(Zone.TileState.HasCoating(11, 10, "brine"));
            Assert.That(MessageLog.GetLast(), Does.Contain("brine pool"));
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "BrineCrust"));
        }

        [TestCase("water")] [TestCase("bog-mire")] [TestCase("brine")]
        public void FieldCampfireReceivesTheSameDoseFromThePackAndOnTheGround(string liquid)
        {
            var h = FieldFire();
            var f = Flask(12, liquid);
            Assert.True(Act(f, Measured(f).Command));
            Assert.AreEqual(4, Units(f));
            Assert.AreEqual(liquid, f.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(121.5f, Temp(h), .01);
            Assert.AreEqual(0, PoolUnits());
            Assert.False(h.GetPart<LightSourcePart>().Enabled);
            Assert.False(Actions(f).Any(a => a.Name == "CoolFire"));
        }

        [TestCase(false)] [TestCase(true)]
        public void GroundPourActuallyCoolsPlayerBuiltFieldFire(bool single)
        {
            var h = FieldFire();
            var f = Flask(12);
            Assert.True(Act(f, PourRow(f, single).Command));
            Assert.AreEqual(single ? 401.5f : 25f, Temp(h), .01);
            Assert.AreEqual(single ? 11 : 0, Units(f));
            Assert.AreEqual(single ? 0 : 1, PoolUnits());
            Assert.AreEqual(single, h.GetPart<LightSourcePart>().Enabled);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WaterCarrierAndFlaskPayTheSamePriceAtTheSameHeat(bool rollback)
        {
            var fire = Hearth();
            var skin = Skin(3);
            var tile = Zone.GetCell(11, 10);
            tile.IsVisible = tile.Explored = true;
            if (rollback) FailAfter();
            Assert.AreEqual(!rollback, Act(skin, PourRow(skin, true).Command));
            Assert.AreEqual(rollback ? 450f : 410f, Temp(fire), .01f);
            Assert.AreEqual(rollback ? 3 : 2, Units(skin));
            Assert.AreEqual(0, PoolUnits());
        }

        [Test] public void SmallSkinAndSecondVesselBankThenExtinguishWithoutAFreeRefill()
        {
            var h = FieldFire(270);
            var skin = Skin(3);
            var f = Flask(2);
            var first = Measured(skin);
            StringAssert.Contains("cool", first.Display);
            StringAssert.DoesNotContain("put out", first.Display);
            StringAssert.Contains("4", first.Hint);
            Assert.True(Act(skin, first.Command));
            Assert.AreEqual(150, Temp(h));
            Assert.True(h.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(0, Units(skin));
            Assert.AreEqual(2, Units(f));
            Assert.True(Act(f, Measured(f).Command));
            Assert.AreEqual(1, Units(f));
            Assert.False(h.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(0, PoolUnits());
        }

        [TestCase("acid")] [TestCase("oil")] [TestCase("pitch")] [TestCase("lava")]
        public void NoCoolingOfferForIncompatibleContents(string liquid)
        {
            FieldFire();
            Assert.False(Actions(Flask(12, liquid)).Any(a => a.Name == "CoolFire"));
        }

        [TestCase("hidden")] [TestCase("gone")] [TestCase("heat")] [TestCase("spent")]
        [TestCase("foreign")] [TestCase("water")] [TestCase("move")] [TestCase("ambiguous")]
        [TestCase("veto")] [TestCase("fuel")] [TestCase("changed after")]
        public void AChangedOrVetoedChoiceCannotChargeOrRedirectCooling(string change)
        {
            var h = Hearth();
            var f = Flask(12);
            var row = Measured(f);
            switch (change)
            {
                case "hidden": Zone.GetCell(11,10).IsVisible = false; break;
                case "gone": Zone.RemoveEntity(h); Hearth(); break;
                case "heat": h.GetPart<ThermalPart>().Temperature++; break;
                case "spent": h.GetPart<FuelPart>().FuelMass = 0; break;
                case "foreign": h.GetPart<InstallationMarkerPart>().Origin = "someone-else"; break;
                case "water": f.GetPart<LiquidVesselPart>().Volume--; break;
                case "move": Zone.MoveEntity(h, 10, 11); break;
                case "ambiguous": FieldFire(); break;
                case "veto": FailAfter(); break;
                case "fuel": h.GetPart<FuelPart>().FuelMass--; break;
                case "changed after": Actor.AddPart(new CoolingProbePart { OnAfter = () => h.GetPart<ThermalPart>().Temperature = 550 }); break;
            }
            if (change is "hidden" or "spent" or "foreign" or "ambiguous")
                Assert.False(Actions(f).Any(a => a.Name == "CoolFire"));
            var before = Temp(h);
            Assert.False(Act(f, row.Command));
            Assert.AreEqual(change == "water" ? 11 : 12, Units(f));
            Assert.AreEqual(change == "changed after" ? 550 : before, Temp(h));
            Assert.AreEqual(0, PoolUnits());
        }

        [TestCase("water")][TestCase("bog-mire")][TestCase("brine")]
        public void OnePaidCoolingUnitIsNotRecoverable(string liquid)
        {
            var h = Hearth(); var f = Flask(1, liquid); Assert.True(Act(f, PourRow(f).Command));
            Assert.AreEqual(410f, Temp(h), .01f); Assert.AreEqual(0, Units(f));
            Assert.AreEqual(0, PoolUnits()); Assert.False(Zone.GetCell(11,10).Objects.Any(e => e.HasPart<LiquidPoolPart>()));
            Assert.False(Zone.TileState.HasCoating(11,10,liquid));
            Assert.False(Actions(f).Any(a => a.Name == "FillLiquid"));
        }
        [TestCase(450f,12,11,1,25f)][TestCase(200f,12,5,7,25f)]
        [TestCase(150f,4,4,0,25f)][TestCase(450f,4,4,0,290f)]
        public void TariffLeavesOnlyUnusedSurplus(float t,int n,int used,int surplus,float after)
        {
            var h=Hearth(t); var f=Flask(n); Assert.True(Act(f,PourRow(f).Command));
            Assert.AreEqual(after,Temp(h),.01f); Assert.AreEqual(surplus,PoolUnits());
            Assert.AreEqual(n-used,PoolUnits()); Assert.AreEqual(10f,h.GetPart<FuelPart>().FuelMass);
        }
        [Test] public void OlderPoolIsPreservedAndOnlyNewSurplusIsAdded()
        {
            var h=Hearth(); var p=Pool(7); var f=Flask(12);
            Assert.True(Act(f,PourRow(f).Command)); Assert.AreEqual(8,p.GetPart<LiquidPoolPart>().Volume); Assert.AreEqual(25f,Temp(h),.01f);
            Assert.True(Act(f,Choice(f,"FillLiquidVessel|"))); Assert.AreEqual(8,Units(f));
        }
        [Test] public void FullAbsorptionNeedsNoPoolFactoryAndPreservesOlderCoating()
        {
            var h=Hearth(); var f=Flask(1); Zone.TileState.WriteCoating(11,10,"water",8);
            string command=PourRow(f).Command; MaterialReactionResolver.Factory=null;
            Assert.True(Act(f,command)); Assert.AreEqual(410f,Temp(h),.01f);
            Assert.AreEqual(8,Zone.TileState.CoatingTurns(11,10,"water")); Assert.AreEqual(0,PoolUnits());
        }
        [TestCase(false)][TestCase(true)] public void TownAndColdHearthsKeepOrdinaryRecoverablePour(bool cold)
        {
            var h=Hearth(cold?25f:450f, cold); var f=Flask(3);
            Assert.True(Act(f,PourRow(f).Command)); Assert.AreEqual(3,PoolUnits()); Assert.AreEqual(cold?25f:450f,Temp(h));
        }
        [TestCase(350f)][TestCase(600f)] public void ChangedMenuQuoteRefusesNewPrice(float changed)
        {
            var h=Hearth(); var f=Flask(12); string command=PourRow(f).Command;
            h.GetPart<ThermalPart>().Temperature=changed;
            Assert.False(Act(f,command)); Assert.AreEqual(12,Units(f)); Assert.AreEqual(changed,Temp(h)); Assert.AreEqual(0,PoolUnits());
        }
        [Test] public void UnquotedNewFireCannotSilentlyConsumeOrdinaryGroundPour()
        {
            var f=Flask(1); string command=PourRow(f).Command; var h=Hearth();
            Assert.False(Act(f,command)); Assert.AreEqual(1,Units(f)); Assert.AreEqual(450f,Temp(h));
        }
        [Test] public void PreviewDisclosesExactSpentAndRecoverableUnits()
        {
            Hearth(); var f=Flask(12); var hint=PourRow(f).Hint;
            StringAssert.Contains("11",hint); StringAssert.Contains("1 recoverable",hint); StringAssert.Contains("evaporat",hint);
        }
        [Test] public void OuterRollbackHasNoCoolingAndNoPoolGhost()
        {
            var h=Hearth(); var f=Flask(12); FailAfter();
            Assert.False(Act(f,PourRow(f).Command)); Assert.AreEqual(12,Units(f)); Assert.AreEqual(450f,Temp(h)); Assert.AreEqual(0,PoolUnits());
        }
        [TestCase(false)][TestCase(true)] public void StaleCommitPreservesIndependentInjuryAndForcedDrop(bool drop)
        {
            var h=Hearth(); var f=Flask(1); int hp=Actor.GetStat("Hitpoints").Value;
            Actor.AddPart(new CoolingProbePart { OnAfter=() => {
                h.GetPart<ThermalPart>().Temperature=500f; Actor.GetStat("Hitpoints").BaseValue-=1;
                if(drop) { Assert.True(Pack.RemoveObject(f)); Assert.True(Zone.AddEntity(f,10,10)); }
            }});
            Assert.False(Act(f,PourRow(f).Command)); Assert.AreEqual(hp-1,Actor.GetStat("Hitpoints").Value);
            Assert.AreEqual(500f,Temp(h)); Assert.AreEqual(1,Units(f)); Assert.AreEqual(0,PoolUnits());
            Assert.AreEqual(!drop,Pack.Objects.Contains(f)); if(drop) Assert.NotNull(Zone.GetEntityCell(f));
        }
        [Test] public void IndependentOlderPoolAdditionSurvivesCoolingRollback()
        {
            var h=Hearth(); var p=Pool(7); var f=Flask(12);
            Actor.AddPart(new CoolingProbePart { OnAfter=()=>{ p.GetPart<LiquidPoolPart>().Volume+=2; h.GetPart<ThermalPart>().Temperature=500f; }});
            Assert.False(Act(f,PourRow(f).Command)); Assert.AreEqual(9,p.GetPart<LiquidPoolPart>().Volume); Assert.AreEqual(12,Units(f));
        }
        [Test] public void NaturalSourceKeepsItsIdentityAndOldStock()
        {
            var h=Hearth(); var p=Place("MirePool"); var pool=p.GetPart<LiquidPoolPart>(); pool.LiquidId="bog-mire"; pool.Volume=7;
            var f=Flask(12,"bog-mire"); Assert.True(Act(f,PourRow(f).Command)); Assert.AreEqual(8,pool.Volume); Assert.NotNull(Zone.GetEntityCell(p));
        }
        [TestCase("missing")][TestCase("moved")][TestCase("replaced")][TestCase("fuel")][TestCase("ambient")][TestCase("capacity")][TestCase("ambiguous")]
        public void StaleQuotedHearthCannotBeSubstituted(string change)
        {
            var h=Hearth(); var f=Flask(12); string command=PourRow(f).Command;
            switch(change) {
                case "missing":Zone.RemoveEntity(h);break;
                case "moved":Zone.RemoveEntity(h);Zone.AddEntity(h,12,10);break;
                case "replaced":Zone.RemoveEntity(h);Hearth();break;
                case "fuel":h.GetPart<FuelPart>().FuelMass=9f;break;
                case "ambient":h.GetPart<ThermalPart>().AmbientTemperature=26f;break;
                case "capacity":h.GetPart<ThermalPart>().HeatCapacity=2f;break;
                case "ambiguous":Hearth();break;
            }
            Assert.False(Act(f,command)); Assert.AreEqual(12,Units(f)); Assert.AreEqual(0,PoolUnits());
        }
        [TestCase(float.NaN)][TestCase(float.PositiveInfinity)][TestCase(float.NegativeInfinity)]
        public void MalformedAmbientCannotBecomeAnUnpricedDose(float ambient)
        {
            var h=Hearth(); var f=Flask(1); string command=PourRow(f).Command; h.GetPart<ThermalPart>().AmbientTemperature=ambient;
            Assert.False(Act(f,command)); Assert.AreEqual(1,Units(f)); Assert.AreEqual(0,PoolUnits());
        }
        [Test] public void OnlySurplusCanWaterACropOnTheSameCell()
        {
            Crop(); var h=Hearth(); var f=Flask(12);
            Assert.True(Act(f,PourRow(f).Command)); Assert.AreEqual(25f,Temp(h),.01f); Assert.AreEqual(0,PoolUnits());
            Assert.AreEqual(40,Zone.GetCell(11,10).Objects.Single(e=>e.HasPart<CropPart>()).GetPart<CropPart>().MoistureTicks);
        }
        [Test] public void CropRollbackPreservesIndependentPoolAddition()
        {
            var crop=Crop(); var h=Hearth(); var f=Flask(12);
            Actor.AddPart(new CoolingProbePart { OnAfter=()=>{ Zone.GetCell(11,10).Objects.Single(e=>e.HasPart<LiquidPoolPart>()).GetPart<LiquidPoolPart>().Volume+=2; h.GetPart<ThermalPart>().Temperature=500f; }});
            Assert.False(Act(f,PourRow(f).Command)); Assert.AreEqual(2,PoolUnits()); Assert.AreEqual(12,Units(f));
            Assert.AreEqual(0,crop.GetPart<CropPart>().MoistureTicks);
        }
        [TestCase("flask-full")][TestCase("flask-unlike")][TestCase("pool-empty")]
        public void RawProvisionalCreditMutationIsBoundedAndNeverChangesLiquid(string change)
        {
            var h=Hearth(); var f=Flask(12); string command=PourRow(f,change!="pool-empty").Command;
            Actor.AddPart(new CoolingProbePart { OnAfter=()=>{
                if(change=="flask-full") f.GetPart<LiquidVesselPart>().Volume=12;
                if(change=="flask-unlike") {f.GetPart<LiquidVesselPart>().Volume=1;f.GetPart<LiquidVesselPart>().LiquidId="oil";}
                if(change=="pool-empty") Zone.GetCell(11,10).Objects.Single(e=>e.HasPart<LiquidPoolPart>()).GetPart<LiquidPoolPart>().Volume=0;
                h.GetPart<ThermalPart>().Temperature=500f;
            }});
            Assert.False(Act(f,command)); Assert.That(Units(f),Is.InRange(0,12)); Assert.That(PoolUnits(),Is.GreaterThanOrEqualTo(0));
            if(change=="flask-unlike") { Assert.AreEqual("oil",f.GetPart<LiquidVesselPart>().LiquidId); Assert.AreEqual(1,Units(f)); }
        }
        [Test] public void MovedResidualPoolCannotCoatItsFormerCell()
        {
            var h=Hearth(); var f=Flask(12);
            h.AddPart(new CoolingProbePart { OnHeat=()=>{var p=Zone.GetCell(11,10).Objects.Single(e=>e.HasPart<LiquidPoolPart>());Assert.True(Zone.RemoveEntity(p));Assert.True(Zone.AddEntity(p,12,10));}});
            Assert.True(Act(f,PourRow(f).Command)); Assert.AreEqual(1,PoolUnits(12,10)); Assert.AreEqual(0,PoolUnits());
            Assert.False(Zone.TileState.HasCoating(11,10,"water"));
        }
        [Test] public void ReplacedThermalPartCannotPublishSuccessFromDetachedState()
        {
            var h=Hearth(); var f=Flask(12);
            h.AddPart(new CoolingProbePart { OnHeat=()=>{h.RemovePart(h.GetPart<ThermalPart>());var replacement=new ThermalPart { Temperature=500f };h.AddPart(replacement);h.Parts.Remove(replacement);h.Parts.Insert(0,replacement);}});
            MessageLog.Clear(); Assert.True(Act(f,PourRow(f).Command)); Assert.AreEqual(500f,Temp(h)); Assert.AreEqual(0,Units(f));
            StringAssert.DoesNotContain("goes out",string.Join(" ",MessageLog.GetRecent(8)));
            StringAssert.DoesNotContain("burns lower",string.Join(" ",MessageLog.GetRecent(8)));
        }
        [Test] public void PreparationCallbackCannotChangeTheAcceptedQuoteOrRewindInjury()
        {
            var h=Hearth(); var f=Flask(12); string command=PourRow(f).Command; int hp=Actor.GetStat("Hitpoints").Value;
            Factory.RegisterPartType<CoolingFactoryProbe>();
            Factory.Blueprints[LiquidVesselService.PoolBlueprint].Parts[nameof(CoolingFactoryProbe)]=new System.Collections.Generic.Dictionary<string,string>();
            CoolingFactoryProbe.Callback=()=>{h.GetPart<ThermalPart>().Temperature=500f;Actor.GetStat("Hitpoints").BaseValue-=1;};
            try {Assert.False(Act(f,command));Assert.AreEqual(12,Units(f));Assert.AreEqual(hp-1,Actor.GetStat("Hitpoints").Value);Assert.AreEqual(500f,Temp(h));Assert.AreEqual(0,PoolUnits());}
            finally {CoolingFactoryProbe.Callback=null;}
        }
        [Test] public void EarlierCommittedObserverCannotRetargetPaidCooling()
        {
            var h=Hearth(); var f=Flask(1); string command=PourRow(f).Command; MessageLog.Clear();
            var tx=new InventoryTransaction();
            typeof(InventoryTransaction).GetMethod("AfterCommit",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .Invoke(tx,new object[]{new Action(()=>h.GetPart<ThermalPart>().Temperature=500f)});
            Assert.True(LiquidVesselService.TryAct(Actor,f,Zone,command,tx)); tx.Commit();
            Assert.AreEqual(500f,Temp(h));Assert.AreEqual(0,Units(f));Assert.AreEqual(0,PoolUnits());
            StringAssert.DoesNotContain("burns lower",string.Join(" ",MessageLog.GetRecent(8)));
        }
        [Test] public void InterceptedHeatDoesNotAnnounceCoolingOrRefundPaidAttempt()
        {
            var h=Hearth(); var f=Flask(1);var blocker=new CoolingProbePart { StopHeat=true };h.AddPart(blocker);h.Parts.Remove(blocker);h.Parts.Insert(0,blocker);
            MessageLog.Clear();Assert.True(Act(f,PourRow(f).Command));Assert.AreEqual(450f,Temp(h));Assert.AreEqual(0,Units(f));Assert.AreEqual(0,PoolUnits());
            StringAssert.DoesNotContain("burns lower",string.Join(" ",MessageLog.GetRecent(8)));
        }
        [Test] public void RollbackCannotRetireAnIndependentReplacementPoolPart()
        {
            var h=Hearth(); var f=Flask(12); Entity changed=null; LiquidPoolPart replacement=null;
            Actor.AddPart(new CoolingProbePart { OnAfter=()=>{
                changed=Zone.GetCell(11,10).Objects.Single(e=>e.HasPart<LiquidPoolPart>());
                changed.RemovePart(changed.GetPart<LiquidPoolPart>()); replacement=new LiquidPoolPart { LiquidId="water",Volume=5 };changed.AddPart(replacement);
                h.GetPart<ThermalPart>().Temperature=500f;
            }});
            Assert.False(Act(f,PourRow(f).Command)); Assert.AreEqual(12,Units(f));Assert.NotNull(Zone.GetEntityCell(changed));
            Assert.AreSame(replacement,changed.GetPart<LiquidPoolPart>());Assert.AreEqual(5,replacement.Volume);Assert.AreEqual(500f,Temp(h));
        }
        [Test] public void ThermalCallbacksSeePaidReservationAndCannotRecoverIt()
        {
            var h=Hearth(); var f=Flask(1); bool called=false;
            h.AddPart(new CoolingProbePart { OnHeat=() => { called=true; Assert.AreEqual(0,Units(f)); Assert.AreEqual(0,PoolUnits()); Assert.False(Actions(f).Any(a=>a.Name=="FillLiquid")); }});
            Assert.True(Act(f,PourRow(f).Command)); Assert.True(called); Assert.AreEqual(410f,Temp(h));
        }
        [Test] public void ThrowingThermalCallbackNeverRefundsCommittedDose()
        {
            var h=Hearth(); var f=Flask(1); h.AddPart(new CoolingProbePart { OnHeat=()=>throw new InvalidOperationException("committed cooling observer") });
            Assert.True(Act(f,PourRow(f).Command)); Assert.AreEqual(0,Units(f)); Assert.AreEqual(0,PoolUnits());
        }
    }
    public sealed class CoolingProbePart : Part
    {
        public Action OnAfter, OnHeat; public bool StopHeat;
        public override bool HandleEvent(GameEvent e) { if(e.ID=="AfterInventoryAction") OnAfter?.Invoke(); if(e.ID=="ApplyHeat") { OnHeat?.Invoke(); if(StopHeat)return false; } return true; }
    }
    public sealed class CoolingFactoryProbe : Part
    {
        public static Action Callback;
        public override bool HandleEvent(GameEvent e) {if(e.ID=="ObjectCreated") Callback?.Invoke();return true;}
    }

}
