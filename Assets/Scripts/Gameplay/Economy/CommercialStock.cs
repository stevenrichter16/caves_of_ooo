using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>A disposable observation of one counter. No claim, price, or consent.</summary>
    public readonly struct CommercialStock
    {
        public readonly Entity Owner;
        public readonly string Blueprint;
        public readonly int Ordinary, Retained;
        public int Available => Math.Max(0, Ordinary - Retained);
        private readonly List<Entity> lots;

        private CommercialStock(Entity owner, string blueprint, int held, int retain, List<Entity> stock)
        { Owner = owner; Blueprint = blueprint; Ordinary = held; Retained = retain; lots = stock; }

        // A customer's paid delivery can share a blueprint with shelf stock.
        // A supplier cannot satisfy the shop's target with that reserved lot.
        internal int Uncommitted
        {
            get
            {
                if (lots == null) return 0;
                int count = Ordinary;
                foreach (var lot in lots)
                    if (EarnedStockPart.Committed(Owner, lot)) count -= BarterDeal.Units(lot);
                return Math.Max(0, count);
            }
        }

        internal int LargestLot => lots == null || lots.Count == 0 ? 0 : lots.Max(BarterDeal.Units);

        public Entity FindLot(int units)
        {
            if (units < 1 || units > Available) return null;
            // Prefer the exact quantity to avoid gratuitous splits. Execution must
            // re-read the projection under claims and verify a legal split.
            return lots.Find(i => BarterDeal.Units(i) == units)
                ?? lots.Find(i => BarterDeal.Units(i) > units);
        }

        public bool Offers(Entity item, int units) =>
            units > 0 && Available >= units && lots.Contains(item) && BarterDeal.Units(item) >= units;

        public static CommercialStock Read(Entity owner, string blueprint, int retain = 0)
        {
            if (string.IsNullOrEmpty(blueprint) || retain < 0 || !MerchantStockService.CounterAvailable(owner))
                return default;
            return Scan(owner, blueprint, Math.Max(retain, MerchantStockService.RetailMinimum(owner, blueprint)));
        }

        // The trade screen holds the counter busy. Its own receipt may count the
        // free goods, but cannot offer a lot or open the counter to another job.
        internal static int? CountForSaleReceipt(Entity owner, string blueprint)
        {
            if (!MerchantStockService.HasCounter(owner)) return null;
            var stock = Scan(owner, blueprint, 0);
            return stock.Owner == owner ? stock.Uncommitted : null;
        }

        private static CommercialStock Scan(Entity owner, string blueprint, int floor)
        {
            var stock = new List<Entity>();
            var pack = owner.GetPart<InventoryPart>();
            long held = 0;
            foreach (var item in pack.Objects)
            {
                if (item?.BlueprintName != blueprint || !LooseStock.IsFree(item)
                    || MerchantStockService.IsSpecial(owner, item)
                    || !TradeSystem.AllowsTraderItem(owner, item, true)
                    || MerchantStockService.Key(owner, item) == null
                    || !MerchantStockService.ValidFreshPayload(item)) continue;
                if (string.IsNullOrEmpty(item.ID) || pack.Objects.Count(i => i?.ID == item.ID) != 1)
                    return default;
                stock.Add(item);
                held += BarterDeal.Units(item);
            }
            return new CommercialStock(owner, blueprint, (int)Math.Min(held, int.MaxValue), floor, stock);
        }
    }
}
