using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // A later sound outside this hunter's range must not renew an earlier one.
    public sealed class HeardSound
    {
        public Entity Source;
        public int Tick;
    }

    /// <summary>
    /// P5 B5 — eyeless. Canon (catacomb_village_design.md): the dead-zone "eyeless apex
    /// predators" the catacomb Wardens hunt. This creature perceives by hearing alone:
    /// a noise within its radius can be heard through darkness and around corners
    /// on its next action. Standing still gives it no new position.
    /// It replaces line of sight wherever an AI asks what it can perceive
    /// (<see cref="AIHelpers"/>), so finding, hunting and losing a target all follow it.
    /// </summary>
    public sealed class HuntsBySoundPart : Part, IPerceptionBehavior
    {
        public override string Name => "HuntsBySound";

        public int Window = 1;

        // Saved identity references, at most one per physical source. Noise.LeftCell
        // removes a moving source before a fresh step (or a silent landing).
        public List<HeardSound> HeardSources;
        private List<HeardSound> duringAction;

        private static int Find(List<HeardSound> sounds, Entity source)
        {
            if (sounds != null && source != null)
                for (int i = 0; i < sounds.Count; i++)
                    if (sounds[i]?.Source == source) return i;
            return -1;
        }

        internal void Hear(Entity source, bool acting)
        {
            var sounds = acting ? (duringAction ??= new List<HeardSound>()) : (HeardSources ??= new List<HeardSound>());
            int index = Find(sounds, source);
            if (index >= 0) sounds[index].Tick = WorldClock.CurrentTick;
            else sounds.Add(new HeardSound { Source = source, Tick = WorldClock.CurrentTick });
            EntityVisualHooks.EmitWildlife(ParentEntity, ParentEntity?.SpatialZone, WildlifeGesture.Listen, source);
        }

        internal void Forget(Entity source)
        {
            int index = Find(HeardSources, source);
            if (index >= 0) HeardSources.RemoveAt(index);
            index = Find(duringAction, source);
            if (index >= 0) duringAction.RemoveAt(index);
        }

        internal void ForgetAll()
        {
            HeardSources?.Clear();
            duringAction?.Clear();
        }

        // Multiple perception queries in one decision see the same sounds. A
        // reaction during that decision first becomes available on the next one.
        internal void EndOpportunity()
        {
            HeardSources?.Clear();
            if (duringAction?.Count > 0)
                (HeardSources, duringAction) = (duringAction, HeardSources);
        }

        public bool TryPerceive(Entity other, Zone zone, out bool perceived)
        {
            var turns = TurnManager.Active;
            if (turns == null || ParentEntity == null ||
                (turns.CurrentActor != ParentEntity && !turns.IsRegistered(ParentEntity)))
            {
                perceived = Noise.Recent(other, Window);
                return true;
            }

            // Don't carry an unspent sound across a long absence or unloaded zone.
            const int normalAction = TurnManager.ActionThreshold / TurnManager.DefaultSpeed;
            int index = Find(HeardSources, other);
            long age = index < 0 ? -1 : (long)WorldClock.CurrentTick - HeardSources[index].Tick;
            perceived = age >= 0 && age <= System.Math.Max(Window, normalAction)
                && zone != null && ParentEntity.SpatialZone == zone && other.SpatialZone == zone;
            return true;
        }
    }
}
