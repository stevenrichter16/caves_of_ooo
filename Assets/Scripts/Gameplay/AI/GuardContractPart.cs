using System.Collections.Generic;
using System.IO;

namespace CavesOfOoo.Core
{
    /// <summary>Service record for one local staffing slot. An appointment
    /// is already authorized by the caller. Observing service never pays.
    /// Call ObserveLocal at each boundary, movement and availability change.</summary>
    public sealed partial class GuardContractPart : Part, ISaveSerializable
    {
        public override string Name => "GuardContract";
        public PatrolArea Area { get; private set; }
        public string SlotID { get; private set; }

        public sealed class Appointment
        {
            public string ID { get; internal set; }
            public string WorkerID { get; internal set; }
            public ShiftWindow Window { get; internal set; }
            public int CheckInBy { get; internal set; }
            public int CheckedInAt { get; internal set; } = -1;
            public int Through { get; internal set; }
            public int EffectiveEnd { get; internal set; }
            public int ServiceTicks { get; internal set; }
            public bool Serving { get; internal set; }
            internal WatchJourney Journey;
            internal WorkReceipt Funding;
            internal bool Proposed;
            public bool Closed => Through >= EffectiveEnd;
            internal bool Conflicts(ShiftWindow other) => EffectiveEnd > Window.Start
                && Window.Start < other.End && other.Start < EffectiveEnd;
        }

        readonly List<Appointment> appointments = new List<Appointment>();
        public Appointment Scheduled(int tick) => appointments.Find(a => !a.Proposed && a.Window.Start <= tick && tick < a.EffectiveEnd);
        public Appointment Find(string id) => appointments.Find(a => a.ID == id);
        internal Appointment LastReceipt(Entity payer) => appointments.FindLast(a => !a.Proposed
            && a.Funding != null && (a.Funding.Payer == payer || a.Funding.Pool?.FindSource(payer) != null));

        // Local fixtures supply explicit accepted windows until funded
        // agreements and worker availability are admitted together.
        internal bool TryAddLocal(string id, string slot, PatrolArea area, Entity worker, ShiftWindow window, int checkInBy)
            => worker?.HasPart<GuardDutyPart>() == true && !worker.HasTag("Player")
                && TryClaimSlot(id, slot, area, worker, window, checkInBy);

        internal bool Free(ShiftWindow window) => window.Valid && appointments.Count < 65536
            && !appointments.Exists(a => a.Conflicts(window));

        bool TryClaimSlot(string id, string slot, PatrolArea area, Entity worker, ShiftWindow window, int checkInBy)
        {
            if (area == null || string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(slot)
                || string.IsNullOrWhiteSpace(worker?.ID)
                || !window.Valid || !window.Includes(checkInBy) || window.Start < WorldClock.CurrentTick
                || Area != null && (SlotID != slot || !Area.SameWalk(area))
                || !Free(window) || Find(id) != null) return false;
            Area = area;
            SlotID = slot;
            appointments.Add(new Appointment { ID = id, WorkerID = worker.ID, Window = window,
                CheckInBy = checkInBy, Through = window.Start, EffectiveEnd = window.End });
            appointments.Sort((a, b) => a.Window.Start != b.Window.Start
                ? a.Window.Start.CompareTo(b.Window.Start) : a.EffectiveEnd.CompareTo(b.EffectiveEnd));
            return true;
        }

        static GuardDutyPart FindDuty(Zone zone, string workerID)
        {
            Entity worker = null;
            foreach (var entity in zone.GetEntitiesWithTag("Creature"))
                if (entity.ID == workerID)
                {
                    if (worker != null) return null;
                    worker = entity;
                }
            return worker?.GetPart<GuardDutyPart>();
        }

