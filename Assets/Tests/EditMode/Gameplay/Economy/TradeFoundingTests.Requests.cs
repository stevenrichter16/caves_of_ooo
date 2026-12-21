using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        MarketSupplyPart Supply => world.Parts.OfType<MarketSupplyPart>().Single(s => s.Goods == "DriedMeat");
        string SupplyAction(string verb) => InventorySystem.GetActions(player, Supply.Buyer)
            .SingleOrDefault(a => a.Command.StartsWith("MarketRequest|") && a.Command.Contains("|" + verb + "|"))?.Command;
        bool Respond(string command) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(Supply.Buyer, command), player, Supply.Buyer.SpatialZone).Success;

        EstablishedRoad MeetIdlePorter()
        {
            Open(64, networkRounds: 3);
            var food = Line(TradeFounding.RationRoad);
            Assert.AreSame(service.Worker, food.Worker);
            Assert.AreSame(Supply.Buyer, service.Home);
            clock.AdvanceClock(food.NextTick - 1 - clock.TickCount);
            Assert.False(service.Worker.HasPart<JourneyPart>(), Report());
            Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(service.RoadID, out var road));
            Meet(service.Worker, road.Outward[1]);
            var here = player.SpatialZone.GetEntityCell(player);
            here.IsVisible = here.Explored = true;
            Assert.False(CommercialExchange.Beside(player, service.Home));
            return road;
        }

        InventoryAction TradePlacesRow() => WorldInteractionSystem.GatherActions(service.Worker, player)
            .SingleOrDefault(a => !a.IsDisabled && a.Display?.ToLowerInvariant().Contains("trade places") == true);

        bool TradePlaces(InventoryAction row) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(service.Worker, row.Command), player, player.SpatialZone).Success;

        [Test]
        public void SillShopperCanTradePlacesWithAnIdleCarrierAndGetBackOutAfterContinue()
        {
            var post = MeetIdlePorter().Outward[0];
            var before = Money();

            void Exchange()
            {
                var worker = service.Worker;
                var zone = worker.SpatialZone;
                var here = zone.GetEntityCell(player);
                var there = zone.GetEntityCell(worker);
                here.IsVisible = here.Explored = there.IsVisible = there.Explored = true;
                var row = TradePlacesRow();
                Assert.NotNull(row, "An idle carrier needs to let a customer through in both directions.");
                Assert.AreEqual(ActionTime.OneAction, row.Time);
                Assert.True(TradePlaces(row));
                Assert.AreSame(there, zone.GetEntityCell(player));
                Assert.AreSame(here, zone.GetEntityCell(worker));
            }

            Exchange();
            Assert.True(CommercialExchange.Beside(player, service.Home));
            Reload();
            service = Line(TradeFounding.FirstRoad);
            Exchange();
            Assert.AreSame(service.Worker.SpatialZone.GetCell(post.X, post.Y),
                service.Worker.SpatialZone.GetEntityCell(service.Worker));
            Assert.AreEqual(before, Money());

            var outside = map.CachedZones["Overworld.10.10.1"];
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, outside, 2, 2));
            map.SetActiveZone(outside);
            SettlementRuntime.ActiveZone = outside;
            var food = Line(TradeFounding.RationRoad);
            clock.AdvanceClock(food.NextTick - clock.TickCount);
            Assert.AreEqual(1, food.Departures, Report());
        }

        [Test]
        public void SillShopperCannotUseAStaleRowToMoveAnUnseenHeldOrBookedPorter()
        {
            MeetIdlePorter();
            var worker = service.Worker;
            var zone = player.SpatialZone;
            var here = zone.GetEntityCell(player);
            var there = zone.GetEntityCell(worker);
            void Refuse(System.Action change)
            {
                var row = TradePlacesRow();
                Assert.NotNull(row);
                change();
                Assert.False(TradePlaces(row));
                Assert.IsNull(TradePlacesRow());
                Assert.AreSame(here, zone.GetEntityCell(player));
                Assert.AreSame(there, zone.GetEntityCell(worker));
                Assert.False(worker.HasPart<JourneyPart>());
                Assert.False(worker.HasPart<ClearAislePart>());
            }

            Refuse(() => there.IsVisible = false);
            there.IsVisible = true;
            foreach (var person in new[] { player, worker })
            {
                Refuse(() => Assert.True(person.ApplyEffect(new RootedEffect(), null, zone)));
                person.RemoveEffect<RootedEffect>();
            }
            var obstruction = new Entity();
            obstruction.AddPart(new PhysicsPart { Solid = true });
            Refuse(() => Assert.True(zone.AddEntity(obstruction, here.X, here.Y)));
            zone.RemoveEntity(obstruction);
            Refuse(() => Assert.True(BusinessAction.Try(tx => WorkerCalendarPart.TryReserve(worker,
                "next-shift", service.Home.ID, clock.TickCount, clock.TickCount + 50, tx))));
            Assert.True(WorkerCalendarPart.Holds(worker, "next-shift", service.Home.ID));
        }

        [Test]
        public void SillShopperLeavingAnotherWayLetsThePorterWalkBackOnTheirOwnTurn()
        {
            MeetIdlePorter();
            var worker = service.Worker;
            var zone = player.SpatialZone;
            var aisle = zone.GetEntityCell(player);
            var post = zone.GetEntityCell(worker);
            var row = TradePlacesRow();
            Assert.NotNull(row);
            Assert.True(TradePlaces(row));
            clock.AdvanceClock(30);
            Assert.AreSame(aisle, zone.GetEntityCell(worker), "The shopper still occupies the post.");
            Assert.AreSame(post, zone.GetEntityCell(player));
            Assert.NotNull(TradePlacesRow(), "A missed departure cannot strand a shopper.");
            var outside = map.CachedZones["Overworld.10.10.1"];
            Assert.True(zone.TryTransferEntityTo(player, outside, 2, 2));
            map.SetActiveZone(outside);
            SettlementRuntime.ActiveZone = outside;
            clock.LeaveActiveZone(worker);
            Assert.AreSame(aisle, zone.GetEntityCell(worker));
            clock.AdvanceClock(30);
            Assert.AreSame(post, zone.GetEntityCell(worker));
            Assert.False(worker.HasPart<JourneyPart>());
            Assert.False(worker.HasPart<ClearAislePart>());
            Assert.False(WorkerCalendarPart.Booked(worker));
        }

        MarketRequestPart Request()
        {
            Open(64, networkRounds: 3);
            var before = Money();
            var board = Supply.Buyer.GetPart<MarketRequestPart>();
            Assert.NotNull(board);
            clock.AdvanceClock(Supply.NextTick - WorldClock.BandLengthTicks);
            Assert.AreEqual(before, Money());
            Assert.NotNull(board.RequestID, Report());
            Assert.AreEqual(Supply.Price, WorkEscrowPart.Find(Supply.Buyer, board.RequestID).Amount);
            Assert.AreEqual(5, board.Price);
            Assert.IsNull(board.ProviderID);
            return board;
        }

        string ShopOpening(Entity speaker, string conversation)
        {
            var zone = speaker.SpatialZone;
            Assert.AreSame(zone, player.SpatialZone);
            Assert.AreSame(map, WorldLocationContext.For(zone));
            Assert.AreSame(zone, map.CachedZones[zone.ZoneID]);
            var part = speaker.GetPart<ConversationPart>();
            Assert.NotNull(part);
            Assert.AreSame(speaker, part.ParentEntity);
            Assert.AreEqual(conversation, part.ConversationID);
            return FirstHourGuidance.Describe(speaker, player, conversation, "Start", "ordinary greeting");
        }

        [Test]
        public void SillProvisionerQuotesOnlyAnOpenDriedMeatBid()
        {
            var board = Request();
            var keeper = Supply.Buyer;
            Assert.AreEqual(TradeFounding.Sill, keeper.SpatialZone.ZoneID);
            Assert.AreEqual("Provisioner", keeper.BlueprintName);
            Meet(keeper);
            Assert.NotNull(SupplyAction("accept"));
            string open = ShopOpening(keeper, "Shop_Provisioner");
            Assert.That(open, Does.Contain("dried meat").IgnoreCase);
            Assert.That(open, Does.Contain("5 drams").IgnoreCase);
            Assert.IsNull(board.ProviderID, "Asking about the bid must not take it.");

            board.ClosedToNew = true;
            Assert.IsNull(SupplyAction("accept"));
            Assert.NotNull(board.RequestID, "An escrow alone does not mean anyone can sign.");
            Assert.That(ShopOpening(keeper, "Shop_Provisioner"), Does.Not.Contain("5 drams").IgnoreCase);
        }

        [Test]
        public void SillProvisionerRecognizesTheProviderAfterContinueAndStopsOfferingTheFilledBid()
        {
            Request();
            var keeper = Supply.Buyer;
            Meet(keeper);
            Assert.True(player.GetPart<InventoryPart>().AddObject(scope.Factory.CreateEntity("DriedMeat")));
            Assert.True(Respond(SupplyAction("accept")));
            string pending = ShopOpening(keeper, "Shop_Provisioner");
            Assert.True(Respond(SupplyAction("deliver")));
            Reload();
            Meet(Supply.Buyer);
            Assert.AreEqual(keeper.ID, Supply.Buyer.ID);
            var board = Supply.Buyer.GetPart<MarketRequestPart>();
            Assert.AreEqual(player.ID, board.LastProviderID);
            Assert.IsNull(SupplyAction("accept"));
            string received = ShopOpening(Supply.Buyer, "Shop_Provisioner");
            Assert.AreNotEqual(pending, received);
            Assert.That(received, Does.Not.Contain("5 drams").IgnoreCase);
            Assert.That(received, Does.Contain("you").IgnoreCase);

            // Same counter, same goods, but the record now names another supplier.
            board.LastProviderID = Supply.Seller.ID;
            Assert.AreNotEqual(received, ShopOpening(Supply.Buyer, "Shop_Provisioner"));
        }

        [TestCase(TradeFounding.Sill, false)]
        [TestCase(CinderholdCompositionPlan.ZoneID, true)]
        public void SmithNamesTheNextQuenchAndLimitsPickupOnlyAtAStaffedWorkshop(string site, bool staffed)
        {
            Open(64);
            var smith = map.GetZone(site).GetReadOnlyEntities().Single(e => e.BlueprintName == "Weaponsmith");
            Meet(smith);
            MerchantStockService.Reconcile(smith, smith.SpatialZone, clock.TickCount);
            Assert.AreEqual(staffed, smith.GetPart<MerchantPickupPart>()?.Worker != null);
            Assert.AreEqual(WorkshopQuenchStock.Commission, WorkshopQuenchStock.Room(smith));
            string empty = ShopOpening(smith, "Shop_Weaponsmith");

            var lichen = scope.Factory.CreateEntity("FrostLichen");
            lichen.GetPart<StackerPart>().StackCount = WorkshopQuenchStock.Commission;
            Assert.True(player.GetPart<InventoryPart>().AddObject(lichen));
            Assert.True(TradeSystem.SellToTrader(player, smith, lichen, out var reason), reason);
            Assert.Zero(WorkshopQuenchStock.Room(smith));
            string ready = ShopOpening(smith, "Shop_Weaponsmith");
            Assert.That(empty, Does.Contain("fire-moss").IgnoreCase);
            Assert.That(ready, Does.Contain("frost lichen").IgnoreCase);
            Assert.That(ready, Does.Contain("freez").IgnoreCase);
            Assert.AreNotEqual(empty, ready);
            if (staffed)
            {
                Assert.That(ready, Does.Contain("pickup").IgnoreCase);
                Assert.That(ready, Does.Contain("full").IgnoreCase);
                Assert.That(ready, Does.Contain("counter").IgnoreCase);
            }
            else Assert.That(ready, Does.Not.Contain("pickup").IgnoreCase);
        }

        [TestCase(false)] [TestCase(true)]
        public void SupplyRequestReturnsUnusedPrincipalBeforeTheCurerSellsOnTime(bool accepted)
        {
            var board = Request();
            var funds = Money();
            string key = board.RequestID;
            int until = board.Due;
            if (accepted)
            {
                var away = player.SpatialZone;
                Meet(Supply.Buyer);
                Assert.True(Respond(SupplyAction("accept")));
                Assert.AreEqual(player.ID, board.ProviderID);
                Assert.IsNull(SupplyAction("deliver"));
                Assert.True(Supply.Buyer.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
                map.SetActiveZone(away); SettlementRuntime.ActiveZone = away;
            }
            int purse = TradeSystem.GetDrams(Supply.Seller);
            Reload();
            clock.AdvanceClock(until - clock.TickCount);
            Assert.AreEqual(1, Supply.Sold);
            Assert.AreEqual(5 + purse, TradeSystem.GetDrams(Supply.Seller));
            Assert.AreEqual(funds, Money());
            Assert.IsNull(WorkEscrowPart.Find(Supply.Buyer, key));
            Assert.IsNull(Supply.Buyer.GetPart<MarketRequestPart>().RequestID);
        }

        [TestCase(1)] [TestCase(3)]
        public void SupplyRequestPaysOnlyForOneRealServingAfterContinue(int units)
        {
            var board = Request();
            var funds = Money();
            string key = board.RequestID;
            var meat = scope.Factory.CreateEntity("DriedMeat");
            meat.GetPart<StackerPart>().StackCount = units;
            Assert.True(player.GetPart<InventoryPart>().AddObject(meat));
            int supplier = TradeSystem.GetDrams(Supply.Seller);
            int cash = TradeSystem.GetDrams(player);
            int original = CommercialStock.Read(Supply.Buyer, board.Goods).Ordinary;
            Meet(Supply.Buyer);
            var accept = SupplyAction("accept");
            Assert.NotNull(accept);
            StringAssert.Contains("5 drams net", InventorySystem.GetActions(player, Supply.Buyer).Single(a => a.Command == accept).Display);
            Assert.True(Respond(accept));
            Assert.False(Respond(accept));
            Assert.False(BusinessAction.Try(t => Supply.TrySell(clock.TickCount, t)));
            Assert.AreEqual(cash, TradeSystem.GetDrams(player));
            Reload();
            Meet(Supply.Buyer);
            board = Supply.Buyer.GetPart<MarketRequestPart>();
            Assert.AreEqual(player.ID, board.ProviderID);
            var command = SupplyAction("deliver");
            Assert.NotNull(command);
            var item = player.GetPart<InventoryPart>().Objects.Single(i => i.ID == meat.ID);
            item.SetTag("Quest");
            Assert.False(Respond(command));
            Assert.AreEqual(cash, TradeSystem.GetDrams(player));
            Assert.AreEqual(key, board.RequestID);
            item.Tags.Remove("Quest");
            command = SupplyAction("deliver");
            Assert.True(Respond(command));
            Assert.False(Respond(command));
            Assert.AreEqual(cash + 5, TradeSystem.GetDrams(player));
            Assert.AreEqual(units - 1, player.GetPart<InventoryPart>().Objects.Where(i => i.ID == meat.ID).Sum(BarterDeal.Units));
            Assert.AreEqual(original + 1, CommercialStock.Read(Supply.Buyer, board.Goods).Ordinary);
            Assert.AreEqual(player.ID, board.LastProviderID);
            Assert.IsNull(WorkEscrowPart.Find(Supply.Buyer, key));
            Assert.AreEqual(funds, Money());
            Reload();
            clock.AdvanceClock(Supply.NextTick - clock.TickCount);
            Assert.AreEqual(1, Supply.Sold);
            Assert.AreEqual(supplier, TradeSystem.GetDrams(Supply.Seller));
            Assert.AreEqual(cash + 5, TradeSystem.GetDrams(player));
            Assert.AreEqual(funds, Money());
        }
    }
}
