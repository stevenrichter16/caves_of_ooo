using System;
using System.Collections.Generic;
using System.IO;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A commercial leg can be canceled while travel, care or a return
    // remains owed. Consult the physical owner before freeing its time.
    internal interface IRetainsWorker
    {
        bool RetainsWorker(string workID, string ownerID);
    }

    /// <summary>
    /// Physical worker's exclusive appointments. A planned end permits a
    /// later reservation. Only actual release lets that later job begin.
    /// No clock, pay, consent, pathfinding or action authority lives here.
    /// </summary>
    public sealed class WorkerCalendarPart : Part, ISaveSerializable, IPorterDuty
    {
        public override string Name => "WorkerCalendar";
        const int Limit = 65536;
        sealed class Lease
        {
            internal string WorkID, OwnerID;
            internal ShiftWindow Window;
            internal bool Committed, Releasing;
        }

        string workerID;
        readonly List<Lease> leases = new List<Lease>();
        bool IPorterDuty.HasActiveDuty => Occupied;
        internal bool Occupied => leases.Count > 0;

        internal static bool Booked(Entity worker) => worker?.GetPart<WorkerCalendarPart>()?.Occupied == true
            || worker?.GetPart<GuardDutyPart>()?.HasActiveDuty == true;

        static bool Open(InventoryTransaction tx) => tx != null && !tx.ActionCommitted && !tx.IsCommitted && !tx.IsRolledBack;

        // Older local roles predate exact intervals. Keep an unknown return
        // exclusive until the role itself has actually freed the worker.
        internal static bool OtherWork(Entity worker)
        {
            var brain = worker.GetPart<BrainPart>();
            return brain?.PartyLeader != null || worker.HasPart<AIGuardPart>() || worker.HasPart<WorksiteGuardPart>()
                || worker.GetPart<MerchantPickupCarrierPart>()?.HasActiveOrder == true
                || worker.GetPart<LocalShipmentSearchPart>()?.Phase is LocalShipmentSearchPhase.CheckingLoadingPoint
                    or LocalShipmentSearchPhase.Returning
                || worker.Parts.Exists(part => part is IPorterDuty { HasActiveDuty: true } && part is not WorkerCalendarPart);
        }

        static bool HasIdentity(Entity worker, string workID, string ownerID) =>
            !string.IsNullOrWhiteSpace(worker?.ID) && !string.IsNullOrWhiteSpace(workID)
            && !string.IsNullOrWhiteSpace(ownerID);

        internal static bool Available(Entity worker, string workID, string ownerID, int start, int end)
        {
            var proposed = new ShiftWindow(start, end);
            int now = WorldClock.CurrentTick;
            if (!HasIdentity(worker, workID, ownerID) || !proposed.Valid || start < now || OtherWork(worker)) return false;
            var calendar = worker.GetPart<WorkerCalendarPart>();
            if (calendar == null) return true;
            return calendar.ParentEntity == worker && calendar.leases.Count < Limit
                && (!calendar.Occupied || calendar.workerID == worker.ID)
                && !calendar.leases.Exists(l => l.WorkID == workID || now >= l.Window.End || proposed.Overlaps(l.Window));
        }

        internal static bool TryReserve(Entity worker, string workID, string ownerID, int start, int end, InventoryTransaction tx)
        {
            if (!Open(tx) || !Available(worker, workID, ownerID, start, end)
                || !tx.TryClaim(worker, worker, "ReserveDuty")) return false;
            var existing = worker.GetPart<WorkerCalendarPart>();
            var calendar = existing ?? new WorkerCalendarPart();
            string priorID = calendar.workerID;
            var lease = new Lease { WorkID = workID, OwnerID = ownerID, Window = new ShiftWindow(start, end) };

            // Publish exclusion before callbacks. Even a second request
            // sharing the transaction sees this exact pending interval.
            tx.Do(() =>
            {
                calendar.workerID = worker.ID;
                calendar.leases.Add(lease);
                if (existing == null) worker.AddPart(calendar);
            }, () =>
            {
                calendar.leases.Remove(lease);
                calendar.workerID = priorID;
                if (existing == null && calendar.ParentEntity == worker) worker.RemovePart(calendar);
            });
            tx.BeforeCommit(() => calendar.Current(worker) && calendar.leases.Contains(lease)
                && !lease.Committed && WorldClock.CurrentTick <= start && !OtherWork(worker));
            tx.ApplyAtCommit(() => lease.Committed = true, () => lease.Committed = false);
            return true;
        }

        bool Current(Entity worker) => worker != null && worker.ID == workerID
            && ParentEntity == worker && worker.GetPart<WorkerCalendarPart>() == this;

        static Lease Find(Entity worker, string workID, string ownerID)
        {
            var calendar = worker?.GetPart<WorkerCalendarPart>();
            return calendar?.Current(worker) == true
                ? calendar.leases.Find(l => l.Committed && l.WorkID == workID && l.OwnerID == ownerID) : null;
        }

        internal static bool Holds(Entity worker, string workID, string ownerID) => Find(worker, workID, ownerID) != null;

        // A pending reservation can support a binding only inside the same
        // short transaction. A separate command cannot steal that worker.
        internal static bool TryUseClaim(Entity worker, string workID, string ownerID, InventoryTransaction tx)
        {
            var calendar = worker?.GetPart<WorkerCalendarPart>();
            return Open(tx) && calendar?.Current(worker) == true
                && calendar.leases.Exists(l => !l.Releasing && l.WorkID == workID && l.OwnerID == ownerID)
                && tx.TryClaim(worker, worker, "BindDuty");
        }

        internal static bool CanStart(Entity worker, string workID, string ownerID)
            => MayWork(worker, workID, ownerID, inProgress: false);

        internal static bool MayWork(Entity worker, string workID, string ownerID, bool inProgress)
        {
            var lease = Find(worker, workID, ownerID);
            return lease != null && !lease.Releasing && lease.Window.Start <= WorldClock.CurrentTick
                && (inProgress || WorldClock.CurrentTick < lease.Window.End)
                && !OtherWork(worker) && !worker.GetPart<WorkerCalendarPart>().leases.Exists(l => l.Window.Start < lease.Window.Start);
        }

        internal static bool Retained(Entity worker, string workID, string ownerID)
            => worker?.Parts.Exists(p => p is IRetainsWorker hold && hold.RetainsWorker(workID, ownerID)) == true;

        internal static bool TryRelease(Entity worker, string workID, string ownerID, InventoryTransaction tx)
        {
            var lease = Find(worker, workID, ownerID);
            if (lease == null || lease.Releasing || !Open(tx) || Retained(worker, workID, ownerID)
                || !tx.TryClaim(worker, worker, "ReleaseDuty")) return false;
            var calendar = worker.GetPart<WorkerCalendarPart>();
            tx.Do(() => lease.Releasing = true, () => lease.Releasing = false);
            tx.BeforeCommit(() => Find(worker, workID, ownerID) == lease && lease.Releasing
                && !Retained(worker, workID, ownerID));
            tx.ApplyAtCommit(() => calendar.leases.Remove(lease), () => calendar.leases.Add(lease));
            return true;
        }

        public void Save(SaveWriter writer)
        {
            // Pending additions never become durable by way of a checkpoint.
            // An uncommitted release remains held.
            writer.Write(1);
            writer.WriteString(workerID);
            var accepted = leases.FindAll(l => l.Committed);
            accepted.Sort((a, b) => a.Window.Start.CompareTo(b.Window.Start));
            writer.Write(accepted.Count);
            foreach (var lease in accepted)
            {
                writer.WriteString(lease.WorkID);
                writer.WriteString(lease.OwnerID);
                writer.Write(lease.Window.Start);
                writer.Write(lease.Window.End);
            }
        }

        public void Load(SaveReader reader)
        {
            int version = reader.ReadInt();
            string id = reader.ReadString();
            int count = reader.ReadInt();
            if (version != 1 || count < 0 || count > Limit || (count > 0 && string.IsNullOrWhiteSpace(id)))
                throw new InvalidDataException("Invalid worker calendar.");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var accepted = new List<Lease>();
            int previousEnd = 0;
            for (int i = 0; i < count; i++)
            {
                string work = reader.ReadString(), owner = reader.ReadString();
                var window = new ShiftWindow(reader.ReadInt(), reader.ReadInt());
                if (!window.Valid || window.Start < previousEnd || string.IsNullOrWhiteSpace(work)
                    || string.IsNullOrWhiteSpace(owner) || !seen.Add(work))
                    throw new InvalidDataException("Invalid or conflicting worker appointment.");
                accepted.Add(new Lease { WorkID = work, OwnerID = owner, Window = window, Committed = true });
                previousEnd = window.End;
            }
            leases.Clear();
            leases.AddRange(accepted);
            workerID = id;
        }
    }
}
