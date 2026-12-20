using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>A walk returns addresses. It never keeps a generated zone or an actor alive.</summary>
    public readonly struct TravelPoint : IEquatable<TravelPoint>
    {
        public readonly string ZoneID;
        public readonly int X, Y;
        public readonly WalkLevel Level;

        public TravelPoint(string zoneID, int x, int y, WalkLevel level = WalkLevel.Ground)
        {
            ZoneID = zoneID;
            X = x;
            Y = y;
            Level = level;
        }

        public bool Equals(TravelPoint other) => ZoneID == other.ZoneID && X == other.X && Y == other.Y && Level == other.Level;
        public override bool Equals(object obj) => obj is TravelPoint other && Equals(other);
        public override int GetHashCode() => (ZoneID, X, Y, Level).GetHashCode();
        public override string ToString() => $"{ZoneID} ({X},{Y}) {Level}";
    }

    public enum WalkRefusal { None, InvalidTraveler, UnsupportedFloor, MissingTerrain, NoStart, NoGoal, Danger, NoPath }
    public enum WalkRisk : byte { Clear, Exposed, Immediate }

    [Flags]
    public enum GroundExits : byte
    {
        None = 0, North = 1, East = 2, South = 4, West = 8, All = North | East | South | West
    }

    /// <summary>One traveler's current footing and directed ground connections.
    /// A blocked or unknown tile is represented by the default value.</summary>
    public readonly struct WalkSurface
    {
        public readonly bool Passable, AllowsCrossing;
        public readonly GroundExits Exits;
        public readonly WalkRisk Risk;

        public WalkSurface(GroundExits exits, bool allowsCrossing, WalkRisk risk)
        {
            Passable = true;
            Exits = exits;
            AllowsCrossing = allowsCrossing;
            Risk = risk;
        }
    }

    /// <summary>Optional pure lookup for an untouched zone. Verify the seed,
    /// traveler profile, load and survey revision. Return false on a mismatch.
    /// An existing real zone always supersedes a survey.</summary>
    public interface ITravelSurvey
    {
        bool TryRead(int worldSeed, Entity traveler, int extraWeight, TravelPoint point, out WalkSurface surface);
    }

    /// <summary>Caller-supplied queries run during search. They must be read-only.
    /// Permissions and additional observations can only narrow the native options.</summary>
    public sealed class WalkRules
    {
        public int ExtraWeight;
        public Func<TravelPoint, TravelPoint, bool> MayTraverse;
        public Func<TravelPoint, WalkRisk> DangerAt;
        public ITravelSurvey Survey;
    }

    public sealed class WalkPlan
    {
        public const int PolicyVersion = 1;
        public int Version => PolicyVersion;
        public bool Success => Refusal == WalkRefusal.None;
        public WalkRefusal Refusal { get; }
        /// <summary>Includes the chosen start and goal. Identical endpoints cost no movement.</summary>
        public IReadOnlyList<TravelPoint> Steps { get; }
        /// <summary>A search preference. Neither energy nor an elapsed time.</summary>
        public int Cost { get; }
        public int Crossings { get; }
        public int ExposedVisits { get; }

        internal WalkPlan(WalkRefusal refusal)
        {
            Refusal = refusal;
            Steps = Array.Empty<TravelPoint>();
        }

        internal WalkPlan(List<TravelPoint> steps, int cost, int crossings, int exposed)
        {
            Steps = steps.AsReadOnly();
            Cost = cost;
            Crossings = crossings;
            ExposedVisits = exposed;
        }
    }
}
