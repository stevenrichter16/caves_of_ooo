namespace CavesOfOoo.Core
{
    /// <summary>
    /// P5 B5 — the smallest noise model: moving, striking or casting stamps the actor
    /// with the current tick, emission cell and body. A recent sound can locate its maker
    /// only with that placement, never at a later silent position or changed body. Properties save with
    /// the entity; a legacy timestamp alone has no authoritative spatial evidence.
    /// </summary>
    public static class Noise
    {
        public const string Property = "NoiseTick";
        public const string SourceZoneProperty = "NoiseZone";
        public const string SourceXProperty = "NoiseX";
        public const string SourceYProperty = "NoiseY";
        public const string SourceBodyProperty = "NoiseBody";
        const string SingleCellBody = "0,0";

        public static void Mark(Entity actor)
        {
            // Written directly: a step must not fire IntPropertyChanged through every part.
            if (actor == null) return;
            actor.IntProperties[Property] = WorldClock.CurrentTick;
            var zone = actor.SpatialZone;
            var cell = zone?.GetEntityCell(actor);
            if (cell == null || cell.ParentZone != zone || zone.GetCell(cell.X, cell.Y) != cell
                || !TryCurrentBody(actor, zone, cell, out string body))
            {
                actor.Properties.Remove(SourceZoneProperty);
                actor.IntProperties.Remove(SourceXProperty);
                actor.IntProperties.Remove(SourceYProperty);
                actor.Properties.Remove(SourceBodyProperty);
                return;
            }
            actor.Properties[SourceZoneProperty] = zone.ZoneID;
            actor.IntProperties[SourceXProperty] = cell.X;
            actor.IntProperties[SourceYProperty] = cell.Y;
            // Reuse authored text; do not build a body string on every step.
            actor.Properties[SourceBodyProperty] = body;
        }

        /// <summary>A step that landed on <paramref name="landed"/>: heard, unless the cell holds a <see cref="HushStripPart"/> (felt laid underfoot). Blows and casts still call <see cref="Mark"/> directly.</summary>
        public static void MarkStep(Entity actor, Cell landed)
        {
            if (landed != null && landed.HasObjectWithPart<HushStripPart>()) return;
            Mark(actor);
        }

        /// <summary>Made noise within the last <paramref name="window"/> ticks.</summary>
        public static bool Recent(Entity actor, int window)
        {
            if (actor == null || window < 0 || !actor.IntProperties.TryGetValue(Property, out int tick)
                || tick == int.MinValue) return false;
            long age = (long)WorldClock.CurrentTick - tick;
            return age >= 0 && age <= window;
        }

        /// <summary>Bounded location memory, not continuous tracking. Silent movement
        /// does not move the emission. Returning to that same cell inside the window
        /// is consistent with the remembered location. Fresh noise replaces it.</summary>
        public static bool RecentAtCurrentCell(Entity actor, Zone zone, int window)
        {
            if (!Recent(actor, window) || zone == null || actor.SpatialZone != zone
                || !actor.Properties.TryGetValue(SourceZoneProperty, out string sourceZone) || sourceZone != zone.ZoneID
                || !actor.IntProperties.TryGetValue(SourceXProperty, out int x)
                || !actor.IntProperties.TryGetValue(SourceYProperty, out int y)) return false;
            var current = zone.GetEntityCell(actor);
            if (current == null || current.ParentZone != zone || current.X != x || current.Y != y
                || zone.GetCell(x, y) != current || !TryCurrentBody(actor, zone, current, out string body)) return false;
            if (actor.Properties.TryGetValue(SourceBodyProperty, out string emittedBody)) return emittedBody == body;
            // Legacy located stamps establish only their single anchor cell.
            // Readers never add a body stamp to a saved entity.
            var occupied = zone.GetOccupiedCells(actor);
            return occupied.Count == 1 && occupied[0] == current;
        }

        static bool TryCurrentBody(Entity actor, Zone zone, Cell anchor, out string body)
        {
            var footprint = actor.GetPart<SpatialFootprintPart>();
            body = footprint?.CellsRaw ?? SingleCellBody;
            if (footprint != null)
                return footprint.ParentEntity == actor && zone.IsFootprintCurrent(actor)
                    && !string.IsNullOrEmpty(footprint.CellsRaw);
            var occupied = zone.GetOccupiedCells(actor);
            return occupied.Count == 1 && occupied[0] == anchor;
        }

        // A failed transactional sounding must restore the whole stamp, including
        // absence of keys in old saves. Value-type capture adds no per-step object.
        internal static State Capture(Entity actor) => new State(actor);
        internal readonly struct State
        {
            readonly bool hadTick, hadZone, hadX, hadY, hadBody;
            readonly int tick, x, y;
            readonly string zone, body;
            internal State(Entity actor)
            {
                hadTick = actor.IntProperties.TryGetValue(Property, out tick);
                hadZone = actor.Properties.TryGetValue(SourceZoneProperty, out zone);
                hadX = actor.IntProperties.TryGetValue(SourceXProperty, out x);
                hadY = actor.IntProperties.TryGetValue(SourceYProperty, out y);
                hadBody = actor.Properties.TryGetValue(SourceBodyProperty, out body);
            }
            internal void Restore(Entity actor)
            {
                if (hadTick) actor.IntProperties[Property] = tick; else actor.IntProperties.Remove(Property);
                if (hadZone) actor.Properties[SourceZoneProperty] = zone; else actor.Properties.Remove(SourceZoneProperty);
                if (hadX) actor.IntProperties[SourceXProperty] = x; else actor.IntProperties.Remove(SourceXProperty);
                if (hadY) actor.IntProperties[SourceYProperty] = y; else actor.IntProperties.Remove(SourceYProperty);
                if (hadBody) actor.Properties[SourceBodyProperty] = body; else actor.Properties.Remove(SourceBodyProperty);
            }
        }
    }
}
