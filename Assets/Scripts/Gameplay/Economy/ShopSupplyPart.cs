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
        // Furniture offers can keep a resident away indefinitely. A standing
        // order needs its actual recipient, even between the porter's visits.
        // Read the world contracts so cancelled posts need no tag cleanup.
        internal static bool OnDuty(Entity resident) => OnDuty(resident,null,out _);

        // The agreed stop is the porter's square. A chair beside the merchant's
        // original counter may leave one of several stops beyond arm's reach.
        internal static bool OnDuty(Entity resident, Cell seat, out bool missesStop)
        {
            missesStop = false;
            if (resident?.HasPart<TraderPart>() != true || TurnManager.World is not { } world) return false;
            var roads = seat == null ? null : world.GetPart<EstablishedRoadPart>();
            bool working = false;
            foreach (var part in world.Parts)
            {
                string roadID;
                bool home;
                switch (part)
                {
                    case TradeServicePart line when line.Home == resident || line.Away == resident:
                        if (line.Paused && (line.LastOrderID == null
                            || line.Worker?.GetPart<FreightStopsPart>()?.DutyID != line.LastOrderID)) continue;
                        roadID = line.RoadID;
                        home = line.Home == resident;
                        break;
                    case BarterCircuitPart swap when swap.Home == resident || swap.Away == resident:
                        if (swap.Paused && (swap.LastOrderID == null
                            || swap.Worker?.GetPart<ExchangeDutyPart>()?.ID != swap.LastOrderID)) continue;
                        roadID = swap.RoadID;
                        home = swap.Home == resident;
                        break;
                    case CounterSchedulePart schedule when schedule.Merchant == resident && !schedule.Paused:
                    case MarketSupplyPart market when market.Buyer == resident && market.NextTick >= 0:
                        working = true;
                        continue;
                    default:
                        continue;
                }
                working = true;
                if (roads == null) return true;
                if (!roads.TryGet(roadID,out var road)) continue;
                var stop = (home ? road.Outward : road.Home)[0];
                if (seat.ParentZone?.ZoneID != stop.ZoneID || seat.Level != stop.Level
                    || AIHelpers.ChebyshevDistance(seat.X,seat.Y,stop.X,stop.Y) != 1)
                {
                    missesStop = true;
                    return true;
                }
            }
            return working;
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
