using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed class SearchDutyPart : Part, ISearchWork, IJourneyCompletion
    {
        public string ID;
        SearchCommissionPart Commission => SearchCommissionPart.Find(TurnManager.World, ID);

        bool ISearchWork.TryCheck(SearchAimPart aim, InventoryTransaction tx)
        {
            var worker = ParentEntity;
            var job = Commission;
            if (job == null || job.Agent != worker || job.Outcome != SearchOutcome.Out
                || job.Order is not { } order || aim.WorkID != ID || aim.ParentEntity != worker) return false;
            // See only what is here. A missed inspection earns the agreed search
            // fee on return. It is never evidence of a death or a delivery.
            var next = SearchOutcome.Checked;
            if (order.LooseBeside(worker))
            {
                if (!order.TryRecover(worker, job.Sponsor, tx, ID, job.Sponsor.ID)) return false;
                next = SearchOutcome.Recovered;
            }
            else if (CommercialExchange.Beside(worker, order.Worker) && !CombatSystem.IsDeathHandled(order.Worker))
            {
                next = SearchOutcome.Found;
                var at = worker.SpatialZone.GetEntityCell(order.Worker);
                var position = new TravelPoint(worker.SpatialZone.ZoneID, at.X, at.Y);
                tx.AfterCommit(() => WayReportsPart.TryObserve(worker, position, WayFinding.Seen, order.Worker, out _));
            }
            int tick = WorldClock.CurrentTick;
            tx.ApplyAtCommit(() => { job.CheckedAt = tick; job.Outcome = job.Finding = next; },
                () => { job.CheckedAt = -1; job.Outcome = SearchOutcome.Out; job.Finding = SearchOutcome.Vacancy; });
            return true;
        }

        bool ISearchWork.TryCheckIn(SearchAimPart aim, InventoryTransaction tx)
        {
            var worker = ParentEntity;
            var job = Commission;
            if (job == null || job.Agent != worker || job.Sponsor != aim.Counter || aim.WorkID != ID
                || job.PaidAt >= 0 || job.Order is not { } order || !CommercialExchange.Beside(worker, job.Sponsor)
                || !CommercialExchange.Willing(worker, job.Sponsor)
                || WorkEscrowPart.Find(job.Sponsor, job.ID) is not { } pay) return false;
            if (job.Finding == SearchOutcome.Recovered && !order.TryReturnToCounter(worker, job.Sponsor, tx)) return false;
            if (!pay.TryClose(job.Fee, null, 0, worker, job.Fee, tx)) return false;
            int tick = WorldClock.CurrentTick;
            var prior = (job.Outcome, job.NextTick, job.Finding);
            tx.BeforeCommit(() => CommercialExchange.Beside(worker, job.Sponsor)
                && CommercialExchange.Willing(worker, job.Sponsor) && job.Agent == worker && job.PaidAt < 0);
            tx.ApplyAtCommit(() =>
            {
                if (aim.Recalled) job.Finding = SearchOutcome.Recalled;
                job.PaidAt = tick; job.NextTick = -1; job.Outcome = SearchOutcome.Returned;
            }, () => { job.PaidAt = -1; (job.Outcome, job.NextTick, job.Finding) = prior; });
            tx.AfterCommit(() =>
            {
                var seen = worker.GetPart<WayReportsPart>()?.Latest(WayFinding.Seen, job.SubjectID);
                if (seen != null) WayReportsPart.TryShare(worker, job.Sponsor, seen.ID);
            });
            return true;
        }

        bool IJourneyCompletion.TryFinish(JourneySchedulePart schedule)
        {
            if (Commission is not { Outcome: SearchOutcome.Returned } job || job.Agent != ParentEntity
                || ParentEntity.GetPart<SearchAimPart>() is not { CheckedIn: true } aim || aim.WorkID != ID) return false;
            var actor = ParentEntity;
            return BusinessAction.Try(tx =>
            {
                if (!JourneyPart.TryRelease(actor, ID, job.Sponsor.ID, tx)) return false;
                schedule.Withdraw(actor, tx);
                tx.ApplyAtCommit(() => { actor.RemovePart(aim); actor.RemovePart(this); },
                    () => { actor.AddPart(aim); actor.AddPart(this); });
                return true;
            });
        }
    }
}
