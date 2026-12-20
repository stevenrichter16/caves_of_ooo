using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Short-lived, opt-in survey for one unchanging traveler and load.
    /// Ask for a missing zone, obtain its sample outside the planner, then retry.
    /// Discard after the quote or any profile, policy or world revision.
    /// The live world never generates terrain through this type.</summary>
    internal sealed class SparseTravelSurvey : ITravelSurvey
    {
        const int Count = Zone.Width * Zone.Height;
        const byte Present = 128, Crossing = 64;
        readonly OverworldZoneManager world;
        readonly Entity traveler;
        readonly int extraWeight;
        readonly Dictionary<string,byte[]> samples = new Dictionary<string,byte[]>(StringComparer.Ordinal);
        readonly HashSet<string> unavailable = new HashSet<string>(StringComparer.Ordinal);

        internal SparseTravelSurvey(OverworldZoneManager world, Entity traveler, int extraWeight)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.traveler = traveler ?? throw new ArgumentNullException(nameof(traveler));
            this.extraWeight = extraWeight;
        }

        // Capture only already materialized ground. One byte per cell encodes
        // standability, crossing, two risk bits and four directed exits.
        internal static byte[] Capture(OverworldZoneManager owner, string id, Entity profile, int weight)
        {
            var rules = new WalkRules { ExtraWeight = weight };
            if (owner == null || !TravelGround.Eligible(profile,rules) || !TravelGround.ValidZone(id) ||
                !owner.CachedZones.TryGetValue(id,out var zone) || zone?.ZoneID != id) return null;
            var terrain = new TravelGround(owner,id,profile,rules);
            var result = new byte[Count];
            for (int i=0; i<Count; i++)
            {
                var surface = terrain.Read(new TravelPoint(id,i%Zone.Width,i/Zone.Width),false);
                if (surface.Passable)
                    result[i] = (byte)(Present | (surface.AllowsCrossing ? Crossing : 0)
                        | ((int)surface.Risk << 4) | (int)surface.Exits);
            }
            return result;
        }

        /// <summary>The caller must match profile and generation policy before
        /// binding. A known generation refusal is explicit. An absent or damaged
        /// answer remains unresolved and cannot be substituted for a refusal.</summary>
        internal bool Bind(int worldSeed, int version, string id, int weight, byte[] cells, bool refused)
        {
            if (worldSeed != world.WorldSeed || version != WalkPlan.PolicyVersion || weight != extraWeight ||
                !TravelPlanner.CanSurveyTerrain(world.WorldMap,id) || world.CachedZones.ContainsKey(id) ||
                samples.ContainsKey(id) || unavailable.Contains(id)) return false;
            if (refused) return cells == null && unavailable.Add(id);
            if (cells == null || cells.Length != Count) return false;
            foreach (byte b in cells)
                if (b != 0 && ((b & Present) == 0 || (b & 48) == 48)) return false;
            samples.Add(id,(byte[])cells.Clone());
            return true;
        }

        internal bool RejectGeneration(string id) =>
            Bind(world.WorldSeed, WalkPlan.PolicyVersion, id, extraWeight, null, true);

        // Publication requires fresh authoritative cells on both legs. No
        // provisional or even previously captured mask can pass this check.
        internal bool Confirmed(IReadOnlyList<TravelPoint> steps)
        {
            var rules = new WalkRules { ExtraWeight = extraWeight };
            if (steps == null || steps.Count < 2 || !TravelGround.Eligible(traveler,rules)) return false;
            TravelGround terrain = null;
            WalkSurface previous = default;
            for (int i=0; i<steps.Count; i++)
            {
                var at = steps[i];
                if (!TravelGround.ValidCell(at) || !world.CachedZones.ContainsKey(at.ZoneID)) return false;
                if (terrain?.ID != at.ZoneID) terrain = new TravelGround(world,at.ZoneID,traveler,rules);
                var current = terrain.Read(at,false);
                if (!current.Passable || current.Risk != WalkRisk.Clear) return false;
                if (i > 0 && (!TravelPlanner.TryDirection(steps[i-1],at,out var exit) ||
                    !TravelGround.Permitted(steps[i-1],previous,at,current,exit,rules))) return false;
                previous = current;
            }
            return true;
        }

        public bool TryRead(int seed, Entity actor, int weight, TravelPoint point, out WalkSurface surface)
        {
            surface = default;
            if (seed != world.WorldSeed || actor != traveler || weight != extraWeight ||
                !TravelGround.ValidCell(point) || world.CachedZones.ContainsKey(point.ZoneID)) return false;
            if (!samples.TryGetValue(point.ZoneID,out var cells)) return unavailable.Contains(point.ZoneID);
            byte b = cells[point.Y * Zone.Width + point.X];
            if (b != 0) surface = new WalkSurface((GroundExits)(b & 15), (b & Crossing) != 0, (WalkRisk)((b >> 4) & 3));
            return true;
        }

        // Relaxed terrain provides a lower bound only inside this search. The
        // first missing zone is disclosed, never the provisional steps. Once
        // every selected zone is known the same walk is feasible at that cost.
        sealed class LowerBound : ITravelSurvey
        {
            readonly SparseTravelSurvey known;
            internal LowerBound(SparseTravelSurvey known) { this.known = known; }
            public bool TryRead(int seed, Entity actor, int weight, TravelPoint p, out WalkSurface surface)
            {
                if (known.TryRead(seed,actor,weight,p,out surface)) return true;
                if (seed != known.world.WorldSeed || actor != known.traveler || weight != known.extraWeight ||
                    known.world.CachedZones.ContainsKey(p.ZoneID)) return false;
                surface = new WalkSurface(GroundExits.All,true,WalkRisk.Clear);
                return true;
            }
        }

        /// <summary>MissingTerrain plus a requested ID means stop until data is
        /// supplied. Calls with a missing or exceeded external budget must hold.</summary>
        internal WalkPlan Inspect(IEnumerable<string> candidates, IEnumerable<TravelPoint> starts,
            IEnumerable<TravelPoint> goals, out string request, WalkRules rules = null)
        {
            request = null;
            var probe = new WalkRules
            {
                Survey = new LowerBound(this), ExtraWeight = extraWeight,
                MayTraverse = rules?.MayTraverse, DangerAt = rules?.DangerAt
            };
            var plan = TravelPlanner.Plan(world,traveler,candidates,starts,goals,probe);
            if (!plan.Success) return plan;
            foreach (var step in plan.Steps)
                if (!world.CachedZones.ContainsKey(step.ZoneID) && !samples.ContainsKey(step.ZoneID))
                {
                    request = step.ZoneID;
                    return new WalkPlan(WalkRefusal.MissingTerrain);
                }
            return plan;
        }
    }
}
