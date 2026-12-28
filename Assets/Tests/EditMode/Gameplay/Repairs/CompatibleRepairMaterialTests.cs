using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CompatibleRepairMaterialTests : FiftyWorldFixture
    {
        const string Prepared = "PreparedLiningClay";
        const string Timber = "SalvagedTimber";
        const string FieldHaft = "FieldHaftComponent";
        const string Offcut = "CuredLeatherOffcut";
        const string Binding = "LeatherBindingComponent";

        [TestCase("RepairRopeWell", "KnotflaxCord", 1)]
        [TestCase("RepairWoodenGate", Timber, 2)]
        public void ExactStructuralRepairsQuoteTheCarriedBillAndRecheckOnSelection(string blueprint, string material, int needed)
        {
            var fixture = Place(blueprint);
            var cell = Zone.GetEntityCell(fixture);
            cell.IsVisible = cell.Explored = true;
            InventoryAction Quote() => CellMenu(cell.X, cell.Y).Single(row => row.Name == "Repair");
            var empty = Quote();
            Assert.True(empty.IsDisabled);
            Assert.That(empty.DisabledReason, Does.Contain($"0 of {needed}"));
            Assert.False(ChooseRow(empty, cell.X, cell.Y));
            var supply = Carry(material);
            if (needed > 1)
            {
                var partial = Quote();
                Assert.True(partial.IsDisabled);
                Assert.That(partial.DisabledReason, Does.Contain($"1 of {needed}"));
            }
            supply.GetPart<StackerPart>().StackCount = needed;
            var ready = Quote();
            Assert.False(ready.IsDisabled);
            Assert.That(ready.Hint, Does.Contain($"{needed} of {needed}"));
            Assert.True(Pack.RemoveObject(supply));
            Assert.False(ChooseRow(ready, cell.X, cell.Y));
            Assert.That(MessageLog.GetAllEntries().Last().Text, Does.Contain($"0 of {needed}"));
            Assert.False(fixture.GetPart<RepairablePart>().Repaired);
        }

        [Test] public void ABookedCordCannotHideTheUsableCoilForAStructuralRepair()
        {
            var well = Place("RepairRopeWell");
            var cell = Zone.GetEntityCell(well);
            cell.IsVisible = cell.Explored = true;
            var reserved = Carry("KnotflaxCord");
            reserved.AddPart(new LocalPorterReservationPart { Ledger = Actor, OrderID = "booked" });
            Assert.True(CellMenu(cell.X, cell.Y).Single(row => row.Name == "Repair").IsDisabled);
            var loose = Carry("KnotflaxCord");
            var offer = CellMenu(cell.X, cell.Y).Single(row => row.Name == "Repair");
            Assert.False(offer.IsDisabled);
            Assert.True(ChooseRow(offer, cell.X, cell.Y));
            Assert.True(Pack.Objects.Contains(reserved));
            Assert.False(Pack.Objects.Contains(loose));
        }

        [Test] public void AnExactRepairOnlyQuotesPackContentsAtAVisibleLocalStructure()
        {
            var well = Place("RepairRopeWell");
            var cell = Zone.GetEntityCell(well);
            cell.IsVisible = cell.Explored = true;
            Carry("KnotflaxCord");
            InventoryAction Quote(Entity viewer)
            {
                var actions = new InventoryActionList();
                var query = GameEvent.New("GetInventoryActions");
                query.SetParameter("Actor", (object)viewer);
                query.SetParameter("Actions", (object)actions);
                well.FireEventAndRelease(query);
                return actions.Actions.Single(row => row.Name == "Repair");
            }
            Assert.That(Quote(null).Hint, Is.Null.Or.Empty);
            cell.IsVisible = false;
            Assert.That(Quote(Actor).Hint, Is.Null.Or.Empty);
            cell.IsVisible = true;
            well.GetPart<RenderPart>().Visible = false;
            Assert.That(Quote(Actor).Hint, Is.Null.Or.Empty);
            well.GetPart<RenderPart>().Visible = true;
            Assert.True(Zone.MoveEntity(Actor, 5, 5));
            Assert.That(Quote(Actor).Hint, Is.Null.Or.Empty);
        }

        [TestCase("RepairLinedWell")]
        [TestCase("ConnectedBatchPan")]
        [TestCase("AbandonedFieldWorkRig")]
        public void FullRepairDetailsShowTheCurrentMixedBillAcrossAllClayFixtures(string blueprint)
        {
            var fixture = Place(blueprint);
            var alternate = Carry(Prepared);
            alternate.GetPart<StackerPart>().StackCount = 2;
            var exact = Carry("FireClay");
            string text = ExamineRepair(fixture, Actor);
            Assert.That(text, Does.Contain("Ready from your pack\n- 1 fire clay\n- 1 prepared lining clay"));
            Assert.That(ExamineRepair(fixture, null), Does.Not.Contain("Ready from your pack"));
            var cell = Zone.GetEntityCell(fixture);
            var reader = fixture.GetPart<ExaminablePart>();
            Assert.That(reader.BuildWorldExamineLine(Zone, cell, Actor), Does.Contain("Ready from your pack"));
            cell.IsVisible = false;
            Assert.That(reader.BuildWorldExamineLine(Zone, cell, Actor), Does.Not.Contain("Ready from your pack"));
            cell.IsVisible = true;
            Assert.True(fixture.GetPart<RepairablePart>().TryRepair(Actor, Zone));
            Assert.False(Pack.Objects.Contains(exact));
            Assert.That(alternate.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
        }

        [TestCase("PeatWorksStillCase", "KnotflaxCord", "knotflax cord")]
        [TestCase("SoddenDressingBench", FieldHaft, "rough field haft")]
        [TestCase("LeatherArmor", Offcut, "cured leather offcut")]
        public void FullRepairDetailsCoverEachNamedAlternative(string blueprint, string material, string name)
        {
            bool portable = blueprint == "LeatherArmor";
            var item = portable ? Carry(blueprint) : Place(blueprint);
            if (portable) Assert.True(item.ApplyEffect(new BrokenEffect(), Actor, Zone));
            if (blueprint == "SoddenDressingBench") Carry(Timber);
            var payment = Carry(material);
            Assert.That(ExamineRepair(item, Actor), Does.Contain("Ready from your pack"));
            Assert.That(ExamineRepair(item, Actor), Does.Contain("- 1 " + name));
            Assert.True(item.GetPart<RepairablePart>().TryRepair(Actor, Zone));
            Assert.False(Pack.Objects.Contains(payment));
        }

        [Test]
        public void AReservedExactMeasureDoesNotAppearInThePlanOrPayTheBill()
        {
            var well = Place("RepairLinedWell");
            var reserved = Carry("FireClay");
            reserved.AddPart(new LocalPorterReservationPart { Ledger = Actor, OrderID = "booked" });
            var prepared = Carry(Prepared);
            Assert.That(ExamineRepair(well, Actor), Does.Not.Contain("Ready from your pack"));
            var cell = Zone.GetEntityCell(well);
            Assert.That(CellMenu(cell.X, cell.Y).Single(row => row.Name == "Repair").Hint,
                Does.Contain("1 of 2 compatible measures in pack."));
            Assert.False(well.GetPart<RepairablePart>().TryRepair(Actor, Zone));
            Assert.That(Pack.Objects, Does.Contain(reserved));
            Assert.That(Pack.Objects, Does.Contain(prepared));
        }

        [Test]
        public void FullRepairDetailsPreferAvailableOriginalMaterials()
        {
            var well = Place("RepairLinedWell");
            Carry(Prepared);
            var exact = Carry("FireClay");
            exact.GetPart<StackerPart>().StackCount = 2;
            string text = ExamineRepair(well, Actor);
            Assert.That(text, Does.Contain("Ready from your pack\n- 2 fire clay"));
            Assert.That(text, Does.Not.Contain("\n- 1 prepared lining clay"));
        }

        private string ExamineRepair(Entity item, Entity viewer)
        {
            var cell = Zone.GetEntityCell(item);
            if (cell != null) cell.IsVisible = cell.Explored = true;
            var document = cell == null ? ExamineDocumentBuilder.BuildInventory(item, viewer)
                : ExamineDocumentBuilder.BuildWorld(item, Zone, cell, viewer);
            Assert.NotNull(document);
            return document.Sections.Single(section => section.Heading == "Needs repair").Text;
        }

        [TestCase(Binding)]
        [TestCase(Offcut)]
        public void LeatherPatchAndFinishedBindingRestoreTheSameArmor(string material)
        {
            var gear = Carry("LeatherArmor");
            int soundArmor = gear.GetPart<ArmorPart>().AV;
            Assert.True(gear.ApplyEffect(new BrokenEffect(), Actor, Zone));
            Assert.Less(gear.GetPart<ArmorPart>().AV, soundArmor);
            var payment = Carry(material);
            var repair = gear.GetPart<RepairablePart>();
            Assert.That(repair.Describe(), Does.Contain("1 leather binding or 1 cured leather offcut"));
            var row = Actions(gear).Single(action => action.Command == RepairablePart.RepairCommand);
            Assert.That(row.Hint, Does.Contain("1 leather binding or 1 cured leather offcut"));

            Assert.True(Act(gear, row.Command));
            Assert.False(Pack.Objects.Contains(payment));
            Assert.False(gear.HasEffect<BrokenEffect>());
            Assert.AreEqual(soundArmor, gear.GetPart<ArmorPart>().AV);
            Assert.That(Pack.Objects.Single(item => item.ID == gear.ID), Is.SameAs(gear));
            Assert.False(repair.Repaired, "Portable repair has no structural restoration flag.");
            Assert.False(Act(gear, row.Command));
        }

        [Test]
        public void TheExactLeatherBindingStillTakesPrecedence()
        {
            var gear = Carry("LeatherArmor");
            Assert.True(gear.ApplyEffect(new BrokenEffect(), Actor, Zone));
            var patch = Carry(Offcut);
            var binding = Carry(Binding);

            Assert.True(gear.GetPart<RepairablePart>().TryRepair(Actor, Zone));
            Assert.True(Pack.Objects.Contains(patch));
            Assert.False(Pack.Objects.Contains(binding));
        }

        [TestCase("altered-offcut")]
        [TestCase("wrong-material")]
        [TestCase("late-interruption")]
        public void ARejectedLeatherPatchKeepsItsInputAndTheExactBrokenEffect(string situation)
        {
            var gear = Carry("LeatherArmor");
            Assert.True(gear.ApplyEffect(new BrokenEffect(), Actor, Zone));
            var originalDamage = gear.GetEffect<BrokenEffect>();
            int damagedArmor = gear.GetPart<ArmorPart>().AV;
            var patch = Carry(situation == "wrong-material" ? "SalvagedTimber" : Offcut);
            if (situation == "altered-offcut") patch.GetPart<CommercePart>().Value++;
            if (situation == "late-interruption") FailAfter();

            var repair = gear.GetPart<RepairablePart>();
            Assert.False(repair.TryRepair(Actor, Zone));
            Assert.That(Pack.Objects.Single(item => item.ID == patch.ID), Is.SameAs(patch));
            Assert.That(gear.GetEffect<BrokenEffect>(), Is.SameAs(originalDamage));
            Assert.AreEqual(damagedArmor, gear.GetPart<ArmorPart>().AV);
            Assert.IsNull(repair.RepairedBy);
        }

        [Test]
        public void DamageDuringTheRepairRefundsThePatchWithoutDoublingTheArmorPenalty()
        {
            var gear = Carry("LeatherArmor");
            Assert.True(gear.ApplyEffect(new BrokenEffect(), Actor, Zone));
            int damagedArmor = gear.GetPart<ArmorPart>().AV;
            var patch = Carry(Offcut);
            var interruption = new BreakArmorDuringRepair { Gear = gear, Zone = Zone };
            Actor.AddPart(interruption);

            Assert.False(gear.GetPart<RepairablePart>().TryRepair(Actor, Zone));
            Assert.That(Pack.Objects, Does.Contain(patch));
            Assert.That(gear.GetPart<StatusEffectsPart>().GetAllEffects().OfType<BrokenEffect>(),
                Is.EqualTo(new[] { interruption.Damage }));
            Assert.AreEqual(damagedArmor, gear.GetPart<ArmorPart>().AV);
        }

        private sealed class BreakArmorDuringRepair : Part
        {
            public Entity Gear;
            public Zone Zone;
            public readonly BrokenEffect Damage = new();

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command") == RepairablePart.RepairCommand)
                    Assert.True(Gear.ApplyEffect(Damage, ParentEntity, Zone));
                return true;
            }
        }

        [TestCase("ConnectedBatchPan")]
        [TestCase("RepairLinedWell")]
        [TestCase("AbandonedFieldWorkRig")]
        public void GradeBillFitsTheActionAndItsNarrowThreeLineHint(string blueprint)
        {
            var fixture = Place(blueprint);
            var position = Zone.GetEntityPosition(fixture);
            var row = CellMenu(position.x, position.y).Single(a => a.Command == RepairablePart.RepairCommand);
            const string bill = "2 measures of fire clay or prepared lining clay, in any mix";

            Assert.That(row.Display.Length, Is.LessThanOrEqualTo(41));
            Assert.That(row.Display, Does.EndWith("(2 measures)"));
            var lines = WorldActionMenuUI.WrapHint(row.Hint, 44, WorldActionMenuUI.MaxHintRows);
            Assert.That(string.Join(" ", lines), Does.Contain(bill));
            Assert.That(fixture.GetPart<RepairablePart>().Describe(), Does.Contain(bill));
            Assert.False(fixture.GetPart<RepairablePart>().Repaired);
        }

        [TestCase("ConnectedBatchPan")]
        [TestCase("RepairLinedWell")]
        [TestCase("AbandonedFieldWorkRig")]
        public void GradedRepairShowsOnlyPayableStockAndRecountsAStaleQuote(string blueprint)
        {
            var fixture = Place(blueprint);
            var position = Zone.GetEntityPosition(fixture);
            InventoryAction Quote() => CellMenu(position.x, position.y).Single(a => a.Command == RepairablePart.RepairCommand);

            Carry("DryClaySpoil");
            var wrongGrade = Carry(Prepared);
            wrongGrade.GetPart<RepairMaterialPart>().Grade = "raw";
            Assert.That(Quote().Hint, Does.Contain("0 of 2 compatible measures in pack."));
            var exact = Carry("FireClay");
            Assert.That(Quote().Hint, Does.Contain("1 of 2 compatible measures in pack."));
            var alternate = Carry(Prepared);
            var full = Quote();
            Assert.That(full.Hint, Does.Contain("2 of 2 compatible measures in pack."));
            Assert.That(string.Join(" ", WorldActionMenuUI.WrapHint(full.Hint, 44, WorldActionMenuUI.MaxHintRows)),
                Does.Contain("2 of 2 compatible measures in pack."));

            Assert.True(Pack.RemoveObject(exact));
            Assert.False(ChooseRow(full, position.x, position.y));
            Assert.That(MessageLog.GetAllEntries().Last().Text, Does.Contain("1 of 2 compatible measures in pack."));
            Assert.That(Pack.Objects, Does.Contain(alternate));
            Assert.That(wrongGrade.GetPart<RepairMaterialPart>().Grade, Is.EqualTo("raw"));
            Assert.False(fixture.GetPart<RepairablePart>().Repaired);
        }

        [TestCase("RepairLinedWell", 3, 0)]
        [TestCase("ConnectedBatchPan", 2, 2)]
        [TestCase("AbandonedFieldWorkRig", 1, 2)]
        public void GradedRepairShowsAllUsableMeasuresButSpendsOnlyTheDetailedBill(string blueprint, int fire, int prepared)
        {
            var fixture = Place(blueprint);
            var cell = Zone.GetEntityCell(fixture);
            if (prepared > 0) Carry(Prepared).GetPart<StackerPart>().StackCount = prepared;
            Carry("FireClay").GetPart<StackerPart>().StackCount = fire;
            var row = CellMenu(cell.X, cell.Y).Single(a => a.Command == RepairablePart.RepairCommand);
            var hint = string.Join(" ", WorldActionMenuUI.WrapHint(row.Hint, 44, WorldActionMenuUI.MaxHintRows));
            Assert.That(hint, Does.Contain("Uses 2 measures"));
            Assert.That(hint, Does.Contain($"{fire + prepared} compatible measures in pack, {fire + prepared - 2} to spare."));

            string plan = fire >= 2 ? "- 2 fire clay" : "- 1 fire clay\n- 1 prepared lining clay";
            Assert.That(ExamineRepair(fixture, Actor), Does.Contain("Ready from your pack\n" + plan));
            Assert.True(ChooseRow(row, cell.X, cell.Y));
            Assert.AreEqual(Math.Max(0, fire - 2), Count("FireClay"));
            Assert.AreEqual(prepared - Math.Max(0, 2 - fire), Count(Prepared));
        }

        [TestCase("RepairLinedWell")]
        [TestCase("ConnectedBatchPan")]
        public void TwoPreparedMeasuresRestoreTheSameStructuralFunction(string blueprint)
        {
            var fixture = Place(blueprint);
            Carry(Prepared);
            Carry(Prepared);
            var repair = fixture.GetPart<RepairablePart>();

            Assert.That(RepairablePart.BlocksFunction(fixture), Is.True);
            Assert.That(repair.TryRepair(Actor, Zone), Is.True);
            Assert.That(Count(Prepared), Is.Zero);
            Assert.That(RepairablePart.BlocksFunction(fixture), Is.False);
            Assert.That(repair.RepairedBy, Is.SameAs(Actor));
            Assert.That(repair.TryRepair(Actor, Zone), Is.False);
        }

        [Test]
        public void APartialBillCanCombineLegacyAndPreparedClay()
        {
            var well = Place("RepairLinedWell");
            Carry("FireClay");
            Carry(Prepared);

            Assert.That(well.GetPart<RepairablePart>().TryRepair(Actor, Zone), Is.True);
            Assert.That(Count("FireClay"), Is.Zero);
            Assert.That(Count(Prepared), Is.Zero);
            Assert.That(well.GetPart<WellPart>().IsUsable, Is.True);
        }

        [TestCase("FireClay", "FireClay")]
        [TestCase(Prepared, Prepared)]
        [TestCase("FireClay", Prepared)]
        public void FieldWorkRigUsesEitherLiningClayGradeForTheSameWorkshop(string first, string second)
        {
            var rig = Place("AbandonedFieldWorkRig");
            var repair = rig.GetPart<RepairablePart>();
            Carry(first);
            Carry(second);
            Assert.That(repair.RecipeId, Is.EqualTo("clay-field-work-rig"));
            Assert.False(ForgePart.IsNearForge(Actor, Zone));

            var position = Zone.GetEntityPosition(rig);
            var row = CellMenu(position.x, position.y).Single(a => a.Command == RepairablePart.RepairCommand);
            Assert.True(ChooseRow(row, position.x, position.y));
            Assert.That(Count("FireClay"), Is.Zero);
            Assert.That(Count(Prepared), Is.Zero);
            Assert.That(repair.RepairedBy, Is.SameAs(Actor));
            Assert.That(Zone.GetEntityPosition(rig), Is.EqualTo(position));
            Assert.That(RepairablePart.BlocksFunction(rig), Is.False);
            Assert.That(StationQuery.Resolve(Actor, Zone, "forge"), Is.SameAs(rig));
            Assert.False(ChooseRow(row, position.x, position.y));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FieldWorkRigRefusesSpoilAndInvalidPreparedGradeWithoutTakingTheGoodMeasure(bool invalidGrade)
        {
            var rig = Place("AbandonedFieldWorkRig");
            var available = Carry(invalidGrade ? "FireClay" : Prepared);
            var spoil = Carry("DryClaySpoil");
            var stock = new[] { available, spoil };
            if (invalidGrade)
            {
                var altered = Carry(Prepared);
                altered.GetPart<RepairMaterialPart>().Grade = "raw";
                stock = stock.Append(altered).ToArray();
            }
            var position = Zone.GetEntityPosition(rig);
            var row = CellMenu(position.x, position.y).Single(a => a.Command == RepairablePart.RepairCommand);

            Assert.False(ChooseRow(row, position.x, position.y));
            Assert.That(RepairablePart.BlocksFunction(rig), Is.True);
            Assert.That(rig.GetPart<RepairablePart>().RepairedBy, Is.Null);
            Assert.False(ForgePart.IsNearForge(Actor, Zone));
            foreach (var item in stock)
            {
                Assert.That(Pack.Objects.Single(e => e.ID == item.ID), Is.SameAs(item));
                Assert.That(item.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
                Assert.That(item.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
                Assert.That(Zone.GetEntityCell(item), Is.Null);
            }
            if (invalidGrade) Assert.That(stock.Last().GetPart<RepairMaterialPart>().Grade, Is.EqualTo("raw"));
        }

        [Test]
        public void TheBillWithholdsFunctionFromIncompleteOrUnpreparedStock()
        {
            var well = Place("RepairLinedWell");
            var clay = Carry(Prepared);
            Carry("DryClaySpoil");
            Carry("MarlrootClod");
            Assert.That(well.GetPart<RepairablePart>().TryRepair(Actor, Zone), Is.False);
            Assert.That(Count(Prepared), Is.EqualTo(1));
            Assert.That(well.GetPart<WellPart>().IsUsable, Is.False);

            clay.GetPart<RepairMaterialPart>().Grade = "raw";
            Carry("FireClay");
            Assert.That(well.GetPart<RepairablePart>().TryRepair(Actor, Zone), Is.False);
            Assert.That(Count("FireClay"), Is.EqualTo(1));
        }

        [Test]
        public void TimberDressingBenchPrefersTwoTimberAndRefusesClay()
        {
            var bench = Place("SoddenDressingBench");
            var repair = bench.GetPart<RepairablePart>();
            var clay = Carry(Prepared);
            Carry(Prepared);
            var timber = Carry("SalvagedTimber");
            Assert.That(repair.RecipeId, Is.EqualTo("timber-dressing-bench"));
            var position = Zone.GetEntityPosition(bench);
            var row = CellMenu(position.x, position.y).Single(a => a.Command == RepairablePart.RepairCommand);
            Assert.False(ChooseRow(row, position.x, position.y));
            Assert.That(RepairablePart.BlocksFunction(bench), Is.True);
            Assert.That(Count("SalvagedTimber"), Is.EqualTo(1));
            Assert.That(Count(Prepared), Is.EqualTo(2));
            Assert.That(Pack.Objects, Does.Contain(timber));
            Assert.That(Pack.Objects, Does.Contain(clay));

            var haft = Carry(FieldHaft);
            Carry(Timber);
            Assert.True(ChooseRow(row, position.x, position.y));
            Assert.That(RepairablePart.BlocksFunction(bench), Is.False);
            Assert.That(Count("SalvagedTimber"), Is.Zero);
            Assert.That(Pack.Objects, Does.Contain(haft));
            Assert.That(clay.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void BenchHintNamesOnlyTheTimberAndHaftItWillSpend(int lengths)
        {
            var bench = Place("SoddenDressingBench");
            var at = Zone.GetEntityPosition(bench);
            var cell = Zone.GetEntityCell(bench);
            cell.IsVisible = cell.Explored = true;
            var haft = Carry(FieldHaft).GetPart<StackerPart>();
            haft.StackCount = 2;
            Carry(Timber).GetPart<StackerPart>().StackCount = lengths;

            var row = CellMenu(at.x, at.y).Single(a => a.Command == RepairablePart.RepairCommand);
            string hint = string.Join(" ", WorldActionMenuUI.WrapHint(row.Hint, 44, WorldActionMenuUI.MaxHintRows));
            Assert.That(hint, Does.Contain(lengths + " salvaged timber").And.Not.Contain(" or ").And.Not.Contain("~"));
            if (lengths == 1) StringAssert.Contains("1 rough field haft", hint);
            else StringAssert.DoesNotContain("haft", hint);
            Assert.AreEqual(2, haft.StackCount);
            Assert.True(ChooseRow(row, at.x, at.y));
            Assert.AreEqual(0, Count(Timber));
            Assert.AreEqual(lengths, haft.StackCount);
        }

        [Test]
        public void TimberDressingBenchSpendsOneExactHaftFromAStackInAMixedBill()
        {
            var bench = Place("SoddenDressingBench");
            var repair = bench.GetPart<RepairablePart>();
            var timber = Carry(Timber);
            var haft = Carry(FieldHaft);
            var stack = haft.GetPart<StackerPart>();
            stack.StackCount = 3;
            var position = Zone.GetEntityPosition(bench);
            var row = CellMenu(position.x, position.y).Single(a => a.Command == RepairablePart.RepairCommand);
            string quote = row.Display + " " + string.Join(" ", WorldActionMenuUI.WrapHint(row.Hint, 44, WorldActionMenuUI.MaxHintRows));
            string details = repair.Describe();
            bool applied = ChooseRow(row, position.x, position.y);

            Assert.True(applied, "The normal world action accepts the mixed physical bill.");
            Assert.That(quote, Does.Contain("salvaged timber").And.Contain("rough field haft"));
            Assert.That(details, Does.Contain("salvaged timber").And.Contain("rough field haft"));
            Assert.That(RepairablePart.BlocksFunction(bench), Is.False);
            Assert.That(repair.RepairedBy, Is.SameAs(Actor));
            CollectionAssert.DoesNotContain(Pack.Objects, timber);
            Assert.That(Pack.Objects.Single(item => item.BlueprintName == FieldHaft), Is.SameAs(haft));
            Assert.That(stack.StackCount, Is.EqualTo(2));
            Assert.False(ChooseRow(row, position.x, position.y));

            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(bench).GetPart<RepairablePart>();
            Assert.That(restored.Repaired, Is.True);
            Assert.That(restored.RepairedBy.ID, Is.EqualTo(Actor.ID));
            var restoredHaft = restored.RepairedBy.GetPart<InventoryPart>().Objects.Single(item => item.ID == haft.ID);
            Assert.That(restoredHaft.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
        }

        [TestCase("only-hafts")]
        [TestCase("altered")]
        [TestCase("assembled")]
        [TestCase("equipped")]
        public void TimberDressingBenchRefusesIneligibleSubstitutionWithoutPayment(string condition)
        {
            var bench = Place("SoddenDressingBench");
            var haft = Carry(FieldHaft);
            if (condition != "only-hafts") Carry(Timber);
            switch (condition)
            {
                case "only-hafts": haft.GetPart<StackerPart>().StackCount = 2; break;
                case "altered": haft.GetPart<WeaponComponentPart>().MaxStrengthBonus++; break;
                case "assembled":
                    Assert.True(WeaponForgingService.TryForge(Actor, Factory, Carry("PeatMalletHeadComponent"),
                        haft, Carry("LeatherBindingComponent"), out var assembled, out var reason), reason);
                    haft = assembled;
                    break;
                case "equipped": haft.GetPart<PhysicsPart>().Equipped = Actor; break;
            }
            var before = Pack.Objects.ToArray();
            int quantity = haft.GetPart<StackerPart>()?.StackCount ?? 1;
            var repair = bench.GetPart<RepairablePart>();

            Assert.False(repair.TryRepair(Actor, Zone));
            CollectionAssert.AreEqual(before, Pack.Objects);
            Assert.That(haft.GetPart<StackerPart>()?.StackCount ?? 1, Is.EqualTo(quantity));
            Assert.That(RepairablePart.BlocksFunction(bench), Is.True);
            Assert.That(repair.RepairedBy, Is.Null);
        }

        [Test]
        public void TimberDressingBenchReadsCurrentBillWithLegacySavedFlavor()
        {
            var bench = Place("SoddenDressingBench");
            var examine = bench.GetPart<ExaminablePart>();
            const string legacy = "A split-legged dressing bench. Sella needs two sound timber lengths to brace it. The abandoned cutting works lie two stretches east.";
            examine.Text = legacy;

            string flavor = examine.GetDescriptionText();

            StringAssert.DoesNotContain("Sella needs two sound timber lengths", flavor);
            StringAssert.Contains("The abandoned cutting works lie two stretches east", flavor);
            StringAssert.Contains("rough field haft", bench.GetPart<RepairablePart>().Describe());
            Assert.AreEqual(legacy, examine.Text);
        }

        [Test]
        public void TimberDressingBenchMixedPaymentRollsBackAfterLateFailure()
        {
            var bench = Place("SoddenDressingBench");
            var timber = Carry(Timber);
            var haft = Carry(FieldHaft);
            haft.GetPart<StackerPart>().StackCount = 2;
            var hp = Actor.GetStat("Hitpoints");
            int healthBefore = hp.BaseValue;
            bool interrupted = false;
            Actor.AddPart(new AfterAction(() =>
            {
                interrupted = true;
                hp.BaseValue--;
                throw new InvalidOperationException("interrupted mixed bench repair");
            }));

            Assert.False(bench.GetPart<RepairablePart>().TryRepair(Actor, Zone));
            Assert.True(interrupted, "The mixed payment must reach the post-action callback.");
            CollectionAssert.Contains(Pack.Objects, timber);
            CollectionAssert.Contains(Pack.Objects, haft);
            Assert.That(haft.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(hp.BaseValue, Is.EqualTo(healthBefore - 1));
            Assert.That(RepairablePart.BlocksFunction(bench), Is.True);
            Assert.That(bench.GetPart<RepairablePart>().RepairedBy, Is.Null);
        }

        [Test]
        public void DifferentGradesCannotMergeIntoAUsableStack()
        {
            var plain = Carry(Prepared);
            var altered = Factory.CreateEntity(Prepared);
            altered.GetPart<RepairMaterialPart>().Grade = "raw";
            Assert.That(plain.GetPart<StackerPart>().CanStackWith(altered), Is.False);
        }

        [Test]
        public void LateFailureRefundsTheClayAndPreservesIndependentInjury()
        {
            var well = Place("RepairLinedWell");
            Carry(Prepared);
            Carry(Prepared);
            var hp = Actor.GetStat("Hitpoints");
            var before = hp.BaseValue;
            Actor.AddPart(new AfterAction(() =>
            {
                hp.BaseValue -= 1;
                throw new InvalidOperationException("interrupted repair");
            }));
            Assert.That(well.GetPart<RepairablePart>().TryRepair(Actor, Zone), Is.False);
            Assert.That(Count(Prepared), Is.EqualTo(2));
            Assert.That(hp.BaseValue, Is.EqualTo(before - 1));
            Assert.That(Actor.GetStat("Hitpoints"), Is.SameAs(hp));
            Assert.That(well.GetPart<WellPart>().IsUsable, Is.False);
        }

        [Test]
        public void LateAliasCannotFinishOrDuplicateARefundedOwner()
        {
            var well = Place("RepairLinedWell");
            var clay = Carry(Prepared);
            Carry(Prepared);
            var alias = Factory.CreateEntity(Prepared);
            alias.ID = clay.ID;
            Actor.AddPart(new AfterAction(() => Pack.AddObject(alias)));
            Assert.That(well.GetPart<RepairablePart>().TryRepair(Actor, Zone), Is.False);
            Assert.That(Pack.Objects.Single(e => e.ID == alias.ID), Is.SameAs(alias));
            Assert.That(well.GetPart<WellPart>().IsUsable, Is.False);
        }

        [TestCase(Prepared, 2)]
        [TestCase(Prepared, 3)]
        [TestCase("FireClay", 2)]
        [TestCase("FireClay", 3)]
        public void LateDeathKeepsTheUnpaidRepairMaterialsWithTheGroundDrops(string blueprint, int quantity)
        {
            var well = Place("RepairLinedWell");
            var clay = Carry(blueprint);
            var stack = clay.GetPart<StackerPart>();
            stack.StackCount = quantity;
            ConnectedClayOriginPart origin = null;
            if (blueprint == "FireClay")
            {
                origin = new ConnectedClayOriginPart
                {
                    WorldKey = Guid.NewGuid().ToString("N"),
                    OwnerID = clay.ID,
                    Units = 3
                };
                clay.AddPart(origin);
            }
            var dropCell = Zone.GetEntityCell(Actor);
            Actor.AddPart(new AfterAction(() => CombatSystem.HandleDeath(Actor, null, Zone)));

            Assert.That(well.GetPart<RepairablePart>().TryRepair(Actor, Zone), Is.False);
            Assert.That(CombatSystem.IsDeathHandled(Actor), Is.True);
            Assert.That(well.GetPart<WellPart>().IsUsable, Is.False);
            Assert.That(Zone.GetEntityCell(clay), Is.SameAs(dropCell));
            Assert.That(Pack.Objects.Contains(clay), Is.False);
            Assert.That(stack.StackCount, Is.EqualTo(quantity));
            if (origin != null) Assert.That(origin.Units, Is.EqualTo(3));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BinderyRollbackCannotDuplicateThePanelOrRepairTheRoof(bool death)
        {
            var awning = BinderyAwningPart.Create(Factory);
            Assert.True(Zone.AddEntity(awning, 11, 10));
            var panel = Carry("TimberWallPanel");
            var drop = Zone.GetEntityCell(Actor);
            var alias = Factory.CreateEntity(panel.BlueprintName);
            alias.ID = panel.ID;
            Actor.AddPart(new AfterAction(() =>
            {
                if (death) CombatSystem.HandleDeath(Actor, null, Zone);
                else Pack.AddObject(alias);
            }));
            var fault = awning.GetPart<RepairablePart>();
            Assert.False(fault.TryRepair(Actor, Zone));
            Assert.False(fault.Repaired);
            Assert.IsNull(fault.RepairedBy);
            if (death)
            {
                Assert.True(CombatSystem.IsDeathHandled(Actor));
                Assert.AreSame(panel, drop.Objects.Single(e => e.ID == panel.ID));
                Assert.False(Pack.Objects.Contains(panel));
            }
            else Assert.AreSame(alias, Pack.Objects.Single(e => e.ID == panel.ID));
        }

        private sealed class AfterAction : Part
        {
            private readonly Action callback;
            public AfterAction(Action callback) { this.callback = callback; }

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") callback();
                return true;
            }
        }

        [Test]
        public void FreshCookSellsTwoMeasuresAndRepeatedCreationDoesNotRefill()
        {
            var oldFactory = TraderPart.Factory;
            try
            {
                TraderPart.Factory = Factory;
                var cook = Factory.CreateEntity("SpreadWaysideCook");
                var inventory = cook.GetPart<InventoryPart>();
                int Measures() => inventory.Objects.Where(e => e.BlueprintName == Prepared)
                    .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
                Assert.That(Measures(), Is.EqualTo(2));
                foreach (var clay in inventory.Objects.Where(e => e.BlueprintName == Prepared).ToArray())
                    inventory.RemoveObject(clay);
                cook.FireEventAndRelease(GameEvent.New("ObjectCreated"));
                Assert.That(Measures(), Is.Zero);
            }
            finally
            {
                TraderPart.Factory = oldFactory;
            }
        }
    }
}
