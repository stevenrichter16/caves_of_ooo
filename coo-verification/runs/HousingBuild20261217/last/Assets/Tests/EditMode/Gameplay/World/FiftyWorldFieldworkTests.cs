using System.IO;
using UnityEngine;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public sealed class FiftyWorldFieldworkTests : FiftyWorldFixture
    {
        Cell SeenBed(int x = 11, int y = 10)
        {
            var cell = Zone.GetEntityCell(Bed(x, y));
            cell.IsVisible = cell.Explored = true;
            return cell;
        }

        Entity StandFixture(string name, int x, int y)
        {
            var fixture = Place(name, x, y);
            var installation = fixture.GetPart<InstallablePart>();
            if (installation == null) fixture.AddPart(installation = new InstallablePart());
            installation.State = InstallablePart.Installed;
            fixture.GetPart<PhysicsPart>().Takeable = false;
            return fixture;
        }

        [Test] public void CoveredSoilRefusesEverySeedUnderfootWithOneReason()
        {
            var cell = SeenBed(10, 10);
            var fixture = StandFixture("CampTrough", 10, 10);
            var seeds = Factory.Blueprints.Values.Where(bp => bp.Parts.ContainsKey("Seed")).ToArray();
            Assert.AreEqual(40, seeds.Length);
            foreach (var bp in seeds)
            {
                var item = Carry(bp.Name);
                var here = Actions(item).Single(r => r.Name == "Plant");
                Assert.AreEqual("covered", here.DisabledCode, bp.Name);
                StringAssert.Contains("open", here.DisabledReason, bp.Name);
                Assert.False(Act(item, "PlantSeed"), bp.Name);
                Assert.True(Pack.Contains(item), bp.Name);
            }
            Assert.True(CellMenu(10, 10).Single(row => row.Name == "Plant").IsDisabled);
            Assert.Contains(fixture, cell.Objects);
            Assert.False(cell.HasObjectWithPart<CropPart>());
        }

        [Test] public void CoveredSoilDistinguishesAllStandingKitsFromLooseGear()
        {
            var bed = SeenBed();
            var seed = Seed();
            var command = Actions(seed).Single(a => a.Name == "PlantAdjacent").Command;
            var kits = Factory.Blueprints.Values.Where(bp => bp.Parts.ContainsKey("PackableFixture")).ToArray();
            var names = kits.Select(bp => bp.Name).ToArray();
            CollectionAssert.AreEquivalent(PackableFixtureRegistry.All.Select(k => k.Blueprint), names);
            CollectionAssert.IsSubsetOf(new[] { "TimberWallPanel", "HingedTimberDoor" }, names);
            foreach (var bp in kits)
            {
                var loose = Place(bp.Name);
                Assert.AreEqual(command, Actions(seed).Single(a => a.Name == "PlantAdjacent").Command, bp.Name);
                Zone.RemoveEntity(loose);
                var standing = StandFixture(bp.Name, 11, 10);
                Assert.False(Actions(seed).Any(a => a.Name == "PlantAdjacent"), bp.Name);
                Assert.False(Act(seed, command), bp.Name);
                Assert.True(Pack.Contains(seed), bp.Name);
                Assert.False(bed.HasObjectWithPart<CropPart>(), bp.Name);
                Zone.RemoveEntity(standing);
            }
            Assert.True(Act(seed, command));
        }

        [TestCase("Campfire")] [TestCase("FieldCampfire")] [TestCase("SpreadCookingCoals")]
        [TestCase("HushStripLaid")] [TestCase("SpringTrapLaid")] [TestCase("KnotflaxSnare")]
        public void CoveredSoilIncludesGroundReservedByFireOrLaidDevices(string name)
        {
            var grass = Place("Grass", 10, 10);
            var seed = Carry("EmberwheatSeed");
            var cover = Place(name, 10, 10);
            Assert.False(Act(seed, "PlantSeed"), name);
            Assert.True(Pack.Contains(seed));
            Zone.RemoveEntity(cover);
            Assert.True(Act(seed, "PlantSeed"));
            Assert.True(Zone.GetEntityCell(grass).HasObjectWithPart<CropPart>());
        }

        [Test] public void CoveredSoilStillChecksAfterPlantingObserversRun()
        {
            var bed = SeenBed();
            var seed = Seed();
            var command = Actions(seed).Single(a => a.Name == "PlantAdjacent").Command;
            Entity incoming = null;
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (e.ID == "AfterInventoryAction") incoming = StandFixture("CampStill", 11, 10);
            }});
            Assert.False(Act(seed, command));
            Assert.NotNull(incoming);
            Assert.Contains(incoming, bed.Objects);
            Assert.True(Pack.Contains(seed));
            Assert.False(bed.HasObjectWithPart<CropPart>());
        }

        [Test] public void TransplantNamesBothBedsFromTheTravelerAndMovesToTheChosenOne()
        {
            var crop = Crop(1, 7);
            var from = Zone.GetEntityCell(crop);
            from.Explored = from.IsVisible = true;
            var south = SeenBed(10, 11);
            var southeast = SeenBed(11, 11);
            var rows = CellMenu(11, 10).Where(row => row.Command?.StartsWith("TransplantCrop|") == true).ToArray();
            Assert.AreEqual(2, rows.Length);
            Assert.AreEqual("move to the bed south of you", rows.Single(r => r.Command == "TransplantCrop|10|11").Display);
            var choice = rows.Single(r => r.Command == "TransplantCrop|11|11");
            Assert.AreEqual("move to the bed southeast of you", choice.Display);
            StringAssert.Contains("growth", choice.Hint);
            Assert.True(ChooseRow(choice, 11, 10));
            Assert.AreSame(southeast, Zone.GetEntityCell(crop));
            Assert.False(south.HasObjectWithPart<CropPart>());
            Assert.AreEqual(1, crop.GetPart<CropPart>().GrowthStage);
            Assert.AreEqual(7, crop.GetPart<CropPart>().MoistureTicks);
        }

        [Test] public void TransplantDistinguishesTheBedUnderfootFromAllEightNeighbors()
        {
            var crop = Crop(0, 5, 10, 10);
            var from = Zone.GetEntityCell(crop);
            from.Explored = from.IsVisible = true;
            string[] bearings = { "northwest", "north", "northeast", "west", null, "east", "southwest", "south", "southeast" };
            for (int i = 0; i < bearings.Length; i++)
                if (i != 4) SeenBed(9 + i % 3, 9 + i / 3);
            var rows = Actions(crop).Where(row => row.Command?.StartsWith("TransplantCrop|") == true).ToArray();
            Assert.AreEqual(8, rows.Length);
            for (int i = 0; i < bearings.Length; i++)
                if (i != 4) Assert.AreEqual("move to the bed " + bearings[i] + " of you",
                    rows.Single(row => row.Command == $"TransplantCrop|{9 + i % 3}|{9 + i / 3}").Display);
            Assert.True(Act(crop, "TransplantCrop|11|10"));
            var back = Actions(crop).Single(row => row.Command == "TransplantCrop|10|10");
            Assert.AreEqual("move to the bed underfoot", back.Display);
            Assert.True(Act(crop, back.Command));
            Assert.AreSame(from, Zone.GetEntityCell(crop));
        }

        [Test] public void TransplantDirectionsApplyToEveryHarvestableYoungCropOnly()
        {
            SeenBed();
            SeenBed(10, 11);
            int eligible = 0;
            foreach (var bp in Factory.Blueprints.Values.Where(bp => bp.Parts.ContainsKey("Crop")))
            {
                var owner = Place(bp.Name);
                var crop = owner.GetPart<CropPart>();
                if (crop.HarvestAtMaturity) eligible++;
                for (int stage = 0; stage <= (crop.HarvestAtMaturity ? 2 : 1); stage++)
                {
                    crop.GrowthStage = stage;
                    var move = Actions(owner).SingleOrDefault(row => row.Command == "TransplantCrop|10|11");
                    if (crop.HarvestAtMaturity && stage < 2)
                        Assert.AreEqual("move to the bed south of you", move?.Display, bp.Name);
                    else Assert.IsNull(move, bp.Name);
                }
                Zone.RemoveEntity(owner);
            }
            Assert.GreaterOrEqual(eligible, 38);
            TestContext.WriteLine("Harvestable crops checked: " + eligible);
        }

        [TestCase(0)] [TestCase(1)]
        public void MovingAYoungCropChecksTheReceivingBedAndCanRescueAnOldOverlap(int stage)
        {
            var crop = Crop(stage, 7);
            var from = Zone.GetEntityCell(crop);
            from.Explored = from.IsVisible = true;
            var to = SeenBed(10, 11);
            const string move = "TransplantCrop|10|11";
            Assert.True(Actions(crop).Any(row => row.Command == move));
            foreach (var bp in Factory.Blueprints.Values.Where(bp => bp.Parts.ContainsKey("PackableFixture")))
            {
                var kit = StandFixture(bp.Name, 10, 11);
                Assert.False(Actions(crop).Any(row => row.Command == move), bp.Name);
                Assert.False(Act(crop, move), bp.Name);
                Assert.AreSame(from, Zone.GetEntityCell(crop));
                Zone.RemoveEntity(kit);
            }
            var old = StandFixture("CampStill", 11, 10);
            Assert.True(Act(crop, move));
            Assert.AreSame(to, Zone.GetEntityCell(crop));
            Assert.AreSame(from, Zone.GetEntityCell(old));
            Assert.AreEqual(7, crop.GetPart<CropPart>().MoistureTicks);
        }

        [Test] public void LateCoverRestoresTheTransplantedCropToItsOriginalBed()
        {
            var crop = Crop(1, 7);
            var from = Zone.GetEntityCell(crop);
            from.Explored = from.IsVisible = true;
            var to = SeenBed(10, 11);
            Entity incoming = null;
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (e.ID == "AfterInventoryAction") incoming = Place("FieldCampfire", 10, 11);
            }});
            Assert.False(Act(crop, "TransplantCrop|10|11"));
            Assert.NotNull(incoming);
            Assert.AreSame(to, Zone.GetEntityCell(incoming));
            Assert.AreSame(from, Zone.GetEntityCell(crop));
            Assert.False(to.HasObjectWithPart<CropPart>());
            Assert.AreEqual(7, crop.GetPart<CropPart>().MoistureTicks);
        }

        [Test] public void StandingPoolBlocksAllSeedsWithOneSharedExplanation()
        {
            var cell = SeenBed(10, 10);
            var pool = Place("AcidPool", 10, 10);
            var seeds = Factory.Blueprints.Values.Where(bp => bp.Parts.ContainsKey("Seed")).Select(bp => bp.Name).ToArray();
            Assert.AreEqual(40, seeds.Length);
            foreach (string name in seeds)
            {
                var item = Carry(name);
                var here = Actions(item).Single(r => r.Name == "Plant");
                Assert.True(here.IsDisabled, name);
                Assert.AreEqual("flooded", here.DisabledCode, name);
                StringAssert.Contains("bank", here.DisabledReason, name);
                Assert.False(Act(item, "PlantSeed"), name);
                Assert.True(Pack.Contains(item), name);
            }
            Assert.False(cell.HasObjectWithPart<CropPart>());
            var blocked = CellMenu(10, 10).Single(r => r.Name == "Plant");
            Assert.True(blocked.IsDisabled);
            Assert.False(ChooseRow(blocked, 10, 10));
            Assert.Contains(pool, cell.Objects);
            Assert.False(cell.HasObjectWithPart<CropPart>());
        }

        [TestCase("CandyCarrotSeed")] [TestCase("EmberwheatSeed")]
        public void StandingPoolIsDifferentFromDampPlantableGround(string name)
        {
            var grass = Place("Grass", 10, 10);
            var cell = Zone.GetEntityCell(grass);
            cell.IsVisible = cell.Explored = true;
            var seed = Carry(name);
            var held = Actions(seed).Single(r => r.Name == "Plant");
            Assert.False(held.IsDisabled);
            var pool = Pool(1, "water", 10, 10);
            var liquids = Directory.GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/LiquidDefinitions"), "*.json")
                .SelectMany(file => JsonUtility.FromJson<LiquidDefinitionCollection>(File.ReadAllText(file)).Liquids)
                .Select(def => def.Id).Distinct().ToArray();
            Assert.AreEqual(30, liquids.Length);
            foreach (string id in liquids)
            {
                pool.GetPart<LiquidPoolPart>().LiquidId = id;
                var row = Actions(seed).Single(r => r.Name == "Plant");
                Assert.AreEqual("flooded", row.DisabledCode, id);
                Assert.False(Act(seed, held.Command), id);
                Assert.True(Pack.Contains(seed), id);
            }
            Zone.RemoveEntity(pool);
            Zone.TileState.WriteCoating(10, 10, "water", 5);
            Assert.True(Actor.ApplyEffect(new WetEffect(.5f)));
            var clear = CellMenu(10, 10).Single(r => r.Name == "Plant");
            Assert.AreEqual(ActionTime.Free, clear.Time);
            Assert.True(ChooseRow(clear, 10, 10));
            Assert.True(cell.HasObjectWithPart<CropPart>());
            Assert.False(Pack.Contains(seed));
        }

        [TestCase("CandyCarrotSeed")] [TestCase("EmberwheatSeed")]
        public void StandingPoolAppearingBeforeCommitKeepsTheSeedAndTheNewPool(string name)
        {
            var cell = Zone.GetEntityCell(Place("Grass", 10, 10));
            cell.IsVisible = cell.Explored = true;
            var seed = Carry(name);
            Entity flooded = null;
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (e.ID == "AfterInventoryAction") flooded = Pool(5, "water", 10, 10);
            }});
            Assert.False(Act(seed, "PlantSeed"));
            Assert.NotNull(flooded);
            Assert.Contains(flooded, cell.Objects);
            Assert.True(Pack.Contains(seed));
            Assert.False(cell.HasObjectWithPart<CropPart>());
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
        [TestCase("untilled", "tilled")] [TestCase("barren", "barren")] [TestCase("flooded", "flooded")] [TestCase("oil", "flooded")]
        public void PlantingBedPreviewExplainsTheGroundUnderfoot(string why, string clue)
        {
            if (why != "stone")
            {
                var soil = Bed(10, 10, why != "untilled");
                if (why == "barren") soil.SetTag("Barren");
                if (why == "occupied") Place("CandyCarrotCrop", 10, 10);
                if (why == "flooded" || why == "oil") Pool(1, why == "oil" ? "oil" : "water", 10, 10);
            }
            var seed = Seed();
            var row = Actions(seed).Single(a => a.Name == "Plant");
            Assert.True(row.IsDisabled);
            Assert.That(row.DisabledReason.ToLowerInvariant(), Does.Contain(clue));
            Assert.False(Act(seed, "PlantSeed"));
            Assert.True(Pack.Contains(seed));
        }

        [Test] public void AdjacentPlantingUsesTheSelectedPreparedBedAndLeavesThePlayerInPlace()
        {
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            Bed(); var seed = Seed(); string command = Choice(seed, "PlantSeedAt|", a => a.Command.EndsWith("|11|10"));
            Assert.True(Act(seed, command)); Assert.AreEqual((10, 10), Zone.GetEntityPosition(Actor));
            Assert.AreEqual(1, Zone.GetCell(11, 10).Objects.Count(e => e.HasPart<CropPart>())); Assert.AreEqual(0, Count("CandyCarrotSeed"));
        }
        [Test] public void AdjacentPlantingRechecksTheSelectedBedAfterMenuOpening()
        {
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            var bed = Bed(); var seed = Seed(); string command = Choice(seed, "PlantSeedAt|", a => a.Command.EndsWith("|11|10"));
            Zone.RemoveEntity(bed); Assert.False(Act(seed, command)); Assert.AreEqual(1, Count("CandyCarrotSeed")); Assert.AreEqual(0, Count("CandyCarrotCrop"));
        }
        [Test] public void OriginalUnderfootPlantingStillConsumesExactlyOneSeed()
        { Bed(10, 10); var seed = Seed(); Assert.True(Act(seed, "PlantSeed")); Assert.AreEqual(1, Zone.GetCell(10, 10).Objects.Count(e => e.HasPart<CropPart>())); Assert.AreEqual(0, Count("CandyCarrotSeed")); }
        [TestCase(0)] [TestCase(1)] public void ClearingYoungCropKeepsItsBedAndReturnsNoSeedOrProduce(int stage)
        {
            var crop = Crop(stage); var bed = Zone.GetCell(11, 10).Objects.Single(e => e.HasPart<CultivatedSoilPart>());
            Assert.True(Act(crop, Choice(crop, "ClearCrop"))); Assert.Null(Zone.GetEntityCell(crop)); Assert.NotNull(Zone.GetEntityCell(bed));
            Assert.AreEqual(0, Count("CandyCarrot")); Assert.AreEqual(0, Count("CandyCarrotSeed"));
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            var seed = Seed(); Assert.True(Act(seed, Choice(seed, "PlantSeedAt|", a => a.Command.EndsWith("|11|10"))));
        }
        [TestCase("ripe")] [TestCase("remote")] [TestCase("unprepared")]
        public void ClearRefusesRipeRemoteOrUnpreparedCrop(string refusal)
        {
            var crop = Crop(refusal == "ripe" ? 2 : 0, prepared: refusal != "unprepared"); if (refusal == "remote") Zone.MoveEntity(Actor, 20, 10);
            Assert.False(Actions(crop).Any(a => a.Command == "ClearCrop")); Assert.False(Act(crop, "ClearCrop")); Assert.NotNull(Zone.GetEntityCell(crop));
        }
        [Test] public void ClearRollbackRestoresExactPhysicalCrop()
        { var crop = Crop(); var cell = Zone.GetEntityCell(crop); FailAfter(); Assert.False(Act(crop, "ClearCrop")); Assert.AreSame(cell, Zone.GetEntityCell(crop)); Assert.AreSame(crop, cell.Objects.Single(e => e.HasPart<CropPart>())); }
        [TestCase(false)] [TestCase(true)] public void GatherPacksRealYieldAndSeedOrLeavesConservedOverflow(bool full)
        {
            var crop = Crop(2); if (full) Pack.MaxWeight = 0;
            Assert.True(Act(crop, Choice(crop, "GatherCrop"))); Assert.Null(Zone.GetEntityCell(crop));
            Assert.AreEqual(2, Count("CandyCarrot")); Assert.AreEqual(1, Count("CandyCarrotSeed"));
            // The authored seed weighs zero and fits even when no weight remains.
            Assert.AreEqual(full ? 1 : 3, Pack.Objects.Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1));
            Assert.False(Act(crop, "GatherCrop")); Assert.AreEqual(2, Count("CandyCarrot"));
        }
        [Test] public void GatherRollbackRestoresSourceAndRemovesAllStagedProducts()
        { var crop = Crop(2); FailAfter(); Assert.False(Act(crop, "GatherCrop")); Assert.NotNull(Zone.GetEntityCell(crop)); Assert.AreEqual(0, Count("CandyCarrot")); Assert.AreEqual(0, Count("CandyCarrotSeed")); }
        [Test] public void OriginalHarvestStillLeavesYieldOnTheGround()
        { var crop = Crop(2); Assert.True(Act(crop, "HarvestCultivatedCrop")); Assert.AreEqual(2, Count("CandyCarrot")); Assert.AreEqual(1, Count("CandyCarrotSeed")); Assert.IsEmpty(Pack.Objects); }
    }
}
