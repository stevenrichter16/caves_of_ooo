using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // Only the most recent elapsed round can overlap an active-zone handoff.
    // Persist its receipts with the world, including an immediate Continue.
    public sealed class JourneyEnvironmentPart : Part
    {
        public int LastRound = -1;
        public List<string> Pending = new List<string>();
    }

    /// <summary>Environment time and traveler status are separate owners.
    /// Enrolled workers still receive ordinary BeginTakeAction and EndTurn.</summary>
    internal static class JourneyEnvironment
    {
        static bool HasObserver(Zone zone, OverworldZoneManager world)
        {
            if (zone != null && zone == world?.ActiveZone)
                foreach (var observer in zone.GetEntitiesWithTag("Player"))
                    if (observer.SpatialZone == zone && zone.GetEntityCell(observer) != null) return true;
            return false;
        }

        internal static IDisposable Observe(Entity worker, OverworldZoneManager world) =>
            MessageLog.CanObserve(worker) && HasObserver(worker.SpatialZone, world) ? null : MessageLog.WithoutObserver();

        const int RoundTicks = TurnManager.ActionThreshold / TurnManager.DefaultSpeed;

        internal static void Advance(OverworldZoneManager world, int tick, bool skipping)
        {
            if (world == null || tick <= 0 || tick % RoundTicks != 0) return;
            var host = TurnManager.World;
            var workers = host?.GetPart<JourneySchedulePart>()?.Workers;
            if (workers == null || workers.Count == 0) return;
            var stamp = host.GetPart<JourneyEnvironmentPart>();
            if (stamp != null && tick <= stamp.LastRound) return;

            // Resolve the physical zones before callbacks can move, kill or
            // unenroll an actor. Never generate a zone or broadcast TickEnd.
            SortedDictionary<string, Zone> due = null;
            foreach (var worker in workers)
            {
                if (worker?.GetPart<JourneyPart>()?.Enrolled != true || worker.HasTag("Player")
                    || CombatSystem.IsDeathHandled(worker) || worker.SpatialZone is not { } zone
                    || (!skipping && world.ActiveZone == zone) || WorldLocationContext.For(zone) != world
                    || !world.CachedZones.TryGetValue(zone.ZoneID, out var placed) || placed != zone
                    || zone.GetEntityCell(worker) == null || zone.GetReadOnlyEntitiesWithPart<GasPoolPart>().Count == 0
                    || !SupportedClouds(zone)) continue;
                due ??= new SortedDictionary<string, Zone>(StringComparer.Ordinal);
                due[zone.ZoneID] = zone;
            }
            if (due == null) return;
            if (stamp == null) host.AddPart(stamp = new JourneyEnvironmentPart());
            stamp.LastRound = tick;
            stamp.Pending.Clear();
            foreach (var pair in due)
            {
                var zone = pair.Value;
                stamp.Pending.Add(pair.Key);
                using var observation = HasObserver(zone, world) ? null : MessageLog.WithoutObserver();
                GasSystem.AdvanceScheduled(zone, Seed(world.WorldSeed, tick, zone.ZoneID), tick);
            }
        }

        // A stamped player TickEnd can close a skip or follow a traveler
        // into a zone that has just had this round's environmental pass.
        internal static bool ConsumeElapsedRound(Zone zone, int tick)
        {
            var stamp = TurnManager.World?.GetPart<JourneyEnvironmentPart>();
            return zone != null && stamp != null && stamp.LastRound >= 0 && tick >= stamp.LastRound
                && tick - stamp.LastRound < RoundTicks && stamp.Pending.Remove(zone.ZoneID);
        }

        static bool SupportedClouds(Zone zone)
        {
            var clouds = zone.GetReadOnlyEntitiesWithPart<IGasBehaviorPart>();
            for (int i = 0; i < clouds.Count; i++)
                foreach (var part in clouds[i].Parts)
                    if (part is IGasBehaviorPart && part is not GasPoisonPart) return false;
            return true;
        }

        internal static bool Supports(Entity worker)
        {
            if (worker == null || worker.HasTag("Player") || CombatSystem.IsDeathHandled(worker)
                || worker.GetPart<BrainPart>()?.Target is { } threat && !(worker.HasPart<TravelerSafetyPart>()
                    && (CombatSystem.IsDeathHandled(threat) || TravelerEncounter.AdjacentThreat(worker, threat)))
                || worker.SpatialZone is not { } zone || !SupportedClouds(zone)) return false;
            var effects = worker.GetPart<StatusEffectsPart>()?.GetAllEffects();
            if (effects == null) return true;
            var guest = worker.GetPart<RoadsideVisitorPart>();
            foreach (var effect in effects)
            {
                if (guest != null && (effect is ParchedEffect || effect.GetType() == typeof(PoisonedEffect)
                    || effect is SittingEffect seat && guest.WakeTick > 0 && seat.Furniture == guest.Bed)) continue;
                // A witness needs ordinary turns for the shock to wear off,
                // including while the player is in another zone.
                if (effect is not WitnessedEffect && effect is not BleedingEffect && effect is not PoisonedByGasEffect
                    && effect is not FrozenEffect && effect is not StunnedEffect) return false;
            }
            return true;
        }

        // Scheduled turns have at most one opportunity per actor and tick.
        // Recreate independent local rolls, never serialize System.Random.
        internal static void PrepareStatus(Entity worker, int tick)
        {
            var bleed = worker.GetEffect<BleedingEffect>();
            var stun = worker.GetEffect<StunnedEffect>();
            var poison = worker.HasPart<RoadsideVisitorPart>() ? worker.GetEffect<PoisonedEffect>() : null;
            if (bleed == null && stun == null && poison == null) return;
            int worldSeed = WorldLocationContext.For(worker.SpatialZone)?.WorldSeed ?? 0;
            string key = worker.GetPart<JourneyPart>()?.WorkID ?? worker.ID;
            if (poison != null) poison.Rng = new Random(Seed(worldSeed, tick, "poison/" + key));
            if (bleed != null) bleed.Rng = new Random(Seed(worldSeed, tick, "bleed/" + key));
            if (stun != null) stun.Rng = new Random(Seed(worldSeed, tick, "stun/" + key));
        }

        internal static int Seed(int seed, int tick, string key)
        {
            unchecked
            {
                uint hash = (2166136261u ^ (uint)seed) * 16777619u ^ (uint)tick;
                foreach (var ch in key) hash = (hash ^ ch) * 16777619u;
                return (int)hash;
            }
        }
    }
}
