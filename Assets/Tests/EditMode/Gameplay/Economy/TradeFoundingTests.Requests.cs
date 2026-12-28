using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        MarketSupplyPart Supply => world.Parts.OfType<MarketSupplyPart>().Single(s => s.Goods == "DriedMeat");
        string SupplyAction(string verb) => InventorySystem.GetActions(player, Supply.Buyer)
            .SingleOrDefault(a => a.Command.StartsWith("MarketRequest|") && a.Command.Contains("|" + verb + "|"))?.Command;
        bool Respond(string command) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(Supply.Buyer, command), player, Supply.Buyer.SpatialZone).Success;

        [TestCase(false), TestCase(true)]
        public void SillMeatSaleShowsTheChangeAtThePenWithoutSigningForWork(bool partialStack)
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            var keeper = Supply.Buyer;
            Meet(keeper);
            var board = keeper.GetPart<MarketRequestPart>();
            string request = board.RequestID, rabbit = Herd.YoungID;
            Assert.NotNull(request);
            int before = CommercialStock.Read(keeper, board.Goods).Uncommitted;
            Assert.AreEqual(Supply.Target - 1, before);
            var meat = scope.Factory.CreateEntity("DriedMeat");
            meat.GetPart<StackerPart>().StackCount = partialStack ? 2 : 1;
            Assert.True(player.GetPart<InventoryPart>().AddObject(meat));
            using (MerchantStockService.BeginView(keeper))
            {
                if (partialStack)
                {
                    var deal = new BarterDeal(player, keeper);
                    Assert.True(deal.SetGive(meat, 1));
                    Assert.True(Barter.TryDeal(deal, out var reason), reason);
                    Assert.AreEqual(1, BarterDeal.Units(meat));
                }
                else Assert.True(TradeSystem.SellToTrader(player, keeper, meat, out var error), error);
                Assert.False(MerchantStockService.CounterAvailable(keeper));
                StringAssert.Contains("third rabbit", MessageLog.GetLast());
            }
            Assert.AreEqual(before + 1, CommercialStock.Read(keeper, board.Goods).Uncommitted);
            string receipt = MarketReceipts.Read(player).First();
            StringAssert.Contains("You sell", receipt);
            StringAssert.Contains("third rabbit", receipt);
            Assert.AreEqual(request, board.RequestID);
            Assert.IsNull(board.ProviderID);
            Assert.IsNull(board.LastProviderID);
            Assert.Zero(Supply.Sold);
            clock.AdvanceClock(20);
            Assert.Zero(Herd.Culled);
            Assert.AreEqual(rabbit, Herd.YoungID);
            Reload();
            Assert.AreEqual(receipt, MarketReceipts.Read(player).First());
        }

        [TestCase("signed"), TestCase("culled"), TestCase("short"), TestCase("full"), TestCase("failed")]
        public void SillMeatSaleOnlyCreditsAChangeItMade(string situation)
        {
            Open(64, true, 50, true, renewable: true);
            AtRabbitGate();
            if (situation == "culled") clock.AdvanceClock(10);
            var keeper = Supply.Buyer;
            Meet(keeper);
            var board = keeper.GetPart<MarketRequestPart>();
            if (situation == "short") Supply.Target++;
            if (situation == "full") Supply.Target--;
            if (situation == "failed") TradeSystem.SetDrams(keeper, 0);
            if (situation == "signed") Assert.True(Respond(SupplyAction("accept")));
            var meat = scope.Factory.CreateEntity("DriedMeat");
            Assert.True(player.GetPart<InventoryPart>().AddObject(meat));
            Assert.AreEqual(situation != "failed", TradeSystem.SellToTrader(player, keeper, meat));
            var receipts = MarketReceipts.Read(player);
            if (situation == "failed")
            {
                Assert.IsEmpty(receipts);
                StringAssert.DoesNotContain("third rabbit", MessageLog.GetLast());
                return;
            }
            StringAssert.DoesNotContain("third rabbit", receipts.First());
            Assert.AreEqual(situation == "signed", receipts.First().Contains("Use Deliver"));
            if (situation == "signed")
            {
                Assert.AreEqual(player.ID, board.ProviderID);
                Assert.AreEqual(-1, board.Filled);
                Assert.AreEqual(board.Price, WorkEscrowPart.Find(keeper, board.RequestID).Amount);
            }
        }

        [TestCase("gate"), TestCase("cull"), TestCase("broken"), TestCase("two"), TestCase("kit")]
        public void SillMeatCounterOffersOnlyTheDifferenceOneServingCanStillMake(string situation)
        {
            Open(64, true, 50, true, renewable: true);
            Supply.Price = 8;
            AtRabbitGate();
            if (situation == "cull") clock.AdvanceClock(10);
            if (situation == "broken") Assert.True(Curer.Rack.ApplyEffect(new BrokenEffect()));
            if (situation == "two") Supply.Target++;
            if (situation == "kit") Herd.YoungID = null;
            Meet(Supply.Buyer);
            var board = Supply.Buyer.GetPart<MarketRequestPart>();
            string Greeting() => board.DriedMeatGreeting(player, player.SpatialZone);
            string open = Greeting();
            StringAssert.Contains("8 drams", open);
            StringAssert.Contains("Dark", open);
            Assert.AreEqual(situation == "gate", open.Contains("rabbit"), open);
            Assert.True(Respond(SupplyAction("accept")));
            string signed = Greeting();
            StringAssert.Contains("name", signed);
            Assert.AreEqual(situation == "gate", signed.Contains("rabbit"), signed);
            Assert.AreEqual(-1, board.Filled);
            Assert.AreEqual(0, Supply.Sold);
            if (situation == "gate")
            {
                Assert.True(player.GetPart<InventoryPart>().AddObject(scope.Factory.CreateEntity("DriedMeat")));
                Assert.True(Respond(SupplyAction("deliver")));
                StringAssert.Contains("paid", Greeting());
                // The offer named the rabbit as the reason. The receipt has to
                // say whether it worked, and the pen has to agree.
                StringAssert.Contains("third rabbit stays", Greeting());
                clock.AdvanceClock(20);
                Assert.AreEqual(0, Herd.Culled);
                Assert.AreEqual(3, Rabbits.Stock().Count());
            }
        }

        // Docs/SYSTEMIC-DEPTH.md §S18: the town's makers are people, so losing one is news at the counter.
        [Test] public void SillKeeperSaysWhenTheirMakersAreGone()
        {
            Open(64, true, 50, true, renewable: true);
            var keeper = Supply.Buyer;
            var press = keeper.GetPart<LocalSupplyPart>();
            Meet(keeper);
            string Ask(string node) => MerchantStockService.ShopReply(keeper, player, player.SpatialZone, "Shop_Provisioner", node);
            string meat = Ask("Start"), oil = Ask("LampOil");
            Assert.NotNull(meat); Assert.NotNull(oil);
            StringAssert.DoesNotContain("lost", meat); StringAssert.DoesNotContain("lost", oil);

            CombatSystem.HandleDeath(press.Worker, null, press.Worker.SpatialZone);
            StringAssert.Contains("lost our strainer", Ask("LampOil"));
            Assert.AreEqual(meat, Ask("Start"), "the curer is still at work");

            CombatSystem.HandleDeath(Supply.Seller, null, Supply.Seller.SpatialZone);
            int held = CommercialStock.Read(keeper, "DriedMeat").Uncommitted;
            StringAssert.Contains("lost the curer", Ask("Start"));
            Assert.AreEqual(held, CommercialStock.Read(keeper, "DriedMeat").Uncommitted, "asking changes nothing");
        }

        [Test] public void AMeatRequestSaysTheCurerIsGoneOnlyWhenTheyAre()
        {
            Open(64, true, 50, true, renewable: true);
            Supply.Price = 8;
            AtRabbitGate(); Meet(Supply.Buyer);
            var board = Supply.Buyer.GetPart<MarketRequestPart>();
            string Offer() => board.DriedMeatGreeting(player, player.SpatialZone);
            StringAssert.Contains("8 drams", Offer()); StringAssert.DoesNotContain("lost", Offer());
            CombatSystem.HandleDeath(Supply.Seller, null, Supply.Seller.SpatialZone);
            StringAssert.Contains("lost the curer", Offer()); StringAssert.Contains("8 drams", Offer());
            StringAssert.DoesNotContain("rabbit", Offer());
        }

        [TestCase(0, "covers tonight"), TestCase(-1, "One short"), TestCase(-2, null)]
        public void SillKeeperReadsTheDuskShelfBothWays(int difference, string line)
        {
            Open(64, true, 50, true, renewable: true);
            Supply.Price = 8;
            var counter = Supply.Buyer.GetPart<MarketRequestPart>();
            clock.AdvanceClock(counter.ReviewAt(Supply) - 10 - clock.TickCount);
            Assert.AreEqual(DayBand.Dusk, WorldClock.GetBand(clock.TickCount));
            string Why() => $"now {clock.TickCount}, shift {RabbitShift.NextTick}, sale {Supply.NextTick}, ripe {RabbitShift.Crop.RipeAt}, needs {RabbitShift.NeedsInput()}, "
                + $"trip {Curer.Worker.HasPart<JourneyPart>()}, held {CommercialStock.Read(Supply.Buyer, "DriedMeat").Uncommitted}/{Supply.Target}, request {counter.RequestID}, station {LocalLabor.AtStation(Curer.Worker, RabbitShift.Workplace)}";
            Meet(Supply.Buyer);
            Supply.Target = CommercialStock.Read(Supply.Buyer, "DriedMeat").Uncommitted - difference;
            Assert.Greater(Supply.Target, 0);
            string read = counter.EveningCount(Supply.Target + difference);
            if (line == null) Assert.IsNull(read);
            else { Assert.NotNull(read, Why()); StringAssert.Contains(line, read); }
            if (difference == 0)
            {
                Herd.YoungID = null;
                Assert.IsNull(counter.EveningCount(Supply.Target),
                    "with no grown rabbit in question the shelf has nothing to say about one");
            }
        }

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

        string AskAboutOil(Entity keeper)
        {
            Meet(keeper);
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Conversations/Shopkeepers.json")));
            try
            {
                Assert.True(ConversationManager.StartConversation(keeper, player));
                Assert.AreEqual("Shop_Provisioner", ConversationManager.CurrentConversation.ID);
                Assert.That(ConversationManager.CurrentText, Does.Contain("dried meat").IgnoreCase);
                Assert.AreEqual("What sells best?", ConversationManager.VisibleChoices[0].Text);
                Assert.True(ConversationManager.SelectChoice(0));
                Assert.That(ConversationManager.CurrentText, Does.Contain("torches"));
                Assert.True(ConversationManager.SelectChoice(0));
                int ask = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text.Contains("lamp oil"));
                Assert.GreaterOrEqual(ask, 0, "Ask the provisioner about lamp oil at the counter.");
                Assert.True(ConversationManager.SelectChoice(ask));
                var answer = ConversationManager.CurrentText;
                Assert.That(ConversationManager.VisibleChoices.Select(c => c.Text), Contains.Item("[Let's trade.]"));
                Assert.That(answer, Does.Contain("Quillhold").And.Contain("east").And.Contain("north"));
                Assert.That(answer, Does.Contain("copy lamps").And.Contain("three measures"));
                Assert.LessOrEqual(answer.Length, 320);
                return answer;
            }
            finally
            {
                ConversationManager.EndConversation();
                ConversationLoader.Reset();
            }
        }

        [Test]
        public void SillProvisionerCanExplainWhereSupperComesFromWithoutPromisingToSpareARabbit()
        {
            Open(64, true, 50, true, renewable: true);
            var keeper = Supply.Buyer;
            Meet(keeper);
            var board = keeper.GetPart<MarketRequestPart>();
            string request = board.RequestID;
            int stock = CommercialStock.Read(keeper, board.Goods).Uncommitted;
            string Advice() => FirstHourGuidance.Describe(keeper, player, "Shop_Provisioner", "Advice", "usual goods");
            string line = Advice();
            Assert.That(line, Does.Contain("torches").And.Contain("sell").And.Contain("rabbit pen")
                .And.Not.Contain("third").And.Not.Contain("tonight"));
            Assert.AreEqual(request, board.RequestID);
            Assert.AreEqual(stock, CommercialStock.Read(keeper, board.Goods).Uncommitted);
            Assert.True(Curer.Rack.ApplyEffect(new BrokenEffect()));
            Assert.AreEqual("usual goods", Advice());
        }

        [Test]
        public void SillProvisionerCountsRetailOilEvenBelowTheExportFloorAndSetsFreightAside()
        {
            Open(64, true, 50, true, renewable: true);
            var keeper = service.Home;
            var pack = keeper.GetPart<InventoryPart>();
            Entity[] ForSale() => TradeSystem.GetTraderStock(keeper).Where(e => e.BlueprintName == "LampOil").ToArray();
            int opening = ForSale().Sum(BarterDeal.Units);
            Assert.GreaterOrEqual(opening, 3);
            Assert.That(AskAboutOil(keeper), Does.Contain(opening + " bottles"));
            Assert.AreEqual(opening, ForSale().Sum(BarterDeal.Units));
            foreach (var lot in ForSale()) Assert.True(pack.RemoveObject(lot));
            var freight = scope.Factory.CreateEntity("LampOil");
            var retail = scope.Factory.CreateEntity("LampOil");
            Assert.True(pack.AddObject(freight));
            keeper.AddPart(new LocalExportPart { Goods = "LampOil", Lot = freight, Purpose = "freight" });
            Assert.True(pack.AddRetrievedObject(retail));
            Assert.Zero(CommercialStock.Read(keeper, "LampOil").Available);
            CollectionAssert.AreEqual(new[] { retail }, ForSale());
            Assert.That(AskAboutOil(keeper), Does.Contain("one bottle").IgnoreCase);
            Assert.True(pack.RemoveObject(retail));
            Assert.IsEmpty(ForSale());
            Assert.That(AskAboutOil(keeper), Does.Contain("none").IgnoreCase.And.Contain("freight").IgnoreCase);
            CollectionAssert.Contains(pack.Objects, freight);
        }

        [Test]
        public void SillProvisionerOnlyNamesTheReedfrogHoursForTheLinkedPress()
        {
            Open(64, true, 50, true, renewable: true);
            var keeper = service.Home;
            Assert.Zero(keeper.GetPart<LocalSupplyPart>().BatchesMade);
            Assert.That(AskAboutOil(keeper), Does.Contain("reedfrog").And.Contain("Dusk").And.Contain("end of Dark"));
            OilShift.Workplace = null;
            Assert.That(AskAboutOil(keeper), Does.Not.Contain("Dusk").And.Not.Contain("Dark"));
        }

        [Test]
        public void SillProvisionerWithAnUnstaffedPenStillKnowsTheCopyLamps()
        {
            Open(6, false, 50, true, renewable: true);
            var keeper = map.GetZone(TradeFounding.Sill).GetEntitiesWithTag("Creature")
                .Single(e => e.BlueprintName == "Provisioner");
            Assert.That(AskAboutOil(keeper), Does.Not.Contain("Dusk").And.Not.Contain("Dark").And.Not.Contain("strainer"));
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

        [Test]
        public void SmithShowsTheFinishedSwordBeforeTheCustomerBrowsesAndStopsAfterSale()
        {
            Open(64);
            var zone = map.GetZone(CinderholdCompositionPlan.ZoneID);
            var smith = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Weaponsmith");
            Meet(smith);
            MerchantStockService.Reconcile(smith, zone, clock.TickCount);
            var rack = smith.GetPart<MerchantStockPart>();
            string Ask() => ShopOpening(smith, "Shop_Weaponsmith");
            var moss = scope.Factory.CreateEntity("FireMoss");
            Assert.True(player.GetPart<InventoryPart>().AddObject(moss));
            Assert.True(TradeSystem.SellToTrader(player, smith, moss, out var reason), reason);
            Assert.That(Ask(), Does.Contain("next long sword"));
            // The generated town is detached from the live settlement registry.
            var local = map.SettlementManager.GetOrCreateSettlement(zone.ZoneID, map.WorldMap.GetPOI(6, 6));
            local.GetSite("Pump").Stage = RepairStage.StableRepair;
            Assert.That(Ask(), Does.Not.Contain("Pump repairs"));
            Assert.True(MerchantStockService.Reconcile(smith, zone, rack.LastSpecialTick + WorldClock.DayLengthTicks));
            var blade = rack.Specials.Single(e => e.HasPart<WeaponTemperPart>());
            string greeting = Ask();
            Assert.That(greeting, Does.Contain("quenched that long sword in fire-moss").And.Not.Contain("your fire-moss"));
            Assert.That(greeting, Does.Contain("Pump repairs brought in a sounding rod"));
            Assert.AreEqual(greeting, Ask());
            Assert.Contains(blade, rack.Specials);
            TradeSystem.SetDrams(player, 10000);
            Assert.True(TradeSystem.BuyFromTrader(player, smith, blade));
            Assert.That(Ask(), Does.Not.Contain("quenched that long sword").And.Contain("Pump repairs"));
            var rod = rack.Specials.Single(e => e.BlueprintName == "SoundingRod");
            Assert.True(TradeSystem.BuyFromTrader(player, smith, rod));
            Assert.That(Ask(), Does.Not.Contain("Pump repairs"));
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
