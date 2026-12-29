using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>An independent local trader takes their own stock to an open
    /// bid. A rival can still sell first. The seller walks home either way.</summary>
    public sealed class SupplyVisitPart : Part, IJourneyVisit, IJourneyCompletion, ILocalReturn
    {
        public Entity Buyer, Item;
        public string WorkID, ItemID, Signature;
        public int Price, Due, Units;
        public bool Attempted;

        internal static void Seek(CounterBidPart.Offer offer)
        {
            var buyer = offer.Buyer;
            var zone = buyer.SpatialZone;
            var schedule = TurnManager.World.GetPart<JourneySchedulePart>();
            var map = WorldLocationContext.For(zone);
            if (map == null || schedule == null || schedule.StopNewDepartures) return;
            int now = WorldClock.CurrentTick;
            var sellers = zone.GetReadOnlyEntities().Where(s => s != buyer && !s.HasTag("Player")
                    && s.HasPart<TraderPart>() && s.GetPart<InventoryPart>() is { } pack
                    && pack.Objects.Any(i => i.BlueprintName == offer.Goods))
                .OrderBy(s => SpatialQuery.Distance(zone, s, buyer)).ThenBy(s => s.ID, StringComparer.Ordinal).ToArray();
            foreach (var seller in sellers)
            {
                if (TradePosts.OnDuty(seller) || seller.HasPart<LocalProducerPart>() || seller.HasPart<JourneyPart>()
                    || seller.Parts.Any(p => p is IJourneyVisit or IJourneyCompletion)
                    || !LocalLabor.Ready(seller, buyer, now) || !CommercialExchange.Willing(seller, buyer)
                    || zone.GetEntityCell(seller) is not { } start) continue;
                var stock = CommercialStock.Read(seller, offer.Goods);
                var item = offer.Job.Select(seller, stock);
                if (item == null || !CounterBidPart.CanSupply(offer, seller, item)) continue;
                var path = TravelPlanner.Plan(map, seller, new[] { zone.ZoneID },
                    new[] { CargoRoutePlanner.Point(start) }, TradePosts.Stances(buyer));
                if (!path.Success || path.ExposedVisits != 0) continue;
                var steps = path.Steps.ToList();
                int stop = steps.Count - 1;
                for (int i = stop - 1; i >= 0; i--) steps.Add(steps[i]);
                var visit = new SupplyVisitPart
                {
                    Buyer = buyer, Item = item, ItemID = item.ID, Units = BarterDeal.Units(item),
                    Signature = MerchantStockService.Key(seller, item), WorkID = offer.Key, Price = offer.Price, Due = offer.Due
                };
                var brain = seller.GetPart<BrainPart>();
                var prior = brain.CurrentZone;
                if (BusinessAction.Try(tx =>
                {
                    tx.Do(() => brain.CurrentZone = zone, () => brain.CurrentZone = prior);
                    if (!WorkerCalendarPart.TryReserve(seller, offer.Key, buyer.ID, now, offer.Due, tx)
                        || !JourneyPart.TryBind(seller, offer.Key, buyer.ID, steps, WalkPlan.PolicyVersion, new[] { stop }, tx))
                        return false;
                    tx.Do(() => seller.AddPart(visit), () => seller.RemovePart(visit));
                    return schedule.TryEnroll(seller, tx);
                })) return;
            }
        }

        TravelPoint ILocalReturn.ReturnPoint(JourneyPart trip) => trip.Current;

        bool IJourneyVisit.TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx)
        {
            if (trip.WorkID != WorkID || trip.ParentEntity != ParentEntity) return false;
            // An attempted sale costs the visit even if a trade hook vetoes
            // the transaction. On the next turn leave with the original unit.
            if (Attempted) return true;
            Attempted = true;
            if (Buyer?.GetPart<CounterBidPart>() is not { } bid || !bid.Quote(out var offer)
                || offer.Key != WorkID || offer.Price != Price || offer.Due != Due
                || Item == null || Item.ID != ItemID || BarterDeal.Units(Item) != Units
                || MerchantStockService.Key(ParentEntity, Item) != Signature
                || !CommercialExchange.Beside(ParentEntity, Buyer)
                || !CounterBidPart.CanSupply(offer, ParentEntity, Item)) return true;
            return bid.Buy(offer, ParentEntity, Item, tx);
        }

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule)
        {
            var actor = ParentEntity;
            var trip = actor.GetPart<JourneyPart>();
            return trip?.WorkID == WorkID && BusinessAction.Try(tx =>
            {
                if (!JourneyPart.TryRelease(actor, WorkID, trip.OwnerID, tx)) return false;
                schedule.Withdraw(actor, tx);
                tx.ApplyAtCommit(() => actor.RemovePart(this), () => actor.AddPart(this));
                return true;
            });
        }
    }
}
