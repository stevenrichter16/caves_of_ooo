using System;
using System.Globalization;
using System.Linq;

namespace CavesOfOoo.Core
{
    public sealed partial class TradeServicePart
    {
        // Compare only unresolved requests that would actually lose a
        // needed resource to this booking. A missed opportunity is not a
        // reservation. An unfundable or impassable job cannot block trade.
        internal bool OlderRequestFits(CommercialQuote offer, int tick, OverworldZoneManager map)
        {
            foreach (var part in ParentEntity.Parts)
            {
                if (part is not TradeServicePart other || other == this || other.Paused
                    || other.WaitingSince < 0 || other.NextTick < 0 || other.Worker == null
                    || other.Interval < 1 || (long)other.NextTick - tick > other.Interval
                    || other.Home == null || other.Away == null
                    || !Precedes(other.WaitingSince, other.ServiceID, WaitingSince, ServiceID)
                    || ShopSupplyPart.Find(other.Away, other.Use) is not { } job) continue;
                bool samePurse = Away == other.Away;
                bool sameLot = Home == other.Home && offer.Source.BlueprintName == job.Goods;
                if (!samePurse && !sameLot) continue;
                int limit = (int)Math.Min(int.MaxValue, (long)tick + other.Interval);
                string key = other.ServiceID + "." + tick.ToString(CultureInfo.InvariantCulture);
                var older = job.Request(key, other.Home, other.Worker, other.Wage, limit);
                if (older == null || !Contend(offer, older)
                    || !ParentEntity.GetPart<EstablishedRoadPart>().TryGet(other.RoadID, out var road)
                    || road.WorldSeed != map.WorldSeed || road.PolicyVersion != WalkPlan.PolicyVersion) continue;
                if (other.SelectCircuit(older, map, road) != null) return true;
            }
            return false;
        }

        internal static bool Precedes(int age, string key, int otherAge, string otherKey) =>
            age >= 0 && (otherAge < 0 || age < otherAge || age == otherAge && string.CompareOrdinal(key, otherKey) < 0);

        internal static bool Contend(CommercialQuote a, CommercialQuote b) =>
            a.Buyer == b.Buyer && (long)a.Cost + b.Cost > WorkEscrowPart.Spendable(a.Buyer)
            || a.Seller == b.Seller && a.Source.BlueprintName == b.Source.BlueprintName
                && CommercialStock.Read(a.Seller, a.Source.BlueprintName, Math.Max(a.Retain,b.Retain)).Available < (long)a.Units + b.Units;

        void ReviewOverdue()
        {
            if (string.IsNullOrEmpty(LastOrderID) || Home?.SpatialZone is not { } zone
                || FreightStopsPart.Order(Away, LastOrderID) is not { Phase: CommercialPhase.InTransit } order
                || order.Deadline > WorldClock.CurrentTick || CommercialExchange.Beside(Worker, Home)) return;
            var search = SearchCommissionPart.Find(ParentEntity, "find." + LastOrderID)
                ?? SearchCommissionPart.Post(Home, order, RoadID, 3, WorldClock.DayLengthTicks / 2);
            if (search?.Outcome != SearchOutcome.Vacancy) return;
            // A real relief worker must be nearby and free. No replacement
            // appears because an order is late.
            foreach (var candidate in zone.GetEntitiesWithTag("Creature")
                .Where(e => e != Worker && e.HasPart<TravelCarePart>() && CommercialExchange.Beside(e, Home))
                .OrderBy(e => zone.GetEntityCell(e).Y).ThenBy(e => zone.GetEntityCell(e).X))
                if (search.Hire(candidate)) break;
        }
    }
}
