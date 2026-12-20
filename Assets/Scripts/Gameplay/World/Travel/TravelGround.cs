using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>One planning pass over one ground zone. All transient threat
    /// and footprint observations expire at the end of the call.</summary>
    internal sealed class TravelGround
    {
        internal static readonly (int x, int y, GroundExits exit, TransitionDirection direction)[] Directions =
        {
            (0, -1, GroundExits.North, TransitionDirection.North),
            (1, 0, GroundExits.East, TransitionDirection.East),
            (0, 1, GroundExits.South, TransitionDirection.South),
            (-1, 0, GroundExits.West, TransitionDirection.West)
        };

        readonly OverworldZoneManager world;
        readonly Entity traveler;
        readonly WalkRules rules;
        readonly Zone zone;
        readonly int sight;
        List<Cell> threats;

        internal readonly string ID;
        internal readonly int Left, Top;

        internal TravelGround(OverworldZoneManager world, string id, Entity traveler, WalkRules rules)
        {
            this.world = world;
            this.traveler = traveler;
            this.rules = rules;
            ID = id;
            var p = WorldMap.FromZoneID(id);
            Left = p.x * Zone.Width;
            Top = p.y * Zone.Height;
            world.CachedZones.TryGetValue(id, out zone);
            sight = Math.Min(8, traveler.GetPart<BrainPart>()?.SightRadius ?? 8);
        }

        internal static bool Eligible(Entity actor, WalkRules rules)
        {
            if (!LocalGatheringClaims.Alive(actor) || !actor.HasTag("Creature") ||
                DragSystem.IsDragging(actor) || DragSystem.IsBeingDragged(actor) ||
                rules?.ExtraWeight < 0 || actor.SpatialZone?.LevelOf(actor) == WalkLevel.Upper) return false;
            var offsets = actor.GetPart<SpatialFootprintPart>()?.Offsets;
            return offsets == null || offsets.Length == 1 && offsets[0].x == 0 && offsets[0].y == 0;
        }

        internal static bool ValidZone(string id)
        {
            var p = WorldMap.FromZoneID(id);
            return p.z == 0 && WorldMapAuthoring.InBounds(p.x, p.y) && WorldMap.ToZoneID(p.x, p.y) == id;
        }

        internal static bool ValidCell(TravelPoint point) =>
            point.Level == WalkLevel.Ground && point.X >= 0 && point.X < Zone.Width &&
            point.Y >= 0 && point.Y < Zone.Height && !string.IsNullOrEmpty(point.ZoneID);

        internal WalkSurface Read(TravelPoint at, bool allowSurvey, Entity vacated = null)
        {
            int weight = rules?.ExtraWeight ?? 0;
            WalkSurface surface;
            if (zone != null)
            {
                if (zone.ZoneID != ID) return default;
                var c = zone.GetCell(at.X, at.Y);
                if (c.IsFoundation || !LocalPorterPart.ClearStep(traveler, zone, c, vacated)
                    || weight > 0 && FirmMirePart.At(c,false) != null && !FirmMirePart.Safe(c,traveler,weight))
                    return default;
                var exits = GroundExits.All;
                if (zone.UpperLayout != null)
                    foreach (var d in Directions)
                        if (zone.StepDestination(c,c.X+d.x,c.Y+d.y)?.Level != WalkLevel.Ground)
                            exits &= ~d.exit;
                surface = new WalkSurface(exits, !c.HasObjectWithTag("ExcludeZoneArrival"), Risk(c));
            }
            else if (!allowSurvey || rules?.Survey == null || world.CachedZones.ContainsKey(ID)
                || !rules.Survey.TryRead(world.WorldSeed, traveler, weight, at, out surface))
                return default;

            if (!surface.Passable || surface.Risk > WalkRisk.Immediate) return default;
            var risk = rules?.DangerAt?.Invoke(at) ?? WalkRisk.Clear;
            return risk > surface.Risk ? new WalkSurface(surface.Exits, surface.AllowsCrossing, risk) : surface;
        }

        // Match the study's sight ceiling. A hostile touching the traveler is
        // an immediate hazard. More distant exposure can be traded for distance.
        WalkRisk Risk(Cell cell)
        {
            if (threats == null)
            {
                threats = new List<Cell>();
                foreach (var other in zone.GetEntitiesWithTag("Creature"))
                {
                    if (other == traveler || !LocalGatheringClaims.Alive(other) ||
                        !FactionManager.IsHostile(other, traveler)) continue;
                    foreach (var body in zone.GetOccupiedCells(other))
                        if (body?.Level == WalkLevel.Ground) threats.Add(body);
                }
            }
            var risk = WalkRisk.Clear;
            foreach (var t in threats)
            {
                int d = Math.Max(Math.Abs(cell.X - t.X), Math.Abs(cell.Y - t.Y));
                if (d > sight || !AIHelpers.HasLineOfSight(zone, cell.X, cell.Y, t.X, t.Y)) continue;
                if (d <= 1) return WalkRisk.Immediate;
                risk = WalkRisk.Exposed;
            }
            return risk;
        }

        internal static bool Permitted(TravelPoint from, WalkSurface before, TravelPoint to,
            WalkSurface after, GroundExits exit, WalkRules rules)
        {
            if (!before.Passable || !after.Passable || before.Risk >= WalkRisk.Immediate ||
                after.Risk >= WalkRisk.Immediate) return false;
            if (from.ZoneID == to.ZoneID)
            {
                if ((before.Exits & exit) == 0) return false;
            }
            else if (!before.AllowsCrossing || !after.AllowsCrossing) return false;
            return rules?.MayTraverse?.Invoke(from, to) != false;
        }
    }
}
