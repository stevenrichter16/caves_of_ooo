using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CargoSledTests : FiftyWorldFixture
    {
        CavesOfOoo.Data.EntityFactory oldForge;
        [SetUp] public void ReadySled()
        {
            oldForge=ForgePart.Factory;ForgePart.Factory=Factory;MaterialProcessRegistry.ResetForTests();
            Actor.GetStat("Strength").BaseValue=18;
            Actor.GetStat("Speed").BaseValue=100;
            foreach(var cell in Zone.Cells){cell.IsVisible=true;cell.Explored=true;}
        }
        [TearDown] public void RestoreSledStatics(){ForgePart.Factory=oldForge;MaterialProcessRegistry.ResetForTests();}
        Entity Sled()=>Carry("CargoSled");
        Entity Load(string name="FallenBeam")=>Place(name);
        void Fit(Entity sled)=>Assert.True(Act(sled,Choice(sled,"FitCargoSled|")));
        string Status(Entity load)
        {
            var lines = new System.Collections.Generic.List<string>();
            StateReader.CollectMenuStatus(load, Zone, Zone.GetEntityCell(load), Actor, lines);
            return string.Join(" ", lines);
        }

        [Test]
        public void EveryFreightPropNamesItsActualGripAndSpeedBeforeTakingHold()
        {
            foreach (var (name, weight, threshold) in HaulableContentTests.Haulables)
            {
                var load = Load(name);
                var cell = Zone.GetEntityCell(load);
                Actor.GetStat("Strength").BaseValue = threshold - 1;
                string weak = Status(load);
                Assert.That(weak, Does.Contain($"Requires Strength {threshold}").And.Contain($"You have {threshold-1}"), name);
                Assert.False(Actions(load).Any(a => a.Command == HandlingPart.HaulCommand), name);
                Assert.That(weak.Contains("fixed shut"), Is.EqualTo(name == "StoneCoffer"));
                Assert.That(weak.Contains("barrel is sealed"), Is.EqualTo(name == "HaulBarrel"));
                Actor.GetStat("Strength").BaseValue = threshold;
                string ready = Status(load);
                Assert.That(ready, Does.Contain($"Haul weight: {weight} lb").And.Contain($"Requires Strength {threshold}"), name);
                Assert.That(ExamineDocumentBuilder.BuildWorld(load, Zone, cell, Actor).ToPlainText(), Does.Contain(ready), name);
                Assert.True(Actions(load).Any(a => a.Command == HandlingPart.HaulCommand), name);
                Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(100));
                Assert.That(DragSystem.TryGrab(Actor, load, Zone), Is.EqualTo(DragVerdict.Ok));
                int speed = Actor.GetStatValue("Speed");
                Assert.That(ready, Does.Contain($"Speed 100 to {speed}"), name);
                Assert.That(Status(load), Does.Contain($"Speed reduced by {100-speed}").And.Not.Contain("Speed 100 to"), name);
                DragSystem.Release(Actor);
                Assert.That(Status(load), Is.EqualTo(ready), name);
                Assert.True(Zone.RemoveEntity(load));
            }
        }

        [Test]
        public void SledChoiceAndFittedReaderAccountForSixPoundsAndTheSpeedFloor()
        {
            var load = Load("StoneCoffer");
            var sled = Sled();
            Actor.GetStat("Strength").BaseValue = 14;
            Assert.False(Actions(sled).Any(a => a.Command.StartsWith("FitCargoSled|")));
            Actor.GetStat("Strength").BaseValue = 15;
            Assert.That(Actions(sled).Single(a => a.Command.StartsWith("FitCargoSled|")).Hint,
                Does.Contain("Speed 56 without").And.Contain("77 with"));
            Fit(sled);
            Assert.That(Status(load), Does.Contain("116 lb").And.Contain("Strength 15").And.Contain("Speed 100 to 77"));
            sled.ApplyEffect(new BrokenEffect());
            Assert.That(Status(load), Does.Contain("116 lb").And.Contain("Speed 100 to 54"));
            var speed = Actor.GetStat("Speed");
            speed.BaseValue = 30;
            Assert.That(speed.Min, Is.EqualTo(25));
            Assert.That(Status(load), Does.Contain("Speed 30 to 25"));
            Assert.That(DragSystem.TryGrab(Actor, load, Zone), Is.EqualTo(DragVerdict.Ok));
            Assert.That(speed.Value, Is.EqualTo(25));
            Assert.That(Status(load), Does.Contain("Speed reduced by 5"));
            DragSystem.Release(Actor);
            Assert.That(speed.Value, Is.EqualTo(30));
            speed.Min = 0;
            Assert.That(Status(load), Does.Contain("Speed 30 to 20"));
            speed.BaseValue = speed.Max + 60;
            Assert.That(Status(load), Does.Contain("Speed unchanged"));
        }

        [Test]
        public void RealContainersKeepStorageAndLegacyFreightCannotOfferAnImpossibleThrow()
        {
            var locker = Load("SoddenWorksLocker");
            locker.AddPart(new HandlingPart { Weight = 40, Carryable = false });
            locker.AddPart(new ContainerLoadPart());
            var box = locker.GetPart<ContainerPart>();
            var cord = Factory.CreateEntity("KnotflaxCord");
            Assert.True(box.AddItem(cord));
            Assert.That(Status(locker), Does.Contain($"Haul weight: {40+HandlingService.GetWeight(cord)} lb").And.Not.Contain("fixed shut"));
            Assert.True(CellMenu(11,10).Any(a => a.Command == HandlingPart.HaulCommand));
            Assert.False(CellMenu(11,10).Any(a => a.Command == "Throw"));
            box.Locked = true;
            Assert.That(Status(locker), Does.Not.Contain("Haul weight:"));
            box.Locked = false;
            cord.GetPart<PhysicsPart>().InInventory = Actor;
            Assert.That(Status(locker), Does.Not.Contain("Haul weight:"));
            var loose = Place("Bone", 10,11);
            if (!loose.HasPart<HandlingPart>()) loose.AddPart(new HandlingPart());
            Assert.True(Actions(loose).Any(a => a.Command == "Throw"));
            Assert.That(Status(loose), Does.Not.Contain("Haul weight:"));
        }

        [Test]
        public void PileNamesNoFreightCostUntilTheTravelerSelectsTheLoadRatherThanTheSled()
        {
            var load = Load();
            var sled = Sled();
            Fit(sled);
            var cell = Zone.GetEntityCell(load);
            Assert.True(WorldInteractionSystem.IsPileCell(cell, Actor));
            var root = new UnityEngine.GameObject("sled menu");
            try
            {
                var menu = root.AddComponent<CavesOfOoo.Rendering.WorldActionMenuUI>();
                var status = typeof(CavesOfOoo.Rendering.WorldActionMenuUI).GetField("_statusLines",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                string Read() => string.Join(" ", (System.Collections.Generic.List<string>)status.GetValue(menu));
                menu.Open(Actor, load, cell, WorldInteractionSystem.GatherActions(load, Actor), Zone, isPileSummary:true);
                Assert.That(Read(), Does.Not.Contain("Haul weight:"));
                menu.Open(Actor, load, cell, WorldInteractionSystem.BuildTargetPickerActions(cell, Actor), Zone);
                Assert.True(menu.IsTargetPicker);
                Assert.That(Read(), Does.Not.Contain("Haul weight:"));
                menu.Open(Actor, sled, cell, WorldInteractionSystem.GatherActions(sled, Actor), Zone);
                Assert.That(Read(), Does.Not.Contain("Haul weight:"));
                menu.Open(Actor, load, cell, WorldInteractionSystem.GatherActions(load, Actor), Zone);
                Assert.That(Read(), Does.Contain("Haul weight: 66 lb").And.Contain("Speed 100 to 87"));
                load.GetPart<RenderPart>().Visible = false;
                menu.Open(Actor, load, cell, WorldInteractionSystem.GatherActions(load, Actor), Zone);
                Assert.That(Read(), Does.Not.Contain("Haul weight:"));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void TheNearEndOfTheActualThreeCellPipeReportsOneHaulCost()
        {
            var zone = new Zone(MultiCellPilotRuntime.ZoneID);
            Assert.True(MultiCellPilotRuntime.Ensure(zone, Factory));
            var pipe = MultiCellPilotRuntime.FindOwner(zone, "movable-copper-pipe");
            var viewer = Factory.CreateEntity("Player");
            viewer.GetStat("Strength").BaseValue = 16;
            viewer.GetStat("Speed").BaseValue = 100;
            Assert.True(zone.AddEntity(viewer, 71, 3));
            var near = zone.GetCell(70, 3);
            var far = zone.GetCell(68, 3);
            near.Explored = near.IsVisible = far.Explored = far.IsVisible = true;
            var notes = new System.Collections.Generic.List<string>();
            StateReader.CollectMenuStatus(pipe, zone, far, viewer, notes);
            Assert.That(notes, Is.Empty);
            StateReader.CollectMenuStatus(pipe, zone, near, viewer, notes);
            Assert.That(notes.Single(), Does.Contain("60 lb").And.Contain("Strength 8").And.Contain("Speed 100 to 76"));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(viewer, pipe, zone));
            Assert.AreEqual(76, viewer.GetStatValue("Speed"));
        }

        [Test]
        public void AHiddenLoadCannotBeIdentifiedOrFittedFromAnEarlierSledChoice()
        {
            var load = Load();
            var sled = Sled();
            var command = Choice(sled, "FitCargoSled|");
            load.GetPart<RenderPart>().Visible = false;
            Assert.That(Status(load), Is.Empty);
            Assert.False(Actions(sled).Any(a => a.Command.StartsWith("FitCargoSled|")));
            Assert.False(Act(sled, command));
            Assert.True(Pack.Objects.Contains(sled));
            Assert.False(load.HasPart<SledLoadPart>());
        }

        [Test]
        public void LockedCargoDoesNotDiscloseTheWeightThroughTheSledComparison()
        {
            var locker = Load("SoddenWorksLocker");
            locker.AddPart(new HandlingPart { Weight = 40, Carryable = false });
            locker.AddPart(new ContainerLoadPart());
            var box = locker.GetPart<ContainerPart>();
            Assert.True(box.AddItem(Factory.CreateEntity("SalvagedTimber")));
            var sled = Sled();
            Assert.That(Actions(sled).Single(a => a.Command.StartsWith("FitCargoSled|")).Hint, Does.Contain("Speed"));
            box.Locked = true;
            Assert.That(Status(locker), Does.Not.Contain("Haul weight:"));
            Assert.False(Actions(sled).Any(a => a.Command.StartsWith("FitCargoSled|") && a.Hint.Contains("Speed")));
        }

        [TestCase("Crate", 72, true)]
        [TestCase("WovenBasket", 35, false)]
        public void FieldContainersKeepTheirDistinctAuthoredWeightRules(string name, int shell, bool loaded)
        {
            Entity load;
            if (name == "WovenBasket")
            {
                var field = new Zone(MorrowfastExpedition.FieldZoneId);
                Assert.True(field.AddEntity(Factory.CreateEntity("Grass"), 0, 0));
                Assert.True(MorrowfastExpedition.TryInstall(field, Factory));
                load = field.GetAllEntities().Single(e => e.ID == MorrowfastExpedition.CacheId);
                Assert.AreEqual(MorrowfastExpedition.ParcelId, load.GetPart<ContainerPart>().Contents.Single().ID);
                Assert.True(field.RemoveEntity(load));
                Assert.True(Zone.AddEntity(load, 11, 10));
            }
            else
            {
                load = Load(name);
                load.GetPart<PhysicsPart>().Takeable = false;
                load.AddPart(new HandlingPart { Weight = shell, Carryable = false, Throwable = false });
                if (loaded) load.AddPart(new ContainerLoadPart());
                Assert.True(load.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("KnotflaxCord")));
            }
            int expected = loaded ? shell + 1 : shell;
            Assert.That(Status(load), Does.Contain($"Haul weight: {expected} lb").And.Not.Contain("sealed"));
            Assert.That(DragRules.WeightOf(load), Is.EqualTo(expected));
            Assert.That(DragSystem.TryGrab(Actor, load, Zone), Is.EqualTo(DragVerdict.Ok));
            Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(100 - expected * 4 / 10));
        }

        [Test]
        public void HiddenDistantLivingReservedOrOccupiedFreightNeverPromisesAFreeGrip()
        {
            var load = Load();
            var cell = Zone.GetEntityCell(load);
            cell.IsVisible = false;
            Assert.That(Status(load), Is.Empty);
            cell.IsVisible = true;
            Assert.That(Status(Place("MillStone", 15,10)), Is.Empty);
            var holder = Place("Player", 11,11);
            holder.GetStat("Strength").BaseValue = 18;
            Assert.That(DragSystem.TryGrab(holder, load, Zone), Is.EqualTo(DragVerdict.Ok));
            Assert.That(Status(load), Does.Contain("Already being hauled").And.Not.Contain("Speed"));
            Assert.False(Actions(load).Any(a => a.Command == HandlingPart.HaulCommand));
            DragSystem.Release(holder);
            var other = Place("HaulBarrel", 10,11);
            Assert.That(DragSystem.TryGrab(Actor, other, Zone), Is.EqualTo(DragVerdict.Ok));
            Assert.That(Status(load), Does.Contain("Let go").And.Not.Contain("Speed"));
            DragSystem.Release(Actor);
            load.Tags["Creature"] = "";
            Assert.That(Status(load), Is.Empty);
            load.Tags.Remove("Creature");
            load.AddPart(new LocalPorterReservationPart());
            Assert.That(Status(load), Is.Empty);
        }
        static Entity Link(Entity owner,string part,string field)
        {var p=owner.GetPart(part);Assert.NotNull(p,part);return (Entity)p.GetType().GetField(field).GetValue(p);}

        [Test] public void OrdinaryBeamRetainsItsExistingHaulWeightAndPenalty()
        {
            var load=Load();Assert.AreEqual(60,HandlingService.GetWeight(load));
            Assert.AreEqual(DragVerdict.Ok,DragRules.CanDrag(Actor,load));
            Assert.AreEqual(24,DragSystem.PenaltyFor(load));
            Assert.AreEqual(DragVerdict.Ok,DragSystem.TryGrab(Actor,load,Zone));
            Assert.AreEqual(76,Actor.GetStatValue("Speed"));DragSystem.Release(Actor);
            Assert.AreEqual(100,Actor.GetStatValue("Speed"));
        }
        [Test] public void ExistingBlockerStillStopsOrdinaryLoadFollowing()
        {
            var load=Load();Assert.AreEqual(DragVerdict.Ok,DragSystem.TryGrab(Actor,load,Zone));
            var wall=Place("StoneWall",10,10);
            Assert.True(MovementSystem.ForceMoveTo(Actor,Zone,9,10));
            Assert.AreSame(Zone.GetCell(11,10),Zone.GetEntityCell(load));Assert.False(DragSystem.IsDragging(Actor));
            Assert.AreEqual(100,Actor.GetStatValue("Speed"));
        }
        [Test] public void FittingSledKeepsBothPhysicalOwnersAndCountsItsMass()
        {
            var load=Load();var sled=Sled();string id=sled.ID;Fit(sled);
            Assert.AreEqual(id,sled.ID);Assert.AreSame(Zone.GetEntityCell(load),Zone.GetEntityCell(sled));
            Assert.False(Pack.Objects.Contains(sled));Assert.False(sled.GetPart<PhysicsPart>().Takeable);
            Assert.AreSame(load,Link(sled,"CargoSled","Load"));Assert.AreSame(sled,Link(load,"SledLoad","Sled"));
            Assert.AreEqual(66,HandlingService.GetWeight(load));Assert.AreEqual(13,DragSystem.PenaltyFor(load));
        }
        [Test] public void FittedSledChangesSpeedAndFollowsTheSameLoad()
        {
            var load=Load();var sled=Sled();Fit(sled);
            Assert.AreEqual(DragVerdict.Ok,DragSystem.TryGrab(Actor,load,Zone));Assert.AreEqual(87,Actor.GetStatValue("Speed"));
            Assert.True(MovementSystem.ForceMoveTo(Actor,Zone,9,10));
            Assert.AreSame(Zone.GetCell(10,10),Zone.GetEntityCell(load));Assert.AreSame(Zone.GetEntityCell(load),Zone.GetEntityCell(sled));
            DragSystem.Release(Actor);Assert.AreEqual(100,Actor.GetStatValue("Speed"));
        }

        [Test]
        public void TheOldLetGoRowCannotReleaseADifferentFittedLoad()
        {
            var load = Load("GleanersTimberPallet");
            var sled = Sled();
            Fit(sled);
            var oldLoad = Place("FallenBeam", 11, 11);
            Assert.That(DragSystem.TryGrab(Actor, oldLoad, Zone), Is.EqualTo(DragVerdict.Ok));
            var stale = Actions(oldLoad).Single(row => row.Command == HandlingPart.ReleaseCommand);
            Assert.True(DragSystem.Release(Actor));
            Assert.That(DragSystem.TryGrab(Actor, load, Zone), Is.EqualTo(DragVerdict.Ok));
            var attachedCell = Zone.GetEntityCell(load);
            int speed = Actor.GetStatValue("Speed");

            Assert.False(Act(oldLoad, stale.Command));
            Assert.AreSame(load, DragSystem.GetDragged(Actor));
            Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(speed));
            Assert.AreSame(attachedCell, Zone.GetEntityCell(load));
            Assert.AreSame(attachedCell, Zone.GetEntityCell(sled));

            var current = Actions(load).Single(row => row.Command == HandlingPart.ReleaseCommand);
            Assert.That(current.Hint, Does.Contain("fitted sled"));
            Assert.That(current.Time, Is.EqualTo(ActionTime.Free));
            Assert.True(Act(load, current.Command));
            Assert.Null(DragSystem.GetDragged(Actor));
            Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(100));
            Assert.AreSame(attachedCell, Zone.GetEntityCell(load));
            Assert.AreSame(attachedCell, Zone.GetEntityCell(sled));
            Assert.AreSame(load, Link(sled, "CargoSled", "Load"));
            Assert.AreSame(sled, Link(load, "SledLoad", "Sled"));
        }

        [TestCase("SoddenWorksLocker", 40)]
        [TestCase("Crate", 72)]
        public void LetGoLeavesOriginalStockWithTheFittedContainer(string blueprint, int shellWeight)
        {
            var load = Load(blueprint);
            load.AddPart(new HandlingPart { Weight = shellWeight, Carryable = false });
            load.AddPart(new ContainerLoadPart());
            var contents = load.GetPart<ContainerPart>();
            var stock = Factory.CreateEntity("SalvagedTimber");
            stock.GetPart<StackerPart>().StackCount = 2;
            Assert.True(contents.AddItem(stock));
            var sled = Sled();
            Fit(sled);
            Assert.That(DragSystem.TryGrab(Actor, load, Zone), Is.EqualTo(DragVerdict.Ok));
            Assert.True(MovementSystem.TryMoveTo(Actor, Zone, 9, 10));
            var cell = Zone.GetCell(10, 10);
            int tick = Clock.TickCount;

            Assert.True(Act(load, Choice(load, HandlingPart.ReleaseCommand)));

            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.Null(DragSystem.GetDragged(Actor));
            Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(100));
            Assert.AreSame(cell, Zone.GetEntityCell(load));
            Assert.AreSame(cell, Zone.GetEntityCell(sled));
            Assert.AreSame(stock, contents.Contents.Single());
            Assert.AreSame(load, stock.GetPart<PhysicsPart>().InInventory);
            Assert.That(stock.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
        }

        [Test]
        public void InterruptedLetGoKeepsTheGripAndItsSpeedPenalty()
        {
            var load = Load();
            var sled = Sled();
            Fit(sled);
            Assert.That(DragSystem.TryGrab(Actor, load, Zone), Is.EqualTo(DragVerdict.Ok));
            int speed = Actor.GetStatValue("Speed");
            FailAfter();

            Assert.False(Act(load, Choice(load, HandlingPart.ReleaseCommand)));

            Assert.AreSame(load, DragSystem.GetDragged(Actor));
            Assert.AreSame(Actor, DragSystem.GetDragger(load));
            Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(speed));
            Assert.AreSame(Zone.GetEntityCell(load), Zone.GetEntityCell(sled));
        }

        [Test] public void SledDoesNotMakeTooHeavyMillstoneHaulable()
        {
            var load=Load("MillStone");var sled=Sled();
            Assert.False(Actions(sled).Any(a=>a.Command.StartsWith("FitCargoSled|")));
            Assert.AreEqual(DragVerdict.TooHeavy,DragRules.CanDrag(Actor,load));
        }
        [Test] public void RecoveryReturnsSameSledWithoutDeletingOrMovingLoad()
        {
            var load=Load();var sled=Sled();Fit(sled);var cell=Zone.GetEntityCell(load);
            Assert.True(Act(sled,Choice(sled,"TakeCargoSled|")));Assert.True(Pack.Objects.Contains(sled));
            Assert.AreSame(cell,Zone.GetEntityCell(load));Assert.IsNull(Zone.GetEntityCell(sled));
            Assert.IsNull(load.GetPart("SledLoad"));Assert.IsNull(Link(sled,"CargoSled","Load"));
            Assert.AreEqual(60,HandlingService.GetWeight(load));Assert.AreEqual(24,DragSystem.PenaltyFor(load));
        }
        [Test]
        public void ALoadedPalletRoundsTheBendAndRemainsOneTimberSource()
        {
            Actor.GetStat("Strength").BaseValue = 12;
            Assert.True(Pack.AddObject(Factory.CreateEntity("Hatchet")));
            var pallet = Load("GleanersTimberPallet");
            var sled = Sled();
            Fit(sled);
            Assert.That(HandlingService.GetWeight(pallet), Is.EqualTo(96));
            Assert.That(DragSystem.TryGrab(Actor, pallet, Zone), Is.EqualTo(DragVerdict.Ok));
            Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(81));

            var wall = Place("StoneWall", 10, 9);
            Assert.That(MovementSystem.TryMoveTo(Actor, Zone, 10, 9), Is.False);
            Assert.That(Zone.GetEntityPosition(Actor), Is.EqualTo((10, 10)));
            Assert.That(Zone.GetEntityPosition(pallet), Is.EqualTo((11, 10)));
            Assert.That(Zone.GetEntityCell(sled), Is.SameAs(Zone.GetEntityCell(pallet)));
            Assert.That(DragSystem.GetDragged(Actor), Is.SameAs(pallet));
            Assert.That(Zone.RemoveEntity(wall), Is.True);

            foreach (var (x, y) in new[] { (9, 10), (9, 11), (8, 11) })
            {
                var vacated = Zone.GetEntityCell(Actor);
                Assert.That(MovementSystem.TryMoveTo(Actor, Zone, x, y), Is.True);
                Assert.That(Zone.GetEntityCell(pallet), Is.SameAs(vacated));
                Assert.That(Zone.GetEntityCell(sled), Is.SameAs(vacated));
                Assert.That(DragSystem.GetDragged(Actor), Is.SameAs(pallet));
            }
            Assert.That(Zone.GetEntityPosition(pallet), Is.EqualTo((9, 11)));
            DragSystem.Release(Actor);
            Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(100));
            Assert.That(Act(sled, Choice(sled, "TakeCargoSled|")), Is.True);
            Assert.That(Pack.Objects, Does.Contain(sled));
            Assert.That(Zone.GetEntityPosition(pallet), Is.EqualTo((9, 11)));
            Assert.That(Act(pallet, "Harvest"), Is.True);
            Assert.That(Pack.Objects.Single(item => item.BlueprintName == "SalvagedTimber").GetPart<StackerPart>().StackCount,
                Is.EqualTo(2));
            Assert.That(Act(pallet, "Harvest"), Is.False);
            Assert.That(Zone.GetEntityCell(pallet), Is.Null);
        }
        [Test] public void RemovedLoadLeavesSledRecoverable()
        {
            var load=Load();var sled=Sled();Fit(sled);Assert.True(Zone.RemoveEntity(load));
            Assert.True(Act(sled,Choice(sled,"TakeCargoSled|")));Assert.True(Pack.Objects.Contains(sled));
            Assert.IsNull(Zone.GetEntityCell(load));Assert.IsNull(Link(sled,"CargoSled","Load"));
        }
        [Test] public void ActiveHaulingRefusesSledRemoval()
        {
            var load=Load();var sled=Sled();Fit(sled);Assert.AreEqual(DragVerdict.Ok,DragSystem.TryGrab(Actor,load,Zone));
            Assert.False(Actions(sled).Any(a=>a.Command.StartsWith("TakeCargoSled|")));
        }

        [Test] public void SledExamineShowsTheNextStepWithoutAnActionOrALongRulesParagraph()
        {
            var load = Load();
            var sled = Sled();
            var carried = ExamineDocumentBuilder.BuildInventory(sled, Actor);
            Assert.That(SledGuide(carried), Does.Contain("freight box").And.Contain("camp bench")
                .And.Contain("camp boxes").And.Contain("chests"));
            Assert.That(SledGuide(carried), Does.Contain("Fit sled beneath").And.Contain("Haul")
                .And.Contain("6 lb").And.Contain("halves hauling slowdown").And.Not.Contain("Recover cargo sled"));
            var notes = carried.Sections.Single(section => section.Heading == UseGuides.NotesHeading);
            Assert.That(notes.DetailsOnly, Is.True);
            Assert.That(notes.Text, Does.Contain("normal hauling limit").And.Contain("obstacles"));
            Assert.That(carried.Sections.Single(section => section.Heading == "Description").DetailsOnly, Is.True);

            Fit(sled);
            Assert.That(DragSystem.TryGrab(Actor, load, Zone), Is.EqualTo(DragVerdict.Ok));
            int tick = Clock.TickCount;
            AnnouncementDocument GroundRead() => ExamineDocumentBuilder.BuildWorld(sled, Zone, Zone.GetEntityCell(sled), Actor);
            Assert.That(SledGuide(GroundRead()), Does.Contain("Let go").And.Contain("Recover cargo sled")
                .And.Not.Contain("Fit sled beneath"));
            Assert.False(Actions(sled).Any(action => action.Command.StartsWith("TakeCargoSled|")));
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(DragSystem.GetDragged(Actor), Is.SameAs(load));
            Assert.False(Pack.Objects.Contains(sled));

            DragSystem.Release(Actor);
            Assert.That(SledGuide(GroundRead()), Does.Contain("Everything here").And.Contain("Recover cargo sled").And.Not.Contain("Let go"));
            Assert.That(Choice(sled, "TakeCargoSled|"), Does.StartWith($"TakeCargoSled|{sled.ID}|"));
            Assert.True(Zone.RemoveEntity(load));
            Assert.That(SledGuide(GroundRead()), Does.Contain("Recover cargo sled").And.Not.Contain("Haul"));
            Assert.True(Act(sled, Choice(sled, "TakeCargoSled|")));
            Assert.That(Pack.Objects, Does.Contain(sled));
        }

        static string SledGuide(AnnouncementDocument document)
            => document.Sections.Single(section => section.Heading == UseGuides.Heading).Text;
        [Test] public void StaleFittingQuoteDoesNotStealMovedLoad()
        {
            var load=Load();var sled=Sled();string command=Choice(sled,"FitCargoSled|");
            Assert.True(Zone.MoveEntity(load,15,10));Assert.False(Act(sled,command));
            Assert.True(Pack.Objects.Contains(sled));Assert.IsNull(load.GetPart("SledLoad"));
        }
        [Test] public void InterruptedFittingRestoresExactSledAndNoSupport()
        {
            var load=Load();var sled=Sled();string command=Choice(sled,"FitCargoSled|");FailAfter();
            Assert.False(Act(sled,command));Assert.True(Pack.Objects.Contains(sled));Assert.IsNull(Zone.GetEntityCell(sled));
            Assert.True(sled.GetPart<PhysicsPart>().Takeable);Assert.IsNull(load.GetPart("SledLoad"));
        }
        [TestCase("FallenBeam")]
        [TestCase("HaulBarrel")]
        [TestCase("SaltCuredBody")]
        [TestCase("GleanersTimberPallet")]
        [TestCase("StoneCoffer")]
        [TestCase("AbandonedFieldWorkRig")]
        [TestCase("ConnectedHeavyFrame")]
        [TestCase("SmithAnvil")]
        [TestCase("MillStone")]
        public void FittedSaveGraphRetainsSameSledAndLoadReferencesAfterLetGo(string blueprint)
        {
            Actor.GetStat("Strength").BaseValue = 20;
            var load = Load(blueprint);
            var sled = Sled();
            Fit(sled);
            Assert.That(DragSystem.TryGrab(Actor, load, Zone), Is.EqualTo(DragVerdict.Ok));
            var cell = Zone.GetEntityCell(load);
            Assert.True(Act(load, Choice(load, HandlingPart.ReleaseCommand)));
            Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(100));
            Assert.AreSame(cell, Zone.GetEntityCell(load));
            Assert.AreSame(cell, Zone.GetEntityCell(sled));

            var fresh = PartRoundTripHelper.RoundTripEntityViaTokenGraph(load);
            var savedSled = Link(fresh, "SledLoad", "Sled");
            Assert.That(savedSled.ID, Is.EqualTo(sled.ID));
            Assert.AreSame(fresh, Link(savedSled, "CargoSled", "Load"));
        }
        [Test] public void BrokenSledLosesAidWithoutDeletingMassOrLeavingSpeedResidue()
        {
            var load=Load();var sled=Sled();Fit(sled);Assert.AreEqual(DragVerdict.Ok,DragSystem.TryGrab(Actor,load,Zone));
            Actor.GetStat("Speed").Penalty+=7;Clock.AddEntity(Actor);
            sled.ApplyEffect(new BrokenEffect());Clock.Tick();
            Assert.AreEqual(66,HandlingService.GetWeight(load));Assert.AreEqual(26,DragSystem.PenaltyFor(load));
            Assert.AreEqual(67,Actor.GetStatValue("Speed"));Assert.AreEqual(67,Clock.GetEnergy(Actor));
            Assert.True(Act(load, Choice(load, HandlingPart.ReleaseCommand)));
            Assert.That(Actor.GetStatValue("Speed"), Is.EqualTo(93));
            Assert.AreSame(Zone.GetEntityCell(load), Zone.GetEntityCell(sled));
            Assert.AreSame(sled, Link(load, "SledLoad", "Sled"));
        }
        [Test] public void IndependentLoadMovementLeavesSledBehindAndRefreshesBeforeEnergy()
        {
            var load=Load();var sled=Sled();Fit(sled);Assert.AreEqual(DragVerdict.Ok,DragSystem.TryGrab(Actor,load,Zone));
            Assert.True(MovementSystem.ForceMoveTo(load,Zone,11,11));
            Assert.AreSame(Zone.GetCell(11,10),Zone.GetEntityCell(sled));Assert.AreEqual(60,HandlingService.GetWeight(load));
            Clock.AddEntity(Actor);Clock.Tick();Assert.AreEqual(76,Clock.GetEnergy(Actor));
            DragSystem.Release(Actor);Assert.True(Act(sled,Choice(sled,"TakeCargoSled|")));Assert.True(Pack.Objects.Contains(sled));
        }
        [Test] public void BlockedHaulDoesNotMoveSledThroughTheObstacle()
        {
            var load=Load();var sled=Sled();Fit(sled);Assert.AreEqual(DragVerdict.Ok,DragSystem.TryGrab(Actor,load,Zone));
            Place("StoneWall",10,10);Assert.True(MovementSystem.ForceMoveTo(Actor,Zone,9,10));
            Assert.AreSame(Zone.GetCell(11,10),Zone.GetEntityCell(load));Assert.AreSame(Zone.GetEntityCell(load),Zone.GetEntityCell(sled));
            Assert.False(DragSystem.IsDragging(Actor));Assert.AreEqual(100,Actor.GetStatValue("Speed"));
        }
        [Test] public void InterruptedRetrievalRestoresOriginalGroundSledAndLink()
        {
            var load=Load();var sled=Sled();Fit(sled);string command=Choice(sled,"TakeCargoSled|");FailAfter();
            Assert.False(Act(sled,command));Assert.False(Pack.Objects.Contains(sled));
            Assert.AreSame(Zone.GetEntityCell(load),Zone.GetEntityCell(sled));Assert.AreSame(load,Link(sled,"CargoSled","Load"));
            Assert.AreEqual(13,DragSystem.PenaltyFor(load));
        }
        [Test] public void FullPackCannotLoseAnAttemptedSledRetrieval()
        {
            var load=Load();var sled=Sled();Fit(sled);Pack.MaxWeight=0;
            Assert.False(Act(sled,Choice(sled,"TakeCargoSled|")));Assert.AreSame(Zone.GetEntityCell(load),Zone.GetEntityCell(sled));
            Assert.False(Pack.Objects.Contains(sled));Assert.AreSame(load,Link(sled,"CargoSled","Load"));
        }
        [Test] public void RepeatedCurrentGatherRetainsDisplayedSledChoice()
        {Load();var sled=Sled();string command=Choice(sled,"FitCargoSled|");Actions(sled);Assert.True(Act(sled,command));}
        [Test] public void OrdinaryForgeMakesOneSledFromExactFiniteMaterials()
        {
            Place("TinkersForge",9,9);var spike=Carry("IronSpikeComponent");
            var timber=Carry("SalvagedTimber");timber.GetPart<StackerPart>().StackCount=2;
            var cord=Carry("KnotflaxCord");cord.GetPart<StackerPart>().StackCount=2;
            Assert.True(Act(spike,Choice(spike,"MaterialProcess|make_cargo_sled|")));
            Assert.AreEqual(1,Count("CargoSled"));Assert.AreEqual(0,Count("IronSpikeComponent"));
            Assert.AreEqual(0,Count("SalvagedTimber"));Assert.AreEqual(0,Count("KnotflaxCord"));
        }
        [TestCase("owned")][TestCase("hidden")][TestCase("stack")][TestCase("capacity")]
        public void IneligibleLoadNeverGetsAFreeSledLink(string mode)
        {
            var load=Load();var sled=Sled();
            if(mode=="owned")load.SetTag("Owned");
            if(mode=="hidden")Zone.GetCell(11,10).IsVisible=false;
            if(mode=="stack")load.AddPart(new StackerPart{StackCount=2});
            if(mode=="capacity")load.GetPart<HandlingPart>().Weight=140;
            Assert.False(Actions(sled).Any(a=>a.Command.StartsWith("FitCargoSled|")));
            Assert.True(Pack.Objects.Contains(sled));Assert.IsNull(load.GetPart("SledLoad"));
        }
        [Test] public void LateIndependentLoadMoveIsPreservedWhileFittingRollsBack()
        {
            var load=Load();var sled=Sled();
            Actor.AddPart(new RouteWorkAfterProbe{Run=()=>Assert.True(Zone.MoveEntity(load,15,10))});
            Assert.False(Act(sled,Choice(sled,"FitCargoSled|")));
            Assert.AreSame(Zone.GetCell(15,10),Zone.GetEntityCell(load));Assert.True(Pack.Objects.Contains(sled));
            Assert.IsNull(load.GetPart("SledLoad"));Assert.IsNull(Link(sled,"CargoSled","Load"));
        }
        [Test] public void LateIndependentSledMoveStaysRecoverableAtItsRealDestination()
        {
            var load=Load();var sled=Sled();
            Actor.AddPart(new RouteWorkAfterProbe{Run=()=>Assert.True(Zone.MoveEntity(sled,12,11))});
            Assert.False(Act(sled,Choice(sled,"FitCargoSled|")));
            Assert.AreSame(Zone.GetCell(12,11),Zone.GetEntityCell(sled));Assert.False(Pack.Objects.Contains(sled));
            Assert.IsNull(load.GetPart("SledLoad"));Assert.IsNull(Link(sled,"CargoSled","Load"));
            Assert.True(sled.GetPart<PhysicsPart>().Takeable,"rollback leaves an independently moved sled ordinarily recoverable");
        }
        [Test] public void RecoveryRefusesPhantomOriginalBesideARealSameIdOwner()
        {
            var load=Load();var sled=Sled();Fit(sled);Entity alias=null;
            Actor.AddPart(new RouteWorkAfterProbe{Run=()=>
            {
                Assert.True(Pack.RemoveObject(sled));alias=Carry("CargoSled");alias.ID=sled.ID;
                sled.GetPart<PhysicsPart>().InInventory=Actor;
            }});
            Assert.False(Act(sled,Choice(sled,"TakeCargoSled|")));
            Assert.True(Pack.Objects.Contains(alias));Assert.False(Pack.Objects.Contains(sled));
            Assert.IsNull(Zone.GetEntityCell(sled));
        }
    }
}
