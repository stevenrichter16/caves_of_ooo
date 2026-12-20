using System;
using System.Globalization;
using System.Linq;

namespace CavesOfOoo.Core
{
    // An optional standing supply request for a finite run of paid work.
    // Enrolling this part is a content decision. It creates no inventory,
    // actors, demand, journey, route, equipment or funds on its own.
    public sealed class BulkFreightPart : Part, IWorldAppointment
    {
        public string ID, Purpose;
        public string[] Corridor;
        public Entity Supplier, Counter, Customer, Worker, Box;
        public int StanceX, StanceY, ParkingX, ParkingY;
        public int NextTick, Batch, Wage, Departures, RepairFee;
        public bool AllowSplit, Paused;
        public ServiceHold Hold;
        string IWorldAppointment.AppointmentID => "bulk." + ID;
        int IWorldAppointment.Due => NextTick;

        void IWorldAppointment.Review(int tick)
        {
            if (ParentEntity != TurnManager.World || tick != WorldClock.CurrentTick || tick < NextTick || NextTick < 0) return;
            NextTick = tick > int.MaxValue - WorldClock.DayLengthTicks ? -1 : tick + WorldClock.DayLengthTicks;
            Hold = Review(tick);
        }

        ServiceHold Review(int tick)
        {
            var schedule = ParentEntity.GetPart<JourneySchedulePart>();
            if (Paused || schedule == null || schedule.StopNewDepartures || NextTick < 0
                || string.IsNullOrEmpty(ID) || Batch <= 0 || Wage <= 0) return ServiceHold.Paused;
            if (!MerchantStockService.CounterAvailable(Counter) || Customer == null
                || !CommercialExchange.Beside(Counter, Customer) || !CommercialExchange.Willing(Counter, Customer)
                || ShopSupplyPart.Find(Counter, Purpose) is not { Dedicated: false } need) return ServiceHold.Closed;
            PaidCounterWorkPart job = null;
            foreach (var part in Counter.Parts)
            {
                if (part is not PaidCounterWorkPart work || work.Use != Purpose || work.Customer != Customer) continue;
                if (job != null) return ServiceHold.Terms;
                job = work;
            }
            if (job == null || job.Fee <= 0 || job.Completed < 0) return ServiceHold.Terms;
            if (job.Completed < job.Tickets) BusinessAction.Try(tx => job.TryServe(tick, tx));
            int demand = Math.Min(job.Tickets - job.Completed, WorkEscrowPart.Spendable(Customer) / job.Fee);
            if (demand <= 0 || CommercialStock.Read(Counter, need.Goods).Available > 0
                || CommercialNeed.Inbound(Counter, Purpose) > 0) return ServiceHold.NoDemand;
            if (!MerchantStockService.CounterAvailable(Supplier)) return ServiceHold.Closed;
            if (Worker?.SpatialZone == null || Worker.HasPart<JourneyPart>() || CombatSystem.IsDeathHandled(Worker))
                return ServiceHold.Occupied;
            var world = WorldLocationContext.For(Worker.SpatialZone);
            if (world == null || WorldLocationContext.For(Counter.SpatialZone) != world || Corridor == null
                || Corridor.Length == 0) return ServiceHold.MissingRoad;
            var stock = CommercialStock.Read(Supplier, need.Goods);
            int requested = Math.Min(demand, Math.Min(need.Target, Batch));
            if (requested <= 0 || stock.Available < 1 || !AllowSplit && stock.Available < requested)
                return ServiceHold.NoSurplus;
            string key = ID + "." + tick.ToString(CultureInfo.InvariantCulture);
            if (RepairFee > 0 && Box?.GetPart<SledLoadPart>()?.Sled is { } sled
                && sled.GetPart<CargoFittingsPart>()?.RunnerFault == true)
                return CargoRepairDutyPart.TryHireBest(key + ".repair", Supplier, Worker, sled, RepairFee)
                    ? ServiceHold.Occupied : ServiceHold.Refused;
            int count = Math.Min(stock.Available, requested);
            // One actual source stack per order. A smaller dispatch is a
            // separately paid trip with the same check of the way home.
            for (; count > 0; count--)
            {
                var lot = stock.FindLot(count);
                if (lot != null)
                {
                    long price = need.ContractPrice == 0 ? CommercialExchange.Price(Supplier, lot, count)
                        : (long)need.ContractPrice * count;
                    if (price > 0 && price + Wage <= int.MaxValue && price + Wage <= (long)need.LandedLimit * count
                        && price + Wage <= WorkEscrowPart.Spendable(Counter))
                    {
                        var q = new CommercialQuote(key, Purpose, Supplier, Counter, Worker, lot, count, stock.Retained,
                            (int)price, Wage, NextTick);
                        var offer = Inspect(world, q);
                        if (offer != null)
                        {
                            if (!BusinessAction.Try(tx => offer.TryBook(world, schedule, tx))) return ServiceHold.Refused;
                            Departures++;
                            return ServiceHold.None;
                        }
                    }
                    else if (!AllowSplit) return ServiceHold.Funds;
                }
                if (!AllowSplit || count <= 1) break;
                if (lot == null) count = Math.Min(count, stock.LargestLot + 1);
            }
            return ServiceHold.Passage;
        }

        internal FreightCircuit Inspect(OverworldZoneManager world, CommercialQuote q)
        {
            if (world == null || q == null || q.Worker != Worker || q.Seller != Supplier || q.Buyer != Counter
                || q.Purpose != Purpose || q.Units < 1 || q.Units > Batch || q.Wage != Wage || q.Carrier != null
                || Worker?.SpatialZone?.GetEntityCell(Worker) is not { } at || Counter?.SpatialZone == null
                || Corridor == null) return null;
            var start = CargoRoutePlanner.Point(at);
            var stop = new TravelPoint(Counter.SpatialZone.ZoneID, StanceX, StanceY);
            if (!TradePosts.Stances(Counter).Contains(stop)) return null;
            long weight = (long)HandlingService.GetWeight(q.Source) * q.Units;
            if (weight <= 0 || weight > int.MaxValue) return null;
            if (Box != null)
            {
                var booking = FreightCircuit.InBox(q, Box, Supplier);
                if (booking == null) return null;
                var pose = new CargoPose(stop, new TravelPoint(stop.ZoneID, ParkingX, ParkingY));
                var route = CargoRoutePlanner.Plan(world, Corridor, Worker, Box, start, pose, (int)weight);
                return FreightCircuit.InspectBox(booking, world, route);
            }
            if (!q.Current(WorldClock.CurrentTick)) return null;
            var there = TravelPlanner.Plan(world, Worker, Corridor, new[] { start }, new[] { stop },
                new WalkRules { ExtraWeight = (int)weight });
            if (!there.Success) return null;
            var back = TravelPlanner.Plan(world, Worker, Corridor, new[] { stop }, new[] { start });
            return back.Success ? FreightCircuit.Inspect(q, world, there.Steps, back.Steps) : null;
        }
    }
}
