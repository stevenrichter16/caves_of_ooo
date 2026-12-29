using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Common consent and exact physical transfer. NPC terms never
    /// read player haggling or publish a player sale, concern, or discovery.</summary>
    internal static class CommercialExchange
    {
        internal static bool Willing(Entity a, Entity b) =>
            CanMeet(a, b) && !a.HasTag("Player") && !b.HasTag("Player");

        internal static bool CanMeet(Entity a, Entity b) =>
            a != null && b != null && a != b
            && !TradeSystem.TraderUnableToTrade(a, out _) && !TradeSystem.TraderUnableToTrade(b, out _)
            && !CombatSystem.IsDeathHandled(a) && !CombatSystem.IsDeathHandled(b)
            && FactionManager.GetFeelingUnfloored(a, b) > FactionManager.HOSTILE_THRESHOLD
            && FactionManager.GetFeelingUnfloored(b, a) > FactionManager.HOSTILE_THRESHOLD;

        internal static bool Beside(Entity a, Entity b)
        {
            var zone = a?.SpatialZone;
            return zone != null && b?.SpatialZone == zone && zone.GetEntityCell(a) is { } here
                && zone.GetEntityCell(b) is { } there && here.Level == there.Level
                && SpatialQuery.Distance(zone, a, b) <= 1;
        }

        internal static int Price(Entity seller, Entity goods, int units)
        {
            if (seller == null || seller.HasTag("Player") || units <= 0 || goods == null) return 0;
            double value = TradeSystem.GetItemValue(goods, units) * RegionalValue.Modifier(goods, seller);
            return value > 0 && value <= int.MaxValue ? (int)Math.Ceiling(value) : 0;
        }

        internal static bool Consent(Entity seller, Entity buyer, Entity goods, int price)
        {
            if (!Willing(seller, buyer) || !TradeSystem.FireStartTradeEvent(buyer, seller)
                || !TradeSystem.CanBeTraded(goods, buyer, seller, "Buy")
                || !TradeSystem.AllowsTraderItem(buyer, goods, false)) return false;
            var before = GameEvent.New("BeforeTrade");
            before.SetParameter("Buyer", (object)buyer);
            before.SetParameter("Trader", (object)seller);
            before.SetParameter("Item", (object)goods);
            before.SetParameter("Price", price);
            return buyer.FireEventAndRelease(before);
        }

        internal static bool OfferedUnit(Entity actor, Entity buyer, Entity item, string goods)
        {
            if (actor == null || item == null || item.BlueprintName != goods || string.IsNullOrEmpty(item.ID)
                || item.GetPart<PhysicsPart>()?.InInventory != actor
                || actor.GetPart<InventoryPart>() is not { } pack || !pack.Objects.Contains(item)
                || pack.Objects.Count(i => i?.ID == item.ID) != 1
                || BarterDeal.Units(item) < 1 || !LooseStock.IsFree(item) || CommercialLotPart.Held(item)
                || EarnedStockPart.Committed(actor, item)
                || !MerchantStockService.ValidFreshPayload(item) || MerchantStockService.Key(actor, item) == null
                || !TradeSystem.AllowsTraderItem(buyer, item, false)) return false;
            return !LooseStock.ListedInGroundedInventory(actor.SpatialZone, item, actor)
                && !MaterialProcessStock.ListedInGroundedContainer(actor.SpatialZone, item);
        }

        internal static bool MoveExact(Entity from, Entity to, Entity item, InventoryTransaction tx)
        {
            var source = from?.GetPart<InventoryPart>();
            var destination = to?.GetPart<InventoryPart>();
            if (source == null || destination == null || from == to || item == null
                || !source.Objects.Contains(item) || destination.Objects.Contains(item)
                || item.GetPart<PhysicsPart>()?.InInventory != from || !tx.TryClaim(item, to, "CommercialTransfer"))
                return false;
            var debit = InventoryTransferSnapshot.Capture(source);
            tx.Do(null, debit.Restore);
            if (!debit.Apply(() => source.RemoveObject(item))) return false;
            var credit = InventoryTransferSnapshot.Capture(destination, item);
            tx.Do(null, credit.Restore);
            return credit.Apply(() => destination.AddRetrievedObject(item)) && credit.ClaimChanges(tx, to, "ReceiveGoods");
        }

        // A counter purchase has no worker, journey, or fare. Keep the item
        // intact until the receiving job has had a chance to identify it.
        internal static bool TryPurchase(Entity seller, Entity buyer, string job, Entity item,
            int units, int quotedPrice, InventoryTransaction tx, out Entity received)
        {
            received = null;
            if (tx == null || item == null || units < 1 || quotedPrice <= 0) return false;
            string key = MerchantStockService.Key(seller, item);
            int count = BarterDeal.Units(item);
            bool ValidParties() => Beside(seller, buyer) && Willing(seller, buyer)
                && Tender.For(seller) == TenderKind.Drams && Tender.For(buyer) == TenderKind.Drams
                && MerchantStockService.CounterAvailable(seller) && MerchantStockService.CounterAvailable(buyer)
                && WorkEscrowPart.Spendable(buyer) >= quotedPrice;
            bool Current() => ValidParties() && quotedPrice == Price(seller, item, units)
                && CommercialStock.Read(seller, item.BlueprintName).Offers(item, units)
                && CommercialNeed.Room(buyer, job, item, WorldClock.CurrentTick) >= units
                && key != null && MerchantStockService.Key(seller, item) == key && BarterDeal.Units(item) == count;
            if (!Current() || !tx.TryClaim(item, buyer, "CommercialPurchase")
                || !Consent(seller, buyer, item, quotedPrice) || !Current()) return false;

            string id = "sale-" + Guid.NewGuid().ToString("N");
            if (!CommercialLotPart.TryIsolate(seller, item, key, id, units, tx, out var lot)
                || !CommercialLotPart.TryRelease(lot, id, tx) || !MoveExact(seller, buyer, lot, tx)) return false;
            tx.DeferCurrencyTransfer(buyer, seller, quotedPrice);
            tx.BeforeCommit(() => ValidParties() && Price(seller, lot, units) == quotedPrice
                && MerchantStockService.Key(buyer, lot) == key && BarterDeal.Units(lot) == units
                && !seller.GetPart<InventoryPart>().Objects.Contains(lot));
            received = lot;
            return true;
        }
    }
}
