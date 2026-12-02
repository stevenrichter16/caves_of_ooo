using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabCausalSeamTests : FiftyWorldFixture
    {
        const string Surface = "Overworld.17.9.0", Below = "Overworld.17.9.1";
        static bool Stain(Zone zone) => zone.GetReadOnlyEntities().Any(e => e.HasPart<StairsUpPart>()
            && e.GetPart<ExaminablePart>()?.GetDescriptionText()?.Contains("mineral stain") == true);
        static string[] Owners(Zone zone, Entity except) => zone.GetReadOnlyEntities().Where(e => e != except)
            .Select(e => e.ID + ":" + e.BlueprintName + ":" + zone.GetEntityPosition(e)).OrderBy(s => s).ToArray();
        static GameSessionState Reload(GameSessionState state)
        {
            var owners = state.ZoneManager.CachedZones.Values.SelectMany(z => z.GetReadOnlyEntities())
                .Concat(state.Player.GetPart<InventoryPart>().Objects).Distinct().ToArray();
            Assert.AreEqual(owners.Length, owners.Select(e => e.ID).Distinct().Count(), "Unique physical owner IDs before save");
            using var stream = new MemoryStream(); state.Save(new SaveWriter(stream)); stream.Position = 0;
            return GameSessionState.Load(new SaveReader(stream, null));
        }
        OverworldZoneManager Enter(HaulingContentScope scope)
        {
            scope.Seed(64); Clock = new TurnManager();
            Assert.AreSame(Clock, TurnManager.Active); Assert.AreEqual(Clock.TickCount, WorldClock.CurrentTick);
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            Assert.True(Zone.RemoveEntity(Actor)); Zone = manager.GetZone(Surface);
            Factory = scope.Factory; Actor = Factory.CreateEntity("Player"); Pack.MaxWeight = 200;
            CropSystem.Factory = SeedPart.Factory = HarvestablePart.Factory = MaterialReactionResolver.Factory = Factory;
            manager.SetActiveZone(Zone); SettlementRuntime.ActiveZone = Zone;
            var vent = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SteamVent");
            var at = Zone.GetEntityCell(vent);
            var beside = new[] {(at.X-1,at.Y),(at.X+1,at.Y),(at.X,at.Y-1),(at.X,at.Y+1)}
                .First(p => Zone.GetCell(p.Item1,p.Item2)?.BlocksMovement() == false);
            Assert.True(Zone.AddEntity(Actor, beside.Item1, beside.Item2));
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            return manager;
        }
        [TestCase("untouched", true)] [TestCase("before", false)] [TestCase("after", true)]
        public void SourceRemovalTimingControlsTheSavedTrace(string timing, bool expected)
        {
            using var scope = new HaulingContentScope(); var manager = Enter(scope);
            var vent = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SteamVent");
            var owners = Owners(Zone, vent);
            if (timing == "after") Assert.True(Stain(manager.GetZone(Below)));
            if (timing != "untouched") Assert.True(Zone.RemoveEntity(vent));
            var below = manager.GetZone(Below);
            Assert.AreEqual(expected, Stain(below)); CollectionAssert.AreEqual(owners, Owners(Zone, vent));
            var saved = Reload(GameSessionState.Capture("lab-seam", "lab", manager, Clock, Actor));
            Assert.AreEqual(expected, Stain(saved.ZoneManager.GetZone(Below)));
            Assert.AreEqual(timing == "untouched", saved.ZoneManager.GetZone(Surface).GetReadOnlyEntities().Any(e => e.BlueprintName == "SteamVent"));
            TestContext.WriteLine("DL006 removal=" + timing + ";stain=" + expected + ";saved=" + expected + ";unrelatedOwners=" + owners.Length);
        }
        [TestCase(false)] [TestCase(true)]
        public void LastSavedVentUnitHasTwoExclusiveUses(bool condense)
        {
            using var scope = new HaulingContentScope(); var manager = Enter(scope);
            var vent = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SteamVent");
            Assert.True(Stain(manager.GetZone(Below)));
            var scraper = Carry("Scraper"); Carry("SteamCondenser"); Flask(0);
            var stock = SourceStockPart.For(Zone, vent, Clock.TickCount); int initial = stock.Available;
            Assert.That(initial, Is.InRange(3, 5));
            for (int spent = 0; spent < initial - 1; spent++)
            {
                Assert.True(Act(scraper, Choice(scraper, "ScrapePack|")));
                Assert.AreEqual(initial - spent - 1, stock.Available, "Each offered scrape spends this vent's stock");
            }
            var saved = Reload(GameSessionState.Capture("lab-last-vent", "lab", manager, Clock, Actor));
            manager = saved.ZoneManager; Zone = manager.GetZone(Surface); Actor = saved.Player; Clock = saved.TurnManager;
            SettlementRuntime.ActiveZone = Zone;
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            vent = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SteamVent");
            stock = vent.GetPart<SourceStockPart>(); Assert.AreEqual(1, stock.Available);
            scraper = Pack.Objects.Single(e => e.BlueprintName == "Scraper");
            var condenser = Pack.Objects.Single(e => e.BlueprintName == "SteamCondenser");
            var flask = Pack.Objects.Single(e => e.BlueprintName == "LiquidFlask");
            string scrape = Choice(scraper, "ScrapePack|"), catchWater = Choice(condenser, "CondenseSteam|");
            int scales = Count("VentScale"), tick = Clock.TickCount;
            Assert.True(Act(condense ? condenser : scraper, condense ? catchWater : scrape));
            Assert.AreEqual(0, stock.Available); Assert.AreEqual(condense ? 1 : 0, Units(flask));
            Assert.AreEqual(scales + (condense ? 0 : 1), Count("VentScale"));
            Assert.False(Act(condense ? scraper : condenser, condense ? scrape : catchWater));
            Assert.AreEqual(0, stock.Available); Assert.AreEqual(tick, Clock.TickCount);
            Assert.True(Pack.Objects.Contains(scraper)); Assert.True(Pack.Objects.Contains(condenser));
            Assert.True(Stain(manager.GetZone(Below)));
            TestContext.WriteLine("DL006 last=" + (condense ? "water" : "scale") + ";initial=" + initial + ";stock=0;stale=false;clue=true;tick=" + tick);
        }
    }
}
