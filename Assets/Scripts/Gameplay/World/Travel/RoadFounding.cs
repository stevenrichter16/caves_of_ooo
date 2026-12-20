using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    public enum RoadFoundingState { Pending, Ready, Held }
    public enum RoadHold { None, InvalidRequest, MissingEndpoint, NoWalk, Danger, Budget, Changed }

    /// <summary>Opt-in new-world construction before play. The caller provides
    /// actual endpoints and a worker profile. One Advance may generate ONE real
    /// intermediate zone. These are permanent world changes. Never run from
    /// preview, quoting, callbacks, or loading a saved world.</summary>
    public sealed class RoadFounding
    {
        readonly OverworldZoneManager world;
        readonly Entity traveler;
        readonly string[] candidates;
        readonly TravelPoint[] starts, goals;
        readonly SparseTravelSurvey outward, home;
        readonly int budget;
        readonly Zone active;
        bool advancing;
        WalkPlan there, back;

        public RoadFoundingState State { get; private set; }
        public RoadHold Hold { get; private set; }
        public int Requests { get; private set; }
        public string LastRequest { get; private set; }
        public WalkPlan Outward => State == RoadFoundingState.Ready ? there : null;
        public WalkPlan Home => State == RoadFoundingState.Ready ? back : null;

        public RoadFounding(OverworldZoneManager world, Entity traveler, IEnumerable<string> candidates,
            IEnumerable<TravelPoint> starts, IEnumerable<TravelPoint> goals,
            int outwardWeight, int homeWeight, int zoneBudget = 8)
        {
            this.world = world;
            this.traveler = traveler;
            this.starts = starts?.ToArray();
            this.goals = goals?.ToArray();
            budget = zoneBudget;
            if (world == null || traveler == null || candidates == null || zoneBudget < 0 ||
                outwardWeight < 0 || homeWeight < 0 || !TravelGround.Eligible(traveler,null))
            {
                Stop(RoadHold.InvalidRequest);
                return;
            }
            if (!Endpoint(this.starts) || !Endpoint(this.goals))
            {
                Stop(RoadHold.MissingEndpoint);
                return;
            }
            active = world.ActiveZone;
            this.candidates = candidates.Distinct(StringComparer.Ordinal).Where(TravelGround.ValidZone)
                .Where(id => id == this.starts[0].ZoneID || id == this.goals[0].ZoneID || Wilderness(world.WorldMap,id))
                .ToArray();
            outward = new SparseTravelSurvey(world,traveler,outwardWeight);
            home = new SparseTravelSurvey(world,traveler,homeWeight);
        }

        bool Endpoint(TravelPoint[] points) => points != null && points.Length > 0 &&
            points.All(p => p.ZoneID == points[0].ZoneID && TravelGround.ValidCell(p)) &&
            world.CachedZones.TryGetValue(points[0].ZoneID,out var zone) && zone?.ZoneID == points[0].ZoneID;

        static bool Wilderness(WorldMap map,string id)
        {
            var p = WorldMap.FromZoneID(id);
            return map.GetPOI(p.x,p.y) == null;
        }

        /// <summary>Authored search bound with one cardinal ring. Intermediate
        /// points of interest require their own explicit segment.</summary>
        public static string[] Corridor(WorldMap map, params string[] spine)
        {
            if (map == null || spine == null || spine.Length < 2 || !spine.All(TravelGround.ValidZone))
                return Array.Empty<string>();
            var candidates = new HashSet<string>(StringComparer.Ordinal) { spine[0],spine[spine.Length-1] };
            foreach (string id in spine)
            {
                if (Wilderness(map,id)) candidates.Add(id);
                foreach (var d in TravelGround.Directions)
                {
                    string neighbor = WorldMap.GetAdjacentZoneID(id,d.x,d.y);
                    if (neighbor != null && Wilderness(map,neighbor)) candidates.Add(neighbor);
                }
            }
            return candidates.OrderBy(id => id,StringComparer.Ordinal).ToArray();
        }

        RoadFoundingState Stop(RoadHold cause)
        {
            Hold = cause;
            return State = RoadFoundingState.Held;
        }

        RoadFoundingState Resolve(string id)
        {
            if (Requests >= budget) return Stop(RoadHold.Budget);
            if (world.CachedZones.ContainsKey(id) || !Wilderness(world.WorldMap,id) ||
                !TravelPlanner.CanSurveyTerrain(world.WorldMap,id)) return Stop(RoadHold.Changed);
            Requests++;
            LastRequest = id;
            var generated = world.GetZone(id);
            if (world.ActiveZone != active) return Stop(RoadHold.Changed);
            if (generated == null)
            {
                // Failed attempts count against the budget. Both legs avoid
                // the rejected terrain, even if the alternative is longer.
                if (!outward.RejectGeneration(id) || !home.RejectGeneration(id)) return Stop(RoadHold.Changed);
            }
            else if (generated.ZoneID != id || !world.CachedZones.TryGetValue(id,out var current) || generated != current)
                return Stop(RoadHold.Changed);
            return State;
        }

        public RoadFoundingState Advance()
        {
            if (advancing || State != RoadFoundingState.Pending) return State;
            if (world.ActiveZone != active || !Endpoint(starts) || !Endpoint(goals)) return Stop(RoadHold.Changed);
            advancing = true;
            try
            {
                there = outward.Inspect(candidates,starts,goals,out string needed);
                if (needed != null) return Resolve(needed);
                if (!there.Success || there.ExposedVisits > 0) return Stop(Reason(there));
                back = home.Inspect(candidates,new[] { there.Steps[there.Steps.Count-1] },
                    new[] { there.Steps[0] },out needed);
                if (needed != null) return Resolve(needed);
                if (!back.Success || back.ExposedVisits > 0) return Stop(Reason(back));
                return State = RoadFoundingState.Ready;
            }
            finally { advancing = false; }
        }

        static RoadHold Reason(WalkPlan plan) => plan.ExposedVisits > 0 || plan.Refusal == WalkRefusal.Danger
            ? RoadHold.Danger : RoadHold.NoWalk;

        public bool TryPublish(Entity worldEntity, string roadID)
        {
            if (State != RoadFoundingState.Ready || advancing || worldEntity?.HasTag("WorldEntity") != true ||
                string.IsNullOrWhiteSpace(roadID) || roadID.Length > 128) return false;
            var owner = worldEntity.GetPart<EstablishedRoadPart>();
            if (owner != null && owner.TryGet(roadID,out _)) return false;
            if (world.ActiveZone != active || !outward.Confirmed(there.Steps) || !home.Confirmed(back.Steps))
            {
                Stop(RoadHold.Changed);
                return false;
            }
            var road = new EstablishedRoad(roadID,world.WorldSeed,WalkPlan.PolicyVersion,there.Steps,back.Steps);
            if (owner != null) return owner.Add(road);
            owner = new EstablishedRoadPart();
            if (!owner.Add(road)) return false;
            worldEntity.AddPart(owner);
            return worldEntity.GetPart<EstablishedRoadPart>() == owner;
        }
    }
}
