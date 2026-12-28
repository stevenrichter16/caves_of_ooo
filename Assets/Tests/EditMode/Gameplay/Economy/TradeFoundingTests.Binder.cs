using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        IEnumerable<Entity> Callers() => world.Parts.OfType<RoadVisitSchedulePart>().Select(s => s.Traveler);

        RoadTravelerPart Caller(string road) => world.Parts.OfType<RoadVisitSchedulePart>()
            .Single(s => s.ID == road).Traveler.GetPart<RoadTravelerPart>();

        int Departure(Entity resident) => world.Parts.OfType<RoadVisitSchedulePart>()
            .Single(s => s.Traveler == resident).NextTick;

        void LeaveVisitor(Zone away)
        {
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
            map.SetActiveZone(away);
            SettlementRuntime.ActiveZone = away;
        }

        static string DescribeVisit(Entity e)
        {
            var p = e.GetPart<RoadTravelerPart>();
            var at = e.SpatialZone?.GetEntityCell(e);
            var trip = e.GetPart<JourneyPart>();
            return $"{p.RoadID} {p.Started}/{p.Returned} {p.Result} bought {p.Bought} " +
                $"{e.SpatialZone?.ZoneID} ({at?.X},{at?.Y}) {trip?.Cursor} {trip?.LastStep.Outcome}";
        }

        [TestCase(64)]
        [TestCase(17)]
        public void AResidentCanBuyAPanelAndLeaveTheNextFreightWindowFree(int seed)
        {
            Open(seed, true, 50, true, renewable: true);
            var person = Caller(TradeFounding.FirstRoad);
            var worker = person.ParentEntity;
            int budget = TradeSystem.GetDrams(worker);
            var seller = person.Host;
            var offered = TradeSystem.GetTraderStock(seller).Where(i => i.BlueprintName == person.Goods).Select(i => i.ID).ToArray();
            Assert.IsNotEmpty(offered);
            var shift = service.NextTick;
            Assert.False(ShadePart.CanopyFromAbove(worker.SpatialZone, worker.SpatialZone.GetEntityCell(worker)));
            // Catch the actual bought lot on the way home before the binder uses it.
            clock.AdvanceClock(Departure(worker));
            while (person.Bought == 0 && clock.TickCount < shift) clock.AdvanceClock(10);
            Assert.AreEqual(VisitResult.Bought, person.Result, DescribeVisit(worker));
            var panel = worker.GetPart<InventoryPart>().Objects.Single(i => i.BlueprintName == person.Goods);
            Assert.Contains(panel.ID, offered);
            Assert.False(TradeSystem.GetTraderStock(seller).Contains(panel));
            Assert.AreEqual(1, person.Bought);
            Assert.Greater(person.Spent, 0);
            Assert.AreEqual(budget - person.Spent, TradeSystem.GetDrams(worker));
            Assert.False(person.Awning.GetPart<RepairablePart>().Repaired);
            clock.AdvanceClock(shift - clock.TickCount);
            Assert.AreEqual(1, person.Returned);
            Assert.IsNull(panel.GetPart<PhysicsPart>().InInventory);
            Assert.False(worker.GetPart<InventoryPart>().Objects.Contains(panel));
            Assert.AreSame(worker, person.Awning.GetPart<RepairablePart>().RepairedBy);
            Assert.True(ShadePart.CanopyFromAbove(worker.SpatialZone, worker.SpatialZone.GetEntityCell(worker)));
            Assert.IsFalse(MessageLog.GetMessages().Any(m => m.Contains("Dessa fits a timber panel")));
            Assert.AreEqual(2, service.Departures, Report());
            Assert.AreEqual(person.Home, worker.SpatialZone.ZoneID);
            Assert.That(RoadReadout.Inspect(player, worker, Meet(worker)), Does.Contain("books"));
            TraderRestockSystem.RestockZone(worker.SpatialZone, clock.TickCount);
            Assert.AreEqual(budget - person.Spent, TradeSystem.GetDrams(worker));
        }

        [Test]
        public void AnOutingThatWouldOverrunThePublishedDepartureMustWait()
        {
            Open(64, true, 50, true, renewable: true);
            var binder = Caller(TradeFounding.FirstRoad);
            var resident = binder.ParentEntity;
            var appointment = world.Parts.OfType<RoadVisitSchedulePart>().Single(s => s.Traveler == resident);
            appointment.NextTick = 17500;
            clock.AdvanceClock(17501);
            Assert.AreEqual(0, binder.Started);
            Assert.False(WorkerCalendarPart.Booked(resident));
            Assert.False(resident.HasPart<JourneyPart>());
            Assert.AreEqual(17500 + appointment.Interval, appointment.NextTick);
            for (int i = 2; i <= 4; i++)
            {
                clock.AdvanceClock(service.NextTick - clock.TickCount);
                Assert.AreEqual(i, service.Departures, Report());
                Assert.AreEqual(0, binder.Started);
            }
        }

        [Test]
        public void ADelayedShopperMustLeaveTheDoorwayFreeForTheNextShift()
        {
            Open(64, true, 50, true, renewable: true);
            var binder = Caller(TradeFounding.FirstRoad);
            var visitor = binder.ParentEntity;
            // Arrange a late departure so the carrier is already back from
            // Gantry when the shopper tries to approach Sill's single counter.
            world.Parts.OfType<RoadVisitSchedulePart>().Single(s => s.Traveler == visitor).NextTick = 16950;
            clock.AdvanceClock(16951);
            Assert.AreEqual(1, binder.Started);
            int cash = TradeSystem.GetDrams(visitor);
            clock.AdvanceClock(21500 - clock.TickCount);
            Assert.AreEqual(VisitResult.TurnedBack, binder.Result, DescribeVisit(visitor));
            Assert.IsEmpty(visitor.GetPart<JourneyPart>().RequiredVisits);
            Assert.True(WorkerCalendarPart.Booked(visitor));
            TestContext.WriteLine(DescribeVisit(visitor) + "\n" + Report());
            Reload();
            binder = Caller(TradeFounding.FirstRoad);
            int opening = service.NextTick;
            clock.AdvanceClock(opening - clock.TickCount);
            Assert.AreEqual(2, service.Departures, Report());
            Assert.AreEqual(opening, service.LastTick);
            // The buyer has to walk home even though no purchase took place.
            Assert.AreEqual(1, binder.Returned, DescribeVisit(binder.ParentEntity));
            Assert.AreEqual(VisitResult.TurnedBack, binder.Result);
            Assert.AreEqual(-1, binder.LastVisit);
            Assert.False(binder.ParentEntity.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == binder.Goods));
            Assert.AreEqual(0, binder.Bought);
            Assert.AreEqual(cash, TradeSystem.GetDrams(binder.ParentEntity));
            Assert.AreEqual(binder.Home, binder.ParentEntity.SpatialZone.ZoneID);
            Assert.False(WorkerCalendarPart.Booked(binder.ParentEntity));
        }

        [Test]
        public void SellToABinderOnTheRoadWithoutSellingThePanelTwice()
        {
            Open(64, true, 50, true, renewable: true);
            var errand = Caller(TradeFounding.FirstRoad);
            var traveler = errand.ParentEntity;
            var away = player.SpatialZone;
            var shelf = traveler.GetPart<InventoryPart>();
            clock.AdvanceClock(Departure(traveler));
            for (int i = 0; i < 35 && traveler.SpatialZone.ZoneID == errand.Home; i++) clock.AdvanceClock(50);
            Assert.AreNotEqual(errand.Home, traveler.SpatialZone.ZoneID, DescribeVisit(traveler));
            Assert.AreNotEqual(errand.Destination, traveler.SpatialZone.ZoneID, DescribeVisit(traveler));
            var at = Meet(traveler);
            Assert.That(RoadReadout.Inspect(player, traveler, at), Does.Contain("Sill").And.Contain("new, unused timber wall panel"));
            var panel = scope.Factory.CreateEntity(errand.Goods);
            var spare = scope.Factory.CreateEntity(errand.Goods);
            var torch = scope.Factory.CreateEntity("Torch");
            var bag = player.GetPart<InventoryPart>();
            Assert.True(bag.AddObject(torch));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, torch));
            var damaged = scope.Factory.CreateEntity(errand.Goods);
            damaged.GetPart<DestructiblePart>().HP--;
            Assert.True(bag.AddObject(damaged));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, damaged));
            var used = scope.Factory.CreateEntity(errand.Goods);
            used.GetPart<PackableFixturePart>().PlacementSerial = 1;
            Assert.True(bag.AddObject(used));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, used));
            Assert.True(bag.AddObject(panel));
            Assert.True(bag.AddObject(spare));
            int purse = TradeSystem.GetDrams(traveler), mine = TradeSystem.GetDrams(player);
            Assert.True(ConversationManager.CanTrade(traveler, player));
            var ask = new BarterDeal(player, traveler);
            Assert.True(ask.SetGive(panel, 1) && ask.SetGive(spare, 1));
            Assert.AreEqual("single_purchase", ask.Refusal());
            Assert.False(Barter.TryDeal(ask, out var why));
            Assert.That(why, Does.Contain("one"));
            Assert.AreEqual(purse, TradeSystem.GetDrams(traveler));
            Assert.AreEqual(mine, TradeSystem.GetDrams(player));
            Assert.True(ask.SetGive(spare, 0) && ask.SetGive(panel, 0));
            Assert.True(TradeSystem.SellToTrader(player, traveler, panel, out var refusal), refusal);
            int left = TradeSystem.GetDrams(traveler);
            Assert.Less(left, purse);
            Assert.AreEqual(mine + purse - left, TradeSystem.GetDrams(player));
            Assert.Contains(panel, shelf.Objects.ToList());
            Assert.That(RoadReadout.Inspect(player, traveler, at), Does.Contain("timber wall panel on the way"));
            Assert.False(ConversationManager.CanTrade(traveler, player));
            Assert.False(TradeSystem.SellToTrader(player, traveler, spare));
            Assert.False(TradeSystem.GetTraderStock(traveler).Contains(panel));
            Assert.False(TradeSystem.BuyFromTrader(player, traveler, panel));
            LeaveVisitor(away);
            string name = traveler.ID;
            int cursor = traveler.GetPart<JourneyPart>().Cursor;
            Reload();
            errand = Caller(TradeFounding.FirstRoad);
            traveler = errand.ParentEntity;
            Assert.AreEqual(name, traveler.ID);
            Assert.AreEqual(cursor, traveler.GetPart<JourneyPart>().Cursor);
            Assert.AreSame(service.Home, errand.Host);
            clock.AdvanceClock(24000 - clock.TickCount);
            Assert.AreEqual(VisitResult.Supplied, errand.Result, DescribeVisit(traveler));
            Assert.AreEqual(1, errand.Returned);
            Assert.AreEqual(0, errand.Spent);
            Assert.AreEqual(left, TradeSystem.GetDrams(traveler));
            Assert.AreSame(traveler, errand.Awning.GetPart<RepairablePart>().RepairedBy);
            Assert.False(traveler.GetPart<InventoryPart>().Objects.Any(i => i.BlueprintName == errand.Goods));
            Reload();
            errand = Caller(TradeFounding.FirstRoad);
            Assert.AreSame(errand.ParentEntity, errand.Awning.GetPart<RepairablePart>().RepairedBy);
            Assert.True(errand.Awning.GetPart<ShadePart>().IntactCanopy());
            Assert.Zero(errand.BidForOne(spare));
            clock.AdvanceClock(16000);
            Assert.AreEqual(1, errand.Started);
            Assert.AreEqual(1, Callers().Distinct().Count());
        }

        [Test]
        public void BinderUsesOnlyHerOwnPanelInSightAndWaitsIfBusy()
        {
            Open(64, true, 50, true, renewable: true);
            var binder = Caller(TradeFounding.FirstRoad);
            var worker = binder.ParentEntity;
            var roof = binder.Awning;
            var zone = worker.SpatialZone;
            Meet(worker);
            var at = zone.GetEntityCell(roof);
            at.Explored = at.IsVisible = true;
            var panel = scope.Factory.CreateEntity(binder.Goods);
            Assert.True(player.GetPart<InventoryPart>().AddObject(panel));
            Assert.True(TradeSystem.SellToTrader(player, worker, panel));
            var fault = roof.GetPart<RepairablePart>();
            Assert.False(fault.TryRepair(worker, zone), "The public command is player-only");
            worker.GetPart<BrainPart>().InConversation = true;
            clock.AdvanceClock(RoadVisitSchedulePart.WorkInterval);
            Assert.False(fault.Repaired);
            Assert.True(worker.GetPart<InventoryPart>().Objects.Contains(panel));
            worker.GetPart<BrainPart>().InConversation = false;
            clock.AdvanceClock(RoadVisitSchedulePart.WorkInterval);
            Assert.True(fault.Repaired);
            Assert.AreSame(worker, fault.RepairedBy);
            Assert.False(worker.GetPart<InventoryPart>().Objects.Contains(panel));
            Assert.True(MessageLog.GetMessages().Any(m => m.Contains("Dessa fits a timber panel")));
            var side = TradePosts.Stances(worker).First(p => LocalPorterPart.ClearStep(worker, zone, zone.GetCell(p.X, p.Y)));
            Assert.True(zone.MoveEntity(worker, side.X, side.Y));
            Assert.Zero(binder.BidForOne(scope.Factory.CreateEntity(binder.Goods)));
        }

        [Test]
        public void BinderPlayerRepairKeepsRainOffAndLetsAWetItemDry()
        {
            Open(64, true, 50, true, renewable: true);
            var binder = Caller(TradeFounding.FirstRoad);
            var roof = binder.Awning;
            var zone = roof.SpatialZone;
            var at = zone.GetEntityCell(roof);
            int rain = RegionalWeather.NextRainWindow(map.WorldSeed, map.WorldMap.GetBiome(14,9), 0);
            Assert.GreaterOrEqual(rain, 0);
            clock.AdvanceClock(rain * RegionalWeather.WindowTicks);
            var spot = TradePosts.Stances(roof).First(s => System.Math.Abs(s.X-at.X) + System.Math.Abs(s.Y-at.Y) == 1
                && LocalPorterPart.ClearStep(player, zone, zone.GetCell(s.X, s.Y)));
            Meet(roof, spot);
            var pack = player.GetPart<InventoryPart>();
            var used = scope.Factory.CreateEntity(binder.Goods);
            used.GetPart<PackableFixturePart>().PlacementSerial++;
            var torch = scope.Factory.CreateEntity("Torch");
            Assert.True(pack.AddObject(used) && pack.AddObject(torch));
            var wet = new WetEffect(.72f);
            Assert.True(torch.ApplyEffect(wet));
            wet.Moisture = .72f;
            string Read() => roof.GetPart<BinderyAwningPart>().DescribeState(new DescribeContext { Owner = roof });
            InventoryAction[] Dry() => WorldInteractionSystem.GatherCellActions(roof, at, player)
                .Where(r => r.Command.StartsWith(FairWeatherDryingPart.AwningPrefix)).ToArray();
            Assert.That(Read(), Does.Contain("spatter"));
            Assert.True(Rendering.FieldOpportunityAppearance.TryGet(zone, roof, out char sag, out _));
            Assert.AreEqual('v', sag);
            at.IsVisible = false;
            Assert.False(Rendering.FieldOpportunityAppearance.TryGet(zone, roof, out _, out _));
            at.IsVisible = true;
            Assert.IsEmpty(Dry());
            var fault = roof.GetPart<RepairablePart>();
            Assert.False(RepairMaterialPart.ReadPayment(scope.Factory, used, RepairRecipeRegistry.Get(fault.RecipeId), out _));
            Assert.False(fault.TryRepair(player, zone));
            var panel = scope.Factory.CreateEntity(binder.Goods);
            Assert.True(pack.AddObject(panel));
            Assert.True(fault.TryRepair(player, zone));
            Assert.AreSame(player, fault.RepairedBy);
            Assert.True(pack.Objects.Contains(used));
            Assert.False(pack.Objects.Contains(panel));
            Assert.That(Read(), Does.Contain("Rain beads"));
            Assert.False(Rendering.FieldOpportunityAppearance.TryGet(zone, roof, out _, out _));
            Assert.True(ShadePart.CanopyFromAbove(zone, at));
            Assert.IsTrue(FairWeatherDryingPart.FromPack(torch, player, zone).Any(q => q.Cell == at));
            var action = Dry().Single();
            Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(roof, action.Command), player, zone).Success);
            Assert.AreEqual(.57f, wet.Moisture, .0001f);
            Assert.Zero(binder.BidForOne(scope.Factory.CreateEntity(binder.Goods)));
            clock.AdvanceClock(Departure(binder.ParentEntity) + 1 - clock.TickCount);
            Assert.Zero(binder.Started, "Already repaired at home");
        }

    }
}
