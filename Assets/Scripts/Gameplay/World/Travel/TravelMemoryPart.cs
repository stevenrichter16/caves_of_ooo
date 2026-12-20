using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CavesOfOoo.Core
{
    public enum TravelAct { Counter, Meal, AnsweredCall }

    public sealed class TravelMemory
    {
        public readonly TravelAct Act;
        public readonly string EvidenceID, PersonID;
        public readonly TravelPoint At;
        public readonly int Tick, Fee;

        internal TravelMemory(TravelAct act, string evidence, string person, TravelPoint at, int tick, int fee)
        {
            Act = act; EvidenceID = evidence; PersonID = person; At = at; Tick = tick; Fee = fee;
        }
    }

    /// <summary>Recent personal experience on the individual. Acquaintance
    /// gives no grant. Even a true story told by someone else belongs in
    /// WayReportsPart and cannot create a direct experience here.</summary>
    public sealed class TravelMemoryPart : Part, ISaveSerializable
    {
        public override string Name => "TravelMemory";
        const int Limit = 24;
        readonly List<TravelMemory> events = new List<TravelMemory>();
        public IReadOnlyList<TravelMemory> Events => events.AsReadOnly();

        public TravelMemory Latest(TravelAct kind, string personID = null) =>
            events.FindLast(e => e.Act == kind && (personID == null || e.PersonID == personID));

        internal void Remember(TravelAct kind, string evidence, string personID, TravelPoint place, int fee = 0)
        {
            Add(new TravelMemory(kind, evidence, personID, place, WorldClock.CurrentTick, fee));
        }

        bool Add(TravelMemory entry)
        {
            if (entry.Act < TravelAct.Counter || entry.Act > TravelAct.AnsweredCall
                || string.IsNullOrEmpty(entry.EvidenceID) || string.IsNullOrEmpty(entry.PersonID)
                || entry.Tick < 0 || entry.Fee < 0 || entry.Act != TravelAct.Meal && entry.Fee != 0
                || !TravelGround.ValidZone(entry.At.ZoneID) || !TravelGround.ValidCell(entry.At)
                || events.Any(e => e.Act == entry.Act && e.EvidenceID == entry.EvidenceID)) return false;
            if (events.Count == Limit) events.RemoveAt(0);
            events.Add(entry);
            return true;
        }

        public void Save(SaveWriter writer)
        {
            writer.Write(1);
            writer.Write(events.Count);
            foreach (var e in events)
            {
                writer.Write((int)e.Act); writer.WriteString(e.EvidenceID); writer.WriteString(e.PersonID);
                writer.WriteString(e.At.ZoneID); writer.Write(e.At.X); writer.Write(e.At.Y);
                writer.Write(e.Tick); writer.Write(e.Fee);
            }
        }

        public void Load(SaveReader reader)
        {
            int version = reader.ReadInt(), count = reader.ReadInt();
            if (version != 1 || count < 0 || count > Limit) throw new InvalidDataException("Invalid travel memory header.");
            events.Clear();
            for (int i = 0; i < count; i++)
                if (!Add(new TravelMemory((TravelAct)reader.ReadInt(), reader.ReadString(), reader.ReadString(),
                    new TravelPoint(reader.ReadString(), reader.ReadInt(), reader.ReadInt()),
                    reader.ReadInt(), reader.ReadInt()))) throw new InvalidDataException("Invalid travel memory.");
        }
    }
}
