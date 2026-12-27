using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Goal that tracks and attacks a hostile target.
    /// Uses the goal stack with CoO's bounded perception/search policy.
    /// Tracks observed positions only. After losing sight, spends a finite
    /// search at the last observed cell, then leaves combat without forgiving
    /// faction/personal hostility. Memory fields round-trip through SaveGoal.
    ///
    /// Approach strategy:
    /// - Authored tactics → one safe supported ability, when selected
    /// - Adjacent fallback → melee attack
    /// - Not adjacent → try ranged ability, else walk toward target
    /// - Walking uses TryApproachWithPathfinding: greedy-first with A* fallback
    ///   when blocked by walls, so creatures navigate around obstacles to reach
    ///   moving targets (no more marlbacks stuck on building walls).
    /// </summary>
    public class KillGoal : GoalHandler
    {
        public Entity Target;
        public const int MaximumSearchActions = 6;
        // Mutable public fields are saved by SaveGoal. LoadGoal bypasses all
        // constructors: the legacy all-zero state MUST mean no prior knowledge.
        public bool HasLastSeen, Searching, Abandoned;
        public int LastSeenX, LastSeenY, SearchRemaining;
        public WalkLevel LastSeenLevel;
        /// <summary>How long an open flame has kept this hunter off, where it last paced from, and which of its lines were said (§S51).</summary>
        public int HeldByFire, HeldFromX, HeldFromY, SaidOfFire;

        public KillGoal(Entity target)
        {
            Target = target;
        }

        public override bool Finished()
        {
            // H1: a hunt already under way ends when the cloth falls between
            // hunter and quarry (the pursuers wait; a guest puts its fight down).
            // A saved Stay order can arrive after this hunt began, even while
            // another goal is on top. Do not search, reposition or chase on
            // resume. A strike already in progress has its own action owner.
            return Abandoned || Target == null || Target == ParentEntity
                // A posted worker resolves locally witnessed threats on its own
                // goal. A generic child must never inherit an unbounded chase.
                || ParentEntity?.GetPart<GuardDutyPart>()?.HasActiveDuty == true
                || (ParentBrain?.PartyLeader != null && (CompanionOrders.IsStaying(ParentEntity)
                    || CompanionCombat.RespectsCalm(ParentEntity, Target, CurrentZone)))
                || UnderTheClothEffect.Stands(ParentEntity, Target)
                || CavesOfOoo.Concerns.ConcernWorld.BloodPriceTruce(ParentEntity, Target)
                || CurrentZone?.GetEntityCell(Target) == null
                || Target.GetStatValue("Hitpoints", 1) <= 0 || CombatSystem.IsDeathHandled(Target);
        }

        public override void OnPush() => CreatureBehaviors.HuntBegan(ParentEntity);

        public override void OnPop()
        {
            // Clearing/replacing goals cannot cancel an already-paid fixed-ray
            // strike. The commitment owns that action independently of this goal.
            if (ParentBrain != null && ParentBrain.Target == Target
                && ParentEntity?.GetPart<CommittedMeleePart>()?.IsWindingUp != true)
                ParentBrain.Target = null;
        }

        public override string GetDetails()
        {
            if (Target == null) return null;
            string name = Target.GetDisplayName();
            if (string.IsNullOrEmpty(name)) return null;
            return Searching ? $"target={name} | searching=({LastSeenX},{LastSeenY}) | actions={SearchRemaining}"
                : $"target={name}";
        }

        public override void TakeAction()
        {
            if (Finished() || ParentEntity == null || CurrentZone.GetEntityCell(ParentEntity) == null)
            { Abandon("target-unavailable"); return; }

            bool visible = AIHelpers.TryGetVisibleTargetCell(ParentEntity, Target, CurrentZone,
                ParentBrain.SightRadius, out var observed)
                || SeenByLight.Extra(ParentEntity, Target, CurrentZone) is int lit && lit > 0 && AIHelpers.TryGetVisibleTargetCell(ParentEntity, Target, CurrentZone,
                    ParentBrain.SightRadius + lit, out observed);
            if (visible)
            {
                bool reacquired = Searching;
                HasLastSeen = true; LastSeenX = observed.X; LastSeenY = observed.Y; LastSeenLevel = observed.Level;
                SearchRemaining = MaximumSearchActions; Searching = false;
                if (reacquired) Announce(reacquired: true);
            }
            else
            {
                if (!HasLastSeen || !CurrentZone.InBounds(LastSeenX, LastSeenY) || SearchRemaining <= 0)
                { Abandon("no-observed-position"); return; }
                // A corrupt/older supplied budget cannot create endless search.
                SearchRemaining = Math.Min(MaximumSearchActions, SearchRemaining);
                if (!Searching)
                {
                    Searching = true;
                    Announce(reacquired: false);
                }
                SearchRemaining--;
            }

            ParentBrain.CurrentState = AIState.Chase;
            ParentBrain.Target = Target;

            var myPos = CurrentZone.GetEntityPosition(ParentEntity);

            // A finite carried treatment replaces this whole action, including
            // low-health retreat. Hidden self-treatment/recovery still spends a
            // search opportunity; neither action reads the target's coordinates.
            bool usedAction = ParentEntity.GetPart<TacticalSupplyPart>()?.TryUseEmergencyWater(Target, CurrentZone) == true
                || ParentEntity.GetPart<FieldMedicinePart>()?.TryUseMedicine(Target, CurrentZone, Rng) == true
                || ParentEntity.GetPart<WeaponRecoveryPart>()?.TryRecover(CurrentZone) == true;
            if (usedAction)
            {
                if (!visible && SearchRemaining <= 0) Abandon("search-spent");
                return;
            }

            // Keep the established treatment-before-retreat priority even when
            // the threat has just disappeared. A wounded observer must not
            // chase toward a remembered enemy merely because it lost sight.
            if (ShouldFlee())
            {
                Think("low hp, breaking off attack");
                Abandon("low-health-retreat");
                FailToParent();
                return;
            }
            var duty = ParentEntity.GetPart<WorksiteGuardPart>();
            if (duty?.Applies(ParentBrain, CurrentZone) == true && !duty.AllowsPursuit(CurrentZone, LastSeenX, LastSeenY))
            { Abandon("outside-worksite-duty"); return; }
            // Do not aim attacks or use a planar shortcut through a deck.
            // While searching, remember the observed floor even if the target
            // has moved out of sight since. Never ask a hidden target for a path.
            var myLevel=CurrentZone.LevelOf(ParentEntity);
            if (myLevel!=LastSeenLevel)
            {
                Follow(visible ? Target : null,duty);
                if (!visible && SearchRemaining<=0) Abandon("search-spent");
                return;
            }

            // S51: an animal and an open flame settle it between them first.
            if (FireShy.TakeAction(this, CurrentZone)) return;
            // P5: authored creature behaviours (stoop, grapple, pack) act first.
            if (CreatureBehaviors.TryAct(ParentEntity, Target, CurrentZone, Rng, visible)) return;
            if (!visible)
            {
                // A noise can spend a search step, never extend the hunt or
                // replace the remembered position with the thrower's.
                if (ParentEntity.GetPart<HuntsBySoundPart>()?.Investigate(ParentBrain, CurrentZone) != true
                    && (myPos.x != LastSeenX || myPos.y != LastSeenY))
                    Approach(LastSeenX, LastSeenY);
                if (SearchRemaining <= 0) Abandon("search-spent");
                return;
            }
            var targetPos = CurrentZone.GetEntityPosition(Target);

            // Only opted-in actors replace immediate melee with a commitment.
            // A refused adjacent start cannot fall through into an instant swing.
            var commitment = ParentEntity.GetPart<CommittedMeleePart>();
            if (commitment != null && commitment.TryBegin(Target, CurrentZone)) return;

            var tactics = ParentEntity.GetPart<CombatTacticsPart>();
            if (tactics != null && tactics.TryUseAbility(Target, CurrentZone, Rng)) return;
            if (tactics != null && tactics.TryPositionForShot(Target, CurrentZone)) return;

            if (SpatialQuery.Distance(CurrentZone,ParentEntity,Target) == 1)
            {
                if (commitment != null) return;
                Think($"attacking {Target.GetDisplayName()}");
                CombatSystem.PerformMeleeAttack(ParentEntity, Target, CurrentZone, Rng);
            }
            else
            {
                if (tactics != null || !AIHelpers.TryUseRangedAbility(ParentEntity, CurrentZone, Rng, myPos, targetPos))
                {
                    Think($"closing on {Target.GetDisplayName()}");
                    if (myLevel==WalkLevel.Upper || ParentEntity.HasPart<SpatialFootprintPart>() ||
                        Target.HasPart<SpatialFootprintPart>())
                        Follow(Target,duty);
                    else Approach(targetPos.x, targetPos.y);
                }
            }
        }

        private void Follow(Entity observedTarget,WorksiteGuardPart duty)
        {
            if (!FindPath.PursuitStep(CurrentZone,ParentEntity,observedTarget,
                LastSeenX,LastSeenY,LastSeenLevel,out var step)) return;
            var (dx,dy)=step;
            if (duty?.Applies(ParentBrain,CurrentZone)==true) duty.Step(CurrentZone,dx,dy);
            else MovementSystem.TryMoveDetailed(ParentEntity,CurrentZone,dx,dy);
        }

        private void Approach(int x, int y)
        {
            var duty = ParentEntity.GetPart<WorksiteGuardPart>();
            if (duty?.Applies(ParentBrain, CurrentZone) == true) duty.Approach(CurrentZone, x, y);
            else if (LastSeenLevel==WalkLevel.Upper) Follow(null,duty);
            else { var at = CurrentZone.GetEntityPosition(ParentEntity); AIHelpers.TryApproachWithPathfinding(ParentEntity, CurrentZone, at.x, at.y, x, y); }
        }

        /// <summary>Drops the hunt for something else to do first.</summary>
        internal void GiveUp(string reason, GoalHandler instead) { Abandon(reason); PushChildGoal(instead); }

        private void Abandon(string reason)
        {
            if (Abandoned) return;
            Abandoned = true;
            if (ParentBrain != null && ParentBrain.Target == Target) ParentBrain.Target = null;
            if (ParentBrain != null) ParentBrain.CurrentState = AIState.Idle;
            if (Diag.IsChannelEnabled("ai"))
                Diag.Record("ai", "PursuitAbandoned", ParentEntity, Target,
                    new { reason, hasLastSeen = HasLastSeen, lastSeenX = LastSeenX, lastSeenY = LastSeenY });
            Think("search ended: " + reason);
        }

        public override string Doing(Zone zone)
        {
            if (Abandoned || Target == null) return null;
            // A stationary ambusher can attack a neighbour without giving chase.
            string action = Searching ? "Looking for "
                : ParentEntity?.GetPart<BidesPart>()?.Rooted == true ? "Threatening " : "After ";
            return action + Seen(Target, zone) + ".";
        }

        // The hunter and the traveler can perceive different things. A visible
        // edge of a large creature counts even when its anchor is behind cover.
        private bool Witnessed(Entity actor)
        {
            if (actor.HasTag("Player")) return true;
            foreach (var cell in CurrentZone.GetOccupiedCells(actor))
                if (ThrowTrajectory.IsKnownOwner(cell, actor)) return true;
            return false;
        }

        private void Announce(bool reacquired)
        {
            if (Diag.IsChannelEnabled("ai"))
                Diag.Record("ai", reacquired ? "PursuitReacquired" : "PursuitLostSight", ParentEntity, Target,
                    new { lastSeenX = LastSeenX, lastSeenY = LastSeenY, remaining = SearchRemaining });

            // Report the transition only. Treatment or retreat can replace the
            // search step, and sampling perception again could change the result.
            bool hearing = CreatureBehaviors.PerceptionOf(ParentEntity) is HuntsBySoundPart;
            string verb = hearing
                ? (reacquired ? "hears" : "can no longer hear")
                : (reacquired ? "sees" : "loses sight of");
            string what = Target.HasTag("Player") ? "you" : Target.GetDisplayName();
            string text = verb + " " + what + (reacquired ? " again." : ".");
            Think(text);
            if (!Witnessed(ParentEntity) || !Witnessed(Target)) return;
            MessageLog.Add(MessageLog.CombatName(ParentEntity, Target, CurrentZone) + " " + text);
            // Losing somebody who stands in plain view is what gives it away.
            if (hearing && !reacquired) CreatureLessons.LearnHabit(ParentEntity, CurrentZone, "sound")?.Tell();
        }
    }
}
