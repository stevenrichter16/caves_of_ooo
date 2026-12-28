using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class RoadTravelerPart : ITraderStockPolicy
    {
        public bool Attempted;
        public int LastPrice;

        bool Suitable(Entity item) => item != null && item.BlueprintName == Goods && !item.HasTag("NoTrade")
            && MerchantStockService.ValidFreshPayload(item) && LooseStock.IsFree(item);

        // A local shelf can change between trips. This is a check of the
        // home market only. Nobody reserves or inspects distant stock.
        bool OfferedAtHome() => ParentEntity.SpatialZone.GetReadOnlyEntitiesWithPart<TraderPart>()
            .Any(merchant => merchant != ParentEntity && !merchant.HasPart<RoadTravelerPart>()
                && CommercialExchange.Willing(merchant, ParentEntity)
                && TradeSystem.GetTraderStock(merchant).Any(Suitable));

        bool HasGoods() => !string.IsNullOrEmpty(Goods)
            && ParentEntity?.GetPart<InventoryPart>() is { } pack
            && pack.Objects.Any(item => item.BlueprintName == Goods && item.GetPart<PhysicsPart>()?.InInventory == ParentEntity
                && BarterDeal.Units(item) > 0);

        internal const string TooMany = "The traveler only needs one. Offer a single item.";
        internal static bool SinglePurchase(Entity buyer) =>
            buyer?.GetPart<RoadTravelerPart>() != null;

        // A person running an errand is not a shop. Keep a purchase for
        // its intended use. The trade screen and direct sale share this rule.
        bool ITraderStockPolicy.AllowsTrade(Entity item, bool fromTrader) => !fromTrader && BidForOne(item) > 0;

        // Someone making an errand can offer the same local value that
        // they would pay a shop, up to their own uncommitted purse.
        internal int BidForOne(Entity item)
        {
            if (!NeedsPanel || !Suitable(item) || HasGoods()) return 0;
            return System.Math.Min(CommercialExchange.Price(ParentEntity, item, 1), WorkEscrowPart.Spendable(ParentEntity));
        }

        internal bool HasOffer(Entity seller) => WorkEscrowPart.Spendable(ParentEntity) > 0 && !HasGoods()
            && seller?.GetPart<InventoryPart>()?.Objects.Any(i => i.BlueprintName == Goods
                && i.HasPart<CommercePart>() && TradeSystem.AllowsTraderItem(ParentEntity, i, false)) == true;

        string ICommercialNeed.Purpose => WorkID;
        int ICommercialNeed.OpenUnits(Entity item, int tick) =>
            item?.BlueprintName == Goods && tick == WorldClock.CurrentTick
            && Result == VisitResult.Outward && !HasGoods()
            && ParentEntity.GetPart<JourneyPart>() is { PendingVisit: >= 0 } trip && MyTrip(trip)
            && trip.Current.ZoneID == Destination && CommercialExchange.Beside(ParentEntity, Host) ? 1 : 0;

        bool Shop(int now, InventoryTransaction tx)
        {
            var actor = ParentEntity;
            if (HasGoods()) return Arrive(VisitResult.Supplied, now, tx);

            // A veto rolls back both the payment and the physical unit.
            // Like a local supply visit, the attempt itself cost an action.
            if (Attempted) return Arrive(VisitResult.Declined, now, tx);
            var seller = Host;
            var stock = CommercialStock.Read(seller, Goods);
            var item = stock.FindLot(1);
            if (!CommercialExchange.OfferedUnit(seller, actor, item, Goods))
                return Arrive(VisitResult.Unavailable, now, tx);
            int price = CommercialExchange.Price(seller, item, 1);
            if (price <= 0 || WorkEscrowPart.Spendable(actor) < price || Spent > int.MaxValue - price)
                return Arrive(VisitResult.TooDear, now, tx);

            Attempted = true;
            if (!CommercialExchange.TryPurchase(seller, actor, WorkID, item, 1, price, tx, out var lot)) return false;
            tx.BeforeCommit(() => Host == seller && lot.BlueprintName == Goods
                && LocalLabor.Fits(actor.GetPart<InventoryPart>()) && WorldResourceActions.Carried(actor, lot));
            int previous = LastPrice;
            tx.ApplyAtCommit(() => { Bought++; Spent += price; LastPrice = price; },
                () => { Bought--; Spent -= price; LastPrice = previous; });
            return Arrive(VisitResult.Bought, now, tx);
        }
    }
}
