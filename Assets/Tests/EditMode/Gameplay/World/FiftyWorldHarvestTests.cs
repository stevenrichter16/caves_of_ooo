using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public sealed class FiftyWorldHarvestTests : FiftyWorldFixture
    {
        static readonly string[] Forage = { "BerryBush", "Beehive", "MushroomRing", "Saltbriar",
            "GroveRedGrowth", "MendleafPlant", "FrostLichenPatch", "StoneburrPatch", "CinderholdFireMossPatch" };

        static readonly string[] BreakableSources = { "Tree", "DeadTree", "OverturnedCart", "BerryBush", "DryBrush", "Saltbriar" };
        static readonly string[] BreakableContainers = { "WellmeetGuestLocker", "CounterStoreChest",
            "SoddenWorksLocker", "WoodenBarrel", "Chest", "BaseChest", "StillleafFileCabinet", "LockedChest",
            "Crate", "FreightBox", "GantryExchangeCounter", "QuillholdArchiveShelf", "CampBox" };

        [Test]
        public void BreakPreviewCoversTheInheritedSourceAndStorageFamilies()
        {
            var breakables = Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("Destructible")).ToArray();
            CollectionAssert.AreEquivalent(BreakableSources,
                breakables.Where(b => b.Parts.ContainsKey("Harvestable")).Select(b => b.Name));
            CollectionAssert.AreEquivalent(BreakableContainers,
                breakables.Where(b => b.Parts.ContainsKey("Container")).Select(b => b.Name));
        }

        [Test]
        public void BreakExplainsTheLostHarvestBeforeSpendingATurn(
            [ValueSource(nameof(BreakableSources))] string name, [Values] bool hatchet)
        {
            if (hatchet) Carry("Hatchet");
            var source = PartRoundTripHelper.RoundTripEntityWithFactory(Factory.CreateEntity(name), Factory);
            Assert.True(Zone.AddEntity(source, 11, 10));
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            var part = source.GetPart<DestructiblePart>();
            var harvest = source.GetPart<HarvestablePart>();
            int hp = part.HP, tick = Clock.TickCount;
            string loss = name is "Tree" or "DeadTree" or "OverturnedCart" ? "no timber" : "harvest";
            var row = Actions(source).Single(a => a.Command == DestructiblePart.BreakCommand);
            Assert.AreEqual(("break", 'k', 5), (row.Display, row.Key, row.Priority));
            Assert.That(row.Hint, Does.Contain("once per turn").And.Contain(loss));
            var menu = WorldMenuLayout.Target(source, cell, Actor);
            Assert.AreEqual(row.Hint, menu.Single(a => a.Command == DestructiblePart.BreakCommand).Hint);
            Assert.True(menu.Any(a => a.Name == "Harvest"));
            Assert.AreEqual(hp, part.HP);
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.False(harvest.Harvested);
            Assert.AreEqual(0, Count(harvest.YieldBlueprint));
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Damage(source, hp + part.Hardness, Actor, Zone));
            Assert.AreEqual(0, Count(harvest.YieldBlueprint));
            Assert.IsNull(Zone.GetEntityCell(source));
        }

        [Test]
        public void BreakNeverInspectsTheContentsToDescribeTheSpill([ValueSource(nameof(BreakableContainers))] string name)
        {
            var source = Place(name);
            var contents = source.GetPart<ContainerPart>().Contents;
            string Hint() => Actions(source).Single(a => a.Command == DestructiblePart.BreakCommand).Hint;
            string empty = Hint();
            var item = Factory.CreateEntity("WildBerries");
            contents.Add(item);
            Assert.That(empty, Does.Contain("once per turn").And.Contain("ground"));
            Assert.AreEqual(empty, Hint());
            Assert.Contains(item, contents);
            Assert.IsNull(Zone.GetEntityCell(item));
        }

        [TestCase("HitchingPost")]
        [TestCase("StoneWall")]
        [TestCase("VineWall")]
        public void OrdinaryBreakDoesNotPromiseRubbleOrHarvest(string name)
        {
            var target = Place(name);
            var row = CellMenu(11, 10).Single(a => a.Command == DestructiblePart.BreakCommand);
            if (name=="HitchingPost")
                Assert.That(row.Hint, Does.Contain("once per turn").And.Contain("several"));
            else
                Assert.That(row.Hint, Does.Contain("Walk into the wall").And.Contain("Each hit takes one turn"));
            Assert.That(row.Hint, Does.Not.Contain("harvest").And.Not.Contain("rubble"));
            target.GetPart<DestructiblePart>().Indestructible = true;
            Assert.False(CellMenu(11, 10).Any(a => a.Command == DestructiblePart.BreakCommand));
        }

        [Test]
        public void BreakDoesNotRevealAHiddenChangedOrSpentYield()
        {
            var source = Place("BerryBush");
            var cell = Zone.GetCell(11, 10);
            var h = source.GetPart<HarvestablePart>();
            string Hint() => Actions(source).Single(a => a.Command == DestructiblePart.BreakCommand).Hint;
            cell.IsVisible = cell.Explored = false;
            string hidden = Hint();
            Assert.That(hidden, Does.Contain("several").And.Not.Contain("harvest"));
            cell.IsVisible = cell.Explored = true;
            h.Harvested = true;
            Assert.AreEqual(hidden, Hint());
            h.Harvested = false;
            h.YieldChance = 0;
            Assert.AreEqual(hidden, Hint());
            h.YieldChance = 100;
            h.YieldBlueprint = HarvestablePart.CoinBlueprint;
            Assert.AreEqual(hidden, Hint());
        }

        string Examine(Entity source)
        {
            var lines = new System.Collections.Generic.List<string>();
            StateReader.Collect(source, true, Zone, Zone.GetEntityCell(source), Actor, lines);
            return string.Join(" ", lines);
        }

        [Test]
        public void OnlyTheTwoAuthoredSearchesHaveHiddenCoinYields()
        {
            CollectionAssert.AreEquivalent(new[] { "HollowStump", "CompostCache" }, Factory.Blueprints.Values
                .Where(b => b.Parts.TryGetValue("Harvestable", out var fields)
                    && fields.TryGetValue("YieldBlueprint", out var product) && product == HarvestablePart.CoinBlueprint)
                .Select(b => b.Name));
        }

        [TestCase("HollowStump", "search the hollow stump")]
        [TestCase("CompostCache", "search the pockets")]
        public void DefaultSearchNamesThePlaceAndKeepsSavedWordingAndRewardsPrivate(string name, string label)
        {
            var owner = PartRoundTripHelper.RoundTripEntityWithFactory(Factory.CreateEntity(name), Factory);
            Assert.True(Zone.AddEntity(owner, 11, 10));
            var cell = Zone.GetCell(11,10);
            cell.IsVisible = cell.Explored = true;
            var h = owner.GetPart<HarvestablePart>();
            string Caption() => CellMenu(11,10).Single(a => a.Command == "Harvest").Display;
            Assert.AreEqual(label, Caption());
            Assert.That(Examine(owner) + string.Join("", CellMenu(11,10).Select(a => a.Hint)),
                Does.Not.Contain("coin").And.Not.Contain("dram").And.Not.Contain("%"));
            Assert.False(h.Harvested);
            h.ActionText = "look under the moss";
            Assert.AreEqual(h.ActionText, Caption());
            h.ActionText = "harvest";
            h.YieldBlueprint = "WildBerries";
            Assert.AreEqual("harvest", Caption());
        }

        [Test]
        public void VisibleForageIsAnExplicitContentChoice()
        {
            CollectionAssert.AreEquivalent(Forage, Factory.Blueprints.Values.Where(b => b.Tags.ContainsKey("VisibleForage")).Select(b => b.Name));
        }

        [Test]
        public void VisibleForageQuotesTheWholeSourceBeforeGathering(
            [ValueSource(nameof(Forage))] string name, [Values(false, true)] bool full)
        {
            var source = Place(name);
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            if (full) Pack.MaxWeight = 0;
            var harvest = source.GetPart<HarvestablePart>();
            var product = harvest.YieldBlueprint;
            var tick = Clock.TickCount;
            string range = harvest.YieldMin == harvest.YieldMax ? harvest.YieldMin.ToString() : $"{harvest.YieldMin}–{harvest.YieldMax}";
            var row = CellMenu(11, 10).Single(x => x.Command == "Harvest");
            Assert.That(row.Hint, Does.Contain(Factory.GetBlueprintDisplayName(product)).And.Contain("×" + range).And.Contain("removes the "));
            Assert.That(Examine(source), Does.Contain(row.Hint).And.Contain("ground"));
            var examine = source.GetPart<ExaminablePart>();
            Assert.That(examine.BuildWorldExamineLine(Zone, cell, Actor), Does.Contain(row.Hint));
            Assert.That(examine.BuildWorldExamineLine(Zone, cell), Does.Not.Contain(row.Hint));
            Assert.AreEqual(row.Hint, CellMenu(11, 10).Single(x => x.Command == "Harvest").Hint);
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.IsFalse(harvest.Harvested);
            Assert.AreEqual(0, Count(product));
            Assert.True(ChooseRow(row, 11, 10));
            Assert.IsNull(Zone.GetEntityCell(source));
            int quantity = Count(product);
            Assert.That(quantity, Is.InRange(harvest.YieldMin, harvest.YieldMax));
            bool falls = full && Factory.CreateEntity(product).GetPart<PhysicsPart>().Weight > 0;
            Assert.AreEqual(!falls, Pack.Objects.Any(e => e.BlueprintName == product));
            foreach (var item in Zone.GetReadOnlyEntities().Where(e => e.BlueprintName == product))
                Assert.AreSame(cell, Zone.GetEntityCell(item));
            Assert.False(Act(source, "Harvest"));
            Assert.AreEqual(quantity, Count(product));
        }

        [TestCase("HollowStump")] [TestCase("CompostCache")] [TestCase("ChoirIronVein")]
        [TestCase("HollowLog")] [TestCase("RepairClayBank")] [TestCase("DryClaySpoilHeap")]
        public void AVisibleObjectDoesNotDiscloseUnrelatedHarvestTerms(string name)
        {
            var source = Place(name);
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            string facts = Examine(source) + " " + string.Join(" ", CellMenu(11, 10).Select(a => a.Hint));
            Assert.That(facts, Does.Not.Contain("removes the ").And.Not.Contain("GoldCoin").And.Not.Contain("gold coin"));
        }

        [TestCase("hidden")] [TestCase("substituted")] [TestCase("invalid")] [TestCase("spent")]
        [TestCase("carried")] [TestCase("container")] [TestCase("unseen")]
        public void UnknownOrChangedForageDoesNotTellThePlayerWhatToExpect(string change)
        {
            var source = Place("Beehive");
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            var h = source.GetPart<HarvestablePart>();
            if (change == "hidden") cell.IsVisible = false;
            if (change == "unseen") { cell.IsVisible = false; cell.Explored = false; }
            if (change == "substituted") h.YieldBlueprint = "WildBerries";
            if (change == "invalid") h.YieldMax = 0;
            if (change == "spent") h.Harvested = true;
            if (change == "container") source.AddPart(new ContainerPart());
            if (change == "carried") { Zone.RemoveEntity(source); Assert.True(Pack.AddObject(source)); }
            string info = Examine(source) + " " + string.Join(" ", WorldInteractionSystem.GatherActions(source, Actor).Select(a => a.Hint));
            info += " " + source.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, cell, Actor);
            Assert.That(info, Does.Not.Contain("removes the ").And.Not.Contain("×"));
        }

        [Test]
        public void VisibleForageReadsTheSavedTermsAndNeverPromisesAChanceYield()
        {
            var source = Place("BerryBush");
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            var h = source.GetPart<HarvestablePart>();
            h.YieldMin = h.YieldMax = 2; h.YieldChance = 40;
            Assert.That(Examine(source), Does.Contain("40% chance").And.Contain("×2").And.Contain("either way"));
            h.YieldChance = 0;
            Assert.That(Examine(source), Does.Not.Contain("×").And.Contain("nothing").And.Contain("removes the bush"));
        }

        [Test] public void FailedFieldHarvestRestoresOriginalRowAndEveryOutput()
        {
            var row = Place("RipeCropRow"); string name = row.GetPart<RenderPart>().DisplayName; string examine = row.GetPart<ExaminablePart>().Text;
            FailAfter(); Assert.False(Act(row, "Harvest")); Assert.False(row.GetPart<FieldHarvestPart>().Harvested);
            Assert.AreEqual(name, row.GetPart<RenderPart>().DisplayName); Assert.AreEqual(examine, row.GetPart<ExaminablePart>().Text); Assert.AreEqual(0, Count("Emberwheat"));
        }
        [TestCase(false)] [TestCase(true)] public void OneFiniteRowConservesGrainEvenWithAFullPack(bool full)
        {
            var row = Place("RipeCropRow"); if (full) Pack.MaxWeight = 0;
            Assert.True(Act(row, "Harvest")); Assert.AreEqual(1, Count("Emberwheat")); Assert.True(row.GetPart<FieldHarvestPart>().Harvested);
            Assert.False(Act(row, "Harvest")); Assert.AreEqual(1, Count("Emberwheat"));
            var saved = PartRoundTripHelper.RoundTripEntityViaTokenGraph(row); Assert.True(saved.GetPart<FieldHarvestPart>().Harvested);
        }
        [TestCase(13, true)] [TestCase(14, false)] public void FieldReachUsesTheActualOccupiedBody(int anchor, bool expected)
        {
            var row = Factory.CreateEntity("RipeCropRow"); row.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0;-2,0" });
            Assert.True(Zone.AddEntity(row, anchor, 10)); Assert.AreEqual(expected, Act(row, "Harvest")); Assert.AreEqual(expected ? 1 : 0, Count("Emberwheat"));
        }
        [Test] public void CutFieldCanBecomeAPreparedBedWithoutReplacingOrRefillingItsOwner()
        {
            var row = Place("RipeCropRow"); Assert.True(Act(row, "Harvest")); Assert.True(Act(row, Choice(row, "PrepareFieldBed")));
            Assert.True(row.HasPart<CultivatedSoilPart>()); Assert.True(row.HasTag("Plantable")); Assert.True(row.GetPart<FieldHarvestPart>().Harvested);
            Assert.AreSame(row, Zone.GetCell(11, 10).Objects.Find(e => e == row)); Assert.AreEqual(1, Count("Emberwheat"));
            Assert.False(Act(row, "PrepareFieldBed")); var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(row);
            Assert.True(copy.HasPart<CultivatedSoilPart>()); Assert.True(copy.GetPart<FieldHarvestPart>().Harvested);
        }
        [TestCase("uncut")] [TestCase("flooded")] [TestCase("barren")]
        public void FieldPreparationCannotManufactureAFreeBedThroughInvalidGround(string state)
        {
            var row = Place("RipeCropRow"); if (state != "uncut") Assert.True(Act(row, "Harvest"));
            if (state == "flooded") Pool(); if (state == "barren") row.SetTag("Barren");
            Assert.False(Act(row, "PrepareFieldBed")); Assert.False(row.HasPart<CultivatedSoilPart>());
        }
    }
}
