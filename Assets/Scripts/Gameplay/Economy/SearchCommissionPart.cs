using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public enum SearchOutcome { Vacancy, Out, Checked, Found, Recovered, Recalled, Returned, Missing }
    /// <summary>One search, with its own fee. A party to the original
    /// contract may act on testimony. A missed appointment alone does not
    /// reveal an actor's position, life status or the lot's current holder.</summary>
    public sealed class SearchCommissionPart : Part, IWorldAppointment
    {
        public string ID, SaleID, RoadID, SubjectID, ReportID;
        public Entity Sponsor, Buyer, Agent;
        public int Fee, Duration, NextTick = -1, HiredAt = -1, CheckedAt = -1, PaidAt = -1;
        public SearchOutcome Outcome, Finding;
        string IWorldAppointment.AppointmentID => "search." + ID;
        int IWorldAppointment.Due => NextTick;
        internal CommercialOrderPart Order => FreightStopsPart.Order(Buyer, SaleID);

        internal static SearchCommissionPart Find(Entity world, string key)
        {
            if (world == null || string.IsNullOrEmpty(key)) return null;
            SearchCommissionPart entry = null;
            foreach (var p in world.Parts)
                if (p is SearchCommissionPart c && c.ID == key)
                {
                    if (entry != null) return null;
                    entry = c;
                }
            return entry;
        }

        internal static SearchCommissionPart Post(Entity sponsor, CommercialOrderPart order, string roadID,
            int fee, int duration)
        {
            var world = TurnManager.World;
            if (sponsor == null || order == null || order.Buyer == null || world == null || fee < 1 || duration < 1
                || sponsor != order.Buyer && sponsor != order.Seller || string.IsNullOrEmpty(order.WorkerID)
                || order.Phase != CommercialPhase.InTransit || !MerchantStockService.CounterAvailable(sponsor)
                || world.GetPart<JourneySchedulePart>() is not { StopNewDepartures: false }
                || world.GetPart<EstablishedRoadPart>() is not { } roads || !roads.TryGet(roadID, out _)
                || world.Parts.Exists(p => p is SearchCommissionPart other && other.SaleID == order.OrderID)) return null;
            var memory = sponsor.GetPart<WayReportsPart>();
            var evidence = memory?.Latest(WayFinding.Seen, order.WorkerID) ?? memory?.Latest(WayFinding.Fallen, order.WorkerID);
            if (evidence == null || !evidence.MayRelay) return null;
            var commission = new SearchCommissionPart { ID = "find." + order.OrderID, SubjectID = order.WorkerID,
                Sponsor = sponsor, Buyer = order.Buyer, SaleID = order.OrderID, RoadID = roadID,
                Fee = fee, Duration = duration, ReportID = evidence.ID };
            world.AddPart(commission);
            return commission;
        }

        internal bool Hire(Entity worker)
        {
            int tick = WorldClock.CurrentTick;
            if (worker == null || Outcome != SearchOutcome.Vacancy || worker.ID == SubjectID
                || Sponsor == null || ParentEntity != TurnManager.World || Find(ParentEntity, ID) != this
                || ParentEntity.GetPart<JourneySchedulePart>() is not { StopNewDepartures: false } schedule
                || !CommercialExchange.Willing(Sponsor, worker) || !CommercialExchange.Beside(worker, Sponsor)
                || worker.HasPart<JourneyPart>() || worker.Parts.Any(p => p is IJourneyVisit or ISearchWork)
                || Order is not { } order || worker == Buyer || worker == order.Seller
                || Sponsor.GetPart<WayReportsPart>()?.Find(ReportID) is not { } fact || fact.SubjectID != SubjectID
                || !fact.MayRelay || Fee <= 0 || Duration <= 0 || Duration >= int.MaxValue - tick
                || WorkEscrowPart.Spendable(Sponsor) < Fee || !MerchantStockService.CounterAvailable(Sponsor)
                || WorldLocationContext.For(worker.SpatialZone) is not { } map
                || ParentEntity.GetPart<EstablishedRoadPart>() is not { } roads || !roads.TryGet(RoadID, out var road)
                || road.WorldSeed != map.WorldSeed || !road.ZoneIDs.Contains(fact.At.ZoneID)) return false;
            var cell = worker.SpatialZone.GetEntityCell(worker);
            var start = new TravelPoint(worker.SpatialZone.ZoneID, cell.X, cell.Y);
            var here = fact.At;
            var near = (from y in Enumerable.Range(here.Y - 1, 3) from x in Enumerable.Range(here.X - 1, 3)
                        let p = new TravelPoint(here.ZoneID, x, y)
                        where TravelGround.ValidCell(p) && !p.Equals(start) select p).ToArray();
            var visit = TravelPlanner.Plan(map, worker, road.ZoneIDs, new[] { start }, near);
            if (!visit.Success || visit.ExposedVisits != 0) return false;
            var home = TravelPlanner.Plan(map, worker, road.ZoneIDs, new[] { visit.Steps.Last() },
                new[] { start }, new WalkRules { ExtraWeight = InventoryPart.GetItemWeight(order.Cargo) });
            if (!home.Success || home.ExposedVisits != 0) return false;
            var path = visit.Steps.Concat(home.Steps.Skip(1)).ToArray();
            int end = tick + Duration;
            // The search limit starts the return. Even an immediate recall
            // needs one actual opportunity to check in before release.
            int releaseBy = (int)Math.Min(int.MaxValue, (long)end + WorldClock.DayLengthTicks);
            return BusinessAction.Try(tx =>
            {
                if (!tx.TryClaim(Sponsor, worker, "FundSearch")
                    || !WorkEscrowPart.TryHold(Sponsor, ID, Fee, tx)
                    || !WorkerCalendarPart.TryReserve(worker, ID, Sponsor.ID, tick, releaseBy, tx)
                    || !JourneyPart.TryBind(worker, ID, Sponsor.ID, path, WalkPlan.PolicyVersion,
                        new[] { visit.Steps.Count - 1, path.Length - 1 }, tx)) return false;
                var aim = new SearchAimPart { WorkID = ID, SubjectID = SubjectID, Counter = Sponsor };
                var job = new SearchDutyPart { ID = ID };
                tx.Do(() => { worker.AddPart(aim); worker.AddPart(job); },
                    () => { worker.RemovePart(job); worker.RemovePart(aim); });
                tx.BeforeCommit(() => Outcome == SearchOutcome.Vacancy && Find(ParentEntity, ID) == this
                    && CommercialExchange.Beside(worker, Sponsor) && CommercialExchange.Willing(Sponsor, worker)
                    && worker.GetPart<SearchAimPart>() == aim && worker.GetPart<JourneyPart>()?.WorkID == ID
                    && worker.GetPart<JourneyPart>()?.OwnerID == Sponsor.ID);
                tx.ApplyAtCommit(() => { Agent = worker; Outcome = SearchOutcome.Out; NextTick = end; HiredAt = tick; },
                    () => { Agent = null; Outcome = SearchOutcome.Vacancy; NextTick = HiredAt = -1; });
                return schedule.TryEnroll(worker, tx);
            });
        }

        void IWorldAppointment.Review(int tick)
        {
            NextTick = -1;
            if (Outcome == SearchOutcome.Returned) return;
            if (Agent == null || CombatSystem.IsDeathHandled(Agent)) { Outcome = SearchOutcome.Missing; return; }
            // The searcher knows the agreed time limit, even without news.
            if (Agent.GetPart<SearchAimPart>() is { } aim && aim.WorkID == ID && aim.Recall())
                Outcome = SearchOutcome.Recalled;
        }
    }
}
