using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
#if UNITY_EDITOR
using CavesOfOoo.Rendering;
using UnityEngine;
#endif

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        GatheringShiftPart RootShift => world.Parts.OfType<GatheringShiftPart>().Single(s => s.Goods == "SootrootPulp");
        GatheringShiftPart PodShift => world.Parts.OfType<GatheringShiftPart>().Single(s => s.Goods == "PitchpodResin");
        LocalSupplyPart InkMaker => service.Away.GetPart<LocalSupplyPart>();
        static CultivatedBedPart Bed(GatheringShiftPart shift) => shift.Source.GetPart<CultivatedBedPart>();
        int HeldByMaker(GatheringShiftPart shift) => shift.Worker.GetPart<InventoryPart>().Objects
            .Where(i => i.BlueprintName == shift.Goods).Sum(BarterDeal.Units);

#if UNITY_EDITOR
        [Test]
        public void InkGardenWorldAndLookUseTheStandingPlantWithoutAdvancingTime()
        {
            Open(64, true, 50, true, renewable: true);
            using var art = new FlatPixelGreyboxCatalog();
            foreach (var shift in new[] { RootShift, PodShift })
            {
                var soil = Meet(shift.Source);
                var zone = soil.ParentZone;
                var crop = Bed(shift).Standing();
                var plant = crop.ParentEntity;
                int stamp = crop.LastGrowthWorldTick;
                var path = shift == RootShift ? FlatPixelOpeningArtCatalog.CellarResourcePath : FlatPixelOpeningArtCatalog.PlotResourcePath;
                var sheet = Resources.Load<Texture2D>(path);
                Assert.NotNull(sheet);
                Assert.True(art.TryResolvePresentation(zone, soil.X, soil.Y, out var drawn));
                Assert.True(drawn.NativeForeground);
                Assert.AreSame(sheet, drawn.ForegroundTile.sprite.texture);
                Assert.True(art.TryGetPresentationSubjectSprite(zone, plant, soil.X, soil.Y, out var portrait, out _));
                Assert.AreSame(drawn.ForegroundTile.sprite, portrait);
                soil.IsVisible = false;
                Assert.True(art.TryResolvePresentation(zone, soil.X, soil.Y, out var memory));
                Assert.AreNotSame(sheet, memory.ForegroundTile?.sprite?.texture);
                if (art.TryGetPresentationSubjectSprite(zone, plant, soil.X, soil.Y, out var hidden, out _))
                    Assert.AreNotSame(sheet, hidden.texture);
                Assert.AreEqual(stamp, crop.LastGrowthWorldTick);
                Assert.AreEqual(2, crop.GrowthStage);
            }
        }
