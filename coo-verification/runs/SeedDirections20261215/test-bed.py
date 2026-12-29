from pathlib import Path
def insert(f,code):
 p=Path('Assets/Tests/EditMode/Gameplay/World/'+f+'.cs');s=p.read_text();i=s.index('        [Test] public void ');assert 'PlantingBedPreview' not in s;p.write_text(s[:i]+code+s[i:])
insert('FiftyWorldFieldworkTests','''        Cell SeenBed(int x = 11, int y = 10)
        {
            var cell = Zone.GetEntityCell(Bed(x, y));
            cell.IsVisible = cell.Explored = true;
            return cell;
        }

        [Test] public void PlantingBedPreviewAllSeedsMatchTheGroundTheyCanUse()
        {
            var names = Factory.Blueprints.Values.Where(bp => bp.Parts.ContainsKey("Seed")).Select(bp => bp.Name).ToArray();
            Assert.AreEqual(40, names.Length, "Review new seed requirements.");
            var east = SeenBed();
            Place("Grass", 10, 10).SetTag("Plantable");
            foreach (string name in names)
            {
                var item = Carry(name);
                bool ordinary = name == "CandyCarrotSeed" || name == "EmberwheatSeed";
                var rows = Actions(item);
                var here = rows.Single(a => a.Name == "Plant");
                Assert.AreEqual(!ordinary, here.IsDisabled, name);
                if (ordinary) Assert.AreEqual(ActionTime.Free, here.Time, name);
                else Assert.That(here.DisabledReason, Does.Contain("tilled"), name);
                var next = rows.Single(a => a.Name == "PlantAdjacent");
                Assert.That(next.Display, Does.Contain("east").And.Not.Contain("11,10"), name);
                Assert.AreEqual(ActionTime.OneAction, next.Time, name);
                Assert.True(Act(item, next.Command), name);
                var crop = east.Objects.Single(e => e.HasPart<CropPart>());
                Assert.AreEqual(item.GetPart<SeedPart>().CropBlueprint, crop.BlueprintName, name);
                Assert.False(Pack.Contains(item), name);
                Zone.RemoveEntity(crop);
            }
        }

        [TestCase(1, 0, "east")] [TestCase(1, -1, "northeast")]
        [TestCase(0, -1, "north")] [TestCase(-1, -1, "northwest")]
        [TestCase(-1, 0, "west")] [TestCase(-1, 1, "southwest")]
        [TestCase(0, 1, "south")] [TestCase(1, 1, "southeast")]
        public void PlantingBedPreviewPointsAtTheActualBed(int dx, int dy, string bearing)
        {
            var bed = SeenBed(10 + dx, 10 + dy);
            var seed = Seed();
            var row = Actions(seed).Single(a => a.Name == "PlantAdjacent");
            Assert.That(row.Display, Does.EndWith(" " + bearing));
            Assert.That(row.Command, Does.EndWith("|" + bed.X + "|" + bed.Y));
            Assert.True(Act(seed, row.Command));
            Assert.True(bed.HasObjectWithPart<CropPart>());
            Assert.AreEqual((10, 10), Zone.GetEntityPosition(Actor));
        }

        [TestCase("hidden")] [TestCase("unexplored")] [TestCase("occupied")]
        [TestCase("flooded")] [TestCase("barren")]
        public void PlantingBedPreviewSkipsUnavailableNeighborsAndRejectsStaleSelections(string why)
        {
            var bed = SeenBed();
            var seed = Seed();
            var old = Actions(seed).Single(a => a.Name == "PlantAdjacent");
            SeenBed(9, 9);
            if (why == "hidden") bed.IsVisible = false;
            if (why == "unexplored") bed.Explored = false;
            if (why == "occupied") Place("CandyCarrotCrop");
            if (why == "barren") bed.Objects.First().SetTag("Barren");
            if (why == "flooded") Pool(1, "water");
            var left = Actions(seed).Where(a => a.Name == "PlantAdjacent").ToArray();
            Assert.AreEqual(1, left.Length);
            Assert.That(left[0].Command, Does.EndWith("|9|9"));
            Assert.False(Act(seed, old.Command));
            Assert.True(Pack.Contains(seed));
            Assert.False(Zone.GetCell(9, 9).HasObjectWithPart<CropPart>());
        }

        [TestCase("stone", "hard")] [TestCase("occupied", "growing")]
        [TestCase("untilled", "tilled")] [TestCase("barren", "barren")] [TestCase("flooded", "water")]
        public void PlantingBedPreviewExplainsTheGroundUnderfoot(string why, string clue)
        {
            if (why != "stone")
            {
                var soil = Bed(10, 10, why != "untilled");
                if (why == "barren") soil.SetTag("Barren");
                if (why == "occupied") Place("CandyCarrotCrop", 10, 10);
                if (why == "flooded") Pool(1, "water", 10, 10);
            }
            var seed = Seed();
            var row = Actions(seed).Single(a => a.Name == "Plant");
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason.ToLowerInvariant(), Does.Contain(clue));
            Assert.False(Act(seed, "PlantSeed"));
            Assert.True(Pack.Contains(seed));
        }

''')
insert('FiftyWorldAdversarialTests','''        [Test] public void PlantingBedPreviewRejectsLossOfSightDuringCropCreation()
        {
            var cell = Zone.GetEntityCell(Bed());
            cell.IsVisible = cell.Explored = true;
            var seed = Seed();
            string command = Choice(seed, "PlantSeedAt|");
            Hook("CandyCarrotCrop", _ => cell.IsVisible = false);
            Assert.False(Act(seed, command));
            Assert.False(cell.IsVisible);
            Assert.True(Pack.Contains(seed));
            Assert.False(cell.HasObjectWithPart<CropPart>());
        }

''')
