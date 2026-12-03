using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SurfaceMireBakingTests : FiftyWorldFixture
    {
        private Entity still;
        private EntityFactory previousFactory;

        [SetUp]
        public void PutStillOnBank()
        {
            previousFactory = AlchemyStillPart.Factory;
            AlchemyStillPart.Factory = Factory;
            still = Place("CampStill", 11, 10);
            still.GetPart<PackableFixturePart>().SetTick = 0;
            still.GetPart<PhysicsPart>().Takeable = false;
            still.AddPart(new InstallablePart { Mode = InstallablePart.Portable, State = InstallablePart.Installed });
            foreach (var cell in Zone.Cells) { cell.IsVisible = true; cell.Explored = true; }
        }

        [TearDown] public void RestoreFactory() => AlchemyStillPart.Factory = previousFactory;

        private Entity Fire(float fuel = 25)
        {
            var fire = Place("SpreadCookingCoals", 9, 10);
            fire.GetPart<ThermalPart>().Temperature = 500;
            fire.GetPart<FuelPart>().FuelMass = fuel;
            return fire;
        }

        private Entity Surface(int x = 12, int y = 10, int volume = 12, string liquid = "bog-mire")
        {
            var source = Factory.CreateEntity(LiquidVesselService.PoolBlueprint);
            var pool = source.GetPart<LiquidPoolPart>();
            pool.LiquidId = liquid;
            pool.Volume = volume;
            pool.Initialize();
            Assert.True(Zone.AddEntity(source, x, y));
            return source;
        }

        private InventoryAction[] SurfaceRows() => Actions(still).Where(a => a.Name == "BakeClay"
            && a.Display.Contains("surface mire")).ToArray();

        [TestCase(12, 10, "east")]
        [TestCase(11, 9, "north")]
        [TestCase(11, 11, "south")]
        [TestCase(10, 10, "west")]
        public void VisibleCardinalSurfacePaysOneActualBatchAndPreservesBothCargoes(int x, int y, string side)
        {
            var fire = Fire();
            var source = Surface(x, y);
            var brine = Flask(12, "brine");
            var mire = Flask(4, "bog-mire");
            var row = WorldMenuLayout.Children(Zone.GetEntityCell(still), Actor, WorldMenuLayout.Process, still, false)
                .Single(a => a.Command?.StartsWith(LiquidSettlingPart.SurfaceBakeCommand) == true);
            StringAssert.Contains(side, row.Display);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(Act(still, row.Command), string.Join(" ", MessageLog.GetRecent(4)));
            Assert.AreEqual(1, Count("FireClay")); Assert.AreEqual(15, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(4, source.GetPart<LiquidPoolPart>().Volume); Assert.NotNull(Zone.GetEntityCell(source));
            Assert.AreEqual(4, Units(mire)); Assert.AreEqual("bog-mire", mire.GetPart<LiquidVesselPart>().LiquidId);
            Assert.AreEqual(12, Units(brine)); Assert.AreEqual("brine", brine.GetPart<LiquidVesselPart>().LiquidId);
            Assert.False(Act(still, row.Command));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LastEightAndTheirProjectedCoatingRetireOnlyOnSuccessfulCommit(bool interrupt)
        {
            var fire = Fire(10);
            var source = Surface(volume: 8);
            var row = SurfaceRows().Single();
            Assert.True(Zone.TileState.HasCoating(12, 10, "bog-mire"));
            if (interrupt) FailAfter();
            Assert.AreEqual(!interrupt, Act(still, row.Command));
            Assert.AreEqual(interrupt, Zone.GetEntityCell(source) != null);
            Assert.AreEqual(interrupt, Zone.TileState.HasCoating(12, 10, "bog-mire"));
            Assert.AreEqual(interrupt ? 8 : 0, source.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(interrupt ? 10 : 0, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(interrupt ? 0 : 1, Count("FireClay"));
        }

        [Test]
        public void FullFlaskIsAnIndependentOrdinaryControlAndExtraMireCanStayInThePool()
        {
            var fire = Fire();
            var source = Surface(volume: 20);
            var flask = Flask(12, "bog-mire");
            var ordinary = Actions(still).Single(a => a.Command?.StartsWith(LiquidSettlingPart.BakeCommand) == true);
            Assert.True(Act(still, ordinary.Command));
            Assert.AreEqual(4, Units(flask)); Assert.AreEqual(20, source.GetPart<LiquidPoolPart>().Volume);
            Assert.True(Act(still, SurfaceRows().Single().Command));
            Assert.AreEqual(4, Units(flask)); Assert.AreEqual(12, source.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(5, fire.GetPart<FuelPart>().FuelMass); Assert.AreEqual(2, Count("FireClay"));
        }

        [Test]
        public void ExamineShowsTheLowIntakeBeforeACompatiblePoolArrives()
        {
            var reader = still.GetPart<LiquidSettlingPart>();
            var context = new DescribeContext { Owner = still, Viewer = Actor, Zone = Zone };
            StringAssert.Contains("at ground level", reader.DescribeState(context));
            Surface(11, 9);
            StringAssert.Contains("12 mire at the north side", reader.DescribeState(context));
            Zone.GetCell(11, 9).IsVisible = false;
            StringAssert.DoesNotContain("12 mire", reader.DescribeState(context));
        }

        [TestCase("wrong liquid")]
        [TestCase("diagonal")]
        [TestCase("two away")]
        [TestCase("permanent mire")]
        [TestCase("film")]
        [TestCase("hidden")]
        [TestCase("loose still")]
        [TestCase("mixed")]
        [TestCase("duplicate")]
        public void OnlyDisclosedFiniteSurfaceMireAtAnInstalledSideIsFeed(string fault)
        {
            Fire();
            var source = Surface();
            var prior = SurfaceRows().Single().Command;
            var cell = Zone.GetEntityCell(source);
            switch (fault)
            {
                case "wrong liquid": source.GetPart<LiquidPoolPart>().LiquidId = "brine"; break;
                case "diagonal": Zone.RemoveEntity(source); Zone.AddEntity(source, 12, 11); break;
                case "two away": Zone.RemoveEntity(source); Zone.AddEntity(source, 13, 10); break;
                case "permanent mire": Zone.RemoveEntity(source); Place("MirePool", 12, 10); break;
                case "film": source.AddPart(new FiniteLiquidFilmPart()); break;
                case "hidden": cell.IsVisible = false; break;
                case "loose still": still.GetPart<InstallablePart>().State = InstallablePart.Loose; break;
                case "mixed": Surface(12, 10, liquid: "brine"); break;
                case "duplicate": Surface(15, 10).ID = source.ID; break;
            }
            Assert.IsEmpty(SurfaceRows()); Assert.False(Act(still, prior)); Assert.AreEqual(0, Count("FireClay"));
        }

        [Test]
        public void TheOrdinaryTopUpControlPreservesFourMireAndAllBrineForTheSameClay()
        {
            var source = Surface(11, 9);
            var fire = Fire();
            var mire = Flask(4, "bog-mire");
            var brine = Flask(12, "brine");
            Assert.True(Act(mire, Choice(mire, "FillLiquidVessel|")));
            Assert.AreEqual(12, Units(mire)); Assert.AreEqual(4, source.GetPart<LiquidPoolPart>().Volume);
            Assert.True(Act(still, Choice(still, LiquidSettlingPart.BakeCommand)));
            Assert.AreEqual(4, Units(mire)); Assert.AreEqual(12, Units(brine));
            Assert.AreEqual(1, Count("FireClay")); Assert.AreEqual(15, fire.GetPart<FuelPart>().FuelMass);
        }

        [Test]
        public void LateIndependentDrawAndFuelUseSurviveRollback()
        {
            var fire = Fire();
            var source = Surface();
            var row = SurfaceRows().Single();
            Actor.AddPart(new SurfaceFiringInterruption
            {
                Pool = source.GetPart<LiquidPoolPart>(),
                Fire = fire.GetPart<FuelPart>()
            });
            Assert.False(Act(still, row.Command));
            Assert.AreEqual(11, source.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(23, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(0, Count("FireClay")); Assert.NotNull(Zone.GetEntityCell(source));
        }

        [Test]
        public void ReplacingPoolWithSameSavedIdNeedsANewChoice()
        {
            Fire();
            var first = Surface();
            var prior = SurfaceRows().Single().Command;
            Zone.RemoveEntity(first);
            var replacement = Surface(); replacement.ID = first.ID;
            Assert.False(Act(still, prior));
            Assert.AreEqual(12, replacement.GetPart<LiquidPoolPart>().Volume);
            Assert.True(Act(still, SurfaceRows().Single().Command));
        }

        [Test]
        public void RefusalExplainsRealVolumeFuelAndPackShortages()
        {
            var source = Surface(volume: 7);
            var shortPool = SurfaceRows().Single();
            Assert.True(shortPool.IsDisabled); StringAssert.Contains("7 mire", shortPool.DisabledReason);
            source.GetPart<LiquidPoolPart>().Volume = 12;
            StringAssert.Contains("lit fire", SurfaceRows().Single().DisabledReason);
            var fire = Fire(9);
            StringAssert.Contains("burns 10", SurfaceRows().Single().DisabledReason);
            fire.GetPart<FuelPart>().FuelMass = 20;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            StringAssert.Contains("room", SurfaceRows().Single().DisabledReason);
            Assert.AreEqual(12, source.GetPart<LiquidPoolPart>().Volume); Assert.AreEqual(0, Count("FireClay"));
        }
    }
    public sealed class SurfaceFiringInterruption : Part
    {
        internal LiquidPoolPart Pool;
        internal FuelPart Fire;
        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "AfterInventoryAction")
            {
                Pool.Volume--;
                Fire.FuelMass -= 2;
                throw new InvalidOperationException("Reject after independently spending one mire and two fuel.");
            }
            return true;
        }
    }

}
