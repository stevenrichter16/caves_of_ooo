using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class WellSupplyProvenanceTests : FiftyWorldFixture
    {
        Cell Reveal(Entity source)
        {
            var cell = Zone.GetEntityCell(source);
            cell.Explored = cell.IsVisible = true;
            return cell;
        }

        void CheckSupply(Entity source, string expected)
        {
            var cell = Reveal(source);
            var menu = WorldActionMenuUI.BuildStatusLinesFor(source, cell, Zone, Actor);
            Assert.AreEqual(1, menu.Count(line => line == expected), string.Join(" / ", menu));
            StringAssert.Contains(expected, source.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, cell, Actor));
            StringAssert.Contains(expected, ExamineDocumentBuilder.BuildWorld(source, Zone, cell, Actor).ToPlainText());
        }

        [Test]
        public void FiniteWellReportsEveryDrinkIncludingTheLastAndPreservesOldSavedCopy()
        {
            var source = Place("Cistern");
            var flavor = source.GetPart<ExaminablePart>();
            string current = flavor.GetDescriptionText();
            StringAssert.Contains("stone cap", current);
            const string old = "A stone-capped cistern sunk below the sand, filled by what little rain the Beating gets. Under the cover the water is dark and very cold, and there is not much of it.";
            flavor.Text = old;
            for (int stock = 3; stock >= 0; stock--)
            {
                CheckSupply(source, stock == 0 ? "No water left." : $"Water remaining: {stock} " + (stock == 1 ? "unit." : "units."));
                Assert.AreEqual(stock, Water(source));
                Assert.AreEqual(old, flavor.Text);
                Assert.AreEqual(current, flavor.GetDescriptionText());
                StringAssert.DoesNotContain("the water is dark", flavor.GetDescriptionText());
                if (stock > 0) Assert.True(Act(source, "DrawWaterAtWell"));
            }
            AssertMenu(source, null, "drink", false);
            flavor.Text = "A maker's mark under the lid.";
            Assert.AreEqual(flavor.Text, flavor.GetDescriptionText());
        }

        [TestCase("Well")] [TestCase("Cistern")] [TestCase("DroversTrough")]
        [TestCase("GroveSeep")] [TestCase("TankBrocchinia")]
        [TestCase("RepairLinedWell")] [TestCase("RepairRopeWell")]
        public void CurrentWellFamilyUsesPhysicalWaterAndNeverInventsAnEndlessCount(string blueprint)
        {
            var source = Place(blueprint);
            var cell = Reveal(source);
            var well = source.GetPart<WellPart>();
            var pool = source.GetPart<LiquidPoolPart>();
            if (pool != null)
            {
                well.Stock = 7;
                pool.Volume = 0;
                CheckSupply(source, "No water left.");
                pool.Volume = 2;
                CheckSupply(source, "Water remaining: 2 units.");
                Assert.AreEqual(7, well.Stock);
            }
            else
            {
                if (well.Stock == -1)
                    Assert.False(WorldActionMenuUI.BuildStatusLinesFor(source, cell, Zone, Actor)
                        .Any(line => line.Contains("Water remaining") || line == "No water left."));
                well.Stock = 1;
                CheckSupply(source, "Water remaining: 1 unit.");
            }
        }

        [TestCase("covered")] [TestCase("broken")]
        public void ABlockedDrawDoesNotBecomeAnEmptySupply(string reason)
        {
            var source = Place("Cistern");
            if (reason == "broken") source.AddPart(new RepairablePart());
            else Zone.TileState.WriteCoating(11, 10, "ice", 5);
            CheckSupply(source, "Water remaining: 3 units.");
            AssertMenu(source, null, "drink", false);
        }

        [TestCase("unseen")] [TestCase("forgotten")] [TestCase("invisible")]
        [TestCase("no viewer")] [TestCase("distant")] [TestCase("other cell")]
        [TestCase("wrong liquid")] [TestCase("foreign pool")] [TestCase("bad amount")]
        public void SupplyReadersRequireANearbyDisclosedWaterSource(string fault)
        {
            var source = Source("pool");
            var pool = source.GetPart<LiquidPoolPart>();
            var cell = Reveal(source);
            if (fault == "unseen") cell.IsVisible = false;
            if (fault == "forgotten") cell.Explored = false;
            if (fault == "invisible") source.GetPart<RenderPart>().Visible = false;
            if (fault == "distant") Assert.True(Zone.MoveEntity(Actor, 2, 10));
            if (fault == "other cell") cell = Reveal(Actor);
            if (fault == "wrong liquid") pool.LiquidId = "oil";
            if (fault == "foreign pool") pool.ParentEntity = Actor;
            if (fault == "bad amount") pool.Volume = -3;
            Entity viewer = fault == "no viewer" ? null : Actor;
            var menu = WorldActionMenuUI.BuildStatusLinesFor(source, cell, Zone, viewer);
            Assert.False(menu.Any(line => line.Contains("Water remaining") || line == "No water left."));
            string quick = source.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, cell, viewer);
            StringAssert.DoesNotContain("Water remaining", quick);
            StringAssert.DoesNotContain("No water left", quick);
            var document = ExamineDocumentBuilder.BuildWorld(source, Zone, cell, viewer);
            if (fault == "unseen" || fault == "forgotten" || fault == "invisible" || fault == "other cell")
            {
                Assert.IsNull(document);
                return;
            }
            Assert.NotNull(document);
            string full = document.ToPlainText();
            StringAssert.DoesNotContain("Water remaining", full);
            StringAssert.DoesNotContain("No water left", full);
        }

        static IEnumerable<TestCaseData> BaseSpills()
        {
            foreach (string consumer in new[] { "drink", "skin", "flask" })
                foreach (string supply in new[] { "finite", "endless", "pool" })
                    foreach (string spill in new[] { "acid-pool", "oil-coating" })
                        yield return new TestCaseData(consumer, supply, spill);
        }

        Entity Source(string supply)
        {
            var source = Place(supply == "pool" ? "GroveSeep" : "Cistern");
            source.GetPart<WellPart>().Stock = supply == "endless" ? -1 : 3;
            if (supply == "pool") source.GetPart<LiquidPoolPart>().Volume = 3;
            return source;
        }
        Entity Recipient(string consumer) => consumer == "drink" ? null : consumer == "skin" ? Skin() : Flask(0);
        string Command(Entity source, Entity recipient, string consumer) => consumer == "drink" ? "DrawWaterAtWell"
            : consumer == "skin" ? WaterVesselService.FillSourcePrefix + Id(source) : Choice(recipient, "FillWellFlask|");
        bool Draw(Entity source, Entity recipient, string command) => Act(recipient ?? source, command);
        void Thirst() => Assert.True(Actor.ApplyEffect(new ParchedEffect { Stacks = 3 }));
        int Water(Entity source) => source.GetPart<LiquidPoolPart>()?.Volume ?? source.GetPart<WellPart>().Stock;
        int Drawn(string consumer, string supply) => consumer == "drink" ? 1 : supply == "endless" && consumer == "flask" ? 12 : 3;
        void AssertDebt(string consumer, bool success)
        {
            int debt = consumer == "drink" && success ? 0 : 3;
            Assert.AreEqual(debt, Actor.GetEffect<ParchedEffect>()?.Stacks ?? 0);
            Assert.AreEqual(debt, Actor.GetStat("Strength").Penalty);
            Assert.AreEqual(debt, Actor.GetStat("Agility").Penalty);
        }
        void AssertMenu(Entity source, Entity recipient, string consumer, bool available)
        {
            if (consumer == "drink") Assert.AreEqual(available, Actions(source).Any(a => a.Command == "DrawWaterAtWell"));
            if (consumer == "flask") Assert.AreEqual(available, Actions(recipient).Any(a => a.Command.StartsWith("FillWellFlask|", StringComparison.Ordinal)));
        }

        (Entity, SettlementManager, RepairableSiteState) VillageWell(bool wellmeet = false)
        {
            Zone.RemoveEntity(Actor);
            Zone = new Zone(wellmeet ? "Overworld.8.16.0" : SettlementSiteDefinitions.StartingVillageZoneId);
            var world = new OverworldZoneManager(Factory, 64);
            world.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            var manager = world.SettlementManager;
            var poi = wellmeet ? new PointOfInterest(POIType.Village, "Wellmeet", profile: "TentCamp")
                : new PointOfInterest(POIType.Village, "Sill");
            manager.GetOrCreateSettlement(Zone.ZoneID, poi);
            const string id = SettlementSiteDefinitions.MainWellSiteId;
            Assert.True(manager.TryGetExistingSite(Zone.ZoneID, id, out var site));
            var source = Place("Well");
            source.Properties["SettlementId"] = Zone.ZoneID;
            source.Properties["SettlementSiteId"] = id;
            source.AddPart(new WellSitePart { SettlementId = Zone.ZoneID, SiteId = id });
            Reveal(source);
            return (source, manager, site);
        }

        [TestCase("drink")] [TestCase("skin")] [TestCase("flask")]
        public void MainWellOnlySuppliesCleanWaterWhilePurifiedOrRepaired(string consumer)
        {
            var (source, manager, site) = VillageWell();
            var recipient = Recipient(consumer);
            Thirst();
            AssertMenu(source, recipient, consumer, false);
            if (consumer == "skin") Assert.False(Act(recipient, "FillWaterskin"));
            AssertDebt(consumer, false);
            Actor.Properties[SettlementSiteDefinitions.StartingVillageKnowledgeProperty] = "true";
            Assert.True(manager.ApplyRepairMethod(Zone.ZoneID, site.SiteId, RepairMethodId.PurifySpell, Actor));
            AssertMenu(source, recipient, consumer, true);
            var offered = Command(source, recipient, consumer);
            Assert.True(manager.AdvanceSettlement(Zone.ZoneID, site.RelapseAtTurn.Value));
            Assert.AreEqual(RepairStage.Fouled, site.Stage);
            Assert.False(Draw(source, recipient, offered));
            AssertDebt(consumer, false);
            if (recipient != null) Assert.Zero(Units(recipient));
            Carry(SettlementRepairDefinitions.WellMaintenanceManualBlueprint);
            Carry(SettlementRepairDefinitions.SilverSandBlueprint);
            Assert.True(manager.ApplyRepairMethod(Zone.ZoneID, site.SiteId, RepairMethodId.ManualRepair, Actor));
            Assert.True(Draw(source, recipient, Command(source, recipient, consumer)));
            AssertDebt(consumer, true);
            if (recipient != null) Assert.AreEqual(Drawn(consumer, "endless"), Units(recipient));
            Assert.AreEqual(-1, Water(source));
        }

        [TestCase("drink")] [TestCase("skin")] [TestCase("flask")]
        public void MainWellRechecksPurityAtCommitAndAcceptsRenewedWater(string consumer)
        {
            var (source, manager, site) = VillageWell();
            var recipient = Recipient(consumer);
            Thirst();
            Actor.Properties[SettlementSiteDefinitions.StartingVillageKnowledgeProperty] = "true";
            Assert.True(manager.ApplyRepairMethod(Zone.ZoneID, site.SiteId, RepairMethodId.PurifySpell, Actor));
            var change = new BakingAfterProbe { After = () => site.Stage = RepairStage.Fouled };
            Actor.AddPart(change);
            Assert.False(Draw(source, recipient, Command(source, recipient, consumer)));
            Assert.AreEqual(RepairStage.Fouled, site.Stage);
            AssertDebt(consumer, false);
            if (recipient != null) Assert.Zero(Units(recipient));
            Actor.RemovePart(change);
            Assert.True(manager.ApplyRepairMethod(Zone.ZoneID, site.SiteId, RepairMethodId.PurifySpell, Actor));
            Assert.True(Draw(source, recipient, Command(source, recipient, consumer)));
            AssertDebt(consumer, true);
            if (recipient != null) Assert.AreEqual(Drawn(consumer, "endless"), Units(recipient));
        }

        [Test] public void WellmeetOnlyRefusesItsFouledMainWellAndExplainsItAtTheRim()
        {
            var (source, _, site) = VillageWell(wellmeet: true);
            CheckSupply(source, "Fouled water. Ask the well-keeper about purification or repair before drawing.");
            var other = Place("Well", 10, 11);
            other.Properties["SettlementId"] = Zone.ZoneID;
            var skin = Skin();
            Assert.False(Act(skin, WaterVesselService.FillSourcePrefix + Id(source)));
            Assert.True(Act(skin, "FillWaterskin"));
            Assert.AreEqual(3, Units(skin));
            Assert.AreEqual(RepairStage.Fouled, site.Stage);
            site.Stage = RepairStage.ImprovedWithCaretaker;
            Assert.AreEqual(ActionTime.Free, Actions(source).Single(a => a.Command == "DrawWaterAtWell").Time);
        }

        [TestCaseSource(nameof(BaseSpills))]
        public void StockSupplyIsSeparateButExposedPoolRetainsMixedCellSafety(string consumer, string supply, string spill)
        {
            var source = Source(supply); var recipient = Recipient(consumer); Thirst();
            string command = Command(source, recipient, consumer);
            Entity hazard = null;
            if (spill == "acid-pool") hazard = Pool(5, "acid");
            else Zone.TileState.WriteCoating(11, 10, "oil", 5);
            bool success = supply != "pool";
            AssertMenu(source, recipient, consumer, success);
            Assert.AreEqual(success, Draw(source, recipient, command));
            int spent = success ? Drawn(consumer, supply) : 0;
            Assert.AreEqual(supply == "endless" ? -1 : 3 - spent, Water(source));
            if (supply == "pool") Assert.AreEqual(3, source.GetPart<WellPart>().Stock, "pool never falls back to stock");
            if (recipient != null) Assert.AreEqual(spent, Units(recipient));
            AssertDebt(consumer, success);
            if (hazard != null)
            {
                Assert.AreEqual(5, hazard.GetPart<LiquidPoolPart>().Volume);
                Assert.AreEqual("acid", hazard.GetPart<LiquidPoolPart>().LiquidId);
                Assert.AreSame(Zone.GetCell(11, 10), Zone.GetEntityCell(hazard));
            }
            else Assert.AreEqual(5, Zone.TileState.CoatingTurns(11, 10, "oil"));
        }

        [TestCase("drink", false)] [TestCase("skin", false)] [TestCase("flask", false)]
        [TestCase("drink", true)] [TestCase("skin", true)] [TestCase("flask", true)]
        public void ActorCellHazardDoesNotBecomeWaterFromADifferentSource(string consumer, bool pool)
        {
            string supply = pool ? "pool" : "finite";
            var source = Source(supply); var recipient = Recipient(consumer); Thirst();
            var hazard = Pool(5, "acid", 10, 10); int hp = Actor.GetStatValue("Hitpoints");
            Assert.True(Actor.ApplyEffect(new LiquidCoveredEffect("acid", 30)));
            var exposure = Actor.GetEffect<LiquidCoveredEffect>();
            Assert.NotNull(exposure);
            Assert.True(Draw(source, recipient, Command(source, recipient, consumer)));
            int spent = Drawn(consumer, supply);
            Assert.AreEqual(3 - spent, Water(source));
            if (recipient != null) Assert.AreEqual(spent, Units(recipient));
            Assert.AreEqual(5, hazard.GetPart<LiquidPoolPart>().Volume);
            Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(hazard));
            Assert.AreEqual("acid", hazard.GetPart<LiquidPoolPart>().LiquidId);
            Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
            Assert.AreSame(exposure, Actor.GetEffect<LiquidCoveredEffect>(), "draw does not cure or replace exposure");
            Assert.AreEqual("acid", exposure.LiquidId); Assert.AreEqual(30, exposure.Amount);
            AssertDebt(consumer, true);
        }

        [TestCase("drink")] [TestCase("skin")] [TestCase("flask")]
        public void MeteredLastStockUnitBesideSpillRetainsItsExistingTariff(string consumer)
        {
            var source = Source("finite"); var recipient = Recipient(consumer); Thirst();
            var well = source.GetPart<WellPart>(); well.Stock = 1; well.MeteredHydration = true;
            var hazard = Pool(5, "acid");
            string command = consumer == "drink" ? Choice(source, "DrawMeteredWaterAtWell|") : Command(source, recipient, consumer);
            Assert.True(Draw(source, recipient, command));
            Assert.AreEqual(0, well.Stock);
            if (recipient != null) Assert.AreEqual(1, Units(recipient));
            int debt = consumer == "drink" ? 2 : 3;
            Assert.AreEqual(debt, Actor.GetEffect<ParchedEffect>().Stacks);
            Assert.AreEqual(debt, Actor.GetStat("Strength").Penalty);
            Assert.AreEqual(debt, Actor.GetStat("Agility").Penalty);
            Assert.AreEqual(5, hazard.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual("acid", hazard.GetPart<LiquidPoolPart>().LiquidId);
        }

        [TestCase("drink", false)] [TestCase("skin", false)] [TestCase("flask", false)]
        [TestCase("drink", true)] [TestCase("skin", true)] [TestCase("flask", true)]
        public void LateSpillPreservesItsOwnStateAndRevalidatesTheActualSupply(string consumer, bool pool)
        {
            string supply = pool ? "pool" : "finite";
            var source = Source(supply); var recipient = Recipient(consumer); Thirst();
            string command = Command(source, recipient, consumer); Entity hazard = null;
            int hp = Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new FiftyWorldEventProbe { Callback = e =>
            {
                if (e.ID != "AfterInventoryAction" || hazard != null) return;
                hazard = Pool(5, "acid"); Actor.GetStat("Hitpoints").BaseValue--;
            } });
            Assert.AreEqual(!pool, Draw(source, recipient, command));
            Assert.NotNull(hazard, "callback actually introduced a new source-cell hazard");
            Assert.AreEqual(5, hazard.GetPart<LiquidPoolPart>().Volume);
            Assert.AreSame(Zone.GetCell(11, 10), Zone.GetEntityCell(hazard));
            Assert.AreEqual("acid", hazard.GetPart<LiquidPoolPart>().LiquidId);
            Assert.AreEqual(hp - 1, Actor.GetStatValue("Hitpoints"), "independent injury survives both outcomes");
            int spent = pool ? 0 : Drawn(consumer, supply);
            Assert.AreEqual(3 - spent, Water(source));
            if (recipient != null) Assert.AreEqual(spent, Units(recipient));
            AssertDebt(consumer, !pool);
        }

        [TestCase("drink")] [TestCase("skin")] [TestCase("flask")]
        public void EmptyExposedPoolCannotDrawAbstractStockBesideASpill(string consumer)
        {
            var source = Source("pool"); var recipient = Recipient(consumer); Thirst();
            string command = Command(source, recipient, consumer);
            source.GetPart<LiquidPoolPart>().Volume = 0; source.GetPart<WellPart>().Stock = 7;
            var hazard = Pool(5, "acid");
            AssertMenu(source, recipient, consumer, false);
            Assert.False(Draw(source, recipient, command));
            Assert.AreEqual(0, Water(source)); Assert.AreEqual(7, source.GetPart<WellPart>().Stock);
            Assert.AreEqual(5, hazard.GetPart<LiquidPoolPart>().Volume);
            if (recipient != null) Assert.AreEqual(0, Units(recipient));
            AssertDebt(consumer, false);
        }

        [TestCase("drink", "oil")] [TestCase("skin", "oil")] [TestCase("flask", "oil")]
        [TestCase("drink", "water")] [TestCase("skin", "water")] [TestCase("flask", "water")]
        public void WellWithAnExposedEmitterCannotBypassMixedSourceSafety(string consumer, string emitted)
        {
            var source = Source("finite"); var recipient = Recipient(consumer); Thirst();
            string command = Command(source, recipient, consumer);
            source.AddPart(new TileStateSourcePart { Coating = emitted, CoatingTurns = 3 });
            var hazard = emitted == "water" ? Pool(5, "acid") : null;
            AssertMenu(source, recipient, consumer, false);
            Assert.False(Draw(source, recipient, command));
            Assert.AreEqual(3, Water(source));
            if (recipient != null) Assert.AreEqual(0, Units(recipient));
            if (hazard != null) Assert.AreEqual(5, hazard.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(emitted, source.GetPart<TileStateSourcePart>().Coating);
            AssertDebt(consumer, false);
        }
    }
}
