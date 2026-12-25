using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Who saw a killing, and whose people hear about it. A faction's opinion of the player
    /// changes over a killing only when someone who would tell that faction saw both the
    /// victim fall and who did it. The dead, the sleeping and the player's own company tell
    /// no one. Animals teach only their own kind.
    /// </summary>
    internal static class KillWitness
    {
        /// <summary>Marks a creature that belongs to a household or a faction but cannot tell anyone.</summary>
        internal const string AnimalTag = "Animal";

        internal static bool IsAnimal(Entity e)
        {
            string faction = FactionManager.GetFaction(e);
            return faction == "Beasts" || faction == "Wildlife" || e != null && e.HasTag(AnimalTag);
        }

        /// <summary>Everyone who saw it, nearest first. Runs once per killing by the player.</summary>
        internal static List<Entity> Of(Entity victim, Entity killer, Zone zone)
        {
            var seen = new List<Entity>();
            var scene = zone?.GetEntityCell(victim);
            if (scene == null || zone.GetEntityCell(killer) == null) return seen;
            foreach (var e in zone.GetAllEntities())
                if (e != victim && e != killer && Saw(e, victim, killer, zone)) seen.Add(e);
            int Distance(Entity e) { var c = zone.GetEntityCell(e); return AIHelpers.ChebyshevDistance(c.X, c.Y, scene.X, scene.Y); }
            seen.Sort((a, b) => Distance(a) != Distance(b) ? Distance(a).CompareTo(Distance(b)) : string.CompareOrdinal(a.ID, b.ID));
            return seen;
        }

        static bool Saw(Entity e, Entity victim, Entity killer, Zone zone)
        {
            if (!e.HasTag("Creature") || e.HasTag("Player") || string.IsNullOrEmpty(FactionManager.GetFaction(e))) return false;
            var brain = e.GetPart<BrainPart>();
            if (brain == null || CombatSystem.IsDeathHandled(e) || e.GetStatValue("Hitpoints", 1) <= 0 || !Awake(e, brain)
                || BrainPart.ArePartyAligned(e, killer)) return false;
            // Seeing a body fall says nothing about who did it, so both must be in sight.
            return AIHelpers.TryGetTargetCell(e, victim, zone, brain.SightRadius, out _, requireSight: true)
                && AIHelpers.TryGetTargetCell(e, killer, zone, brain.SightRadius, out _, requireSight: true);
        }

        static bool Awake(Entity e, BrainPart brain)
            => !e.HasEffect<AsleepByGasEffect>() && !e.HasEffect<HibernatingEffect>() && !brain.HasGoal<DormantGoal>()
                && e.GetEffect<SittingEffect>()?.Furniture?.HasPart<BedPart>() != true;

        /// <summary>The nearest witness whose word reaches <paramref name="faction"/>, or null.</summary>
        internal static Entity Teller(List<Entity> seen, string faction)
        {
            for (int i = 0; i < seen.Count; i++) if (Tells(seen[i], faction)) return seen[i];
            return null;
        }

        static bool Tells(Entity witness, string faction)
        {
            string own = FactionManager.GetFaction(witness);
            if (faction == "Beasts" || faction == "Wildlife") return own == faction;
            if (IsAnimal(witness)) return false;
            return own == faction || FactionManager.GetFactionFeeling(own, faction) > FactionManager.HOSTILE_THRESHOLD
                && FactionManager.GetFactionFeeling(faction, own) > FactionManager.HOSTILE_THRESHOLD;
        }

        /// <summary>Says who saw, unless it was an open fight with declared enemies, where it is plain.</summary>
        internal static void Report(Entity victim, Entity killer, List<Entity> seen, bool heard)
        {
            Diag.Record("faction", heard ? "KillingSeen" : "KillingUnseen", killer, victim,
                new { faction = FactionManager.GetFaction(victim), witnesses = seen.Count });
            if (heard)
            {
                Entity named = null; bool anyone = false;
                foreach (var e in seen)
                {
                    if (IsAnimal(e) || DeclaredEnemy(e)) continue;
                    anyone = true;
                    if (MessageLog.CanObserve(e)) { named = e; break; }
                }
                if (anyone) MessageLog.Add($"{named?.GetDisplayName() ?? "Someone"} saw you kill {victim.GetDisplayName()}.");
            }
            else if (!IsAnimal(victim) && !DeclaredEnemy(victim)) MessageLog.Add("No one who might tell saw it.");
        }

        static bool DeclaredEnemy(Entity e)
            => PlayerReputation.GetFeeling(FactionManager.GetFaction(e)) <= FactionManager.HOSTILE_THRESHOLD;
    }
}
