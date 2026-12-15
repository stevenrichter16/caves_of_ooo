using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GroundPithSurfaceReadoutTests : FiftyWorldFixture
    {
        const int NearX = 11;
        const int GroundY = 10;
        const int FilmTurns = 4;

        [Test]
        public void VisibleReachableOilFilmNamesCarriedPithWithoutUsingIt()
        {
            var pith = Carry("PrismreedPith");
            var stack = pith.GetPart<StackerPart>();
            int beforeCount = stack?.StackCount ?? 1;
            var cell = OilFilm(NearX);
            int beforeTick = Clock.TickCount;

            string text = Surface(cell, Actor);

            StringAssert.Contains("on the ground", text.ToLowerInvariant());
            StringAssert.Contains("slip chance", text.ToLowerInvariant());
            StringAssert.Contains("wick", text.ToLowerInvariant());
            StringAssert.Contains("prismreed pith", text.ToLowerInvariant());
            Assert.AreEqual(FilmTurns, Zone.TileState.CoatingTurns(NearX, GroundY, "oil"));
            Assert.AreEqual(beforeTick, Clock.TickCount);
            CollectionAssert.Contains(Pack.Objects, pith);
            Assert.AreEqual(beforeCount, stack?.StackCount ?? 1);
        }

        [Test]
        public void OilOverAStockedPoolRetainsSurfaceFactsWithoutOfferingWicking()
        {
            Carry("PrismreedPith");
            var pool = Pool(5);
            var cell = OilFilm(NearX);

            string text = Surface(cell, Actor);

            StringAssert.Contains("slip chance", text.ToLowerInvariant());
            AssertNoWick(text);
            Assert.AreEqual(FilmTurns, Zone.TileState.CoatingTurns(NearX, GroundY, "oil"));
            Assert.AreEqual(5, pool.GetPart<LiquidPoolPart>().Volume);
        }

        [TestCase("fog")]
        [TestCase("unexplored")]
        [TestCase("distant")]
        [TestCase("without pith")]
        public void UnavailableWickingDoesNotLeakAnAction(string control)
        {
            if (control != "without pith") Carry("PrismreedPith");
            var cell = OilFilm(control == "distant" ? NearX + 1 : NearX);
            if (control == "fog") cell.IsVisible = false;
            if (control == "unexplored") cell.Explored = false;

            string text = Surface(cell, Actor);

            if (control == "fog" || control == "unexplored") Assert.IsNull(text);
            else StringAssert.Contains("slip chance", text.ToLowerInvariant());
            AssertNoWick(text);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StaleAttachedGroundDoesNotOfferWicking(bool replace)
        {
            Carry("PrismreedPith");
            var cell = OilFilm(NearX);
            var manager = OverworldZoneManager.CreateDetached(Factory, 73);
            manager.SetActiveZone(Zone);
            StringAssert.Contains("wick", Surface(cell, Actor).ToLowerInvariant());

            if (replace) manager.CachedZones[Zone.ZoneID] = new Zone(Zone.ZoneID);
            else manager.SetActiveZone(new Zone("another-current-zone"));

            Assert.IsNull(CellStatusReadout.GroundLine(Zone, cell));
            AssertNoWick(Surface(cell, Actor));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WorldExamine_ExplainsOneOilFilmOnceAndKeepsTheWickChoice(bool pile)
        {
            var pith = Carry("PrismreedPith");
            var target = Place("SalvagedTimber");
            if (pile) Place("DriedMeat");
            var cell = OilFilm(NearX);
            int before = Clock.TickCount;
            var text = Examine(target, cell, pile);
            StringAssert.Contains("slip chance", text);
            StringAssert.Contains("Wick this thin", text);
            Assert.AreEqual(1, CountOf(text, "On the ground:"), text);
            Assert.AreEqual(before, Clock.TickCount);
            CollectionAssert.Contains(Pack.Objects, pith);
            Assert.AreEqual(FilmTurns, Zone.TileState.CoatingTurns(NearX, GroundY, "oil"));
            cell.IsVisible = false;
            var hidden = Examine(target, cell, pile);
            StringAssert.DoesNotContain("slip chance", hidden);
            AssertNoWick(hidden);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WorldExamine_KeepsOneGroundSummaryAndOnlyAdditionalFactsForEachLiquid(bool residue)
        {
            var item = Place("SalvagedTimber");
            var cell = Zone.GetCell(NearX, GroundY);
            cell.IsVisible = cell.Explored = true;
            var definitions = UnityEngine.Resources.LoadAll<UnityEngine.TextAsset>("Content/Data/LiquidDefinitions");
            int checkedCount = 0;
            foreach (var source in definitions)
            foreach (var def in UnityEngine.JsonUtility.FromJson<LiquidDefinitionCollection>(source.text).Liquids)
            {
                Zone.TileState.Clear(NearX, GroundY);
                if (residue) Zone.TileState.WriteResidue(NearX, GroundY, def.Id, FilmTurns);
                else Zone.TileState.WriteCoating(NearX, GroundY, def.Id, FilmTurns);
                string summary = CellStatusReadout.GroundLine(Zone, cell);
                Assert.IsNotEmpty(summary, def.Id);
                string standalone = Surface(cell, Actor);
                StringAssert.StartsWith(summary, standalone, def.Id);
                string facts = standalone.Substring(summary.Length).Trim();
                string text = Examine(item, cell, false);
                Assert.AreEqual(1, CountOf(text, summary), def.Id + " " + text);
                if (facts.Length == 0) StringAssert.DoesNotContain("Surface details", text, def.Id);
                else StringAssert.Contains(facts, text, def.Id);
                checkedCount++;
            }
            Assert.Greater(checkedCount, 0);
            Assert.AreEqual(LiquidRegistry.Count, checkedCount);
        }

        static int CountOf(string text, string value)
            => text.Split(new[] { value }, System.StringSplitOptions.None).Length - 1;

        string Examine(Entity target, Cell cell, bool pile)
        {
            var host = new UnityEngine.GameObject("surface reader");
            try
            {
                var input = host.AddComponent<InputHandler>();
                input.PlayerEntity = Actor;
                input.CurrentZone = Zone;
                var read = typeof(InputHandler).GetMethod("OpenWorldExamineReader",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                read.Invoke(input, new object[] { target, cell, pile });
                return MessageLog.GetLast();
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        Cell OilFilm(int x)
        {
            Place("Grass", x, GroundY);
            var cell = Zone.GetCell(x, GroundY);
            cell.IsVisible = cell.Explored = true;
            Zone.TileState.WriteCoating(x, GroundY, "oil", FilmTurns);
            return cell;
        }

        string Surface(Cell cell, Entity viewer) => InventoryDecisionDetails.Surface(Zone, cell, viewer);

        static void AssertNoWick(string text)
        {
            StringAssert.DoesNotContain("wick", (text ?? "").ToLowerInvariant());
        }
    }
}
