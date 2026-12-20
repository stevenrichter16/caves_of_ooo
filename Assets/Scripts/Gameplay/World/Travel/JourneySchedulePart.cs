using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    internal interface IJourneyCompletion
    {
        bool TryFinish(JourneySchedulePart schedule);
    }
    /// <summary>Opt-in worker references on the saved world. The clock, active
    /// queue, itinerary and saved offscreen balance each keep their own jobs.</summary>
    public sealed class JourneySchedulePart : Part
    {
        public List<Entity> Workers = new List<Entity>();
        public bool StopNewDepartures;

        internal bool TryEnroll(Entity worker, InventoryTransaction tx)
        {
            if (ParentEntity == null || worker == null || worker.HasTag("Player")
                || string.IsNullOrEmpty(worker.ID) || tx == null || StopNewDepartures
                || worker.GetPart<JourneyPart>() is not { } trip || Workers.Exists(e => e?.ID == worker.ID)
                || Workers.Exists(e => e?.GetPart<JourneyPart>()?.WorkID == trip.WorkID)) return false;
            tx.Do(() => Workers.Add(worker), () => Workers.Remove(worker));
            tx.BeforeCommit(() => !StopNewDepartures && Workers.Contains(worker)
                && worker.GetPart<JourneyPart>() == trip && worker.ID == trip.WorkerID);
            return true;
        }

        internal void Withdraw(Entity worker, InventoryTransaction tx)
        {
            int at = Workers.IndexOf(worker);
            if (at < 0) return;
            tx.ApplyAtCommit(() => Workers.Remove(worker), () => Workers.Insert(at, worker));
        }

        internal void CompleteIfHome(Entity worker)
        {
            if (worker?.GetPart<JourneyPart>()?.Arrived != true || !Workers.Contains(worker)) return;
            IJourneyCompletion handler = null;
            foreach (var part in worker.Parts)
                if (part.ParentEntity == worker && part is IJourneyCompletion next)
                {
                    if (handler != null) return;
                    handler = next;
                }
            handler?.TryFinish(this);
        }
    }
}
