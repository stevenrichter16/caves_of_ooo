namespace CavesOfOoo.Core
{
    /// <summary>
    /// Local defensive authority. A report, sponsorship, carried crate or a
    /// bystander's feud cannot authorize violence. Use direct sight and an
    /// independently hostile contact. No access to cargo or private doors.
    /// </summary>
    public static class GuardResponsePolicy
    {
        internal static bool Visible(Entity guard, Entity other, Zone zone, int radius, out Cell observed)
        {
            observed = null;
            return other != null && other != guard && other.HasTag("Creature")
                && other.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(other)
                && other.GetPart<RenderPart>()?.Visible != false
                && AIHelpers.TryGetTargetCell(guard, other, zone, radius, out observed, requireSight: true)
                && observed.Level == WalkLevel.Ground;
        }

        public static bool CanIntervene(GuardDutyPart duty, Entity threat, Zone zone, out Cell observed)
        {
            observed = null;
            var guard = duty?.ParentEntity;
            var brain = guard?.GetPart<BrainPart>();
            bool direct = guard?.GetPart<WatchVisitPart>()?.DirectAggression(duty, threat) == true;
            if (brain == null || !duty.CanAct(duty.Assignment, brain, zone)
                || brain.HasGoal<NoFightGoal>() || brain.PeekGoal()?.CanFight() == false
                || !Visible(guard, threat, zone, brain.SightRadius, out var seen)
                || (!direct && !FactionManager.IsHostile(guard, threat)) || BrainPart.ArePartyAligned(guard, threat)
                || threat.GetPart<BrainPart>()?.FindGoal<NoFightGoal>() is { BreakOnDamage: true } calm && !calm.Finished()
                || (brain.Passive && !direct && !brain.IsPersonallyHostileTo(threat))) return false;

            // A directly aggrieved guard may defend in place when pushed
            // outside, but may never pursue a fleeing target off the walk.
            if ((!duty.Area.Contains(seen) || !duty.Area.Contains(zone.GetEntityCell(guard)))
                && !((direct || brain.IsPersonallyHostileTo(threat)) && SpatialQuery.Distance(zone, guard, threat) == 1))
                return false;
            observed = seen;
            return true;
        }

        internal static Entity Nearest(GuardDutyPart duty, Zone zone, out Cell observed)
        {
            observed = null;
            Entity chosen = null;
            int nearest = int.MaxValue;
            foreach (var other in zone.GetEntitiesWithTag("Creature"))
            {
                if (!CanIntervene(duty, other, zone, out var at)) continue;
                int distance = SpatialQuery.Distance(zone, duty.ParentEntity, other);
                if (distance > nearest || (distance == nearest && string.CompareOrdinal(other.ID, chosen?.ID) >= 0))
                    continue;
                chosen = other;
                observed = at;
                nearest = distance;
            }
            return chosen;
        }

        // Name a visible stranger in immediate danger without consulting a
        // remote order, party membership or the threat's hidden intention.
        internal static string AtRisk(GuardDutyPart duty, Entity threat, Zone zone)
        {
            var guard = duty.ParentEntity;
            var radius = guard.GetPart<BrainPart>().SightRadius;
            foreach (var other in zone.GetEntitiesWithTag("Creature"))
                if (other != threat && Visible(guard, other, zone, radius, out var at)
                    && duty.Area.Contains(at) && SpatialQuery.Distance(zone, threat, other) == 1
                    && !FactionManager.IsHostile(guard, other) && FactionManager.IsHostile(threat, other))
                    return other.ID;
            return guard.ID;
        }
    }
}
