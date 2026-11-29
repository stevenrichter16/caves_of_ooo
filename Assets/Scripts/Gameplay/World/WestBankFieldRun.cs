using System.Linq;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>The allotment escort uses two neighboring lanes at the east edge.</summary>
    internal static class WestBankFieldRun
    {
        internal const int CarrierRow = 21;
        private const int TravelerRow = CarrierRow + 1;

        // The carrier has spent a source turn getting ready. The matching traveler step
        // commits their crossing before ordinary destination registration and autosave.
        internal static bool TryCross(Entity traveler, Zone source, Cell departure, TransitionDirection direction,
            ZoneTransitionResult result, TurnManager turns)
        {
            var destination = result.NewZone;
            if (direction != TransitionDirection.East || source?.ZoneID != RepairCultivationSite.ZoneID
                || departure != source.GetCell(Zone.Width - 1, TravelerRow)
                || destination?.ZoneID != MorrowfastSceneRuntime.ZoneID || !result.Success
                || (result.NewPlayerX, result.NewPlayerY) != (0, TravelerRow)
                || traveler?.HasTag("Player") != true || turns?.CurrentActor != traveler || !turns.IsRegistered(traveler))
                return false;

            var order = WestBankProduceOrderPart.AtCounter(destination);
            var worker = order?.FieldCourier;
            if (worker == null || !turns.IsRegistered(worker) || worker.GetPart<BrainPart>() is not { } brain) return false;
            var at = source.GetCell(Zone.Width - 1, CarrierRow);
            var landing = destination.GetCell(0, CarrierRow);
            var cargo = order.PendingCrop;
            string attempt = order.CourierAttempt;

            bool StillAgreed() => order.PendingCrop == cargo && order.CourierAttempt == attempt
                && traveler.SpatialZone == destination && destination.GetEntityPosition(traveler) == (0, TravelerRow)
                && source.GetEntityCell(worker) == at && worker.GetPart<BrainPart>() == brain && brain.CurrentZone == source
                && turns.CurrentActor == traveler && turns.IsRegistered(worker)
                && order.CanCrossWithCargo(worker, traveler, source, destination)
                && LocalPorterPart.ClearStep(worker, source, at);
            bool ClearLanding() => !landing.HasObjectWithTag("ExcludeZoneArrival")
                && LocalPorterPart.ClearStep(worker, destination, landing)
                && !destination.GetEntitiesWithTag("Creature").Any(other => other.ID == worker.ID);

            if (!StillAgreed()) return false;
            using var action = ActionResolutionGuard.TryEnterAction(worker);
            if (action == null) return false;
            if (!ClearLanding())
            {
                order.ReportCrossing(false);
                MessageLog.Add("Nell couldn’t cross. She has your hearthbulb on the other side.");
                return false;
            }

            var before = GameEvent.New("BeforeMove");
            before.SetParameter("Actor", (object)worker);
            before.SetParameter("SourceCell", (object)at);
            before.SetParameter("TargetCell", (object)landing);
            before.SetParameter("DX", 1);
            before.SetParameter("DY", 0);
            bool allowed;
            try { allowed = worker.FireEvent(before); }
            catch (System.Exception error)
            {
                Diag.Record("freight", "WestBankFieldCrossingVetoFailed", worker, cargo,
                    new { error = error.GetType().Name });
                return false;
            }
            finally { before.Release(); }
            if (!allowed || !StillAgreed() || !ClearLanding()) return false;

            if (!source.TryTransferEntityTo(worker, destination, landing.X, landing.Y)) return false;
            brain.CurrentZone = destination;
            order.ReportCrossing(true);
            MessageLog.Add("Nell crosses beside you with your hearthbulb.");
            Diag.Record("freight", "WestBankFieldCargoCrossed", worker, cargo,
                new { from = source.ZoneID, to = destination.ZoneID, x = landing.X, y = landing.Y });
            return true;
        }
    }
}
