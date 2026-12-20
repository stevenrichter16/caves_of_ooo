using System;

namespace CavesOfOoo.Core
{
    // A reaction spends this worker's one ordinary action. Returning true
    // prevents walking, a second reaction and a concurrent TakeTurn.
    internal interface IJourneyReaction
    {
        bool TryReact(Entity worker, OverworldZoneManager map, TurnManager turns);
    }

    internal static class TravelerEncounter
    {
        internal static bool AdjacentThreat(Entity worker, Entity target)
        {
            if (target == null || worker == null || target == worker || !target.HasTag("Creature")
                || !CommercialExchange.Beside(worker, target) || target.HasTag("Player")
                || target.GetPart<BrainPart>()?.PartyLeader?.HasTag("Player") == true
                || worker.SpatialZone.GetEntityCell(worker).Level != WalkLevel.Ground
                || target.GetStatValue("Hitpoints", 0) <= 0 || CombatSystem.IsDeathHandled(target)) return false;
            return FactionManager.IsHostile(worker, target) || FactionManager.IsHostile(target, worker);
        }

        internal static bool TryStrike(Entity attacker, Entity target, OverworldZoneManager map, TurnManager turns)
        {
            if (turns == null || map == null || !AdjacentThreat(attacker, target)
                || attacker.GetPart<JourneyPart>() is not { Enrolled: true } trip
                || !turns.OwnsJourneyAction(map, attacker, attacker.SpatialZone)
                || !turns.ClaimReactionStrike(attacker)) return false;
            // World, duty and tick are saved. Changing the observer, frame
            // partition or player RNG cannot turn a miss into a hit.
            var rng = new Random(JourneyEnvironment.Seed(map.WorldSeed, turns.TickCount, trip.WorkID + ".defend"));
            using var observation = JourneyEnvironment.Observe(attacker, map);
            CombatSystem.PerformCommittedMeleeAttack(attacker, target, attacker.SpatialZone, rng);
            return true;
        }
    }

    public partial class TurnManager
    {
        Entity reacting;
        bool struck;
        internal bool ClaimReactionStrike(Entity worker)
        {
            if (struck || worker == null || worker != reacting) return false;
            struck = true;
            return true;
        }

        bool ReactOnJourney(Entity actor, Zone zone)
        {
            if (reacting != null || actor?.GetPart<JourneyPart>() is not { Enrolled: true, Suspended: false }
                || actor.GetPart<BrainPart>() is not { InConversation: false, PartyLeader: null }
                || zone == null || actor.HasTag("Player") || CombatSystem.IsDeathHandled(actor)
                || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || GetEnergy(actor) < ActionThreshold || WorldLocationContext.For(zone) is not { } map
                || !OwnsJourneyAction(map, actor, zone)) return false;
            reacting = actor;
            struck = false;
            try
            {
                for (int i = 0; i < actor.Parts.Count; ++i)
                    if (actor.Parts[i] is IJourneyReaction ability && ability.TryReact(actor, map, this)
                        || struck || actor.SpatialZone != zone || CombatSystem.IsDeathHandled(actor)) return true;
                return false;
            }
            finally { reacting = null; struck = false; }
        }
    }

    /// <summary>Personal defense only. A carrier cannot seek out a fight,
    /// chase anyone off the itinerary or attack a player during a time skip.</summary>
    public sealed class TravelerSafetyPart : Part, IJourneyReaction
    {
        public int LastDefense = -1;
        public int Attempts;

        bool IJourneyReaction.TryReact(Entity worker, OverworldZoneManager map, TurnManager turns)
        {
            var brain = worker.GetPart<BrainPart>();
            if (brain.Target is { } prior && CombatSystem.IsDeathHandled(prior)) brain.Target = null;
            var threat = brain.Target;
            if (threat == null && brain.PersonalEnemies.Count > 0)
                foreach (var enemy in brain.PersonalEnemies)
                    if (TravelerEncounter.AdjacentThreat(worker, enemy)
                        && (threat == null || string.CompareOrdinal(enemy.ID, threat.ID) < 0)) threat = enemy;
            if (!TravelerEncounter.TryStrike(worker, threat, map, turns)) return false;
            LastDefense = turns.TickCount;
            Attempts++;
            return true;
        }
    }
}
