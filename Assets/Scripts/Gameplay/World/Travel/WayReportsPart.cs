using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CavesOfOoo.Core
{
    public enum WayFinding { Open, Blocked, Seen, Fallen }

    /// <summary>One witness, one sighting. A copy has its own delivery date,
    /// but retains the observation, source and correction link.</summary>
    public sealed class WayReport
    {
        public readonly string ID, SourceID, SubjectID, Corrects;
        public readonly int Observed, Delivered;
        public readonly TravelPoint At;
        public readonly WayFinding Kind;
        public readonly bool MayRelay;
        public bool Fresh => WorldClock.CurrentTick >= Delivered
            && (long)WorldClock.CurrentTick - Observed < WorldClock.DayLengthTicks;

        internal WayReport(string id, string source, string subject, string corrects, int observed, int delivered,
            TravelPoint at, WayFinding kind, bool mayRelay)
        {
            ID = id; SourceID = source; SubjectID = subject; Corrects = corrects;
            Observed = observed; Delivered = delivered; At = at; Kind = kind; MayRelay = mayRelay;
        }

        internal bool SameTopic(TravelPoint at, string subject) =>
            string.IsNullOrEmpty(subject) ? string.IsNullOrEmpty(SubjectID) && At.Equals(at) : SubjectID == subject;

        internal WayReport Relay(int tick) =>
            new WayReport(ID, SourceID, SubjectID, Corrects, Observed, tick, At, Kind, MayRelay);
    }

    /// <summary>Local witness memory. Never queries the player map, changes
    /// custody, signs a receipt or resolves a missing person's status.</summary>
    public sealed class WayReportsPart : Part, ISaveSerializable
    {
        public override string Name => "WayReports";
        const int Limit = 32;
        readonly List<WayReport> records = new List<WayReport>();
        public IReadOnlyList<WayReport> Records => records.AsReadOnly();

        WayReport LatestTopic(TravelPoint at, string subject) =>
            records.LastOrDefault(r => r.SameTopic(at, subject));

        public WayReport Latest(WayFinding kind, string subjectID = null) =>
            records.LastOrDefault(r => r.Kind == kind && (subjectID == null || r.SubjectID == subjectID)
                && LatestTopic(r.At, r.SubjectID) == r);

        public WayReport Find(string id) => records.Find(r => r.ID == id);

        static bool Alert(Entity actor) => LocalGatheringClaims.Alive(actor) && actor.HasTag("Creature")
            && !actor.HasTag("Player") && !string.IsNullOrEmpty(actor.ID)
            && actor.GetPart<BrainPart>() != null && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;

        static bool InSight(Entity actor, TravelPoint at, out Cell cell)
        {
            cell = null;
            var zone = actor?.SpatialZone;
            if (zone == null || zone.ZoneID != at.ZoneID || !TravelGround.ValidCell(at)
                || !TravelGround.ValidZone(at.ZoneID) || !Alert(actor)
                || zone.GetEntityCell(actor) is not { Level: WalkLevel.Ground } origin
                || Math.Max(Math.Abs(origin.X-at.X), Math.Abs(origin.Y-at.Y)) >
                    Math.Min(8, actor.GetPart<BrainPart>().SightRadius)
                || !AIHelpers.HasLineOfSight(zone, origin.X, origin.Y, at.X, at.Y)) return false;
            cell = zone.GetCell(at.X, at.Y);
            return cell != null;
        }

        static WayReportsPart Memory(Entity owner)
        {
            var book = owner.GetPart<WayReportsPart>();
            if (book == null) owner.AddPart(book = new WayReportsPart());
            return book;
        }

        bool Add(WayReport fact)
        {
            if (Find(fact.ID) != null) return false;
            // Keep dated history. An older account reaching a listener today
            // must not supersede a correction that reached them yesterday.
            int newer = records.FindIndex(r => r.Observed > fact.Observed || r.Corrects == fact.ID);
            if (newer < 0) records.Add(fact);
            else records.Insert(newer, fact);
            if (records.Count > Limit) records.RemoveAt(0);
            return records.Contains(fact);
        }

        public static bool TryObserve(Entity witness, TravelPoint at, WayFinding kind, Entity subject,
            out WayReport fact, bool mayRelay = true)
        {
            fact = null;
            if (!InSight(witness, at, out var cell)) return false;
            string subjectID = null;
            if (kind == WayFinding.Open || kind == WayFinding.Blocked)
            {
                if (subject != null || cell.Occupants.Any(e => e != witness && e.HasTag("Creature"))) return false;
                bool open = !cell.IsFoundation && LocalPorterPart.ClearStep(witness, witness.SpatialZone, cell);
                if ((kind == WayFinding.Open) != open) return false;
            }
            else
            {
                if (subject == null || subject.HasTag("Player") || subject == witness
                    || subject.SpatialZone != witness.SpatialZone || subject.SpatialZone.GetEntityCell(subject) != cell
                    || subject.GetPart<RenderPart>()?.Visible != true || string.IsNullOrEmpty(subject.ID)
                    || witness.SpatialZone.GetReadOnlyEntities().Count(e => e.ID == subject.ID) != 1) return false;
                if (kind == WayFinding.Seen && subject.HasTag("Creature") && LocalGatheringClaims.Alive(subject))
                    subjectID = subject.ID;
                else if (kind == WayFinding.Fallen && subject.HasTag("Corpse"))
                    subjectID = subject.GetProperty("SourceID");
                if (string.IsNullOrEmpty(subjectID)) return false;
            }
            int now = WorldClock.CurrentTick;
            var book = Memory(witness);
            var prior = book.LatestTopic(at, subjectID);
            if (prior != null && prior.SourceID == witness.ID && prior.Kind == kind && prior.At.Equals(at)
                && prior.MayRelay == mayRelay && prior.Fresh) { fact = prior; return true; }
            fact = new WayReport(Guid.NewGuid().ToString("N"), witness.ID, subjectID, prior?.ID, now, now, at, kind, mayRelay);
            if (!book.Add(fact)) return false;
            if (kind == WayFinding.Fallen) RoadWearPart.Memorial(witness, fact);
            return true;
        }

        // Caller chooses the search area. Only visible ground in a small
        // bounded sample can produce an observation, including a correction.
        public static int Survey(Entity witness, IEnumerable<TravelPoint> candidates)
        {
            int seen = 0;
            if (candidates == null) return seen;
            foreach (var at in candidates.Take(4))
                if (TryObserve(witness, at, WayFinding.Open, null, out _)
                    || TryObserve(witness, at, WayFinding.Blocked, null, out _)) seen++;
            return seen;
        }

        public static bool TryShare(Entity teller, Entity listener, string reportID)
        {
            if (!Alert(teller) || !Alert(listener) || teller == listener || teller.ID == listener.ID
                || teller.SpatialZone is not { } zone || listener.SpatialZone != zone
                || zone.GetEntityCell(teller)?.Level != WalkLevel.Ground
                || zone.GetEntityCell(listener)?.Level != WalkLevel.Ground
                || SpatialQuery.Distance(zone, teller, listener) > 1
                || FactionManager.IsHostile(teller, listener) || FactionManager.IsHostile(listener, teller)
                || teller.GetPart<WayReportsPart>() is not { } book || book.Find(reportID) is not { } fact
                || !fact.MayRelay || !fact.Fresh || book.LatestTopic(fact.At, fact.SubjectID) != fact) return false;
            return Memory(listener).Add(fact.Relay(WorldClock.CurrentTick));
        }

        internal static void TellNewest(Entity teller, Entity listener)
        {
            if (teller?.GetPart<WayReportsPart>() is not { } book) return;
            for (int i = book.records.Count-1; i >= 0; i--)
                if (TryShare(teller, listener, book.records[i].ID)) return;
        }

        public void Save(SaveWriter writer)
        {
            writer.Write(1); writer.Write(records.Count);
            foreach (var r in records)
            {
                writer.WriteString(r.ID); writer.WriteString(r.SourceID);
                writer.WriteString(r.SubjectID); writer.WriteString(r.Corrects);
                writer.Write(r.Observed); writer.Write(r.Delivered);
                writer.WriteString(r.At.ZoneID); writer.Write(r.At.X); writer.Write(r.At.Y);
                writer.Write((int)r.Kind); writer.Write(r.MayRelay);
            }
        }

        public void Load(SaveReader reader)
        {
            int version = reader.ReadInt(), count = reader.ReadInt();
            if (version != 1 || count < 0 || count > Limit) throw new InvalidDataException("Invalid way report header.");
            records.Clear();
            for (int i = 0; i < count; i++)
            {
                string id = reader.ReadString(), source = reader.ReadString(), subject = reader.ReadString(),
                    prior = reader.ReadString();
                int seen = reader.ReadInt(), received = reader.ReadInt();
                var at = new TravelPoint(reader.ReadString(), reader.ReadInt(), reader.ReadInt());
                var kind = (WayFinding)reader.ReadInt();
                bool mayRelay = reader.ReadBool();
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(source) || id == prior
                    || seen < 0 || received < seen || !TravelGround.ValidCell(at) || !TravelGround.ValidZone(at.ZoneID)
                    || kind < WayFinding.Open || kind > WayFinding.Fallen
                    || (kind >= WayFinding.Seen) == string.IsNullOrEmpty(subject) || Find(id) != null)
                    throw new InvalidDataException("Invalid way report.");
                records.Add(new WayReport(id, source, subject, prior, seen, received, at, kind, mayRelay));
            }
        }
    }
}
