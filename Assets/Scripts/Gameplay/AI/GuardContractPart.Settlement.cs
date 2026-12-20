using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class GuardContractPart
    {
        /// <summary>Call after observing physical changes through this tick.
        /// Only an explicitly authorized cancellation can shorten a window.
        /// A traveling worker still owns the journey until actual return.</summary>
        internal bool TrySettle(string id, InventoryTransaction tx) => Settle(Find(id), false, tx);
        internal bool TryCancel(string id, InventoryTransaction tx) => Settle(Find(id), true, tx);

        bool Settle(Appointment a, bool cancellation, InventoryTransaction tx)
        {
            if (a?.Funding is not { Closed: false } receipt || a.Proposed || tx == null
                || a.WorkerID != receipt.Worker?.ID || ParentEntity?.ID == null) return false;
            var relief = receipt.Worker.GetPart<PlayerWatchPart>();
            if (a.Journey == null ? !receipt.Worker.HasTag("Player") || receipt.Key != WatchQuote.Key(ParentEntity.ID, a.ID)
                : ParentEntity.ID != a.Journey.OwnerID) return false;
            int now = WorldClock.CurrentTick, end = Math.Max(a.Window.Start, Math.Min(now, a.Window.End));
            if (a.Through != end || !a.Closed && !cancellation) return false;
            int elapsed = a.ServiceTicks;
            int earned = (int)((long)receipt.Wage * elapsed / (a.Window.End - a.Window.Start));
            if (!receipt.TrySettle(earned, tx)) return false;
            if (a.Journey?.Departed != true && !WorkerCalendarPart.TryRelease(receipt.Worker, a.ID, ParentEntity.ID, tx)) return false;
            if (a.Journey == null && relief?.Assignment == a.ID && relief.Ledger == ParentEntity)
                tx.AfterCommit(() => receipt.Worker.RemovePart(relief));
            tx.BeforeCommit(() => Find(a.ID) == a && a.Through == end && a.ServiceTicks == elapsed
                && a.WorkerID == receipt.Worker.ID && now == WorldClock.CurrentTick
                && ParentEntity?.GetPart<GuardContractPart>() == this);
            if (!a.Closed)
            {
                bool serving = a.Serving;
                tx.ApplyAtCommit(() => { a.EffectiveEnd = end; a.Serving = false; },
                    () => { a.EffectiveEnd = a.Window.End; a.Serving = serving; });
            }
            receipt.Worker.GetPart<GuardDutyPart>()?.EndAtCommit(a.ID, tx);
            return true;
        }

        internal bool TryCollect(string id, Entity payee, InventoryTransaction tx)
        {
            var a = Find(id);
            return a?.Funding != null && a.WorkerID == a.Funding.Worker?.ID
                && a.Funding.TryCollect(payee, tx);
        }
    }
}
