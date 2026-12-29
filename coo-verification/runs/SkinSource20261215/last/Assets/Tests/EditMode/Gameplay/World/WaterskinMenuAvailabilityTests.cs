using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class WaterskinMenuAvailabilityTests : FiftyWorldFixture
    {
        Entity Vessel(string blueprint, int charges)
        { var item = Carry(blueprint); item.GetPart<WaterskinPart>().Charges = charges; return item; }
        InventoryAction Row(Entity item, string name) => Actions(item).Single(a => a.Name == name);

        Entity Reveal(Entity source)
        {
            var cell = Zone.GetEntityCell(source);
            cell.IsVisible = cell.Explored = true;
            return source;
        }

        static string Source(Entity source) => WaterVesselService.FillSourcePrefix + System.Uri.EscapeDataString(source.ID);

        [TestCase("Waterskin")] [TestCase("DrawgourdShell")]
        [TestCase("SunbladderShell")] [TestCase("RaingourdCup")]
        public void PackAndBankSpendOnlyTheChosenFreshWater(string blueprint)
        {
            var item = Vessel(blueprint, 0);
            var east = Reveal(Pool(7));
            var south = Reveal(Pool(1, "water", 10, 11));
            Reveal(Pool(6, "brine", 9, 10));
            var choices = Actions(item).Where(a => a.Name == "FillWater").ToArray();
            Assert.AreEqual(2, choices.Length);
            StringAssert.Contains("(east)", choices.Single(a => a.Command == Source(east)).Display);
            var chosen = choices.Single(a => a.Command == Source(south));
            StringAssert.Contains("(south)", chosen.Display);
            StringAssert.Contains("0 left", chosen.Hint);
            Assert.AreEqual(ActionTime.OneAction, chosen.Time);
            var atBank = CellMenu(10, 11).Single(a => a.Name == "FillWater");
            Assert.AreEqual(atBank.Command, chosen.Command);
            Assert.AreEqual(atBank.Hint, chosen.Hint);
            Assert.True(Act(item, chosen.Command));
            Assert.AreEqual(1, Units(item));
            Assert.Zero(PoolUnits(10, 11));
            Assert.AreEqual(7, PoolUnits());
            Assert.AreEqual(Source(east), Row(item, "FillWater").Command);
        }

        [TestCase("hidden")] [TestCase("empty")] [TestCase("moved")] [TestCase("brine")]
        public void AStalePackSelectionNeverRedirectsToAnotherSource(string change)
        {
            var item = Vessel("Waterskin", 0);
            var first = Reveal(Pool(2));
            var old = Row(item, "FillWater");
            var other = Reveal(Pool(7, "water", 10, 11));
            if (change == "hidden") Zone.GetEntityCell(first).IsVisible = false;
            if (change == "empty") first.GetPart<LiquidPoolPart>().Volume = 0;
            if (change == "moved") Assert.True(Zone.MoveEntity(first, 20, 20));
            if (change == "brine") first.GetPart<LiquidPoolPart>().LiquidId = "brine";
            Assert.False(Act(item, old.Command));
            Assert.Zero(Units(item));
            Assert.AreEqual(7, PoolUnits(10, 11));
            Assert.AreEqual(change == "empty" ? 0 : 2, first.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(Source(other), Row(item, "FillWater").Command);
        }

        [Test] public void LosingSightBeforeCommitRollsBackOnlyTheNamedWater()
        {
            var item = Vessel("Waterskin", 1);
            var pool = Reveal(Pool(2));
            var tx = new InventoryTransaction();
            try
            {
                Assert.True(WaterVesselService.TryAct(Actor, item, Zone, Source(pool), tx));
                Zone.GetEntityCell(pool).IsVisible = false;
                Assert.Throws<System.InvalidOperationException>(() => tx.Commit());
            }
            finally { tx.Rollback(); }
            Assert.AreEqual(1, Units(item));
            Assert.AreEqual(2, PoolUnits());
            Assert.AreEqual("no-water", Row(item, "FillWater").DisabledCode);
        }

        [Test] public void OneSharedSourceHasOnePackChoiceAndBothDisclosedEdgesWork()
        {
            var item = Vessel("Waterskin", 0);
            var pool = Pool(7, "water", 8, 10);
            Assert.True(Zone.RemoveEntity(pool));
            pool.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0;1,-1" });
            Assert.True(Zone.AddEntity(pool, 8, 10));
            var west = Zone.GetCell(9, 10);
            var northwest = Zone.GetCell(9, 9);
            west.IsVisible = west.Explored = northwest.IsVisible = northwest.Explored = true;
            Assert.AreEqual(Source(pool), Row(item, "FillWater").Command);
            foreach (var edge in new[] { west, northwest })
                Assert.AreEqual(Source(pool), WorldInteractionSystem.GatherCellActions(pool, edge, Actor)
                    .Single(a => a.Name == "FillWater").Command);
            west.IsVisible = false;
            var row = Row(item, "FillWater");
            StringAssert.Contains("(northwest)", row.Display);
            Assert.True(Act(item, row.Command));
            Assert.AreEqual(4, pool.GetPart<LiquidPoolPart>().Volume);
        }

        [Test] public void SpringUnderfootIsDistinctFromAFiniteCistern()
        {
            var item = Vessel("Waterskin", 1);
            var spring = Reveal(Pool(5, "water", 10, 10));
            spring.RemovePart(spring.GetPart<LiquidPoolPart>());
            spring.AddPart(new TileStateSourcePart { Coating = "water", CoatingTurns = 8 });
            var cistern = Reveal(Place("Cistern"));
            var rows = Actions(item).Where(a => a.Name == "FillWater").ToArray();
            var unlimited = rows.Single(a => a.Command == Source(spring));
            StringAssert.Contains("(underfoot)", unlimited.Display);
            StringAssert.DoesNotContain("left", unlimited.Hint);
            StringAssert.Contains("1 left", rows.Single(a => a.Command == Source(cistern)).Hint);
            Assert.True(Act(item, unlimited.Command));
            Assert.AreEqual(3, Units(item));
            Assert.AreEqual(3, cistern.GetPart<WellPart>().Stock);
        }

        [TestCase("Waterskin")] [TestCase("DrawgourdShell")]
        public void NoReachableWaterHasAnExplicitUnavailableFill(string blueprint)
        {
            var item = Vessel(blueprint, 0); var row = Row(item, "FillWater");
            Assert.True(row.IsDisabled); Assert.AreEqual("no-water", row.DisabledCode);
            StringAssert.Contains("no fresh water beside", row.DisabledReason);
            Assert.AreEqual('f', row.Key); Assert.AreEqual(19, row.Priority); Assert.AreEqual(0, Units(item));
        }
        [TestCase("Waterskin")] [TestCase("DrawgourdShell")]
        public void AnEmptyVesselDoesNotOfferAnExecutableDrink(string blueprint)
        {
            var item = Vessel(blueprint, 0); var row = Row(item, "DrinkWater");
            Assert.True(row.IsDisabled); Assert.AreEqual("empty", row.DisabledCode);
            Assert.AreEqual('d', row.Key); Assert.AreEqual(20, row.Priority);
        }
        [TestCase("Waterskin")] [TestCase("DrawgourdShell")]
        public void AFullVesselExplainsWhyFillingIsUnavailable(string blueprint)
        {
            var item = Vessel(blueprint, 3); var well = Reveal(Place("Cistern")); var row = Row(item, "FillWater");
            Assert.True(row.IsDisabled); Assert.AreEqual("full", row.DisabledCode);
            Assert.False(Row(item, "DrinkWater").IsDisabled); Assert.AreEqual(3, well.GetPart<WellPart>().Stock);
        }
        [TestCase("Waterskin")] [TestCase("DrawgourdShell")]
        public void LoneSourceKeepsTheShortcutAndNamesTheExactSupply(string blueprint)
        {
            var item = Vessel(blueprint, 0); var well = Reveal(Place("Cistern")); var row = Row(item, "FillWater");
            Assert.False(row.IsDisabled); Assert.AreEqual(Source(well), row.Command); StringAssert.Contains("(east)", row.Display);
            StringAssert.Contains("0 left", row.Hint);
            Assert.AreEqual('f', row.Key); Assert.AreEqual(19, row.Priority);
            Assert.True(Act(item, row.Command)); Assert.AreEqual(3, Units(item)); Assert.AreEqual(0, well.GetPart<WellPart>().Stock);
        }
        [TestCase("Waterskin")] [TestCase("DrawgourdShell")]
        public void APreviouslyAvailableFillStillRechecksTheSource(string blueprint)
        {
            var item = Vessel(blueprint, 0); var well = Reveal(Place("Cistern")); var row = Row(item, "FillWater");
            Assert.False(row.IsDisabled); Assert.True(Zone.MoveEntity(well, 20, 20));
            Assert.False(Act(item, row.Command)); Assert.AreEqual(0, Units(item)); Assert.AreEqual(3, well.GetPart<WellPart>().Stock);
        }
        [TestCase("Waterskin")] [TestCase("DrawgourdShell")]
        public void AnotherDrawCanExhaustThePreviouslyOfferedWater(string blueprint)
        {
            var item = Vessel(blueprint, 0); var well = Reveal(Place("Cistern")); var row = Row(item, "FillWater");
            Assert.False(row.IsDisabled); well.GetPart<WellPart>().Stock = 0;
            Assert.False(Act(item, row.Command)); Assert.AreEqual(0, Units(item)); Assert.AreEqual(0, well.GetPart<WellPart>().Stock);
            Assert.AreEqual("no-water", Row(item, "FillWater").DisabledCode);
        }
        [TestCase("Waterskin")] [TestCase("DrawgourdShell")]
        public void MenuAndReaderSharePureAvailabilityReasons(string blueprint)
        {
            var item = Vessel(blueprint, 0); var part = item.GetPart<WaterskinPart>();
            var reader = new InventoryActionList(); part.AddUseRows(Actor, Zone, reader);
            for (int i = 0; i < 3; i++) foreach (string name in new[] { "FillWater", "DrinkWater" })
            {
                var expected = reader.Actions.Single(a => a.Name == name); var actual = Row(item, name);
                Assert.AreEqual(expected.Command, actual.Command); Assert.AreEqual(expected.DisabledReason, actual.DisabledReason);
            }
            Assert.AreEqual(0, Units(item)); Assert.AreEqual(0, Clock.TickCount); Assert.Contains(item, Pack.Objects);
        }
    }
}
