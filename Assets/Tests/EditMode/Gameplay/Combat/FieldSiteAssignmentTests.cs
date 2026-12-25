using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FieldSiteAssignmentTests : FiftyWorldFixture
    {
        const string GuardBlueprint = "CampGuard";
        const string Assign = "AssignFieldGuard|";
        const string Release = "ReleaseFieldGuard|";
        const string Swap = "SwapFieldGuard|";
        const string Make = "PrepareRecipe|make_camp_guard";
        const string MakeBox = "PrepareRecipe|make_camp_box";
        const string MakeChest = "PrepareRecipe|make_wooden_chest";
        OverworldZoneManager manager;
        Entity box;

        [SetUp]
        public void BuildVisibleCamp()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.2.5.0");
            manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            for (int x = 8; x <= 18; x++)
                for (int y = 7; y <= 13; y++)
                {
                    Place("TepuiStone", x, y);
                    var cell = Zone.GetCell(x, y);
                    cell.IsVisible = cell.Explored = true;
                }
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            box = SetDownEast("CampBox", 11);
            Stand(12);
        }

        [Test]
        public void BoxChoiceShowsTheSameReachBeforeCommitAndOnRelease()
        {
            var frame = SetDownEast(GuardBlueprint, 13);
            Carry("SalvagedTimber");
            var spar = CellMenu(13, 10).Single(row => row.Name == "FitFieldGuardSpar" && !row.IsDisabled);
            Assert.True(ChooseRow(spar, 13, 10));
            int tick = Clock.TickCount;
            var assign = EnabledRows(box, Assign).Single();
            Assert.That(assign.Hint, Does.Contain("5 of 8").And.Contain("squares").And.Not.Contain("contacts")
                .And.Not.Contain("through the box"));
            Assert.That(assign.BoxGuardReach.Contacts.Where(c => c.Strength >= FieldSiteCoverage.RequiredStrength)
                .Select(c => c.Direction), Is.EquivalentTo(new[] { "north", "northeast", "east", "southeast", "south" }));
            var middle = Zone.GetCell(12, 9);
            middle.IsVisible = false;
            var obscured = EnabledRows(box, Assign).Single();
            Assert.That(obscured.Hint, Does.Contain("3 of 6").And.Contain("out of sight"));
            Assert.False(obscured.BoxGuardReach.Contacts.Single(c => c.Direction == "north").Known);
            Assert.That(assign.BoxGuardReach.CoveredCount, Is.EqualTo(5));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            AssertUnassigned(box, frame);
            middle.IsVisible = true;
            Assert.True(ChooseRow(assign, 11, 10));
            AssertAssigned(box, frame);
            var release = EnabledRows(box, Release).Single();
            Assert.That(release.BoxGuardReach.CoveredCount, Is.EqualTo(5));
            Assert.That(release.Hint, Does.Contain("5").And.Contain("squares").And.Not.Contain("contacts"));
            Zone.GetEntityCell(frame).IsVisible = false;
            var unseen = EnabledRows(box, Release).Single();
            Assert.IsNull(unseen.BoxGuardReach);
            Assert.That(unseen.Hint, Does.Not.Contain("5"));
        }

        [Test]
        public void MovingTheSparBesideTheBoxDoesNotCoverEveryApproach()
        {
            Stand(10);
            var frame = Carry(GuardBlueprint);
            Assert.True(Act(frame, Choice(frame, "SetDown|", action => action.Display == "set down south")));
            Assert.That(Zone.GetEntityPosition(frame), Is.EqualTo((10, 11)));
            Assert.That(EnabledRows(box, Assign).Single().Hint, Does.Not.Contain("through the box"));
            Carry("SalvagedTimber");
            var fit = CellMenu(10, 11).Single(row => row.Name == "FitFieldGuardSpar" && !row.IsDisabled);
            Assert.True(ChooseRow(fit, 10, 11));
            var row = EnabledRows(box, Assign).Single();
            Assert.That(row.Hint, Does.Contain("4 of 8").And.Contain("own square").And.Contain("through the box"));
            Assert.That(row.BoxGuardReach.Contacts.Where(c => c.Strength >= FieldSiteCoverage.RequiredStrength)
                .Select(c => c.Direction), Is.EquivalentTo(new[] { "northwest", "west", "south", "southeast" }));
            AssertUnassigned(box, frame);
            Assert.True(ChooseRow(row, 11, 10));
            AssertAssigned(box, frame);
            Assert.That(EnabledRows(box, Release).Single().BoxGuardReach.CoveredCount, Is.EqualTo(4));
        }

        [Test]
        public void OrdinaryAssignmentPersistsAndReleaseClearsBothExactOwners()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            var response = guard.GetPart<FieldSiteDefensePart>();
            Assert.That(response, Is.Not.Null);
            Assert.That(response.Strength, Is.EqualTo(6));
            Assert.That(guard.GetPart<PhysicsPart>().Solid, Is.False);
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            AssertAssigned(box, guard);
            Assert.That(EnabledRows(box, Assign), Is.Empty);

            using var bytes = new MemoryStream();
            GameSessionState.Capture("guard-test", "guard-assignment", manager, Clock, Actor).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(bytes, Factory));
            var guardID = guard.ID;
            var boxID = box.ID;
            Zone = restored.ZoneManager.ActiveZone;
            Actor = restored.Player;
            Clock = restored.TurnManager;
            SettlementRuntime.ActiveZone = Zone;
            foreach (var at in new[] { 11, 12, 13 })
                Zone.GetCell(at, 10).IsVisible = Zone.GetCell(at, 10).Explored = true;
            var restoredBox = Zone.GetReadOnlyEntities().Single(owner => owner.ID == boxID);
            var restoredGuard = Zone.GetReadOnlyEntities().Single(owner => owner.ID == guardID);
            Assert.That(restoredBox, Is.Not.SameAs(box));
            Assert.That(restoredGuard, Is.Not.SameAs(guard));
            AssertAssigned(restoredBox, restoredGuard);
            Assert.True(ChooseRow(EnabledRows(restoredBox, Release).Single(), 11, 10));
            AssertUnassigned(restoredBox, restoredGuard);
            Assert.That(EnabledRows(restoredBox, Release), Is.Empty);
            Assert.That(EnabledRows(restoredBox, Assign), Has.Length.EqualTo(1));
        }

        [Test]
        public void SwitchesAnExactFrameWithoutResettingTheSiteAndSurvivesContinue()
        {
            var first = SetDownEast(GuardBlueprint, 13);
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            var spare = SetDownEast(GuardBlueprint, 9);
            Stand(12);
            var site = box.GetPart<FieldSitePart>();
            site.Attempted = site.Intercepted = true;
            site.AttackerID = "past-contact";
            var oldRelease = EnabledRows(box, Release).Single();
            var swap = EnabledRows(box, Swap).SingleOrDefault();
            Assert.NotNull(swap, "An installed spare can take over directly.");
            Assert.That(swap.Hint, Does.Contain("3 of 8 squares").And.Contain("SW, W, NW"));
            Assert.That(swap.BoxGuardReach.CoveredCount, Is.EqualTo(3));
            FailAfter();
            Assert.False(ChooseRow(swap, 11, 10));
            AssertAssigned(box, first);
            Assert.IsNull(spare.GetPart<FieldSiteDefensePart>().Site);
            Assert.True(Actor.RemovePart(Actor.GetPart<FiftyWorldThrowAfterPart>()));
            Assert.True(ChooseRow(swap, 11, 10));
            Assert.False(ChooseRow(swap, 11, 10));
            Assert.False(ChooseRow(oldRelease, 11, 10));
            AssertAssigned(box, spare);
            Assert.IsNull(first.GetPart<FieldSiteDefensePart>().Site);
            Assert.AreSame(site, box.GetPart<FieldSitePart>());
            Assert.That((site.Attempted, site.Intercepted, site.AttackerID), Is.EqualTo((true, true, "past-contact")));

            using var bytes = new MemoryStream();
            GameSessionState.Capture("switched-guard", "traveler", manager, Clock, Actor).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var saved = GameSessionState.Load(new SaveReader(bytes, Factory)).ZoneManager.ActiveZone;
            Entity Find(Entity original) => saved.GetReadOnlyEntities().Single(owner => owner.ID == original.ID);
            AssertAssigned(Find(box), Find(spare));
            Assert.IsNull(Find(first).GetPart<FieldSiteDefensePart>().Site);
            Assert.True(Find(box).GetPart<FieldSitePart>().Intercepted);
        }

        [Test]
        public void AGuardCanServeOnlyOneBoxEvenWithTwoPreviouslyValidChoices()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            var secondBox = SetDownEast("CampBox", 15);
            var secondQuote = EnabledRows(secondBox, Assign).Single();
            Stand(12);
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            Stand(14);
            Assert.That(EnabledRows(secondBox, Assign), Is.Empty);
            Assert.False(ChooseRow(secondQuote, 15, 10));
            AssertAssigned(box, guard);
            Assert.That(secondBox.GetPart<FieldSitePart>()?.Defense, Is.Null);
        }

        [Test]
        public void MovingTheExactGuardInvalidatesItsOldQuote()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            var quote = EnabledRows(box, Assign).Single();
            Assert.True(Zone.MoveEntity(guard, 14, 10));
            int tick = Clock.TickCount;

            Assert.False(ChooseRow(quote, 11, 10));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            AssertUnassigned(box, guard);
            Assert.That(Zone.GetEntityPosition(guard), Is.EqualTo((14, 10)));
        }

        [Test]
        public void TakingUpAndInstallingOnTheSameCellAtTheSameTickInvalidatesAnOldQuote()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            var quote = EnabledRows(box, Assign).Single();
            int tick = Clock.TickCount;
            Assert.True(Act(guard, Choice(guard, "TakeUp|")));
            Assert.True(Act(guard, Choice(guard, "SetDown|", row => row.Display.StartsWith("set down east", StringComparison.Ordinal))));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.False(ChooseRow(quote, 11, 10));
            AssertUnassigned(box, guard);
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            AssertAssigned(box, guard);
        }

        [Test]
        public void MovementDuringReleaseRefusesCommitWithoutRewindingTheMovement()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            var release = EnabledRows(box, Release).Single();
            int tick = Clock.TickCount;
            Actor.AddPart(new MoveDuringRelease { TestZone = Zone });
            Assert.False(ChooseRow(release, 11, 10));
            Assert.That(Zone.GetEntityPosition(Actor), Is.EqualTo((16, 10)));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            AssertAssigned(box, guard);
        }

        [Test]
        public void OldReleaseCannotUndoANewAssignmentOfTheSamePair()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            var oldRelease = EnabledRows(box, Release).Single();
            Assert.True(ChooseRow(oldRelease, 11, 10));
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            Assert.False(ChooseRow(oldRelease, 11, 10));
            AssertAssigned(box, guard);
        }

        [Test]
        public void DestroyingTheGuardLeavesTheExactBoxAndNoDetachedAssignment()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            DestructionSystem.Destroy(guard, Actor, Zone, "test");
            Assert.That(Zone.GetEntityCell(guard), Is.Null);
            Assert.That(Zone.GetEntityPosition(box), Is.EqualTo((11, 10)));
            AssertUnassigned(box, guard);
        }

        [Test]
        public void MoveWarnsOnBothSidesOfAnActualGuardAssignment()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            string MoveHint(Entity fixture) => WorldInteractionSystem.GatherActions(fixture, Actor)
                .Single(row => row.Name == "MoveFixture").Hint;
            Assert.That(MoveHint(box), Does.Not.Contain("guard assignment"));
            Assert.That(MoveHint(guard), Does.Not.Contain("guard assignment"));
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));

            Assert.That(MoveHint(box), Does.Contain("guard assignment"));
            Assert.That(MoveHint(guard), Does.Contain("guard assignment"));
            AssertAssigned(box, guard);
        }

        [Test]
        public void PackingTheCampPreviewsAndClearsItsExactGuardAssignment()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            InventoryAction PackRow() => WorldInteractionSystem.GatherActions(box, Actor)
                .Single(row => row.Name == "PackUpCamp");
            Assert.That(PackRow().Hint, Does.Not.Contain("guard assignment"));
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));

            var row = PackRow();
            Assert.That(row.Hint, Does.Contain("guard assignment"));
            Assert.True(ChooseRow(row, 11, 10));
            AssertUnassigned(box, guard);
            CollectionAssert.Contains(Pack.Objects, box);
            CollectionAssert.Contains(Pack.Objects, guard);
        }

        [Test]
        public void TakingUpTheAssignedGuardClearsBothLinksAndTheSameFrameCanBeReassigned()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            AssertAssigned(box, guard);

            Assert.True(Act(guard, Choice(guard, "TakeUp|")));
            AssertUnassigned(box, guard);
            Assert.That(Pack.Objects, Does.Contain(guard));
            Assert.That(EnabledRows(box, Release), Is.Empty);
            Assert.That(EnabledRows(box, Assign), Is.Empty);

            Assert.True(Act(guard, Choice(guard, "SetDown|", row => row.Display.StartsWith("set down east", StringComparison.Ordinal))));
            Assert.True(ChooseRow(EnabledRows(box, Assign).Single(), 11, 10));
            AssertAssigned(box, guard);
        }

        [Test]
        public void LateAssignmentObserverFailureRollsBackBothLinksAndSpendsNoTime()
        {
            var guard = SetDownEast(GuardBlueprint, 13);
            var quote = EnabledRows(box, Assign).Single();
            int tick = Clock.TickCount;
            FailAfter();

            Assert.False(ChooseRow(quote, 11, 10));
            AssertUnassigned(box, guard);
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(Zone.GetEntityPosition(guard), Is.EqualTo((13, 10)));
            Assert.That(EnabledRows(box, Release), Is.Empty);

            Assert.True(Actor.RemovePart(Actor.GetPart<FiftyWorldThrowAfterPart>()));
            Assert.True(ChooseRow(quote, 11, 10));
            AssertAssigned(box, guard);
        }

        [Test]
        public void AnInstalledLegacyBenchAndAnExactLooseGuardCannotBeEnrolled()
        {
            var bench = SetDownEast("CampBench", 13);
            bench.AddPart(new FieldSiteDefensePart { Strength = 6 });
            Assert.That(EnabledRows(box, Assign), Is.Empty);

            var looseGuard = Place(GuardBlueprint, 12, 9);
            Assert.That(looseGuard.GetPart<PhysicsPart>().Takeable, Is.True);
            Assert.That(EnabledRows(box, Assign), Is.Empty);
            AssertUnassigned(box, looseGuard);
            Assert.That(bench.GetPart<FieldSiteDefensePart>().Site, Is.Null);
        }

        [Test]
        public void OrdinaryPreparationConsumesExactlyThreeTimberForThePackedGuard()
        {
            var timber = Carry("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 2;
            Assert.That(Actions(timber).Any(row => row.Command == Make && !row.IsDisabled), Is.False);
            Assert.False(Act(timber, Make));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            timber.GetPart<StackerPart>().StackCount = 4;
            var recipe = Actions(timber).Single(row => row.Command == Make && !row.IsDisabled);
            Assert.True(Act(timber, recipe.Command));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            var guard = Pack.Objects.Single(owner => owner.BlueprintName == GuardBlueprint);
            Assert.That(guard.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
            Assert.That(guard.GetPart<PhysicsPart>().Takeable, Is.True);
            Assert.That(guard.GetPart<PhysicsPart>().Weight, Is.EqualTo(3));
            AssertUnassigned(box, guard);
        }

        [Test]
        public void OrdinaryPreparationMakesOneEmptyCampBoxFromFourTimber()
        {
            var timber = Carry("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 5;
            var recipe = Actions(timber).SingleOrDefault(row => row.Command == MakeBox && !row.IsDisabled);
            Assert.That(recipe, Is.Not.Null, "Sound salvaged timber offers the camp box in Recipes.");
            Assert.That(recipe.RecipeCategory, Is.EqualTo(PackRecipeCategory.Storage));
            Assert.True(Act(timber, recipe.Command));

            Assert.That(Pack.Objects, Does.Contain(timber));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            var crafted = Pack.Objects.Single(owner => owner.BlueprintName == "CampBox");
            Assert.That(crafted, Is.Not.SameAs(box));
            Assert.That(crafted.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
            Assert.That(crafted.GetPart<PhysicsPart>().Takeable, Is.True);
            Assert.That(crafted.GetPart<PhysicsPart>().Solid, Is.False);
            Assert.That(crafted.GetPart<PhysicsPart>().Weight, Is.EqualTo(12));
            Assert.That(crafted.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(crafted.GetPart<ContainerPart>().MaxItems, Is.EqualTo(12));
            Assert.That(crafted.HasPart<ContainerLoadPart>(), Is.True);
            Assert.That(crafted.HasPart<StackerPart>(), Is.False);
            Assert.That(crafted.HasPart<InstallationMarkerPart>(), Is.False);

            Assert.True(Act(crafted, Choice(crafted, "SetDown|", row => !row.IsDisabled && row.ActsOnCell(13, 10))));
            Assert.That(Zone.GetEntityPosition(crafted), Is.EqualTo((13, 10)));
            Assert.That(HeldFixtureActions.IsPlayerHeld(crafted), Is.True);
            Assert.That(crafted.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(Zone.GetEntityPosition(box), Is.EqualTo((11, 10)));
        }

        [Test]
        public void CampBoxPreparationLeavesTimberWhenShortHeavyOrCharred()
        {
            var timber = Carry("SalvagedTimber");
            var stack = timber.GetPart<StackerPart>();
            var packBefore = Pack.Objects.ToArray();
            int tick = Clock.TickCount;

            stack.StackCount = 3;
            Assert.That(Actions(timber).Any(row => row.Command == MakeBox && !row.IsDisabled), Is.False);
            Assert.False(Act(timber, MakeBox));
            Assert.That(stack.StackCount, Is.EqualTo(3));

            stack.StackCount = 4;
            Pack.MaxWeight = Pack.GetCarriedWeight() + 7;
            Assert.That(Actions(timber).Single(row => row.Name == "make_camp_box").DisabledCode, Is.EqualTo("over-capacity"));
            Assert.False(Act(timber, MakeBox), "An empty box weighs eight pounds more than its timber payment.");
            Assert.That(stack.StackCount, Is.EqualTo(4));
            Assert.That(Pack.Objects, Is.EqualTo(packBefore));

            Pack.MaxWeight = 200;
            timber.AddPart(new MaterialPart { MaterialID = "Wood", MaterialTagsRaw = "Wood,Flammable" });
            Assert.True(timber.ApplyEffect(new CharredEffect()));
            Assert.That(Actions(timber).Any(row => row.Command == MakeBox && !row.IsDisabled), Is.False);
            Assert.False(Act(timber, MakeBox));
            Assert.That(stack.StackCount, Is.EqualTo(4));
            Assert.That(Pack.Objects, Is.EqualTo(packBefore));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
        }

        [Test]
        public void CraftedWoodenChestCanBePlacedStockedAndTakenUpThroughContinue()
        {
            var original = Place("Chest", 16, 10);
            var timber = Carry("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 7;
            int before = Pack.GetCarriedWeight();
            Assert.That(Actions(timber).Single(row => row.Command == MakeChest).RecipeCategory,
                Is.EqualTo(PackRecipeCategory.Storage));
            Assert.True(Act(timber, MakeChest));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            var crafted = Pack.Objects.Single(item => item.BlueprintName == "BaseChest");
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(before + 14));
            var storage = crafted.GetPart<ContainerPart>();
            Assert.That(storage.MaxItems, Is.EqualTo(24));
            Assert.That(storage.Contents, Is.Empty);

            Assert.True(Act(crafted, Choice(crafted, "SetDown|", row => row.ActsOnCell(13, 10))));
            Assert.True(crafted.GetPart<PhysicsPart>().Solid);
            Assert.True(HeldFixtureActions.IsPlayerHeld(crafted));
            Assert.That(InventorySystem.GetDepositContainers(Actor, Zone), Does.Contain(crafted));
            Assert.True(InventorySystem.ExecuteCommand(new PutInContainerCommand(crafted, timber), Actor, Zone).Success);
            Assert.That(storage.Contents.Single(), Is.SameAs(timber));
            Assert.That(original.GetPart<ContainerPart>().MaxItems, Is.EqualTo(10));
            Assert.False(original.GetPart<PhysicsPart>().Takeable);

            using var bytes = new MemoryStream();
            GameSessionState.Capture("chest-test", "crafted-chest", manager, Clock, Actor).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(bytes, Factory));
            Zone = restored.ZoneManager.ActiveZone;
            Actor = restored.Player;
            SettlementRuntime.ActiveZone = Zone;
            Zone.GetCell(13, 10).IsVisible = Zone.GetCell(13, 10).Explored = true;
            var chest = Zone.GetReadOnlyEntities().Single(item => item.ID == crafted.ID);
            Assert.That(chest.GetPart<ContainerPart>().Contents.Single().ID, Is.EqualTo(timber.ID));
            Assert.True(HeldFixtureActions.IsPlayerHeld(chest));
            Pack.MaxWeight = Pack.GetCarriedWeight() + 20;
            Assert.False(Act(chest, "TakeUp|" + Uri.EscapeDataString(Zone.ZoneID) + "|" + chest.ID),
                "The loaded chest weighs 21 lb.");
            Pack.MaxWeight++;
            Assert.True(Act(chest, Choice(chest, "TakeUp|")));
            Assert.True(CarriedStorage.TryBrowse(Actor, chest, out var carried));
            Assert.That(carried.Contents.Single().ID, Is.EqualTo(timber.ID));
        }

        [Test]
        public void WoodenChestDoesNotSpendTimberWhenTheFinalPackWouldBeTooHeavy()
        {
            var timber = Carry("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 6;
            Pack.MaxWeight = Pack.GetCarriedWeight() + 13;
            Assert.That(Actions(timber).Single(row => row.Name == "make_wooden_chest").DisabledCode, Is.EqualTo("over-capacity"));
            Assert.False(Act(timber, MakeChest));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(6));
            Assert.That(Pack.Objects.Any(item => item.BlueprintName == "BaseChest"), Is.False);
        }

        void Stand(int x)
        {
            if (Zone.GetEntityPosition(Actor) != (x, 10)) Assert.True(Zone.MoveEntity(Actor, x, 10));
        }

        Entity SetDownEast(string blueprint, int x)
        {
            Stand(x - 1);
            var item = Carry(blueprint);
            Assert.True(Act(item, Choice(item, "SetDown|", row => row.Display.StartsWith("set down east", StringComparison.Ordinal))));
            Assert.That(Zone.GetEntityPosition(item), Is.EqualTo((x, 10)));
            Assert.True(HeldFixtureActions.IsPlayerHeld(item));
            return item;
        }

        InventoryAction[] EnabledRows(Entity target, string prefix)
        {
            var at = Zone.GetEntityCell(target);
            return CellMenu(at.X, at.Y).Where(row => !row.IsDisabled && row.Command.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
        }

        static void AssertAssigned(Entity target, Entity guard)
        {
            Assert.That(target.GetPart<FieldSitePart>()?.Defense, Is.SameAs(guard));
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.SameAs(target));
        }

        static void AssertUnassigned(Entity target, Entity guard)
        {
            Assert.That(target.GetPart<FieldSitePart>()?.Defense, Is.Null);
            Assert.That(guard.GetPart<FieldSiteDefensePart>().Site, Is.Null);
        }

        private sealed class MoveDuringRelease : Part
        {
            public Zone TestZone;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command").StartsWith(Release, StringComparison.Ordinal))
                    Assert.True(TestZone.MoveEntity(ParentEntity, 16, 10));
                return true;
            }
        }
    }
}
