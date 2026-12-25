using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Attached to the player; listens for <c>AfterMove</c> events and
    /// advances the global clock by
    /// <see cref="WorldMapStepTurns"/> ticks when the move happened on
    /// the world-map zone. Represents the in-world time a single
    /// long-distance worldmap step takes — mirrors Qud's
    /// per-parasang tick burn (TerrainTravel.cs:222-264).
    ///
    /// <para>The Part is intentionally cheap: a single
    /// <see cref="HandleEvent"/> branch + an event-ID compare + a
    /// zone-id compare. Other zones (ground / underground) get no
    /// extra cost.</para>
    /// </summary>
    public class WorldMapTravelCostPart : Part
    {
        public override string Name => "WorldMapTravelCost";

        /// <summary>
        /// Ticks added to the global clock per cell of worldmap travel.
        /// Placeholder value — tuned in WM.7 playtest.
        /// </summary>
        public int WorldMapStepTurns = 10;

        // The same reach as an ordinary pale stalker's hearing. A constant
        // here keeps changes to vision or other actors from altering it.
        private const int FootstepRange = 10;

        // A route walker must have made an audible step here recently.
        // Never open a zone to find out, name someone at a distance or
        // give a bearing, destination, motive or forecast of their next move.
        internal static bool HeardOnThisStep(Entity actor, Cell cell)
        {
            var zone = cell?.ParentZone;
            if (actor?.HasTag("Player") != true || zone == null || !WorldMap.IsWorldMapZoneID(zone.ZoneID)
                || actor.SpatialZone != zone || zone.GetEntityCell(actor) != cell
                || WorldLocationContext.For(zone) is not { } map || map.ActiveZone != zone
                || TurnManager.World?.GetPart<JourneySchedulePart>() is not { } schedule) return false;
            var ground = WorldMapTraversal.SurfaceAddress(cell);
            if (ground == null || map.WorldMap?.InBounds(ground.WorldX, ground.WorldY) != true) return false;
            var id = WorldMap.ToZoneID(ground.WorldX, ground.WorldY, 0);
            if (!map.CachedZones.TryGetValue(id, out var surface) || surface?.ZoneID != id
                || WorldLocationContext.For(surface) != map) return false;
            foreach (var person in schedule.Workers)
            {
                if (person?.SpatialZone != surface || !person.HasPart<RoadsideVisitorPart>()
                    || person.GetPart<JourneyPart>() is not { Enrolled: true, Suspended: false } trip
                    || !LocalGatheringClaims.Alive(person) || !trip.LastStep.Relocated
                    || !Noise.Recent(person, 10) || person.GetIntProperty(Noise.Property, -1) != trip.LastStep.Tick
                    || trip.LastStep.Actual is not { } point || point.Level != WalkLevel.Ground
                    || surface.GetEntityCell(person) is not { } at || !point.Equals(CargoRoutePlanner.Point(at))) continue;
                if (WorldMapTraversal.Landing(actor, surface, map, out int sx, out int sy, out var level) != null
                    || level != WalkLevel.Ground) return false;
                if (AIHelpers.ChebyshevDistance(sx, sy, at.X, at.Y) <= FootstepRange) return true;
            }
            return false;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e == null || e.ID != "AfterMove") return true;
            // Only the player's own moves count for travel cost.
            var actor = e.GetParameter<Entity>("Actor");
            if (actor != ParentEntity) return true;
            // Only worldmap-zone moves consume travel time.
            var cell = e.GetParameter<Cell>("Cell");
            var zone = cell?.ParentZone;
            if (zone == null || !WorldMap.IsWorldMapZoneID(zone.ZoneID))
                return true;

            // Advance the global clock — no actor-energy ticks.
            PlayerWatchPart.Suspend(actor);
            TurnManager.Active?.AdvanceClock(WorldMapStepTurns);
            if (HeardOnThisStep(actor, cell))
                MessageLog.Add($"Footsteps below [{cell.X},{cell.Y}]. Press > to descend.");

            if (Diag.IsChannelEnabled("worldmap"))
            {
                int newX = e.GetIntParameter("NewX");
                int newY = e.GetIntParameter("NewY");
                var (worldX, worldY) = WorldMap.ZoneCellToWorldCell(newX, newY);
                Diag.Record(
                    category: "worldmap", kind: "Stepped",
                    actor: ParentEntity,
                    payload: new
                    {
                        toZoneX = newX,
                        toZoneY = newY,
                        toWorldX = worldX,
                        toWorldY = worldY,
                        turnsCost = WorldMapStepTurns,
                    });
            }
            return true;
        }
    }
}
