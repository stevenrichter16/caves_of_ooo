from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/World/FiftyWorldAdversarialTests.cs')
s=p.read_text()
i=s.index('        [Test] public void PlantingBedPreviewRejectsLoss')
p.write_text(s[:i]+'''        [TestCase("hidden")] [TestCase("removed")] [TestCase("replaced")]
        [TestCase("occupied")] [TestCase("barren")] [TestCase("interrupted")]
        public void PlantingBedPreviewLateInterruptionKeepsTheSeedAndOtherChanges(string change)
        {
            var bed = Bed();
            var cell = Zone.GetEntityCell(bed);
            cell.IsVisible = cell.Explored = true;
            var seed = Seed();
            var hp = Actor.GetStat("Hitpoints");
            int before = hp.BaseValue;
            var row = Actions(seed).Single(a => a.Name == "PlantAdjacent");
            Entity independent = null;
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (e.ID != "AfterInventoryAction") return;
                hp.BaseValue--;
                if (change == "hidden") cell.IsVisible = false;
                if (change == "removed" || change == "replaced") Zone.RemoveEntity(bed);
                if (change == "replaced") independent = Bed();
                if (change == "occupied") independent = Place("EmberwheatCrop");
                if (change == "barren") bed.SetTag("Barren");
                if (change == "interrupted") throw new InvalidOperationException("unrelated interruption");
            }});
            Assert.False(Act(seed, row.Command));
            Assert.True(Pack.Contains(seed));
            Assert.AreEqual(1, Count("CandyCarrotSeed"));
            Assert.False(cell.Objects.Any(o => o.BlueprintName == "CandyCarrotCrop"));
            Assert.AreEqual(before - 1, hp.BaseValue);
            if (change == "hidden") Assert.False(cell.IsVisible);
            if (independent != null) Assert.Contains(independent, cell.Objects);
        }

'''+s[i:])
