using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Native-menu and movement contracts for a mundane, single-use cord snare.</summary>
    public sealed class CombatSupplySnareTests : FiftyWorldFixture
    {
        const string UnstakeAction = "UnstakeCordSnare";
        string Lay(Entity cord, int x = 11, int y = 10) => Choice(cord, "LayCordSnare|",
            a => a.Command.Split('|')[4] == x.ToString() && a.Command.Split('|')[5] == y.ToString());
        Entity Snare() => Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "KnotflaxSnare");
        static int Amount(Entity cord) => cord.GetPart<StackerPart>()?.StackCount ?? 1;
        static void Amount(Entity cord, int count)
        { if (!cord.HasPart<StackerPart>()) cord.AddPart(new StackerPart()); cord.GetPart<StackerPart>().StackCount = count; }

        [Test] public void OrdinaryCordMenuLaysOneVisibleNonharvestableSnareAndSpendsOneCoil()
        {
            var cord = Carry("KnotflaxCord"); Amount(cord, 3);
            Assert.True(Act(cord, Lay(cord))); Assert.AreEqual(2, Amount(cord));
            var snare = Snare(); Assert.AreEqual((11, 10), Zone.GetEntityPosition(snare));
            Assert.True(snare.GetPart<RenderPart>().Visible); Assert.False(snare.GetPart<PhysicsPart>().Solid);
            Assert.False(snare.GetPart<PhysicsPart>().Takeable); Assert.False(snare.HasPart<HarvestablePart>());
            Assert.False(Actions(snare).Any(a => a.Command == "Harvest"));
        }

        [TestCase(false)] [TestCase(true)]
        public void FirstCrossingRootsPlayerOrOtherCreatureButLeavesAttackAndSpellActionsAvailable(bool npc)
        {
            var cord = Carry("KnotflaxCord"); Assert.True(Act(cord, Lay(cord))); var snare = Snare();
            var mover = Actor;
            if (npc) { Zone.RemoveEntity(Actor); mover = Place("MarlbackScrabbler", 10, 10); }
            Assert.True(MovementSystem.TryMove(mover, Zone, 1, 0));
            var root = mover.GetEffect<RootedEffect>(); Assert.NotNull(root); Assert.AreEqual(2, root.Duration);
            Assert.False(root.AllowMovement(mover)); Assert.True(root.AllowAction(mover));
            Assert.False(MovementSystem.TryMove(mover, Zone, 1, 0));
            Assert.IsNull(Zone.GetEntityCell(snare)); Assert.False(Zone.GetReadOnlyEntities().Contains(snare));
            mover.RemoveEffect<RootedEffect>(); Assert.True(MovementSystem.TryMove(mover, Zone, 1, 0));
            Assert.True(MovementSystem.TryMove(mover, Zone, -1, 0)); Assert.IsNull(mover.GetEffect<RootedEffect>());
        }

        [Test] public void AnUnsnaredNeighborDoesNotRootTheSameCreature()
        {
            var cord = Carry("KnotflaxCord"); Assert.True(Act(cord, Lay(cord, 11, 11)));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0)); Assert.IsNull(Actor.GetEffect<RootedEffect>());
            Assert.NotNull(Snare());
        }

        [Test] public void AlliedFactionDoesNotMakeCordSafe()
        {
            var cord = Carry("KnotflaxCord"); Assert.True(Act(cord, Lay(cord))); Zone.RemoveEntity(Actor);
            var ally = Place("Player", 10, 10); Assert.True(MovementSystem.TryMove(ally, Zone, 1, 0));
            Assert.NotNull(ally.GetEffect<RootedEffect>());
        }

        [Test] public void AForcedLandingTriggersTheSnareWithoutExtendingAnExistingRoot()
        {
            var cord = Carry("KnotflaxCord"); Assert.True(Act(cord, Lay(cord)));
            var root = new RootedEffect(7); Assert.True(Actor.ApplyEffect(root));
            Assert.True(MovementSystem.ForceMoveTo(Actor, Zone, 11, 10));
            Assert.AreSame(root, Actor.GetEffect<RootedEffect>()); Assert.AreEqual(7, root.Duration);
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "KnotflaxSnare"));
        }

        [Test] public void MultiCellFarFootTriggersOnceWhenItsAnchorDoesNotEnterTheSnare()
        {
            var cord = Carry("KnotflaxCord"); Assert.True(Act(cord, Lay(cord, 11, 11)));
            Zone.RemoveEntity(Actor); Actor.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0;0,1;1,1" });
            Assert.True(Zone.AddEntity(Actor, 9, 10)); Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Actor)); Assert.AreEqual(2, Actor.GetEffect<RootedEffect>().Duration);
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "KnotflaxSnare"));
        }

        [Test] public void PropsDoNotSpendTheSnare()
        {
            var cord = Carry("KnotflaxCord"); Assert.True(Act(cord, Lay(cord))); var snare = Snare();
            var prop = Place("RawMeat", 12, 10); Assert.True(MovementSystem.ForceMoveTo(prop, Zone, 11, 10));
            Assert.NotNull(Zone.GetEntityCell(snare)); Assert.IsNull(prop.GetEffect<RootedEffect>());
        }

        [TestCase("StoneWall")] [TestCase("MarlbackScrabbler")] [TestCase("RawMeat")]
        public void OccupiedGroundIsNotOfferedAndLateOccupationRejectsWithoutPayment(string occupant)
        {
            var cord = Carry("KnotflaxCord"); var command = Lay(cord); Place(occupant, 11, 10);
            Assert.False(Actions(cord).Any(a => a.Command == command)); Assert.False(Act(cord, command));
            Assert.Contains(cord, Pack.Objects); Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "KnotflaxSnare"));
        }

        [Test] public void HereDuplicateSnareAndUnrelatedMaterialsAreNeverOffered()
        {
            var cord = Carry("KnotflaxCord"); Amount(cord, 3);
            Assert.False(Actions(cord).Any(a => a.Command.StartsWith("LayCordSnare|") && a.Command.Split('|')[4] == "10" && a.Command.Split('|')[5] == "10"));
            Assert.True(Act(cord, Lay(cord))); Assert.False(Actions(cord).Any(a => a.Command.StartsWith("LayCordSnare|") && a.Command.Split('|')[4] == "11" && a.Command.Split('|')[5] == "10"));
            Assert.False(Actions(Carry("FireClay")).Any(a => a.Command.StartsWith("LayCordSnare|")));
        }

        [TestCase("moved")] [TestCase("dropped")] [TestCase("quantity")]
        public void StaleMenuRefusesWithoutPlacementOrPayment(string change)
        {
            var cord = Carry("KnotflaxCord"); Amount(cord, 3); string command = Lay(cord);
            if (change == "moved") Assert.True(Zone.MoveEntity(Actor, 9, 10));
            else if (change == "dropped") { Assert.True(Pack.RemoveObject(cord)); Assert.True(Zone.AddEntity(cord, 10, 10)); }
            else Amount(cord, 2);
            Assert.False(Act(cord, command)); Assert.AreEqual(change == "quantity" ? 2 : 3, Amount(cord));
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "KnotflaxSnare"));
        }

        [Test] public void OuterInventoryFailureRestoresExactCordAndRemovesOnlyItsStagedSnare()
        {
            var cord = Carry("KnotflaxCord"); var command = Lay(cord); FailAfter();
            Assert.False(Act(cord, command)); Assert.Contains(cord, Pack.Objects);
            Assert.AreSame(Actor, cord.GetPart<PhysicsPart>().InInventory);
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "KnotflaxSnare"));
        }

        [Test]
        public void FailedPlacementRefundsOnlyThePaidCoilAfterAnObserverConsumesTheRemainingStack()
        {
            var original = Carry("KnotflaxCord");
            Amount(original, 2);
            Label(original);
            string originalId = original.ID;
            string recipes = original.GetPart<PreparationRecipePart>().RecipeIds;
            string quote = Lay(original);
            int remainingAtCallback = -1;
            bool consumed = false;
            Actor.AddPart(new AfterSnareActionProbe { Command = quote, Callback = () =>
            {
                remainingAtCallback = Amount(original);
                consumed = Pack.TryConsumeOne(original);
                throw new InvalidOperationException("Independent consumption followed by placement veto.");
            } });

            Assert.False(Act(original, quote));
            Assert.AreEqual(1, remainingAtCallback);
            Assert.True(consumed);
            Assert.False(Zone.GetReadOnlyEntities().Any(item => item.BlueprintName == "KnotflaxSnare"));
            Assert.IsNull(Zone.GetEntityCell(original));
            Assert.False(Pack.Contains(original));

            var returned = Pack.Objects.Concat(Zone.GetReadOnlyEntities()).Single(item => item.BlueprintName == "KnotflaxCord");
            Assert.AreNotEqual(originalId, returned.ID);
            Assert.AreEqual(1, Amount(returned));
            Assert.AreEqual(recipes, returned.GetPart<PreparationRecipePart>().RecipeIds);
            var mark = returned.GetPart<StorageLabelPart>();
            Assert.NotNull(mark);
            Assert.AreEqual(((int)StorageLabelMode.Text, 4, "Rescue cord"), (mark.Mode, mark.ColorIndex, mark.Text));
            var physics = returned.GetPart<PhysicsPart>();
            Assert.True(physics.Takeable);
            if (Pack.Contains(returned)) Assert.AreSame(Actor, physics.InInventory);
            else
            {
                Assert.IsNull(physics.InInventory);
                Assert.That(SpatialQuery.Distance(Zone, Actor, returned), Is.LessThanOrEqualTo(1));
            }
        }

        [Test] public void PlacedSnareAndOldSavedCordSurviveNativeEntitySerialization()
        {
            Carry("KnotflaxCord"); var saved = PartRoundTripHelper.RoundTripEntityViaTokenGraph(Actor);
            Zone.RemoveEntity(Actor); Actor = saved; Assert.True(Zone.AddEntity(Actor, 10, 10));
            var cord = Pack.Objects.Single(e => e.BlueprintName == "KnotflaxCord"); Assert.True(Act(cord, Lay(cord)));
            var snare = Snare(); var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(snare);
            Zone.RemoveEntity(snare); Assert.True(Zone.AddEntity(copy, 11, 10));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0)); Assert.NotNull(Actor.GetEffect<RootedEffect>());
            Assert.IsNull(Zone.GetEntityCell(copy));
        }

        [Test] public void TheCellsOwnMenuOffersToLayTheSnareThere_RunByTheCord()
        {
            Place("Grass", 11, 10); Assert.IsEmpty(CellMenu(11, 10).Where(a => a.Name == "LayCordSnare"), "no cord carried");
            var cord = Carry("KnotflaxCord"); Amount(cord, 3); var rows = CellMenu(11, 10).Where(a => a.Name == "LayCordSnare").ToArray(); Assert.AreEqual(1, rows.Length);
            Assert.AreSame(cord, rows[0].Via); Assert.AreEqual(Lay(cord), rows[0].Command); Assert.AreEqual(ActionTime.OneAction, rows[0].Time); Assert.IsEmpty(CellMenu(14, 10).Where(a => a.Name == "LayCordSnare"), "out of reach");
            Assert.True(ChooseRow(rows[0], 11, 10)); Assert.AreEqual(2, Amount(cord)); Assert.AreEqual((11, 10), Zone.GetEntityPosition(Snare()));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void AnUntriggeredSnareReturnsOnePaidCoilWithItsOwnLabelExactlyOnce(int originalCount)
        {
            var cord = Carry("KnotflaxCord");
            Amount(cord, originalCount);
            var paidLabel = Label(cord);
            string recipeIds = cord.GetPart<PreparationRecipePart>().RecipeIds;
            var snare = LayVisible(cord);
            if (originalCount > 1) paidLabel.Text = "Remaining supply";
            Assert.AreEqual(originalCount - 1, Count("KnotflaxCord"));

            var row = UnstakeRow();
            Assert.False(row.IsDisabled);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(ChooseRow(row, 11, 10));
            Assert.IsNull(Zone.GetEntityCell(snare));
            var recovered = Pack.Objects.Single(item => item.BlueprintName == "KnotflaxCord"
                && item.GetPart<StorageLabelPart>()?.Text == "Rescue cord");
            Assert.AreEqual(1, Amount(recovered));
            Assert.AreEqual(4, recovered.GetPart<StorageLabelPart>().ColorIndex);
            Assert.AreEqual(recipeIds, recovered.GetPart<PreparationRecipePart>().RecipeIds);
            Assert.AreSame(Actor, recovered.GetPart<PhysicsPart>().InInventory);
            if (originalCount == 1) Assert.AreSame(cord, recovered);
            else
            {
                Assert.AreNotSame(cord, recovered);
                Assert.AreNotEqual(cord.ID, recovered.ID);
                Assert.AreSame(paidLabel, cord.GetPart<StorageLabelPart>());
                Assert.AreEqual("Remaining supply", paidLabel.Text);
                Assert.AreEqual(originalCount - 1, Amount(cord));
            }
            Assert.False(Act(snare, row.Command));
            Assert.AreEqual(originalCount, Count("KnotflaxCord"));
        }

        [Test]
        public void AReloadedUntriggeredSnareReturnsItsSavedCoilIdentityAndLabel()
        {
            var cord = Carry("KnotflaxCord");
            Label(cord);
            var snare = LayVisible(cord);
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(snare, Factory);
            Assert.AreEqual(snare.ID, restored.ID);
            Assert.True(Zone.RemoveEntity(snare));
            Assert.True(Zone.AddEntity(restored, 11, 10));
            Assert.AreEqual(0, Count("KnotflaxCord"));

            Assert.True(ChooseRow(UnstakeRow(), 11, 10));
            var recovered = Pack.Objects.Single(item => item.BlueprintName == "KnotflaxCord");
            Assert.AreEqual(cord.ID, recovered.ID);
            Assert.AreEqual(1, Amount(recovered));
            Assert.AreEqual("Rescue cord", recovered.GetPart<StorageLabelPart>().Text);
            Assert.AreSame(Actor, recovered.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(Zone.GetEntityCell(restored));
        }

        [Test]
        public void AFullPackLeavesTheSnareArmedAndTheSameCoilRecoverableLater()
        {
            var cord = Carry("KnotflaxCord");
            var snare = LayVisible(cord);
            var old = UnstakeRow();
            Assert.False(old.IsDisabled);
            int initialWeight = Pack.GetCarriedWeight();
            Pack.MaxWeight = initialWeight;

            var refusal = UnstakeRow();
            Assert.That(refusal.Display + " " + refusal.Hint + " " + refusal.DisabledReason,
                Does.Match(@"(?i)\b(room|space|full|capacity|weight)\b"));
            Assert.False(ChooseRow(refusal, 11, 10));
            Assert.False(Act(snare, old.Command));
            Assert.AreEqual((11, 10), Zone.GetEntityPosition(snare));
            Assert.False(snare.GetPart<CordSnarePart>().Spent);
            Assert.AreEqual(0, Count("KnotflaxCord"));

            Pack.MaxWeight = initialWeight + 1;
            Assert.True(ChooseRow(UnstakeRow(), 11, 10));
            Assert.Contains(cord, Pack.Objects);
            Assert.AreEqual(1, Count("KnotflaxCord"));
            Assert.IsNull(Zone.GetEntityCell(snare));
        }

        [Test]
        public void APreRecoverySnareCanBeClearedWithoutMakingAReplacementCoil()
        {
            var snare = Place("KnotflaxSnare");
            RevealSnareCell();
            Pack.MaxWeight = Pack.GetCarriedWeight();
            var row = UnstakeRow();
            Assert.False(row.IsDisabled);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(ChooseRow(row, 11, 10));
            Assert.IsNull(Zone.GetEntityCell(snare));
            Assert.AreEqual(0, Count("KnotflaxCord"));
            Assert.False(Act(snare, row.Command));
        }

        [Test]
        public void TriggeringTheSnarePermanentlySpendsItsCoilAndInvalidatesAnUnstakeQuote()
        {
            var snare = LayVisible(Carry("KnotflaxCord"));
            var row = UnstakeRow();
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.NotNull(Actor.GetEffect<RootedEffect>());
            Assert.True(snare.GetPart<CordSnarePart>().Spent);
            Assert.IsNull(Zone.GetEntityCell(snare));
            Assert.False(Act(snare, row.Command));
            Assert.False(CellMenu(11, 10).Any(action => action.Name == UnstakeAction));
            Assert.AreEqual(0, Count("KnotflaxCord"));
        }

        [Test]
        public void AnOuterActionVetoLeavesTheExactSnareAndItsPaidCoilAvailableToUnstake()
        {
            var cord = Carry("KnotflaxCord");
            var snare = LayVisible(cord);
            var row = UnstakeRow();
            FailAfter();
            Assert.False(ChooseRow(row, 11, 10));
            Assert.AreSame(snare, Snare());
            Assert.AreEqual((11, 10), Zone.GetEntityPosition(snare));
            Assert.False(snare.GetPart<CordSnarePart>().Spent);
            Assert.AreEqual(0, Count("KnotflaxCord"));

            Assert.True(Actor.RemovePart(Actor.GetPart<FiftyWorldThrowAfterPart>()));
            Assert.True(ChooseRow(UnstakeRow(), 11, 10));
            Assert.Contains(cord, Pack.Objects);
            Assert.AreEqual(1, Count("KnotflaxCord"));
            Assert.IsNull(Zone.GetEntityCell(snare));
        }

        [Test]
        public void AnIndependentCrossingDuringUnstakeStaysCommittedWithoutReturningTheCoil()
        {
            var snare = LayVisible(Carry("KnotflaxCord"));
            var mover = Place("MarlbackScrabbler", 12, 10);
            var row = UnstakeRow();
            bool crossed = false;
            Actor.AddPart(new AfterSnareActionProbe { Command = row.Command,
                Callback = () => crossed = MovementSystem.TryMove(mover, Zone, -1, 0) });

            Assert.False(ChooseRow(row, 11, 10));
            Assert.True(crossed, "the outer action's observer carries out an actual world move");
            Assert.AreEqual((11, 10), Zone.GetEntityPosition(mover));
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Actor));
            Assert.AreEqual(2, mover.GetEffect<RootedEffect>()?.Duration);
            Assert.True(snare.GetPart<CordSnarePart>().Spent);
            Assert.IsNull(Zone.GetEntityCell(snare));
            Assert.AreEqual(0, Count("KnotflaxCord"));
            Assert.False(Act(snare, row.Command));
        }

        [Test]
        public void RepeatedLayAndUnstakeMergesAnUnchangedCoilIntoItsOriginalStack()
        {
            var cord = Carry("KnotflaxCord");
            Amount(cord, 3);
            Pack.MaxWeight = Pack.GetCarriedWeight();
            int originalWeight = Pack.GetCarriedWeight();
            for (int i = 0; i < 2; i++)
            {
                var snare = LayVisible(cord);
                Assert.AreEqual(2, Amount(cord));
                var row = UnstakeRow();
                Assert.True(ChooseRow(row, 11, 10));

                Assert.AreSame(cord, Pack.Objects.Single(item => item.BlueprintName == "KnotflaxCord"));
                Assert.AreEqual(3, Amount(cord));
                Assert.AreEqual(originalWeight, Pack.GetCarriedWeight());
                Assert.IsNull(Zone.GetEntityCell(snare));
                Assert.False(Act(snare, row.Command));
            }
        }

        [Test]
        public void DifferentlyWeightedRecipeStockWithTheSameNameAndLabelStaysSeparateOnRecovery()
        {
            var cord = Carry("KnotflaxCord");
            Label(cord);
            string originalRecipes = cord.GetPart<PreparationRecipePart>().RecipeIds;
            var snare = LayVisible(cord);
            var other = Carry("KnotflaxCord");
            Label(other);
            other.GetPart<PreparationRecipePart>().RecipeIds = "bandage";
            other.GetPart<PhysicsPart>().Weight = 3;
            Assert.AreEqual(cord.GetDisplayName(), other.GetDisplayName());
            Assert.AreEqual(1, HandlingService.GetWeight(cord));
            Assert.AreEqual(3, HandlingService.GetWeight(other));
            Pack.MaxWeight = Pack.GetCarriedWeight() + 1;

            Assert.True(ChooseRow(UnstakeRow(), 11, 10));
            CollectionAssert.AreEquivalent(new[] { cord, other }, Pack.Objects.Where(item => item.BlueprintName == "KnotflaxCord"));
            Assert.AreEqual((1, 3), (HandlingService.GetWeight(cord), HandlingService.GetWeight(other)));
            Assert.AreEqual((1, 1), (Amount(cord), Amount(other)));
            Assert.AreEqual(originalRecipes, cord.GetPart<PreparationRecipePart>().RecipeIds);
            Assert.AreEqual("bandage", other.GetPart<PreparationRecipePart>().RecipeIds);
            Assert.AreEqual(Pack.MaxWeight, Pack.GetCarriedWeight());
            Assert.IsNull(Zone.GetEntityCell(snare));
        }

        private sealed class AfterSnareActionProbe : Part
        {
            public string Command;
            public Action Callback;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command") == Command) Callback();
                return true;
            }
        }

        private Entity LayVisible(Entity cord)
        {
            RevealSnareCell();
            Assert.True(Act(cord, Lay(cord)));
            return Snare();
        }

        private void RevealSnareCell()
        {
            foreach (var cell in new[] { Zone.GetCell(10, 10), Zone.GetCell(11, 10) })
                cell.IsVisible = cell.Explored = true;
        }

        private InventoryAction UnstakeRow()
        {
            var row = CellMenu(11, 10).SingleOrDefault(action => action.Name == UnstakeAction);
            Assert.NotNull(row, "an adjacent visible snare needs its normal unstake action");
            return row;
        }

        private static StorageLabelPart Label(Entity cord)
        {
            var part = new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 4, Text = "Rescue cord" };
            cord.AddPart(part);
            return part;
        }
    }
}
