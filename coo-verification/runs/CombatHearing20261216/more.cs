        [Test] public void HeardStep_ASecondInaudibleSoundDoesNotRefreshTheOriginal()
        {
            var source = f.Target(14, 10);
            var hunter = Listener("PaleStalker", 10, 10, source);
            using var clock = new ListenClock(source, hunter);
            Noise.Mark(source);
            clock.Turns.AdvanceClock(40);
            Assert.False(Heard(hunter, source, f.Zone));
            Assert.True(f.Zone.MoveEntity(hunter, 30, 10));
            Noise.Mark(source);
            Assert.True(f.Zone.MoveEntity(hunter, 10, 10));
            Assert.False(Heard(hunter, source, f.Zone), "Another listener's sound cannot renew the first.");
        }

        [Test] public void HeardStep_AuthoredHuntersAndAnOrdinaryObserverAtTheSameWall()
        {
            var all = f.Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("HuntsBySound")).Select(b => b.Name);
            CollectionAssert.AreEquivalent(new[] { "PaleStalker", "PaleMatriarch" }, all);
            var quarry = f.Actor(14, 10, skills: "");
            var hunter = Listener("PaleStalker", 10, 10, quarry);
            var hound = Listener("BrittleHound", 10, 11, quarry);
            for (int y = 8; y <= 12; y++) f.Wall(12, y);
            using var clock = new ListenClock(quarry, hunter, hound);
            Assert.True(MovementSystem.ForceMoveTo(quarry, f.Zone, 15, 10));
            clock.Turns.AdvanceClock(9);
            Assert.True(AIHelpers.TryGetVisibleTargetCell(hunter, quarry, f.Zone, 10, out var at));
            Assert.AreEqual(15, at.X);
            Assert.False(AIHelpers.TryGetVisibleTargetCell(hound, quarry, f.Zone, 10, out _));
            Assert.True(f.Zone.RemoveEntity(hunter));
            Assert.True(f.Zone.AddEntity(hunter, 10, 10));
            Assert.False(Heard(hunter, quarry, f.Zone));
        }

        [Test] public void HeardStep_OneVisibleContactOfALargeSourceInRangeAndAQuietNeighbor()
        {
            var quarry = f.Target(22, 10);
            f.Zone.RemoveEntity(quarry);
            quarry.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-2,0" });
            Assert.True(f.Zone.AddEntity(quarry, 22, 10));
            var neighbor = f.Actor(14, 10, skills: "");
            var hunter = Listener("PaleStalker", 10, 10, quarry);
            using var clock = new ListenClock(quarry, hunter);
            Noise.Mark(quarry);
            clock.Turns.AdvanceClock(9);
            Assert.True(AIHelpers.TryGetVisibleTargetCell(hunter, quarry, f.Zone, 10, out var contact));
            Assert.AreEqual(20, contact.X);
            Assert.False(Heard(hunter, neighbor, f.Zone));
        }

