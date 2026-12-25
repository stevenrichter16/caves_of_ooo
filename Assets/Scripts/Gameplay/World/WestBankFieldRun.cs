using System.Linq;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Both crossing arrangements use the same field edge and town landing for the carrier and her load.</summary>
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
            return MoveCarrier(order, traveler, source, destination, turns, ahead: false);
        }

        internal static bool TryGoAhead(WestBankProduceOrderPart order, Entity seller, Zone source, Zone destination)
        {
            if (source?.ZoneID != RepairCultivationSite.ZoneID || destination?.ZoneID != MorrowfastSceneRuntime.ZoneID
                || order != WestBankProduceOrderPart.AtCounter(destination)) return false;
            return MoveCarrier(order, seller, source, destination, TurnManager.Active, ahead: true);
        }

        private static bool MoveCarrier(WestBankProduceOrderPart order, Entity traveler, Zone source, Zone destination,
            TurnManager turns, bool ahead)
        {
            var worker = order?.FieldCourier;
            if (worker == null || turns == null || !turns.IsRegistered(worker) || worker.GetPart<BrainPart>() is not { } brain) return false;
            var at = source.GetCell(Zone.Width - 1, CarrierRow);
            var landing = destination.GetCell(0, CarrierRow);
            var cargo = order.PendingCrop;
            string attempt = order.CourierAttempt;

            bool StillAgreed() => order.PendingCrop == cargo && order.CourierAttempt == attempt
                && (ahead ? traveler.SpatialZone == source
                    : traveler.SpatialZone == destination && destination.GetEntityPosition(traveler) == (0, TravelerRow))
                && source.GetEntityCell(worker) == at && worker.GetPart<BrainPart>() == brain && brain.CurrentZone == source
                && turns.CurrentActor == (ahead ? worker : traveler) && turns.IsRegistered(worker) && turns.IsRegistered(traveler)
                && order.CanCrossWithCargo(worker, traveler, source, destination, ahead)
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
                if (!ahead) MessageLog.Add("Nell couldn’t cross. She has your hearthbulb on the other side.");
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
            // The town can index its residents while Nell is still in the
            // allotment. Rebuild that transient index on the next lookup,
            // just as loading the town would, only after a real crossing.
            if (MorrowfastSceneRuntime.GetState(destination) is { } town) town.Owners = null;
            brain.CurrentZone = destination;
            order.ReportCrossing(true);
            if (ahead) order.AheadDepartureTickPlusOne = (long)turns.TickCount + 1;
            if (!ahead || CellStatusReadout.IsDisclosedCell(source, at))
                MessageLog.Add(ahead ? "Nell crosses into Morrowfast with your hearthbulb." : "Nell crosses beside you with your hearthbulb.");
            Diag.Record("freight", "WestBankFieldCargoCrossed", worker, cargo,
                new { from = source.ZoneID, to = destination.ZoneID, x = landing.X, y = landing.Y, ahead });
            return true;
        }
    }
}
