namespace CavesOfOoo.Core
{
    /// <summary>
    /// Moving, striking or casting stamps the source and alerts the sound hunters
    /// already within earshot. The ordinary AI still chooses whom to pursue.
    /// </summary>
    public static class Noise
    {
        public const string Property = "NoiseTick";

        public static void Mark(Entity actor)
        {
            // Written directly: a step must not fire IntPropertyChanged through every part.
            if (actor == null) return;
            actor.IntProperties[Property] = WorldClock.CurrentTick;
            var zone = actor.SpatialZone;
            var turns = TurnManager.Active;
            if (zone == null || turns == null) return;
            var listeners = zone.GetReadOnlyEntitiesWithPart<HuntsBySoundPart>();
            for (int i = 0; i < listeners.Count; i++)
            {
                var listener = listeners[i];
                if (listener == actor || !(CreatureBehaviors.PerceptionOf(listener) is HuntsBySoundPart ears))
                    continue;
                var brain = listener.GetPart<BrainPart>();
                if (brain != null && SpatialQuery.Distance(zone, listener, actor) <= brain.SightRadius
                    && turns.IsRegistered(listener))
                    ears.Hear(actor, turns.CurrentActor == listener);
            }
        }

        // Called on a committed departure, before a new landing can make noise.
        // Leaving silently and coming back must never revive an old contact.
        internal static void LeftCell(Zone zone, Entity actor)
        {
            if (actor.SpatialZone != zone) actor.GetPart<HuntsBySoundPart>()?.ForgetAll();
            if (!actor.IntProperties.ContainsKey(Property)) return;
            var listeners = zone.GetReadOnlyEntitiesWithPart<HuntsBySoundPart>();
            for (int i = 0; i < listeners.Count; i++)
                listeners[i].GetPart<HuntsBySoundPart>()?.Forget(actor);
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
            if (actor == null) return false;
            int tick = actor.GetIntProperty(Property, int.MinValue);
            long age = (long)WorldClock.CurrentTick - tick;
            return tick != int.MinValue && age >= 0 && age <= window;
        }
    }
}
