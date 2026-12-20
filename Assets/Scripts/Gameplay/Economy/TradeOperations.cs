using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Control future bookings without losing the actual carrier,
    /// stock, funding or a return still in progress. Separate watch grants
    /// and paid work already in progress remain with their issuers.</summary>
    public static class TradeOperations
    {
        public static bool SetEnabled(Entity world, string serviceID, bool enabled)
        {
            if (world == null || world != TurnManager.World || !world.HasTag("WorldEntity")
                || string.IsNullOrWhiteSpace(serviceID) || world.GetPart<JourneySchedulePart>() is not { } clock)
                return false;
            var services = world.Parts.Where(p => p is TradeServicePart s && s.ServiceID == serviceID
                || p is BarterCircuitPart b && b.RoadID == serviceID).ToArray();
            if (services.Length != 1) return false;
            if (services[0] is BarterCircuitPart swap)
            {
                swap.Paused = !enabled;
                return enabled || swap.Worker?.GetPart<ExchangeDutyPart>() is not { Stage: ExchangeStage.Reserved } duty
                    || duty.ID != swap.LastOrderID || duty.Cancel();
            }
            var line = (TradeServicePart)services[0];
            line.Paused = !enabled;
            return enabled || ReleaseUncollected(line, clock);
        }

        internal static bool ReleaseUncollected(TradeServicePart line, JourneySchedulePart schedule)
        {
            var worker = line.Worker;
            if (worker?.GetPart<FreightStopsPart>() is not { } stops || stops.DutyID != line.LastOrderID
                || stops.Home != line.Home || stops.Away != line.Away) return true;
            if (stops.Stage == FreightStopStage.Collecting && stops.Return?.Phase == CommercialPhase.Reserved)
                return BusinessAction.Try(tx => stops.Return.TryCancel(tx, false));
            if (stops.Stage != FreightStopStage.Loading) return true;
            if ((stops.PickupOnly ? stops.Return : stops.Outward) is not { Phase: CommercialPhase.Reserved } order || schedule == null
                || worker.HasPart<CargoAssignmentPart>()) return false;
            return BusinessAction.Try(tx =>
            {
                if (!order.TryCancel(tx, false)
                    || !JourneyPart.TryRelease(worker, order.DutyID, order.EmployerID, tx, cancelUnstarted: true))
                    return false;
                schedule.Withdraw(worker, tx);
                tx.ApplyAtCommit(() => worker.RemovePart(stops), () => worker.AddPart(stops));
                return true;
            });
        }
    }
}
