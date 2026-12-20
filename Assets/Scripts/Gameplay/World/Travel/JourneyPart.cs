using System;
using System.Collections.Generic;
using System.IO;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Optional worker-side behavior for a required stop. Return
    /// false to wait. All handoff mutations belong to the supplied transaction.</summary>
    internal interface IJourneyVisit
    {
        bool TryVisit(JourneyPart trip, int occurrence, InventoryTransaction tx);
    }

    internal interface IRejoinVisit
    {
        Cell StepBack(JourneyPart trip, Zone zone, Cell at);
    }

    // A stop can require several independent actions, e.g. accepting one
    // consignment, negotiating another and loading it on a subsequent turn.
    internal interface IContinuingVisit
    {
        bool NeedsAnotherAction(int occurrence);
    }

    /// <summary>One physical traveler's confirmed walk. Steps and stops are
    /// ordered occurrences. Never infer progress from coordinates alone.</summary>
    public sealed partial class JourneyPart : Part, ISaveSerializable, IRetainsWorker
    {
        public override string Name => "Journey";
        public string WorkID { get; private set; }
        public string OwnerID { get; private set; }
        public string WorkerID { get; private set; }
        public int Revision { get; private set; }
        public int PolicyVersion { get; private set; }
        public int Cursor { get; private set; }
        public TravelPoint Home => steps[0];
        public TravelPoint Current => steps[Cursor];
        public TravelPoint? Next => Cursor + 1 < steps.Length ? steps[Cursor + 1] : (TravelPoint?)null;
        public IReadOnlyList<TravelPoint> Steps => Array.AsReadOnly(steps);
        public IReadOnlyList<int> RequiredVisits => Array.AsReadOnly(visits);
        public int PendingVisit => completed < visits.Length && visits[completed] == Cursor ? Cursor : -1;
        public bool Arrived => Cursor == steps.Length - 1 && completed == visits.Length;
        public bool Suspended { get; internal set; }
        public int RemainingEnergy { get; internal set; }
        internal bool Enrolled => Owns(ParentEntity) && !closing;
        internal bool HasStoredEnergy { get; set; }

        const int Limit = 65536;
        TravelPoint[] steps = Array.Empty<TravelPoint>();
        int[] visits = Array.Empty<int>();
        int completed;
        bool bound, closing, atCounter;
        bool IRetainsWorker.RetainsWorker(string workID, string ownerID) =>
            workID == WorkID && ownerID == OwnerID && !closing;

        internal static bool TryBind(Entity worker, string workID, string ownerID, IReadOnlyList<TravelPoint> steps,
            int revision, IReadOnlyList<int> requiredVisits, InventoryTransaction tx)
        {
            if (worker == null || worker.HasTag("Player") || worker.HasPart<JourneyPart>()
                || string.IsNullOrEmpty(workID) || string.IsNullOrEmpty(ownerID)
                || revision < 1 || steps == null || steps.Count < 1 || steps.Count > Limit
                || requiredVisits?.Count > steps.Count) return false;

            var trip = new JourneyPart
            {
                WorkID = workID, OwnerID = ownerID, WorkerID = worker.ID,
                Revision = revision, PolicyVersion = WalkPlan.PolicyVersion,
                steps = new TravelPoint[steps.Count], visits = new int[requiredVisits?.Count ?? 0]
            };
            for (int i = 0; i < trip.steps.Length; i++) trip.steps[i] = steps[i];
            for (int i = 0; i < trip.visits.Length; i++) trip.visits[i] = requiredVisits[i];
            var source = worker.SpatialZone;
            bool AtStart() => worker.ID == trip.WorkerID && worker.SpatialZone == source
                && SpreadActorContext.Actor(worker, source, out var brain) && brain.CurrentZone == source
                && !WorkerCalendarPart.OtherWork(worker) && TravelGround.Eligible(worker, null)
                && At(worker, trip.Home);
            if (!trip.Valid() || !AtStart() || !WorkerCalendarPart.TryUseClaim(worker, workID, ownerID, tx)) return false;
            tx.Do(() => worker.AddPart(trip), () => worker.RemovePart(trip));
            tx.BeforeCommit(() => trip.ParentEntity == worker && worker.GetPart<JourneyPart>() == trip
                && !trip.closing && AtStart());
            tx.ApplyAtCommit(() => trip.bound = true, () => trip.bound = false);
            return true;
        }

        bool Valid()
        {
            if (string.IsNullOrWhiteSpace(WorkerID) || string.IsNullOrWhiteSpace(WorkID)
                || string.IsNullOrWhiteSpace(OwnerID) || Revision < 1 || PolicyVersion < 1
                || steps.Length < 1 || !TravelGround.ValidCell(Home) || !TravelGround.ValidZone(Home.ZoneID)
                || Cursor < 0 || Cursor >= steps.Length || completed < 0 || completed > visits.Length) return false;
            for (int i = 1; i < steps.Length; i++)
                if (!TravelPlanner.AreNeighbors(steps[i - 1], steps[i])) return false;
            int previous = -1;
            for (int i = 0; i < visits.Length; i++)
            {
                int index = visits[i];
                if (index <= previous || index >= steps.Length || (i < completed ? index > Cursor : index < Cursor))
                    return false;
                previous = index;
            }
            return true;
        }

        static bool At(Entity worker, TravelPoint point)
        {
            var zone = worker?.SpatialZone;
            return zone != null && zone.ZoneID == point.ZoneID
                && zone.GetEntityCell(worker) is { } cell && cell == zone.GetCell(point.X, point.Y, point.Level);
        }

        bool Owns(Entity worker) => bound && worker != null && worker.ID == WorkerID
            && ParentEntity == worker && worker.GetPart<JourneyPart>() == this;

        // Cancel before departure, or release at the agreed final standing
        // square. Ending a single sale midway cannot free the traveler.
        internal static bool TryRelease(Entity worker, string workID, string ownerID, InventoryTransaction tx,
            bool cancelUnstarted = false)
        {
            var trip = worker?.GetPart<JourneyPart>();
            if (trip == null || trip.WorkID != workID || trip.OwnerID != ownerID || trip.closing
                || trip.atCounter || trip.resolving || !WorkerCalendarPart.TryUseClaim(worker, workID, ownerID, tx))
                return false;
            // When the issuer has verified that no goods left either counter,
            // death or displacement before the first action cannot strand a lease.
            bool Safe() => trip.Owns(worker)
                && (trip.Cursor == 0 && trip.completed == 0 && (cancelUnstarted || At(worker, trip.Current))
                    || trip.Arrived && At(worker, trip.Current))
                && !DragSystem.IsDragging(worker) && !DragSystem.IsBeingDragged(worker);
            if (!Safe()) return false;
            tx.Do(() => trip.closing = true, () => trip.closing = false);
            if (!WorkerCalendarPart.TryRelease(worker, workID, ownerID, tx)) return false;
            tx.BeforeCommit(Safe);
            worker.GetPart<TravelMemberPart>()?.Release(tx);
            if (worker.GetPart<CargoRoutePart>() is { } cargo)
                tx.ApplyAtCommit(() => worker.RemovePart(cargo), () => worker.AddPart(cargo));
            tx.ApplyAtCommit(() => worker.RemovePart(trip), () => worker.AddPart(trip));
            return true;
        }

        public void Save(SaveWriter writer)
        {
            if (!bound || closing || atCounter || resolving)
                throw new InvalidOperationException("Save only at a stable journey boundary.");
            writer.Write(1);
            writer.WriteString(WorkerID);
            writer.WriteString(WorkID);
            writer.WriteString(OwnerID);
            writer.Write(Revision);
            writer.Write(PolicyVersion);
            writer.Write(Cursor);
            writer.Write(completed);
            writer.Write(Suspended);
            writer.Write(RemainingEnergy);
            writer.Write(HasStoredEnergy);
            writer.Write(steps.Length);
            foreach (var point in steps) WritePoint(writer, point);
            writer.Write(visits.Length);
            foreach (int visit in visits) writer.Write(visit);
            SaveProgress(writer);
        }

        static void WritePoint(SaveWriter writer, TravelPoint point)
        {
            writer.WriteString(point.ZoneID);
            writer.Write(point.X);
            writer.Write(point.Y);
            writer.Write((int)point.Level);
        }

        static TravelPoint ReadPoint(SaveReader reader) =>
            new TravelPoint(reader.ReadString(), reader.ReadInt(), reader.ReadInt(), (WalkLevel)reader.ReadInt());

        public void Load(SaveReader reader)
        {
            if (reader.ReadInt() != 1) throw new InvalidDataException("Unknown journey format.");
            WorkerID = reader.ReadString();
            WorkID = reader.ReadString();
            OwnerID = reader.ReadString();
            Revision = reader.ReadInt();
            PolicyVersion = reader.ReadInt();
            Cursor = reader.ReadInt();
            completed = reader.ReadInt();
            Suspended = reader.ReadBool();
            RemainingEnergy = reader.ReadInt();
            HasStoredEnergy = reader.ReadBool();
            int length = reader.ReadInt();
            if (length < 1 || length > Limit) throw new InvalidDataException("Invalid itinerary length.");
            steps = new TravelPoint[length];
            for (int i = 0; i < length; i++) steps[i] = ReadPoint(reader);
            int stops = reader.ReadInt();
            if (stops < 0 || stops > length) throw new InvalidDataException("Invalid stop count.");
            visits = new int[stops];
            for (int i = 0; i < stops; i++) visits[i] = reader.ReadInt();
            if (!Valid()) throw new InvalidDataException("Invalid journey or stop order.");
            LoadProgress(reader);
            if (PolicyVersion != WalkPlan.PolicyVersion) Suspended = true;
            bound = true;
        }
    }
}
