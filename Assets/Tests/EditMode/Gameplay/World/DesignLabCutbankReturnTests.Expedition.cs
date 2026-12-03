using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class DesignLabCutbankReturnTests
    {
        string spurCropId;
        const string Pad = "SumpsievePad", Cord = "KnotflaxCord", Dressing = "SoddenFieldDressing";

        [Test]
        public void VisitingTheGrowingSpurBedMakesTwoExtraPadsAvailableOnTheReturn()
        {
            byte[] outbound = VisitDryBed();
            Load(WorkTrip(outbound, water: false));
            ToEdge(false);
            var untreated = SpurCrop().GetPart<CropPart>();
            Assert.AreEqual(1, untreated.GrowthStage);
            Assert.AreEqual(3, Water());
            Assert.Zero(Quantity(Pad));
            TestContext.WriteLine($"unwatered return: stage={untreated.GrowthStage}, progress={untreated.TicksInStage}, "
                + $"moisture={untreated.MoistureTicks}, lastRain={untreated.LastNaturalRainWorldTick}, keptWater={Water()}");

            byte[] loadedWorks = WorkTrip(outbound, water: true);
            int elapsedAtWorks = Clock.TickCount;
            MapTo(SoddenDistrictPlan.StopZoneID);
            Assert.AreEqual(SoddenDistrictPlan.StopZoneID, Zone.ZoneID);
            Assert.AreEqual((40, 12), Zone.GetEntityPosition(Actor));
            int mapTravel = Clock.TickCount - elapsedAtWorks;
            RestoreShelterBench();
            int bypassTicks = Clock.TickCount - elapsedAtWorks;
            Assert.Zero(Quantity(Pad));
            Assert.AreEqual(2, Quantity(Cord));
            Assert.Zero(Quantity(Dressing));
            Load(Save());
            Assert.True(Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenDressingBench")
                .GetPart<RepairablePart>().Repaired);
            Assert.True(manager.GetZone(SoddenDistrictPlan.CrossingZoneID).GetReadOnlyEntities().Any(e => e.ID == spurCropId));
            TestContext.WriteLine($"map-direct={mapTravel}ticks to shelter center, {bypassTicks}ticks through repair; bench repaired, "
                + $"spareTimber={Timber()}, carriedCord={Quantity(Cord)}, crossingPads={Quantity(Pad)}");

            Load(loadedWorks);
            MapTo(SoddenDistrictPlan.StopZoneID);
            GatherShelterPads();
            RestoreShelterBench();
            PrepareDressing();
            Assert.AreEqual(1, Quantity(Pad));
            Assert.True(manager.GetZone(SoddenDistrictPlan.CrossingZoneID).GetReadOnlyEntities().Any(e => e.ID == spurCropId));
            TestContext.WriteLine($"informed direct return with fresh shelter bed={Clock.TickCount-elapsedAtWorks}ticks through dressing; "
                + $"one dressing, one local pad left, crossing plant still standing");

            Load(loadedWorks);
            MapTo(SoddenDistrictPlan.CrossingZoneID);
            Assert.AreSame(West, Zone.GetEntityCell(Actor));
            var approach = Zone.GetCell(40, Raining ? 20 : 18);
            Walk(Path(West, approach, Raining, c => c.Y >= 12));
            GatherPads();
            MapTo(SoddenDistrictPlan.StopZoneID);
            RestoreShelterBench();
            int mapStopTicks = Clock.TickCount - elapsedAtWorks;
            Assert.Greater(mapStopTicks, bypassTicks, "Recovering the optional pads takes a detour.");
            TestContext.WriteLine($"map with crop stop: {mapStopTicks}ticks through repair; "
                + $"pads={Quantity(Pad)}, cord={Quantity(Cord)}, water={Water()}");

            Load(loadedWorks);
            ToEdge(false);
            Assert.AreEqual(SoddenDistrictPlan.CrossingZoneID, Zone.ZoneID);
            Assert.AreEqual(2, SpurCrop().GetPart<CropPart>().GrowthStage,
                "The same previously dry plant must mature during the works journey after one watering.");
            Walk(Path(Zone.GetEntityCell(Actor), East, false, c => true));
            int approachTicks = Clock.TickCount - elapsedAtWorks;
            Assert.Less(mapStopTicks, approachTicks,
                "A loaded traveler can use the world map and still stop to gather the prepared crop.");
            TestContext.WriteLine($"from loaded works to east fork by ground: {approachTicks}ticks");
            byte[] loadedFork = Save();
            foreach (bool wet in new[] { false, true })
            {
                Load(loadedFork);
                int earliest = Clock.TickCount / RegionalWeather.WindowTicks + 1;
                int window = Enumerable.Range(earliest, RegionalWeather.CycleWindows * 2).First(i =>
                    RegionalWeather.IsRainWindow(Seed, BiomeType.Sodden, i) == wet
                    && RegionalWeather.IsRainWindow(Seed, BiomeType.Sodden, i + 1) == wet);
                SetDeparture(window * RegionalWeather.WindowTicks);
                byte[] matched = Save();
                int low = ViaHarvest(true);
                Load(matched);
                int bank = ViaHarvest(false);
                Assert.AreEqual(wet, Raining);
                Assert.AreEqual(wet ? 1 : -1, Math.Sign(low - bank));
                TestContext.WriteLine($"via hand gathering: rain={wet}, low={low}ticks, south={bank}ticks, "
                    + $"pads={Quantity(Pad)}, seed={Quantity("SumpsieveSeed")}, timber={Timber()}");
            }

            ToEdge(false);
            RestoreShelterBench();
            PrepareDressing();
            Load(Save());
            Assert.AreEqual(1, Quantity(Dressing));
            Assert.AreEqual(1, Quantity(Cord));
            Assert.AreEqual(1, Quantity(Pad));
            Assert.AreEqual(2, Timber());
            Assert.False(manager.GetZone(SoddenDistrictPlan.CrossingZoneID).GetReadOnlyEntities().Any(e => e.ID == spurCropId));
            TestContext.WriteLine("harvested crossing pad + works cord + 2 drams bought one dressing; one pad and two timbers remain after reload");
        }

        [Test]
        public void ADepletedShelterBedMakesTheCrossingPadsWorthTheExtraStop()
        {
            byte[] outbound = VisitDryBed(spendShelterPads: true);
            byte[] loadedWorks = WorkTrip(outbound, water: true);
            int readyAt = Clock.TickCount;

            MapTo(SoddenDistrictPlan.StopZoneID);
            RestoreShelterBench();
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.GetProperty(Role) == "ripe-sumpsieve"));
            Assert.Zero(Quantity(Pad));
            var bench = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenDressingBench");
            Assert.False(Act(bench, SoddenPreparationPart.PrepareCommand));
            var cord = Pack.Objects.Single(e => e.BlueprintName == Cord);
            Assert.True(Act(cord, "PrepareRecipe|bandage"));
            Pay();
            Load(Save());
            Assert.AreEqual(1, Quantity("KnotflaxBandage"));
            Assert.AreEqual(1, Quantity(Cord));
            Assert.Zero(Quantity(Dressing));
            Assert.AreEqual(2, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(2, Timber());
            int direct = Clock.TickCount - readyAt;

            Load(loadedWorks);
            MapTo(SoddenDistrictPlan.CrossingZoneID);
            Assert.AreSame(West, Zone.GetEntityCell(Actor));
            var stance = Zone.GetCell(40, Raining ? 20 : 18);
            Walk(Path(West, stance, Raining, c => c.Y >= 12));
            GatherPads();
            MapTo(SoddenDistrictPlan.StopZoneID);
            RestoreShelterBench();
            PrepareDressing();
            Load(Save());
            Assert.AreEqual(1, Quantity(Dressing));
            Assert.AreEqual(1, Quantity(Pad));
            Assert.AreEqual(1, Quantity(Cord));
            Assert.AreEqual(2, Timber());
            Assert.Zero(Quantity("KnotflaxBandage"));
            Assert.Zero(TradeSystem.GetDrams(Actor));
            int detour = Clock.TickCount - readyAt;
            Assert.Greater(detour, direct);
            TestContext.WriteLine($"depleted shelter, same two cords and four timber: direct={direct}ticks through bandage, "
                + $"detour={detour}ticks through dressing plus one spare pad; each retains one cord, two timber");
        }

        byte[] VisitDryBed(bool spendShelterPads = false)
        {
            manager = OverworldZoneManager.CreateDetached(Factory, Seed, true);
            Assert.That(manager.Exploration.Version, Is.GreaterThanOrEqualTo(34));
            SetDeparture(Window(false, nextWet: false) * RegionalWeather.WindowTicks);
            // Only the hatchet, fee, starting season and player-only initiative are supplied.
            SetSite(ReferenceGladePlan.ZoneID, ReferenceGladePlan.StartX, ReferenceGladePlan.StartY);
            Carry("Hatchet");
            TradeSystem.SetDrams(Actor, 2);
            Walk(Path(Zone.GetEntityCell(Actor), Zone.GetCell(37, 10), false, c => true));
            var skin = Zone.GetCell(37, 10).Objects.Single(e => e.BlueprintName == "Waterskin");
            Assert.True(InventorySystem.Pickup(Actor, skin, Zone));
            Pay();
            var basin = Zone.GetCell(36, 9).Objects.Single(e => e.BlueprintName == "SpreadDrawPoint");
            int initialVolume = basin.GetPart<LiquidPoolPart>().Volume;
            Assert.True(Act(skin, "FillWaterskin"));
            Pay();
            Assert.AreEqual(initialVolume - 3, basin.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(3, Water());
            if (spendShelterPads)
            {
                MapTo(SoddenDistrictPlan.StopZoneID);
                GatherShelterPads();
                for (int i = 0; i < 2; i++)
                {
                    // Stage two prior ordinary poison exposures. Consume the real harvested
                    // pads through their existing treatment action before setting out east.
                    Assert.True(Actor.ApplyEffect(new PoisonedEffect()));
                    var pad = Pack.Objects.Single(e => e.BlueprintName == Pad);
                    Assert.True(Act(pad, "ApplyTonic"));
                    Assert.False(Actor.HasEffect<PoisonedEffect>());
                    Pay();
                }
                Assert.Zero(Quantity(Pad));
                Assert.AreEqual(1, Quantity("SumpsieveSeed"));
                TestContext.WriteLine("prior shelter visit: harvested and used both local pads on two staged poison exposures; saved seed retained");
            }
            MapTo(SoddenDistrictPlan.CrossingZoneID);
            Assert.AreSame(West, Zone.GetEntityCell(Actor));
            Walk(Path(West, Zone.GetCell(40, 18), false, c => c.Y >= 12));
            var crop = Zone.GetReadOnlyEntities().Single(e => e.GetProperty(Role) == "spur-sumpsieve");
            spurCropId = crop.ID;
            Assert.AreEqual("SumpsieveCrop", crop.BlueprintName);
            CropTime.ReconcileZone(Zone, Clock.TickCount);
            var growth = crop.GetPart<CropPart>();
            Assert.AreEqual(1, growth.GrowthStage);
            Assert.AreEqual(24, growth.TicksPerStage);
            Assert.Zero(growth.MoistureTicks);
            Assert.False(Act(crop, "GatherCrop"), "The return cannot be collected on the first visit.");
            TestContext.WriteLine($"v{manager.Exploration.Version} first saw growing bed={spurCropId} at tick={Clock.TickCount} stage={growth.GrowthStage} moisture={growth.MoistureTicks}");
            return Save();
        }

        byte[] WorkTrip(byte[] outbound, bool water)
        {
            Load(outbound);
            var plant = SpurCrop();
            if (water)
            {
                var selection = WorldInteractionSystem.GatherActions(plant, Actor)
                    .Single(a => a.Command.StartsWith("WaterCrop|", StringComparison.Ordinal));
                Assert.True(Act(plant, selection.Command));
            }
            Pay(); // The comparison traveler waits one round beside the bed.
            Assert.AreEqual(water ? 2 : 3, Water());
            ToEdge(true);
            Assert.AreEqual(SoddenDistrictPlan.WorksZoneID, Zone.ZoneID);
            Walk(Path(Zone.GetEntityCell(Actor), Zone.GetCell(27, 15), false, c => true));
            var frame = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenWorksSalvage");
            frameID = frame.ID;
            Assert.True(Act(frame, "Harvest"));
            Pay();
            Assert.AreEqual(4, Timber());
            Walk(Path(Zone.GetEntityCell(Actor), Zone.GetCell(61, 7), false, c => true));
            var locker = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenWorksLocker");
            var cord = locker.GetPart<ContainerPart>().Contents.First(e => e.BlueprintName == Cord);
            Assert.True(InventorySystem.TakeFromContainer(Actor, locker, cord));
            Pay();
            Assert.AreEqual(2, Quantity(Cord));
            Assert.Zero(Quantity(Pad));
            return Save();
        }

        int ViaHarvest(bool low)
        {
            int start = Clock.TickCount;
            var stance = Zone.GetCell(40, low ? 18 : 20);
            bool Allowed(Cell c) => c.Y >= 12 && (low || !Low(c));
            Walk(Path(East, stance, false, Allowed));
            GatherPads();
            Walk(Path(stance, West, false, Allowed));
            VerifyHaul();
            return Clock.TickCount - start;
        }

        void GatherShelterPads()
        {
            var crop = Zone.GetReadOnlyEntities().Single(e => e.GetProperty(Role) == "ripe-sumpsieve");
            Walk(Path(Zone.GetEntityCell(Actor), Zone.GetCell(46, 10), false, c => true));
            GatherPadsFrom(crop);
        }

        void GatherPads() => GatherPadsFrom(SpurCrop());

        void GatherPadsFrom(Entity crop)
        {
            int pads = Quantity(Pad);
            int seeds = Quantity("SumpsieveSeed");
            Assert.AreEqual(2, crop.GetPart<CropPart>().GrowthStage);
            var at = Zone.GetEntityCell(Actor);
            FieldOfView.Compute(Zone, at.X, at.Y, 8);
            Assert.True(WorldInteractionSystem.GatherActions(crop, Actor).Any(a => a.Command == "GatherCrop"));
            Assert.True(Act(crop, "GatherCrop"));
            Pay();
            Assert.AreEqual(pads + 2, Quantity(Pad));
            Assert.AreEqual(seeds + 1, Quantity("SumpsieveSeed"));
            Assert.False(Zone.GetReadOnlyEntities().Any(e => e.ID == crop.ID));
        }

        void PrepareDressing()
        {
            var bench = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenDressingBench");
            int drams = TradeSystem.GetDrams(Actor);
            Assert.True(Act(bench, SoddenPreparationPart.PrepareCommand));
            Pay();
            Assert.AreEqual(drams - 2, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(1, Quantity(Dressing));
        }

        void ToEdge(bool east)
        {
            var border = Zone.GetCell(east ? Zone.Width - 1 : 0, 12);
            Walk(Path(Zone.GetEntityCell(Actor), border, false, c => true));
            var direction = east ? TransitionDirection.East : TransitionDirection.West;
            Enter(ZoneTransitionSystem.TransitionPlayer(Actor, Zone, direction,
                border.X, border.Y, manager, manager.WorldMap));
        }

        // Ordinary map controls use paid ascent/descent and add a travel tick charge on each map step.
        void MapTo(string destination)
        {
            var origin = WorldMap.FromZoneID(Zone.ZoneID);
            var target = WorldMap.FromZoneID(destination);
            int x = origin.x, y = origin.y;
            Enter(WorldMapTraversal.Ascend(Actor, Zone, manager));
            while (x != target.x || y != target.y)
            {
                int dx = Math.Sign(target.x - x), dy = Math.Sign(target.y - y);
                Assert.True(MovementSystem.TryMoveDetailed(Actor, Zone, dx, dy).Moved);
                Pay();
                x += dx;
                y += dy;
            }
            Enter(WorldMapTraversal.Descend(Actor, Zone, manager));
            Assert.AreEqual(destination, Zone.ZoneID);
        }

        void Enter(ZoneTransitionResult result)
        {
            Assert.True(result.Success, result.ErrorReason);
            Zone = result.NewZone;
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            CropTime.ReconcileZone(Zone, Clock.TickCount);
            Pay();
        }

        void RestoreShelterBench()
        {
            var bench = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "SoddenDressingBench");
            Walk(Path(Zone.GetEntityCell(Actor), Zone.GetCell(34, 7), false, c => true));
            FieldOfView.Compute(Zone, 34, 7, 8);
            Assert.False(bench.GetPart<RepairablePart>().Repaired);
            Assert.True(Act(bench, RepairablePart.RepairCommand));
            Pay();
            Assert.True(bench.GetPart<RepairablePart>().Repaired);
            Assert.AreEqual(2, Timber());
        }

        int Water() => Units(Pack.Objects.Single(e => e.BlueprintName == "Waterskin"));
        Entity SpurCrop() => Zone.GetReadOnlyEntities().Single(e => e.ID == spurCropId);
        int Quantity(string blueprint) => Pack.Objects.Where(e => e.BlueprintName == blueprint)
            .Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);
    }
}
