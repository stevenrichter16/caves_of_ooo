namespace CavesOfOoo.Core
{
    /// <summary>One ordinary turn. Never enqueue movement which could
    /// outlive its assignment. The duty owns the last confirmed visit.</summary>
    public sealed class PatrolGoal : GoalHandler
    {
        public string Assignment;
        // This guard's own sighting, saved with the goal. No live reference
        // grants ongoing knowledge after the target leaves sight.
        public string LastThreatID, LastBeneficiaryID;
        public int ObservedX, ObservedY, ObservedTick;
        public bool Responding;

        GuardDutyPart Duty => ParentEntity?.GetPart<GuardDutyPart>();

        public override bool Finished() => Duty?.CanAct(Assignment, ParentBrain, CurrentZone) != true;

        public override void OnPop() => StandDown();

        void StandDown()
        {
            if (Responding && ParentBrain?.Target?.ID == LastThreatID
                && ParentEntity?.GetPart<CommittedMeleePart>()?.IsWindingUp != true)
                ParentBrain.Target = null;
            Responding = false;
        }

        public override string Doing(Zone zone) => "Walking a patrol.";

        public override void TakeAction()
        {
            if (Finished()) return;
            var duty = Duty;
            var zone = CurrentZone;
            var at = zone.GetEntityCell(ParentEntity);
            var post = duty.Area.Visit(zone, duty.Visit);
            ParentBrain.CurrentState = AIState.Idle;
            var threat = GuardResponsePolicy.Nearest(duty, zone, out var seen);
            if (threat != null)
            {
                Respond(duty, at, threat, seen);
                return;
            }
            StandDown();
            if (ShouldFlee()) return;

            if (at != post)
            {
                if (duty.Area.Contains(at))
                {
                    duty.Step(this, at, duty.Area.NextToward(zone, at, post));
                    return;
                }
                // Displacement never advances the cursor. Walk back to the
                // last verified visit through clear ground, or hold.
                var path = LocalPorterPart.RouteToExactCell(ParentEntity, post, zone, 8);
                if (path?.Count > 0) duty.Step(this, at, path[0]);
                return;
            }
            if (duty.Pause || duty.Area.Count == 1) { duty.Observe(); return; }
            int next = duty.Visit + (duty.Inbound ? -1 : 1);
            if (duty.Step(this, at, duty.Area.Visit(zone, next))) duty.Advance(next);
        }

        void Respond(GuardDutyPart duty, Cell at, Entity threat, Cell observed)
        {
            var zone = CurrentZone;
            var guard = ParentEntity;
            LastThreatID = threat.ID;
            LastBeneficiaryID = GuardResponsePolicy.AtRisk(duty, threat, zone);
            ObservedTick = WorldClock.CurrentTick;
            ObservedX = observed.X;
            ObservedY = observed.Y;
            ParentBrain.Target = threat;
            Responding = true;

            if (ShouldFlee())
            {
                // Escape is personal survival. The ordinary treatment and
                // retreat goal remains valid after the assignment ends.
                PushChildGoal(new FleeGoal(threat));
                return;
            }
            var commitment = guard.GetPart<CommittedMeleePart>();
            if (commitment?.TryBegin(threat, zone) == true) return;

            bool Current() => GuardResponsePolicy.CanIntervene(duty, threat, zone, out var seen)
                && seen == observed && !ShouldFlee();
            bool Allowed(Cell next) => duty.Area.NextToward(zone, at, next) == next
                && PatrolArea.Linked(zone, at, next) && PatrolArea.Clear(guard, zone, next);
            bool Move(Cell next) => duty.Step(this, at, next, Current);
            bool inside = duty.Area.Contains(at) && duty.Area.Contains(observed);
            var tactics = guard.GetPart<CombatTacticsPart>();
            if (inside && tactics != null && (tactics.TryUseAbility(threat, zone, Rng, projectilesOnly: true)
                || !Current() || tactics.TryPositionForShot(threat, zone, Allowed, Move))) return;
            if (!Current()) return;
            if (SpatialQuery.Distance(zone, guard, threat) == 1)
            {
                if (commitment == null) CombatSystem.PerformMeleeAttack(guard, threat, zone, Rng);
                return;
            }
            if (inside)
            {
                ParentBrain.CurrentState = AIState.Chase;
                Move(duty.Area.NextToward(zone, at, observed));
            }
        }
    }
}
