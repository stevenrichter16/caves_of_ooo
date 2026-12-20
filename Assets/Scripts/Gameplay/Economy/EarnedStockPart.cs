namespace CavesOfOoo.Core
{
    /// <summary>A cash account supported by its sales. Entry may rotate
    /// unrelated retail stock, but never replenish the business purse or
    /// manufacture a line supplied by actual labor.</summary>
    public sealed class EarnedStockPart : Part
    {
        public string Goods;

        // Keep the exact serving or tool available to its customer. The
        // counter still offers other units of the very same product.
        internal static bool Committed(Entity owner, Entity item)
        {
            if (item == null || owner == null || !owner.HasPart<EarnedStockPart>()) return false;
            foreach (var part in owner.Parts)
            {
                if (part is CommercialOrderPart order && order.Buyer == owner && order.Cargo == item
                    && order.Phase == CommercialPhase.Accepted && order.UsedAt < 0
                    && ShopSupplyPart.Find(owner, order.Purpose)?.ProtectDelivery == true) return true;
                if (part is LocalExportPart sale && sale.Lot == item) return true;
                if (part is ForwardStockPart stock && stock.Returned == item) return true;
                if (part is BarterDemandPart barter && (barter.Export == item
                    || barter.Received > barter.Consumed && barter.LastReceived == item)) return true;
            }
            return false;
        }

        internal static bool Supplies(Entity merchant, string goods) =>
            merchant.Parts.Exists(p => p is EarnedStockPart line && line.Goods == goods);
    }
}
