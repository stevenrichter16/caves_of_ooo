namespace CavesOfOoo.Core
{
    // Links two purchases by their *actual received units*. Local retail
    // inventory is never a substitute for a missing consignment.
    internal interface IForwardSource
    {
        string ExportPurpose { get; }
        Entity AvailableLot { get; }
    }

    public sealed partial class ForwardStockPart : Part, IForwardSource
    {
        public string Intake, Onward, Exchange, LastReturnedID;
        public int Returns, ReturnedAt = -1;
        public Entity Returned, Receiver;
        string IForwardSource.ExportPurpose => Onward;
        Entity IForwardSource.AvailableLot => Returned != null && Returned.ID == LastReturnedID
            && Returned.GetPart<PhysicsPart>()?.InInventory == ParentEntity ? Returned : null;

        internal CommercialOrderPart Waiting => Unused(ParentEntity, Intake);
        internal static CommercialOrderPart Unused(Entity owner, string purpose)
        {
            CommercialOrderPart result = null;
            foreach (var part in owner.Parts)
                if (part is CommercialOrderPart sale && sale.Purpose == purpose && sale.Buyer == owner
                    && sale.Phase == CommercialPhase.Accepted && sale.UsedAt == -1)
                {
                    if (result != null) return null;
                    result = sale;
                }
            return result;
        }

        internal static bool HasOutstanding(Entity owner, string purpose)
        {
            foreach (var part in owner.Parts)
                if (part is CommercialOrderPart sale && sale.Purpose == purpose && sale.Buyer == owner
                    && sale.Phase == CommercialPhase.Accepted && sale.UsedAt < 0) return true;
            return false;
        }

        // One return berth, independent of the one incoming ration. A
        // booked or missing final load still ties up its own allowance.
        internal bool ReturnRoom()
        {
            if (Returned == null) return Returns == 0;
            if (Receiver == null) return false;
            foreach (var part in Receiver.Parts)
                if (part is CommercialOrderPart sale && sale.Purpose == Onward && sale.Seller == ParentEntity
                    && sale.Cargo == Returned && sale.LotID == LastReturnedID
                    && sale.Phase == CommercialPhase.Accepted && sale.ReceivedAt >= ReturnedAt) return true;
            return false;
        }
    }
}