        internal void ObserveLocal(Zone zone)
        {
            if (Area == null || zone?.ZoneID != Area.ZoneID) return;
            int now = WorldClock.CurrentTick;
            // Ordered, disjoint windows ensure close precedes handover.
            foreach (var a in appointments)
            {
                if (a.Proposed || now < a.Through) continue;
                if (a.Closed) { ObserveReturn(a, zone, now); continue; }
                int through = System.Math.Min(now, a.EffectiveEnd);
                if (a.Serving) a.ServiceTicks += through - a.Through;
                a.Through = through;
                a.Serving = false;
                if (a.Journey == null && a.Funding?.Worker?.HasTag("Player") == true)
                {
                    a.Serving = !a.Closed && a.Funding.Worker.GetPart<PlayerWatchPart>()?.OnDuty(this, a) == true;
                    continue;
                }
                var duty = FindDuty(zone, a.WorkerID);
                if (a.Funding != null && a.Funding.Worker != duty?.ParentEntity) duty = null;
                if (a.Closed)
                {
                    if (a.CheckedInAt >= 0 && duty?.Until == a.Window.End) duty.Release(a.ID);
                    ObserveReturn(a, zone, now);
                    continue;
                }
                if (duty == null) continue;
                if (a.CheckedInAt < 0)
                {
                    if (now > a.CheckInBy || !GuardCoverageRules.Fit(duty.ParentEntity, zone)
                        || !duty.TryAssign(a.ID, Area, Area.SiteID, Area.Revision, zone, a.Window.End, a.Journey?.OwnerID)) continue;
                    a.CheckedInAt = now;
                }
                a.Serving = duty.Assignment == a.ID && duty.Until == a.Window.End
                    && Area.SameWalk(duty.Area) && GuardCoverageRules.Serving(duty, zone)
                    && (duty.ParentEntity.GetPart<WatchVisitPart>() is not { } visit || visit.Observe(duty, zone, out _));
            }
        }

        public void Save(SaveWriter writer)
        {
            writer.Write(6);
            writer.Write(appointments.Count);
            if (appointments.Count == 0) return;
            writer.WriteString(SlotID);
            Area.Save(writer);
            foreach (var a in appointments)
            {
                if (a.Proposed) throw new System.InvalidOperationException("Pending watch admission.");
                writer.WriteString(a.ID);
                writer.WriteString(a.WorkerID);
                writer.Write(a.Window.Start);
                writer.Write(a.Window.End);
                writer.Write(a.CheckInBy);
                writer.Write(a.CheckedInAt);
                writer.Write(a.Through);
                writer.Write(a.ServiceTicks);
                writer.Write(a.Serving);
                writer.Write(a.EffectiveEnd);
                writer.Write(a.Journey != null);
                a.Journey?.Save(writer);
                writer.Write(a.Funding != null);
                a.Funding?.Save(writer);
            }
        }

        public void Load(SaveReader reader)
        {
            int version = reader.ReadInt(), count = reader.ReadInt();
            if (version < 1 || version > 6 || count < 0 || count > 65536) throw new InvalidDataException("Invalid local watch.");
            appointments.Clear();
            Area = null;
            SlotID = null;
            if (count == 0) return;
            SlotID = reader.ReadString();
            if (string.IsNullOrWhiteSpace(SlotID)) throw new InvalidDataException("Missing watch slot.");
            Area = PatrolArea.Load(reader);
            var keys = new HashSet<string>();
            int previousEnd = 0;
            for (int i = 0; i < count; i++)
            {
                var a = new Appointment
                {
                    ID = reader.ReadString(), WorkerID = reader.ReadString(),
                    Window = new ShiftWindow(reader.ReadInt(), reader.ReadInt()), CheckInBy = reader.ReadInt(),
                    CheckedInAt = reader.ReadInt(), Through = reader.ReadInt(),
                    ServiceTicks = reader.ReadInt(), Serving = reader.ReadBool()
                };
                a.EffectiveEnd = version >= 4 ? reader.ReadInt() : a.Window.End;
                if (string.IsNullOrWhiteSpace(a.ID) || string.IsNullOrWhiteSpace(a.WorkerID) || !keys.Add(a.ID)
                    || !a.Window.Valid || a.Window.Start < previousEnd && a.EffectiveEnd > a.Window.Start || !a.Window.Includes(a.CheckInBy)
                    || a.Through < a.Window.Start || a.Through > a.EffectiveEnd || a.EffectiveEnd > a.Window.End || a.ServiceTicks < 0
                    || (a.Closed && a.Serving)
                    || (a.CheckedInAt == -1 ? a.Serving || a.ServiceTicks > 0 :
                        a.CheckedInAt < a.Window.Start || a.CheckedInAt > a.CheckInBy || a.ServiceTicks > a.Through - a.CheckedInAt))
                    throw new InvalidDataException("Invalid watch appointment.");
                if (version >= 2 && reader.ReadBool()) a.Journey = WatchJourney.Load(reader, Area, a.CheckInBy, a.Window.End, version);
                if (version >= 3 && reader.ReadBool()) a.Funding = new WorkReceipt(reader, version);
                appointments.Add(a);
                if (a.EffectiveEnd > a.Window.Start) previousEnd = a.EffectiveEnd;
            }
        }
    }
}
