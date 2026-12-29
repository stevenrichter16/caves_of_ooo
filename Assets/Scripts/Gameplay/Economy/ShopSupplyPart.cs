using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>An ordinary business input, distinct from player projects.
    /// A retail sale or any other uncommitted supply can satisfy the need.</summary>
    public sealed class ShopSupplyPart : Part, ICommercialNeed
    {
        public string Use, Site, Goods;
        public int Target, LandedLimit, ContractPrice;
        public bool Dedicated, ProtectDelivery;
        string ICommercialNeed.Purpose => Use;

        int ICommercialNeed.OpenUnits(Entity sample, int tick)
        {
            var buyer = ParentEntity;
            if (buyer?.SpatialZone?.ZoneID != Site || string.IsNullOrEmpty(Site)
                || sample?.BlueprintName != Goods || !MerchantStockService.ValidFreshPayload(sample)
                || Target < 1 || LandedLimit <= 0) return 0;
            // The booking owns its slot through collection, processing or
            // authorized disposition. Mere removal from a shelf is not use.
            if ((Dedicated || ProtectDelivery) && ForwardStockPart.HasOutstanding(buyer, Use)) return 0;
            if (Dedicated) return 1;
            var reading = CommercialStock.Read(buyer, Goods);
            return reading.Owner == buyer ? Math.Max(0, Target - reading.Available) : 0;
        }

        internal static ShopSupplyPart Find(Entity owner, string use)
        {
            if (owner == null || string.IsNullOrEmpty(use)) return null;
            ShopSupplyPart match = null;
            foreach (var part in owner.Parts)
            {
                if (part is not ShopSupplyPart job || job.ParentEntity != owner || job.Use != use) continue;
                if (match != null) return null;
                match = job;
            }
            return match;
        }

        // A customer with an earned ticket can commission a return pickup
        // even if the other shop still holds the last outward delivery.
        // The quote checks actual room, supply, funds and competing bookings.
        internal bool MayCollectReturn()
        {
            if (!ProtectDelivery) return false;
            if (Dedicated) return true;
            foreach (var part in ParentEntity.Parts)
                if (part is PaidCounterWorkPart work && work.Use == Use && work.Completed < work.Tickets
                    && work.Fee > 0 && CommercialExchange.Willing(ParentEntity, work.Customer)
                    && WorkEscrowPart.Spendable(work.Customer) >= work.Fee) return true;
            return false;
        }

        internal static bool Permitted(Entity seller, Entity item, string purpose)
        {
            bool assigned = false;
            foreach (var part in seller.Parts)
                if (part is IForwardSource source && source.ExportPurpose == purpose)
                {
                    if (assigned || item == null || item != source.AvailableLot || BarterDeal.Units(item) != 1)
                        return false;
                    assigned = true;
                }
            return assigned || !EarnedStockPart.Committed(seller, item);
        }

        internal Entity Select(Entity seller, CommercialStock stock)
        {
            var item = stock.FindLot(1);
            if (EarnedStockPart.Committed(seller, item))
                item = seller.GetPart<InventoryPart>().Objects.Find(i => stock.Offers(i, 1)
                    && !EarnedStockPart.Committed(seller, i));
            foreach (var part in seller.Parts)
                if (part is IForwardSource source && source.ExportPurpose == Use)
                    item = source.AvailableLot;
            return item != null && stock.Offers(item, 1) && Permitted(seller, item, Use) ? item : null;
        }

        internal CommercialQuote Request(string key, Entity seller, Entity worker, int wage, int deadline,
            JourneyPart sharing = null)
        {
            var offer = CommercialStock.Read(seller, Goods);
            var item = Select(seller, offer);
            int price = ContractPrice == 0 ? CommercialExchange.Price(seller, item, 1) : ContractPrice;
            if (item == null || price <= 0 || wage <= 0 || (long)price + wage > LandedLimit) return null;
            var q = new CommercialQuote(key, Use, seller, ParentEntity, worker, item, 1, offer.Retained, price, wage, deadline);
            return q.Current(WorldClock.CurrentTick, sharing) ? q : null;
        }
    }

    public static class TradePosts
    {
        // A random pacing step can strand a loaded journey or leave a
        // worksite unattended when the player leaves before the return.
        internal static bool HoldsPosition(Entity actor)
        {
            if (actor.HasPart<JourneyPart>() || actor.HasPart<LocalProducerPart>()
                || actor.HasTag("Stockyard") || OnDuty(actor)) return true;
            if (TurnManager.World is not { } world) return false;
            foreach (var part in world.Parts)
                switch (part)
                {
                    case TradeServicePart line when line.Worker == actor && !line.Paused:
                    case BarterCircuitPart swap when swap.Worker == actor && !swap.Paused:
                    case GatheringShiftPart shift when shift.Worker == actor && shift.NextTick >= 0:
                        return true;
                }
            return false;
        }

        // Furniture offers can keep a resident away indefinitely. A standing
        // order needs its actual recipient, even between the porter's visits.
        // Read the world contracts so cancelled posts need no tag cleanup.
        internal static bool OnDuty(Entity resident)
        {
            if (resident?.HasPart<TraderPart>() != true || TurnManager.World is not { } world) return false;
            foreach (var part in world.Parts)
                switch (part)
                {
                    case TradeServicePart line when line.Home == resident || line.Away == resident:
                        if (!line.Paused || line.Worker?.GetPart<FreightStopsPart>()?.DutyID == line.LastOrderID
                            && line.LastOrderID != null) return true;
                        break;
                    case BarterCircuitPart swap when swap.Home == resident || swap.Away == resident:
                        if (!swap.Paused || swap.Worker?.GetPart<ExchangeDutyPart>()?.ID == swap.LastOrderID
                            && swap.LastOrderID != null) return true;
                        break;
                    case CounterSchedulePart schedule when schedule.Merchant == resident && !schedule.Paused:
                    case MarketSupplyPart market when market.Buyer == resident && market.NextTick >= 0:
                        return true;
                }
            return false;
        }

        // Candidate positions only. The walker tests the body, load and hazards.
        public static IEnumerable<TravelPoint> Stances(Entity counter)
        {
            var zone = counter?.SpatialZone;
            var at = zone?.GetEntityCell(counter);
            if (at == null || at.Level != WalkLevel.Ground) yield break;
            for (int y = at.Y - 1; y <= at.Y + 1; y++)
            for (int x = at.X - 1; x <= at.X + 1; x++)
            {
                if (x == at.X && y == at.Y) continue;
                if (zone.GetCell(x, y) != null) yield return new TravelPoint(zone.ZoneID, x, y);
            }
        }
    }
}
