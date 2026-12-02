namespace CavesOfOoo.Core
{
    /// <summary>
    /// P5 B5 — the smallest noise model: moving, striking or casting stamps the actor
    /// with the current tick and emission cell. A recent sound can locate its maker
    /// only at that cell, never at a later silent position. Properties save with
    /// the entity; a legacy timestamp alone has no authoritative spatial evidence.
    /// </summary>
    public static class Noise
    {
        public const string Property = "NoiseTick";
        public const string SourceZoneProperty = "NoiseZone";
        public const string SourceXProperty = "NoiseX";
        public const string SourceYProperty = "NoiseY";

        public static void Mark(Entity actor)
        {
            // Written directly: a step must not fire IntPropertyChanged through every part.
            if (actor == null) return;
            actor.IntProperties[Property] = WorldClock.CurrentTick;
            var zone = actor.SpatialZone;
            var cell = zone?.GetEntityCell(actor);
            if (cell == null || cell.ParentZone != zone || zone.GetCell(cell.X, cell.Y) != cell)
            {
                actor.Properties.Remove(SourceZoneProperty);
                actor.IntProperties.Remove(SourceXProperty);
                actor.IntProperties.Remove(SourceYProperty);
                return;
            }
            actor.Properties[SourceZoneProperty] = zone.ZoneID;
            actor.IntProperties[SourceXProperty] = cell.X;
            actor.IntProperties[SourceYProperty] = cell.Y;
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
            return current != null && current.ParentZone == zone && current.X == x && current.Y == y
                && zone.GetCell(x, y) == current;
        }

        // A failed transactional sounding must restore the whole stamp, including
        // absence of keys in old saves. Value-type capture adds no per-step object.
        internal static State Capture(Entity actor) => new State(actor);
        internal readonly struct State
        {
            readonly bool hadTick, hadZone, hadX, hadY;
            readonly int tick, x, y;
            readonly string zone;
            internal State(Entity actor)
            {
                hadTick = actor.IntProperties.TryGetValue(Property, out tick);
                hadZone = actor.Properties.TryGetValue(SourceZoneProperty, out zone);
                hadX = actor.IntProperties.TryGetValue(SourceXProperty, out x);
                hadY = actor.IntProperties.TryGetValue(SourceYProperty, out y);
            }
            internal void Restore(Entity actor)
            {
                if (hadTick) actor.IntProperties[Property] = tick; else actor.IntProperties.Remove(Property);
                if (hadZone) actor.Properties[SourceZoneProperty] = zone; else actor.Properties.Remove(SourceZoneProperty);
                if (hadX) actor.IntProperties[SourceXProperty] = x; else actor.IntProperties.Remove(SourceXProperty);
                if (hadY) actor.IntProperties[SourceYProperty] = y; else actor.IntProperties.Remove(SourceYProperty);
            }
        }
    }
}
