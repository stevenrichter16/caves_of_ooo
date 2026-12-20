namespace CavesOfOoo.Core
{
    /// <summary>Opt-in service on the hauler's own turn, at an agreed
    /// delivery stop. Neither a watch nor a repair permit confers a key.
    /// Does not authorize care for an unrelated piece of equipment.</summary>
    public sealed class CrewCargoCarePart : Part, IJourneyReaction
    {
        public bool MayRepair, MayUnlock;
        public int NotBefore, LastRepair = -1, LastUnlock = -1;

        bool IJourneyReaction.TryReact(Entity worker, OverworldZoneManager map, TurnManager turns)
        {
            if (worker != ParentEntity || turns.TickCount < NotBefore || worker.GetPart<BrainPart>()?.Target != null
                || worker.GetPart<JourneyPart>() is not { Enrolled: true, Suspended: false } trip
                || worker.GetPart<CargoAssignmentPart>() is not { Bound: true } job
                || worker.GetPart<CargoRoutePart>() is not { Gripped: false, ParkedAtCounter: true } route
                || trip.PendingVisit != route.Counter || trip.WorkID != route.DutyID || trip.WorkID != job.DutyID
                || trip.OwnerID != job.EmployerID || job.Box != route.Box || job.Support != route.Support
                || !WorkerCalendarPart.MayWork(worker, trip.WorkID, trip.OwnerID, true)
                || !CommercialExchange.Beside(worker, job.Box) || DragSystem.IsBeingDragged(job.Box)
                || job.Box.GetPart<CargoPermitPart>() is not { Principal: { } } permission
                || worker.GetPart<FreightStopsPart>() is not { } stops || stops.DutyID != trip.WorkID
                || stops.Outward?.ExternalBox != job.Box || stops.Outward.Phase != CommercialPhase.InTransit
                || stops.Outward.Seller != permission.Principal
                || job.Box.GetPart<CargoLeasePart>()?.Worker != worker
                || !turns.OwnsJourneyAction(map, worker, worker.SpatialZone)) return false;

            using var audience = JourneyEnvironment.Observe(worker, map);
            var sled = job.Support;
            if (MayRepair && sled?.GetPart<CargoFittingsPart>() is { RunnerFault: true }
                && sled.GetPart<CargoPermitPart>()?.Principal == permission.Principal
                && CargoSledSupport.Paired(job.Box, sled) && CargoPermitPart.Allows(sled, worker, CargoUse.Repair)
                && CargoWorkService.TryRepairRunners(worker, sled, worker.SpatialZone))
            {
                LastRepair = turns.TickCount;
                return true;
            }
            // The job owns the protected withdrawal. Ordinary loose-item
            // withdrawal must stay blocked even after the latch opens.
            if (!MayUnlock || job.Box.GetPart<LockPart>() is not { IsLocked: true } latch
                || !CargoPermitPart.Allows(job.Box, worker, CargoUse.Open)
                || !CargoPermitPart.Granted(job.Box, worker, CargoUse.Withdraw)
                || KeyPart.FindAccessible(worker, latch.KeyId, worker.SpatialZone) == null) return false;
            var attempt = GameEvent.New("AttemptUnlock");
            attempt.SetParameter("Actor", (object)worker);
            attempt.SetParameter("Zone", (object)worker.SpatialZone);
            job.Box.FireEventAndRelease(attempt);
            if (!latch.IsLocked) LastUnlock = turns.TickCount;
            return true;
        }
    }
}
