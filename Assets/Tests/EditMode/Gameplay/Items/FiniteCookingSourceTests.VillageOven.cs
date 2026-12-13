using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FiniteCookingSourceTests
    {
        [TestCase(RepairStage.Fouled, false)]
        [TestCase(RepairStage.TemporarilyPurified, true)]
        [TestCase(RepairStage.StableRepair, true)]
        [TestCase(RepairStage.ImprovedWithCaretaker, true)]
        [TestCase((RepairStage)99, false)]
        public void TrackedVillageOvenMatchesSavedStageInPackAndWorld(RepairStage stage, bool expected)
        {
            var (oven, _) = PlaceVillageCookingOven(stage);
            var fish = Perch(1);
            var pack = InventorySystem.GetActions(actor, fish).Where(row => row.Name == "Cook" && !row.IsDisabled);

            Assert.That(HasVillageCookingRow(oven, fish), Is.EqualTo(expected));
            Assert.That(pack.Any(), Is.EqualTo(expected));
            Assert.That(CookingService.StationsBeside(actor, zone).Contains(oven), Is.EqualTo(expected));
            Assert.That(InventorySystem.PerformAction(actor, fish, "Cook", zone), Is.EqualTo(expected));
            Assert.That(Units("LakePerch"), Is.EqualTo(expected ? 0 : 1));
            Assert.That(Units("RoastedLakePerch"), Is.EqualTo(expected ? 1 : 0));
        }

        [Test]
        public void VillageOvenMenuCooksOnlyTheSelectedPerchStack()
        {
            var (oven, site) = PlaceVillageCookingOven(RepairStage.StableRepair);
            var openFire = Station(x: 10, y: 11);
            var meat = Raw(2);
            var fish = Perch(1);
            var row = VillageCookingRows(oven).Single(candidate => ReferenceEquals(candidate.Via, fish));
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(VillageCookingRows(oven).Any(candidate => ReferenceEquals(candidate.Via, meat)), Is.True);
            Assert.That(row.Command, Is.Not.EqualTo(VillageCookingRows(openFire).Single(candidate => candidate.Via == fish).Command));

            Assert.True(InventorySystem.PerformAction(actor, row.Via, row.Command, zone));
            Assert.That(Units("LakePerch"), Is.Zero);
            Assert.That(Units("RoastedLakePerch"), Is.EqualTo(1));
            Assert.That(Units("RawMeat"), Is.EqualTo(2));
            Assert.That(Units("CookedMeat"), Is.Zero);
            Assert.That(site.Stage, Is.EqualTo(RepairStage.StableRepair));
        }

        [TestCase("bare owner")]
        [TestCase("foreign owner")]
        [TestCase("foreign registry")]
        public void UnbackedOrForeignVillageOvenNeverOffersCooking(string source)
        {
            bool foreignRegistry = source == "foreign registry";
            var (oven, _) = PlaceVillageCookingOven(RepairStage.StableRepair, createLocalState: !foreignRegistry);
            var part = oven.GetPart<OvenSitePart>();
            if (source == "bare owner") Assert.True(oven.RemovePart(part));
            if (source == "foreign owner") part.SettlementId = "Overworld.11.9.0";
            if (foreignRegistry)
            {
                var global = new SettlementManager();
                var other = global.GetOrCreateSettlement(zone.ZoneID,
                    new PointOfInterest(POIType.Village, "Other village", "Villagers", 1));
                other.GetSite(SettlementSiteDefinitions.VillageOvenSiteId).Stage = RepairStage.StableRepair;
            }

            var fish = Perch(1);
            Assert.That(HasVillageCookingRow(oven, fish), Is.False);
            Assert.That(InventorySystem.GetActions(actor, fish).Any(row => row.Name == "Cook" && !row.IsDisabled), Is.False);
            Assert.False(InventorySystem.PerformAction(actor, fish, "Cook", zone));
            Assert.That(Units("LakePerch"), Is.EqualTo(1));
            Assert.That(Units("RoastedLakePerch"), Is.Zero);
            if (foreignRegistry)
                Assert.False(WorldLocationContext.For(zone).SettlementManager.TryGetExistingSite(zone.ZoneID,
                    SettlementSiteDefinitions.VillageOvenSiteId, out _), "Inspection must leave missing local state missing.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SelectedVillageOvenCannotFallbackOrSpendWhenLosingHeat(bool duringAction)
        {
            var (oven, site) = PlaceVillageCookingOven(RepairStage.TemporarilyPurified);
            var alternate = Station(x: 10, y: 11);
            var raw = Raw(2);
            var quote = VillageCookingRows(oven).Single(candidate => candidate.Via == raw);
            int tick = WorldClock.CurrentTick;
            var observer = new VillageOvenActionObserver { Change = () => site.Stage = RepairStage.Fouled };
            if (duringAction) actor.AddPart(observer);
            else site.Stage = RepairStage.Fouled;

            Assert.False(InventorySystem.PerformAction(actor, quote.Via, quote.Command, zone));
            Assert.That(observer.Calls, Is.EqualTo(duringAction ? 1 : 0));
            Assert.That(site.Stage, Is.EqualTo(RepairStage.Fouled));
            Assert.That(WorldClock.CurrentTick, Is.EqualTo(tick));
            Assert.That(CookingService.StationsBeside(actor, zone), Does.Contain(alternate));
            Assert.That(HasVillageCookingRow(oven, raw), Is.False);
            Assert.That(raw.GetPart<PhysicsPart>().InInventory, Is.SameAs(actor));
            Assert.That(Units("RawMeat"), Is.EqualTo(2));
            Assert.That(Units("CookedMeat"), Is.Zero);
        }

        [Test]
        public void AQuotedOvenCannotUseItsSitePartAfterThatPartMovesToAnotherOven()
        {
            var (oven, site) = PlaceVillageCookingOven(RepairStage.StableRepair);
            var part = oven.GetPart<OvenSitePart>();
            var replacement = factory.CreateEntity("Oven");
            replacement.Properties["SettlementId"] = part.SettlementId;
            replacement.Properties["SettlementSiteId"] = part.SiteId;
            Assert.True(zone.AddEntity(replacement, 10, 11));
            var cell = zone.GetEntityCell(replacement);
            cell.IsVisible = cell.Explored = true;
            var raw = Raw(2);
            var quote = VillageCookingRows(oven).Single(candidate => candidate.Via == raw);
            var observer = new VillageOvenActionObserver { Change = () =>
            {
                Assert.True(oven.RemovePart(part));
                replacement.AddPart(part);
            } };
            actor.AddPart(observer);
            int tick = WorldClock.CurrentTick;

            Assert.False(InventorySystem.PerformAction(actor, quote.Via, quote.Command, zone));
            Assert.That(observer.Calls, Is.EqualTo(1));
            Assert.That(site.Stage, Is.EqualTo(RepairStage.StableRepair));
            Assert.That(replacement.GetPart<OvenSitePart>(), Is.SameAs(part));
            Assert.That(oven.GetPart<OvenSitePart>(), Is.Null);
            Assert.That(HasVillageCookingRow(replacement, raw), Is.True);
            Assert.That(HasVillageCookingRow(oven, raw), Is.False);
            Assert.That(WorldClock.CurrentTick, Is.EqualTo(tick));
            Assert.That(raw.GetPart<PhysicsPart>().InInventory, Is.SameAs(actor));
            Assert.That(Units("RawMeat"), Is.EqualTo(2));
            Assert.That(Units("CookedMeat"), Is.Zero);
        }

        (Entity Oven, RepairableSiteState Site) PlaceVillageCookingOven(RepairStage stage, bool createLocalState = true)
        {
            zone.ZoneID = SettlementSiteDefinitions.StartingVillageZoneId;
            var manager = OverworldZoneManager.CreateDetached(factory, 64, true);
            manager.SetActiveZone(zone);
            SettlementRuntime.ActiveZone = zone;
            Assert.That(WorldLocationContext.For(zone), Is.SameAs(manager));
            const string siteId = SettlementSiteDefinitions.VillageOvenSiteId;
            RepairableSiteState site = null;
            if (createLocalState)
            {
                var (x, y, _) = WorldMap.FromZoneID(zone.ZoneID);
                var village = manager.WorldMap.GetPOI(x, y);
                Assert.That(village?.Type, Is.EqualTo(POIType.Village));
                site = manager.SettlementManager.GetOrCreateSettlement(zone.ZoneID, village).GetSite(siteId);
                Assert.That(site, Is.Not.Null);
                site.Stage = stage;
                if (stage == RepairStage.TemporarilyPurified)
                {
                    site.ResolvedAtTurn = WorldClock.CurrentTick;
                    site.RelapseAtTurn = site.ResolvedAtTurn + WorldClock.DayLengthTicks;
                }
            }

            var oven = factory.CreateEntity("Oven");
            oven.Properties["SettlementId"] = zone.ZoneID;
            oven.Properties["SettlementSiteId"] = siteId;
            oven.AddPart(new OvenSitePart { SettlementId = zone.ZoneID, SiteId = siteId });
            Assert.True(zone.AddEntity(oven, 11, 10));
            var cell = zone.GetEntityCell(oven);
            var here = zone.GetEntityCell(actor);
            cell.IsVisible = cell.Explored = here.IsVisible = here.Explored = true;
            return (oven, site);
        }

        bool HasVillageCookingRow(Entity station, Entity food) => VillageCookingRows(station).Any(row => row.Via == food);

        InventoryAction[] VillageCookingRows(Entity station)
        {
            var cell = zone.GetEntityCell(station);
            var here = zone.GetEntityCell(actor);
            cell.IsVisible = cell.Explored = here.IsVisible = here.Explored = true;
            var target = WorldInteractionSystem.ResolveTarget(cell, actor);
            var rows = WorldInteractionSystem.GatherCellActions(target, cell, actor);
            if (rows.Any(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.Cook))
                rows = WorldInteractionSystem.BuildToolGroupActions(cell, actor, ToolGroups.Cook, target);
            return rows.Where(row => row.Name == "Cook" && !row.IsDisabled && row.Command.StartsWith("CookAt|", StringComparison.Ordinal))
                .ToArray();
        }

        private sealed class VillageOvenActionObserver : Part
        {
            public int Calls;
            public Action Change;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "AfterInventoryAction") return true;
                Calls++;
                Change();
                return true;
            }
        }
    }
}
