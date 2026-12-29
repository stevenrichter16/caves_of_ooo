from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/Inventory/CarriedStorageTests.cs')
s=p.read_text();i=s.index('        Entity CarrySatchel(int slots)')
s=s[:i]+'''        [TestCase("FieldSatchel", "IronKey", "LockedDoor")]
        [TestCase("CampBox", "SpareIronKey", "LockedChest")]
        [TestCase("BaseChest", "IronKey", "Reliquary")]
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

'''+s[i:];p.write_text(s)
p=Path('Assets/Tests/EditMode/Gameplay/AI/DangerAwareMovementCounterTests.cs');s=p.read_text().replace('[Test]public void SaferLockedDoorUsesExistingMatchingKeyAsOneStationaryAction()', '[TestCase(false)]\n        [TestCase(true)]\n        public void SaferLockedDoorUsesExistingMatchingKeyAsOneStationaryAction(bool stored)')
pos=s.index('            var door=',s.index('public void SaferLockedDoor'))
s=s[:pos]+'''            if (stored)
            {
                var holder = new Entity { ID = "retreat-bag", BlueprintName = "FieldSatchel" };
                holder.AddPart(new PhysicsPart { Takeable = true, Solid = false });
                holder.AddPart(new ContainerPart());
                holder.AddPart(new ContainerLoadPart());
                Assert.True(actor.GetPart<InventoryPart>().AddObject(holder));
                Assert.True(CarriedStorage.TryDeposit(actor, holder, key, zone, out string reason), reason);
            }
'''+s[pos:];p.write_text(s)
