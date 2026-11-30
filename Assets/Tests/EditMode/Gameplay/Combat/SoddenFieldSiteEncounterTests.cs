using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SoddenFieldSiteEncounterTests : FiftyWorldFixture
    {
        private const string PlanPickup = "PlanFieldPickup|";
        private const string ClearPickup = "ClearFieldPickup|";
        private const string DraftPrefix = "Field site draft";
        private EntityFactory previousCorpseFactory;
        private OverworldZoneManager manager;
        private Entity source, toad;
        private BrainPart brain;

        [SetUp]
        public void EnterNativeCauseway()
        {
            previousCorpseFactory = CorpsePart.Factory;
            CorpsePart.Factory = Factory;
            // FiftyWorldFixture restores the actual world when this test ends.
            var world = new Entity { ID = "sodden-field-site-test-world" };
            world.SetTag("WorldEntity");
            TurnManager.World = world;
            manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone("Overworld.19.7.0");
            Assert.That(Zone, Is.Not.Null);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            Assert.True(Zone.AddEntity(Actor, 14, 18));

            source = Zone.GetCell(13, 17).Objects.Single(item => item.BlueprintName == "MirePool");
            toad = Zone.GetCell(13, 19).Objects.Single(item => item.BlueprintName == "MawToad");
            brain = toad.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.Rng = new Random(65);
            brain.PersonalEnemies.Add(Actor);
        }

        [TearDown]
        public void RestoreCorpseFactory() => CorpsePart.Factory = previousCorpseFactory;

        [Test]
        public void MirePreviewUsesImmediateDryContactsAndTheAssignedFramesExactReach()
        {
            var (_, guard, site) = SetIntakeAndFrame();
            Zone.GetCell(10, 18).IsVisible = false;

            var west = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(west, Is.Not.Null);
            Assert.That(west.Incomplete, Is.False, "Ground beyond contact range cannot make the survey incomplete.");
            Assert.That(west.Contacts.Any(contact => contact.X == 13 && contact.Y == 17), Is.False,
                "The native pool north of the brace is wet.");
            var south = west.Contacts.Single(contact => contact.X == 13 && contact.Y == 19);
            Assert.That(south.Strength, Is.EqualTo(6), "The resident standing on dry ground leaves a potential contact.");
            Assert.That(Zone.GetEntityPosition(toad), Is.EqualTo((13, 19)));

            Assert.True(Zone.MoveEntity(guard, 15, 18));
            var east = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(east.Contacts.Single(contact => contact.X == south.X && contact.Y == south.Y).Strength,
                Is.Zero, "A frame two cells away cannot reach the south contact.");
        }

        [Test]
        public void ExtendedFramePreviewDoesNotInferCoverageThroughHiddenGround()
        {
            var (_, guard, site) = SetIntakeAndFrame();
            EnableExtendedReach(guard);
            Assert.True(Zone.MoveEntity(Actor, 15, 20));
            Assert.True(Zone.MoveEntity(guard, 15, 19));
            var between = Zone.GetCell(14, 19);
            Assert.That(PlacementCheck.Hazard(Zone, between), Is.False, "The Causeway route starts dry.");

            var open = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(open.Incomplete, Is.False);
            Assert.That(SouthStrength(open), Is.EqualTo(FieldSiteCoverage.RequiredStrength));

            var screen = Place("FrontierClothScreen", between.X, between.Y);
            var blocked = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(blocked.Incomplete, Is.False);
            Assert.That(SouthStrength(blocked), Is.Zero);

            between.IsVisible = false;
            var hiddenScreen = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(hiddenScreen.GroundOutOfSight, Is.True);
            Assert.That(hiddenScreen.FrameOutOfSight, Is.False);
            Assert.That(SouthStrength(hiddenScreen), Is.Zero);

            Assert.True(Zone.RemoveEntity(screen));
            var hiddenGap = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(hiddenGap.Incomplete, Is.True);
            Assert.That(hiddenGap.Contacts, Is.EqualTo(hiddenScreen.Contacts));
            Assert.That(hiddenGap.CoveredCount, Is.EqualTo(hiddenScreen.CoveredCount));

            static int SouthStrength(FieldSiteCoverage.Report report) =>
                report.Contacts.Single(contact => contact.X == 13 && contact.Y == 19).Strength;
        }

        [Test]
        public void MountedOutletPreviewsItsEffectsOnPickupAccessAndIntakeBiteCoverage()
        {
            Assert.True(Zone.MoveEntity(Actor, 13, 18));
            var intake = SetDown("CampPumpIntake", 14, 18);
            Assert.True(Zone.MoveEntity(Actor, 15, 19));
            var guard = SetDown("CampGuard", 14, 20);
            EnableExtendedReach(guard);
            var box = SetDown("CampBox", 16, 19);
            var menu = CellMenu(14, 18);
            Assert.True(ChooseRow(menu.Single(row => row.Name == "AssignFieldGuard"), 14, 18));
            Assert.True(ChooseRow(menu.Single(row => row.Name == "PlanFieldPickup"), 14, 18));
            Carry("HandPump");
            menu = CellMenu(14, 18);
            var south = menu.Single(row => row.Command.StartsWith("PumpLiquid|") && row.Display.EndsWith("south"));
            var west = menu.Single(row => row.Command.StartsWith("PumpLiquid|") && row.Display.EndsWith("west"));
            Assert.That(south.Hint, Does.Contain("Closes the west approach to your loading square."));
            Assert.That(south.Hint, Does.Contain("dry bite positions"));
            Assert.That(west.Hint, Does.Not.Contain("loading square"));
            Assert.That(PickupAccess(intake, Actor).Text, Does.Contain("West: open"));
            Assert.That(PoolUnits(14, 19), Is.Zero, "Reading a quote does not pump any mire.");

            Zone.TileState.WriteCoating(14, 19, "water", 6);
            Assert.That(PickupAccess(intake, Actor).Text, Does.Contain("West: open"));
            var outletHint = typeof(FieldPickupPlanPart).GetMethod("OutletAccessHint",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(outletHint.Invoke(null, new object[] { Actor, Zone, Zone.GetCell(14, 19) }),
                Is.EqualTo("Closes the west approach to your loading square."));
            Zone.TileState.RemoveCoating(14, 19, "water");

            Assert.True(ChooseRow(south, 14, 18));
            Assert.That(PoolUnits(14, 19), Is.EqualTo(20));
            Assert.That(PickupAccess(intake, Actor).Text, Does.Contain("West: blocked"));
            Assert.That(PickupAccess(intake, Actor).Text, Does.Contain("South: open"));
            Assert.That(intake.GetPart<FieldPickupPlanPart>().Storage, Is.SameAs(box));
            Assert.That(intake.GetPart<FieldSitePart>().Defense, Is.SameAs(guard));
            var report = FieldSiteCoverage.Survey(intake.GetPart<FieldSitePart>(), Zone);
            Assert.That(south.Hint, Does.Contain($"{report.CoveredCount} of {report.Contacts.Count(contact => contact.Known)} observed dry bite positions"));
        }

        [Test]
        public void ExtendedSouthernFrameForecastAndAssignmentCoverFiveNativeCausewayContacts()
        {
            Assert.True(Zone.MoveEntity(Actor, 13, 18));
            var intake = SetDown("CampPumpIntake", 14, 18);
            Assert.True(Zone.MoveEntity(Actor, 15, 19));
            var guard = SetDown("CampGuard", 14, 20);
            Assert.True(Zone.MoveEntity(Actor, 15, 18));
            Assert.True(Zone.MoveEntity(toad, 32, 18));
            EnableExtendedReach(guard);

            var assign = CellMenu(14, 18).Single(action => !action.IsDisabled
                && action.Command.StartsWith("AssignFieldGuard|", StringComparison.Ordinal));
            Assert.That(assign.Hint, Does.Contain("5/5 observed contacts"));
            Assert.That(intake.GetPart<FieldSitePart>(), Is.Null);
            Assert.True(ChooseRow(assign, 14, 18));
            var site = intake.GetPart<FieldSitePart>();
            Assert.That(site.Defense, Is.SameAs(guard));
            var report = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(report.Incomplete, Is.False);
            Assert.That(report.Contacts.Select(contact => contact.Direction), Is.EquivalentTo(new[]
            {
                "east", "southeast", "south", "southwest", "west"
            }));
            Assert.That(report.CoveredCount, Is.EqualTo(5));
            Assert.That(report.WeakestStrength, Is.EqualTo(FieldSiteCoverage.RequiredStrength));
        }

        [Test]
        public void FittingASparSpendsOneExactTimberAndKeepsTheSameGuardThroughContinue()
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            Assert.True(Zone.MoveEntity(Actor, 12, 20));
            Assert.That(CellMenu(12, 19).Single(row => row.Name == "FitFieldGuardSpar").IsDisabled, Is.True);
            var timber = Carry("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 2;
            var quote = SparRow();
            Assert.That(quote.Hint, Does.Contain("2 cells"));
            timber.GetPart<StackerPart>().StackCount++;
            Assert.False(ChooseRow(quote, 12, 19), "The menu did not quote this quantity.");
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(3));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Extended, Is.False);

            var current = SparRow();
            Assert.True(ChooseRow(current, 12, 19));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Extended, Is.True);
            Assert.That(site.Defense, Is.SameAs(guard));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.SameAs(intake));
            Assert.False(ChooseRow(current, 12, 19));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(CellMenu(12, 19).Any(row => row.Name == "FitFieldGuardSpar"), Is.False);

            using var bytes = new MemoryStream();
            GameSessionState.Capture("spar-test", "field-guard-spar", manager, Clock, Actor,
                world: TurnManager.World).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(bytes, Factory));
            var restoredGuard = restored.ZoneManager.ActiveZone.GetReadOnlyEntities().Single(item => item.ID == guard.ID);
            var restoredTimber = restored.Player.GetPart<InventoryPart>().Objects.Single(item => item.ID == timber.ID);
            Assert.That(restoredGuard.GetPart<FieldSiteDefensePart>().Extended, Is.True);
            Assert.That(restoredGuard.GetPart<FieldSiteDefensePart>().Site.ID, Is.EqualTo(intake.ID));
            Assert.That(restoredTimber.GetPart<StackerPart>().StackCount, Is.EqualTo(2));

            InventoryAction SparRow() => CellMenu(12, 19).Single(row => row.Name == "FitFieldGuardSpar" && !row.IsDisabled);
        }

        [Test]
        public void AChangedFramePlacementCancelsTheStagedFittingAndReturnsItsTimber()
        {
            var (_, guard, _) = SetIntakeAndFrame();
            Assert.True(Zone.MoveEntity(Actor, 12, 20));
            var timber = Carry("SalvagedTimber");
            var quote = CellMenu(12, 19).Single(row => row.Name == "FitFieldGuardSpar" && !row.IsDisabled);
            var kit = guard.GetPart<PackableFixturePart>();
            int serial = kit.PlacementSerial;
            var observer = new MoveSparPlacement { Kit = kit };
            Actor.AddPart(observer);

            Assert.False(ChooseRow(quote, 12, 19));
            Assert.That(kit.PlacementSerial, Is.EqualTo(serial + 1));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Extended, Is.False);
            Assert.That(Pack.Objects, Does.Contain(timber));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
        }

        [Test]
        public void ARelocatedTimberRemainderKeepsItsNewCustodyAndRecoversTheStagedUnit()
        {
            var (_, guard, _) = SetIntakeAndFrame();
            Assert.True(Zone.MoveEntity(Actor, 12, 20));
            var timber = Carry("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 2;
            var quote = CellMenu(12, 19).Single(row => row.Name == "FitFieldGuardSpar" && !row.IsDisabled);
            Actor.AddPart(new RelocateSparMaterial { Timber = timber, ActiveZone = Zone });

            Assert.False(ChooseRow(quote, 12, 19));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Extended, Is.False);
            Assert.That(Pack.Objects.Contains(timber), Is.False);
            Assert.That(timber.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.That(Zone.GetEntityPosition(timber), Is.EqualTo((12, 20)));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
        }

        [Test]
        public void ConcealedOccupantsAndHazardsCannotChangeVisibleMireContacts()
        {
            var (_, _, site) = SetIntakeAndFrame();
            var hidden = Zone.GetEntityCell(toad);
            hidden.IsVisible = false;
            var withToad = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(withToad.Incomplete, Is.True);
            Assert.That(withToad.Contacts.Any(contact => contact.X == hidden.X && contact.Y == hidden.Y), Is.False);

            Assert.True(Zone.MoveEntity(toad, 32, 18));
            var withoutToad = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(withoutToad.Contacts, Is.EqualTo(withToad.Contacts));
            Assert.That(withoutToad.WeakestStrength, Is.EqualTo(withToad.WeakestStrength));
            Assert.That(withoutToad.Incomplete, Is.True);

            Zone.TileState.AddCold(hidden.X, hidden.Y, 1);
            var withHazard = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(withHazard.Contacts, Is.EqualTo(withToad.Contacts));
            Assert.That(withHazard.WeakestStrength, Is.EqualTo(withToad.WeakestStrength));
            Assert.That(withHazard.Incomplete, Is.True);
        }

        [Test]
        public void AssignedMireFrameOutOfSightLeavesVisibleContactsWithUnknownCoverage()
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            Zone.GetEntityCell(guard).IsVisible = false;

            var report = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(report, Is.Not.Null);
            Assert.That(report.Incomplete, Is.True);
            Assert.That(report.Contacts.Any(contact => contact.X == 13 && contact.Y == 19), Is.True);
            Assert.That(report.WeakestStrength, Is.Null);

            var menu = new List<string>();
            var full = new List<string>();
            var cell = Zone.GetEntityCell(intake);
            StateReader.CollectMenuStatus(intake, Zone, cell, Actor, menu);
            StateReader.Collect(intake, true, Zone, cell, Actor, full);
            Assert.That(menu, Does.Contain("The guard frame is out of sight."));
            Assert.That(string.Join("\n", full), Does.Contain("guard frame is out of sight").And.Not.Contain("south 0/6"));
        }

        [Test]
        public void ConcealedMireSourceConditionsCannotChangeObservedContacts()
        {
            var (intake, _, site) = SetIntakeAndFrame();
            var hidden = Zone.GetEntityCell(source);
            hidden.IsVisible = false;
            var sound = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(sound, Is.Not.Null);
            Assert.That(sound.Incomplete, Is.True);
            Assert.That(sound.Contacts.Any(contact => contact.X == hidden.X && contact.Y == hidden.Y), Is.False);
            var context = new DescribeContext { Owner = intake, Cell = Zone.GetEntityCell(intake), Zone = Zone, Viewer = Actor, Full = true };
            var summary = site.DescribeState(context);
            Assert.That(summary, Does.Contain("Some ground is out of sight."));

            // Change the source's eligibility without replacing or moving any world objects.
            source.GetPart<DestructiblePart>().HP = 0;
            var damaged = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(damaged, Is.Not.Null);
            Assert.That(damaged.Contacts, Is.EqualTo(sound.Contacts));
            Assert.That(damaged.WeakestStrength, Is.EqualTo(sound.WeakestStrength));
            Assert.That(damaged.Incomplete, Is.EqualTo(sound.Incomplete));
            Assert.That(site.DescribeState(context), Is.EqualTo(summary));
        }

        [Test]
        public void MireReadersShareThePreviewBeforeAndAfterADrawWithoutChangingSiteState()
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            var cell = Zone.GetEntityCell(intake);
            var beforeDraw = FieldSiteCoverage.Survey(site, Zone);
            DrawMire(mounted: false);
            int tick = Clock.TickCount;
            int stock = source.GetPart<LiquidPoolPart>().Volume;
            int health = intake.GetPart<DestructiblePart>().HP;
            var claims = TurnManager.World.IntProperties.ToArray();
            var afterDraw = FieldSiteCoverage.Survey(site, Zone);
            Assert.That(afterDraw.Contacts, Is.EqualTo(beforeDraw.Contacts));
            Assert.That(afterDraw.WeakestStrength, Is.EqualTo(beforeDraw.WeakestStrength));

            var menu = new List<string>();
            var full = new List<string>();
            const string prefix = "Guard covers";
            StateReader.CollectMenuStatus(intake, Zone, cell, Actor, menu);
            StateReader.Collect(intake, true, Zone, cell, Actor, full);
            Assert.That(menu.Count(line => line.StartsWith(prefix, StringComparison.Ordinal)), Is.EqualTo(1));
            string summary = menu.Single(line => line.StartsWith(prefix, StringComparison.Ordinal));
            int covered = afterDraw.Contacts.Count(contact => contact.Strength == 6);
            Assert.That(summary, Does.Contain($"{covered} of {afterDraw.Contacts.Count} checked approaches"));
            Assert.That(summary, Does.Not.Contain("/6"));
            Assert.That(string.Join("\n", full), Does.Contain(summary).And.Contain("south 6/6"));
            var examine = ExamineDocumentBuilder.BuildWorld(intake, Zone, cell, Actor);
            Assert.That(examine.Sections.Single(section => section.Heading == "Current state").Text,
                Does.Contain(summary).And.Not.Contain("south 6/6"));
            var details = examine.Sections.Single(section => section.Heading == "Guard coverage");
            Assert.That(details.DetailsOnly, Is.True);
            Assert.That(details.Text, Does.Contain("south 6/6"));
            var publicExamine = ExamineDocumentBuilder.BuildWorld(intake, Zone, cell);
            Assert.That(publicExamine.Sections.Any(section => section.Heading == "Guard coverage"), Is.False);

            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(source.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(stock));
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(health));
            Assert.That(TurnManager.World.IntProperties, Is.EquivalentTo(claims));
            Assert.That(site.Defense, Is.SameAs(guard));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.AttackerID, Is.Null.Or.Empty);
            Assert.That(site.Attempted, Is.False);
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
        }

        [Test]
        public void UnassignedFrameRowPreviewsCoverageWithoutAssigning()
        {
            var (intake, guard) = PlaceIntakeAndFrame();
            int tick = Clock.TickCount;

            var row = CellMenu(13, 18).Single(action => !action.IsDisabled
                && action.Command.StartsWith("AssignFieldGuard|", StringComparison.Ordinal));
            Assert.That(row.Hint, Does.StartWith("Would cover"));

            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(intake.GetPart<FieldSitePart>(), Is.Null);
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.Null);
        }

        [Test]
        public void PickupDraftShowsItsRolesToTheOwnerAndClearsWithoutMovingAnything()
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            var box = SetDownPickupBox();
            var container = box.GetPart<ContainerPart>();
            var stock = Factory.CreateEntity("Dagger");
            Assert.True(container.AddItem(stock));
            var positions = new[] { intake, guard, box }.Select(Zone.GetEntityPosition).ToArray();
            var loading = Zone.GetEntityCell(Actor);
            var terrain = WorldInteractionSystem.ResolveTarget(loading, Actor);
            Assert.That(terrain, Is.Not.Null);
            int tick = Clock.TickCount;
            int volume = source.GetPart<LiquidPoolPart>().Volume;
            var claims = TurnManager.World.IntProperties.ToArray();

            var plan = PickupRows(PlanPickup).Single();
            Assert.That(plan.Time, Is.EqualTo(ActionTime.Free));
            Assert.That(PickupRows(PlanPickup).Single().Command, Is.EqualTo(plan.Command));
            Assert.That(DraftLines(intake, Actor, menu: false), Is.Empty);
            Assert.True(ChooseRow(plan, 13, 18));

            string menuDraft = DraftLines(intake, Actor, menu: true).Single();
            string examineDraft = DraftLines(intake, Actor, menu: false).Single();
            Assert.That(menuDraft.ToLowerInvariant(), Does.Contain("storage").And.Contain("loading"));
            Assert.That(examineDraft, Does.Contain(menuDraft));
            var otherViewer = Factory.CreateEntity("Player");
            foreach (bool menu in new[] { false, true })
            {
                Assert.That(DraftLines(intake, otherViewer, menu), Is.Empty);
                foreach (var unrelated in new[] { source, guard, box, terrain })
                    Assert.That(DraftLines(unrelated, Actor, menu), Is.Empty);
            }

            var clear = PickupRows(ClearPickup).Single();
            Assert.That(clear.Time, Is.EqualTo(ActionTime.Free));
            Assert.True(ChooseRow(clear, 13, 18));
            Assert.That(DraftLines(intake, Actor, menu: true), Is.Empty);
            Assert.That(DraftLines(intake, Actor, menu: false), Is.Empty);
            Assert.That(PickupRows(ClearPickup), Is.Empty);
            Assert.That(PickupRows(PlanPickup), Has.Length.EqualTo(1));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(new[] { intake, guard, box }.Select(Zone.GetEntityPosition), Is.EqualTo(positions));
            Assert.That(Zone.GetEntityCell(Actor), Is.SameAs(loading));
            Assert.That(container.Contents, Is.EqualTo(new[] { stock }));
            Assert.That(stock.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(source.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(volume));
            Assert.That(TurnManager.World.IntProperties, Is.EquivalentTo(claims));
            Assert.That(intake.GetPart<FieldSitePart>(), Is.SameAs(site));
            Assert.That(site.Defense, Is.SameAs(guard));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.SameAs(intake));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.Attempted, Is.False);
        }

        [Test]
        public void ColdCampStillCanRecordAndSurveyAnExactPickupWithoutEnrollingDefense()
        {
            var (still, box) = SetDownPeatWorksPickup();
            var guard = SetDown("CampGuard", 55, 7);
            var resident = Zone.GetReadOnlyEntities().Single(entity => entity.GetProperty(SoddenDistrictBuilder.RoleKey) == "toad");
            var residentCell = Zone.GetEntityCell(resident);
            var loading = Zone.GetEntityCell(Actor);
            var clay = Carry("FireClay");
            Assert.That(InventorySystem.ExecuteCommand(new PutInContainerCommand(box, clay), Actor, Zone).Success, Is.True);
            var positions = new[] { still, box, guard }.Select(Zone.GetEntityPosition).ToArray();
            var claims = TurnManager.World.IntProperties.ToArray();
            int tick = Clock.TickCount;

            Assert.That(AlchemyStillPart.IsNearStill(Actor, Zone), Is.True);
            Assert.That(PickupSurveyLines(still, Actor), Is.Empty);
            var quotes = PeatStillRows(PlanPickup);
            Assert.That(quotes, Has.Length.EqualTo(1), "A standing camp still can plan pickup without a lit fire.");
            Assert.That(quotes[0].Time, Is.EqualTo(ActionTime.Free));
            Assert.True(ChooseRow(quotes[0], 54, 5));

            var plan = still.GetPart<FieldPickupPlanPart>();
            Assert.That(plan, Is.Not.Null);
            Assert.That(plan.ParentEntity, Is.SameAs(still));
            Assert.That(plan.SiteOwner, Is.SameAs(Actor));
            Assert.That(plan.Storage, Is.SameAs(box));
            Assert.That(plan.MachineGround, Is.SameAs(Zone.GetEntityCell(still).Objects.Single(entity => entity.HasTag("Terrain"))));
            Assert.That(plan.StorageGround, Is.SameAs(Zone.GetEntityCell(box).Objects.Single(entity => entity.HasTag("Terrain"))));
            Assert.That(plan.LoadingGround, Is.SameAs(loading.Objects.Single(entity => entity.HasTag("Terrain"))));
            Assert.That((plan.LoadingX, plan.LoadingY), Is.EqualTo((loading.X, loading.Y)));
            Assert.That(DraftLines(still, Actor, menu: true).Single(), Does.Contain("storage").And.Contain("loading"));
            Assert.That(PickupSurveyLines(still, Actor).Single(), Does.Contain("loading approaches"));
            Assert.That(PickupAccess(still, Actor).DetailsOnly, Is.True);
            Assert.That(PickupAccess(still, Actor).Text, Does.Contain("West: blocked"), "The standing box occupies the west loading step.");

            Assert.That(PeatStillRows("AssignFieldGuard|"), Is.Empty);
            Assert.That(still.GetPart<FieldSitePart>(), Is.Null);
            Assert.That(box.GetPart<FieldSitePart>(), Is.Null);
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.Null);
            Assert.That(resident.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(Zone.GetEntityCell(resident), Is.SameAs(residentCell));
            Assert.That(TurnManager.World.IntProperties, Is.EquivalentTo(claims));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(new[] { still, box, guard }.Select(Zone.GetEntityPosition), Is.EqualTo(positions));
            Assert.That(Zone.GetEntityCell(Actor), Is.SameAs(loading));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
        }

        [Test]
        public void TakingUpAndHandingOverTheSameStillInvalidateItsPickupPlacement()
        {
            var (still, box) = SetDownPeatWorksPickup();
            var quotes = PeatStillRows(PlanPickup);
            Assert.That(quotes, Has.Length.EqualTo(1), "The owned still offers an ordinary pickup draft.");
            Assert.True(ChooseRow(quotes[0], 54, 5));
            var plan = still.GetPart<FieldPickupPlanPart>();
            var staleClear = PeatStillRows(ClearPickup).Single();
            var kit = still.GetPart<PackableFixturePart>();
            int placement = kit.PlacementSerial;

            Assert.True(ChooseRow(PeatStillRows("TakeUp|").Single(), 54, 5));
            Assert.That(Pack.Objects, Does.Contain(still));
            Assert.That(Actions(still).Any(row => row.Command.StartsWith(PlanPickup, StringComparison.Ordinal)), Is.False);
            Assert.False(Act(still, staleClear.Command));
            Assert.True(Act(still, Choice(still, "SetDown|", row => !row.IsDisabled && row.ActsOnCell(54, 5))));
            Assert.That(kit.PlacementSerial, Is.Not.EqualTo(placement));
            Assert.False(ChooseRow(staleClear, 54, 5));
            Assert.That(DraftLines(still, Actor, menu: true).Single(), Does.Contain("machine placement changed"));
            Assert.That(PickupSurveyLines(still, Actor), Is.Empty);

            Assert.True(ChooseRow(PeatStillRows(PlanPickup).Single(), 54, 5));
            Assert.That(still.GetPart<FieldPickupPlanPart>(), Is.Not.SameAs(plan));
            Assert.That(still.GetPart<FieldPickupPlanPart>().Storage, Is.SameAs(box));
            var clear = PeatStillRows(ClearPickup).Single();
            Assert.True(ChooseRow(PeatStillRows("HandOver|").Single(), 54, 5));
            Assert.That(AlchemyStillPart.IsNearStill(Actor, Zone), Is.True, "The handed-over still remains usable as a station.");
            Assert.That(PeatStillRows(PlanPickup), Is.Empty);
            Assert.That(PeatStillRows(ClearPickup), Is.Empty);
            Assert.That(PickupSurveyLines(still, Actor), Is.Empty);
            Assert.False(ChooseRow(clear, 54, 5));
            Assert.That(Zone.GetEntityPosition(box), Is.EqualTo((53, 6)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PickupSurveyShowsExactRolesAndNeverBorrowsTheIntakeGuard(bool assignedIntake)
        {
            var (intake, guard) = PlaceIntakeAndFrame();
            if (assignedIntake) ChooseIntakeAction("AssignFieldGuard|");
            var box = SetDownPickupBox();
            Assert.True(ChooseRow(PickupRows(PlanPickup).Single(), 13, 18));
            int tick = Clock.TickCount;
            var intakeCell = Zone.GetEntityCell(intake);
            var loading = Zone.GetEntityCell(Actor);
            var plan = intake.GetPart<FieldPickupPlanPart>();

            string summary = PickupSurveyLines(intake, Actor).Single();
            Assert.That(summary, Does.Contain("box guard 0/").IgnoreCase);
            Assert.That(summary, Does.Contain("loading approaches").IgnoreCase);
            Assert.That(DraftLines(intake, Actor, menu: true), Has.Length.EqualTo(1));
            var access = PickupAccess(intake, Actor);
            Assert.That(access.DetailsOnly, Is.True);
            foreach (string direction in new[] { "North", "East", "South", "West" })
                Assert.That(access.Text, Does.Match($"(?i)\\b{direction}:\\s*(open|blocked|out of sight)"));
            Assert.That(plan.Storage, Is.SameAs(box));
            Assert.That((plan.LoadingX, plan.LoadingY), Is.EqualTo((loading.X, loading.Y)));
            Assert.That(box.GetPart<FieldSitePart>(), Is.Null);
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.SameAs(assignedIntake ? intake : null));

            var other = Place("Player", 32, 18);
            Assert.That(PickupSurveyLines(intake, other), Is.Empty);
            Assert.That(ExamineDocumentBuilder.BuildWorld(intake, Zone, intakeCell, other).Sections
                .Any(section => section.Heading == "Pickup access"), Is.False);

            box.GetPart<PackableFixturePart>().PlacementSerial++;
            Assert.That(DraftLines(intake, Actor, menu: true).Single(), Does.Contain("storage placement changed"));
            Assert.That(PickupSurveyLines(intake, Actor), Is.Empty);
            Assert.That(ExamineDocumentBuilder.BuildWorld(intake, Zone, intakeCell, Actor).Sections
                .Any(section => section.Heading == "Pickup access"), Is.False);
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
        }

        [TestCase("screen")]
        [TestCase("brine")]
        public void PickupSurveyOnlyUsesVisibleObstructionsInTheRecordedLoadingApproaches(string obstruction)
        {
            var (intake, _) = PlaceIntakeAndFrame();
            var box = SetDownPickupBox();
            Assert.True(ChooseRow(PickupRows(PlanPickup).Single(), 13, 18));
            var loading = Zone.GetEntityCell(Actor);
            var plan = intake.GetPart<FieldPickupPlanPart>();
            var east = Zone.GetCell(loading.X + 1, loading.Y);
            bool useSouth = Zone.GetEntityCell(box) == east;
            var approach = useSouth ? Zone.GetCell(loading.X, loading.Y + 1) : east;
            string direction = useSouth ? "South" : "East";
            string draft = DraftLines(intake, Actor, menu: true).Single();
            int tick = Clock.TickCount;

            var open = PickupAccess(intake, Actor);
            Assert.That(open.Text, Does.Contain(direction + ": open").IgnoreCase);
            string openSummary = PickupSurveyLines(intake, Actor).Single();

            var barrier = obstruction == "screen" ? Place("FrontierClothScreen", approach.X, approach.Y)
                : Pool(4, "brine", approach.X, approach.Y);
            Assert.That(DraftLines(intake, Actor, menu: true).Single(), Is.EqualTo(draft));
            Assert.That(PickupAccess(intake, Actor).Text, Does.Contain(direction + ": blocked").IgnoreCase);
            Assert.That(PickupSurveyLines(intake, Actor).Single(), Is.Not.EqualTo(openSummary));

            if (obstruction == "screen")
            {
                var render = barrier.GetPart<RenderPart>();
                render.Visible = false;
                Assert.That(PickupSurveyLines(intake, Actor).Single(), Is.EqualTo(openSummary));
                Assert.That(PickupAccess(intake, Actor).Text, Is.EqualTo(open.Text));
                render.Visible = true;
            }

            approach.IsVisible = false;
            string hiddenDescription = PickupAccess(intake, Actor).Text;
            string hiddenSummary = PickupSurveyLines(intake, Actor).Single();
            Assert.That(hiddenDescription, Does.Contain(direction + ": out of sight").IgnoreCase);
            Assert.True(Zone.RemoveEntity(barrier));
            Assert.That(PickupAccess(intake, Actor).Text, Is.EqualTo(hiddenDescription));
            Assert.That(PickupSurveyLines(intake, Actor).Single(), Is.EqualTo(hiddenSummary));
            Assert.That(DraftLines(intake, Actor, menu: true).Single(), Is.EqualTo(draft));
            Assert.That(intake.GetPart<FieldPickupPlanPart>(), Is.SameAs(plan));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));

            var foreignPool = Factory.CreateEntity("PouredLiquidPool");
            foreignPool.GetPart<LiquidPoolPart>().Volume = 4;
            loading.Objects.Add(foreignPool);
            Assert.That(DraftLines(intake, Actor, menu: true).Single(), Is.EqualTo(draft));
            Assert.That(PickupAccess(intake, Actor).Text, Is.EqualTo(hiddenDescription));
            loading.Objects.Remove(foreignPool);
        }

        [Test]
        public void PickupSurveyRatesTheBoxFrameOnlyWhileItsOwnAssignmentIsInRange()
        {
            Assert.True(Zone.MoveEntity(Actor, 13, 18));
            var intake = SetDown("CampPumpIntake", 14, 18);
            Assert.True(Zone.MoveEntity(Actor, 15, 19));
            SetDown("CampGuard", 14, 20);
            var box = SetDown("CampBox", 16, 19);
            var boxCell = Zone.GetEntityCell(box);
            var plan = CellMenu(14, 18).Single(row => !row.IsDisabled && row.Command.StartsWith(PlanPickup, StringComparison.Ordinal));
            Assert.True(ChooseRow(plan, 14, 18));
            var loading = Zone.GetEntityCell(Actor);
            Assert.That(PickupSurveyLines(intake, Actor).Single(), Does.Contain("box guard 0/"));

            Assert.True(Zone.MoveEntity(Actor, 15, 20));
            var boxFrame = SetDown("CampGuard", 16, 21);
            Assert.True(Zone.MoveEntity(Actor, loading.X, loading.Y));
            var assign = CellMenu(boxCell.X, boxCell.Y).Single(row => !row.IsDisabled
                && row.Command.StartsWith("AssignFieldGuard|", StringComparison.Ordinal)
                && row.Command.Contains("|" + boxFrame.ID + "|"));
            Assert.True(ChooseRow(assign, boxCell.X, boxCell.Y));
            Assert.That(box.GetPart<FieldSitePart>().Defense, Is.SameAs(boxFrame));
            Assert.That(PickupSurveyLines(intake, Actor).Single(), Does.Match("box guard [1-8]/"));

            EnableExtendedReach(boxFrame);
            Assert.True(Zone.MoveEntity(boxFrame, boxCell.X + 3, boxCell.Y));
            var staleAssignment = box.GetPart<FieldSitePart>();
            Assert.That(staleAssignment.Defense, Is.SameAs(boxFrame), "The test retains a stale reciprocal reference.");
            Assert.That(FieldSiteCoverage.Survey(staleAssignment, Zone).CoveredCount, Is.Positive,
                "The long spar can physically reach a contact, so only the intake's assignment gate should exclude it.");
            Assert.That(PickupSurveyLines(intake, Actor).Single(), Does.Contain("box guard 0/"));
        }

        [Test]
        public void PickupSurveySharesPorterFootingOnLooseOilAndGrit()
        {
            var (intake, _) = PlaceIntakeAndFrame();
            var box = SetDownPickupBox();
            Assert.True(ChooseRow(PickupRows(PlanPickup).Single(), 13, 18));
            var loading = Zone.GetEntityCell(Actor);
            var east = Zone.GetCell(loading.X + 1, loading.Y);
            bool useSouth = Zone.GetEntityCell(box) == east;
            var approach = useSouth ? Zone.GetCell(loading.X, loading.Y + 1) : east;
            string direction = useSouth ? "South" : "East";
            Assert.That(PickupAccess(intake, Actor).Text, Does.Contain(direction + ": open"));
            Zone.TileState.WriteCoating(approach.X, approach.Y, "oil", 40);
            Assert.That(PickupAccess(intake, Actor).Text, Does.Contain(direction + ": blocked"));
            Zone.TileState.WriteResidue(approach.X, approach.Y, CombatUtilityActions.GritResidue, 12);
            Assert.That(PickupAccess(intake, Actor).Text, Does.Contain(direction + ": open"));
        }

        [Test]
        public void ReinstallingTheSameBoxOnTheSameCellInvalidatesQuotesAndRecordedMembership()
        {
            var (intake, _) = PlaceIntakeAndFrame();
            var box = SetDownPickupBox();
            var quotedBeforeReinstall = PickupRows(PlanPickup).Single();
            var (x, y) = Zone.GetEntityPosition(box);
            var kit = box.GetPart<PackableFixturePart>();
            int tick = Clock.TickCount;
            int placement = kit.PlacementSerial;

            ReinstallBox();
            Assert.That(kit.PlacementSerial, Is.Not.EqualTo(placement));
            Assert.False(ChooseRow(quotedBeforeReinstall, 13, 18));
            Assert.That(DraftLines(intake, Actor, menu: true), Is.Empty);
            Assert.True(ChooseRow(PickupRows(PlanPickup).Single(), 13, 18));
            var quotedClear = PickupRows(ClearPickup).Single();

            ReinstallBox();
            Assert.That(DraftLines(intake, Actor, menu: true).Single(), Does.Contain("storage placement changed"));
            Assert.That(DraftLines(intake, Actor, menu: false).Single(), Does.Contain("storage placement changed"));
            Assert.True(ChooseRow(PickupRows(PlanPickup).Single(), 13, 18));
            Assert.False(ChooseRow(quotedClear, 13, 18));
            Assert.That(DraftLines(intake, Actor, menu: true), Has.Length.EqualTo(1));
            Assert.That(intake.GetPart<FieldSitePart>(), Is.Null);
            Assert.That(box.GetPart<FieldSitePart>(), Is.Null);
            Assert.That(Clock.TickCount, Is.EqualTo(tick));

            void ReinstallBox()
            {
                Assert.True(Act(box, Choice(box, "TakeUp|")));
                Assert.True(Act(box, Choice(box, "SetDown|", row => !row.IsDisabled && row.ActsOnCell(x, y))));
                Assert.That(Zone.GetEntityPosition(box), Is.EqualTo((x, y)));
                Assert.That(kit.SetTick, Is.EqualTo(tick));
            }
        }

        [Test]
        public void PickupQuoteRequiresTheActorsLoadingCellToRemainVisibleAndDry()
        {
            var (intake, _) = PlaceIntakeAndFrame();
            var box = SetDownPickupBox();
            var boxPosition = Zone.GetEntityPosition(box);
            var loading = Zone.GetEntityCell(Actor);
            var quote = PickupRows(PlanPickup).Single();
            int tick = Clock.TickCount;

            loading.IsVisible = false;
            Assert.That(PickupRows(PlanPickup), Is.Empty);
            Assert.False(ChooseRow(quote, 13, 18));

            loading.IsVisible = true;
            Zone.TileState.WriteCoating(loading.X, loading.Y, "water", 4);
            Assert.That(PickupRows(PlanPickup), Is.Empty);
            Assert.False(ChooseRow(quote, 13, 18));

            Assert.That(DraftLines(intake, Actor, menu: true), Is.Empty);
            Assert.That(PickupRows(ClearPickup), Is.Empty);
            Assert.That(Zone.GetEntityPosition(box), Is.EqualTo(boxPosition));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
        }

        [Test]
        public void PickupRollsBackWhenAnObserverChangesTheStagedLoadingCoordinate()
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            var box = SetDownPickupBox();
            var boxCell = Zone.GetEntityCell(box);
            var loading = Zone.GetEntityCell(Actor);
            int tick = Clock.TickCount;
            var quote = PickupRows(PlanPickup).Single();
            var observer = new ChangeStagedPickupLoadingCell();
            Actor.AddPart(observer);

            Assert.False(ChooseRow(quote, 13, 18));

            Assert.That(observer.StagedPlan?.Storage, Is.SameAs(box));
            Assert.That(observer.StagedPlan.LoadingX, Is.EqualTo(loading.X + 1));
            Assert.That(intake.GetPart<FieldPickupPlanPart>(), Is.Null);
            Assert.That(DraftLines(intake, Actor, menu: true), Is.Empty);
            Assert.That(Zone.GetEntityCell(Actor), Is.SameAs(loading));
            Assert.That(Zone.GetEntityCell(box), Is.SameAs(boxCell));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(intake.GetPart<FieldSitePart>(), Is.SameAs(site));
            Assert.That(site.Defense, Is.SameAs(guard));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.SameAs(intake));

            Assert.True(Actor.RemovePart(observer));
            Assert.True(ChooseRow(quote, 13, 18));
            Assert.That(DraftLines(intake, Actor, menu: true), Has.Length.EqualTo(1));
        }

        [Test]
        public void PickupDraftRestoresItsExactBoxAndRecordedLoadingCellThroughContinue()
        {
            var (intake, guard, _) = SetIntakeAndFrame();
            var box = SetDownPickupBox();
            Assert.True(ChooseRow(PickupRows(PlanPickup).Single(), 13, 18));
            string before = DraftLines(intake, Actor, menu: true).Single();
            var (boxX, boxY) = Zone.GetEntityPosition(box);

            using var bytes = new MemoryStream();
            GameSessionState.Capture("draft-test", "field-pickup-draft", manager, Clock, Actor,
                world: TurnManager.World).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(bytes, Factory));
            Zone = restored.ZoneManager.ActiveZone;
            Actor = restored.Player;
            Clock = restored.TurnManager;
            SettlementRuntime.ActiveZone = Zone;
            TurnManager.World = restored.World;
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;

            var restoredIntake = Zone.GetReadOnlyEntities().Single(item => item.ID == intake.ID);
            var restoredGuard = Zone.GetReadOnlyEntities().Single(item => item.ID == guard.ID);
            var restoredBox = Zone.GetReadOnlyEntities().Single(item => item.ID == box.ID);
            Assert.That(restoredIntake, Is.Not.SameAs(intake));
            Assert.That(restoredBox, Is.Not.SameAs(box));
            Assert.That(Zone.GetEntityPosition(restoredBox), Is.EqualTo((boxX, boxY)));
            Assert.That(Zone.GetEntityPosition(Actor), Is.EqualTo((14, 18)));
            Assert.That(DraftLines(restoredIntake, Actor, menu: true).Single(), Is.EqualTo(before));
            Assert.That(DraftLines(restoredIntake, Actor, menu: false).Single(), Does.Contain(before));
            Assert.True(Zone.MoveEntity(Actor, 12, 18));
            Assert.That(DraftLines(restoredIntake, Actor, menu: true).Single(), Is.EqualTo(before));

            Assert.True(ChooseRow(PickupRows(ClearPickup).Single(), 13, 18));
            Assert.That(DraftLines(restoredIntake, Actor, menu: true), Is.Empty);
            Assert.That(restoredIntake.GetPart<FieldSitePart>().Defense, Is.SameAs(restoredGuard));
            Assert.That(Zone.GetEntityPosition(restoredBox), Is.EqualTo((boxX, boxY)));
        }

        [Test]
        public void CommittedGuardAssignmentWithNoDrawDoesNotReserveOrDamageTheIntake()
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            int initialHealth = intake.GetPart<DestructiblePart>().HP;

            BeginTurns(32, 18);
            NextTurn();

            Assert.That(site.Defense, Is.SameAs(guard));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.AttackerID, Is.Null.Or.Empty);
            Assert.That(site.Attempted, Is.False);
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(Zone.GetEntityPosition(toad), Is.EqualTo((13, 19)));
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));
            Assert.That(source.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(60));
        }

        [TestCase(false, 12)]
        [TestCase(true, 20)]
        public void NativeMireDrawReservesOnAnIdleTurnAndTheExactFrameInterceptsOnTheNextTurn(bool mounted, int drawn)
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            int initialHealth = intake.GetPart<DestructiblePart>().HP;
            DrawMire(mounted);

            Assert.That(source.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(60 - drawn));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.Attempted, Is.False);
            BeginTurns(32, 18);

            Assert.That(site.Attacker, Is.SameAs(toad));
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.SameAs(intake));
            Assert.That(site.Attempted, Is.False);
            Assert.That(Zone.GetEntityPosition(toad), Is.EqualTo((13, 19)));
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));

            NextTurn();

            Assert.That(site.Attempted, Is.True);
            Assert.That(site.Intercepted, Is.True);
            Assert.That(site.Attacker, Is.Null);
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(CombatSystem.IsDeathHandled(toad), Is.True);
            Assert.That(Clock.IsRegistered(toad), Is.False);
            var corpse = Zone.GetReadOnlyEntities().Single(item => item.BlueprintName == "CreatureCorpse"
                && item.GetProperty("SourceID") == toad.ID);
            Assert.That(Zone.GetEntityPosition(corpse), Is.EqualTo((13, 19)));
            Assert.That(corpse.GetProperty("KillerID"), Is.EqualTo(guard.ID));
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));
            Assert.That(source.GetPart<LiquidPoolPart>().Volume, Is.EqualTo(60 - drawn));
        }

        [TestCase(false, false, "open", true)]
        [TestCase(true, false, "open", true)]
        [TestCase(false, true, "open", false)]
        [TestCase(true, true, "open", true)]
        [TestCase(true, true, "screen", false)]
        [TestCase(true, true, "wet", false)]
        [TestCase(true, true, "hidden", true)]
        [TestCase(true, true, "hidden screen", false)]
        public void NativeMireInterceptionAtTwoCellsRequiresExtendedReachAndClearDryVisibleGround(
            bool extended, bool twoCells, string intermediate, bool intercepted)
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            if (extended) EnableExtendedReach(guard);
            if (twoCells) Assert.True(Zone.MoveEntity(guard, 15, 19));
            Assert.That(SpatialQuery.Distance(Zone, guard, toad), Is.EqualTo(twoCells ? 2 : 1));
            int health = intake.GetPart<DestructiblePart>().HP;
            DrawMire(mounted: false);
            BeginTurns(32, 18);
            Assert.That(site.Attacker, Is.SameAs(toad));

            var between = Zone.GetCell(14, 19);
            if (intermediate == "screen" || intermediate == "hidden screen") Place("FrontierClothScreen", between.X, between.Y);
            if (intermediate == "wet") Zone.TileState.WriteCoating(between.X, between.Y, "water", 4);
            if (intermediate.StartsWith("hidden", StringComparison.Ordinal)) between.IsVisible = false;
            NextTurn();

            Assert.That(site.Attempted, Is.True);
            Assert.That(site.Intercepted, Is.EqualTo(intercepted));
            Assert.That(CombatSystem.IsDeathHandled(toad), Is.EqualTo(intercepted));
            Assert.That(intake.GetPart<DestructiblePart>().HP, intercepted ? Is.EqualTo(health) : Is.LessThan(health));
            Assert.That(Zone.GetEntityPosition(guard), Is.EqualTo(twoCells ? (15, 19) : (12, 19)));
        }

        [Test]
        public void OrdinaryPlayerCombatPrecedesAReservationAfterTheNativeDraw()
        {
            var (intake, _, site) = SetIntakeAndFrame();
            int initialHealth = intake.GetPart<DestructiblePart>().HP;
            DrawMire(mounted: true);

            BeginTurns(13, 18);

            Assert.That(brain.Target, Is.SameAs(Actor));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.Attempted, Is.False);
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));
        }

        [Test]
        public void ReleasingAndReassigningTheFrameDoesNotRenewTheNativeReservation()
        {
            var (intake, guard, site) = SetIntakeAndFrame();
            int initialHealth = intake.GetPart<DestructiblePart>().HP;
            DrawMire(mounted: true);
            BeginTurns(32, 18);
            Assert.That(site.Attacker, Is.SameAs(toad));

            Assert.True(Zone.MoveEntity(Actor, 14, 18));
            ChooseIntakeAction("ReleaseFieldGuard|");
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.Defense, Is.Null);
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.Null);
            Assert.That(toad.GetPart<FieldSiteAttackerPart>()?.Site, Is.Null);
            ChooseIntakeAction("AssignFieldGuard|");
            Assert.That(site.Defense, Is.SameAs(guard));
            Assert.True(Zone.MoveEntity(Actor, 32, 18));
            NextTurn();
            NextTurn();

            Assert.That(intake.GetPart<FieldSitePart>(), Is.SameAs(site));
            Assert.That(site.Attacker, Is.Null);
            Assert.That(site.AttackerID, Is.EqualTo(toad.ID));
            Assert.That(site.Attempted, Is.False);
            Assert.That(CombatSystem.IsDeathHandled(toad), Is.False);
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(initialHealth));
        }

        [Test]
        public void SwappingAnIntakeFrameDoesNotCancelOrRearmThePendingLocalBite()
        {
            var (intake, oldFrame, site) = SetIntakeAndFrame();
            var spare = SetDown("CampGuard", 14, 19);
            DrawMire(mounted: true);
            BeginTurns(32, 18);
            Assert.That(site.Attacker, Is.SameAs(toad));
            var claims = TurnManager.World.IntProperties.ToArray();
            Assert.True(Zone.MoveEntity(Actor, 14, 18));

            ChooseIntakeAction("SwapFieldGuard|");
            Assert.That(site.Attacker, Is.SameAs(toad));
            Assert.That(toad.GetPart<FieldSiteAttackerPart>().Site, Is.SameAs(intake));
            Assert.That(site.Defense, Is.SameAs(spare));
            Assert.That(oldFrame.GetPart<FieldSiteDefensePart>().Site, Is.Null);
            Assert.That(TurnManager.World.IntProperties, Is.EquivalentTo(claims));
            Assert.True(Zone.MoveEntity(Actor, 32, 18));
            NextTurn();
            Assert.True(site.Intercepted);
            Assert.That(intake.GetPart<DestructiblePart>().HP, Is.EqualTo(12));
        }

        private (Entity Intake, Entity Guard, FieldSitePart Site) SetIntakeAndFrame()
        {
            var (intake, guard) = PlaceIntakeAndFrame();
            ChooseIntakeAction("AssignFieldGuard|");
            var site = intake.GetPart<FieldSitePart>();
            Assert.That(site?.Defense, Is.SameAs(guard));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.SameAs(intake));
            return (intake, guard, site);
        }

        // A baseline without the option still runs the behavioral test and fails the extended positive cases.
        private static void EnableExtendedReach(Entity guard) =>
            typeof(FieldSiteDefensePart).GetField("Extended")?.SetValue(guard.GetPart<FieldSiteDefensePart>(), true);

        private (Entity Intake, Entity Guard) PlaceIntakeAndFrame()
        {
            var intake = SetDown("CampPumpIntake", 13, 18);
            Assert.True(Zone.MoveEntity(Actor, 12, 20));
            var guard = SetDown("CampGuard", 12, 19);
            Assert.True(Zone.MoveEntity(Actor, 14, 18));
            return (intake, guard);
        }

        private void ChooseIntakeAction(string prefix)
        {
            var rows = CellMenu(13, 18).Where(action => !action.IsDisabled
                && action.Command.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
            Assert.That(rows, Has.Length.EqualTo(1), "Expected one intake action for " + prefix);
            Assert.True(ChooseRow(rows[0], 13, 18));
        }

        private Entity SetDownPickupBox()
        {
            var box = Carry("CampBox");
            var choices = Actions(box).Where(row => !row.IsDisabled
                && row.Command.StartsWith("SetDown|", StringComparison.Ordinal)).ToArray();
            var placement = choices.FirstOrDefault(row => row.ActsOnCell(15, 18) || row.ActsOnCell(15, 19)
                || row.ActsOnCell(14, 19) || row.ActsOnCell(15, 17) || row.ActsOnCell(14, 17));
            Assert.That(placement, Is.Not.Null, "Expected a legal box placement beside the Causeway loading cell.");
            Assert.True(Act(box, placement.Command));
            return box;
        }

        private InventoryAction[] PickupRows(string prefix) => CellMenu(13, 18).Where(row => !row.IsDisabled
            && row.Command.StartsWith(prefix, StringComparison.Ordinal)).ToArray();

        private (Entity Still, Entity Box) SetDownPeatWorksPickup()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(SoddenDistrictPlan.WorksZoneID);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            Assert.True(Zone.AddEntity(Actor, 54, 6));
            return (SetDown("CampStill", 54, 5), SetDown("CampBox", 53, 6));
        }

        private InventoryAction[] PeatStillRows(string prefix) => CellMenu(54, 5).Where(row => !row.IsDisabled
            && row.Command.StartsWith(prefix, StringComparison.Ordinal)).ToArray();

        private string[] DraftLines(Entity target, Entity viewer, bool menu)
        {
            var lines = new List<string>();
            var cell = Zone.GetEntityCell(target);
            if (menu) StateReader.CollectMenuStatus(target, Zone, cell, viewer, lines);
            else StateReader.Collect(target, true, Zone, cell, viewer, lines);
            return lines.Where(line => line.StartsWith(DraftPrefix, StringComparison.Ordinal)).ToArray();
        }

        private string[] PickupSurveyLines(Entity target, Entity viewer)
        {
            var lines = new List<string>();
            StateReader.CollectMenuStatus(target, Zone, Zone.GetEntityCell(target), viewer, lines);
            return lines.Where(line => line.StartsWith("Pickup survey", StringComparison.Ordinal)).ToArray();
        }

        private AnnouncementSection PickupAccess(Entity intake, Entity viewer)
        {
            var document = ExamineDocumentBuilder.BuildWorld(intake, Zone, Zone.GetEntityCell(intake), viewer);
            return document.Sections.Single(section => section.Heading == "Pickup access");
        }

        private Entity SetDown(string blueprint, int x, int y)
        {
            var fixture = Carry(blueprint);
            string command = Choice(fixture, "SetDown|", row => !row.IsDisabled && row.ActsOnCell(x, y));
            Assert.True(Act(fixture, command));
            Assert.That(Zone.GetEntityPosition(fixture), Is.EqualTo((x, y)));
            return fixture;
        }

        private void DrawMire(bool mounted)
        {
            if (mounted)
            {
                var pump = Carry("HandPump");
                string prefix = "PumpLiquid|" + source.ID + "|12|18|";
                var row = CellMenu(13, 18).Single(action => !action.IsDisabled
                    && action.Command.StartsWith(prefix, StringComparison.Ordinal));
                Assert.True(ChooseRow(row, 13, 18));
                Assert.That(PoolUnits(12, 18), Is.EqualTo(20));
                Assert.That(Pack.Objects, Does.Contain(pump));
            }
            else
            {
                var flask = Flask(0);
                Assert.True(Act(flask, Choice(flask, "FillLiquidVessel|" + Id(source) + "|")));
                Assert.That(Units(flask), Is.EqualTo(12));
            }
        }

        private void BeginTurns(int playerX, int playerY)
        {
            Assert.True(Zone.MoveEntity(Actor, playerX, playerY));
            Clock.AddEntity(toad);
            Clock.AddEntity(Actor);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
        }

        private void NextTurn()
        {
            Clock.EndTurn(Actor, Zone);
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));
        }

        private sealed class ChangeStagedPickupLoadingCell : Part
        {
            public FieldPickupPlanPart StagedPlan { get; private set; }

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command")?.StartsWith(PlanPickup, StringComparison.Ordinal) == true
                    && e.GetParameter<Entity>("Item")?.GetPart<FieldPickupPlanPart>() is { } plan)
                {
                    StagedPlan = plan;
                    plan.LoadingX++;
                }
                return true;
            }
        }

        private sealed class MoveSparPlacement : Part
        {
            internal PackableFixturePart Kit;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command")?.StartsWith("FitFieldGuardSpar|", StringComparison.Ordinal) == true)
                    Kit.PlacementSerial++;
                return true;
            }
        }

        private sealed class RelocateSparMaterial : Part
        {
            internal Entity Timber;
            internal Zone ActiveZone;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "AfterInventoryAction" || e.GetStringParameter("Command")?.StartsWith("FitFieldGuardSpar|", StringComparison.Ordinal) != true)
                    return true;
                var actor = ParentEntity;
                var at = ActiveZone.GetEntityCell(actor);
                Assert.True(actor.GetPart<InventoryPart>().RemoveObject(Timber));
                Assert.True(ActiveZone.AddEntity(Timber, at.X, at.Y));
                return true;
            }
        }
    }
}
