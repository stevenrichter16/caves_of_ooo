using System.Linq;

namespace CavesOfOoo.Core
{
    public static partial class TradeFounding
    {
        static void BindAccounts(Entity world)
        {
            void Bind(Entity shop, string goods)
            {
                if (!EarnedStockPart.Supplies(shop, goods)) shop.AddPart(new EarnedStockPart { Goods = goods });
            }
            foreach (var s in world.Parts.OfType<TradeServicePart>())
            {
                var purchase = ShopSupplyPart.Find(s.Away, s.Use);
                Bind(s.Home, purchase.Goods);
                Bind(s.Away, purchase.Goods);
                purchase.ProtectDelivery = true;
                if (s.ReturnUse == null) continue;
                var back = ShopSupplyPart.Find(s.Home, s.ReturnUse);
                Bind(s.Home, back.Goods);
                Bind(s.Away, back.Goods);
                back.ProtectDelivery = true;
            }
            if (world.GetPart<BarterCircuitPart>() is { } swap)
            {
                var offer = swap.Away.GetPart<BarterDemandPart>();
                Bind(swap.Away, offer.Wants);
                Bind(swap.Away, offer.Offers);
                Bind(swap.Home, offer.Offers);
            }
        }

        static Entity Installation(Entity worker, string name)
        {
            var zone = worker.SpatialZone;
            var cell = zone.GetEntityCell(worker);
            var plot = WorldLocationContext.For(zone).Factory.CreateEntity("PhysicalObject");
            var body = plot.GetPart<PhysicsPart>();
            body.Solid = body.Takeable = false;
            var face = plot.GetPart<RenderPart>();
            face.DisplayName = name;
            face.RenderString = "%";
            face.RenderLayer = 3;
            plot.GetPart<ExaminablePart>().Description = "Tended by " + worker.GetDisplayName() + ".";
            return zone.AddEntity(plot, cell.X, cell.Y) ? plot : null;
        }

        static void Table(Entity world, Entity host, Entity guest, string purpose, int price)
        {
            if (price <= 0) return;
            var pantry = host.GetPart<ArrivalMealPart>()?.Pantry;
            if (pantry == null)
            {
                pantry = Installation(host, "roadside starapple espalier");
                if (pantry == null) return;
                pantry.AddPart(new InventoryPart { MaxWeight = 6 });
                var shift = Tend(world, pantry, host, "Starapple boughs", "Starapple", 1, 10);
                shift.Interval = shift.Crop.Period = WorldClock.BandLengthTicks;
                shift.Limit = 3;
                shift.Crop.StoreOnSite = true;
            }
            host.AddPart(new ArrivalMealPart
            {
                Customer = guest,
                Purpose = purpose,
                Pantry = pantry,
                Goods = "Starapple",
                Price = price
            });
        }

        internal static void RenewFirst(Entity world, TradeServicePart first)
        {
            var strainer = first.Home.GetPart<LocalSupplyPart>();
            var ink = first.Away.GetPart<LocalSupplyPart>();
            RenewOil(world, strainer);
            InkGarden(world, ink.Worker, ink);
            first.Home.GetPart<PaidCounterWorkPart>().Fee = strainer.Price;
            first.Away.GetPart<PaidCounterWorkPart>().Fee = ink.Price;
            foreach (var appointment in world.Parts.OfType<CounterSchedulePart>())
                if (appointment.Client == strainer.Worker || appointment.Client == ink.Worker)
                    appointment.SingleTicket = true;
            int difference = ShopSupplyPart.Find(first.Home, Records).ContractPrice
                - ShopSupplyPart.Find(first.Away, Lamp).ContractPrice;
            Table(world, first.Home, first.Worker, Records, first.Wage + difference);
            Table(world, first.Away, first.Worker, Lamp, first.Wage - difference);
        }

        internal static void RenewSouth(Entity world)
        {
            var food = world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.ServiceID == RationRoad);
            var salt = world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.ServiceID == IntakeRoad);
            var swap = world.GetPart<BarterCircuitPart>();
            var work = world.GetPart<PreservationPart>();
            var curer = world.Parts.OfType<MarketSupplyPart>().FirstOrDefault(m => m.Goods == "DriedMeat");
            var pans = world.Parts.OfType<MarketSupplyPart>().FirstOrDefault(m => m.Goods == "PaleSalt");
            if (curer == null) return;
            if (food == null || salt == null || swap == null || work == null || pans == null)
            {
                StartCuring(world, curer);
                return;
            }

