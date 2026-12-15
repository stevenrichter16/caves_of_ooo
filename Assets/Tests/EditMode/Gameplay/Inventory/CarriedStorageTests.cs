using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CarriedStorageTests : FiftyWorldFixture
    {
        [TestCase(false)]
        [TestCase(true)]
        public void ExactCampBoxMovesTheSameItemAndRetainsTheSameCarriedMassAndPenalty(bool hardLimit)
        {
            var box = Carry("CampBox");
            var item = Loose("test-bulky-good", 5);
            item.AddPart(new HandlingPart { CarryMovePenalty = 3 });
            item.AddPart(new TakenCounterPart());
            Assert.True(Pack.AddObject(item));
            int total = Pack.GetCarriedWeight();
            int speed = Actor.GetStat("Speed").Penalty;
            Pack.MaxWeight = total;

            Assert.True(CarriedStorage.TryDeposit(Actor, box, item, Zone, out string failure), failure);
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(item));
            Assert.That(item.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.False(Pack.Objects.Contains(item));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(total));
            Assert.That(Actor.GetStat("Speed").Penalty, Is.EqualTo(speed));

            // Reorganization remains possible when a saved pack already
            // exceeds a reduced capacity.
            Pack.MaxWeight = hardLimit ? total - 1 : -1;
            if (!hardLimit)
            {
                Actor.GetStat("Strength").BaseValue = 1;
                Assert.That(Pack.GetMaxCarryWeight(), Is.LessThan(total));
            }
            Assert.True(CarriedStorage.TryWithdraw(Actor, box, item, Zone, out failure), failure);
            Assert.That(item.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
            Assert.That(Pack.Objects.Single(owner => owner.ID == item.ID), Is.SameAs(item));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(total));
            Assert.That(Actor.GetStat("Speed").Penalty, Is.EqualTo(speed));
            Assert.That(item.GetPart<TakenCounterPart>().Count, Is.Zero);
        }

        [Test]
        public void FullStorageUsesTheCombinedAllowanceRatherThanTheOrdinarySingleLoadLift()
        {
            Actor.GetStat("Strength").BaseValue = 6;
            Pack.MaxWeight = -1;
            var satchel = Satchel(2);
            var stock = Loose("test-stored-good", 20);
            Assert.True(satchel.GetPart<ContainerPart>().AddItem(stock));
            Assert.True(Zone.AddEntity(satchel, 10, 10));
            Assert.False(HandlingService.CanLift(Actor, satchel, out _));
            Assert.That(Pack.GetCarriedWeight() + InventoryPart.GetItemWeight(satchel), Is.LessThan(Pack.GetMaxCarryWeight()));
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(satchel), Actor, Zone).Success);
            Assert.True(CarriedStorage.IsCarried(Actor, satchel));

            var loose = Loose("test-heavy-loose-good", 20);
            Assert.True(Zone.AddEntity(loose, 10, 10));
            Assert.False(InventorySystem.ExecuteCommand(new PickupCommand(loose), Actor, Zone).Success);
        }

        [Test]
        public void OrdinaryPackInsertionAlsoHonorsTheVesselCarryLimit()
        {
            Actor.GetStat("Strength").BaseValue = 6;
            Pack.MaxWeight = -1;
            int room = Pack.GetMaxCarryWeight() - Pack.GetCarriedWeight();
            Assert.Greater(room, 1);
            Assert.True(Pack.AddObject(Loose("test-existing-load", room - 1)));
            Assert.True(Pack.AddObject(Satchel(2)));
            Assert.AreEqual(Pack.GetMaxCarryWeight(), Pack.GetCarriedWeight());
            var excess = Satchel(2);
            Assert.False(Pack.AddObject(excess));
            Assert.IsNull(excess.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void TakingStorageFromAChestUsesTheSameCombinedAllowance()
        {
            Actor.GetStat("Strength").BaseValue = 6;
            Pack.MaxWeight = -1;
            var chest = Place("Chest");
            var container = chest.GetPart<ContainerPart>();
            var satchel = Satchel(2);
            var stock = Loose("test-stored-good", 20);
            var loose = Loose("test-heavy-loose-good", 20);
            Assert.True(satchel.GetPart<ContainerPart>().AddItem(stock));
            Assert.True(container.AddItem(satchel));
            Assert.True(container.AddItem(loose));
            Assert.False(HandlingService.CanLift(Actor, satchel, out _));
            int limit = Pack.GetMaxCarryWeight();
            var ballast = Loose("test-pack-ballast", limit - Pack.GetCarriedWeight() - 20);
            Assert.True(Pack.AddObject(ballast));

            TakeFromContainerCommand Take(Entity item) => new TakeFromContainerCommand(chest, item);
            Assert.False(InventorySystem.ExecuteCommand(Take(satchel), Actor, Zone).Success);
            Assert.That(satchel.GetPart<PhysicsPart>().InInventory, Is.SameAs(chest));
            Assert.That(stock.GetPart<PhysicsPart>().InInventory, Is.SameAs(satchel));
            ballast.GetPart<PhysicsPart>().Weight--;
            Assert.True(Zone.MoveEntity(Actor, 20, 20));
            Assert.False(InventorySystem.ExecuteCommand(Take(satchel), Actor, Zone).Success);
            Assert.True(Zone.MoveEntity(Actor, 10, 10));
            Assert.True(InventorySystem.ExecuteCommand(Take(satchel), Actor, Zone).Success);
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(limit));
            Assert.True(CarriedStorage.IsCarried(Actor, satchel));
            Assert.That(stock.GetPart<PhysicsPart>().InInventory, Is.SameAs(satchel));
            Assert.False(InventorySystem.ExecuteCommand(Take(loose), Actor, Zone).Success);
            Assert.That(container.Contents.Single(), Is.SameAs(loose));
        }

        [Test]
        public void ExistingEntryLimitAllowsOnlyAFullCompatibleMerge()
        {
            var satchel = CarrySatchel(1);
            var original = Loose("test-merge-good", 2, 2);
            var second = Loose("test-merge-good", 2, 3);
            var different = Loose("test-different-good", 2);
            Assert.True(satchel.GetPart<ContainerPart>().AddItem(original));
            Assert.True(Pack.AddObject(second));
            Assert.True(Pack.AddObject(different));
            int total = Pack.GetCarriedWeight();
            Assert.False(CarriedStorage.CanDeposit(Actor, satchel, different, Zone, out _));
            Assert.True(CarriedStorage.TryDeposit(Actor, satchel, second, Zone, out string failure), failure);
            Assert.That(satchel.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(original));
            Assert.That(original.GetPart<StackerPart>().StackCount, Is.EqualTo(5));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(total));
        }

        [Test]
        public void APostMergeMassChangeRollsBackBothExactStacks()
        {
            var satchel = CarrySatchel(1);
            var original = Loose("test-merge-good", 4, 2);
            var second = Loose("test-merge-good", 2, 3);
            Assert.True(satchel.GetPart<ContainerPart>().AddItem(original));
            Assert.True(Pack.AddObject(second));
            Assert.True(original.GetPart<StackerPart>().CanStackWith(second));
            int total = Pack.GetCarriedWeight();

            Assert.False(CarriedStorage.TryDeposit(Actor, satchel, second, Zone, out _));
            Assert.That(satchel.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(original));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(total));
            Assert.That(original.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(second.GetPart<StackerPart>().StackCount, Is.EqualTo(3));
            Assert.That(second.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
        }

        [Test]
        public void FailedWithdrawalRestoresContentsAndTheMovementPenalty()
        {
            var satchel = CarrySatchel(2);
            var resident = Loose("test-merge-good", 4, 2);
            var stored = Loose("test-merge-good", 2, 3);
            resident.AddPart(new HandlingPart { CarryMovePenalty = 3 });
            stored.AddPart(new HandlingPart { CarryMovePenalty = 3 });
            Assert.True(satchel.GetPart<ContainerPart>().AddItem(stored));
            Assert.True(Pack.AddObject(resident));
            Assert.True(resident.GetPart<StackerPart>().CanStackWith(stored));
            int mass = Pack.GetCarriedWeight();
            int speed = Actor.GetStat("Speed").Penalty;

            Assert.False(CarriedStorage.TryWithdraw(Actor, satchel, stored, Zone, out _));
            Assert.That(satchel.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(stored));
            Assert.That(stored.GetPart<PhysicsPart>().InInventory, Is.SameAs(satchel));
            Assert.That(resident.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(stored.GetPart<StackerPart>().StackCount, Is.EqualTo(3));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(mass));
            Assert.That(Actor.GetStat("Speed").Penalty, Is.EqualTo(speed));
        }

        [Test]
        public void StaleLockWrongZoneNestedStorageAndAliasAreRefused()
        {
            var satchel = CarrySatchel(6);
            var item = Loose("test-good", 2);
            Assert.True(Pack.AddObject(item));
            Assert.True(CarriedStorage.CanDeposit(Actor, satchel, item, Zone, out _));
            Assert.False(CarriedStorage.TryDeposit(Actor, satchel, item, new Zone(Zone.ZoneID), out _));
            Assert.False(CarriedStorage.TryDeposit(Actor, satchel, satchel, Zone, out _));
            Assert.False(CarriedStorage.TryDeposit(Actor, satchel, CarrySatchel(2), Zone, out _));
            Assert.False(CarriedStorage.IsEligible(Carry("LiningClayParcel")));
            satchel.GetPart<ContainerPart>().Locked = true;
            Assert.False(CarriedStorage.TryDeposit(Actor, satchel, item, Zone, out _));
            satchel.GetPart<ContainerPart>().Locked = false;
            Assert.True(CarriedStorage.TryDeposit(Actor, satchel, item, Zone, out string failure), failure);
            Pack.Objects.Add(item);
            Assert.False(CarriedStorage.IsCarried(Actor, satchel));
            Assert.False(CarriedStorage.TryWithdraw(Actor, satchel, item, Zone, out _));
            Assert.That(item.GetPart<PhysicsPart>().InInventory, Is.SameAs(satchel));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OrdinaryPickupCountsShellAndContentsAtTheLowerApplicableLimit(bool hardLimit)
        {
            var satchel = Satchel(2);
            var stock = Loose("test-stored-good", 4);
            Assert.True(satchel.GetPart<ContainerPart>().AddItem(stock));
            Assert.True(Zone.AddEntity(satchel, 10, 10));
            int strengthLimit = Pack.GetMaxCarryWeight();
            Assert.That(strengthLimit, Is.GreaterThan(11));
            int limit = hardLimit ? strengthLimit - 5 : strengthLimit;
            Pack.MaxWeight = hardLimit ? limit : -1;
            var weights = Loose("test-pack-ballast", limit - Pack.GetCarriedWeight() - 4);
            Assert.True(Pack.AddObject(weights));

            Assert.False(InventorySystem.ExecuteCommand(new PickupCommand(satchel), Actor, Zone).Success);
            Assert.That(Zone.GetEntityCell(satchel), Is.Not.Null);
            Assert.That(stock.GetPart<PhysicsPart>().InInventory, Is.SameAs(satchel));
            weights.GetPart<PhysicsPart>().Weight--;
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(satchel), Actor, Zone).Success);
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(limit));
            Assert.True(CarriedStorage.IsCarried(Actor, satchel));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CampBoxTakeUpUsesTheSameLowerLimitWithoutSpilling(bool hardLimit)
        {
            var box = Place("CampBox");
            var stock = Loose("test-stored-good", 4);
            Assert.True(box.GetPart<ContainerPart>().AddItem(stock));
            Stand(box);
            int boxWeight = InventoryPart.GetItemWeight(box);
            int strengthLimit = Pack.GetMaxCarryWeight();
            int limit = hardLimit ? strengthLimit - 5 : strengthLimit;
            Pack.MaxWeight = hardLimit ? limit : -1;
            var weights = Loose("test-pack-ballast", limit - Pack.GetCarriedWeight() - boxWeight + 1);
            Assert.True(Pack.AddObject(weights));
            string command = "TakeUp|" + Uri.EscapeDataString(Zone.ZoneID) + "|" + box.ID;

            Assert.False(Act(box, command));
            Assert.That(Zone.GetEntityCell(box), Is.Not.Null);
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(stock));
            weights.GetPart<PhysicsPart>().Weight--;
            Assert.True(Act(box, command));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(limit));
            Assert.True(CarriedStorage.IsCarried(Actor, box));
            Assert.That(stock.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
        }

        [TestCase("CampBox", false)]
        [TestCase("BaseChest", true)]
        public void PackingAWholeCampWithStorageUsesTheTotalLoadRegardlessOfFixtureOrder(string blueprint, bool hardLimit)
        {
            var box = Place(blueprint, hardLimit ? 12 : 11, 10);
            var bench = Place("CampBench", hardLimit ? 11 : 12, 10);
            var target = hardLimit ? bench : box;
            var cargo = Factory.CreateEntity("SalvagedTimber");
            cargo.GetPart<StackerPart>().StackCount = 4;
            int emptyBoxWeight = InventoryPart.GetItemWeight(box);
            var storage = box.GetPart<ContainerPart>();
            Assert.True(storage.AddItem(cargo));
            Stand(box);
            Stand(bench);
            var boxCell = Zone.GetEntityCell(box);
            var benchCell = Zone.GetEntityCell(bench);
            boxCell.Explored = boxCell.IsVisible = true;
            benchCell.Explored = benchCell.IsVisible = true;
            var targetCell = Zone.GetEntityCell(target);
            InventoryAction PackUpRow() => WorldInteractionSystem.GatherCellActions(target, targetCell, Actor)
                .Single(action => action.Name == "PackUpCamp");

            int strengthLimit = Pack.GetMaxCarryWeight();
            int limit = hardLimit ? strengthLimit - 5 : strengthLimit;
            Pack.MaxWeight = hardLimit ? limit : -1;
            int boxWeight = InventoryPart.GetItemWeight(box);
            int benchWeight = InventoryPart.GetItemWeight(bench);
            var ballast = Loose("test-pack-ballast", limit - Pack.GetCarriedWeight() - boxWeight - benchWeight);
            Assert.True(Pack.AddObject(ballast));
            var exactFit = PackUpRow();
            Assert.False(exactFit.IsDisabled, "the whole camp fits exactly");

            ballast.GetPart<PhysicsPart>().Weight++;
            int room = limit - Pack.GetCarriedWeight();
            Assert.That(boxWeight, Is.LessThanOrEqualTo(room), "the loaded storage fits by itself");
            Assert.That(benchWeight, Is.LessThanOrEqualTo(room), "the bench fits by itself");
            Assert.That(emptyBoxWeight + benchWeight, Is.LessThanOrEqualTo(room), "the contents tip the combined load over");
            Assert.That(boxWeight + benchWeight, Is.EqualTo(room + 1));

            int before = Clock.TickCount;
            Assert.False(Act(target, exactFit.Command), "the previously enabled command must recheck the load");
            Assert.That(Clock.TickCount, Is.EqualTo(before));
            Assert.That(Zone.GetEntityCell(box), Is.SameAs(boxCell));
            Assert.That(Zone.GetEntityCell(bench), Is.SameAs(benchCell));
            Assert.That(storage.Contents.Single(), Is.SameAs(cargo));
            Assert.That(cargo.GetPart<StackerPart>().StackCount, Is.EqualTo(4));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            var overweight = PackUpRow();
            Assert.That(overweight.IsDisabled, Is.True);
            Assert.That(overweight.DisabledCode, Is.EqualTo("overweight-load"));

            ballast.GetPart<PhysicsPart>().Weight--;
            var retry = PackUpRow();
            Assert.False(retry.IsDisabled);
            Assert.True(Act(target, retry.Command));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(limit));
            Assert.That(Pack.Objects, Does.Contain(bench));
            Assert.True(CarriedStorage.IsCarried(Actor, box));
            Assert.That(storage.Contents.Single(), Is.SameAs(cargo));
            Assert.That(cargo.GetPart<StackerPart>().StackCount, Is.EqualTo(4));
            Assert.That(cargo.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
        }

        [Test]
        public void ATrayThatCannotFitInThePackExplainsItsTakeUpLimit()
        {
            var tray = Place("CampSettlingTray", 11, 10);
            Stand(tray);
            var trayCell = Zone.GetEntityCell(tray);
            trayCell.Explored = trayCell.IsVisible = true;
            InventoryAction TakeUpRow() => WorldInteractionSystem.GatherCellActions(tray, trayCell, Actor)
                .Single(row => row.Name == "TakeUpFixture");
            Pack.MaxWeight = Pack.GetCarriedWeight() + InventoryPart.GetItemWeight(tray) - 1;

            var takeUp = TakeUpRow();
            Assert.That(takeUp.DisabledCode, Is.EqualTo("overweight-load"));
            Assert.That(takeUp.DisabledReason, Does.Contain("carry limit"));
            Assert.That(Zone.GetEntityCell(tray), Is.SameAs(trayCell));

            Pack.MaxWeight++;
            takeUp = TakeUpRow();
            Assert.That(takeUp.IsDisabled, Is.False);
            Assert.That(Act(tray, takeUp.Command), Is.True);
            Assert.That(Pack.Objects, Does.Contain(tray));
        }

        [Test]
        public void SaturatedWeightDoesNotWrapIntoRoomForAnotherItem()
        {
            Pack.MaxWeight = -1;
            Assert.True(Pack.AddObject(Loose("test-huge-stack", int.MaxValue, 2)));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(int.MaxValue));
            Pack.MaxWeight = int.MaxValue;
            Assert.False(Pack.AddObject(Loose("test-one-more", 1)));
        }

        [TestCase("FieldSatchel", "IronKey", "LockedDoor")]
        [TestCase("CampBox", "SpareIronKey", "LockedChest")]
        [TestCase("BaseChest", "IronKey", "Reliquary")]
        [TestCase("WovenBasket", "SpareIronKey", "StrongBox")]
        [TestCase("FieldSatchel", "SpareIronKey", "StrongBox")]
        [TestCase("FieldSatchel", "CounterStoreKey", "CounterStoreChest")]
        [TestCase("FieldSatchel", "CurationCounterfoil", "CurationToolCabinet")]
        [TestCase("FieldSatchel", "CurationInspectionKey", "CurationQuarantineGate")]
        [TestCase("FieldSatchel", "StillleafKey", "SealedLibraryDoor")]
        public void CarriedKeyOpensItsMatchingLockAndStaysInItsHolder(string holderName, string keyName, string lockName)
        {
            var holder = Carry(holderName);
            var key = Carry(keyName);
            var target = Place(lockName);
            Assert.True(CarriedStorage.TryDeposit(Actor, holder, key, Zone, out string reason), reason);
            if (keyName == "StillleafKey")
                Assert.True(StillleafCustody.HasKey(Actor), "archive custody recognizes the same reachable key");
            var attempt = GameEvent.New("AttemptUnlock");
            attempt.SetParameter("Actor", (object)Actor);
            target.FireEvent(attempt);
            Assert.That(attempt.GetParameter<Entity>("KeyUsed"), Is.SameAs(key));
            attempt.Release();
            Assert.False(target.GetPart<LockPart>().IsLocked);
            Assert.That(key.GetPart<PhysicsPart>().InInventory, Is.SameAs(holder));
            CollectionAssert.Contains(holder.GetPart<ContainerPart>().Contents, key);
        }

        [TestCase("locked holder")]
        [TestCase("reserved holder")]
        [TestCase("reserved key")]
        [TestCase("wrong key")]
        [TestCase("ground holder")]
        [TestCase("wrong door owner")]
        public void UnavailableStoredKeyCannotOpenTheLock(string condition)
        {
            var holder = Carry("FieldSatchel");
            var key = Carry(condition == "wrong key" ? "CounterStoreKey" : "SpareIronKey");
            Assert.True(CarriedStorage.TryDeposit(Actor, holder, key, Zone, out string reason), reason);
            var target = Place("StrongBox");
            if (condition == "locked holder") holder.GetPart<ContainerPart>().Locked = true;
            if (condition == "reserved holder") holder.AddPart(new LocalPorterReservationPart());
            if (condition == "reserved key") key.AddPart(new LocalPorterReservationPart());
            if (condition == "ground holder") { Pack.RemoveObject(holder); Assert.True(Zone.AddEntity(holder, 10, 10)); }
            if (condition == "wrong door owner") target.AddPart(new DoorPart { OwnerId = "someone-else" });
            Act(target, "Unlock");
            Assert.True(target.GetPart<LockPart>().IsLocked);
            Assert.That(key.GetPart<PhysicsPart>().InInventory, Is.SameAs(holder));
        }

        [Test]
        public void WhenBothKeysFitTheExistingLooseKeyIsUsedFirst()
        {
            var holder = Carry("FieldSatchel");
            var stored = Carry("SpareIronKey");
            Assert.True(CarriedStorage.TryDeposit(Actor, holder, stored, Zone, out string reason), reason);
            var loose = Carry("IronKey");
            var target = Place("StrongBox");
            var attempt = GameEvent.New("AttemptUnlock");
            attempt.SetParameter("Actor", (object)Actor);
            target.FireEvent(attempt);
            Assert.That(attempt.GetParameter<Entity>("KeyUsed"), Is.SameAs(loose));
            attempt.Release();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BasketKeepsOpenAndLetsYouTakeDropAndRecoverTheSameLoad(bool loaded)
        {
            var basket = Place("WovenBasket");
            var contents = basket.GetPart<ContainerPart>();
            var sprig = Factory.CreateEntity("MendleafSprig");
            if (loaded) Assert.True(contents.AddItem(sprig));
            int before = Pack.GetCarriedWeight();
            Assert.True(CellMenu(11, 10).Any(a => a.Command == "OpenContainer"));
            Assert.True(CellMenu(11, 10).Any(a => a.Command == "Take" && !a.IsDisabled));
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(basket), Actor, Zone).Success);
            Assert.True(CarriedStorage.IsCarried(Actor, basket));
            Assert.AreEqual(before + 1 + (loaded ? InventoryPart.GetItemWeight(sprig) : 0), Pack.GetCarriedWeight());
            if (!loaded) Assert.True(Pack.AddObject(sprig));
            int mass = Pack.GetCarriedWeight();
            if (loaded) Assert.True(CarriedStorage.TryWithdraw(Actor, basket, sprig, Zone, out _));
            Assert.True(CarriedStorage.TryDeposit(Actor, basket, sprig, Zone, out _));
            Assert.AreEqual(mass, Pack.GetCarriedWeight());
            Assert.True(InventorySystem.ExecuteCommand(new DropCommand(basket), Actor, Zone).Success);
            Assert.AreSame(Zone.GetEntityCell(Actor), Zone.GetEntityCell(basket));
            Assert.AreSame(basket, sprig.GetPart<PhysicsPart>().InInventory);
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(basket), Actor, Zone).Success);
            Assert.AreSame(sprig, contents.Contents.Single());
            Assert.AreEqual(mass, Pack.GetCarriedWeight());
            Assert.False(CarriedStorage.TryDeposit(Actor, basket, Carry("FieldSatchel"), Zone, out _));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BasketChecksTheCombinedLoadAtTheLastPound(bool hardLimit)
        {
            var basket = Place("WovenBasket");
            var goods = Loose("fruit", 2, 3);
            Assert.True(basket.GetPart<ContainerPart>().AddItem(goods));
            int limit = Pack.GetMaxCarryWeight() - (hardLimit ? 5 : 0);
            Pack.MaxWeight = hardLimit ? limit : -1;
            var ballast = Loose("ballast", limit - Pack.GetCarriedWeight() - 6);
            Assert.True(Pack.AddObject(ballast));
            Assert.False(InventorySystem.ExecuteCommand(new PickupCommand(basket), Actor, Zone).Success);
            Assert.AreSame(basket, goods.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(Zone.GetCell(11,10), Zone.GetEntityCell(basket));
            ballast.GetPart<PhysicsPart>().Weight--;
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(basket), Actor, Zone).Success);
            Assert.AreEqual(limit, Pack.GetCarriedWeight());
        }

        [TestCase("WovenBasket")] [TestCase("FieldSatchel")]
        [TestCase("CampBox")] [TestCase("BaseChest")]
        public void WalkOntoLooseStorageForGroundPickup(string name)
        {
            var holder = Place(name);
            Assert.True(holder.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("Honeycomb")));
            Assert.False(Zone.GetEntityCell(holder).BlocksMovement());
        }

        [TestCase("old", false)] [TestCase("portable", false)]
        [TestCase("solid", true)] [TestCase("different", true)] [TestCase("handled", true)]
        public void SavedWickerOnlyLosesTheUnintendedMovementBlock(string kind, bool blocking)
        {
            var basket = kind == "portable" ? Factory.CreateEntity("WovenBasket") : OldBasket();
            var material = basket.GetPart<MaterialPart>();
            material.MaterialTagsRaw = kind == "different" ? "Solid,Organic,Combustible,Heavy" : "Solid,Organic,Combustible";
            material.Initialize();
            if (kind == "solid" || kind == "handled") AlterBasket(basket, kind);
            Assert.True(basket.HasTag("Solid"));
            for (int cycle = 0; cycle < 2; cycle++)
            {
                basket = PartRoundTripHelper.RoundTripEntityViaTokenGraph(basket, Factory);
                material = basket.GetPart<MaterialPart>();
                Assert.AreEqual(blocking, basket.HasTag("Solid"));
                Assert.AreEqual(blocking, material.MaterialTags.Contains("Solid"));
                Assert.AreEqual(blocking, material.MaterialTagsRaw.Contains("Solid"));
                Assert.True(basket.HasTag("Organic") && basket.HasTag("Combustible"));
            }
        }

        Entity OldBasket()
        {
            var basket = Factory.CreateEntity("WovenBasket");
            basket.Tags.Remove("PortableBasket");
            if (basket.GetPart<ContainerLoadPart>() is ContainerLoadPart load) basket.RemovePart(load);
            var physics = basket.GetPart<PhysicsPart>();
            physics.Takeable = false;
            physics.Weight = 0;
            return basket;
        }

        [Test]
        public void OldBasketKeepsItsIdentityContentsAndTextAndMigratesOnlyOnce()
        {
            var basket = OldBasket();
            var item = Factory.CreateEntity("Honeycomb");
            Assert.True(basket.GetPart<ContainerPart>().AddItem(item));
            basket.GetPart<ExaminablePart>().Text = "A gift for the journey.";
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(basket, Factory);
            Assert.True(CarriedStorage.IsEligible(restored));
            Assert.AreEqual(basket.ID, restored.ID);
            Assert.AreEqual("A gift for the journey.", restored.GetPart<ExaminablePart>().Text);
            var saved = restored.GetPart<ContainerPart>().Contents.Single();
            Assert.AreEqual(item.ID, saved.ID);
            Assert.AreSame(restored, saved.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1 + InventoryPart.GetItemWeight(saved), InventoryPart.GetItemWeight(restored));
            restored.RemovePart(restored.GetPart<ContainerLoadPart>());
            restored.GetPart<PhysicsPart>().Takeable = false;
            restored.GetPart<PhysicsPart>().Weight = 0;
            var again = PartRoundTripHelper.RoundTripEntityViaTokenGraph(restored, Factory);
            Assert.False(again.HasPart<ContainerLoadPart>());
            Assert.False(again.GetPart<PhysicsPart>().Takeable);
        }

        [TestCase("locked")] [TestCase("handled")] [TestCase("installation")]
        [TestCase("delivery")] [TestCase("porter")] [TestCase("altered")] [TestCase("solid")]
        [TestCase("public")] [TestCase("marked")] [TestCase("heavy")]
        public void OldBasketExcludesFixedAndAlteredStorage(string condition)
        {
            var basket = OldBasket();
            AlterBasket(basket, condition);
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(basket, Factory);
            Assert.False(restored.GetPart<PhysicsPart>().Takeable);
            Assert.False(restored.HasPart<ContainerLoadPart>());
        }

        static void AlterBasket(Entity basket, string condition)
        {
            switch (condition)
            {
                case "handled": basket.AddPart(new HandlingPart { Carryable = false }); break;
                case "locked": basket.GetPart<ContainerPart>().Locked = true; break;
                case "altered": basket.GetPart<ContainerPart>().MaxItems = 7; break;
                case "installation": basket.AddPart(new InstallationMarkerPart()); break;
                case "delivery": basket.AddPart(new DeliveryStoragePart()); break;
                case "porter": basket.AddPart(new LocalPorterReservationPart()); break;
                case "solid": basket.GetPart<PhysicsPart>().Solid = true; break;
                case "public": basket.AddPart(new PublicCargoStoragePart()); break;
                case "marked": basket.SetIntProperty("MorrowfastDryGoodsCache", 1); break;
                case "heavy": basket.GetPart<PhysicsPart>().Weight = 35; break;
            }
        }

        [TestCase("locked")] [TestCase("handled")] [TestCase("installation")]
        [TestCase("delivery")] [TestCase("porter")] [TestCase("altered")] [TestCase("solid")]
        [TestCase("public")] [TestCase("marked")] [TestCase("heavy")]
        [TestCase("reserved child")] [TestCase("alias")] [TestCase("nested")] [TestCase("missing load")]
        public void BasketCannotSmuggleProtectedOrInvalidLoads(string condition)
        {
            var basket = Place("WovenBasket");
            var item = Factory.CreateEntity(condition == "nested" ? "FieldSatchel" : "Honeycomb");
            Assert.True(basket.GetPart<ContainerPart>().AddItem(item));
            AlterBasket(basket, condition);
            if (condition == "reserved child") item.AddPart(new LocalPorterReservationPart());
            if (condition == "alias") Pack.Objects.Add(item);
            if (condition == "missing load" && basket.GetPart<ContainerLoadPart>() is ContainerLoadPart load) basket.RemovePart(load);
            Assert.False(InventorySystem.ExecuteCommand(new PickupCommand(basket), Actor, Zone).Success);
            Assert.AreSame(Zone.GetCell(11,10), Zone.GetEntityCell(basket));
            Assert.AreSame(basket, item.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("BeforeBeingPickedUp", false)] [TestCase("Taken", false)]
        [TestCase("BeforeBeingPickedUp", true)] [TestCase("Taken", true)]
        public void BasketRejectsLateReservationOrLoadChange(string hook, bool reserve)
        {
            var basket = Place("WovenBasket");
            var stock = Factory.CreateEntity("Honeycomb");
            Assert.True(basket.GetPart<ContainerPart>().AddItem(stock));
            var change = new BasketHook { Hook = hook, Reserve = reserve };
            basket.AddPart(change);
            int mass = Pack.GetCarriedWeight();
            Assert.False(InventorySystem.ExecuteCommand(new PickupCommand(basket), Actor, Zone).Success);
            Assert.True(change.Fired);
            Assert.AreSame(Zone.GetCell(11,10), Zone.GetEntityCell(basket));
            Assert.False(Pack.Objects.Contains(basket));
            Assert.AreSame(basket, stock.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(mass, Pack.GetCarriedWeight());
        }

        sealed class BasketHook : Part
        {
            public string Hook;
            public bool Reserve, Fired;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != Hook || Fired) return true;
                Fired = true;
                if (Reserve) ParentEntity.AddPart(new LocalPorterReservationPart());
                else ParentEntity.GetPart<ContainerPart>().AddItem(Loose("fruit", 1));
                return true;
            }
        }

        [TestCase("BeforeBeingPickedUp")]
        [TestCase("Taken")]
        public void InterruptedBasketTransferRespectsTheNewLocation(string hook)
        {
            var basket = Place("WovenBasket");
            var destination = Place("Chest", 9, 10);
            var stock = Factory.CreateEntity("Honeycomb");
            Assert.True(basket.GetPart<ContainerPart>().AddItem(stock));
            var move = new MoveBasket { Hook = hook, Zone = Zone, Pack = Pack, Destination = destination };
            basket.AddPart(move);
            int mass = Pack.GetCarriedWeight();
            Assert.False(InventorySystem.ExecuteCommand(new PickupCommand(basket), Actor, Zone).Success);
            Assert.True(move.Moved);
            Assert.False(Pack.Objects.Contains(basket));
            Assert.AreEqual(mass, Pack.GetCarriedWeight());
            Assert.AreSame(basket, stock.GetPart<PhysicsPart>().InInventory);
            if (hook == "Taken")
            {
                Assert.IsNull(Zone.GetEntityCell(basket));
                Assert.AreSame(destination, basket.GetPart<PhysicsPart>().InInventory);
                Assert.AreSame(basket, destination.GetPart<ContainerPart>().Contents.Single());
            }
            else Assert.AreSame(Zone.GetCell(20,10), Zone.GetEntityCell(basket));
        }

        sealed class MoveBasket : Part
        {
            public string Hook;
            public Zone Zone;
            public Entity Destination;
            public InventoryPart Pack;
            public bool Moved;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != Hook || Moved) return true;
                if (Hook == "Taken") Moved = Pack.RemoveObject(ParentEntity) && Destination.GetPart<ContainerPart>().AddItem(ParentEntity);
                else { Zone.MoveEntity(ParentEntity, 20, 10); Moved = true; }
                return true;
            }
        }

        [TestCase("WovenBasket")] [TestCase("FieldSatchel")]
        [TestCase("CampBox")] [TestCase("BaseChest")]
        public void StoredCoinsStayPhysicalUntilWithdrawnThenCreditThePurseOnce(string name)
        {
            var holder = Place(name);
            var coins = Factory.CreateEntity("GoldCoin");
            if (!coins.HasPart<StackerPart>()) coins.AddPart(new StackerPart { MaxStack = 20 });
            coins.GetPart<StackerPart>().StackCount = 3;
            Assert.True(holder.GetPart<ContainerPart>().AddItem(coins));
            TradeSystem.SetDrams(Actor, 17);
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(holder), Actor, Zone).Success);
            Assert.AreSame(holder, coins.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(17, TradeSystem.GetDrams(Actor));
            int mass = Pack.GetCarriedWeight();
            int weight = InventoryPart.GetItemWeight(coins);
            Assert.True(CarriedStorage.TryWithdraw(Actor, holder, coins, Zone, out var failure), failure);
            Assert.AreEqual(32, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(mass - weight, Pack.GetCarriedWeight());
            Assert.AreEqual(0, coins.GetPart<StackerPart>().StackCount);
            Assert.False(Pack.Objects.Contains(coins));
            Assert.False(CarriedStorage.TryWithdraw(Actor, holder, coins, Zone, out _));
            Assert.AreEqual(32, TradeSystem.GetDrams(Actor));
        }

        [Test]
        public void StoredCoinCannotOverflowThePurseOrDisappearOnFailure()
        {
            var holder = Carry("WovenBasket");
            var coin = Factory.CreateEntity("GoldCoin");
            Assert.True(holder.GetPart<ContainerPart>().AddItem(coin));
            TradeSystem.SetDrams(Actor, int.MaxValue - 4);
            Assert.False(CarriedStorage.TryWithdraw(Actor, holder, coin, Zone, out _));
            Assert.AreSame(holder, coin.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(int.MaxValue - 4, TradeSystem.GetDrams(Actor));
            TradeSystem.SetDrams(Actor, int.MaxValue - 5);
            Assert.True(CarriedStorage.TryWithdraw(Actor, holder, coin, Zone, out _));
            Assert.AreEqual(int.MaxValue, TradeSystem.GetDrams(Actor));
        }

        [Test]
        public void EveryAuthoredBasketGoodCanTravelInItsOriginalBasket()
        {
            var text = System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Data/Loot/LootTables.json"));
            var tables = UnityEngine.JsonUtility.FromJson<CavesOfOoo.Data.LootTableCollection>(text)
                .Tables.ToDictionary(t => t.Name);
            var sources = new[] { "BasketT1", "BasketT2", "BasketT3", "WaysiteBothyBasket", "WaysiteCampSack", "WaysiteFrogOilCache" };
            var visited = new System.Collections.Generic.HashSet<string>();
            var loot = new System.Collections.Generic.HashSet<string>();
            void Collect(string table)
            {
                if (!visited.Add(table)) return;
                foreach (var row in tables[table].Entries)
                    if (!string.IsNullOrEmpty(row.TableRef)) Collect(row.TableRef);
                    else loot.Add(row.Blueprint);
            }
            foreach (string source in sources) Collect(source);
            Assert.That(loot.Count, Is.GreaterThanOrEqualTo(22));
            foreach (string name in loot)
            {
                var basket = Place("WovenBasket");
                var item = Factory.CreateEntity(name);
                Assert.NotNull(item, name);
                Assert.True(basket.GetPart<ContainerPart>().AddItem(item), name);
                int mass = Pack.GetCarriedWeight();
                var result = InventorySystem.ExecuteCommand(new PickupCommand(basket), Actor, Zone);
                Assert.True(result.Success, name + " " + result.ErrorMessage);
                Assert.True(CarriedStorage.IsCarried(Actor, basket), name);
                Assert.AreEqual(mass + 1 + InventoryPart.GetItemWeight(item), Pack.GetCarriedWeight(), name);
                Assert.AreSame(basket, item.GetPart<PhysicsPart>().InInventory);
                Assert.True(Pack.RemoveObject(basket));
            }
        }

        [TestCase("Owned")] [TestCase("NoTake")] [TestCase("QuestItem")]
        public void MarkedCoinsDoNotBypassCustodyThroughABasket(string tag)
        {
            var basket = Place("WovenBasket");
            var coin = Factory.CreateEntity("GoldCoin");
            coin.SetTag(tag);
            Assert.True(basket.GetPart<ContainerPart>().AddItem(coin));
            Assert.True(CellMenu(11, 10).Any(a => a.Name == "Take" && a.IsDisabled));
            Assert.False(InventorySystem.ExecuteCommand(new PickupCommand(basket), Actor, Zone).Success);
            Assert.AreSame(basket, coin.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void StoredCoinAndLabelSurviveContinueBeforeAndAfterCollection()
        {
            var basket = Carry("WovenBasket");
            basket.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 2, Text = "Camp supplies" });
            var coin = Factory.CreateEntity("GoldCoin");
            Assert.True(basket.GetPart<ContainerPart>().AddItem(coin));
            TradeSystem.SetDrams(Actor, 8);
            void Reload()
            {
                Zone.RemoveEntity(Actor);
                Actor = PartRoundTripHelper.RoundTripEntityViaTokenGraph(Actor, Factory);
                Assert.True(Zone.AddEntity(Actor, 10, 10));
                basket = Pack.Objects.Single(o => o.BlueprintName == "WovenBasket");
                Assert.AreEqual("Camp supplies", basket.GetPart<StorageLabelPart>().Text);
                Assert.True(CarriedStorage.IsCarried(Actor, basket));
            }
            Reload();
            Assert.AreEqual(8, TradeSystem.GetDrams(Actor));
            var restoredCoin = basket.GetPart<ContainerPart>().Contents.Single();
            Assert.AreEqual(coin.ID, restoredCoin.ID);
            Assert.True(CarriedStorage.TryWithdraw(Actor, basket, restoredCoin, Zone, out string failure), failure);
            Reload();
            Assert.AreEqual(13, TradeSystem.GetDrams(Actor));
            Assert.IsEmpty(basket.GetPart<ContainerPart>().Contents);
            Assert.False(Pack.Objects.Any(e => e.ID == coin.ID));
        }

        Entity CarrySatchel(int slots)
        {
            var result = Satchel(slots);
            Assert.True(Pack.AddObject(result));
            return result;
        }

        static Entity Satchel(int slots)
        {
            var vessel = Loose("FieldSatchel", 1);
            vessel.AddPart(new ContainerPart { MaxItems = slots });
            vessel.AddPart(new ContainerLoadPart());
            return vessel;
        }

        static void Stand(Entity vessel)
        {
            vessel.GetPart<PhysicsPart>().Solid = true;
            vessel.GetPart<PhysicsPart>().Takeable = false;
            vessel.AddPart(new InstallablePart { State = InstallablePart.Installed });
            vessel.AddPart(new InstallationMarkerPart { Origin = HeldFixtureActions.PlayerOrigin, RetainZone = true });
        }

        static Entity Loose(string blueprint, int weight, int count = 1)
        {
            var good = new Entity { BlueprintName = blueprint, ID = Guid.NewGuid().ToString("N") };
            good.AddPart(new PhysicsPart { Takeable = true, Weight = weight });
            if (count > 1) good.AddPart(new StackerPart { StackCount = count, MaxStack = 20 });
            return good;
        }

        sealed class TakenCounterPart : Part
        {
            public int Count;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "Taken") Count++;
                return true;
            }
        }
    }
}
