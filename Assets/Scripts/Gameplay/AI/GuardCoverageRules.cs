namespace CavesOfOoo.Core
{
    /// <summary>Queries only. A booking, a qualifying watch and immediate
    /// intervention are separate. The local trial promises melee reach only.</summary>
    public static class GuardCoverageRules
    {
        internal static bool Fit(Entity worker, Zone zone)
        {
            if (!GuardDutyPart.Ready(worker, zone, out var brain) || brain.HasGoal<NoFightGoal>()) return false;
            int hp = worker.GetStatValue("Hitpoints");
            int max = worker.GetStat("Hitpoints")?.Max ?? 0;
            return max <= 0 || (float)hp / max >= brain.FleeThreshold;
        }

        public static bool Serving(GuardDutyPart duty, Zone zone)
        {
            var worker = duty?.ParentEntity;
            var brain = worker?.GetPart<BrainPart>();
            if (brain == null || !duty.CanAct(duty.Assignment, brain, zone) || !Fit(worker, zone)) return false;
            var goal = brain.PeekGoal();
            var at = zone.GetEntityCell(worker);
            return (goal == null || goal is BoredGoal || goal is WaitGoal
                || goal is PatrolGoal expired && expired.Finished()
                || goal is PatrolGoal patrol && patrol.Assignment == duty.Assignment)
                && duty.Area.Contains(at) && PatrolArea.Clear(worker, zone, at);
        }

        public static bool AbleToHelp(GuardDutyPart duty, Entity threat, Zone zone)
        {
            if (!Serving(duty, zone) || !GuardResponsePolicy.CanIntervene(duty, threat, zone, out _)) return false;
            var worker = duty.ParentEntity;
            var guard = worker.GetPart<BrainPart>();
            var strike = worker.GetPart<CommittedMeleePart>();
            if (worker.GetPart<WatchVisitPart>() is { } visit && (visit.Unresolved || visit.Aiding != null
                || visit.LastResponse >= WorldClock.CurrentTick)) return false;
            return strike?.IsWindingUp != true && strike?.IsRecovering != true
                && guard.PeekGoal() is not PatrolGoal { Responding: true }
                && SpatialQuery.Distance(zone, worker, threat) == 1;
        }
    }
}
