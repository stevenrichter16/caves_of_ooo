using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Three things asked for after playing the camp kits: lighting must be doable from the interact (C) menu of the thing being lit, with no trip through the pack; a fire must always say
    /// how much fuel it has and how long its current flame will last; and a lit fire must look and light lit.
    /// </summary>
    public sealed class CampFireUxTests : FiftyWorldFixture
    {
        const string Oil = "oil";

        [SetUp] public void SetupUx()
        {
            Diag.ResetAll(); MessageLog.Clear(); TileReactionSystem.ResetForTests();
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/TileReactions/Reactions.json")));
        }
        [TearDown] public void TearDownUx() { TileReactionSystem.ResetForTests(); }

        Entity Hearth(float fuel = 20f, float temperature = 25f) { var h = Place("CampHearth", 11, 10); h.GetPart<PhysicsPart>().Takeable = false; h.AddPart(new InstallablePart { Mode = InstallablePart.Portable, State = InstallablePart.Installed }); h.GetPart<FuelPart>().FuelMass = fuel; h.GetPart<ThermalPart>().Temperature = temperature; return h; }
        Entity Striker(int strikes = 20) { var s = Carry("FlintStriker"); s.GetPart<FlintStrikerPart>().Strikes = strikes; return s; }
        Cell OilCell(int x = 11, int y = 10)
        {
            Place("Grass", x, y);
            Zone.TileState.WriteCoating(x, y, Oil, 5);
            var cell = Zone.GetCell(x, y);
            cell.IsVisible = cell.Explored = true;
            return cell;
        }
        InventoryAction[] CellRows(Cell cell) { var rows = new System.Collections.Generic.List<InventoryAction>(); WorldInteractionSystem.AppendIgnitionActions(rows, cell, Actor); return rows.ToArray(); }

        [Test]
        public void EmptyGroundMenuBuildsOneUnlitCampfireAtNoMaterialCost()
        {
            var ground = Place("Grass", 11, 10);
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            int before = Pack.Objects.Count;
            var row = WorldMenuLayout.Target(ground, cell, Actor).Single(action => action.Command == "BuildCampfire");
            var host = new GameObject("campfire input");
            try
            {
                var input = host.AddComponent<InputHandler>();
                input.PlayerEntity = Actor;
                input.CurrentZone = Zone;
                input.EntityFactory = Factory;
                input.TurnManager = Clock;
                var select = typeof(InputHandler).GetMethod("ExecuteWorldActionSelection",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                select.Invoke(input, new object[] { row, ground, cell, false });
                var fire = cell.Objects.Single(item => item.BlueprintName == "FieldCampfire");
                Assert.That(fire.GetPart<FuelPart>().FuelMass, Is.Zero);
                Assert.False(fire.GetPart<ThermalPart>().IsAflame);
                Assert.False(fire.GetPart<LightSourcePart>().Enabled);
                Assert.AreEqual(before, Pack.Objects.Count);
                Assert.False(WorldMenuLayout.Target(fire, cell, Actor).Any(action => action.Command == row.Command));
                select.Invoke(input, new object[] { row, ground, cell, false });
                Assert.AreEqual(1, cell.Objects.Count(item => item.BlueprintName == "FieldCampfire"));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase("make_tonic_flask", "TonicFlask", 1, 4)]
        [TestCase("make_clay_flask", "ClayFlask", 2, 12)]
        public void FireClayMakesAnEmptyLiquidVesselAtAForge(string recipe, string output, int cost, int capacity)
        {
            var clay = Carry("FireClay");
            clay.GetPart<StackerPart>().StackCount = cost;
            Assert.False(Act(clay, "PrepareRecipe|" + recipe));
            Assert.True(Pack.Contains(clay));
            Place("TinkersForge");
            Assert.True(Act(clay, "PrepareRecipe|" + recipe));
            var flask = Pack.Objects.Single(item => item.BlueprintName == output);
            Assert.False(Pack.Contains(clay));
            Assert.AreEqual(capacity, flask.GetPart<LiquidVesselPart>().Capacity);
            Assert.AreEqual("empty", flask.GetPart<LiquidVesselPart>().ToolMenuState());
        }

        private InventoryAction[] FlaskRows(Entity station, Cell cell) =>
            WorldMenuLayout.Target(station, cell, Actor).Where(row => row.Name == "FireTonicFlask").ToArray();

        [Test]
        public void AVisibleForgeCanFireOneCarriedClayIntoAnEmptyTonicFlaskFromItsOwnMenu()
        {
            var forge = Place("TinkersForge");
            var cell = Zone.GetEntityCell(forge);
            cell.Explored = cell.IsVisible = true;
            Assert.IsEmpty(FlaskRows(forge, cell));
            var clay = Carry("FireClay");
            var row = FlaskRows(forge, cell).Single();
            Assert.False(row.IsDisabled);
            Assert.That(row.Display, Does.Contain("tonic flask").And.Contain("1 fire clay"));
            Assert.That(row.Via ?? forge, Is.SameAs(forge));

            Assert.True(Act(forge, row.Command));
            var vessel = Pack.Objects.Single(item => item.BlueprintName == "TonicFlask").GetPart<LiquidVesselPart>();
            Assert.That(vessel.Capacity, Is.EqualTo(4));
            Assert.That(vessel.Volume, Is.Zero);
            Assert.That(vessel.LiquidId, Is.Null.Or.Empty);
            Assert.False(Pack.Contains(clay));
            const string result = "You fire one measure of fire clay into an empty tonic flask.";
            Assert.AreEqual(1, MessageLog.GetRecent(10).Count(message => message == result));
            Assert.IsEmpty(FlaskRows(forge, cell));
            Assert.False(Act(forge, row.Command));
            Assert.AreEqual(1, Pack.Objects.Count(item => item.BlueprintName == "TonicFlask"));
        }

        [TestCase("SmithAnvil")]
        [TestCase("Oven")]
        public void OtherWorkshopObjectsCannotBorrowANeighboringForgesFlaskAction(string blueprint)
        {
            var forge = Place("TinkersForge");
            var other = Place(blueprint, 10, 9);
            var forgeCell = Zone.GetEntityCell(forge);
            var otherCell = Zone.GetEntityCell(other);
            forgeCell.Explored = forgeCell.IsVisible = otherCell.Explored = otherCell.IsVisible = true;
            var clay = Carry("FireClay");
            var row = FlaskRows(forge, forgeCell).Single();
            Assert.IsEmpty(FlaskRows(other, otherCell));
            Assert.False(Act(other, row.Command));
            Assert.True(Pack.Contains(clay));
            Assert.False(Pack.Objects.Any(item => item.BlueprintName == "TonicFlask"));
        }

        [TestCase("hidden")]
        [TestCase("removed")]
        [TestCase("faulted")]
        [TestCase("removed-after-action")]
        public void FiringAtTheSelectedForgeCannotFallBackToASecondForge(string change)
        {
            var selected = Place("TinkersForge");
            var other = Place("TinkersForge", 10, 9);
            var cell = Zone.GetEntityCell(selected);
            var otherCell = Zone.GetEntityCell(other);
            cell.Explored = cell.IsVisible = otherCell.Explored = otherCell.IsVisible = true;
            var clay = Carry("FireClay");
            var row = FlaskRows(selected, cell).Single();
            switch (change)
            {
                case "hidden": cell.IsVisible = false; break;
                case "removed": Assert.True(Zone.RemoveEntity(selected)); break;
                case "faulted": selected.AddPart(new RepairablePart()); break;
                case "removed-after-action": Actor.AddPart(new RemoveForgeAfterAction(Zone, selected)); break;
            }
            if (change == "hidden" || change == "faulted") Assert.IsEmpty(FlaskRows(selected, cell));
            Assert.False(Act(selected, row.Command), change);
            if (change == "removed-after-action") Assert.IsNull(Zone.GetEntityCell(selected));
            Assert.True(Pack.Contains(clay));
            Assert.AreEqual(1, clay.GetPart<StackerPart>().StackCount);
            Assert.False(Pack.Objects.Any(item => item.BlueprintName == "TonicFlask"));
            Assert.False(MessageLog.GetRecent(10).Any(line => line.Contains("into an empty tonic flask")));
            Assert.False(FlaskRows(other, otherCell).Single().IsDisabled);
        }

        private sealed class RemoveForgeAfterAction : Part
        {
            private readonly Zone _zone;
            private readonly Entity _forge;
            internal RemoveForgeAfterAction(Zone zone, Entity forge) { _zone = zone; _forge = forge; }
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") _zone.RemoveEntity(_forge);
                return true;
            }
        }

        [TestCase("no clay")]
        [TestCase("one clay")]
        [TestCase("empty flask")]
        [TestCase("unsupported recipe")]
        [TestCase("stale custody")]
        public void MissingBrewVesselPointsToTheForgeOnlyWithUsableTonicFlaskClay(string supplies)
        {
            var brine = Carry("GlimmerBrine");
            CraftingMarkPart.Toggle(brine);
            if (supplies != "no clay")
            {
                var clay = Carry("FireClay");
                if (supplies == "unsupported recipe") clay.GetPart<PreparationRecipePart>().RecipeIds = "make_clay_flask";
                if (supplies == "stale custody") clay.GetPart<PhysicsPart>().InInventory = null;
            }
            if (supplies == "empty flask") Carry("TonicFlask");

            var lines = BrewMenuReadout.Lines(Actor);
            Assert.True(lines.Any(line => line.StartsWith("Makes: ")), "The brine must make a valid brew.");
            if (supplies == "empty flask")
                CollectionAssert.Contains(lines, "Uses one empty flask per dose.");
            else
                Assert.True(lines.Any(line => line.Contains("empty flask")), "The missing vessel must be named.");
            Assert.AreEqual(supplies == "one clay",
                lines.Any(line => line.Contains("At a working forge, one fire clay makes an empty tonic flask.")));
            Assert.True(Pack.Contains(brine));
        }

        // ── glow: a lit fire looks and lights lit ──

        [Test] public void RelightingLightsTheHearthAtOnceWithoutWaitingForATurn()
        {
            var h = Hearth(20, 25); Striker(); Assert.False(h.GetPart<LightSourcePart>().Enabled); Assert.True(Act(h, "RelightCookingFire"), string.Join("|", MessageLog.GetRecent(2)));
            Assert.True(h.GetPart<LightSourcePart>().Enabled, "the glow is on as the flame takes, not at the next turn's end");
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void DefaultRelightUsesOnlyADisclosedFireBeforeAFlintStriker(bool visible, bool carryStriker)
        {
            var hearth = Hearth();
            var hearthCell = Zone.GetEntityCell(hearth);
            hearthCell.IsVisible = hearthCell.Explored = true;
            var fire = Place("Campfire", 9, 10);
            fire.GetPart<ThermalPart>().Temperature = 450;
            fire.GetPart<FuelPart>().FuelMass = 10;
            var fireCell = Zone.GetEntityCell(fire);
            fireCell.IsVisible = fireCell.Explored = visible;
            var striker = carryStriker ? Striker().GetPart<FlintStrikerPart>() : null;

            var row = WorldInteractionSystem.GatherActions(hearth, Actor).Single(a => a.Name == "RelightCookingFire");
            Assert.AreEqual(!visible && !carryStriker, row.IsDisabled);
            if (striker != null)
                Assert.AreEqual(!visible, row.Display.Contains("1 strike"));
            Assert.AreEqual(visible || carryStriker, Act(hearth, "RelightCookingFire"));
            Assert.AreEqual(visible || carryStriker, hearth.GetPart<ThermalPart>().IsAflame);
            if (striker != null)
                Assert.AreEqual(visible ? 20 : 19, striker.Strikes);
        }

        [Test] public void FeedingAColdHearthLeavesItDark_Counter()
        {
            var h = Hearth(0, 25); Carry("SalvagedTimber"); Assert.True(Act(h, "FeedCookingFire")); Assert.False(h.GetPart<LightSourcePart>().Enabled, "fed but not lit");
        }

        [Test] public void ABurningHearthDrawsInFireColorsAndAnUnlitOneDoesNot()
        {
            string Color(Entity e) { var ev = GameEvent.New("Render"); ev.SetParameter("ColorString", "&K"); e.FireEvent(ev); return ev.GetStringParameter("ColorString"); }
            var out_ = Hearth(20, 25); Assert.AreEqual("&K", Color(out_)); var lit = Hearth(20, 450); lit.GetPart<PhysicsPart>().Takeable = false;
            Zone.RemoveEntity(out_); Assert.True(Zone.AddEntity(out_, 5, 5)); Assert.Contains(Color(lit), new[] { "&R", "&Y" }, "a burning hearth flickers red and yellow like a campfire");
        }

        [Test] public void TheHearthLightIsAsBigAsACampfiresAndFlickersLikeOne()
        {
            var hearth = Factory.CreateEntity("CampHearth").GetPart<LightSourcePart>(); var campfire = Factory.CreateEntity("Campfire").GetPart<LightSourcePart>();
            Assert.GreaterOrEqual(hearth.Radius, campfire.Radius); Assert.GreaterOrEqual(hearth.Intensity, campfire.Intensity); Assert.NotNull(Factory.CreateEntity("CampHearth").GetPart<LightSourceFlickerPart>());
        }

        // ── fuel and turns, always ──

        [Test] public void AnUnlitFireShowsFractionalFuelAndNoRemainingFlame()
        {
            Assert.AreEqual("Fuel: 1.75 / 30\nFlame remaining: 0 turns", CellStatusReadout.FuelLine(Hearth(1.75f)));
        }

        [TestCase(30f, "60 turns")]
        [TestCase(1.75f, "7 turns")]
        [TestCase(0.1f, "1 turn")]
        public void ABurningHearthEstimatesTheShorterOfItsHeatAndFuel(float fuel, string duration)
        {
            var hearth = Hearth(fuel, 450f);
            int tick = Clock.TickCount;
            StringAssert.EndsWith("\nFlame remaining: about " + duration, CellStatusReadout.FuelLine(hearth));
            Assert.AreEqual(fuel, hearth.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(450f, hearth.GetPart<ThermalPart>().Temperature);
            Assert.AreEqual(tick, Clock.TickCount);
        }

        [Test] public void AFlameAtItsCoolingThresholdWillNotSurviveTheNextTurn()
        {
            var hearth = Hearth(0.1f, CookingService.MinimumFiniteCookingTemperature);
            StringAssert.EndsWith("\nFlame remaining: 0 turns", CellStatusReadout.FuelLine(hearth));
        }

        [Test] public void AnEmptyHearthHasNoFlameEvenWhenItRetainsHeat_AndGroundHasNoFuel()
        {
            Assert.AreEqual("Fuel: 0 / 30\nFlame remaining: 0 turns", CellStatusReadout.FuelLine(Hearth(0f, 450f)));
            Assert.IsNull(CellStatusReadout.FuelLine(Place("Grass", 5, 5)));
        }

        [TestCase("SpreadCookingCoals", "25", 66)]
        [TestCase("Campfire", "200", 27)]
        public void CookingCoalsAndLegacyCampfiresUseTheirOwnThermalHorizon(string blueprint, string capacity, int turns)
        {
            var fire = Place(blueprint);
            fire.GetPart<FuelPart>().FuelMass = 1f;
            Assert.AreEqual("Fuel: 1 / " + capacity + "\nFlame remaining: about " + turns + " turns", CellStatusReadout.FuelLine(fire));
        }

        [Test] public void InvalidFireMetadataIsUnavailable_StableLegacyHeatIsIndefinite()
        {
            var camp = Place("Campfire", 5, 5);
            var heat = camp.GetPart<ThermalPart>();
            heat.AmbientDecayRate = 0f;
            Assert.AreEqual("Fuel: 200 / 200\nFlame remaining: indefinite", CellStatusReadout.FuelLine(camp));
            heat.AmbientDecayRate = float.NaN;
            Assert.AreEqual("Fuel: 200 / 200\nFlame remaining: unavailable", CellStatusReadout.FuelLine(camp));

            var hearth = Hearth(1.75f, 450f);
            var fuel = hearth.GetPart<FuelPart>();
            fuel.BurnRate = float.NaN;
            Assert.AreEqual("Fuel: 1.75 / 30\nFlame remaining: unavailable", CellStatusReadout.FuelLine(hearth));
            fuel.MaxFuel = 1f;
            Assert.AreEqual("Fuel: unavailable\nFlame remaining: unavailable", CellStatusReadout.FuelLine(hearth));
        }

        [Test] public void TheSeparateFireLinesReachWorldAndInventoryExamineLookAndTheCMenu()
        {
            var hearth = Hearth(1.75f, 450f);
            var cell = Zone.GetEntityCell(hearth);
            cell.Explored = cell.IsVisible = true;
            var expected = new[] { "Fuel: 1.75 / 30", "Flame remaining: about 7 turns" };

            var status = WorldActionMenuUI.BuildStatusLinesFor(hearth, cell, Zone, Actor);
            CollectionAssert.AreEqual(expected, status);
            var look = LookQueryService.BuildSnapshot(Actor, Zone, cell.X, cell.Y);
            CollectionAssert.AreEqual(expected, look.DetailLines.Where(IsFireLine));
            var quick = hearth.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, cell, Actor);
            CollectionAssert.AreEqual(expected, quick.Split('\n').Where(IsFireLine));
            StringAssert.DoesNotContain("Cooking:", quick);
            StringAssert.DoesNotContain("Press C", quick);

            var world = ExamineDocumentBuilder.BuildWorld(hearth, Zone, cell, Actor);
            Assert.NotNull(world);
            CollectionAssert.AreEqual(expected, world.Sections.SelectMany(section => section.Text.Split('\n')).Where(line => line.Length > 0));

            var carried = Carry("CampHearth");
            carried.GetPart<FuelPart>().FuelMass = 1.75f;
            carried.GetPart<ThermalPart>().Temperature = 450f;
            var inventory = ExamineDocumentBuilder.BuildInventory(carried, Actor);
            Assert.NotNull(inventory);
            CollectionAssert.AreEqual(new[] { expected[0], "Flame remaining: 0 turns" },
                inventory.Sections.SelectMany(section => section.Text.Split('\n')).Where(line => line.Length > 0));
        }

        [TestCase("hidden-cell")]
        [TestCase("unexplored-cell")]
        [TestCase("hidden-render")]
        [TestCase("carried-alias")]
        [TestCase("equipped-alias")]
        [TestCase("replaced-cell")]
        public void WorldFireReadoutsRequireTheCurrentDisclosedPhysicalOwner(string fault)
        {
            var hearth = Hearth(1.75f, 450f);
            var original = Zone.GetEntityCell(hearth);
            original.Explored = original.IsVisible = true;
            Assert.AreEqual(2, WorldActionMenuUI.BuildStatusLinesFor(hearth, original, Zone, Actor).Count(IsFireLine));
            Assert.AreEqual(2, LookQueryService.BuildSnapshot(Actor, Zone, original.X, original.Y).DetailLines.Count(IsFireLine));

            var queried = original;
            switch (fault)
            {
                case "hidden-cell": original.IsVisible = false; break;
                case "unexplored-cell": original.Explored = false; break;
                case "hidden-render": hearth.GetPart<RenderPart>().Visible = false; break;
                case "carried-alias": hearth.GetPart<PhysicsPart>().InInventory = Actor; break;
                case "equipped-alias": hearth.GetPart<PhysicsPart>().Equipped = Actor; break;
                case "replaced-cell":
                    queried = new Cell(original.X, original.Y, Zone) { Explored = true, IsVisible = true };
                    queried.AddObject(hearth);
                    Zone.Cells[original.X, original.Y] = queried;
                    Assert.AreSame(original, Zone.GetEntityCell(hearth), "the zone still indexes the former physical anchor");
                    Assert.False(WorldActionMenuUI.BuildStatusLinesFor(hearth, original, Zone, Actor).Any(IsFireLine));
                    break;
            }

            Assert.False(WorldActionMenuUI.BuildStatusLinesFor(hearth, queried, Zone, Actor).Any(IsFireLine), fault);
            Assert.False(LookQueryService.BuildSnapshot(Actor, Zone, queried.X, queried.Y).DetailLines.Any(IsFireLine), fault);
        }

        [Test] public void CampfireOnlyOvenAndFueledNonfireKeepTheirOrdinaryReaders()
        {
            var oven = Place("Oven");
            oven.AddPart(new CampfirePart());
            Assert.IsNull(CellStatusReadout.FuelLine(oven));
            StringAssert.Contains("deep baking chamber", oven.GetPart<ExaminablePart>().BuildExamineLine());
            var oil = Factory.CreateEntity("LanternOil");
            var oilReadout = CellStatusReadout.FuelLine(oil);
            StringAssert.StartsWith("Fuel:", oilReadout);
            StringAssert.DoesNotContain("Flame remaining:", oilReadout);
        }

        [Test] public void AnotherOwnersThermalPartCannotAuthorizeACompactFireReadout()
        {
            var hearth = Hearth(1.75f, 450f);
            var other = Factory.CreateEntity("Oven");
            other.AddPart(hearth.GetPart<ThermalPart>());
            StringAssert.DoesNotContain("Flame remaining:", CellStatusReadout.FuelLine(hearth));
        }

        static bool IsFireLine(string line) => line.StartsWith("Fuel:") || line.StartsWith("Flame remaining:");

        [Test] public void DestructiveCombustionDoesNotReceiveAPassiveFlameEstimate()
        {
            var hearth = Hearth(1.75f, 450f);
            var effects = new StatusEffectsPart();
            hearth.AddPart(effects);
            Assert.True(effects.ForceApplyEffect(new BurningEffect(2f)));
            Assert.AreEqual("Fuel: 1.75 / 30\nFlame remaining: unavailable", CellStatusReadout.FuelLine(hearth));
            Assert.AreEqual(1.75f, hearth.GetPart<FuelPart>().FuelMass);
        }

        // ── light things from their own C menu, not the pack ──

        [Test] public void AnAdjacentOilSlickOffersALightRowThatNamesTheStrikeAndRunsViaTheStriker()
        {
            var s = Striker(); var rows = CellRows(OilCell()); var row = rows.Single(); StringAssert.Contains("flint", row.Display); StringAssert.Contains("1 strike", row.Display);
            Assert.AreSame(s, row.Via, "the carried striker performs it; the player does not open the pack"); Assert.AreEqual(ActionTime.OneAction, row.Time);
        }

        [Test] public void RunningThatRowLightsTheSlickAndSpendsOneStrike()
        {
            var s = Striker(); var cell = OilCell(); var row = CellRows(cell).Single(); Assert.True(InventorySystem.PerformAction(Actor, row.Via, row.Command, Zone), string.Join("|", MessageLog.GetRecent(2)));
            Assert.False(Zone.TileState.HasCoating(11, 10, Oil)); Assert.True(Zone.TileState.HasResidue(11, 10, "embers")); Assert.AreEqual(19, s.GetPart<FlintStrikerPart>().Strikes);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HiddenOilDoesNotOfferWorldOrPackIgnition(bool explored)
        {
            var cell = OilCell();
            cell.IsVisible = false;
            cell.Explored = explored;
            var striker = Striker().GetPart<FlintStrikerPart>();

            Assert.IsEmpty(CellRows(cell));
            Assert.False(Actions(striker.ParentEntity).Any(row => row.Name == "StrikeSpark"));
            striker.Strikes = 0;
            Assert.IsEmpty(CellRows(cell), "Even a disabled row would reveal the slick.");
            Assert.False(Actions(striker.ParentEntity).Any(row => row.Name == "StrikeSpark"));
            Carry("Torch");
            Assert.IsEmpty(CellRows(cell));
        }

        [TestCase("Torch")]
        [TestCase("FlintStriker")]
        public void ADisclosedSurfaceIgnitionChoiceDoesNotWorkAfterVisibilityIsLost(string blueprint)
        {
            var cell = OilCell();
            var tool = blueprint == "Torch" ? Carry(blueprint) : Striker();
            var row = CellRows(cell).Single();
            cell.IsVisible = false;

            Assert.False(Act(tool, row.Command));
            Assert.True(Zone.TileState.HasCoating(cell.X, cell.Y, Oil));
            Assert.False(Zone.TileState.HasResidue(cell.X, cell.Y, "embers"));
            Assert.AreEqual(0, Zone.TileState.Heat(cell.X, cell.Y));
            if (tool.GetPart<FlintStrikerPart>() is { } striker)
                Assert.AreEqual(20, striker.Strikes);
            else
                Assert.True(tool.GetPart<LightSourcePart>().Enabled);

            cell.IsVisible = true;
            Assert.True(Act(tool, CellRows(cell).Single().Command));
            Assert.False(Zone.TileState.HasCoating(cell.X, cell.Y, Oil));
            Assert.True(Zone.TileState.HasResidue(cell.X, cell.Y, "embers"));
            if (tool.GetPart<FlintStrikerPart>() is { } spentStriker)
                Assert.AreEqual(19, spentStriker.Strikes);
        }

        [TestCase("Torch")]
        [TestCase("FlintStriker")]
        public void LosingSightBeforeCommitKeepsTheSurfaceAndTheToolUnchanged(string blueprint)
        {
            var cell = OilCell();
            var tool = blueprint == "Torch" ? Carry(blueprint) : Striker();
            var row = CellRows(cell).Single();
            Actor.AddPart(new HideIgnitionTargetAfterAction(cell));

            Assert.False(Act(tool, row.Command));
            Assert.False(cell.IsVisible);
            Assert.True(Zone.TileState.HasCoating(cell.X, cell.Y, Oil));
            Assert.False(Zone.TileState.HasResidue(cell.X, cell.Y, "embers"));
            Assert.AreEqual(0, Zone.TileState.Heat(cell.X, cell.Y));
            if (tool.GetPart<FlintStrikerPart>() is { } striker)
                Assert.AreEqual(20, striker.Strikes);
            else
                Assert.True(tool.GetPart<LightSourcePart>().Enabled);
        }

        private sealed class HideIgnitionTargetAfterAction : Part
        {
            private readonly Cell _cell;
            internal HideIgnitionTargetAfterAction(Cell cell) => _cell = cell;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") _cell.IsVisible = false;
                return true;
            }
        }

        [Test] public void NoRowWithoutAMeansOfLightingOrWithoutAnythingToCatchOrOutOfReachOrUnderfoot_Counters()
        {
            var cell = OilCell(); Assert.IsEmpty(CellRows(cell), "no striker, no torch");
            Striker(); Assert.IsEmpty(CellRows(Zone.GetCell(12, 10)), "nothing there would catch"); Assert.IsEmpty(CellRows(OilCell(14, 10)), "three cells away");
            Assert.IsEmpty(CellRows(OilCell(10, 10)), "the cell you stand in is not lit from a menu");
        }

        [Test] public void AWetOrWornStrikerShowsADisabledRowThatSaysWhy()
        {
            var s = Striker(); Assert.True(s.ApplyEffect(new WetEffect(1f))); var row = CellRows(OilCell()).Single(); Assert.True(row.IsDisabled); StringAssert.Contains("wet", row.DisabledReason);
            s.RemoveEffect<WetEffect>(); s.GetPart<FlintStrikerPart>().Strikes = 0; StringAssert.Contains("worn", CellRows(Zone.GetCell(11, 10)).Single().DisabledReason);
        }

        [TestCase(true, true)] [TestCase(false, false)]
        public void AccessibleTorchAndFlintOpenOneIgnitionChoiceAndSpendOnlyTheChosenSource(bool held, bool chooseTorch)
        {
            var s = Striker(); var torch = Carry("Torch");
            if (held) Assert.True(InventorySystem.Equip(Actor, torch));
            Assert.True(torch.GetPart<LightSourcePart>().Enabled);
            var cell = OilCell();
            var rows = WorldInteractionSystem.GatherCellActions(WorldInteractionSystem.ResolveTarget(cell, Actor), cell, Actor);
            var group = rows.Single(action => action.Command == WorldInteractionSystem.ToolGroupPrefix + "ignite");
            Assert.IsNull(group.Via);
            Assert.False(rows.Any(action => action.Via == torch || action.Via == s));
            var picks = WorldInteractionSystem.BuildToolGroupActions(cell, Actor, "ignite");
            CollectionAssert.AreEquivalent(new[] { torch, s }, picks.Where(action => action.Via != null).Select(action => action.Via));
            var row = picks.Single(action => action.Via == (chooseTorch ? torch : s));
            Assert.True(InventorySystem.PerformAction(Actor, row.Via, row.Command, Zone), string.Join("|", MessageLog.GetRecent(2)));
            Assert.False(Zone.TileState.HasCoating(11, 10, Oil));
            Assert.AreEqual(chooseTorch ? 20 : 19, s.GetPart<FlintStrikerPart>().Strikes);
            Assert.True(torch.GetPart<LightSourcePart>().Enabled);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TwoMatchingTorchesAreSeparateChoicesForOneBush(bool carryMoss)
        {
            var bush = Place("Bush", 11, 10);
            var cell = Zone.GetEntityCell(bush);
            cell.IsVisible = cell.Explored = true;
            var first = Carry("Torch");
            Assert.True(InventorySystem.Equip(Actor, first), "Equip the first torch so equivalent torches stay separate.");
            var second = Carry("Torch");
            var moss = carryMoss ? Carry("FireMoss") : null;
            float before = first.GetPart<FuelPart>().FuelMass;
            var rows = WorldInteractionSystem.GatherCellActions(bush, cell, Actor);
            Assert.AreEqual(1, rows.Count(action => action.Command == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Ignite));
            Assert.False(rows.Any(action => action.Name == "TouchTorch"));
            var picks = WorldInteractionSystem.BuildToolGroupActions(cell, Actor, ToolGroups.Ignite, bush);
            Assert.AreEqual(carryMoss ? 3 : 2, picks.Where(action => action.Via != null).Select(action => action.Display).Distinct().Count());
            if (carryMoss) Assert.True(picks.Any(action => action.Via == moss));
            var chosen = picks.Single(action => action.Via == second);
            Assert.True(InventorySystem.PerformAction(Actor, second, chosen.Command, Zone));
            Assert.AreEqual(before, first.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(before - 1, second.GetPart<FuelPart>().FuelMass);
            Assert.NotNull(bush.GetEffect<BurningEffect>());
        }

        [Test]
        public void LooseTorchCanUseFireMossEvenWithFlintAvailable()
        {
            var target = Place("Torch", 11, 10);
            target.GetPart<LightSourcePart>().Enabled = false;
            target.GetPart<ThermalPart>().Temperature = 25;
            var cell = Zone.GetEntityCell(target);
            cell.IsVisible = cell.Explored = true;
            var striker = Striker();
            var moss = Carry("FireMoss");
            var rows = WorldInteractionSystem.GatherCellActions(target, cell, Actor);
            Assert.AreEqual(1, rows.Count(action => action.Command == WorldInteractionSystem.ToolGroupPrefix + ToolGroups.Ignite));
            Assert.False(rows.Any(action => action.Command == "LightTorch"));
            var picks = WorldInteractionSystem.BuildToolGroupActions(cell, Actor, ToolGroups.Ignite, target);
            var chosen = picks.Single(action => action.Command.StartsWith("KindleWithMoss|"));
            Assert.True(Act(target, chosen.Command));
            Assert.True(target.GetPart<LightSourcePart>().Enabled);
            Assert.AreEqual(20, striker.GetPart<FlintStrikerPart>().Strikes);
            Assert.False(Actor.GetPart<InventoryPart>().Objects.Contains(moss));
        }

        [Test]
        public void DroppingAChosenStrikerRefusesRelightRatherThanUsingTheTorch()
        {
            var hearth = Hearth();
            var cell = Zone.GetEntityCell(hearth);
            cell.IsVisible = cell.Explored = true;
            var striker = Striker();
            Carry("Torch");
            var picks = WorldInteractionSystem.BuildToolGroupActions(cell, Actor, ToolGroups.Ignite, hearth);
            var stale = picks.Single(action => action.Display.Contains("flint"));
            Assert.True(Actor.GetPart<InventoryPart>().RemoveObject(striker));
            Assert.True(Zone.AddEntity(striker, 10, 10));
            Assert.False(Act(hearth, stale.Command));
            Assert.AreEqual(25f, hearth.GetPart<ThermalPart>().Temperature);
            Assert.AreEqual(20, striker.GetPart<FlintStrikerPart>().Strikes);
            var remaining = WorldInteractionSystem.BuildToolGroupActions(cell, Actor, ToolGroups.Ignite, hearth);
            Assert.AreEqual(2, remaining.Count, "The torch and Back remain in the freshly opened chooser.");
            StringAssert.Contains("torch", remaining[0].Display);
        }

        [Test] public void AStaleOrForgedCellLightCommandIsRefusedAndCostsNothing()
        {
            var s = Striker(); var cell = OilCell(); var row = CellRows(cell).Single(); Zone.TileState.RemoveCoating(11, 10, Oil);
            Assert.False(InventorySystem.PerformAction(Actor, row.Via, row.Command, Zone), "the slick is gone"); Assert.AreEqual(20, s.GetPart<FlintStrikerPart>().Strikes);
        }

        // ── lighting a fire says what stops it ──

        [Test] public void AnOutFireWithNoFuelExplainsWhatCanFeedItBeforeRelighting()
        {
            var hearth = Hearth(0, 25);
            Striker();
            var row = Actions(hearth).Single(action => action.Name == "RelightCookingFire");
            Assert.True(row.IsDisabled);
            Assert.AreEqual("no_fuel", row.DisabledCode);
            Assert.That(row.DisabledReason.ToLowerInvariant(),
                Does.Contain("fuel").And.Contain("salvaged timber").And.Contain("dry knotflax chaff")
                    .And.Contain("lamp oil").And.Contain("pitchpod resin"));
        }

        [TestCase("FieldCampfire", 0f, 25f, true)]
        [TestCase("FieldCampfire", 0f, 150f, false)]
        [TestCase("FieldCampfire", 1f, 25f, false)]
        [TestCase("Campfire", 0f, 25f, false)]
        public void OnlyAColdEmptyFiniteFireAddsFuelAndPublicCookingToGroundExamine(string blueprint, float fuel, float heat, bool expected)
        {
            var fire = Place(blueprint, 11, 10);
            var cell = Zone.GetEntityCell(fire);
            cell.Explored = cell.IsVisible = true;
            fire.GetPart<FuelPart>().FuelMass = fuel;
            fire.GetPart<ThermalPart>().Temperature = heat;
            var document = ExamineDocumentBuilder.BuildWorld(fire, Zone, cell, Actor);
            var guide = document.Sections.SingleOrDefault(section => section.Heading == "Cooking");
            Assert.AreEqual(expected, guide != null);
            var quick = fire.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, cell, Actor);
            Assert.AreEqual(expected, quick.Contains("village campfire"));
            if (expected)
            {
                Assert.That(guide.Text, Does.Contain("salvaged timber").And.Contain("dry knotflax chaff")
                    .And.Contain("lamp oil").And.Contain("pitchpod resin").And.Contain("light the coals")
                    .And.Contain("look for another campfire in a village").And.Contain("If it offers Cook"));
                StringAssert.Contains(guide.Text, quick);
            }
            var meters = document.Sections.Single(section => section.Heading == "Fire").Text.Split('\n');
            CollectionAssert.AreEqual(meters, WorldActionMenuUI.BuildStatusLinesFor(fire, cell, Zone, Actor));
            var look = LookQueryService.BuildSnapshot(Actor, Zone, cell.X, cell.Y);
            Assert.False(look.DetailLines.Any(line => line.Contains("village campfire")));
            CollectionAssert.AreEqual(meters, look.DetailLines.Where(IsFireLine));
            cell.IsVisible = false;
            Assert.IsNull(ExamineDocumentBuilder.BuildWorld(fire, Zone, cell, Actor));
            StringAssert.DoesNotContain("village campfire", fire.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, cell, Actor));
        }

        [Test] public void EmptyCarriedHearthKeepsOnlyItsTwoFireReadouts()
        {
            var hearth = Carry("CampHearth");
            hearth.GetPart<FuelPart>().FuelMass = 0;
            hearth.GetPart<ThermalPart>().Temperature = 25;
            var document = ExamineDocumentBuilder.BuildInventory(hearth, Actor);
            CollectionAssert.AreEqual(new[] { "Fuel: 0 / 30", "Flame remaining: 0 turns" },
                document.Sections.SelectMany(section => section.Text.Split('\n')));
        }

        [Test] public void AnOutFireWithFuelButNoFlameShowsADisabledRelightRowThatSaysWhatToBring()
        {
            var h = Hearth(20, 25); var row = Actions(h).Single(a => a.Name == "RelightCookingFire"); Assert.True(row.IsDisabled); StringAssert.Contains("flame", row.DisabledReason.ToLowerInvariant());
        }

        [Test] public void APackedLitTorchRelightsFueledCoalsWithoutSpendingAFlintStrike()
        {
            var hearth = Hearth(20, 25);
            var torch = Carry("Torch");
            var striker = Striker();
            var row = Actions(hearth).Single(action => action.Name == "RelightCookingFire");
            Assert.False(row.IsDisabled);
            Assert.True(InventorySystem.PerformAction(Actor, hearth, row.Command, Zone));
            Assert.True(hearth.GetPart<ThermalPart>().IsAflame);
            Assert.AreEqual(20, hearth.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(20, striker.GetPart<FlintStrikerPart>().Strikes);
            Assert.AreSame(Actor, torch.GetPart<PhysicsPart>().InInventory);
            Assert.True(torch.GetPart<LightSourcePart>().Enabled);
        }

        [Test] public void AFireThatIsAlreadyBurningWellOffersNoRelightRowAtAll_Counter()
        {
            var h = Hearth(20, 450); Assert.False(Actions(h).Any(a => a.Name == "RelightCookingFire"));
        }
    }
}
