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
        [TestCase(false)]
        [TestCase(true)]
        public void FieldFireFromNewOrExistingCampLetsYouRestOnOneTimber(bool fromOlderSave)
        {
            var fire = Factory.CreateEntity("FieldCampfire");
            if (fromOlderSave)
            {
                if (fire.GetPart<HearthRestPart>() is { } rest) fire.RemovePart(rest);
                fire.IntProperties.Remove("FieldCampfireRestDefinitionSeen");
                using var stream = new MemoryStream();
                var writer = new SaveWriter(stream);
                writer.WriteEntityReference(fire); writer.WriteQueuedEntityBodies();
                stream.Position = 0;
                var reader = new SaveReader(stream, Factory);
                fire = reader.ReadEntityReference(); reader.ReadEntityBodies();
            }
            Assert.True(Zone.AddEntity(fire, 11, 10));
            Assert.True(Actions(fire).Single(action => action.Name == "HearthRest").IsDisabled);
            Carry("SalvagedTimber"); Assert.True(Act(fire, "FeedCookingFire"));
            fire.GetPart<ThermalPart>().Temperature = 450;
            Assert.False(Actions(fire).Single(action => action.Command == "RestAtHearth").IsDisabled);
            Actor.GetStat("Hitpoints").BaseValue = 1;
            Assert.True(Act(fire, "RestAtHearth"));
            Assert.AreEqual(Actor.GetStat("Hitpoints").Max, Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(60, Clock.TickCount);
            Assert.Zero(fire.GetPart<FuelPart>().FuelMass);
            Assert.False(fire.GetPart<LightSourcePart>().Enabled);
        }

        [TestCase("HealingTonic")]
        [TestCase("Antidote")]
        [TestCase("FrostTonic")]
        public void DrinkingEachDoseReturnsExactlyOneUsableEmptyFlask(string blueprint)
        {
            var tonic = Carry(blueprint);
            tonic.GetPart<StackerPart>().StackCount = 2;
            Assert.True(Act(tonic, "ApplyTonic"));
            Assert.AreEqual(1, Count(blueprint)); Assert.AreEqual(1, Count("TonicFlask"));
            Assert.True(Act(tonic, "ApplyTonic"));
            Assert.AreEqual(0, Count(blueprint)); Assert.AreEqual(2, Count("TonicFlask"));
            foreach (var flask in Pack.Objects.Where(item => item.BlueprintName == "TonicFlask"))
            {
                var vessel = flask.GetPart<LiquidVesselPart>();
                Assert.Zero(vessel.Volume); Assert.AreEqual(4, vessel.Capacity);
            }
            Assert.False(Act(tonic, "ApplyTonic")); Assert.AreEqual(2, Count("TonicFlask"));
        }

        [Test] public void RipeCropShowsBothDestinationsQuantitiesAndOverflow()
        {
            var ripe = Crop(stage: 2);
            var ground = Actions(ripe).Single(a => a.Command == "HarvestCultivatedCrop");
            var gather = Actions(ripe).Single(a => a.Command == "GatherCrop");
            StringAssert.Contains("ground", ground.Display); StringAssert.Contains("pack", gather.Display);
            foreach (var row in new[] { ground, gather })
            {
                StringAssert.Contains("2 × gladroot", row.Hint);
                StringAssert.Contains("1 × gladroot seed", row.Hint);
                StringAssert.Contains("Cut the plant", row.Hint);
            }
            StringAssert.Contains("stays here", gather.Hint);
        }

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
            Assert.AreEqual("build unlit campfire", row.Display);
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

        [Test]
        public void ClearFieldFireFromInteractPaysOnceAndTheOlderMenuCannotRemoveItsReplacement()
        {
            var ground = Place("Grass");
            var cell = Zone.GetEntityCell(ground);
            cell.Explored = cell.IsVisible = true;
            var host = new GameObject("clear fire input");
            try
            {
                var input = host.AddComponent<InputHandler>();
                input.PlayerEntity = Actor;
                input.CurrentZone = Zone;
                input.EntityFactory = Factory;
                input.TurnManager = Clock;
                Clock.AddEntity(Actor);
                Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
                var select = typeof(InputHandler).GetMethod("ExecuteWorldActionSelection",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                void Choose(Entity target, InventoryAction row)
                    => select.Invoke(input, new object[] { row, target, cell, false });
                var build = WorldMenuLayout.Target(ground, cell, Actor).Single(a => a.Command == "BuildCampfire");
                int start = Clock.TickCount;
                Choose(ground, build);
                var first = cell.Objects.Single(e => e.BlueprintName == "FieldCampfire");
                int built = Clock.TickCount;
                Assert.Greater(built, start);
                var clear = WorldMenuLayout.Target(first, cell, Actor).Single(a => a.Name == "ClearFieldFire");
                Choose(first, clear);
                Assert.AreEqual(built - start, Clock.TickCount - built);
                CollectionAssert.DoesNotContain(cell.Objects, first);
                Choose(ground, WorldMenuLayout.Target(ground, cell, Actor).Single(a => a.Command == "BuildCampfire"));
                var next = cell.Objects.Single(e => e.BlueprintName == "FieldCampfire");
                int rebuilt = Clock.TickCount;
                Choose(next, clear);
                Assert.AreEqual(rebuilt, Clock.TickCount);
                CollectionAssert.Contains(cell.Objects, next);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ClearFieldFireLeavesItsGroundAndOtherOccupantsAlone(bool afterReload)
        {
            var ice = Place("IceSheet");
            var cell = Zone.GetEntityCell(ice);
            cell.IsVisible = cell.Explored = true;
            var fire = Factory.CreateEntity("FieldCampfire");
            if (afterReload)
            {
                using var save = new MemoryStream();
                var writer = new SaveWriter(save);
                writer.WriteEntityReference(fire);
                writer.WriteQueuedEntityBodies();
                save.Position = 0;
                var reader = new SaveReader(save, Factory);
                fire = reader.ReadEntityReference();
                reader.ReadEntityBodies();
            }
            Assert.True(Zone.AddEntity(fire, 11, 10));
            var row = WorldMenuLayout.Target(fire, cell, Actor).Single(a => a.Name == "ClearFieldFire");
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            StringAssert.Contains("empty campfire", row.Display);
            var carried = Pack.Objects.ToArray();
            if (afterReload) Assert.True(Zone.MoveEntity(Actor, 11, 10));
            if (afterReload) Assert.False(Act(fire, row.Command), "The old offer was made from the next square.");
            row = WorldMenuLayout.Target(fire, cell, Actor).Single(a => a.Name == "ClearFieldFire");
            Assert.True(Act(fire, row.Command));
            Assert.IsNull(Zone.GetEntityCell(fire));
            Assert.AreSame(cell, Zone.GetEntityCell(ice));
            Assert.AreSame(Zone.GetCell(afterReload ? 11 : 10, 10), Zone.GetEntityCell(Actor));
            CollectionAssert.AreEqual(carried, Pack.Objects);
            StringAssert.Contains("clear away the empty campfire", MessageLog.GetLast());
            Assert.False(Act(fire, row.Command));
            if (!afterReload) Assert.True(WorldMenuLayout.Target(ice, cell, Actor).Any(a => a.Command == "BuildCampfire"));
        }

        public sealed class LastMinuteTimber : Part
        {
            public FuelPart Fuel;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") Fuel.FuelMass = 10;
                return true;
            }
        }

        [TestCase("fed")] [TestCase("warm")] [TestCase("hidden")] [TestCase("changed")]
        [TestCase("moved")] [TestCase("veto")] [TestCase("paid late")] [TestCase("burning")]
        [TestCase("frozen")] [TestCase("charged")] [TestCase("stored")]
        public void ClearFieldFireRequiresTheSameColdEmptyVisibleTarget(string reason)
        {
            var fire = Place("FieldCampfire");
            var site = Zone.GetEntityCell(fire);
            site.IsVisible = site.Explored = true;
            var row = CellMenu(11, 10).Single(a => a.Name == "ClearFieldFire");
            var fuel = fire.GetPart<FuelPart>();
            switch (reason)
            {
                case "fed": fuel.FuelMass = .5f; break;
                case "warm": fire.GetPart<ThermalPart>().Temperature = 100; break;
                case "hidden": fire.GetPart<RenderPart>().Visible = false; break;
                case "changed":
                    Assert.True(Zone.RemoveEntity(fire));
                    fire = Place("FieldCampfire");
                    break;
                case "moved":
                    Zone.GetCell(10, 11).IsVisible = Zone.GetCell(10, 11).Explored = true;
                    Assert.True(Zone.MoveEntity(fire, 10, 11)); break;
                case "veto": FailAfter(); break;
                case "paid late": Actor.AddPart(new LastMinuteTimber { Fuel = fuel }); break;
                case "burning": Assert.True(fire.ForceApplyEffect(new BurningEffect(), null, Zone)); break;
                case "frozen": Assert.True(fire.ForceApplyEffect(new FrozenEffect(), null, Zone)); break;
                case "charged":
                    // The ordinary fire is not a conductor. Even a conductive
                    // variant must keep its charge until it dissipates.
                    Assert.False(fire.ForceApplyEffect(new ElectrifiedEffect(), null, Zone));
                    fire.GetPart<MaterialPart>().MaterialTags.Add("Metal");
                    Assert.True(fire.ForceApplyEffect(new ElectrifiedEffect(), null, Zone)); break;
                case "stored": fire.AddPart(new ContainerPart()); break;
            }
            Assert.False(Act(fire, row.Command));
            Assert.NotNull(Zone.GetEntityCell(fire));
            Assert.AreEqual(1, Count("FieldCampfire"));
            if (reason == "paid late") Assert.AreEqual(10, fuel.FuelMass);
            if (reason != "changed" && reason != "moved" && reason != "veto")
                Assert.False(Actions(fire).Any(a => a.Name == "ClearFieldFire"));
            StringAssert.DoesNotContain("clear away the empty campfire", string.Join(" ", MessageLog.GetRecent(8)));
        }

        [TestCase("Campfire")] [TestCase("SpreadCookingCoals")] [TestCase("CampHearth")]
        public void ClearFieldFireNeverOffersToRemoveAPublicFireOrPortableHearth(string id)
        {
            var other = id == "CampHearth" ? Hearth(0, 25) : Place(id);
            var site = Zone.GetEntityCell(other);
            site.IsVisible = site.Explored = true;
            if (other.GetPart<FuelPart>() is { } fuel) fuel.FuelMass = 0;
            Assert.False(Actions(other).Any(a => a.Name == "ClearFieldFire"));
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

        [TestCase(0f)]
        [TestCase(200f)]
        public void AColdPermanentCookingSpotExplainsTheOfferOnBothLinesOfSight(float amount)
        {
            var camp = Place("Campfire", 11, 10);
            var cell = Zone.GetEntityCell(camp);
            cell.IsVisible = cell.Explored = true;
            camp.GetPart<FuelPart>().FuelMass = amount;
            camp.GetPart<ThermalPart>().Temperature = 25f;
            var expected = new[] { $"Fuel: {amount} / 200", "Flame remaining: 0 turns · Cooking needs no flame here." };
            CollectionAssert.AreEqual(expected, WorldActionMenuUI.BuildStatusLinesFor(camp, cell, Zone, Actor));
            CollectionAssert.AreEqual(expected, LookQueryService.BuildSnapshot(Actor, Zone, 11, 10).DetailLines.Where(IsFireLine));
            CollectionAssert.AreEqual(expected, ExamineDocumentBuilder.BuildWorld(camp, Zone, cell, Actor)
                .Sections.SelectMany(section => section.Text.Split('\n')).Where(line => line.Length > 0));
            var food = Carry("LakePerch");
            var choice = CellMenu(11, 10).Single(row => row.Name == "Cook");
            Assert.AreSame(food, choice.Via);
            Assert.True(ChooseRow(choice, 11, 10));
            Assert.AreEqual(1, Count("RoastedLakePerch"));
            Assert.AreEqual(amount, camp.GetPart<FuelPart>().FuelMass);
        }

        [TestCase("FieldCampfire")]
        [TestCase("SpreadCookingCoals")]
        [TestCase("CampHearth")]
        public void ColdFiniteFiresDoNotPromiseCooking(string id)
        {
            var camp = id == "CampHearth" ? Hearth() : Place(id, 11, 10);
            var cell = Zone.GetEntityCell(camp);
            cell.IsVisible = cell.Explored = true;
            camp.GetPart<ThermalPart>().Temperature = 25f;
            Carry("LakePerch");
            StringAssert.EndsWith("Flame remaining: 0 turns", CellStatusReadout.FuelLine(camp));
            Assert.False(CellMenu(11, 10).Any(row => row.Name == "Cook"));
        }

        [Test] public void CookingNoticeFollowsTheVisibleSiteAndItsCapability()
        {
            var camp = Place("Campfire", 11, 10);
            var cell = Zone.GetEntityCell(camp);
            cell.IsVisible = cell.Explored = true;
            camp.GetPart<ThermalPart>().Temperature = 25f;
            var fire = camp.GetPart<CampfirePart>();
            fire.FiniteCooking = true;
            StringAssert.EndsWith("0 turns", CellStatusReadout.FuelLine(camp));
            fire.FiniteCooking = false;
            StringAssert.Contains("Cooking needs no flame here.", CellStatusReadout.FuelLine(camp));
            cell.IsVisible = false;
            StringAssert.EndsWith("0 turns", CellStatusReadout.FuelLine(camp));
            cell.IsVisible = true;
            Zone.RemoveEntity(camp);
            StringAssert.EndsWith("0 turns", CellStatusReadout.FuelLine(camp));
        }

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

        [Test]
        public void SmolderingWarmsANeighborWithoutPromisingIgnition()
        {
            var hearth = Hearth(0, 80);
            var neighbor = new Entity { ID = "nearby" };
            var heat = new ThermalPart();
            neighbor.AddPart(heat);
            Assert.True(Zone.AddEntity(neighbor, 12, 10));
            float before = heat.Temperature;
            var effects = new StatusEffectsPart();
            hearth.AddPart(effects);
            var embers = new SmolderingEffect(4);
            Assert.True(effects.ForceApplyEffect(embers));
            var turn = GameEvent.New("BeginTakeAction");
            turn.SetParameter("Zone", (object)Zone);
            try { embers.OnTurnStart(hearth, turn); }
            finally { turn.Release(); }
            Assert.Greater(heat.Temperature, before);
            Assert.IsNull(hearth.GetEffect<BurningEffect>());
            StringAssert.Contains("heat to nearby cells for 4 turns", EffectDescriber.Describe(embers));
        }

        [TestCase(0f, "no fuel left")]
        [TestCase(1f, "burning through fuel")]
        public void AFireInTheFixtureDescribesTheActualFuelSupply(float supply, string wording)
        {
            var hearth = Hearth(supply, 450);
            var effects = new StatusEffectsPart();
            hearth.AddPart(effects);
            var flame = new BurningEffect(2f);
            Assert.True(effects.ForceApplyEffect(flame));
            StringAssert.Contains(wording, EffectDescriber.Describe(flame));
            StringAssert.Contains("Flame remaining: unavailable", CellStatusReadout.FuelLine(hearth));
            Assert.AreEqual(supply, hearth.GetPart<FuelPart>().FuelMass);
        }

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
                Does.Contain("fuel").And.Contain("salvaged timber").And.Contain("dry knotflax chaff"));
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
