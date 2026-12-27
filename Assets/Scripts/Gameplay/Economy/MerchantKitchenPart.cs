using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>A vendor takes one real ingredient from their stock to a known stove.</summary>
    public sealed class MerchantKitchenPart : Part, IDescribeState
    {
        public override string Name => "MerchantKitchen";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 25;
        public Entity Stove;
        public int WorkX, WorkY;
        public string Ingredient, Product, IngredientName, ProductName;
        public sealed class Recipe
        {
            public string Ingredient, Product;
        }
        public Recipe[] OtherRecipes;
        public string MenuIngredients;
        /// <summary>Meals this counter has served its own settlement, the visible downstream
        /// end of a supply trade (<see cref="SettlementMealPatronPart"/>). Never reset: it is
        /// what the player's deliveries have actually fed.</summary>
        public int Served;
        private const int WorkReach = 8;

        public string DescribeState(DescribeContext context)
        {
            var merchant = ParentEntity;
            var stock = merchant?.GetPart<InventoryPart>();
            if (stock == null || context.Zone != merchant.SpatialZone) return null;
            if (Serving(stock) is { } serving) return $"Has {InventoryPart.GetUnitDisplayName(serving)} for sale." + Eaten();
            if (FindIngredient(stock) is { } raw) return $"Has {InventoryPart.GetUnitDisplayName(raw)} to cook at the stove." + Eaten();
            // Deliberately vague about the amount. What the kitchen can actually pay depends
            // on its purse after the porter's fare, so only the booking row can name a figure
            // the kitchen will honour; promising the lot's full worth here was a quote the
            // shortage offer does not always keep.
            return $"Buys {MenuIngredients ?? IngredientName} to cook at the stove. The kitchen has none, so a delivery"
                + " may pay more than the counter rate. Booking one names the exact amount."
                + Carrying(context) + Eaten();
        }

        /// <summary>
        /// The two figures a player standing at a short counter with the goods in hand
        /// cannot otherwise compare: what the counter pays for the lot right now, and the
        /// most a delivery of it could be worth. The ceiling is the lot's own worth, which
        /// is what <see cref="ShortageOffer"/> caps at; the exact payable figure still comes
        /// from the booking row, because the porter's fare comes out of the same purse.
        /// </summary>
        private string Carrying(DescribeContext context)
        {
            var merchant = ParentEntity;
            var viewer = context.Viewer;
            var lot = CarriedLot(viewer);
            if (lot == null) return "";
            int units = lot.GetPart<StackerPart>()?.StackCount ?? 1;
            int counter = TradeSystem.GetSellPrice(lot, TradeSystem.GetTradePerformance(viewer), merchant, units);
            int worth = (int)(TradeSystem.GetItemValue(lot) * RegionalValue.Modifier(lot, merchant));
            if (worth <= counter) return "";
            // A delivery has a size. Saying what the whole stack is worth delivered, when
            // the porter takes fewer, promised a sale the booking row would not offer.
            var pickup = merchant.GetPart<MerchantPickupPart>();
            int most = pickup?.MaxUnits ?? 0;
            // The figures were no use to a seller who did not know where a delivery starts.
            string where = pickup?.HandoffPlace is { Length: > 0 } place ? $" Deliveries start at {place}." : "";
            if (most > 0 && units > most)
            {
                int part = (int)(TradeSystem.GetItemValue(lot, most) * RegionalValue.Modifier(lot, merchant));
                return $" You carry {units} {InventoryPart.GetUnitDisplayName(lot)}:"
                    + $" {Drams(counter)} over the counter for all {units}. One delivery takes {most}:"
                    + $" up to {Drams(part)}, and you keep {units - most}.{where}";
            }
            return $" You carry {units} {InventoryPart.GetUnitDisplayName(lot)}:"
                + $" {Drams(counter)} over the counter, up to {worth} delivered.{where}";
        }

        private static string Drams(int amount) => amount == 1 ? "1 dram" : $"{amount} drams";

        private Entity CarriedLot(Entity viewer, bool cooked = false)
        {
            if (viewer == null || viewer == ParentEntity || viewer.GetPart<InventoryPart>() is not { } pack
                || TradeSystem.TraderUnableToTrade(ParentEntity, out _)) return null;
            return pack.Objects.FirstOrDefault(item =>
                (cooked ? Serves(item?.BlueprintName) && CanServe(pack, item)
                        : UsableRecipe(item) && WorldResourceActions.Carried(viewer, item, single: false))
                && TradeSystem.CanBeTraded(item, viewer, ParentEntity, "Sell"));
        }

        internal string CounterTerms(Entity viewer)
        {
            var merchant = ParentEntity;
            if (!WorldResourceActions.Nearby(viewer, merchant, merchant?.SpatialZone)) return null;
            var pickup = merchant.GetPart<MerchantPickupPart>();
            // Collected orders keep their delivery history. Only the outstanding balance is owed.
            string due = pickup?.Payout > 0 && pickup.Seller == viewer
                ? $" You have {Drams(pickup.Payout)} to collect here." : "";
            int purse = TradeSystem.GetDrams(merchant);
            if (purse <= 0) return "I have no drams to spend right now. You can still look at the shelf." + due;

            // The counter can serve a prepared dish straight away. The courier only collects ingredients.
            var lot = CarriedLot(viewer);
            var dish = CarriedLot(viewer, cooked: true);
            int units = lot == null ? 0 : BarterDeal.Units(lot);
            int mealUnits = dish == null ? 0 : BarterDeal.Units(dish);
            long total = 0;
            string Quote(Entity item, int count)
            {
                int price = TradeSystem.GetSellPrice(item, TradeSystem.GetTradePerformance(viewer), merchant, count);
                total += price;
                string amount = count == 1 ? "" : count + " ";
                return $"{Drams(price)} for your {amount}{InventoryPart.GetUnitDisplayName(item)}";
            }
            string terms;
            if (lot == null && dish == null)
                terms = $"I buy {MenuIngredients ?? IngredientName}, raw or roasted. Bring your catch for a price.";
            else
            {
                string price = lot != null ? Quote(lot, units) : Quote(dish, mealUnits);
                if (lot != null && dish != null) price += ", " + Quote(dish, mealUnits);
                terms = $"At the counter I'd pay {price}.";
                if (total > purse) terms += $" I only have {Drams(purse)} to spend.";
            }
            if (pickup?.Payout > 0) return terms + due;
            if (!IsOutOfStock() || pickup?.HandoffPlace is not { Length: > 0 } landing) return terms;
            if (pickup.Active) return terms + " My porter is already on a run.";
            if (lot == null) return terms + $" My stove is short. Only raw fish go by porter from {landing}.";
            int shipment = Math.Min(units, pickup.MaxUnits);
            if (shipment < 1 || !pickup.Accepts(lot.BlueprintName)) return terms;
            int ordinary = TradeSystem.GetSellPrice(lot, TradeSystem.GetTradePerformance(viewer), merchant, shipment);
            int available = purse - MerchantPickupPart.WalkingFare(0);
            if (available < ordinary) return terms + " I can't also cover a porter for that load.";
            int ceiling = ShortageOffer(merchant, lot, ordinary, available, shipment);
            return terms + $" My stove is short. A pickup of {shipment} raw {InventoryPart.GetUnitDisplayName(lot)}"
                + $" from {landing} can pay up to {Drams(ceiling)}. Check the offer before booking.";
        }

        /// <summary>What the deliveries have fed, when there is anything to report.</summary>
        private string Eaten() => Served <= 0 ? ""
            : $" Neighbours have taken {Served} meal{(Served == 1 ? "" : "s")} here.";

        /// <summary>
        /// Whether the kitchen has run out: nothing cooked to sell and nothing raw to cook.
        /// It closes the moment a delivery lands and reopens only once the settlement has
        /// eaten through the stock, so the shortage follows real cooking rather than a timer.
        /// </summary>
        public bool IsOutOfStock()
        {
            var stock = ParentEntity?.GetPart<InventoryPart>();
            return stock != null && Serving(stock) == null && FindIngredient(stock) == null;
        }

        /// <summary>
        /// What a kitchen that has run out offers for one delivered lot of its ingredient: the
        /// lot's own worth, which a haggled sale never reaches, capped by what <paramref name="budget"/>
        /// leaves the buyer. Anything the kitchen does not need, or cannot use, keeps the
        /// <paramref name="ordinary"/> price. The cap at the lot's worth is the same ceiling that
        /// keeps a shop selling dearer than it buys.
        /// </summary>
        public static int ShortageOffer(Entity buyer, Entity cargo, int ordinary, int budget, int units = 0)
        {
            var kitchen = buyer?.GetPart<MerchantKitchenPart>();
            if (kitchen == null || kitchen.ParentEntity != buyer || cargo == null
                || !kitchen.UsableRecipe(cargo) || !kitchen.IsOutOfStock()) return ordinary;
            int value = units > 0 ? TradeSystem.GetItemValue(cargo, units) : TradeSystem.GetItemValue(cargo);
            int worth = (int)(value * RegionalValue.Modifier(cargo, buyer));
            return Math.Max(ordinary, Math.Min(worth, budget));
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != AIBoredEvent.ID || !TryWork(ParentEntity.SpatialZone)) return true;
            e.Handled = true;
            return false;
        }

        private string ProductOf(string ingredient)
        {
            if (string.IsNullOrEmpty(ingredient)) return null;
            if (ingredient == Ingredient) return Product;
            return OtherRecipes?.FirstOrDefault(recipe => recipe?.Ingredient == ingredient)?.Product;
        }

        internal bool HasRecipeFor(string ingredient) => !string.IsNullOrEmpty(ProductOf(ingredient));

        internal bool UsableRecipe(Entity item) => item?.GetPart<CookablePart>() is { } cook
            && cook.ParentEntity == item && !string.IsNullOrEmpty(cook.Into) && cook.Into == ProductOf(item.BlueprintName);

        internal bool Serves(string blueprint) => !string.IsNullOrEmpty(blueprint)
            && (blueprint == Product || OtherRecipes?.Any(recipe => recipe?.Product == blueprint) == true);

        internal static bool CanServe(InventoryPart stock, Entity item) => item?.GetPart<FoodPart>() is { } food
            && food.ParentEntity == item && !item.HasTag("NoTrade") && stock.CanConsumeOne(item)
            && WorldResourceActions.Carried(stock.ParentEntity, item, single: false)
            && !LocalPorterReservationPart.Blocks(item) && !MaterialProcessService.IsProtected(item);

        internal Entity Serving(InventoryPart stock) => stock?.Objects.FirstOrDefault(item =>
            Serves(item?.BlueprintName) && CanServe(stock, item));

        private Entity FindIngredient(InventoryPart stock)
            => stock.Objects.FirstOrDefault(item => UsableRecipe(item) && !item.HasTag("NoTrade")
                && stock.CanConsumeOne(item) && WorldResourceActions.Carried(stock.ParentEntity, item, single: false)
                && !LocalPorterReservationPart.Blocks(item) && !MaterialProcessService.IsProtected(item));

        private bool TryWork(Zone zone)
        {
            var merchant = ParentEntity;
            var stove = Stove;
            var stock = merchant.GetPart<InventoryPart>();
            if (zone == null || stove == null || stock == null || Serving(stock) != null || FindIngredient(stock) is not { } raw
                || !LocalPorterPart.CanDoLocalWork(merchant, zone)) return false;

            var fireCell = zone.GetEntityCell(stove);
            var stance = zone.GetCell(WorkX, WorkY);
            bool Current() => merchant.GetPart<MerchantKitchenPart>() == this && merchant.GetPart<InventoryPart>() == stock
                && Stove == stove && WorldResourceActions.Ground(stove, zone) && fireCell != null
                && zone.GetEntityCell(stove) == fireCell && stove.GetPart<CampfirePart>()?.ParentEntity == stove
                && stance != null && stance == zone.GetCell(WorkX, WorkY)
                && Math.Max(Math.Abs(stance.X - fireCell.X), Math.Abs(stance.Y - fireCell.Y)) <= 1
                && LocalPorterPart.CanDoLocalWork(merchant, zone);
            bool Ready() => Current() && Serving(stock) == null && FindIngredient(stock) == raw;
            if (!Ready() || !LocalPorterPart.ClearStep(merchant, zone, stance)) return false;

            var here = zone.GetEntityCell(merchant);
            if (here != stance)
            {
                var route = LocalPorterPart.RouteToExactCell(merchant, stance, zone, WorkReach);
                if (route is not { Count: > 0 }) return false;
                var next = route[0];
                return MovementSystem.TryMoveChecked(merchant, zone, next.X - here.X, next.Y - here.Y,
                    () => Ready() && zone.GetEntityCell(merchant) == here && LocalPorterPart.ClearStep(merchant, zone, next));
            }
            return Cook(merchant, raw, zone, stove, stock, () => Current() && zone.GetEntityCell(merchant) == stance);
        }

        private bool Cook(Entity merchant, Entity raw, Zone zone, Entity stove, InventoryPart stock, Func<bool> current)
        {
            using var guard = ActionResolutionGuard.TryEnterAction(merchant);
            if (guard == null) return false;
            var tx = new InventoryTransaction();
            try
            {
                if (!CookingService.TryCookOneAt(merchant, raw, zone, stove, MaterialReactionResolver.Factory, tx, out var serving))
                    return false;
                tx.BeforeCommit(() => current() && serving.BlueprintName == ProductOf(raw.BlueprintName)
                    && WorldResourceActions.Carried(merchant, serving)
                    && Serving(stock) == serving);
                tx.Commit();
                return true;
            }
            catch (Exception error)
            {
                Diag.Record("event", "MerchantCookingInterrupted", merchant, stove, new { error = error.GetType().Name });
                return tx.IsCommitted;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }
}
