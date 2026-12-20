using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class TurnManager
    {
        /// <summary>Release an active-zone creature. A journey owns its exact
        /// balance only while it has no entry in the ordinary turn queue.</summary>
        public void LeaveActiveZone(Entity creature)
        {
            if (creature == null || creature.HasTag("Player") || creature == CurrentActor) return;
            if (creature.GetPart<JourneyPart>() is { Enrolled: true } trip && !CombatSystem.IsDeathHandled(creature))
                trip.CaptureDeparture(this);
            RemoveEntity(creature);
        }

        /// <summary>Bind a physically present creature once. Preserve the
        /// normal registration behavior for actors without a journey.</summary>
        public void EnterActiveZone(Entity creature, Zone zone)
        {
            if (creature == null || creature.HasTag("Player") || zone == null
                || creature.SpatialZone != zone || zone.GetEntityCell(creature) == null) return;

            AddEntity(creature);
            if (!IsRegistered(creature)) return;
            var brain = creature.GetPart<BrainPart>();
            if (brain == null) return;
            brain.CurrentZone = zone;
            if (creature.GetPart<JourneyPart>()?.Enrolled != true) brain.Rng = new System.Random();
        }

        bool AdmitJourney(Entity worker, JourneyPart trip)
        {
            var zone = worker.SpatialZone;
            var manager = WorldLocationContext.For(zone);
            if (worker.HasTag("Player") || CombatSystem.IsDeathHandled(worker) || manager == null
                || manager.ActiveZone != zone || zone.GetEntityCell(worker) == null
                || !manager.CachedZones.TryGetValue(zone.ZoneID, out var saved) || zone != saved) return false;
            // Consume the balance without triggering a begin, movement, a
            // speed grant, or another copy of the last completed action.
            _entries.Add(new TurnEntry { Entity = worker, Energy = trip.HasStoredEnergy ? trip.RemainingEnergy : 0 });
            trip.HasStoredEnergy = false;
            trip.RemainingEnergy = 0;
            if (worker.GetPart<BrainPart>() is { } brain) brain.CurrentZone = zone;
            return true;
        }

        // Called after zone membership and all entity bodies have been restored.
        // Do not replay arrival, settlement upkeep, work or registration callbacks.
        internal void ReconcileLoadedJourneys(OverworldZoneManager world)
        {
            if (world?.CachedZones == null) return;
            var seen = new HashSet<Entity>();
            for (int i = 0; i < _entries.Count; i++)
            {
                var worker = _entries[i].Entity;
                if (worker?.GetPart<JourneyPart>() is not { Enrolled: true } trip || worker.HasTag("Player")) continue;
                if (!seen.Add(worker) || CombatSystem.IsDeathHandled(worker) || worker.SpatialZone == null)
                {
                    _entries.RemoveAt(i--);
                    continue;
                }
                // If a malformed graph names both owners, the queue was the
                // spending authority. Never sum balances or spend the spare.
                if (trip.HasStoredEnergy) trip.Suspended = true;
                trip.HasStoredEnergy = false;
                trip.RemainingEnergy = 0;
            }
            foreach (var zone in world.CachedZones.Values)
            {
                foreach (var worker in zone.GetReadOnlyEntitiesWithPart<JourneyPart>())
                {
                    var trip = worker.GetPart<JourneyPart>();
                    if (!trip.Enrolled || worker.HasTag("Player") || CombatSystem.IsDeathHandled(worker)) continue;
                    if (worker.GetPart<BrainPart>() is { } brain) brain.CurrentZone = zone;
                    if (zone == world.ActiveZone) AddEntity(worker);
                    else if (IsRegistered(worker)) LeaveActiveZone(worker);
                }
            }
        }
    }
}
