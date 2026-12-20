using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>One output on consignment for a particular use. A maker
    /// sells only at the counter where they work. A carrier still needs
    /// a separate order, escrow, the correct lot and a walkable way home.</summary>
    public sealed class LocalExportPart : Part, IForwardSource
    {
        public Entity Maker, Lot;
        public string Purpose, Goods, LastInput;
        public int Sold, Earned;
        string IForwardSource.ExportPurpose => Purpose;
        Entity IForwardSource.AvailableLot => Lot;
        internal bool Full => Lot != null && Lot.GetPart<PhysicsPart>()?.InInventory == ParentEntity;

        internal static LocalExportPart Find(Entity counter, string purpose)
        {
            LocalExportPart match = null;
            foreach (var part in counter.Parts)
                if (part is LocalExportPart sale && sale.Purpose == purpose)
                {
                    if (match != null) return null;
                    match = sale;
                }
            return match;
        }

        internal bool TrySell(Entity worker, Entity unit, string input, int price, InventoryTransaction tx)
        {
            var shop = ParentEntity;
            var previous = (Lot, LastInput, Sold, Earned);
            string goods = Goods;
            bool Here() => Maker == worker && ParentEntity == shop && Find(shop, Purpose) == this
                && (Lot, LastInput, Sold, Earned) == previous && !Full && Goods == goods
                && LocalLabor.CanTrade(worker, shop) && WorkEscrowPart.Spendable(shop) >= price;
            if (price <= 0 || Earned > int.MaxValue - price || string.IsNullOrEmpty(input) || LastInput == input
                || unit?.BlueprintName != goods || BarterDeal.Units(unit) != 1 || !LooseStock.IsFree(unit)
                || !MerchantStockService.ValidFreshPayload(unit) || !Here()
                || !tx.TryClaim(worker, shop, "LocalExport") || !tx.TryClaim(shop, worker, "LocalExport")
                || !TradeSystem.CanBeTraded(unit, worker, shop, "Sell") || !CommercialExchange.MoveExact(worker, shop, unit, tx))
                return false;
            tx.BeforeCommit(() => Here() && CommercialStock.Read(shop, goods).Offers(unit, 1)
                && unit.GetPart<PhysicsPart>()?.InInventory == shop && BarterDeal.Units(unit) == 1);
            tx.DeferCurrencyTransfer(shop, worker, price);
            tx.ApplyAtCommit(() => { Lot = unit; LastInput = input; Sold++; Earned += price; },
                () => (Lot, LastInput, Sold, Earned) = previous);
            return true;
        }
    }

    /// <summary>A local end buyer pays for the actual received lot, either
    /// eating a serving or taking possession for the next workshop batch.</summary>
    public sealed class LocalPurchasePart : Part, IWorldAppointment
    {
        public Entity Counter, Client;
        public string Purpose, Goods, LastLot;
        public int Price, NextTick, Bought;
        public bool Eat;
        string IWorldAppointment.AppointmentID => "purchase." + Purpose;
        int IWorldAppointment.Due => NextTick;

        void IWorldAppointment.Review(int tick)
        {
            NextTick = LocalLabor.Tomorrow(tick);
            if (ParentEntity.GetPart<JourneySchedulePart>()?.StopNewDepartures != true)
                BusinessAction.Try(t => TryBuy(tick, t));
        }

        internal bool TryBuy(int now, InventoryTransaction tx)
        {
            var shop = Counter;
            var buyer = Client;
            if (shop == null || buyer == null) return false;
            var record = ForwardStockPart.Unused(shop, Purpose);
            var item = record?.Cargo;
            int fee = Price;
            bool Ready() => Counter == shop && Client == buyer && Price == fee && record.Cargo == item
                && record.LotID == item.ID && record.Purpose == Purpose && record.ParentEntity == shop
                && item.BlueprintName == Goods && WorkEscrowPart.Spendable(buyer) >= fee
                && LocalLabor.CanTrade(buyer, shop);
            if (item == null || fee <= 0 || !Ready() || item.ID == LastLot || BarterDeal.Units(item) != 1
                || !CommercialStock.Read(shop, Goods).Offers(item, 1)
                || !tx.TryClaimAction(buyer) || !tx.TryClaim(buyer, shop, "BuyReturn")
                || !tx.TryClaim(shop, buyer, "SellReturn") || !tx.TryClaim(item, buyer, "BuyReturn")
                || !CommercialExchange.Consent(shop, buyer, item, fee) || !Ready()
                || !CommercialStock.Read(shop, Goods).Offers(item, 1)) return false;
            if (Eat)
            {
                if (!item.HasPart<FoodPart>() || !LocalLabor.Consume(shop.GetPart<InventoryPart>(), item, tx)) return false;
            }
            else
            {
                if (!CommercialExchange.MoveExact(shop, buyer, item, tx)) return false;
                tx.BeforeCommit(() => LocalGatheringClaims.Carried(item, buyer, buyer.GetPart<InventoryPart>())
                    && LocalLabor.Fits(buyer.GetPart<InventoryPart>()));
            }
            if (!record.TryStageUse(now, buyer.ID, tx)) return false;
            var prior = (LastLot, Bought);
            tx.DeferCurrencyTransfer(buyer, shop, fee);
            tx.BeforeCommit(Ready);
            tx.ApplyAtCommit(() => { LastLot = item.ID; Bought++; }, () => (LastLot, Bought) = prior);
            return true;
        }
    }
}
