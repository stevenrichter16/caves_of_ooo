using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>The buyer's proof of purchase and one-time use of an exact lot.
    /// A counter sale starts here. Freight earns the same rights on acceptance.</summary>
    public class PurchaseReceiptPart : Part
    {
        public Entity Seller, Cargo;
        public string OrderID, Purpose, SellerID, BuyerID, LotID, Signature, ConsumedBy;
        public int Units, Price, ReceivedAt = -1, UsedAt = -1;

        internal Entity Buyer => ParentEntity;
        internal virtual bool Accepted => ReceivedAt >= 0;

        internal virtual bool TryStageUse(int tick, string action, InventoryTransaction tx)
        {
            if (UsedAt >= 0 || tick < ReceivedAt || !Accepted) return false;
            tx.Do(() => { UsedAt = tick; ConsumedBy = action; }, () => { UsedAt = -1; ConsumedBy = null; });
            tx.BeforeCommit(() => Accepted && UsedAt == tick && ConsumedBy == action);
            return true;
        }
    }
}
