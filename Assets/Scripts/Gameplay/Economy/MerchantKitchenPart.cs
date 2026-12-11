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
            if (HasServing(stock)) return $"Has {ProductName} for sale." + Eaten();
            if (FindIngredient(stock) != null) return $"Has {IngredientName} to cook at the stove." + Eaten();
            // Deliberately vague about the amount. What the kitchen can actually pay depends
            // on its purse after the porter's fare, so only the booking row can name a figure
            // the kitchen will honour; promising the lot's full worth here was a quote the
            // shortage offer does not always keep.
            return $"Buys {IngredientName} to cook at the stove. The kitchen has none, so a delivery"
                + " may pay more than the counter rate. Booking one names the exact amount." + Eaten();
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
            return stock != null && !HasServing(stock) && FindIngredient(stock) == null;
        }

        /// <summary>
        /// What a kitchen that has run out offers for one delivered lot of its ingredient: the
        /// lot's own worth, which a haggled sale never reaches, capped by what <paramref name="budget"/>
        /// leaves the buyer. Anything the kitchen does not need, or cannot use, keeps the
        /// <paramref name="ordinary"/> price. The cap at the lot's worth is the same ceiling that
        /// keeps a shop selling dearer than it buys.
        /// </summary>
        public static int ShortageOffer(Entity buyer, Entity cargo, int ordinary, int budget)
        {
            var kitchen = buyer?.GetPart<MerchantKitchenPart>();
            if (kitchen == null || kitchen.ParentEntity != buyer || cargo == null
                || cargo.BlueprintName != kitchen.Ingredient || !kitchen.IsOutOfStock()) return ordinary;
            int worth = (int)(TradeSystem.GetItemValue(cargo) * RegionalValue.Modifier(cargo, buyer));
            return Math.Max(ordinary, Math.Min(worth, budget));
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != AIBoredEvent.ID || !TryWork(ParentEntity.SpatialZone)) return true;
            e.Handled = true;
            return false;
        }

        private bool HasServing(InventoryPart stock)
            => stock.Objects.Any(item => item?.BlueprintName == Product
                && WorldResourceActions.Carried(stock.ParentEntity, item, single: false));

        private Entity FindIngredient(InventoryPart stock)
            => stock.Objects.FirstOrDefault(item => item?.BlueprintName == Ingredient && !item.HasTag("NoTrade")
                && item.GetPart<CookablePart>() is { } recipe && recipe.ParentEntity == item && recipe.Into == Product
                && WorldResourceActions.Carried(stock.ParentEntity, item, single: false)
                && !LocalPorterReservationPart.Blocks(item) && !MaterialProcessService.IsProtected(item));

        private bool TryWork(Zone zone)
        {
            var merchant = ParentEntity;
            var stove = Stove;
            var stock = merchant.GetPart<InventoryPart>();
            if (zone == null || stove == null || stock == null || HasServing(stock) || FindIngredient(stock) is not { } raw
                || !LocalPorterPart.CanDoLocalWork(merchant, zone)) return false;

            var fireCell = zone.GetEntityCell(stove);
            var stance = zone.GetCell(WorkX, WorkY);
            bool Current() => merchant.GetPart<MerchantKitchenPart>() == this && merchant.GetPart<InventoryPart>() == stock
                && Stove == stove && WorldResourceActions.Ground(stove, zone) && fireCell != null
                && zone.GetEntityCell(stove) == fireCell && stove.GetPart<CampfirePart>()?.ParentEntity == stove
                && stance != null && stance == zone.GetCell(WorkX, WorkY)
                && Math.Max(Math.Abs(stance.X - fireCell.X), Math.Abs(stance.Y - fireCell.Y)) <= 1
                && LocalPorterPart.CanDoLocalWork(merchant, zone);
            bool Ready() => Current() && !HasServing(stock) && FindIngredient(stock) == raw;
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
                tx.BeforeCommit(() => current() && serving.BlueprintName == Product
                    && WorldResourceActions.Carried(merchant, serving)
                    && stock.Objects.Count(item => item?.BlueprintName == Product) == 1);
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
