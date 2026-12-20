using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // Optional policy on the same duty as the scheduled stops. An interrupted
    // load consumes a normal action to recover or wait, never a free pickup.
    internal interface IJourneyCustody
    {
        bool Interrupted(JourneyPart trip);
        bool TryRecover(JourneyPart trip, InventoryTransaction tx);
    }

    public sealed partial class JourneyPart
    {
        JourneyOutcome? CheckCustody(Entity worker, Zone source, TurnManager turns)
        {
            if (Provider(worker) is not IJourneyCustody policy || !policy.Interrupted(this)) return null;
            var tx = new InventoryTransaction();
            try
            {
                if (!WorkerCalendarPart.TryUseClaim(worker, WorkID, OwnerID, tx) || !policy.TryRecover(this, tx))
                    return JourneyOutcome.Waiting;
                tx.BeforeCommit(() => OwnTurn(worker, turns) && Ready(worker, source)
                    && ReferenceEquals(policy, Provider(worker)) && !policy.Interrupted(this));
                tx.Commit();
                return JourneyOutcome.Recovered;
            }
            catch (InvalidOperationException) when (!tx.IsCommitted) { return JourneyOutcome.Waiting; }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }
}
