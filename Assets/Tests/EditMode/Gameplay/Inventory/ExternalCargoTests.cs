using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class ExternalCargoTests : FiftyWorldFixture
    {
        [SetUp]
        public void SetupCargo()
        {
            Actor.GetStat("Strength").BaseValue = 16;
            Actor.GetStat("Speed").BaseValue = 100;
            foreach (var c in Zone.Cells) c.Explored = c.IsVisible = true;
        }

        Entity Box(int x = 11, int y = 10)
        {
            var box = Place("Crate", x, y);
            box.AddPart(new HandlingPart { Weight = 72, Carryable = false, Throwable = false });
            box.AddPart(new ContainerLoadPart());
            box.AddPart(new PublicCargoStoragePart());
            return box;
        }

        Entity Boards(int count)
        {
            var boards = Factory.CreateEntity("SalvagedTimber");
            boards.GetPart<StackerPart>().StackCount = count;
            return boards;
        }

        [Test]
        public void ForecastCountsEveryUnitEvenAtAnEntryBoundaryWithoutSpendingAnything()
        {
            var box = Box();
            var storage = box.GetPart<ContainerPart>();
            storage.MaxItems = 2;
            var first = Boards(20);
            Assert.True(storage.AddItem(first));
            var four = Boards(4);
            var forecast = CargoCapacityRules.Inspect(box, Actor, four);
            Assert.True(forecast.Fits);
            Assert.AreEqual(0, forecast.FreeEntries);
            Assert.AreEqual(24, forecast.Used);
            Assert.AreEqual(96, forecast.Gross);
            Assert.AreEqual(12, forecast.GripRequired);
            Assert.True(forecast.CanHaul);
            Assert.False(CargoCapacityRules.Inspect(box, Actor, Boards(5)).Fits);
            Assert.AreSame(first, storage.Contents.Single());
            Assert.IsNull(four.GetPart<PhysicsPart>().InInventory);
            Assert.True(storage.AddItem(Boards(3)));
            Assert.True(CargoCapacityRules.Inspect(box, Actor, Boards(1)).Fits);
            Assert.AreEqual(3, storage.Contents.Last().GetPart<StackerPart>().StackCount);
            Assert.False(CargoCapacityRules.Inspect(box, Actor, Factory.CreateEntity("KnotflaxCord")).Fits);
            box.GetPart<HandlingPart>().MinLiftStrength = 18;
            Assert.False(CargoCapacityRules.Inspect(box, Actor).CanHaul);
        }

        [Test]
        public void PermitOnlyGrantsHaulingAndCannotOverrideAReservation()
        {
            var host = Box();
            var issuer = Place("Player", 8, 10);
            var stock = Boards(2);
            Assert.True(host.GetPart<ContainerPart>().AddItem(stock));
            var permit = new CargoPermitPart { Principal = issuer };
            host.AddPart(permit);
            Assert.False(permit.Assign(Actor, Actor, CargoUse.Haul, WorldClock.CurrentTick + 3));
            Assert.True(permit.Assign(issuer, Actor, CargoUse.Haul, WorldClock.CurrentTick + 3, Zone.ZoneID));
            Assert.False(permit.Assign(issuer, null, CargoUse.Haul, 0));
            var fake = Factory.CreateEntity("Player");
            fake.ID = Actor.ID;
            Assert.False(CargoPermitPart.Allows(host, fake, CargoUse.Haul));
            Assert.False(TradeSystem.CanBeTraded(host, Actor, issuer, "Sell"));
            Assert.False(CargoCapacityRules.Inspect(host, Actor).Valid);
            Assert.False(InventorySystem.TakeFromContainer(Actor, host, stock));
            Assert.False(InventorySystem.PutInContainer(Actor, host, Carry("KnotflaxCord")));
            Assert.False(Actions(host).Any(a => a.Command == "OpenContainer" || a.Command.StartsWith("TakePublicCargoUnit|")));
            var sled = Carry("CargoSled");
            Assert.False(Actions(sled).Any(a => a.Command.StartsWith("FitCargoSled|")));
            var reservation = new LocalPorterReservationPart();
            host.AddPart(reservation);
            Assert.AreNotEqual(DragVerdict.Ok, DragSystem.TryGrab(Actor, host, Zone));
            host.RemovePart(reservation);
            host.GetPart<ContainerPart>().Locked = true;
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(Actor, host, Zone));
            Assert.Less(Actor.GetStatValue("Speed"), 100);
            Clock.AdvanceClock(3);
            DragSystem.ValidateLink(Actor, Zone);
            Assert.IsNull(DragSystem.GetDragged(Actor));
            Assert.AreEqual(100, Actor.GetStatValue("Speed"));
            Assert.AreSame(stock, host.GetPart<ContainerPart>().Contents.Single());
        }

        [Test]
        public void OwnerChangeCancelsRetainedBoardAndFitChoices()
        {
            var host = Box();
            var issuer = Place("Player", 8, 10);
            var stock = Boards(2);
            Assert.True(host.GetPart<ContainerPart>().AddItem(stock));
            var permit = new CargoPermitPart { Principal = issuer };
            host.AddPart(permit);
            Assert.True(permit.Assign(issuer, Actor, CargoUse.Haul | CargoUse.Couple | CargoUse.Open | CargoUse.Withdraw,
                WorldClock.CurrentTick + 10));
            var sled = Carry("CargoSled");
            var board = Choice(host, "TakePublicCargoUnit|");
            var fit = Choice(sled, "FitCargoSled|");
            Assert.True(permit.ChangeOwner(issuer, Place("Player", 8, 11)));
            Assert.False(Act(host, board));
            Assert.False(Act(sled, fit));
            Assert.AreEqual(2, stock.GetPart<StackerPart>().StackCount);
            Assert.IsTrue(Pack.Objects.Contains(sled));
            Assert.IsNull(host.GetPart<SledLoadPart>());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void IndependentRelocationRetiresBothEndsWhilePermitsFollowTheirOwnHosts(bool moveSupport)
        {
            var host = Box();
            var sled = Carry("CargoSled");
            var issuer = Place("Player", 8, 11);
            var permit = new CargoPermitPart { Principal = issuer };
            sled.AddPart(permit);
            Assert.True(permit.Assign(issuer, Actor, CargoUse.Haul | CargoUse.Couple, WorldClock.CurrentTick + 10));
            Assert.True(Act(sled, Choice(sled, "FitCargoSled|")));
            Assert.AreEqual(78, HandlingService.GetWeight(host));
            Assert.True(permit.Revoke(issuer));
            Assert.AreNotEqual(DragVerdict.Ok, DragRules.CanDrag(Actor, host));
            var moved = moveSupport ? sled : host;
            Assert.True(MovementSystem.ForceMoveTo(moved, Zone, 11, 11));
            Assert.True(MovementSystem.ForceMoveTo(moved, Zone, 11, 10));
            Assert.IsNull(host.GetPart<SledLoadPart>());
            Assert.IsNull(sled.GetPart<CargoSledPart>().Load);
            Assert.AreEqual(72, HandlingService.GetWeight(host));
            Assert.AreEqual(DragVerdict.Ok, DragRules.CanDrag(Actor, host));
            var saved = PartRoundTripHelper.RoundTripEntityViaTokenGraph(sled);
            Assert.True(saved.GetPart<CargoSledPart>().Separated);
            Assert.IsNull(saved.GetPart<CargoSledPart>().Load);
            Assert.IsNull(saved.GetPart<CargoPermitPart>().Worker);
            Assert.False(Actions(sled).Any(a => a.Command.StartsWith("TakeCargoSled|")));
            var replacement = Carry("CargoSled");
            Assert.True(Act(replacement, Choice(replacement, "FitCargoSled|")));
            Assert.AreSame(replacement, host.GetPart<SledLoadPart>().Sled);
            Assert.True(permit.ChangeOwner(issuer, Actor));
            Assert.True(Act(sled, Choice(sled, "TakeCargoSled|")));
            Assert.AreSame(replacement, host.GetPart<SledLoadPart>().Sled);
            Assert.AreEqual(78, HandlingService.GetWeight(host));
        }

        CargoFittingsPart Equip(Entity host)
        {
            if (host.GetPart<CargoFittingsPart>() is { } existing) return existing;
            var part = new CargoFittingsPart();
            host.AddPart(part);
            return part;
        }

        string FrameChoice(Entity host)
        {
            Carry("SalvagedTimber");
            Carry("KnotflaxCord");
            return Choice(host, "ImproveCargo|Frame|");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EnrolledBoxUsesOneAdmissionForWholeStacksAndSeparateMenuProducers(bool fittingsFirst)
        {
            var box = Box();
            var storage = box.GetPart<ContainerPart>();
            var stock = Boards(2);
            Assert.True(storage.AddItem(stock));
            var part = Equip(box);
            if (fittingsFirst)
            {
                var cargo = box.GetPart<PublicCargoStoragePart>();
                box.RemovePart(cargo);
                box.AddPart(cargo);
            }
            var frame = FrameChoice(box);
            var board = Choice(box, "TakePublicCargoUnit|");
            Assert.True(Act(box, frame));
            Assert.AreEqual(1, part.Frame);
            Assert.AreEqual(36, CargoCapacityRules.Inspect(box, Actor).Limit);
            Assert.True(Act(box, board));
            Assert.AreEqual(1, stock.GetPart<StackerPart>().StackCount);
            var clay = Carry("FireClay");
            clay.GetPart<StackerPart>().StackCount = 24;
            Assert.True(InventorySystem.PutInContainer(Actor, box, clay));
            Assert.AreEqual(99, HandlingService.GetWeight(box));
            var remaining = Carry("FireClay");
            remaining.GetPart<StackerPart>().StackCount = 12;
            Assert.False(InventorySystem.PutInContainer(Actor, box, remaining));
            Assert.AreEqual(0, clay.GetPart<StackerPart>().MergeFrom(remaining));
            Assert.False(storage.AddItem(Boards(1)), "An unsupported machine may not bypass admission.");
            Assert.AreEqual(12, remaining.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(24, clay.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(25, CargoCapacityRules.Inspect(box, Actor).Used);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void InterruptedFramePreservesOriginalMaterialsAndBaseRating(bool stale)
        {
            var box = Box();
            var part = Equip(box);
            var frame = FrameChoice(box);
            var timber = Pack.Objects.Single(e => e.BlueprintName == "SalvagedTimber");
            var cord = Pack.Objects.Single(e => e.BlueprintName == "KnotflaxCord");
            if (stale) Assert.True(Pack.RemoveObject(cord));
            else FailAfter();
            Assert.False(Act(box, frame));
            Assert.True(Pack.Contains(timber));
            Assert.AreEqual(!stale, Pack.Contains(cord));
            Assert.AreEqual(0, part.Revision);
            Assert.AreEqual(24, CargoCapacityRules.Inspect(box, Actor).Limit);
            Assert.AreEqual(72, HandlingService.GetWeight(box));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DestructionBeforeCommitSpillsOnlyActualPreTransferStock(bool deposit)
        {
            var box = Box();
            var storage = box.GetPart<ContainerPart>();
            var stock = Boards(deposit ? 19 : 3);
            Assert.True(storage.AddItem(stock));
            Equip(box);
            var incoming = Carry("SalvagedTimber");
            incoming.GetPart<StackerPart>().StackCount = deposit ? 3 : 19;
            var context = new InventoryContext(Actor, Zone);
            var tx = new InventoryTransaction();
            try
            {
                bool staged = deposit ? new PutInContainerCommand(box, incoming).Execute(context, tx).Success
                    : new TakeFromContainerCommand(box, stock).Execute(context, tx).Success;
                Assert.True(staged);
                Assert.AreEqual(20, (deposit ? stock : incoming).GetPart<StackerPart>().StackCount);
                Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(box, Actor, Zone, "impact"));
                Assert.Throws<System.InvalidOperationException>(tx.Commit);
            }
            finally { tx.Rollback(); }
            Assert.True(storage.Contents.Count == 0);
            Assert.AreSame(Actor, incoming.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(deposit ? 3 : 19, incoming.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(deposit ? 19 : 3, stock.GetPart<StackerPart>().StackCount);
            Assert.IsNull(stock.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(stock, Zone.GetCell(11, 10).Objects.Single(e => e.BlueprintName == "SalvagedTimber"));
            Assert.AreSame(incoming, Pack.Objects.Single(e => e.BlueprintName == "SalvagedTimber"));
        }

        Entity FramedSled(int tier)
        {
            var sled = Carry("CargoSled");
            Equip(sled);
            for (int i = 0; i < tier; i++) Assert.True(Act(sled, FrameChoice(sled)));
            return sled;
        }

        void Couple(Entity sled, Entity box)
        {
            Assert.True(Act(sled, Choice(sled, "FitCargoSled|" + box.ID + "|")));
            Assert.AreSame(sled, box.GetPart<SledLoadPart>().Sled);
        }

        [TestCase(-1, 24, 72, 24)]
        [TestCase(0, 24, 78, 24)]
        [TestCase(1, 36, 80, 36)]
        [TestCase(2, 48, 82, 46)]
        public void EmptyMassPayloadAndGripUseTheSamePhysicalAssembly(int tier, int limit, int empty, int max)
        {
            var box = Box();
            Equip(box);
            if (tier >= 0)
            {
                var sled = FramedSled(tier);
                Assert.AreEqual(empty - 72, InventoryPart.GetItemWeight(sled));
                Couple(sled, box);
            }
            Assert.AreEqual(empty, HandlingService.GetWeight(box));
            var stock = Carry("FireClay");
            var stack = stock.GetPart<StackerPart>();
            stack.StackCount = max + 1;
            var over = CargoCapacityRules.Inspect(box, Actor, stock);
            Assert.False(over.Fits && over.CanHaul);
            stack.StackCount = max;
            Assert.True(InventorySystem.PutInContainer(Actor, box, stock));
            var state = CargoCapacityRules.Inspect(box, Actor);
            Assert.AreEqual(limit, state.Limit);
            Assert.AreEqual(max + empty, state.Gross);
            Assert.True(state.CanHaul && state.Fits);
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(Actor, box, Zone));
        }

        [Test]
        public void StrongestFrameFollowsOneSupportAcrossThreeLoadsAndOverloadNeverDeletesStock()
        {
            var first = Box();
            var second = Box(9, 10);
            var third = Box(10, 11);
            Equip(first);
            Assert.True(Act(first, FrameChoice(first)));
            var sled = FramedSled(2);
            Couple(sled, first);
            Assert.AreEqual(84, HandlingService.GetWeight(first));
            Assert.AreEqual(48, CargoCapacityRules.Inspect(first, Actor).Limit);
            Assert.True(Act(sled, Choice(sled, "TakeCargoSled|")));
            Assert.AreEqual(36, CargoCapacityRules.Inspect(first, Actor).Limit);
            Couple(sled, second);
            var stale = Choice(sled, "TakeCargoSled|");
            var clay = Carry("FireClay");
            clay.GetPart<StackerPart>().StackCount = 40;
            Assert.True(InventorySystem.PutInContainer(Actor, second, clay));
            Assert.False(Act(sled, stale));
            Assert.False(Actions(sled).Any(row => row.Command.StartsWith("TakeCargoSled|")));
            Assert.True(MovementSystem.ForceMoveTo(sled, Zone, 9, 11));
            Assert.False(CargoCapacityRules.Inspect(second, Actor).Fits);
            Assert.AreEqual(112, HandlingService.GetWeight(second));
            Assert.AreEqual(DragVerdict.TooHeavy, DragRules.CanDrag(Actor, second));
            Assert.True(Act(sled, Choice(sled, "TakeCargoSled|")));
            Couple(sled, third);
            Assert.AreEqual(48, CargoCapacityRules.Inspect(third, Actor).Limit);
            Assert.AreEqual(24, CargoCapacityRules.Inspect(second, Actor).Limit);
            Assert.AreSame(clay, second.GetPart<ContainerPart>().Contents.Single());
            Assert.True(InventorySystem.TakeFromContainer(Actor, second, clay));
            Assert.AreEqual(40, clay.GetPart<StackerPart>().StackCount);
            Assert.True(CargoCapacityRules.Inspect(second, Actor).Fits);
        }

        sealed class Observer : Part
        {
            public override string Name => "CargoObserver";
            public System.Func<GameEvent, bool> On;
            public override bool HandleEvent(GameEvent e) => On(e);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LandingCallbacksSeeEveryFreightParticipantAlreadyInPlace(bool withSupport)
        {
            var box = Box();
            var sled = withSupport ? FramedSled(1) : null;
            if (sled != null) Couple(sled, box);
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(Actor, box, Zone));
            int speed = Actor.GetStatValue("Speed");
            int moved = 0, entered = 0;
            bool Observe(GameEvent e)
            {
                if (e.ID == "AfterMove") moved++;
                else if (e.ID == "EntityEnteredCell") entered++;
                else return true;
                Assert.AreSame(Zone.GetCell(9, 10), Zone.GetEntityCell(Actor));
                Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(box));
                if (sled != null) Assert.AreSame(Zone.GetEntityCell(box), Zone.GetEntityCell(sled));
                Assert.AreEqual(withSupport ? 36 : 24, CargoCapacityRules.Inspect(box, Actor).Limit);
                Assert.AreEqual(speed, Actor.GetStatValue("Speed"));
                return true;
            }
            foreach (var item in new[] { Actor, box, sled })
                item?.AddPart(new Observer { On = e => e.ID != "AfterMove" || Observe(e) });
            foreach (int x in new[] { 9, 10 })
                Place("SalvagedTimber", x, 10).AddPart(new Observer { On = Observe });
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            Assert.AreEqual(withSupport ? 3 : 2, moved);
            Assert.AreEqual(moved, entered);
            Assert.AreEqual(speed, Actor.GetStatValue("Speed"));
            Assert.AreSame(box, DragSystem.GetDragged(Actor));
        }

        [TestCase("approach")]
        [TestCase("gear veto")]
        [TestCase("box veto")]
        public void ARefusedTrailingPlacementPreservesTheWholeRigAndReleasesItsClaims(string mode)
        {
            var box = Box();
            var sled = FramedSled(1);
            Couple(sled, box);
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(Actor, box, Zone));
            var access = new System.Collections.Generic.HashSet<(int, int)>();
            typeof(Zone).GetField("surfaceAccess", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(Zone, access);
            bool refuse = true;
            if (mode == "approach") access.Add((10, 10));
            else (mode == "gear veto" ? sled : box).AddPart(new Observer { On = e => e.ID != "BeforeMove" || !refuse });
            int speed = Actor.GetStatValue("Speed");
            Assert.False(MovementSystem.TryMoveTo(Actor, Zone, 9, 10));
            Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(Actor));
            Assert.AreSame(Zone.GetCell(11, 10), Zone.GetEntityCell(box));
            Assert.AreSame(Zone.GetEntityCell(box), Zone.GetEntityCell(sled));
            Assert.AreSame(box, DragSystem.GetDragged(Actor));
            Assert.AreEqual(speed, Actor.GetStatValue("Speed"));
            refuse = false;
            access.Clear();
            Assert.True(MovementSystem.TryMoveTo(Actor, Zone, 9, 10));
        }

        static Damage Blow(int amount)
        {
            var hit = new Damage(amount);
            hit.AddAttribute("Bludgeoning");
            return hit;
        }

        void Protect(Entity host)
        {
            var timber = Carry("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 2;
            Assert.True(Act(host, Choice(host, "ImproveCargo|Guard|1|")));
            var ore = Carry("ChoirIron");
            Assert.False(Actions(host).Any(a => a.Command.StartsWith("ImproveCargo|Guard|2|")));
            var here = Zone.GetEntityCell(Actor);
            Place("TinkersForge", here.X - 1, here.Y - 1);
            Assert.True(Act(host, Choice(host, "ImproveCargo|Guard|2|")));
            Assert.False(Pack.Contains(ore));
            Assert.False(Pack.Contains(timber));
        }

        [TestCase(true, 86, 42)]
        [TestCase(false, 80, 48)]
        public void FullEquipmentPreservesWeightBudgetAndDoesNotChangeBaseHardness(bool supported, int empty, int goods)
        {
            var box = Box();
            var host = supported ? FramedSled(2) : box;
            if (!supported)
            {
                Equip(host);
                Assert.True(Act(host, FrameChoice(host)));
                Assert.True(Act(host, FrameChoice(host)));
            }
            Protect(host);
            if (supported) Couple(host, box);
            Assert.AreEqual(empty, HandlingService.GetWeight(box));
            var incoming = Carry("FireClay");
            incoming.GetPart<StackerPart>().StackCount = goods;
            var forecast = CargoCapacityRules.Inspect(box, Actor, incoming);
            Assert.True(forecast.Fits && forecast.CanHaul);
            Assert.AreEqual(128, forecast.Gross);
            var structure = box.GetPart<DestructiblePart>();
            structure.HP = structure.MaxHP = 10;
            structure.Hardness = 0;
            var packet = Blow(5);
            for (int i = 0; i < 2; i++) Assert.AreEqual(3, DestructionSystem.RouteDamage(box, packet, Actor, Zone));
            Assert.AreEqual(4, structure.HP);
            Assert.AreEqual(0, structure.Hardness);
            Assert.AreEqual(5, packet.Amount);
            DestructionSystem.RouteDamage(box, packet, Actor, Zone);
            Assert.AreEqual(1, structure.HP);
            DestructionSystem.RouteDamage(box, packet, Actor, Zone);
            Assert.True(structure.Gone);
            if (supported) Assert.True(host.GetPart<CargoSledPart>().Separated);
        }

        [Test]
        public void OnlyOneGuardAppliesToTypedPhysicalBlowsAtTheActualLanding()
        {
            var box = Box();
            Equip(box).Guard = 1;
            var sled = FramedSled(0);
            sled.GetPart<CargoFittingsPart>().Guard = 2;
            Couple(sled, box);
            var hp = box.GetPart<DestructiblePart>();
            hp.HP = hp.MaxHP = 20;
            hp.Hardness = 0;
            Place("SalvagedTimber", 10, 10).AddPart(new Observer { On = e =>
            {
                if (e.ID == "EntityEnteredCell" && e.GetParameter<Entity>("Actor") == box)
                    DestructionSystem.RouteDamage(box, Blow(5), Actor, Zone);
                return true;
            }});
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(Actor, box, Zone));
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            Assert.AreEqual(17, hp.HP);
            var mixed = Blow(5);
            mixed.AddAttribute("Fire");
            Assert.AreEqual(5, DestructionSystem.RouteDamage(box, mixed, Actor, Zone));
            DestructionSystem.Damage(box, 5, Actor, Zone);
            Assert.AreEqual(7, hp.HP);
            bool cancel = true;
            box.AddPart(new Observer { On = e => e.ID != "BeforeDestroy" && (!cancel || e.ID != "TakeDamage") });
            Assert.AreEqual(0, DestructionSystem.RouteDamage(box, Blow(4), Actor, Zone));
            cancel = false;
            DestructionSystem.RouteDamage(box, Blow(15), Actor, Zone);
            Assert.False(hp.Gone);
            Assert.AreSame(box, Zone.GetEntityCell(box).Objects.Single(o => o == box));
        }

        [TestCase(0, true)]
        [TestCase(2, false)]
        public void EqualBlowsToRunnersOnlyDisableTheExposedSupport(int guard, bool broken)
        {
            var box = Box();
            var sled = FramedSled(1);
            var gear = sled.GetPart<CargoFittingsPart>();
            gear.Guard = guard;
            Couple(sled, box);
            int before = HandlingService.GetWeight(box);
            Assert.True(Actions(sled).Any(a => a.Command == DestructiblePart.BreakCommand));
            DestructionSystem.RouteDamage(sled, Blow(7), Actor, Zone);
            Assert.AreEqual(broken, gear.RunnerFault);
            Assert.AreEqual(before, HandlingService.GetWeight(box));
            Assert.AreEqual(broken ? 24 : 36, CargoCapacityRules.Inspect(box, Actor).Limit);
            Assert.False(sled.HasEffect<BrokenEffect>());
            Assert.AreEqual(broken, PartRoundTripHelper.RoundTripEntityViaTokenGraph(sled)
                .GetPart<CargoFittingsPart>().RunnerFault);
        }

        void Give(Entity worker, params string[] kinds)
        {
            var pack = worker.GetPart<InventoryPart>();
            if (pack == null) worker.AddPart(pack = new InventoryPart());
            pack.MaxWeight = 300;
            foreach (var kind in kinds) Assert.True(pack.AddObject(Factory.CreateEntity(kind)), kind);
        }

        [Test]
        public void UnobservedWorkerRepairsUnderAnOverloadWithoutNeedingPackRoom()
        {
            var box = Box();
            var sled = FramedSled(1);
            Couple(sled, box);
            var clay = Carry("FireClay");
            clay.GetPart<StackerPart>().StackCount = 33;
            Assert.True(InventorySystem.PutInContainer(Actor, box, clay));
            DestructionSystem.RouteDamage(sled, Blow(8), Actor, Zone);
            Assert.False(CargoCapacityRules.Inspect(box, Actor).Fits);
            Assert.True(Zone.RemoveEntity(Actor));
            var worker = Place("Villager", 10, 10);
            var rival = Place("Villager", 11, 11);
            Give(worker, "SalvagedTimber", "KnotflaxCord");
            Give(rival, "Hatchet", "SalvagedTimber", "KnotflaxCord");
            foreach (var c in Zone.Cells) c.IsVisible = c.Explored = false;
            Assert.False(CargoWorkService.TryRepairRunners(worker, sled, Zone));
            Give(worker, "Hatchet");
            var pack = worker.GetPart<InventoryPart>();
            pack.MaxWeight = pack.GetCarriedWeight();
            var old = InventorySystem.GetActions(rival, sled).Single(e => e.Command.StartsWith("ImproveCargo|Repair|"));
            Assert.True(CargoWorkService.TryRepairRunners(worker, sled, Zone));
            Assert.False(InventorySystem.PerformAction(rival, sled, old.Command, Zone));
            Assert.False(CargoWorkService.TryRepairRunners(rival, sled, Zone));
            Assert.AreEqual(1, rival.GetPart<InventoryPart>().Objects.Count(e => e.BlueprintName == "SalvagedTimber"));
            Assert.AreEqual(0, pack.Objects.Count(e => e.BlueprintName is "SalvagedTimber" or "KnotflaxCord"));
            Assert.AreEqual(1, pack.Objects.Count(e => e.BlueprintName == "Hatchet"));
            Assert.True(CargoCapacityRules.Inspect(box, worker).Fits);
            Assert.AreSame(clay, box.GetPart<ContainerPart>().Contents.Single());
            Assert.False(Zone.GetEntityCell(box).Explored);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RunnerRepairAfterSavePreservesUnrelatedBreakageInEitherOrder(bool breakFirst)
        {
            var box = Box();
            var sled = FramedSled(1);
            Couple(sled, box);
            if (breakFirst) sled.ApplyEffect(new BrokenEffect());
            DestructionSystem.RouteDamage(sled, Blow(7), Actor, Zone);
            if (!breakFirst) sled.ApplyEffect(new BrokenEffect());
            var saved = PartRoundTripHelper.RoundTripEntityViaTokenGraph(box);
            var support = saved.GetPart<SledLoadPart>().Sled;
            Assert.True(Zone.RemoveEntity(sled));
            Assert.True(Zone.RemoveEntity(box));
            Assert.True(Zone.AddEntity(saved, 11, 10));
            Assert.True(Zone.AddEntity(support, 11, 10));
            Assert.True(support.HasEffect<BrokenEffect>());
            Assert.True(support.GetPart<CargoFittingsPart>().RunnerFault);
            Give(Actor, "Hatchet", "SalvagedTimber", "KnotflaxCord");
            support.SetTag("Wet");
            Assert.True(support.ApplyEffect(new FrozenEffect()));
            Assert.False(CargoWorkService.TryRepairRunners(Actor, support, Zone));
            support.RemoveEffect(typeof(FrozenEffect));
            Assert.True(CargoWorkService.TryRepairRunners(Actor, support, Zone));
            Assert.True(support.HasEffect<BrokenEffect>());
            Assert.False(support.GetPart<CargoFittingsPart>().RunnerFault);
            Assert.AreEqual(24, CargoCapacityRules.Inspect(saved, Actor).Limit);
            support.RemoveEffect(typeof(BrokenEffect));
            Assert.AreEqual(36, CargoCapacityRules.Inspect(saved, Actor).Limit);
        }

        [Test]
        public void InterruptedRunnerRepairRefundsEachInputAndLeavesTheFault()
        {
            var box = Box();
            var sled = FramedSled(1);
            Couple(sled, box);
            DestructionSystem.RouteDamage(sled, Blow(7), Actor, Zone);
            Give(Actor, "Hatchet", "SalvagedTimber", "KnotflaxCord");
            var original = Pack.Objects.ToArray();
            FailAfter();
            Assert.False(CargoWorkService.TryRepairRunners(Actor, sled, Zone));
            CollectionAssert.AreEqual(original, Pack.Objects);
            Assert.True(sled.GetPart<CargoFittingsPart>().RunnerFault);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WorkerDeathDuringStagingDropsOnlyTheOriginalPack(bool deposit)
        {
            var box = Box();
            var stock = Boards(3);
            Assert.True(box.GetPart<ContainerPart>().AddItem(stock));
            Equip(box);
            var held = Carry("SalvagedTimber");
            held.GetPart<StackerPart>().StackCount = 19;
            var tx = new InventoryTransaction();
            var context = new InventoryContext(Actor, Zone);
            try
            {
                Assert.True(deposit ? new PutInContainerCommand(box, held).Execute(context, tx).Success
                    : new TakeFromContainerCommand(box, stock).Execute(context, tx).Success);
                CombatSystem.HandleDeath(Actor, null, Zone);
                Assert.Throws<System.InvalidOperationException>(tx.Commit);
            }
            finally { tx.Rollback(); }
            Assert.AreSame(stock, box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreEqual(3, stock.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(19, held.GetPart<StackerPart>().StackCount);
            Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(held));
            Assert.IsNull(held.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void VetoedDestructionLeavesTheOuterTransferAndOriginalConsentIntact()
        {
            var box = Box();
            Equip(box);
            box.AddPart(new Observer { On = e => e.ID != "BeforeDestroy" });
            var held = Carry("SalvagedTimber");
            var tx = new InventoryTransaction();
            var context = new InventoryContext(Actor, Zone);
            try
            {
                Assert.True(new PutInContainerCommand(box, held).Execute(context, tx).Success);
                Assert.AreEqual(DestroyVerdict.Vetoed, DestructionSystem.Destroy(box, Actor, Zone, "test"));
                tx.Commit();
            }
            finally { tx.Rollback(); }
            Assert.AreSame(held, box.GetPart<ContainerPart>().Contents.Single());
            Assert.IsFalse(box.HasPart<CargoWreckPart>());
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void LightBoxRetainsIndependentSlotsAccessAndPhysicalCeiling(bool frame, bool guard)
        {
            var box = Place("FreightBox", 11, 10);
            var gear = box.GetPart<CargoFittingsPart>();
            Assert.NotNull(gear);
            var permit = new CargoPermitPart { Principal = Actor };
            box.AddPart(permit);
            if (frame)
            {
                Assert.True(Act(box, FrameChoice(box)));
                Assert.True(Act(box, FrameChoice(box)));
            }
            if (guard) Protect(box);
            Assert.AreEqual(frame ? 28 : 16, CargoCapacityRules.Inspect(box, Actor).Limit);
            Assert.AreEqual(12 + (frame ? 4 : 0) + (guard ? 4 : 0), HandlingService.GetWeight(box));
            Assert.AreEqual(guard ? 2 : 0, CargoProtectionRules.Cover(box, Blow(5)));
            var issuer = Place("Villager", 8, 9);
            Assert.True(permit.ChangeOwner(Actor, issuer));
            Assert.False(CargoCapacityRules.Inspect(box, Actor).Valid);
            Assert.True(permit.Assign(issuer, Actor, CargoUse.Haul, WorldClock.CurrentTick + 8));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(Actor, box, Zone));
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(box));
            Assert.AreSame(issuer, permit.Principal);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ActualMireFootingCountsBothTransferredAndInstalledMassOnce(bool guards)
        {
            var shelter = new Zone("Overworld.15.7.0");
            Assert.True(Zone.TryTransferEntityTo(Actor, shelter, 53, 2));
            Zone = shelter;
            SettlementRuntime.ActiveZone = Zone;
            foreach (var c in Zone.Cells) c.IsVisible = c.Explored = true;
            var box = Place("FreightBox", 54, 2);
            var sled = FramedSled(1);
            if (guards) Protect(sled);
            Couple(sled, box);
            foreach (int quantity in new[] { 20, 6 })
            {
                var stock = Carry("SalvagedTimber");
                stock.GetPart<StackerPart>().StackCount = quantity;
                Assert.True(InventorySystem.PutInContainer(Actor, box, stock));
            }
            Assert.AreEqual(0, Pack.GetCarriedWeight());
            Assert.AreEqual(guards ? 50 : 46, DragRules.WeightOf(box));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(Actor, box, Zone));
            var mats = new Entity[2];
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = Place("MirePool", 53, i + 3);
                mats[i].AddPart(new FirmMirePart { X = 53, Y = i + 3, Raised = true });
            }
            string Read(Entity pool) => pool.GetPart<FirmMirePart>().DescribeState(new DescribeContext
                { Owner = pool, Viewer = Actor, Zone = Zone, Cell = Zone.GetEntityCell(pool) });
            Assert.That(Read(mats[0]), Does.Contain(guards ? "Go around" : "cross dry"));
            if (guards) return;
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            Assert.AreEqual(Actor.ID, mats[0].GetPart<FirmMirePart>().Walker);
            Carry("FireClay").GetPart<StackerPart>().StackCount = 5;
            Assert.That(Read(mats[1]), Does.Contain("Finish crossing"));
        }

        [Test]
        public void ReissuingAnIdenticalGrantDoesNotReviveARetainedChoice()
        {
            var box = Box();
            var stock = Boards(2);
            Assert.True(box.GetPart<ContainerPart>().AddItem(stock));
            var permit = new CargoPermitPart { Principal = Place("Villager", 9, 11) };
            box.AddPart(permit);
            var sled = Carry("CargoSled");
            const CargoUse use = CargoUse.Couple | CargoUse.Open | CargoUse.Haul | CargoUse.Withdraw;
            Assert.True(permit.Assign(permit.Principal, Actor, use, WorldClock.CurrentTick + 50));
            string board = Choice(box, "TakePublicCargoUnit|");
            string fit = Choice(sled, "FitCargoSled|");
            CollectionAssert.DoesNotContain(InventorySystem.GetDepositContainers(Actor, Zone), box);
            Assert.True(permit.Revoke(permit.Principal));
            Assert.True(permit.Assign(permit.Principal, Actor, use, WorldClock.CurrentTick + 50));
            Assert.False(Act(sled, fit));
            Assert.False(Act(box, board));
            Assert.AreEqual(2, stock.GetPart<StackerPart>().StackCount);
            Assert.True(Act(box, Choice(box, "TakePublicCargoUnit|")));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DirectAndSupportedMenuRowsSurviveEitherProducerOrder(bool reverse)
        {
            var box = Box();
            Equip(box);
            var sled = Carry("CargoSled");
            var gear = sled.GetPart<CargoFittingsPart>();
            Assert.NotNull(gear);
            if (reverse)
            {
                var linkage = sled.GetPart<CargoSledPart>();
                sled.RemovePart(linkage);
                sled.AddPart(linkage);
            }
            Give(Actor, "SalvagedTimber", "KnotflaxCord");
            var rows = Actions(sled);
            Assert.True(rows.Any(a => a.Command.StartsWith("ImproveCargo|Frame|")));
            Assert.True(Act(sled, rows.Single(a => a.Command.StartsWith("FitCargoSled|")).Command));
            var atRest = Actions(sled);
            string stale = atRest.Single(a => a.Command.StartsWith("TakeCargoSled|")).Command;
            Assert.True(Act(sled, atRest.Single(a => a.Command.StartsWith("ImproveCargo|Frame|")).Command));
            Assert.False(Act(sled, stale));
            Assert.True(Act(sled, Choice(sled, "TakeCargoSled|")));
            Assert.AreEqual(1, gear.Frame);
            Assert.AreEqual(8, InventoryPart.GetItemWeight(sled));
            Give(Actor, "SalvagedTimber", "KnotflaxCord");
            var choice = CellMenu(11, 10).Single(row => row.Command.StartsWith("ImproveCargo|Frame|1|" + box.ID));
            Assert.True(ChooseRow(choice, 11, 10));
            Assert.AreEqual(36, CargoCapacityRules.Inspect(box, Actor).Limit);
        }

        [Test]
        public void HandDeliveryAndAnEmptyBoxAreRealAlternativesAtTwentySixPounds()
        {
            var box = Place("FreightBox", 11, 10);
            var first = Boards(20);
            var second = Boards(6);
            Assert.True(Pack.AddObject(first));
            Assert.True(Pack.AddObject(second));
            Assert.AreEqual(26, Pack.GetCarriedWeight());
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(Actor, box, Zone));
            Assert.AreEqual(38, Pack.GetCarriedWeight() + DragRules.WeightOf(box));
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            Assert.IsTrue(Pack.Contains(first) && Pack.Contains(second));
            Assert.AreSame(Zone.GetCell(10, 11), Zone.GetEntityCell(box));
        }

        [TestCase("duplicate")]
        [TestCase("cycle")]
        [TestCase("owner")]
        [TestCase("oversize")]
        [TestCase("overflow")]
        [TestCase("hidden")]
        [TestCase("locked")]
        public void UnsafeOrUndisclosedForecastDoesNotRevealCargo(string change)
        {
            var host = Box();
            var container = host.GetPart<ContainerPart>();
            var stock = Boards(2);
            Assert.True(container.AddItem(stock));
            var at = Zone.GetEntityCell(host);
            switch (change)
            {
                case "duplicate": container.Contents.Add(stock); break;
                case "cycle": container.Contents.Add(host); break;
                case "owner": stock.GetPart<PhysicsPart>().InInventory = Actor; break;
                case "oversize": stock.GetPart<StackerPart>().StackCount = 21; break;
                case "overflow": stock.GetPart<PhysicsPart>().Weight = int.MaxValue; break;
                case "hidden": at.IsVisible = at.Explored = false; break;
                case "locked": container.Locked = true; break;
            }
            var forecast = CargoCapacityRules.Inspect(host, Actor);
            Assert.False(forecast.Valid);
            Assert.False(forecast.Fits);
            Assert.AreEqual(0, forecast.Gross);
            if (change == "locked" || change == "hidden") Assert.AreEqual(74, DragRules.WeightOf(host));
            Assert.AreEqual(change != "hidden", at.Explored);
        }
    }
}
