using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Optional table service during an actual stop. The customer
    /// can spend settled wages. A refused serving never reverses delivery.</summary>
    public sealed class ArrivalMealPart : Part, IDescribeState
    {
        public Entity Customer, Pantry;
        public string Purpose, LastVisit, Goods;
        public int Price, Meals, Earned;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 49;
        public string DescribeState(DescribeContext context) => context.Owner != ParentEntity ? null :
            $"Road table · {Price} drams for a serving. Served {Meals}.";

        internal static void Offer(Entity host, Entity guest, string purpose, string visit, InventoryTransaction tx)
        {
            var matches = host.Parts.OfType<ArrivalMealPart>().Where(m => m.Customer == guest && m.Purpose == purpose).Take(2).ToArray();
            if (matches.Length == 1)
                tx.AfterCommit(() => BusinessAction.Try(t => matches[0].Serve(host, guest, purpose, visit, t)));
        }

        bool Serve(Entity host, Entity guest, string purpose, string visit, InventoryTransaction tx)
        {
            int price = Price;
            var pantry = Pantry;
            var pack = pantry?.GetPart<InventoryPart>();
            bool Ready() => ParentEntity == host && Customer == guest && Purpose == purpose && Price == price
                && LastVisit != visit && Pantry == pantry && pantry.GetPart<InventoryPart>() == pack
                && LocalLabor.Sound(pantry) && LocalGatheringClaims.Ground(pantry, host.SpatialZone) && CommercialExchange.Beside(host, pantry)
                && CommercialExchange.Beside(host, guest) && CommercialExchange.Willing(host, guest)
                && MerchantStockService.CounterAvailable(host) && !WorkerCalendarPart.Booked(host)
                && Tender.For(host) == TenderKind.Drams
                // Save one roadside fee out of wages for the next journey.
                && WorkEscrowPart.Spendable(guest) >= (long)price
                    + System.Math.Max(0, guest.GetPart<RoadsideVisitorPart>()?.MaxFee ?? 0);
            if (pack == null || price <= 0 || Earned > int.MaxValue - price || string.IsNullOrEmpty(visit)
                || !Ready() || !tx.TryClaimAction(host) || !tx.TryClaim(host, guest, "ServeRoadMeal")) return false;
            var food = pack.Objects.FirstOrDefault(i => i.BlueprintName == Goods && i.HasPart<FoodPart>()
                && BarterDeal.Units(i) == 1 && LooseStock.IsFree(i) && pack.CanConsumeOne(i));
            if (food == null || !LocalLabor.Consume(pack, food, tx)) return false;
            var before = (LastVisit, Meals, Earned);
            tx.BeforeCommit(() => Ready() && before == (LastVisit, Meals, Earned));
            tx.DeferCurrencyTransfer(guest, host, price);
            tx.ApplyAtCommit(() => { LastVisit = visit; Meals++; Earned += price; },
                () => (LastVisit, Meals, Earned) = before);
            return true;
        }
    }
}