#endif

        void AtBed(GatheringShiftPart shift)
        {
            clock.AdvanceClock(shift.NextTick - clock.TickCount);
            for (int i = 0; i < 180 && shift.Worker.GetPart<JourneyPart>()?.PendingVisit < 0; i++)
            {
                Assert.Zero(HeldByMaker(shift));
                clock.AdvanceClock(10);
            }
            Assert.True(shift.Worker.GetPart<JourneyPart>()?.PendingVisit >= 0);
            Assert.True(Bed(shift).CanReach(shift.Worker));
            Assert.Zero(HeldByMaker(shift));
        }

        [Test]
        public void InkGardenScribeReturnsFromASeatBeforeAcceptingTheWaitingLoad()
        {
            Open(64, true, 50, true, renewable: true);
            var merchant = service.Away;
            var zone = merchant.SpatialZone;
            var home = zone.GetEntityCell(merchant);
            var brain = merchant.GetPart<BrainPart>();
            brain.CurrentZone = zone;
            brain.Rng = new System.Random(42);
            brain.Stay(home.X, home.Y);
            Assert.True(merchant.HasTag("AllowIdleBehavior"));
            var funds = Money();
            var trip = service.Worker.GetPart<JourneyPart>();
            var stop = trip.Steps[service.Worker.GetPart<FreightStopsPart>().Counter];
            var seat = TradePosts.Stances(merchant).First(p =>
                (System.Math.Abs(p.X - stop.X) > 1 || System.Math.Abs(p.Y - stop.Y) > 1)
                && LocalPorterPart.ClearStep(merchant, zone, zone.GetCell(p.X, p.Y)));
            var chair = scope.Factory.CreateEntity("Chair");
            Assert.True(zone.AddEntity(chair, seat.X, seat.Y));
            Assert.True(zone.MoveEntity(merchant, seat.X, seat.Y));
            chair.GetPart<ChairPart>().Occupied = true;
            merchant.ApplyEffect(new SittingEffect(chair));
            Assert.True(merchant.HasEffect<SittingEffect>());
            clock.AdvanceClock(RenewalDay / 2);
            var duty = service.Worker.GetPart<FreightStopsPart>();
            var order = duty.Outward;
            Assert.AreEqual(duty.Counter, trip.PendingVisit);
            Assert.AreEqual(CommercialPhase.InTransit, order.Phase);
            Assert.False(CommercialExchange.Beside(merchant, service.Worker));

            // A merchant may stand and walk home. The porter cannot complete
            // a remote handoff, and the chair must be released normally.
            void Turn() => merchant.FireEventAndRelease(GameEvent.New("TakeTurn"));
            Turn();
            Assert.False(merchant.HasEffect<SittingEffect>());
            Assert.False(chair.GetPart<ChairPart>().Occupied);
            Assert.AreEqual(CommercialPhase.InTransit, order.Phase);
            Turn();
            Assert.AreSame(home, zone.GetEntityCell(merchant));
            for (int i = 0; i < 200; i++) Turn();
            Assert.AreSame(home, zone.GetEntityCell(merchant));
            Assert.False(merchant.HasEffect<SittingEffect>());
            clock.AdvanceClock(RenewalDay / 2);
            Assert.AreEqual(CommercialPhase.Accepted, order.Phase);
            Assert.AreEqual(1, InkMaker.BatchesMade);
            Assert.AreEqual(funds, Money());
            service.Paused = true;
            world.Parts.OfType<CounterSchedulePart>().Single(s => s.Merchant == merchant).Paused = true;
            Assert.False(TradePosts.OnDuty(merchant));
        }

        [Test]
        public void InkGardenTwoWalksAndOneSharedSeedSurviveContinue()
        {
            Open(64, true, 50, true, renewable: true);
            var funds = Money();
            Assert.AreSame(InkMaker.Worker, RootShift.Worker);
            Assert.AreSame(InkMaker.Worker, PodShift.Worker);
            Assert.AreNotSame(RootShift.Source, PodShift.Source);
            Assert.IsEmpty(InkMaker.Worker.GetPart<InventoryPart>().Objects);
            var original = Bed(RootShift).Standing().ParentEntity.ID;
            AtBed(RootShift);
            Reload();
            Assert.AreEqual(original, Bed(RootShift).Standing().ParentEntity.ID);
            Assert.True(Bed(RootShift).CanReach(RootShift.Worker));
            clock.AdvanceClock(10);
            Assert.AreEqual(2, HeldByMaker(RootShift));
            Assert.AreNotEqual(original, Bed(RootShift).Standing().ParentEntity.ID);
            Assert.Zero(Bed(RootShift).Standing().GrowthStage);
            Assert.Zero(HeldByMaker(PodShift));
            AtBed(PodShift);
            Assert.AreEqual(2, HeldByMaker(RootShift));
            clock.AdvanceClock(10);
            Assert.AreEqual(2, HeldByMaker(PodShift));
            Assert.Zero(InkMaker.BatchesMade);
            Reload();
            clock.AdvanceClock(RenewalDay - clock.TickCount);
            Assert.False(InkMaker.Worker.HasPart<JourneyPart>());
            Assert.AreSame(InkMaker.Worker.SpatialZone.GetEntityCell(InkMaker.Station),
                InkMaker.Worker.SpatialZone.GetEntityCell(InkMaker.Worker));
            Assert.AreEqual(1, InkMaker.BatchesMade);
            Assert.Zero(HeldByMaker(RootShift));
            Assert.AreEqual(1, HeldByMaker(PodShift));
            Assert.Zero(PodShift.Crop.Room(PodShift.Limit));
            clock.AdvanceClock(2 * RenewalDay);
            Assert.AreEqual(2, InkMaker.BatchesMade);
            Assert.AreEqual(4, RootShift.Crop.Gathered);
            Assert.AreEqual(2, PodShift.Crop.Gathered);
            Assert.Zero(HeldByMaker(PodShift));
            Assert.AreEqual(funds, Money());
        }

        [Test]
        public void InkGardenRollbackReturnsTheOriginalRipePlant()
        {
            Open(64, true, 50, true, renewable: true);
            AtBed(RootShift);
            var bed = Bed(RootShift);
            var plant = bed.Standing();
            var products = new[] { scope.Factory.CreateEntity(bed.Produce), scope.Factory.CreateEntity(bed.Produce) };
            bool staged = false;
            Assert.False(BusinessAction.Try(tx =>
            {
                staged = bed.StageHarvest(RootShift.Worker, products, tx);
                tx.BeforeCommit(() => false);
                return staged;
            }));
            Assert.True(staged);
            Assert.AreSame(plant, bed.Standing());
            Assert.AreEqual(2, plant.GrowthStage);
            Assert.Zero(HeldByMaker(RootShift));
            Assert.Zero(RootShift.Crop.Gathered);
            clock.AdvanceClock(10);
            Assert.AreEqual(2, HeldByMaker(RootShift));
        }

        [Test]
        public void InkGardenReplantGestureRequiresTheCurrentVisibleVisit()
        {
            Open(64, true, 50, true, renewable: true);
            var shift = RootShift;
            AtBed(shift);
            var soil = Meet(shift.Source);
            var zone = soil.ParentZone;
            var maker = zone.GetEntityCell(shift.Worker);
            maker.IsVisible = maker.Explored = true;
            var previous = EntityVisualHooks.ToolCallback;
            int replants = 0;
            try
            {
                EntityVisualHooks.ToolCallback = (worker, place, target, gesture, material) =>
                {
                    if (worker == shift.Worker && place == zone && target == soil && gesture == ToolGesture.Till
                        && material == shift.Goods) replants++;
                };
                clock.AdvanceClock(10);
                Assert.AreEqual(1, replants);
                Assert.Zero(Bed(shift).Standing().GrowthStage);
                Assert.AreEqual(2, HeldByMaker(shift));
                clock.AdvanceClock(1000);
                Assert.False(shift.Worker.HasPart<GatheringVisitPart>());
                EntityVisualHooks.EmitTool(shift.Worker, zone, soil, ToolGesture.Till, shift.Goods);
                Assert.AreEqual(1, replants);
            }
            finally { EntityVisualHooks.ToolCallback = previous; }
        }

        [Test]
        public void InkGardenOnlyACommittedVisibleBatchSignalsBottling()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(RenewalDay - 10);
            var bench = Meet(InkMaker.Station);
            int bottles = 0;
            var previous = EntityVisualHooks.ToolCallback;
            int Announcements() => MessageLog.GetMessages().Count(m => m.Contains("bottles a vial of ink"));
            int messages = Announcements();
            try
            {
                EntityVisualHooks.ToolCallback = (actor, zone, cell, gesture, material) =>
                {
                    if (actor == InkMaker.Worker && cell == bench && gesture == ToolGesture.BottleInk) bottles++;
                };
                bool staged = false;
                Assert.False(BusinessAction.Try(tx =>
                {
                    staged = InkMaker.TryProduce(scope.Factory, clock.TickCount, tx);
                    tx.BeforeCommit(() => false);
                    return staged;
                }));
                Assert.True(staged);
                Assert.Zero(InkMaker.BatchesMade);
                Assert.AreEqual(2, HeldByMaker(RootShift));
                Assert.AreEqual(2, HeldByMaker(PodShift));
                Assert.Zero(bottles);
                Assert.AreEqual(messages, Announcements());
                Assert.True(BusinessAction.Try(tx => InkMaker.TryProduce(scope.Factory, clock.TickCount, tx)));
                Assert.AreEqual(1, bottles);
                Assert.AreEqual(messages + 1, Announcements());
                Assert.Zero(HeldByMaker(RootShift));
                Assert.AreEqual(1, HeldByMaker(PodShift));
            }
            finally { EntityVisualHooks.ToolCallback = previous; }
        }

        [Test]
        public void InkGardenDryBedsStayDryUntilWaterReturns()
        {
            Open(64, true, 50, true, renewable: true);
            var well = world.GetPart<GardenIrrigationPart>().Source.GetPart<WellPart>();
            well.Stock = 1;
            clock.AdvanceClock(5 * RenewalDay);
            Assert.Zero(well.Stock);
            Assert.AreEqual(1, InkMaker.BatchesMade);
            Assert.AreEqual(2, RootShift.Crop.Gathered);
            Assert.AreEqual(2, PodShift.Crop.Gathered);
            Assert.Zero(Bed(RootShift).Standing().MoistureTicks);
            Assert.AreEqual(1, Bed(RootShift).Standing().GrowthStage);
            Assert.Zero(Bed(PodShift).Standing().GrowthStage);
            Reload();
            well = world.GetPart<GardenIrrigationPart>().Source.GetPart<WellPart>();
            Assert.Zero(well.Stock);
            well.Stock = -1;
            clock.AdvanceClock(5 * RenewalDay);
            Assert.Greater(InkMaker.BatchesMade, 1);
            Assert.AreEqual(2 * InkMaker.BatchesMade + HeldByMaker(RootShift), RootShift.Crop.Gathered);
            Assert.AreEqual(InkMaker.BatchesMade + HeldByMaker(PodShift), PodShift.Crop.Gathered);
        }

        [Test]
        public void InkGardenPlayerCanTakeTheHarvestAndSowTheSavedSeed()
        {
            Open(64, true, 50, true, renewable: true);
            var oldCrop = CropSystem.Factory;
            var oldSeed = SeedPart.Factory;
            var away = player.SpatialZone;
            try
            {
                CropSystem.Factory = SeedPart.Factory = scope.Factory;
                var bed = Bed(RootShift);
                var zone = RootShift.Source.SpatialZone;
                var spot = zone.GetEntityCell(RootShift.Source);
                Assert.True(away.TryTransferEntityTo(player, zone, spot.X, spot.Y));
                map.SetActiveZone(zone);
                SettlementRuntime.ActiveZone = zone;
                spot.IsVisible = spot.Explored = true;
                Assert.True(InventorySystem.PerformAction(player, bed.Standing().ParentEntity, "GatherCrop", zone));
                var pack = player.GetPart<InventoryPart>();
                var seed = pack.Objects.Single(i => i.BlueprintName == bed.Seed);
                Assert.AreEqual(2, pack.Objects.Where(i => i.BlueprintName == bed.Produce).Sum(BarterDeal.Units));
                clock.AdvanceClock(2 * RenewalDay);
                Assert.IsNull(bed.Standing());
                Assert.Zero(RootShift.Crop.Gathered);
                Assert.Zero(InkMaker.BatchesMade);
                Assert.True(InventorySystem.PerformAction(player, seed, "PlantSeed", zone));
                Assert.False(pack.Objects.Contains(seed));
                Assert.True(zone.TryTransferEntityTo(player, away, 2, 2));
                map.SetActiveZone(away);
                SettlementRuntime.ActiveZone = away;
                clock.AdvanceClock(4 * RenewalDay);
                Assert.Greater(InkMaker.BatchesMade, 0);
                Assert.AreEqual(2, pack.Objects.Where(i => i.BlueprintName == bed.Produce).Sum(BarterDeal.Units));
            }
            finally { CropSystem.Factory = oldCrop; SeedPart.Factory = oldSeed; }
        }

        [TestCase(17)]
        [TestCase(729490642)]
        public void InkGardenHeadOnWalkersSeparateAndKeepTrading(int seed)
        {
            Open(seed, true, 50, true, renewable: true);
            var funds = Money();
            clock.AdvanceClock(12 * RenewalDay - 1);
            Assert.AreEqual(6, InkMaker.BatchesMade);
            Assert.AreEqual(6, service.Departures);
            Assert.AreEqual(14, RootShift.Crop.Gathered);
            Assert.AreEqual(8, PodShift.Crop.Gathered);
            Assert.AreEqual(funds, Money());
        }

        [Test]
        public void InkGardenWithoutTheRoadHasPlantsAndNoPhantomWorker()
        {
            Open(1729, false, 50, true, renewable: true);
            var zone = world.GetPart<GardenIrrigationPart>().Source.SpatialZone;
            var beds = zone.GetReadOnlyEntitiesWithPart<CultivatedBedPart>().ToList();
            Assert.AreEqual(2, beds.Count);
            clock.AdvanceClock(4 * RenewalDay);
            foreach (var soil in beds)
            {
                Assert.False(soil.HasPart<LocalYieldPart>());
                Assert.AreEqual(2, soil.GetPart<CultivatedBedPart>().Standing().GrowthStage);
            }
        }
    }
}
