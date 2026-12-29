from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/World/FiftyWorldAdversarialTests.cs')
s=p.read_text()
i=s.index('        [Test] public void PlantingBedPreviewRejectsLoss')
p.write_text(s[:i]+'''        [TestCase(true)] [TestCase(false)]
        public void PlantingBedPreviewIndependentDebitIsNeverRefunded(bool hide)
        {
            var cell = Zone.GetEntityCell(Bed());
            cell.IsVisible = cell.Explored = true;
            var seed = Seed();
            seed.GetPart<StackerPart>().StackCount = 3;
            string command = Choice(seed, "PlantSeedAt|");
            bool paid = false;
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (e.ID != "AfterInventoryAction") return;
                paid = Pack.TryConsumeOne(seed);
                if (hide) cell.IsVisible = false;
            }});
            Assert.False(Act(seed, command));
            Assert.True(paid);
            Assert.True(Pack.Contains(seed));
            Assert.AreEqual(2, Count("CandyCarrotSeed"));
            Assert.False(cell.Objects.Any(o => o.BlueprintName == "CandyCarrotCrop"));
        }

'''+s[i:])
