using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>A private workbench. Its merchant and location stay fixed across hires.</summary>
    public sealed partial class ProductionBenchPart : Part
    {
        public string Goods, MerchantID;

        // The shop's only open aisle can be occupied by its porter. Allow
        // trade across the fixed bench, with both parties in reach of it.
        internal const string TradeCommand = "TradeAcrossBench";
        internal Entity TradeCounter(Entity actor, Zone zone)
        {
            if (actor?.HasTag("Player") != true || zone == null || !RouteWorkMenu.ActorReady(actor, zone)
                || LocalRecipe.For(Goods)?.AcceptsShopInputs != true || Workshop(zone) is not { } job
                || !CommercialExchange.Beside(actor, ParentEntity) || !LocalLabor.Sound(ParentEntity)) return null;
            var at = zone.GetEntityCell(ParentEntity);
            var shop = job.ParentEntity;
            return at is { Level: WalkLevel.Ground } && at.X == job.X && at.Y == job.Y
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, at)
                && CommercialExchange.Beside(shop, ParentEntity) && CommercialExchange.CanMeet(actor, shop)
                && WorldResourceActions.DisclosedGroundOccupant(shop, zone, zone.GetEntityCell(shop))
                && MerchantStockService.CounterAvailable(shop) ? shop : null;
        }

        internal void AddTradeAction(Entity actor, Zone zone, InventoryActionList rows)
        {
            if (TradeCounter(actor, zone) is not { } shop) return;
            rows.AddActionWithHint("WorkshopTrade", $"trade across the {ParentEntity.GetDisplayName()}",
                TradeCommand, shop.GetPart<LocalSupplyPart>().CounterHint(), 't', 15).AtVisibleEntity(zone, ParentEntity);
        }

        string DescribeOilWork(DescribeContext context)
        {
            if (Goods != "LampOil" || context.Owner != ParentEntity
                || LocalSupplyPart.OilOrder(ParentEntity, MerchantID) is not { } supply
                || supply.Station != ParentEntity) return null;
            string terms = $"Shop press. At the end of Dark, {OilStrainingPart.InputGourds} gourds of frog oil can fill one bottle of lamp oil if the shop has room and can pay.";
            if (supply.BatchesMade <= 0 || supply.LastDay < 0) return terms;
            int ago = WorldClock.DayIndex(WorldClock.CurrentTick) - supply.LastDay;
            string when = ago <= 0 ? "today" : ago == 1 ? "last night" : $"{ago} nights ago";
            return terms + $" Last batch sent to the counter {when}.";
        }
    }

    /// <summary>The worker's side of an exclusive workshop assignment.</summary>
    public sealed class LocalProducerPart : Part, IDescribeState
    {
        public string MerchantID, Goods;
        public bool Provisioned;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 49;
        public string DescribeState(DescribeContext context)
        {
            if (Goods != "LampOil" || context.Owner != ParentEntity
                || LocalSupplyPart.OilOrder(ParentEntity, MerchantID) is not { } supply
                || supply.Worker != ParentEntity || ParentEntity.GetPart<InventoryPart>() is not { } pack)
                return null;
            int count = pack.Objects.Count(item => OilStrainingPart.RawCarried(ParentEntity, item));
            string load = $"Frog oil in hand: {count}/{OilStrainingPart.InputGourds} gourds for a batch.";
            if (supply.ReedfrogShift() is not { } shift) return load;
            string way = PlaceDemandPart.Bearing(ParentEntity.SpatialZone, supply.Station, shift.Source);
            string where = way == "close by" ? "near the press" : way + " of the press";
            return load + $" At Dusk the strainer can walk to the reedfrog pen {where}. Leave the gate and its approach clear. Look for the press at the end of Dark.";
        }
    }

    /// <summary>A merchant's standing order for one kind of local product.
    /// Production is one paid action, never a timer-based inventory grant.
    /// As with other inventory operations the caller rolls back on failure.</summary>
    public sealed class LocalSupplyPart : Part, ILocalBatch, IDescribeState, IMenuStatus
    {
        public Entity Worker, Station;
        public string MerchantID, WorkerID, StationID, Site, Goods;
        public int X, Y, Target, BatchesMade, LastDay = -1;
        public int Price => LocalRecipe.For(Goods)?.Cost ?? 0;
        Entity ILocalBatch.Producer => Worker;
        int ILocalBatch.Finished => BatchesMade;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 25;
        public string DescribeState(DescribeContext context)
        {
            var shop = ParentEntity;
            if (shop == null || context.Owner != shop || shop.ID != MerchantID || context.Viewer?.HasTag("Player") != true
                || !CommercialExchange.Beside(context.Viewer, shop) || !CommercialExchange.CanMeet(context.Viewer, shop)
                || !WorldResourceActions.DisclosedGroundOccupant(shop, context.Zone, context.Cell)) return null;
            return CounterHint();
        }

        internal string CounterHint()
        {
            if (Goods != "LampOil") return null;
            var shop = ParentEntity;
            int reserve = MerchantStockService.RetailMinimum(shop, Goods);
            string exports = $"Lamp oil above the reserve of {reserve} can ship.";
            if (Worker != null && CombatSystem.IsDeathHandled(Worker))
                return $"Hire a strainer at the oil press (C) or sell finished lamp oil. {exports}";
            int ready = LocalRecipe.For(Goods).ShopInputCount(shop, "FrogOil");
            return $"Sell frog oil for the press ({ready} in stock, {OilStrainingPart.InputGourds} per batch). {exports}";
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (DescribeState(context) is { } note) lines.Add(note);
        }

        internal static LocalSupplyPart OilOrder(Entity owner, string counterID)
        {
            if (owner?.SpatialZone == null || string.IsNullOrEmpty(counterID)) return null;
            foreach (var counter in owner.SpatialZone.GetReadOnlyEntitiesWithPart<LocalSupplyPart>())
                if (counter.ID == counterID && counter.GetPart<LocalSupplyPart>() is { Goods: "LampOil" } supply
                    && supply.MerchantID == counterID) return supply;
            return null;
        }

        // The worker may be walking. Check the assignment, not whether the
        // counter can pay or the crew can start another batch this instant.
        internal GatheringShiftPart ReedfrogShift()
        {
            if (Goods != "LampOil" || ParentEntity?.SpatialZone is not { } zone || zone.ZoneID != Site
                || ParentEntity.GetPart<LocalSupplyPart>() != this || MerchantID != ParentEntity.ID
                || !LocalGatheringClaims.Alive(ParentEntity) || Worker?.SpatialZone != zone
                || Worker.ID != WorkerID || !LocalGatheringClaims.Alive(Worker)
                || Worker.GetPart<LocalProducerPart>() is not { Goods: "LampOil" } job || job.MerchantID != MerchantID
                || Station?.SpatialZone != zone || Station.ID != StationID || !LocalLabor.Sound(Station)
                || Station.GetPart<ProductionBenchPart>() is not { Goods: "LampOil" } bench || bench.MerchantID != MerchantID
                || zone.GetEntityCell(Station) is not { } at || at.X != X || at.Y != Y
                || TurnManager.World is not { } world) return null;
            foreach (var part in world.Parts)
                if (part is GatheringShiftPart shift && shift.Worker == Worker && shift.Workplace == Station
                    && shift.Goods == "FrogOil" && shift.Source?.SpatialZone == zone
                    && shift.Source.GetPart<TendedPenPart>() is { Species: "Reedfrog", FillGourd: true }
                    && shift.Crop is { Closed: false } crop && crop.KeeperID == WorkerID && crop.Site == Site
                    && zone.GetEntityCell(shift.Source) is { } gate && gate.X == crop.X && gate.Y == crop.Y
                    && LocalLabor.Sound(shift.Source))
                    return shift;
            return null;
        }

        static bool Open(InventoryTransaction tx) => tx != null && !tx.ActionCommitted && !tx.IsCommitted && !tx.IsRolledBack;

        // Founding and hiring use the same resident. Only founding can grant stock.
        internal static Entity CreateWorker(EntityFactory factory, LocalRecipe recipe)
        {
            var worker = factory.CreateEntity("Creature");
            if (worker?.GetPart<BrainPart>() is not { } brain) return null;
            worker.SetTag("Faction", "Villagers");
            var hp = worker.GetStat("Hitpoints"); hp.BaseValue = hp.Max = 20;
            if (recipe.UsesAnvil || recipe.Goods == "LampOil")
            {
                // Match the local villager's strength for bulky oil gourds.
                // The smith must also carry the retained 16 lb hammer.
                worker.GetStat("Strength").BaseValue = recipe.UsesAnvil ? 12 : 14;
                var pack = worker.GetPart<InventoryPart>();
                pack.MaxWeight = pack.GetMaxCarryWeight();
            }
            TradeAppearance.Resident(worker, recipe.Occupation, "&c");
            worker.GetPart<ExaminablePart>().Description = "Supplies the shop and works at the " + recipe.Bench + ".";
            brain.Passive = brain.Staying = true;
            brain.Wanders = brain.WandersRandomly = false;
            return worker;
        }

        // The pre-play caller can protect the entire founded route, including
        // turns through the town. Prefer corners, leaving cardinal doors clear.
        public static bool TrySetUp(EntityFactory factory, Entity merchant, string goods, int target,
            int batches, InventoryTransaction tx, IReadOnlyList<TravelPoint> exclude = null, Entity shopTool = null)
        {
            var recipe = LocalRecipe.For(goods);
            var zone = merchant?.SpatialZone;
            var origin = zone?.GetEntityCell(merchant);
            if (recipe == null || factory == null || origin == null || !Open(tx) || target < 1 || batches < 0
                || !MerchantStockService.CounterAvailable(merchant) || merchant.HasPart<LocalSupplyPart>()) return false;

            var worker = CreateWorker(factory, recipe);
            var bench = factory.CreateEntity(recipe.UsesAnvil ? "SmithAnvil" : "PhysicalObject");
            if (worker == null || bench?.GetPart<PhysicsPart>() is not { } fixture) return false;

            // Lightweight worktops share the operating tile. A fixed anvil
            // requires separate ground and retains its own authored body.
            if (!recipe.UsesAnvil)
            {
                fixture.Weight = 70;
                fixture.Solid = fixture.Takeable = false;
            }
            bench.SetTag("Furniture");
            var render = bench.GetPart<RenderPart>();
            render.DisplayName = recipe.Bench;
            render.RenderString = "=";
            render.RenderLayer = 4;
            bench.GetPart<ExaminablePart>().Description = "A workbench used by the shop's " + recipe.Occupation + ".";
            bench.AddPart(new ProductionBenchPart { Goods = goods });
            bool Free(TravelPoint p)
            {
                var cell = zone.GetCell(p.X, p.Y);
                return exclude?.Contains(p) != true && !cell.IsFoundation && !cell.HasObjectWithTag("ExcludeZoneArrival")
                    && !cell.Occupants.Any(item => item.HasPart<DoorPart>() || item.HasTag("Furniture"))
                    && LocalPorterPart.ClearStep(worker, zone, cell);
            }
            var candidates = TradePosts.Stances(merchant).Where(Free)
                .OrderByDescending(p => p.X != origin.X && p.Y != origin.Y).ToArray();
            foreach (var p in candidates)
            {
                var at = recipe.UsesAnvil ? candidates.FirstOrDefault(q => !q.Equals(p)
                    && Math.Abs(p.X-q.X) <= 1 && Math.Abs(p.Y-q.Y) <= 1) : p;
                if (at.ZoneID == null) continue;
                bool Place(Entity entity, TravelPoint position)
                {
                    bool placed = false;
                    tx.Do(() => placed = zone.AddEntity(entity, position.X, position.Y), () =>
                    {
                        if (placed) entity.SpatialZone?.RemoveEntity(entity);
                    });
                    return placed;
                }
                if (!Place(bench, at) || !Place(worker, p) || !TryEnroll(merchant, worker, bench, goods, target, tx))
                    return false;
                if (shopTool != null)
                {
                    if (!recipe.UsesAnvil || shopTool.BlueprintName != "Warhammer" || BarterDeal.Units(shopTool) != 1
                        || !CommercialStock.Read(merchant, "Warhammer").Offers(shopTool, 1)
                        || !CommercialExchange.MoveExact(merchant, worker, shopTool, tx)) return false;
                    tx.BeforeCommit(() => shopTool.GetPart<PhysicsPart>()?.InInventory == worker
                        && worker.GetPart<InventoryPart>().Objects.Contains(shopTool) && LooseStock.IsFree(shopTool));
                }
                // An empty workshop must acquire its first inputs by work.
                if (batches == 0)
                {
                    var job = worker.GetPart<LocalProducerPart>();
                    tx.Do(() => job.Provisioned = true, () => job.Provisioned = false);
                    return true;
                }
                return Provision(factory, worker, goods, batches, tx, shopTool);
            }
            return false;
        }

        public static bool TryEnroll(Entity merchant, Entity worker, Entity station, string goods, int target,
            InventoryTransaction tx)
        {
            var at = station?.SpatialZone?.GetEntityCell(station);
            var bench = station?.GetPart<ProductionBenchPart>();
            if (merchant == null || worker == null || bench == null || bench.Goods != goods || at == null
                || !string.IsNullOrEmpty(bench.MerchantID) || worker.HasPart<LocalProducerPart>()
                || LocalRecipe.For(goods) == null || target <= 0 || merchant.HasPart<LocalSupplyPart>()
                || !Open(tx) || !tx.TryClaim(worker, merchant, "AssignWorkshop")
                || !tx.TryClaim(station, merchant, "AssignWorkshop")) return false;

            var order = new LocalSupplyPart { Target = target, Goods = goods, Worker = worker, Station = station,
                MerchantID = merchant.ID, WorkerID = worker.ID, StationID = station.ID,
                Site = station.SpatialZone.ZoneID, X = at.X, Y = at.Y };
            var job = new LocalProducerPart { MerchantID = merchant.ID, Goods = goods };
            var prior = bench.MerchantID;
            tx.Do(() =>
            {
                bench.MerchantID = merchant.ID;
                worker.AddPart(job);
                merchant.AddPart(order);
            }, () =>
            {
                if (order.ParentEntity == merchant) merchant.RemovePart(order);
                if (job.ParentEntity == worker) worker.RemovePart(job);
                bench.MerchantID = prior;
            });
            bool Current() => order.Ready(merchant, WorldClock.CurrentTick);
            tx.BeforeCommit(Current);
            return Current();
        }

        /// <summary>Only for opening a workshop. Later batches use actual
        /// ingredients in this same worker's inventory, however acquired.</summary>
        public static bool TryProvision(EntityFactory factory, Entity worker, string goods, int batches,
            InventoryTransaction tx)
            => Provision(factory, worker, goods, batches, tx, null);

        static bool Provision(EntityFactory factory, Entity worker, string goods, int batches,
            InventoryTransaction tx, Entity shopTool)
        {
            var job = worker?.GetPart<LocalProducerPart>();
            var recipe = LocalRecipe.For(goods);
            if (factory == null || recipe == null || !Open(tx) || job == null || job.Goods != goods
                || job.Provisioned || !tx.TryClaim(worker, worker, "OpenWorkshop")) return false;
            tx.Do(() => job.Provisioned = true, () => job.Provisioned = false);
            tx.BeforeCommit(() => worker.GetPart<LocalProducerPart>() == job && job.Provisioned && job.Goods == goods);
            return recipe.Stock(factory, worker, batches, tx, shopTool);
        }

        internal bool Ready(Entity merchant, int tick)
        {
            if (merchant == null || merchant.GetPart<LocalSupplyPart>() != this || merchant != ParentEntity
                || string.IsNullOrEmpty(MerchantID) || merchant.ID != MerchantID || string.IsNullOrEmpty(WorkerID)
                || Worker?.ID != WorkerID || string.IsNullOrEmpty(StationID) || Station?.ID != StationID
                || WorkerID == MerchantID || StationID == MerchantID || StationID == WorkerID
                || string.IsNullOrEmpty(Site) || merchant.SpatialZone?.ZoneID != Site || Target < 1
                || !CommercialExchange.Willing(merchant, Worker) || !MerchantStockService.CounterAvailable(merchant)
                || !CommercialExchange.Beside(merchant, Worker) || !CommercialExchange.Beside(Worker, Station)
                || !CommercialExchange.Beside(merchant, Station)) return false;
            var zone = merchant.SpatialZone;
            var here = zone.GetEntityCell(Worker);
            var at = zone.GetEntityCell(Station);
            return here?.Level == WalkLevel.Ground && at?.Level == WalkLevel.Ground && at.X == X && at.Y == Y
                && !at.IsFoundation && LocalPorterPart.ClearStep(Worker, zone, here)
                && Station.GetPart<ProductionBenchPart>() is { } bench && bench.MerchantID == MerchantID && bench.Goods == Goods
                && Station.HasTag("Furniture") && !Station.HasPart<BotanicalInkDeskPart>() && !Station.HasPart<OilStrainingPart>()
                && Station.GetPart<PhysicsPart>() is { InInventory: null, Equipped: null, Takeable: false }
                && LocalLabor.Sound(Station)
                && Worker.GetPart<LocalProducerPart>() is { } job && job.MerchantID == MerchantID && job.Goods == Goods
                && LocalGatheringClaims.Alive(Worker) && Worker.HasTag("Creature") && !Worker.HasPart<TraderPart>()
                && Worker.GetPart<InventoryPart>()?.ParentEntity == Worker
                && Tender.For(merchant) == TenderKind.Drams && Tender.For(Worker) == TenderKind.Drams
                && tick >= 0 && tick < int.MaxValue && tick == WorldClock.CurrentTick
                && WorkerCalendarPart.Available(Worker, "workshop-" + StationID, MerchantID, tick, tick + 1);
        }

        public bool TryProduce(EntityFactory factory, int tick, InventoryTransaction tx)
        {
            var merchant = ParentEntity;
            var recipe = LocalRecipe.For(Goods);
            int day = WorldClock.DayIndex(tick), previous = LastDay, count = BatchesMade;
            if (factory == null || !Open(tx) || recipe == null || previous >= day || previous < -1
                || count < 0 || count == int.MaxValue || !Ready(merchant, tick)) return false;
            var worker = Worker;
            var station = Station;
            int target = Target;
            var stock = CommercialStock.Read(merchant, Goods);
            if (stock.Owner != merchant || stock.Ordinary >= Target
                || !tx.TryClaimAction(worker) || !tx.TryClaim(worker, merchant, "ProduceGoods")
                || !tx.TryClaim(station, merchant, "ProduceGoods")) return false;

            // Block reentry before constructing the output. All three changes
            // (ingredients, unit and payment) belong to this one transaction.
            tx.Do(() => { LastDay = day; BatchesMade = count + 1; },
                () => { LastDay = previous; BatchesMade = count; });
            if (!recipe.SupplyShortfall(worker, merchant, tx, out int payment)) return false;
            bool Funded() => WorkEscrowPart.Spendable(merchant) >= payment
                && (long)TradeSystem.GetDrams(worker) + payment <= int.MaxValue;
            if (!Funded() || !recipe.TryMake(factory, worker, station, merchant, tx, out var output)) return false;
            bool Current()
            {
                if (Worker != worker || Station != station || Goods != recipe.Goods || Target != target
                    || LastDay != day || BatchesMade != count + 1 || !Ready(merchant, tick) || !Funded()
                    || !recipe.Finished(output) || output.GetPart<PhysicsPart>().InInventory != merchant) return false;
                var current = CommercialStock.Read(merchant, Goods);
                return current.Owner == merchant && current.Ordinary == stock.Ordinary + 1;
            }
            tx.BeforeCommit(Current);
            tx.DeferCurrencyTransfer(merchant, worker, payment);
            if (recipe.Goods == "LampOil")
                tx.AfterCommit(() =>
                {
                    if (MessageLog.CanObserve(worker) && MessageLog.CanObserve(station))
                        MessageLog.Add($"The {worker.GetDisplayName()} strains {OilStrainingPart.InputGourds} gourds of frog oil into lamp oil at the {station.GetDisplayName()}.");
                });
            else if (recipe.Goods == "InkVial")
                tx.AfterCommit(() =>
                {
                    if (!MessageLog.CanObserve(worker) || !MessageLog.CanObserve(station)) return;
                    MessageLog.Add($"The {worker.GetDisplayName()} mixes sootroot pulp with pitchpod resin and bottles a vial of ink.");
                    var zone = station.SpatialZone;
                    EntityVisualHooks.EmitTool(worker, zone, zone.GetEntityCell(station), ToolGesture.BottleInk, MeasuredGrimoireInk.LiquidId);
                });
            return Current();
        }
    }
}
