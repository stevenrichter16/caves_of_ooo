from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/World/NaturalCropRainTests.cs')
s=p.read_text();i=s.index('        [Test]\n        public void ReplantingAndReloading')
s=s[:i]+'''        string ReadBed(Entity crop) => crop.GetPart<ExaminablePart>()
            .BuildWorldExamineLine(Zone, Zone.GetEntityCell(crop));

        [Test] public void ShowerPreviewEveryReplantedCropShowsTheSpentBedWithoutWateringIt()
        {
            int window = Window(true);
            GoToWindow(window);
            var soil = Bed().GetPart<CultivatedSoilPart>();
            soil.LastNaturalRainWindow = window;
            var crops = Factory.Blueprints.Values.Where(bp => bp.Parts.ContainsKey("Seed"))
                .Select(bp => Factory.CreateEntity(bp.Name).GetPart<SeedPart>().CropBlueprint).Distinct().ToArray();
            Assert.AreEqual(40, crops.Length);
            foreach (var name in crops)
            {
                var seedling = Place(name);
                var crop = CropState(seedling);
                Assert.True(CropTime.Reconcile(crop, Zone, Clock.TickCount));
                string text = ReadBed(seedling);
                Assert.That(text, Does.Contain("dry; growth is paused").And.Contain("won't water this bed again"), name);
                Assert.That(text.IndexOf("won't water"), Is.LessThan(text.IndexOf("Conjure Rain")), name);
                Assert.AreEqual(text, ReadBed(seedling));
                Assert.AreEqual(0, crop.MoistureTicks);
                Assert.AreEqual(window, soil.LastNaturalRainWindow);
                Zone.RemoveEntity(seedling);
            }
        }

        [TestCase("covered")] [TestCase("fair")] [TestCase("later shower")] [TestCase("wet")]
        public void ShowerPreviewUsesThisWeatherInsteadOfAnOldRainReceipt(string situation)
        {
            int first = Window(true);
            GoToWindow(first);
            var owner = Crop();
            var crop = CropState(owner);
            EndPlayerTurn();
            int stamp = crop.LastNaturalRainWorldTick;
            Assert.GreaterOrEqual(stamp, 0);
            if (situation == "covered") Zone.GetEntityCell(owner).IsInterior = true;
            if (situation == "fair" || situation == "later shower")
                GoToWindow(Window(situation == "later shower", first + 1));
            string text = ReadBed(owner);
            if (situation == "wet") Assert.That(text, Does.Contain("Rain reached this crop.").And.Contain("moist; growth continues"));
            else Assert.That(text, Does.Not.Contain("Rain reached this crop."));
            if (situation == "covered") Assert.That(text, Does.Contain("roof keeps rain off"));
            if (situation == "later shower") Assert.That(text, Does.Contain("open to the shower"));
            if (situation == "fair") Assert.That(text, Does.Not.Contain("shower"));
            Assert.AreEqual(stamp, crop.LastNaturalRainWorldTick);
        }

'''+s[i:]
p.write_text(s)
