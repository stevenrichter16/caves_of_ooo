using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CavesOfOoo.Core
{
    internal interface ILoadedPassage
    {
        void OnPaidStep(JourneyPart trip);
    }

    /// <summary>Route knowledge is separate from surface impressions. Only
    /// completed loaded walks can confirm an offered way. The old agreement
    /// stays intact and each new load must pass its own terrain check.</summary>
    public sealed class ShortcutBookPart : Part, ISaveSerializable
    {
        public override string Name => "ShortcutBook";
        const int Limit = 64, Steps = 4096;
        sealed class Way
        {
            internal string RoadID, First, Second;
            internal int Revision;
            internal bool Returning;
            internal IReadOnlyList<TravelPoint> Walk;
        }
        readonly List<Way> ways = new List<Way>();
        public int Count => ways.Count;
        public int Verified => ways.Count(w => !string.IsNullOrEmpty(w.Second));

        internal IEnumerable<IReadOnlyList<TravelPoint>> Options(string id, int revision, bool returning)
        {
            foreach (var way in ways)
                if (way.RoadID == id && way.Revision == revision && way.Returning == returning
                    && !string.IsNullOrEmpty(way.Second)) yield return way.Walk;
        }

        internal void Complete(EstablishedRoad road, int revision, bool returning,
            string duty, IReadOnlyList<TravelPoint> walk)
        {
            if (road == null || revision <= 0 || string.IsNullOrEmpty(duty) || walk == null || walk.Count < 2
                || walk.Count > Steps || road.PolicyVersion != WalkPlan.PolicyVersion) return;
            var original = returning ? road.Home : road.Outward;
            if (walk.Count >= original.Count || !walk[0].Equals(original[0])
                || !walk[walk.Count-1].Equals(original[original.Count-1]) || !Continuous(walk)) return;
            Way candidate = null;
            foreach (var way in ways)
            {
                if (way.RoadID != road.ID || way.Returning != returning) continue;
                if (way.First == duty || way.Second == duty) return;
                if (way.Revision == revision && way.Walk.SequenceEqual(walk)) candidate = way;
            }
            if (candidate != null)
            {
                if (string.IsNullOrEmpty(candidate.Second)) candidate.Second = duty;
                return;
            }
            if (ways.Count < Limit) ways.Add(new Way { RoadID = road.ID, First = duty,
                Revision = revision, Returning = returning, Walk = Array.AsReadOnly(walk.ToArray()) });
        }

        static bool Continuous(IReadOnlyList<TravelPoint> walk)
        {
            for (int i=1; i<walk.Count; i++)
                if (!TravelPlanner.AreNeighbors(walk[i-1],walk[i])) return false;
            return true;
        }

        public void Save(SaveWriter writer)
        {
            writer.Write(1); writer.Write(ways.Count);
            foreach (var way in ways)
            {
                writer.WriteString(way.RoadID); writer.Write(way.Revision); writer.Write(way.Returning);
                writer.WriteString(way.First); writer.WriteString(way.Second);
                writer.Write(way.Walk.Count);
                foreach (var p in way.Walk) RoadWearPart.WritePoint(writer, p);
            }
        }

        public void Load(SaveReader reader)
        {
            int version = reader.ReadInt(), count = reader.ReadInt();
            if (version != 1 || count < 0 || count > Limit) throw new InvalidDataException("Invalid shortcut book.");
            ways.Clear();
            for (int i=0; i<count; i++)
            {
                var way = new Way { RoadID = reader.ReadString(), Revision = reader.ReadInt(),
                    Returning = reader.ReadBool(), First = reader.ReadString(), Second = reader.ReadString() };
                int n = reader.ReadInt();
                if (string.IsNullOrEmpty(way.RoadID) || way.Revision <= 0 || string.IsNullOrEmpty(way.First)
                    || way.First == way.Second || n < 2 || n > Steps) throw new InvalidDataException("Invalid shortcut.");
                var path = new TravelPoint[n];
                for (int j=0; j<n; j++) path[j] = RoadWearPart.ReadPoint(reader);
                if (!Continuous(path)) throw new InvalidDataException("Discontinuous shortcut.");
                way.Walk = Array.AsReadOnly(path);
                ways.Add(way);
            }
        }
    }
}