            const string supper = "market.supper";
            work.Sale = "market.preserved";
            CommissionReturn(world, salt, work.Sale, "DriedMeat", 2, work.Customer, null, false);
            CommissionReturn(world, food, supper, "DriedMeat", 2, null, curer.Seller, true, curer.Price);
            food.Away.AddPart(new ConsignmentPart { Incoming = work.Sale, Outgoing = supper });
            Table(world, swap.Home, swap.Worker, swap.RoadID, swap.Wage);
            StartCuring(world, curer);
            work.RequiresRack = true;
            var keeper = work.Customer;
            keeper.SetTag("IntakeProvisioner");
            keeper.GetPart<ExaminablePart>().Description =
                "Tends the rabbits and preserves meat with pale salt. If Tally's delivery is late, ask the scribe beside the rack.";
            var shift = RabbitRun(world, keeper, work.Counter, IntakeRoad, "salting rack", Day - 1600, plantPasture: true);
            if (shift == null) return;
            work.Rack = shift.Workplace;
            work.Rack.SetTag("SaltingRack");
            shift.Delivery = work.Purpose;
            shift.Export = work.Sale;
            work.Rack.AddPart(new CounterBidNoticePart { Counter = work.Counter });
            keeper.AddPart(new CounterBidNoticePart { Counter = work.Counter });
            work.Counter.AddPart(new CounterBidPart
            {
                Service = salt.ServiceID, Use = work.Purpose, UnitName = "pale salt", WorkName = "salting rack"
            });
        }

        static GatheringShiftPart RabbitRun(Entity world, Entity keeper, Entity market, string road, string workplace,
            int first, bool plantPasture = false)
        {
            var pen = Stockyard.Place(world, keeper, "DomesticRabbit", "rabbit pen", growingTicks: Day, plantPasture: plantPasture);
            var bench = pen == null ? null : Installation(keeper, workplace);
            if (bench == null)
            {
                world.Properties["LocalHold:" + road] = pen == null ? "No safe rabbit pen" : "No workplace";
                return null;
            }
            var shift = Tend(world, pen, keeper, "Rabbit pen", "RawMeat", 1, first);
            shift.Workplace = bench;
            shift.Market = market;
            return shift;
        }

        static void StartCuring(Entity world, MarketSupplyPart market)
        {
            var keeper = market.Seller;
            var shift = RabbitRun(world, keeper, market.Buyer, RationRoad, "meat drying rack", Day - WorldClock.BandLengthTicks);
            if (shift == null) return;
            var rack = shift.Workplace;
            rack.AddPart(new InventoryPart { MaxWeight = 2 });
            rack.AddPart(new DryingRackPart());
            keeper.SetTag("MeatCurer");
            // This local account starts with 20 HP, like the oil strainer.
            var health = keeper.GetStat("Hitpoints");
            health.Max = health.BaseValue;
            shift.Product = market.Goods;
            world.AddPart(new LocalDryingPart { Worker = keeper, Rack = rack, NextTick = Day - 1600, DryingTicks = 1100 });
        }

        internal static void RenewWorkshops(Entity world)
        {
            TradeServicePart Line(string id) => world.Parts.OfType<TradeServicePart>().FirstOrDefault(s => s.ServiceID == id);
            var first = Line(FirstRoad);
            if (first != null) RenewFirst(world, first);
            var spikes = Line(SpikeRoad);
            var oil = Line(OilRoad);
            var counter = (spikes ?? oil)?.Away;
            if (counter == null) return;
            var kitchen = new FieldKitchenPart
            {
                Counter = counter,
                Cook = counter.GetPart<PaidCounterWorkPart>().Customer,
                NextTick = Day + 100
            };
            if (spikes != null)
            {
                kitchen.Iron = spikes.Use;
                counter.Parts.OfType<PaidCounterWorkPart>().Single(j => j.Use == kitchen.Iron).DeliverUnit = true;
                kitchen.OpeningCases = kitchen.Cook.GetPart<FieldEquipmentOrderPart>().CaseCount;
                kitchen.MetalExport = "workshop.blanks";
                CommissionReturn(world, spikes, kitchen.MetalExport, "RecoveredIronBlank", 3, kitchen.Cook,
                    spikes.Home.GetPart<LocalSupplyPart>().Worker, false);
            }
            if (oil != null)
            {
                var maker = oil.Home.GetPart<LocalSupplyPart>();
                if (first == null) RenewOil(world, maker);
                kitchen.Heating = oil.Use;
                kitchen.FoodExport = "workshop.lunch";
                CommissionReturn(world, oil, kitchen.FoodExport, "CookedMeat", 2, kitchen.Cook, maker.Worker, true);
                var cook = kitchen.Cook;
                cook.SetTag("FieldCook");
                cook.GetPart<RenderPart>().DisplayName = "field cook";
                cook.GetPart<ExaminablePart>().Description =
                    "Tends the rabbit pen, buys repairs and torch refills, and roasts meat for the road.";
                var at = cook.SpatialZone.GetEntityCell(cook);
                cook.GetPart<BrainPart>().Stay(at.X, at.Y);
                kitchen.Hearth = RabbitRun(world, cook, counter, OilRoad, "field kitchen", Day / 2)?.Workplace;
            }
            world.AddPart(kitchen);
        }

        static void CommissionReturn(Entity world, TradeServicePart service, string purpose, string goods,
            int weight, Entity maker, Entity customer, bool meal, int localPrice = 0)
        {
            var buyer = service.Home;
            var seller = service.Away;
            int price = ShopSupplyPart.Find(seller, service.Use).ContractPrice;
            service.ReturnWeight = weight;
            service.ReturnUse = purpose;
            if (maker != null)
                seller.AddPart(new LocalExportPart { Maker = maker, Purpose = purpose, Goods = goods });
            buyer.AddPart(new ShopSupplyPart
            {
                Use = purpose,
                Site = buyer.SpatialZone.ZoneID,
                Goods = goods,
                Target = 1,
                Dedicated = true,
                ContractPrice = price,
                LandedLimit = price + service.Wage
            });
            buyer.AddPart(new CommercialHistoryPart { Service = service.ServiceID, Purpose = purpose, Back = true });
            if (customer != null)
                world.AddPart(new LocalPurchasePart
                {
                    Counter = buyer,
                    Client = customer,
                    Purpose = purpose,
                    Goods = goods,
                    Price = localPrice > 0 ? localPrice : price,
                    Eat = meal,
                    NextTick = Day - 100
                });
            Table(world, seller, service.Worker, service.Use, service.Wage);
            Table(world, buyer, service.Worker, purpose, service.Wage);
        }

        static Entity ReedfrogPen(Entity world, Entity anchor, bool staffed)
        {
            var gate = Stockyard.Place(world, anchor, "Reedfrog", "reedfrog pen", staffed);
            if (gate?.GetPart<TendedPenPart>() is { } pen)
            {
                pen.FillGourd = true;
                foreach (var frog in pen.Stock())
                    frog.GetPart<ExaminablePart>().Description =
                        "A plump reedfrog raised in Sill. Each day, little beads of oil collect on its back.";
            }
            return gate;
        }

        static void RenewOil(Entity world, LocalSupplyPart maker)
        {
            var gate = ReedfrogPen(world, maker.Worker, staffed: true);
            if (gate == null) return;
            var shift = Tend(world, gate, maker.Worker, "Reedfrog run", "FrogOil", OilStrainingPart.InputGourds);
            shift.Workplace = maker.Station;
            maker.Worker.GetPart<BrainPart>().Stay(maker.X, maker.Y);
        }

        internal static GatheringShiftPart Tend(Entity world, Entity source, Entity worker, string label,
            string goods, int amount, int first = Day / 2)
        {
            var at = source?.SpatialZone?.GetEntityCell(source);
            if (at == null || worker == null) return null;
            source.AddPart(new LocalYieldPart
            {
                Site = source.SpatialZone.ZoneID,
                X = at.X,
                Y = at.Y,
                Label = label,
                Keeper = worker,
                KeeperID = worker.ID,
                Goods = goods,
                Yield = amount,
                Period = Day
            });
            var order = new GatheringShiftPart
            {
                Source = source,
                Worker = worker,
                Goods = goods,
                NextTick = first,
                Limit = amount
            };
            world.AddPart(order);
            return order;
        }
    }
}
