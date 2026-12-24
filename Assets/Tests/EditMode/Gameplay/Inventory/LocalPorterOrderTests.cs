using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class LocalPorterOrderTests : FiftyWorldFixture
    {
        [TestCase(false)]
        [TestCase(true)]
        public void LocalHireAndReservedJourneyAreExclusiveInEitherOrder(bool journeyFirst)
        {
            var ledger = Arrange();
            var hire = Hire(ledger);
            var tx = new Core.Inventory.InventoryTransaction();
            bool Reserve() => WorkerCalendarPart.TryReserve(ledger.Worker, "trip", "carrier", 0, 400, tx);
            if (journeyFirst)
            {
                Assert.True(Reserve());
                Assert.False(Act(ledger.ParentEntity, hire));
                Assert.AreEqual(50, TradeSystem.GetDrams(Actor));
                tx.Rollback();
                Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            }
            else
            {
                Assert.True(Act(ledger.ParentEntity, hire));
                Assert.False(Reserve());
                Assert.True(Act(ledger.ParentEntity, Cancel(ledger)));
                Assert.True(Reserve());
                tx.Commit();
                Assert.False(Act(ledger.ParentEntity, hire));
            }
        }

        [Test]
        public void HirerCanTreatAnInjuredPorterAndTheFundedDeliveryStillCompletes()
        {
            var ledger = Arrange();
            var worker = ledger.Worker;
            worker.GetStat("Hitpoints").BaseValue = 1;
            var at = Zone.GetEntityCell(worker);
            at.IsVisible = at.Explored = true;
            var remedy = Carry("HealingTonic");
            InventoryAction Offer() => Actions(remedy).SingleOrDefault(row => row.Command.StartsWith("TreatCompanion|"));
            Assert.IsNull(Offer(), "An off-duty stranger has no agreement with the traveler.");
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            var offered = Offer();
            Assert.NotNull(offered);
            Assert.That(CellMenu(at.X, at.Y).Any(row => row.Via == remedy && row.Command == offered.Command), Is.True);
            var atPatient = CellMenu(at.X, at.Y).Single(row => row.Via == remedy && row.Command == offered.Command);
            Assert.That(atPatient.Display, Does.Contain("heal 8 to " + Math.Min(28, worker.GetStat("Hitpoints").Max - 1) + " HP now"));
            Assert.That(atPatient.Hint, Does.Contain("empty tonic flask"));
            at.IsVisible = false;
            Assert.IsNull(Offer());
            at.IsVisible = true;
            var payer = ledger.Payer;
            ledger.Payer = worker;
            Assert.False(Act(remedy, offered.Command));
            Assert.That(Pack.Objects, Has.Member(remedy));
            ledger.Payer = payer;
            Assert.True(Act(remedy, Offer().Command));
            Assert.Greater(worker.GetStatValue("Hitpoints"), 1);
            Assert.That(Pack.Objects, Has.No.Member(remedy));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(ledger.Box));
        }

        [Test]
        public void HiredPorterCanEatOnePromisedServingWithoutOpeningTheParcel()
        {
            var ledger = Arrange();
            var cache = Place("CampBox", 11, 9);
            cache.AddPart(new InstallablePart { State = InstallablePart.Installed, Mode = InstallablePart.Portable });
            cache.AddPart(new InstallationMarkerPart { Origin = HeldFixtureActions.PlayerOrigin, InstallationId = "player:" + cache.ID });
            cache.GetPart<PackableFixturePart>().SetTick = 0;
            cache.GetPart<PhysicsPart>().Solid = true;
            cache.GetPart<PhysicsPart>().Takeable = false;
            Zone.GetEntityCell(cache).IsVisible = Zone.GetEntityCell(cache).Explored = true;
            Zone.GetEntityCell(ledger.Worker).IsVisible = Zone.GetEntityCell(ledger.Worker).Explored = true;
            var meal = Carry("DriedMeat");
            meal.GetPart<StackerPart>().StackCount = 2;
            Assert.True(InventorySystem.PutInContainer(Actor, cache, meal));
            var health = ledger.Worker.GetStat("Hitpoints");
            health.BaseValue = 1;
            Assert.True(Act(cache, Actions(cache).Single(row => row.Command.StartsWith("PorterMealOffer|")).Command));
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            Assert.That(health.Value, Is.InRange(4, 13));
            Assert.AreEqual(1, cache.GetPart<ContainerPart>().Contents.Single().GetPart<StackerPart>().StackCount);
            Assert.That(ledger.Box.GetPart<ContainerPart>().Contents.Single().BlueprintName, Is.EqualTo("PreparedLiningClay"));
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(ledger.Box));
        }

        [Test]
        public void LocalPorterNeverInventsAFasterRouteForSoftGround()
        {
            var ledger = ArrangeWithSoftWalk();
            var ordinary = HireRow(ledger);
            Assert.That(ordinary.Display, Does.Contain("walk about 10 turns"));
            Assert.That(ordinary.Hint, Does.Contain("7 steps"));
            Assert.That(Actions(ledger.ParentEntity).Any(row => row.Command.StartsWith("LocalPorterHireFaster:")), Is.False);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
        }

        [Test]
        public void BookedPlayerWalkKeepsItsCourseAfterTheJournalEntryIsDeleted()
        {
            var ledger = Arrange();
            var recorded = RecordRidgeWalk();
            var option = SavedWalkChoice(ledger, "ridge");
            Assert.NotNull(option);
            Assert.That(option.Hint, Does.Contain("8 steps"));
            Assert.True(Act(ledger.ParentEntity, option.Command));
            Assert.True(RouteRecording.Delete(Actor, recorded));
            Assert.True(ledger.TryAct(Zone));
            Assert.True(ledger.TryAct(Zone));
            Assert.That(Zone.GetEntityPosition(ledger.Worker), Is.EqualTo((11, 9)));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(ledger.Box));
            ResetDelivery(ledger);
            Assert.That(SavedWalkChoice(ledger, "ridge"), Is.Null);
            Assert.That(RememberedWalkChoice(ledger), Is.Null);
        }

        [Test]
        public void APorterRemembersOnlyAfterTwoMatchingStandardDeliveries()
        {
            var ledger = ArrangeRememberedWalk();
            var choice = RememberedWalkChoice(ledger);
            Assert.NotNull(choice);
            Assert.True(Act(ledger.ParentEntity, choice.Command));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(ledger.Box));
        }

        [Test]
        public void HireLabelsDistinguishASavedRouteNamedRememberedWalkFromPorterMemory()
        {
            var ledger = ArrangeRememberedWalk();
            string standardCommand = Hire(ledger);
            string rememberedCommand = RememberedWalkChoice(ledger).Command;
            const string routeName = "remembered walk";
            RecordRidgeWalk(routeName);
            int tick = Clock.TickCount;
            int payerFunds = TradeSystem.GetDrams(Actor);
            int porterFunds = TradeSystem.GetDrams(ledger.Worker);

            var standard = HireRow(ledger);
            var saved = SavedWalkChoice(ledger, routeName);
            var remembered = RememberedWalkChoice(ledger);

            Assert.NotNull(saved);
            Assert.NotNull(remembered);
            Assert.That(standard.Command, Is.EqualTo(standardCommand));
            Assert.That(remembered.Command, Is.EqualTo(rememberedCommand));
            Assert.That(saved.Command, Is.Not.EqualTo(remembered.Command));
            Assert.That(standard.Display, Does.Contain("standard route").IgnoreCase);
            Assert.That(saved.Display, Does.Contain("saved route: remembered walk").IgnoreCase);
            Assert.That(remembered.Display, Does.Contain("remembered route").IgnoreCase);
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(payerFunds));
            Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(porterFunds));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.Zero);
        }

        private LocalPorterLedgerPart ArrangeRememberedWalk()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.11.10.0");
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            var ledger = Arrange();
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.SetActiveZone(Zone);
            Assert.That(RememberedWalkChoice(ledger), Is.Null);
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            ResetDelivery(ledger);
            Assert.That(RememberedWalkChoice(ledger), Is.Null);
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            Assert.True(Act(ledger.ParentEntity, Cancel(ledger)));
            Assert.That(RememberedWalkChoice(ledger), Is.Null);
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            ResetDelivery(ledger);
            return ContinueOrder(manager, ledger);
        }

        [Test]
        public void AnEditedJournalOrADifferentDeliveryDoesNotQualifyForTheOldChoice()
        {
            var ledger = Arrange();
            var recorded = RecordRidgeWalk();
            var option = SavedWalkChoice(ledger, "ridge");
            Assert.NotNull(option);
            recorded.Points[1].Required = true;
            Assert.False(Act(ledger.ParentEntity, option.Command));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            ResetDelivery(ledger);
            Place("Wall", 14, 10);
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            ResetDelivery(ledger);
            Assert.That(RememberedWalkChoice(ledger), Is.Null);
        }

        [Test]
        public void ExistingFasterBookingCompletesAfterContinue()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.11.10.0");
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            var ledger = Arrange();
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.SetActiveZone(Zone);
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            // Older builds saved these fields for their already-paid faster option.
            ledger.FasterWalk = Enumerable.Range(11, 8).Select(x => 10 * Zone.Width + x).ToList();
            ledger.NextFasterStep = 1;
            Assert.True(ledger.TryAct(Zone));
            Assert.True(ledger.TryAct(Zone));
            var fresh = ContinueOrder(manager, ledger);
            Assert.That(fresh.Phase, Is.EqualTo(LocalPorterPhase.Carrying));
            Assert.That(fresh.NextFasterStep, Is.EqualTo(2));
            Assert.That(fresh.Box.GetPart<PhysicsPart>().InInventory, Is.SameAs(fresh.Worker));
            WorkUntil(fresh, LocalPorterPhase.Delivered);
            Assert.That(fresh.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(fresh.Box));
            Assert.That(TradeSystem.GetDrams(fresh.Worker), Is.EqualTo(12));
            Assert.That(fresh.FasterWalk, Is.Null);
        }

        [Test]
        public void LocalPorterUsesTheSameArmorAndCargoRulesAtTheirPost()
        {
            var ledger = Arrange();
            var worker = ledger.Worker;
            var cap = Carry("LeatherCap");
            var cell = Zone.GetEntityCell(worker);
            cell.IsVisible = cell.Explored = true;
            var role = worker.GetPart<LocalPorterPart>();
            Assert.True(role.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var before, out var refusal), refusal);
            var outfit = WorldInteractionSystem.GatherCellActions(worker, cell, Actor)
                .Single(row => row.Name == "OutfitLocalCarrier" && !row.IsDisabled);
            Assert.True(Act(worker, outfit.Command));
            Assert.That(cap.GetPart<PhysicsPart>().Equipped, Is.SameAs(worker));
            Assert.True(role.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var after, out refusal), refusal);
            Assert.That(after.FreeBefore, Is.EqualTo(before.FreeBefore - InventoryPart.GetItemWeight(cap)));
            Assert.That(after.Steps, Is.EqualTo(before.Steps));
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            Assert.That(cap.GetPart<PhysicsPart>().Equipped, Is.SameAs(worker));
        }

        [Test]
        public void HireShowsTheSlowerWalkAfterFittingIronshodBoots()
        {
            var ledger = Arrange();
            var worker = ledger.Worker;
            var boots = Carry("IronshodBoots");
            var cell = Zone.GetEntityCell(worker);
            cell.IsVisible = cell.Explored = true;
            var role = worker.GetPart<LocalPorterPart>();
            Assert.True(role.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var before, out var refusal), refusal);
            Assert.That(HireRow(ledger).Display, Does.Contain("hire porter").And.Contain("(5 drams)"));

            var outfit = WorldInteractionSystem.GatherCellActions(worker, cell, Actor)
                .Single(row => row.Name == "OutfitLocalCarrier" && !row.IsDisabled);
            Assert.That(outfit.Hint, Does.Contain("Speed modifier -5"));
            Assert.True(Act(worker, outfit.Command));
            Assert.That(Clock.GetSpeed(worker), Is.EqualTo(95));
            Assert.That(boots.GetPart<PhysicsPart>().Equipped, Is.SameAs(worker));

            Assert.True(role.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var after, out refusal), refusal);
            Assert.That(after.Steps, Is.EqualTo(before.Steps));
            Assert.That(after.Fare, Is.EqualTo(before.Fare));
            Assert.That(after.FreeBefore, Is.EqualTo(before.FreeBefore - InventoryPart.GetItemWeight(boots)));
            Assert.That(HireRow(ledger).Display, Does.Contain("hire porter").And.Contain("(5 drams, walk about 8 turns)"));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Open));
        }

        [Test]
        public void HireUsesTheExactBoxCarryPenaltyWithoutApplyingItDuringTheQuote()
        {
            var ledger = Arrange();
            var worker = ledger.Worker;
            ledger.Box.AddPart(new HandlingPart { CarryMovePenalty = 20 });
            var clay = ledger.Box.GetPart<ContainerPart>().Contents.Single();
            int tick = Clock.TickCount;
            int speed = Clock.GetSpeed(worker);

            var row = HireRow(ledger);
            Assert.That(row.Display, Does.Contain("hire porter").And.Contain("(5 drams, walk about 9 turns)"));
            Assert.That(Clock.GetSpeed(worker), Is.EqualTo(speed));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(ledger.Box));
            Assert.That(Zone.GetEntityCell(ledger.Box), Is.Not.Null);
            Assert.True(Act(ledger.ParentEntity, row.Command));
            Assert.True(ledger.TryAct(Zone));
            Assert.That(Clock.GetSpeed(worker), Is.EqualTo(speed - 20));
        }

        [Test]
        public void OneMeasureHomeFreightCostsOneDramLessOnTheSameWalk()
        {
            using var content = new HaulingContentScope();
            var (ledger, clay, _) = ArrangeHomeFreight(content);
            var porter = ledger.Worker.GetPart<LocalPorterPart>();
            var additional = content.Factory.CreateEntity("FireClay");
            Assert.True(Pack.AddObject(additional));
            var packed = InventorySystem.ExecuteCommand(new PutInContainerCommand(ledger.Box, additional), Actor, Zone);
            Assert.True(packed.Success, packed.ErrorMessage);
            Assert.True(porter.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var two, out var refusal), refusal);
            var old = HireRow(ledger);
            Assert.That(old.Hint, Does.Contain("5 lb boxed").And.Contain("2 lb loose"));
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(ledger.Box, additional), Actor, Zone).Success);

            Assert.True(porter.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var one, out refusal), refusal);
            Assert.AreEqual(5, two.LoadedWeight);
            Assert.AreEqual(4, one.LoadedWeight);
            Assert.AreEqual(1, one.LooseWeight);
            Assert.That(one.Steps, Is.EqualTo(two.Steps));
            Assert.AreEqual(two.Fare - 1, one.Fare);
            var fresh = HireRow(ledger);
            Assert.That(fresh.Display, Does.Contain("hire porter").And.Contain($"({one.Fare} drams)"));
            Assert.That(fresh.Hint, Does.Contain("4 lb boxed").And.Contain("1 lb loose"));
            Assert.That(fresh.Command, Is.Not.EqualTo(old.Command));
            Assert.False(Act(ledger.ParentEntity, old.Command));
            Assert.AreEqual(50, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(0, TradeSystem.GetDrams(ledger.ParentEntity));
            Assert.AreEqual(LocalPorterPhase.Open, ledger.Phase);
            Assert.False(LocalPorterReservationPart.Blocks(ledger.Box));
            Assert.That(ledger.Box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            Assert.That(Pack.Objects, Does.Contain(additional));
        }

        [Test]
        public void OneMeasureHomeFreightMovesTheExactBoxThroughPickupSaveAndWithdrawal()
        {
            using var content = new HaulingContentScope();
            var (ledger, clay, manager) = ArrangeHomeFreight(content);
            var box = ledger.Box;
            var worker = ledger.Worker;
            var marker = ledger.ParentEntity;
            Assert.False(LocalPorterReservationPart.Blocks(box));
            string command = Hire(ledger);
            Assert.True(Act(marker, command));
            int fare = ledger.Fare;
            string order = ledger.OrderID;
            Assert.AreEqual(LocalPorterPhase.Booked, ledger.Phase);
            Assert.AreEqual(50 - fare, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(fare, TradeSystem.GetDrams(marker));
            Assert.That(box.GetPart<LocalPorterReservationPart>().Ledger, Is.SameAs(marker));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            Assert.False(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(box, clay), Actor, Zone).Success);

            Assert.True(ledger.TryAct(Zone));
            Assert.AreEqual(LocalPorterPhase.Carrying, ledger.Phase);
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(worker));
            Assert.AreEqual(fare - 1, TradeSystem.GetDrams(marker));
            Assert.AreEqual(8, TradeSystem.GetDrams(worker));

            using var stream = new MemoryStream();
            GameSessionState.Capture("gleaners-one-measure", "carrying", manager, null, Actor).Save(new SaveWriter(stream));
            stream.Position = 0;
            var saved = GameSessionState.Load(new SaveReader(stream, content.Factory));
            Zone = saved.ZoneManager.ActiveZone;
            Actor = saved.Player;
            SettlementRuntime.ActiveZone = Zone;
            var returned = Zone.GetReadOnlyEntities().Single(e => e.ID == marker.ID).GetPart<LocalPorterLedgerPart>();
            Assert.AreEqual(order, returned.OrderID);
            Assert.AreEqual(LocalPorterPhase.Carrying, returned.Phase);
            Assert.That(returned.Payer, Is.SameAs(Actor));
            Assert.AreEqual(box.ID, returned.Box.ID);
            var destination = returned.Shelf;
            var returnedClay = returned.Box.GetPart<ContainerPart>().Contents.Single();
            Assert.AreEqual(clay.ID, returnedClay.ID);
            Assert.That(returned.Box.GetPart<PhysicsPart>().InInventory, Is.SameAs(returned.Worker));

            WorkUntil(returned, LocalPorterPhase.Delivered);
            Assert.That(destination.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(returned.Box));
            Assert.That(returned.Box.GetPart<PhysicsPart>().InInventory, Is.SameAs(destination));
            Assert.False(LocalPorterReservationPart.Blocks(returned.Box));
            Assert.AreEqual(7 + fare, TradeSystem.GetDrams(returned.Worker));
            Assert.AreEqual(50 - fare, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(0, TradeSystem.GetDrams(returned.ParentEntity));
            Assert.False(returned.TryAct(Zone));
            Assert.AreEqual(7 + fare, TradeSystem.GetDrams(returned.Worker));

            var at = Zone.GetEntityCell(destination);
            Assert.True(Zone.MoveEntity(Actor, at.X, at.Y));
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(destination, returned.Box), Actor, Zone).Success);
            Assert.True(InventorySystem.ExecuteCommand(new DropCommand(returned.Box), Actor, Zone).Success);
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(returned.Box, returnedClay), Actor, Zone).Success);
            Assert.That(Pack.Objects.Single(e => e.BlueprintName == "PreparedLiningClay"), Is.SameAs(returnedClay));
            Assert.AreEqual(1, returnedClay.GetPart<StackerPart>().StackCount);
            Assert.That(destination.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(returned.Box.GetPart<ContainerPart>().Contents, Is.Empty);
        }

        [TestCase(true, true)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        public void HiredGleanersPorterUsesOnlyAuthorizedGritWhenTheLoadedWalkNeedsIt(bool authorized, bool slippery)
        {
            using var content = new HaulingContentScope();
            var (ledger, clay, _) = ArrangeHomeFreight(content);
            var marker = ledger.ParentEntity;
            var worker = ledger.Worker;
            var box = ledger.Box;
            var post = Zone.GetEntityCell(marker);
            post.IsVisible = post.Explored = true;
            var grit = content.Factory.CreateEntity("CoarseGrit");
            grit.GetPart<StackerPart>().StackCount = 2;
            Assert.True(Pack.AddObject(grit));
            Assert.True(worker.GetPart<LocalPorterPart>().TryQuote(Actor, box, ledger.Shelf, Zone, out var quote, out var refused), refused);
            var step = quote.Steps[0];

            Assert.True(Act(marker, Hire(ledger)));
            int fare = ledger.Fare;
            string order = ledger.OrderID;
            Assert.True(ledger.TryAct(Zone));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Carrying));
            Assert.That(SpatialQuery.Distance(Zone, worker, marker), Is.LessThanOrEqualTo(1));

            if (authorized)
            {
                var leaveGrit = WorldInteractionSystem.GatherCellActions(marker, post, Actor).SingleOrDefault(row =>
                    !row.IsDisabled && row.Display.StartsWith("leave one grit", StringComparison.OrdinalIgnoreCase));
                Assert.That(leaveGrit, Is.Not.Null, "The loading marker should offer one dose for this delivery.");
                Assert.True(Act(leaveGrit.Via ?? marker, leaveGrit.Command));
                Assert.That(grit.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            }

            var start = Zone.GetEntityCell(worker);
            Assert.That(Math.Abs(step.X - start.X) + Math.Abs(step.Y - start.Y), Is.EqualTo(1));
            if (slippery)
            {
                // Make the first step the only usable exit, while leaving the rest of the quoted walk open.
                foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0) })
                {
                    var neighbor = Zone.GetCell(start.X + dx, start.Y + dy);
                    if (neighbor != null && neighbor != step)
                        Zone.TileState.AddHeat(neighbor.X, neighbor.Y, 2);
                }
                Zone.TileState.WriteCoating(step.X, step.Y, "oil", 30);
            }

            Assert.That(ledger.TryAct(Zone), Is.EqualTo(authorized || !slippery));
            Assert.That(Zone.GetEntityCell(worker), Is.SameAs(slippery ? start : step));
            Assert.That(Zone.TileState.HasResidue(step.X, step.Y, CombatUtilityActions.GritResidue), Is.EqualTo(authorized && slippery));
            Assert.That(grit.GetPart<StackerPart>().StackCount, Is.EqualTo(authorized ? 1 : 2));
            Assert.That(ledger.OrderID, Is.EqualTo(order));
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(worker));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            Assert.That(TradeSystem.GetDrams(marker), Is.EqualTo(fare - 1));

            if (slippery)
            {
                if (!authorized) Assert.True(Zone.TileState.RemoveCoating(step.X, step.Y, "oil"));
                Assert.True(ledger.TryAct(Zone));
                Assert.That(Zone.GetEntityCell(worker), Is.SameAs(step));
            }
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(box));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            Assert.That(TradeSystem.GetDrams(worker), Is.EqualTo(7 + fare));
            Assert.That(TradeSystem.GetDrams(marker), Is.Zero);
            if (authorized && !slippery)
            {
                var reclaimed = Actions(marker).Single(row => row.Name == "ReclaimPorterGrit" && !row.IsDisabled);
                Assert.True(Act(marker, reclaimed.Command));
                Assert.That(Pack.Objects.Where(item => item.BlueprintName == "CoarseGrit")
                    .Sum(item => item.GetPart<StackerPart>().StackCount), Is.EqualTo(2));
                Assert.False(Act(marker, reclaimed.Command));
            }
        }

        [Test]
        public void HiredGleanersGritSurvivesContinueAndRollsBackWhenTheStepChanges()
        {
            using var content = new HaulingContentScope();
            var (ledger, clay, manager) = ArrangeHomeFreight(content);
            var marker = ledger.ParentEntity;
            var worker = ledger.Worker;
            var grit = content.Factory.CreateEntity("CoarseGrit");
            Assert.True(Pack.AddObject(grit));
            Assert.True(worker.GetPart<LocalPorterPart>().TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var quote, out var refusal), refusal);
            var step = quote.Steps[0];
            Assert.True(Act(marker, Hire(ledger)));
            var leave = Actions(marker).Single(row => row.Name == "LeavePorterGrit" && !row.IsDisabled);
            Assert.True(Act(marker, leave.Command));
            Assert.True(ledger.TryAct(Zone));
            var start = Zone.GetEntityCell(worker);
            foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0) })
            {
                var neighbor = Zone.GetCell(start.X + dx, start.Y + dy);
                if (neighbor != null && neighbor != step) Zone.TileState.AddHeat(neighbor.X, neighbor.Y, 2);
            }
            Zone.TileState.WriteCoating(step.X, step.Y, "oil", 30);
            string order = ledger.OrderID;
            int fare = ledger.Fare;
            LocalPorterLedgerPart Continue()
            {
                using var stream = new MemoryStream();
                GameSessionState.Capture("gleaners-grit-stop", "carrying", manager, null, Actor).Save(new SaveWriter(stream));
                stream.Position = 0;
                var load = GameSessionState.Load(new SaveReader(stream, content.Factory));
                Actor = load.Player;
                manager = load.ZoneManager;
                Zone = manager.ActiveZone;
                SettlementRuntime.ActiveZone = Zone;
                return Zone.GetReadOnlyEntities().Single(item => item.ID == marker.ID).GetPart<LocalPorterLedgerPart>();
            }
            ledger = Continue();
            Assert.That(ledger.ParentEntity.GetPart<InventoryPart>().Objects.Single().ID, Is.EqualTo(grit.ID));
            bool changed = false;
            Zone.TileState.OnCellChanged = (x, y) =>
            {
                if (x != step.X || y != step.Y || !Zone.TileState.HasResidue(x, y, CombatUtilityActions.GritResidue)) return;
                Zone.TileState.OnCellChanged = null;
                changed = true;
                Zone.TileState.AddHeat(x, y, 4);
            };
            Assert.False(ledger.TryAct(Zone));
            Assert.True(changed);
            Assert.That(ledger.ParentEntity.GetPart<InventoryPart>().Objects.Single().ID, Is.EqualTo(grit.ID));
            Assert.False(Zone.TileState.HasResidue(step.X, step.Y, CombatUtilityActions.GritResidue));
            Assert.That(ledger.Box.GetPart<ContainerPart>().Contents.Single().ID, Is.EqualTo(clay.ID));

            Zone.TileState.AddHeat(step.X, step.Y, -4);
            Assert.True(ledger.TryAct(Zone));
            Assert.That(ledger.ParentEntity.GetPart<InventoryPart>().Objects, Is.Empty);
            ledger = Continue();
            Assert.That(ledger.OrderID, Is.EqualTo(order));
            Assert.That(ledger.ParentEntity.GetPart<InventoryPart>().Objects, Is.Empty);
            Assert.That(Zone.GetEntityPosition(ledger.Worker), Is.EqualTo((start.X, start.Y)));
            Assert.True(ledger.TryAct(Zone));
            Assert.That(Zone.GetEntityPosition(ledger.Worker), Is.EqualTo((step.X, step.Y)));
            WorkUntil(ledger, LocalPorterPhase.Delivered);
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(ledger.Box));
            Assert.That(ledger.Box.GetPart<ContainerPart>().Contents.Single().ID, Is.EqualTo(clay.ID));
            Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(7 + fare));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OneMeasureHomeFreightCancellationReturnsTheSameStockAndClosesTheQuote(bool afterPickup)
        {
            using var content = new HaulingContentScope();
            var (ledger, clay, _) = ArrangeHomeFreight(content);
            var box = ledger.Box;
            var origin = Zone.GetEntityCell(box);
            var worker = ledger.Worker;
            string previous = Hire(ledger);
            Assert.True(Act(ledger.ParentEntity, previous));
            if (afterPickup)
            {
                Assert.True(ledger.TryAct(Zone));
                Assert.True(ledger.TryAct(Zone));
                Assert.AreEqual(LocalPorterPhase.Carrying, ledger.Phase);
            }
            Assert.True(Act(ledger.ParentEntity, Cancel(ledger)));
            if (afterPickup) WorkUntil(ledger, LocalPorterPhase.Cancelled);

            Assert.AreEqual(LocalPorterPhase.Cancelled, ledger.Phase);
            Assert.That(Zone.GetEntityCell(box), Is.SameAs(origin));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.AreEqual(1, clay.GetPart<StackerPart>().StackCount);
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.False(LocalPorterReservationPart.Blocks(box));
            Assert.False(Act(ledger.ParentEntity, previous));
            Assert.AreEqual(afterPickup ? 49 : 50, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(afterPickup ? 8 : 7, TradeSystem.GetDrams(worker));
            Assert.AreEqual(0, TradeSystem.GetDrams(ledger.ParentEntity));
        }

        [Test]
        public void OneMeasureHomeFreightReturnsTheSameBoxWhenTheShelfDisappearsInTransit()
        {
            using var content = new HaulingContentScope();
            var (ledger, clay, _) = ArrangeHomeFreight(content);
            var box = ledger.Box;
            var origin = Zone.GetEntityCell(box);
            var shelf = ledger.Shelf;
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            Assert.True(ledger.TryAct(Zone));
            Assert.True(ledger.TryAct(Zone));
            Assert.AreEqual(LocalPorterPhase.Carrying, ledger.Phase);
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(ledger.Worker));
            Assert.True(Zone.RemoveEntity(shelf));

            Assert.True(ledger.TryAct(Zone));
            Assert.AreEqual(LocalPorterPhase.Returning, ledger.Phase);
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(ledger.Worker));
            WorkUntil(ledger, LocalPorterPhase.Cancelled);
            Assert.That(Zone.GetEntityCell(box), Is.SameAs(origin));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.AreEqual(1, clay.GetPart<StackerPart>().StackCount);
            Assert.That(shelf.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.False(LocalPorterReservationPart.Blocks(box));
            Assert.AreEqual(49, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(8, TradeSystem.GetDrams(ledger.Worker));
            Assert.AreEqual(0, TradeSystem.GetDrams(ledger.ParentEntity));
        }

        [Test]
        public void OneMeasureHomeFreightDoesNotRelaxANoncanonicalLoadingPost()
        {
            var ledger = Arrange();
            var stock = ledger.Box.GetPart<ContainerPart>().Contents.Single();
            string normal = Hire(ledger);
            stock.GetPart<StackerPart>().StackCount = 1;

            Assert.False(ledger.Worker.GetPart<LocalPorterPart>().TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out _, out _));
            Assert.False(Act(ledger.ParentEntity, normal));
            Assert.AreEqual(LocalPorterPhase.Open, ledger.Phase);
            Assert.AreEqual(50, TradeSystem.GetDrams(Actor));
            Assert.False(LocalPorterReservationPart.Blocks(ledger.Box));
            Assert.That(stock.GetPart<PhysicsPart>().InInventory, Is.SameAs(ledger.Box));
        }

        private (LocalPorterLedgerPart ledger, Entity clay, OverworldZoneManager manager) ArrangeHomeFreight(HaulingContentScope content)
        {
            content.Seed(64);
            var manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(GleanersDistrict.SurfaceID);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            var marker = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "GleanersLoadingMarker");
            var ledger = marker.GetPart<LocalPorterLedgerPart>();
            Assert.That(ledger.Shelf.BlueprintName, Is.EqualTo("LiningClayReceivingShelf"));
            var post = Zone.GetEntityCell(marker);
            // Generated owners and test participants share one sequence of physical IDs.
            Actor = content.Factory.CreateEntity("Player");
            Assert.NotNull(Actor);
            Assert.True(Zone.AddEntity(Actor, post.X, post.Y));
            Pack.MaxWeight = 200;
            var clay = content.Factory.CreateEntity("PreparedLiningClay");
            Assert.NotNull(clay);
            Assert.True(Pack.AddObject(clay));
            Assert.AreEqual(1, clay.GetPart<StackerPart>().StackCount);
            var packed = InventorySystem.ExecuteCommand(new PutInContainerCommand(ledger.Box, clay), Actor, Zone);
            Assert.True(packed.Success, packed.ErrorMessage);
            TradeSystem.SetDrams(Actor, 50);
            TradeSystem.SetDrams(ledger.Worker, 7);
            return (ledger, clay, manager);
        }

        [Test]
        public void TheLoadingGuideExplainsFreeSmallCarriesAndTheActualWalkingFare()
        {
            var ledger = Arrange();
            var lines = new List<string>();
            int tick = Clock.TickCount;
            string quote = Hire(ledger);

            Assert.True(UseGuides.Collect(ledger.ParentEntity, Zone, Zone.GetEntityCell(ledger.ParentEntity), Actor, lines));
            Assert.That(string.Join(" ", lines), Does.Contain("one measure at a time or both loose")
                .And.Contain("shorter clear walk").And.Contain("hire porter").And.Contain("(5 drams)")
                .And.Contain("The porter pauses while you are away from this area."));
            Assert.That(Hire(ledger), Is.EqualTo(quote));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Open));

            ledger.Worker = null;
            lines.Clear();
            Assert.False(UseGuides.Collect(ledger.ParentEntity, Zone, Zone.GetEntityCell(ledger.ParentEntity), Actor, lines));
            Assert.That(lines, Is.Empty);
        }

        [Test]
        public void HireHintComparesTheActualBoxLooseLoadAndRemainingPackRoom()
        {
            var ledger = Arrange();
            var workerPack = ledger.Worker.GetPart<InventoryPart>();
            var workerStock = Factory.CreateEntity("SalvagedTimber");
            workerStock.GetPart<StackerPart>().StackCount = 3;
            workerPack.MaxWeight = 19;
            Assert.True(workerPack.AddObject(workerStock));
            var ownStock = Carry("SalvagedTimber");
            ownStock.GetPart<StackerPart>().StackCount = 4;
            Pack.MaxWeight = 18;
            Assert.That(Pack.MaxWeight - Pack.GetCarriedWeight(), Is.EqualTo(14));
            var porter = ledger.Worker.GetPart<LocalPorterPart>();
            Assert.True(porter.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var quote, out var refusal), refusal);
            Assert.That(quote.FreeBefore, Is.EqualTo(16));
            Assert.That(quote.Steps.Count, Is.EqualTo(7));
            int tick = Clock.TickCount;

            var hire = HireRow(ledger);
            Assert.That(hire.Display, Does.Contain("hire porter").And.Contain("(5 drams)"));
            Assert.That(hire.Hint, Does.Contain("5 lb boxed").And.Contain("2 lb loose").And.Contain("7 steps"));
            Assert.That(hire.Hint, Does.Match(@"(?i)porter room[^0-9]*16 lb"));
            Assert.That(hire.Hint, Does.Match(@"(?i)hard pack room[^0-9]*14 lb"));
            Assert.That(string.Join(" ", CavesOfOoo.Rendering.WorldActionMenuUI.WrapHint(hire.Hint, 44, 3)),
                Does.Contain("1 action").And.Contain("Rest paid or refunded.").And.Not.Contain("~"));
            Assert.That(hire.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.Zero);
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Open));

            Pack.MaxWeight = -1;
            var uncapped = HireRow(ledger);
            Assert.That(uncapped.Command, Is.EqualTo(hire.Command));
            Assert.That(uncapped.Hint, Does.Contain("Hard pack room unlimited"));
            Assert.That(string.Join(" ", CavesOfOoo.Rendering.WorldActionMenuUI.WrapHint(uncapped.Hint, 44, 3)),
                Does.Contain("Rest paid or refunded.").And.Not.Contain("~"));
        }

        [Test]
        public void TheHirerCanSeeTheBoxTurnBackOnThePorterWithoutWaitingForTheMarker()
        {
            using var content = new HaulingContentScope();
            var (ledger, _, _) = ArrangeHomeFreight(content);
            var at = Zone.GetEntityCell(ledger.Worker);
            at.IsVisible = at.Explored = true;
            string Examine() => ledger.Worker.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, at, Actor);
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            Assert.True(ledger.TryAct(Zone));
            Assert.AreEqual(LocalPorterPhase.Carrying, ledger.Phase);
            string outbound = Examine();
            Assert.That(outbound, Does.Contain("box").IgnoreCase);
            Assert.That(outbound, Does.Contain("Cargo space left"));
            Assert.True(Act(ledger.ParentEntity, Cancel(ledger)));
            Assert.AreEqual(LocalPorterPhase.Returning, ledger.Phase);
            Assert.That(Examine(), Does.Contain("return").IgnoreCase);
            Assert.AreEqual(ledger.Fare - 1, TradeSystem.GetDrams(ledger.ParentEntity));
            Assert.AreSame(ledger.Worker, ledger.Box.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void GladeMarkerKeepsTheDetourQuoteWhileTheCrossingApproachIsBlocked()
        {
            using var content = new HaulingContentScope();
            var (ledger, clay, _) = ArrangeHomeFreight(content);
            var marker = ledger.ParentEntity;
            var post = Zone.GetEntityCell(marker);
            post.IsVisible = post.Explored = true;
            var porter = ledger.Worker.GetPart<LocalPorterPart>();
            var wall = Zone.GetReadOnlyEntities().Single(e => e.GetProperty(GleanersDistrict.RoleKey) == "crossing");
            var gap = Zone.GetEntityCell(wall);
            var blocker = content.Factory.CreateEntity("Wall");
            Assert.True(Zone.AddEntity(blocker, gap.X, gap.Y + 1));

            LocalPorterQuote Quote()
            {
                Assert.True(porter.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var quote, out var reason), reason);
                string status = string.Join(" ", CavesOfOoo.Rendering.WorldActionMenuUI.BuildStatusLinesFor(
                    marker, post, Zone, Actor, summarizeCell: false));
                Assert.That(status, Does.Contain($"{quote.Steps.Count} steps").And.Contain($"{quote.Fare} drams"));
                return quote;
            }

            var intact = Quote();
            var oldFactory = DestructionSystem.EntityFactoryRef;
            DestructionSystem.EntityFactoryRef = content.Factory;
            try
            {
                Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Damage(wall, 100, Actor, Zone));
            }
            finally { DestructionSystem.EntityFactoryRef = oldFactory; }

            var blocked = Quote();
            Assert.AreEqual(intact.Steps.Count, blocked.Steps.Count);
            Assert.AreEqual(intact.Fare, blocked.Fare);
            string old = Hire(ledger);
            Assert.True(Zone.RemoveEntity(blocker));
            var open = Quote();
            Assert.That(open.Steps, Does.Contain(gap));
            Assert.Less(open.Steps.Count, blocked.Steps.Count);
            Assert.False(Act(marker, old));
            Assert.AreEqual(50, TradeSystem.GetDrams(Actor));
            Assert.AreSame(clay, ledger.Box.GetPart<ContainerPart>().Contents.Single());
        }

        [Test]
        public void PackedLoadingMarkerShowsTheLiveWalkAndLetsThePlayerReconsiderWhereTheyStand()
        {
            using var content = new HaulingContentScope();
            var (ledger, clay, _) = ArrangeHomeFreight(content);
            var post = Zone.GetEntityCell(ledger.ParentEntity);
            post.IsVisible = post.Explored = true;
            List<string> Menu(bool pile = false) => CavesOfOoo.Rendering.WorldActionMenuUI.BuildStatusLinesFor(
                ledger.ParentEntity, post, Zone, Actor, summarizeCell: pile);
            int tick = Clock.TickCount;
            var porter = ledger.Worker.GetPart<LocalPorterPart>();
            Assert.True(porter.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var offer, out var reason), reason);
            var row = HireRow(ledger);
            var status = Menu();
            string summary = string.Join(" ", status);
            Assert.That(summary, Does.Contain($"{offer.Steps.Count} steps").And.Contain($"{offer.Fare} drams")
                .And.Contain("loose clay").And.Contain("free").And.Contain("around you").And.Not.Contain("Pack one"));
            Assert.That(status.Where(line => line.Contains("steps") || line.Contains("around you") || line.Contains("loose clay"))
                .All(line => line.Length <= 44), Is.True);
            Assert.That(summary, Does.Contain("steward"));
            Assert.That(string.Join(" ", Menu(true)), Does.Not.Contain("around you"));
            Assert.AreEqual(row.Command, Hire(ledger));
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.AreEqual(50, TradeSystem.GetDrams(Actor));
            Assert.AreSame(clay, ledger.Box.GetPart<ContainerPart>().Contents.Single());
            Assert.True(Act(ledger.ParentEntity, row.Command));
            Assert.That(string.Join(" ", Menu()), Does.Contain("waiting for pickup").And.Not.Contain("around you"));
            Assert.True(Act(ledger.ParentEntity, Cancel(ledger)));
            Assert.That(string.Join(" ", Menu()), Does.Contain(ledger.Note).And.Contain("around you"));
            TradeSystem.SetDrams(Actor, 0);
            Assert.That(string.Join(" ", Menu()), Does.Not.Contain("around you"));
        }

        [TestCase("detour")]
        [TestCase("footing")]
        [TestCase("pace")]
        [TestCase("capacity")]
        [TestCase("shelf")]
        public void SamePriceAndDistanceCannotAuthorizeAChangedStandardWalk(string change)
        {
            var ledger = Arrange();
            var worker = ledger.Worker;
            var porter = worker.GetPart<LocalPorterPart>();
            if (change == "detour") Place("Wall", 15, 10);
            var old = HireRow(ledger);
            Assert.True(porter.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var before, out var reason), reason);
            var cargo = ledger.Box.GetPart<ContainerPart>().Contents.Single();
            switch (change)
            {
                case "detour":
                    // Close only the chosen side. The other walk around the wall is just as long.
                    var step = before.Steps.Single(point => point.X == 15);
                    Place("Wall", step.X, step.Y);
                    break;
                case "footing":
                    var cell = Zone.GetCell(15, 10);
                    cell.IsVisible = cell.Explored = true;
                    Place("Grass", 15, 10).AddPart(new WalkingFootingPart { ExtraStepEnergy = 500 });
                    break;
                case "pace": ledger.Box.AddPart(new HandlingPart { CarryMovePenalty = 20 }); break;
                case "capacity": worker.GetPart<InventoryPart>().MaxWeight = 19; break;
                case "shelf": Assert.True(Zone.MoveEntity(ledger.Shelf, 19, 11)); break;
            }
            Assert.True(porter.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var after, out reason), reason);
            Assert.AreEqual(before.Fare, after.Fare);
            Assert.AreEqual(before.Steps.Count, after.Steps.Count);
            if (change == "detour") CollectionAssert.AreNotEqual(before.Steps, after.Steps);
            if (change is "pace" or "footing") Assert.AreNotEqual(before.ClearWalkingTurns, after.ClearWalkingTurns);
            if (change == "capacity") Assert.AreNotEqual(before.FreeBefore, after.FreeBefore);
            Assert.False(Act(ledger.ParentEntity, old.Command));
            Assert.AreEqual(LocalPorterPhase.Open, ledger.Phase);
            Assert.AreEqual(50, TradeSystem.GetDrams(Actor));
            Assert.Zero(TradeSystem.GetDrams(ledger.ParentEntity));
            Assert.False(LocalPorterReservationPart.Blocks(ledger.Box));
            Assert.AreSame(cargo, ledger.Box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreSame(ledger.Box, cargo.GetPart<PhysicsPart>().InInventory);
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            Assert.AreEqual(50 - after.Fare, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(after.Fare, TradeSystem.GetDrams(ledger.ParentEntity));
        }

        [Test]
        public void ChangedBoxWeightInvalidatesTheOldHireEvenAtTheSameFareAndDistance()
        {
            var ledger = Arrange();
            var box = ledger.Box;
            var cargo = box.GetPart<ContainerPart>().Contents.Single();
            var porter = ledger.Worker.GetPart<LocalPorterPart>();
            var old = HireRow(ledger);
            Assert.True(porter.TryQuote(Actor, box, ledger.Shelf, Zone, out var earlier, out var refusal), refusal);
            Assert.That(earlier.LoadedWeight, Is.EqualTo(5));

            box.AddPart(new HandlingPart { Weight = 4, Carryable = true });
            Assert.True(porter.TryQuote(Actor, box, ledger.Shelf, Zone, out var reweighed, out refusal), refusal);
            Assert.That(reweighed.LoadedWeight, Is.EqualTo(6));
            Assert.That(reweighed.Fare, Is.EqualTo(earlier.Fare));
            Assert.That(reweighed.Steps.Count, Is.EqualTo(earlier.Steps.Count));

            Assert.False(Act(ledger.ParentEntity, old.Command));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.Zero);
            Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(7));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Open));
            Assert.That(Zone.GetEntityPosition(box), Is.EqualTo((10, 11)));
            Assert.That(box.GetPart<LocalPorterReservationPart>(), Is.Null);
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(cargo));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(cargo.GetPart<StackerPart>().StackCount, Is.EqualTo(2));

            var fresh = HireRow(ledger);
            Assert.That(fresh.Command, Is.Not.EqualTo(old.Command));
            Assert.That(fresh.Hint, Does.Contain("6 lb boxed").And.Contain("2 lb loose"));
            Assert.True(Act(ledger.ParentEntity, fresh.Command));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Booked));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50 - reweighed.Fare));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.EqualTo(reweighed.Fare));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ClearingASolidCellLowersTheNextFareAndNeverRepricesABookedParcel(bool reblock)
        {
            var ledger = Arrange();
            Assert.True(Zone.MoveEntity(ledger.Shelf, 20, 10));
            var wall = Place("Wall", 15, 10);
            var stock = ledger.Box.GetPart<ContainerPart>().Contents.Single();
            var worker = ledger.Worker;
            var porter = worker.GetPart<LocalPorterPart>();
            var oldQuote = Hire(ledger);
            Assert.True(porter.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var intact, out var reason), reason);
            Assert.That(intact.Steps.Count, Is.EqualTo(9));
            Assert.That(intact.Fare, Is.EqualTo(6));

            var oldFactory = DestructionSystem.EntityFactoryRef;
            DestructionSystem.EntityFactoryRef = Factory;
            try
            {
                Assert.That(DestructionSystem.Damage(wall, 1, Actor, Zone), Is.EqualTo(DestroyVerdict.Damaged));
                Assert.That(Hire(ledger), Is.EqualTo(oldQuote));
                Assert.That(DestructionSystem.Damage(wall, 100, Actor, Zone), Is.EqualTo(DestroyVerdict.Destroyed));
            }
            finally { DestructionSystem.EntityFactoryRef = oldFactory; }

            Assert.That(Zone.GetCell(15, 10).Objects.Count(e => e.BlueprintName == "Rubble"), Is.EqualTo(1));
            Assert.That(Act(ledger.ParentEntity, oldQuote), Is.False);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
            Assert.True(porter.TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var open, out reason), reason);
            Assert.That(open.Steps.Count, Is.EqualTo(8));
            Assert.That(open.Fare, Is.EqualTo(5));
            Assert.That(open.LoadedWeight, Is.EqualTo(intact.LoadedWeight));
            Assert.True(Act(ledger.ParentEntity, Hire(ledger)));
            Assert.True(ledger.TryAct(Zone));
            if (reblock) Place("Wall", 15, 10);

            bool crossed = false;
            for (int i = 0; i < 16 && ledger.Phase != LocalPorterPhase.Delivered; i++)
            {
                Assert.True(ledger.TryAct(Zone));
                crossed |= Zone.GetEntityPosition(worker) == (15, 10);
            }
            Assert.That(crossed, Is.EqualTo(!reblock));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Delivered));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(45));
            Assert.That(TradeSystem.GetDrams(worker), Is.EqualTo(12));
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(ledger.Box));
            Assert.That(ledger.Box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(stock));
        }

        [Test]
        public void ABookedTransferHoldsRealCargoAndPaysOnceAtReceipt()
        {
            var ledger = Arrange();
            var box = ledger.Box;
            var stock = box.GetPart<ContainerPart>().Contents.Single();
            var command = Hire(ledger);
            Assert.That(Act(ledger.ParentEntity, command), Is.True);
            int fare = ledger.Fare;
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Booked));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50 - fare));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.EqualTo(fare));
            Assert.That(Zone.GetEntityPosition(box), Is.EqualTo((10, 11)));
            Assert.That(Act(ledger.ParentEntity, command), Is.False);
            Assert.That(InventorySystem.ExecuteCommand(new PickupCommand(box), Actor, Zone).Success, Is.False);
            Assert.That(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(box, stock), Actor, Zone).Success, Is.False);
            Assert.That(TradeSystem.CanBeTraded(box, Actor, ledger.Worker, "Sell"), Is.False);

            Assert.That(ledger.TryAct(Zone), Is.True);
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Carrying));
            Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(8));
            Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(ledger.Worker));

            WorkUntil(ledger, LocalPorterPhase.Delivered);
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(box));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(stock));
            Assert.That(stock.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(7 + fare));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.Zero);
            Assert.That(ledger.TryAct(Zone), Is.False);
            Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(7 + fare));
        }

        [Test]
        public void CommittedPorterDiagnosticsCorrelateOneOrderThroughItsActualPayout()
        {
            var expected = new[] { "PorterBooked", "PorterPickedUp", "PorterSettled" };
            var prior = Diag.Snapshot(Diag.BufferCapacity).Select(e => e.TraceId).ToHashSet();
            bool previous = Diag.IsChannelEnabled("ai");
            Diag.Entry[] Recorded() => Diag.Snapshot(Diag.BufferCapacity)
                .Where(e => !prior.Contains(e.TraceId) && e.Category == "ai" && expected.Contains(e.Kind)).ToArray();

            Diag.SetChannel("ai", true);
            try
            {
                var ledger = Arrange();
                var marker = ledger.ParentEntity;
                var box = ledger.Box;
                var shelf = ledger.Shelf;
                string command = Hire(ledger);
                Assert.True(UseGuides.Collect(marker, Zone, Zone.GetEntityCell(marker), Actor, new List<string>()));
                Assert.That(Hire(ledger), Is.EqualTo(command));
                Assert.That(Recorded(), Is.Empty, "Reading and quoting do not book or pay for a delivery.");

                var failure = new FiftyWorldThrowAfterPart();
                Actor.AddPart(failure);
                try { Assert.False(Act(marker, command)); }
                finally { Actor.RemovePart(failure); }
                Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Open));
                Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
                Assert.That(TradeSystem.GetDrams(marker), Is.Zero);
                Assert.That(Recorded(), Is.Empty, "A rolled-back booking publishes no committed record.");

                Assert.True(Act(marker, command));
                string order = ledger.OrderID;
                int fare = ledger.Fare;
                Assert.That(order, Is.Not.Null.And.Not.Empty);
                void AssertCommits(int count)
                {
                    var records = Recorded();
                    Assert.That(records.Select(r => r.Kind), Is.EqualTo(expected.Take(count)));
                    foreach (var record in records)
                    {
                        var payload = UnityEngine.JsonUtility.FromJson<PorterTrace>(record.PayloadJson);
                        Assert.That(payload.orderId, Is.EqualTo(order), record.Kind);
                        Assert.That(payload.boxId, Is.EqualTo(box.ID), record.Kind);
                        Assert.That(payload.shelfId, Is.EqualTo(shelf.ID), record.Kind);
                    }
                }

                Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50 - fare));
                Assert.That(TradeSystem.GetDrams(marker), Is.EqualTo(fare));
                Assert.False(Act(marker, command));
                AssertCommits(1);

                Assert.True(ledger.TryAct(Zone));
                Assert.That(box.GetPart<PhysicsPart>().InInventory, Is.SameAs(ledger.Worker));
                Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(8));
                Assert.That(TradeSystem.GetDrams(marker), Is.EqualTo(fare - 1));
                AssertCommits(2);

                WorkUntil(ledger, LocalPorterPhase.Delivered);
                Assert.That(shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(box));
                Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50 - fare));
                Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(7 + fare));
                Assert.That(TradeSystem.GetDrams(marker), Is.Zero);
                Assert.False(ledger.TryAct(Zone));
                AssertCommits(3);
            }
            finally { Diag.SetChannel("ai", previous); }
        }

        [System.Serializable]
        private sealed class PorterTrace
        {
            public string orderId = "";
            public string boxId = "";
            public string shelfId = "";
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ActiveDeliveryKeepsExamineOnXAtTheMarker(bool afterPickup)
        {
            var ledger = Arrange();
            var marker = ledger.ParentEntity;
            var cell = Zone.GetEntityCell(marker);
            cell.IsVisible = cell.Explored = true;
            Assert.True(Act(marker, Hire(ledger)));
            if (afterPickup) Assert.True(ledger.TryAct(Zone));
            var rows = WorldMenuLayout.Target(marker, cell, Actor);
            var keys = CavesOfOoo.Rendering.MenuShortcutMap.ForActions(rows);
            string cancelCommand = Cancel(ledger);
            int examine = rows.FindIndex(row => row.Command == "Examine");
            int cancel = rows.FindIndex(row => row.Command == cancelCommand);
            Assert.GreaterOrEqual(examine, 0);
            Assert.GreaterOrEqual(cancel, 0);
            Assert.AreEqual('x', keys[examine]);
            Assert.AreEqual('r', keys[cancel]);
            Assert.AreEqual(ActionTime.Free, rows[cancel].Time);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CancellationRefundsOnlyUnearnedFareAndReleasesTheSameBox(bool afterPickup)
        {
            var ledger = Arrange();
            var box = ledger.Box;
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
            if (afterPickup) Assert.That(ledger.TryAct(Zone), Is.True);

            Assert.That(Act(ledger.ParentEntity, Cancel(ledger)), Is.True);
            if (afterPickup) WorkUntil(ledger, LocalPorterPhase.Cancelled);
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Cancelled));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(afterPickup ? 49 : 50));
            Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(afterPickup ? 8 : 7));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.Zero);
            Assert.That(Zone.GetEntityPosition(box), Is.EqualTo((10, 11)));
            Assert.That(InventorySystem.ExecuteCommand(new PickupCommand(box), Actor, Zone).Success, Is.True);
        }

        [Test]
        public void AFullReceiverPausesWithTheLoadedBoxAndNoFinalPayment()
        {
            var ledger = Arrange();
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
            Assert.That(ledger.TryAct(Zone), Is.True);
            var obstacle = Factory.CreateEntity("LiningClayParcel");
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().AddItem(obstacle), Is.True);
            for (int i = 0; i < 36; i++) ledger.TryAct(Zone);
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Carrying));
            Assert.That(ledger.Box.GetPart<PhysicsPart>().InInventory, Is.SameAs(ledger.Worker));
            Assert.That(TradeSystem.GetDrams(ledger.Worker), Is.EqualTo(8));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.EqualTo(ledger.Fare - 1));
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().RemoveItem(obstacle), Is.True);
            WorkUntil(ledger, LocalPorterPhase.Delivered);
        }

        [Test]
        public void MovedReceiverReturnsTheParcelInsteadOfDeliveringElsewhere()
        {
            var ledger = Arrange();
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
            Assert.That(ledger.TryAct(Zone), Is.True);
            Assert.That(Zone.MoveEntity(ledger.Shelf, 20, 10), Is.True);
            WorkUntil(ledger, LocalPorterPhase.Cancelled);
            Assert.That(Zone.GetEntityPosition(ledger.Box), Is.EqualTo((10, 11)));
            Assert.That(ledger.Shelf.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(49));
        }

        [Test]
        public void AnIncapacitatedWorkerPausesWithoutLosingTheOrder()
        {
            var ledger = Arrange();
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
            Assert.That(ledger.TryAct(Zone), Is.True);
            var here = Zone.GetEntityPosition(ledger.Worker);
            Assert.That(ledger.Worker.ApplyEffect(new RootedEffect(), Actor, Zone), Is.True);
            Assert.That(ledger.TryAct(Zone), Is.False);
            Assert.That(Zone.GetEntityPosition(ledger.Worker), Is.EqualTo(here));
            Assert.That(ledger.Box.GetPart<PhysicsPart>().InInventory, Is.SameAs(ledger.Worker));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.EqualTo(ledger.Fare - 1));
            ledger.Worker.RemoveEffect<RootedEffect>();
            WorkUntil(ledger, LocalPorterPhase.Delivered);
        }

        [Test]
        public void AnInactiveZoneCannotMoveOrSettleTheCarrier()
        {
            Assert.That(Zone.RemoveEntity(Actor), Is.True);
            Zone = new Zone("Overworld.11.10.0");
            Assert.That(Zone.AddEntity(Actor, 10, 10), Is.True);
            var ledger = Arrange();
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.SetActiveZone(Zone);
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
            Assert.That(ledger.TryAct(Zone), Is.True);
            var here = Zone.GetEntityPosition(ledger.Worker);
            manager.SetActiveZone(new Zone("Overworld.11.11.0"));
            Assert.That(ledger.TryAct(Zone), Is.False);
            Assert.That(Zone.GetEntityPosition(ledger.Worker), Is.EqualTo(here));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Carrying));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.EqualTo(ledger.Fare - 1));
            manager.SetActiveZone(Zone);
            WorkUntil(ledger, LocalPorterPhase.Delivered);
        }

        [Test]
        public void ADeadPorterReleasesTheActualSpillAndRefundsOnce()
        {
            var ledger = Arrange();
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
            Assert.That(ledger.TryAct(Zone), Is.True);
            ledger.Worker.GetStat("Hitpoints").BaseValue = 0;
            CombatSystem.HandleDeath(ledger.Worker, null, Zone);
            LocalPorterLedgerPart.Reconcile(Actor, Zone);
            LocalPorterLedgerPart.Reconcile(Actor, Zone);
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Failed));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(49));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.Zero);
            var box = ledger.Box;
            var holder = box.GetPart<PhysicsPart>().InInventory;
            Assert.That(holder == null ? Zone.GetEntityCell(box) != null : holder.GetPart<ContainerPart>()?.Contents.Contains(box) == true, Is.True);
            Assert.That(LocalPorterReservationPart.Blocks(box), Is.False);
            Assert.That(box.GetPart<ContainerPart>().Contents.Count, Is.EqualTo(1));
        }

        [Test]
        public void AChangedLoadRefusesTheStaleOfferWithoutTakingMoney()
        {
            var ledger = Arrange();
            string command = Hire(ledger);
            var stored = ledger.Box.GetPart<ContainerPart>().Contents.Single();
            stored.GetPart<StackerPart>().StackCount = 1;
            Assert.That(Act(ledger.ParentEntity, command), Is.False);
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Open));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.Zero);
            Assert.That(LocalPorterReservationPart.Blocks(ledger.Box), Is.False);
        }

        [Test]
        public void AStaleQuoteCannotRebookIdenticalCargoAfterCancellation()
        {
            var ledger = Arrange();
            string oldQuote = Hire(ledger);
            Assert.That(Act(ledger.ParentEntity, oldQuote), Is.True);
            Assert.That(Act(ledger.ParentEntity, Cancel(ledger)), Is.True);

            Assert.That(Act(ledger.ParentEntity, oldQuote), Is.False);
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Cancelled));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.Zero);
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
        }

        [Test]
        public void AStaleCancellationCannotCancelTheNextBooking()
        {
            var ledger = Arrange();
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
            string oldCancellation = Cancel(ledger);
            Assert.That(Act(ledger.ParentEntity, oldCancellation), Is.True);
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
            string currentID = ledger.OrderID;

            Assert.That(Act(ledger.ParentEntity, oldCancellation), Is.False);
            Assert.That(ledger.OrderID, Is.EqualTo(currentID));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Booked));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(50 - ledger.Fare));
            Assert.That(TradeSystem.GetDrams(ledger.ParentEntity), Is.EqualTo(ledger.Fare));
            Assert.That(LocalPorterReservationPart.Blocks(ledger.Box), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FreshContinueKeepsTheSingleBoxAndTheAgreedEscrow(bool carryBeforeSave)
        {
            Assert.That(Zone.RemoveEntity(Actor), Is.True);
            Zone = new Zone("Overworld.11.10.0");
            Assert.That(Zone.AddEntity(Actor, 10, 10), Is.True);
            var ledger = Arrange();
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.SetActiveZone(Zone);
            Assert.That(Act(ledger.ParentEntity, Hire(ledger)), Is.True);
            if (carryBeforeSave)
            {
                Assert.That(AIBoredEvent.Check(ledger.Worker), Is.False);
                Assert.That(AIBoredEvent.Check(ledger.Worker), Is.False);
            }
            string boardID = ledger.ParentEntity.ID, boxID = ledger.Box.ID, orderID = ledger.OrderID;
            int fare = ledger.Fare;
            using var stream = new MemoryStream();
            GameSessionState.Capture("local-porter", "porter-order", manager, null, Actor).Save(new SaveWriter(stream));
            stream.Position = 0;
            var saved = GameSessionState.Load(new SaveReader(stream, Factory));
            Zone = saved.ZoneManager.ActiveZone;
            Actor = saved.Player;
            var fresh = Zone.GetReadOnlyEntities().Single(e => e.ID == boardID).GetPart<LocalPorterLedgerPart>();
            Assert.That(fresh.Phase, Is.EqualTo(carryBeforeSave ? LocalPorterPhase.Carrying : LocalPorterPhase.Booked));
            Assert.That(fresh.OrderID, Is.EqualTo(orderID));
            Assert.That(fresh.Payer, Is.SameAs(Actor));
            Assert.That(fresh.Box.ID, Is.EqualTo(boxID));
            Assert.That(fresh.Box.GetPart<LocalPorterReservationPart>().Ledger, Is.SameAs(fresh.ParentEntity));
            Assert.That(TradeSystem.GetDrams(fresh.ParentEntity), Is.EqualTo(fare - (carryBeforeSave ? 1 : 0)));
            WorkUntil(fresh, LocalPorterPhase.Delivered);
            Assert.That(TradeSystem.GetDrams(fresh.Worker), Is.EqualTo(7 + fare));
            Assert.That(fresh.Shelf.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(fresh.Box));
            Assert.That(LocalPorterReservationPart.Blocks(fresh.Box), Is.False);
        }

        [Test]
        public void PorterLessonUsesThePackedBoxThenFindsATileInReachOfBothParticipants()
        {
            Zone.ZoneID = GleanersDistrict.SurfaceID;
            var ledger = Arrange();
            ledger.ParentEntity.BlueprintName = "GleanersLoadingMarker";
            for (int x = 8; x <= 12; x++)
            for (int y = 8; y <= 12; y++)
                Zone.GetCell(x,y).IsVisible = Zone.GetCell(x,y).Explored = true;
            var lesson = GuidedLesson.All.Single(entry => entry.Id == GuidedLesson.Freight);
            Assert.That(lesson.Next(Actor).Direction, Does.Contain("Everything here, clay loading marker, then Hire porter"));
            Assert.True(Zone.MoveEntity(Actor, 9, 11));
            var stand = lesson.Next(Actor);
            Assert.That(stand.Direction, Does.Contain("beside both"));
            Assert.That(SpatialQuery.DistanceToCell(Zone, ledger.Worker, stand.Target.X, stand.Target.Y), Is.LessThanOrEqualTo(1));
            Assert.That(SpatialQuery.DistanceToCell(Zone, ledger.ParentEntity, stand.Target.X, stand.Target.Y), Is.LessThanOrEqualTo(1));
        }

        private LocalPorterLedgerPart Arrange()
        {
            var board = Place("Signpost", 10, 11);
            var parcel = Place("LiningClayParcel", 10, 11);
            var shelf = Place("LiningClayReceivingShelf", 19, 10);
            var worker = Place("Creature", 11, 10);
            worker.SetTag("Faction", "Villagers");
            worker.GetStat("Hitpoints").BaseValue = 20;
            worker.GetStat("Strength").BaseValue = 16;
            worker.GetPart<BrainPart>().Passive = true;
            worker.GetPart<BrainPart>().Staying = true;
            worker.GetPart<BrainPart>().Wanders = false;
            worker.AddPart(new LocalPorterPart { Ledger = board });
            var ledger = new LocalPorterLedgerPart { Worker = worker, Box = parcel, Shelf = shelf };
            board.AddPart(ledger);
            var clay = Carry("PreparedLiningClay");
            clay.GetPart<StackerPart>().StackCount = 2;
            Assert.That(InventorySystem.ExecuteCommand(new PutInContainerCommand(parcel, clay), Actor, Zone).Success, Is.True);
            TradeSystem.SetDrams(Actor, 50);
            TradeSystem.SetDrams(worker, 7);
            return ledger;
        }

        private InventoryAction HireRow(LocalPorterLedgerPart ledger) =>
            Actions(ledger.ParentEntity).Single(a => a.Command.StartsWith(LocalPorterLedgerPart.HirePrefix));

        private InventoryAction SavedWalkChoice(LocalPorterLedgerPart ledger, string routeName) =>
            Actions(ledger.ParentEntity).SingleOrDefault(row =>
                row.Command.StartsWith("LocalPorterHireVia:saved:", StringComparison.Ordinal)
                && row.Command.Contains($":{Uri.EscapeDataString(routeName)}:", StringComparison.Ordinal));

        private InventoryAction RememberedWalkChoice(LocalPorterLedgerPart ledger) =>
            Actions(ledger.ParentEntity).SingleOrDefault(row =>
                row.Command.StartsWith("LocalPorterHireVia:remembered:", StringComparison.Ordinal));

        private RecordedRoute RecordRidgeWalk(string name = "ridge")
        {
            Assert.True(Zone.MoveEntity(Actor, 11, 9));
            Assert.True(RouteRecording.Start(Actor, Zone));
            for (int x = 12; x <= 18; x++)
            {
                Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
                if (x == 13) Assert.True(RouteRecording.MarkRequired(Actor, Zone));
            }
            Assert.True(RouteRecording.Save(Actor, Zone, name));
            Assert.True(Zone.MoveEntity(Actor, 10, 10));
            return RouteRecording.Get(Actor).Saved.Single();
        }

        private void ResetDelivery(LocalPorterLedgerPart ledger)
        {
            Assert.True(Zone.MoveEntity(Actor, 18, 9));
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(ledger.Shelf, ledger.Box), Actor, Zone).Success);
            Assert.True(Zone.MoveEntity(Actor, 10, 11));
            Assert.True(InventorySystem.Drop(Actor, ledger.Box, Zone));
            Assert.True(Zone.MoveEntity(Actor, 10, 10));
            Assert.True(Zone.MoveEntity(ledger.Worker, 11, 10));
        }

        private LocalPorterLedgerPart ContinueOrder(OverworldZoneManager manager, LocalPorterLedgerPart ledger)
        {
            string board = ledger.ParentEntity.ID;
            using var stream = new MemoryStream();
            GameSessionState.Capture("route-sources", "porter-order", manager, null, Actor).Save(new SaveWriter(stream));
            stream.Position = 0;
            var saved = GameSessionState.Load(new SaveReader(stream, Factory));
            Zone = saved.ZoneManager.ActiveZone;
            Actor = saved.Player;
            return Zone.GetReadOnlyEntities().Single(entity => entity.ID == board).GetPart<LocalPorterLedgerPart>();
        }

        private LocalPorterLedgerPart ArrangeWithSoftWalk()
        {
            var ledger = Arrange();
            for (int x = 10; x <= 18; x++)
            for (int y = 9; y <= 11; y++)
            {
                var cell = Zone.GetCell(x, y);
                cell.IsVisible = cell.Explored = true;
                var ground = Place("Grass", x, y);
                if (y == 10 && x is >= 12 and <= 17)
                    ground.AddPart(new WalkingFootingPart { ExtraStepEnergy = 500 });
            }
            return ledger;
        }

        private string Hire(LocalPorterLedgerPart ledger) => HireRow(ledger).Command;

        private string Cancel(LocalPorterLedgerPart ledger) =>
            Actions(ledger.ParentEntity).Single(a => a.Command.StartsWith(LocalPorterLedgerPart.CancelPrefix)).Command;

        private void WorkUntil(LocalPorterLedgerPart ledger, LocalPorterPhase target)
        {
            for (int i = 0; i < 38 && ledger.Phase != target; i++) ledger.TryAct(Zone);
            Assert.That(ledger.Phase, Is.EqualTo(target));
        }
    }
}
