namespace CavesOfOoo.Core
{
    public partial class TurnManager
    {
        // New worlds only. Give the same worker the opening pickup and
        // one adjacent move. No player, world tick, journey credit or
        // retrospective income. A refused action spends its own opportunity.
        internal bool StartUnderway(Entity worker)
        {
            if (this != Active || TickCount != 0 || advancingWork || worker == null
                || World?.GetPart<JourneySchedulePart>()?.Workers?.Contains(worker) != true
                || worker.GetPart<JourneyPart>() is not { Enrolled: true, Cursor: 0, PendingVisit: 0 } trip
                || trip.LastStep.Sequence != 0 || trip.HasStoredEnergy || IsRegistered(worker)
                || worker.GetPart<FreightStopsPart>() is not { Stage: FreightStopStage.Loading } stops
                || worker.GetIntProperty("OpeningWorkSpent", 0) != 0 || !JourneyEnvironment.Supports(worker)
                || GetSpeed(worker) <= 0 || trip.Steps.Count < 3 || trip.Steps[1].ZoneID != trip.Home.ZoneID)
                return false;
            worker.SetIntProperty("OpeningWorkSpent", 1);
            advancingWork = true;
            try
            {
                using var silence = MessageLog.WithoutObserver();
                for (int i = 0; i < 2; ++i)
                {
                    if (worker.GetPart<JourneyPart>() != trip || CombatSystem.IsDeathHandled(worker)) return false;
                    var entry = FindEntry(worker);
                    if (entry == null) { trip.HasStoredEnergy = true; trip.RemainingEnergy = ActionThreshold; }
                    else entry.Energy = ActionThreshold;
                    RunScheduledAction(worker);
                    if (stops.Stage != FreightStopStage.Outbound) return false;
                }
                return trip.Cursor == 1;
            }
            finally { advancingWork = false; }
        }
    }
}
