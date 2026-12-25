using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>A confirmed two-way walk. It records precedent, not a right to
    /// enter, a reservation or a guarantee that a later traveler can pass.</summary>
    public sealed class EstablishedRoad
    {
        internal const int MaxSteps = 65536;
        public string ID { get; }
        public int WorldSeed { get; }
        public int PolicyVersion { get; }
        public IReadOnlyList<TravelPoint> Outward { get; }
        public IReadOnlyList<TravelPoint> Home { get; }
        public IReadOnlyList<string> ZoneIDs { get; }

        internal EstablishedRoad(string id, int seed, int version, IReadOnlyList<TravelPoint> outward,
            IReadOnlyList<TravelPoint> home)
        {
            ID = id;
            WorldSeed = seed;
            PolicyVersion = version;
            Outward = Array.AsReadOnly(outward.ToArray());
            Home = Array.AsReadOnly(home.ToArray());
            ZoneIDs = Array.AsReadOnly(Outward.Concat(Home).Select(p => p.ZoneID)
                .Distinct(StringComparer.Ordinal).ToArray());
        }

        internal bool Valid()
        {
            if (string.IsNullOrWhiteSpace(ID) || ID.Length > 128 || WorldSeed == 0 || PolicyVersion <= 0 ||
                !Connected(Outward) || !Connected(Home)) return false;
            return Outward[0].Equals(Home[Home.Count-1]) && Home[0].Equals(Outward[Outward.Count-1]);
        }

        static bool Connected(IReadOnlyList<TravelPoint> steps)
        {
            if (steps.Count < 2 || steps.Count > MaxSteps) return false;
            for (int i = 1; i < steps.Count; i++)
                if (!TravelPlanner.AreNeighbors(steps[i-1],steps[i])) return false;
            return true;
        }
    }

    /// <summary>Optional saved world component. Missing on old worlds.
    /// Loading rebuilds the address index without opening any zones.</summary>
    public sealed class EstablishedRoadPart : Part, ISaveSerializable
    {
        const int Format = 1, MaxRoads = 1024;
        readonly Dictionary<string,EstablishedRoad> roads = new Dictionary<string,EstablishedRoad>(StringComparer.Ordinal);
        public override string Name => "EstablishedRoad";
        public int Count => roads.Count;
        internal IEnumerable<EstablishedRoad> Published => roads.Values;

        internal bool Uses(TravelPoint point) => roads.Values.Any(road =>
            road.ZoneIDs.Contains(point.ZoneID) && (road.Outward.Contains(point) || road.Home.Contains(point)));

        public bool TryGet(string id, out EstablishedRoad road)
        {
            road = null;
            return id != null && roads.TryGetValue(id,out road);
        }

        internal bool Add(EstablishedRoad road)
        {
            if (road == null || !road.Valid() || roads.Count >= MaxRoads || roads.ContainsKey(road.ID)
                || roads.Values.Any(r => r.WorldSeed != road.WorldSeed)) return false;
            roads.Add(road.ID,road);
            return true;
        }

        public void Save(SaveWriter writer)
        {
            writer.Write(Format);
            writer.Write(roads.Count);
            foreach (var road in roads.Values.OrderBy(r => r.ID,StringComparer.Ordinal))
            {
                writer.WriteString(road.ID);
                writer.Write(road.WorldSeed);
                writer.Write(road.PolicyVersion);
                WriteWalk(writer,road.Outward);
                WriteWalk(writer,road.Home);
            }
        }

        // Version 1 stores ground addresses only, not upper coordinates. One
        // packed index per visit keeps repeated visits and exact border turns.
        static void WriteWalk(SaveWriter writer, IReadOnlyList<TravelPoint> steps)
        {
            writer.Write(steps.Count);
            foreach (var p in steps)
            {
                var at = WorldMap.FromZoneID(p.ZoneID);
                writer.Write(((at.y * WorldMap.Width + at.x) * Zone.Height + p.Y) * Zone.Width + p.X);
            }
        }

        static TravelPoint[] ReadWalk(SaveReader reader)
        {
            int length = reader.ReadInt();
            if (length < 2 || length > EstablishedRoad.MaxSteps) throw new InvalidDataException("Invalid road length.");
            var points = new TravelPoint[length];
            var ids = new Dictionary<int,string>();
            for (int i=0; i<length; i++)
            {
                int index = reader.ReadInt();
                if (index < 0 || index >= WorldMap.Width * WorldMap.Height * Zone.Width * Zone.Height)
                    throw new InvalidDataException("Invalid road address.");
                int region = index / (Zone.Width * Zone.Height);
                if (!ids.TryGetValue(region,out string id))
                    ids.Add(region,id = WorldMap.ToZoneID(region % WorldMap.Width, region / WorldMap.Width));
                points[i] = new TravelPoint(id,index % Zone.Width,index / Zone.Width % Zone.Height);
            }
            return points;
        }

        public void Load(SaveReader reader)
        {
            if (reader.ReadInt() != Format) throw new InvalidDataException("Unknown road format.");
            int count = reader.ReadInt();
            if (count < 0 || count > MaxRoads) throw new InvalidDataException("Invalid road count.");
            roads.Clear();
            for (int i=0; i<count; i++)
            {
                var road = new EstablishedRoad(reader.ReadString(),reader.ReadInt(),reader.ReadInt(),
                    ReadWalk(reader),ReadWalk(reader));
                if (!Add(road)) throw new InvalidDataException("Invalid or duplicate road.");
            }
        }
    }
}
