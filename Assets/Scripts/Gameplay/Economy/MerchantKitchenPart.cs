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
        private const int WorkReach = 8;

        public string DescribeState(DescribeContext context)
        {
            var merchant = ParentEntity;
            var stock = merchant?.GetPart<InventoryPart>();
            if (stock == null || context.Zone != merchant.SpatialZone) return null;
            if (HasServing(stock)) return $"Has {ProductName} for sale.";
            if (FindIngredient(stock) != null) return $"Has {IngredientName} to cook at the stove.";
            return $"Buys {IngredientName} to cook at the stove.";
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
