using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Join a funded quote to independently established outward
    /// and home walks. The second purchase remains optional and unfunded.</summary>
    internal sealed partial class FreightCircuit
    {
        internal readonly CommercialQuote Outward;
        internal readonly IReadOnlyList<TravelPoint> There, Home;
        private readonly string homeUse;
        private readonly int homeWeight;
        private readonly bool pickupOnly;
        private readonly CargoRoute equipmentRoute;

        private FreightCircuit(CommercialQuote quote, IReadOnlyList<TravelPoint> outward,
            IReadOnlyList<TravelPoint> home, string use, int weight, CargoRoute gear = null, bool pickupOnly = false)
        {
            this.pickupOnly = pickupOnly;
            Outward = quote;
            There = Array.AsReadOnly(outward.ToArray());
            Home = Array.AsReadOnly(home.ToArray());
            homeUse = use; homeWeight = weight; equipmentRoute = gear;
        }

        internal static FreightCircuit Inspect(CommercialQuote quote, OverworldZoneManager world,
            IReadOnlyList<TravelPoint> outward, IReadOnlyList<TravelPoint> home,
            string returnUse = null, int returnWeight = 0, bool pickupOnly = false)
        {
            if (quote == null || quote.Carrier != null || world == null || outward == null || home == null
                || outward.Count < 2 || home.Count < 2 || returnWeight < 0
                || !outward[0].Equals(home[home.Count - 1]) || !home[0].Equals(outward[outward.Count - 1])) return null;
            if (pickupOnly && (quote.Purpose != returnUse || returnWeight <= 0
                || (long)HandlingService.GetWeight(quote.Source) * quote.Units > returnWeight)) return null;
            var plan = new FreightCircuit(quote, outward, home, returnUse, returnWeight, pickupOnly: pickupOnly);
            return plan.Current(world) ? plan : null;
        }

        private bool Current(OverworldZoneManager world)
        {
            var q = Outward;
            if (!q.Current(WorldClock.CurrentTick) || !CommercialExchange.Beside(pickupOnly ? q.Buyer : q.Seller, q.Worker)
                || q.Worker.HasPart<JourneyPart>() || q.Worker.Parts.Any(p => p is IJourneyVisit)
                || q.Worker.SpatialZone is not { } origin || WorldLocationContext.For(origin) != world
                || origin.ZoneID != There[0].ZoneID
                || origin.GetEntityCell(q.Worker) != origin.GetCell(There[0].X, There[0].Y, There[0].Level)
                || !TradePosts.Stances(pickupOnly ? q.Seller : q.Buyer).Contains(Home[0])) return false;
            long outboundWeight = (long)HandlingService.GetWeight(q.Source) * q.Units;
            return outboundWeight > 0 && outboundWeight <= int.MaxValue && Traversable(world, (int)outboundWeight);
        }

        bool Traversable(OverworldZoneManager world, int outboundWeight)
        {
            var q = Outward;
            if (equipmentRoute != null)
                return CargoRoutePlanner.Recheck(equipmentRoute, world, q.Worker, q.Carrier.Box, outboundWeight);
            return q.Carrier == null
                && Walkable(There, world, q.Worker, pickupOnly ? 0 : outboundWeight)
                && Walkable(Home, world, q.Worker, homeWeight);
        }

        internal static bool Walkable(IReadOnlyList<TravelPoint> path, OverworldZoneManager world,
            Entity worker, int weight)
        {
            var rules = new WalkRules { ExtraWeight = weight };
            for (int i = 1; i < path.Count; i++)
                if (!TravelPlanner.CanStep(world, worker, path[i - 1], path[i], rules)) return false;
            return true;
        }

        internal bool TryBook(OverworldZoneManager world, JourneySchedulePart schedule, InventoryTransaction tx,
            bool allowDiversion = false, string alternateRoadID = null, string roadID = null, int revision = 1)
        {
            if (schedule == null || schedule.StopNewDepartures || !Current(world)
                || !CommercialOrderPart.TryBook(Outward, tx, out var sale)) return false;
            var worker = Outward.Worker;
            var path = There.Concat(Home.Skip(1)).ToArray();
            int counter = There.Count - 1;
            if (!JourneyPart.TryBind(worker, sale.DutyID, sale.EmployerID, path, revision,
                    new[] { 0, counter, path.Length - 1 }, tx)) return false;
            if (equipmentRoute != null && !CargoRoutePart.Attach(worker, sale.ExternalBox, equipmentRoute, tx)) return false;
            var origin = pickupOnly ? sale.Buyer : sale.Seller;
            var destination = pickupOnly ? sale.Seller : sale.Buyer;
            var stops = new FreightStopsPart
            {
                Home = origin, Away = destination, PickupOnly = pickupOnly, DutyID = sale.DutyID, Counter = counter,
                ReturnUse = homeUse, ReturnWeight = homeWeight, Deadline = sale.Deadline, Wage = sale.Wage,
                AllowDiversion = allowDiversion, AlternateRoadID = allowDiversion ? alternateRoadID : null,
                SignedRoad = allowDiversion ? roadID : null
            };
            tx.Do(() => worker.AddPart(stops), () => worker.RemovePart(stops));
            tx.BeforeCommit(() => worker.GetPart<FreightStopsPart>() == stops
                && worker.Parts.Count(p => p is IJourneyVisit) == 1
                && CommercialExchange.Beside(worker, origin)
                && TradePosts.Stances(destination).Contains(Home[0])
                && Traversable(world, InventoryPart.GetItemWeight(sale.Cargo)));

            return schedule.TryEnroll(worker, tx);
        }
    }
}
