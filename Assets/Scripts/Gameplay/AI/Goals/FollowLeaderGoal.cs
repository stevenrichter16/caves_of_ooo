namespace CavesOfOoo.Core
{
    /// <summary>
    /// Goal that keeps a party member close to their leader.
    /// Pushed onto a follower's goal stack when the follower should
    /// move toward its <see cref="BrainPart.PartyLeader"/>.
    ///
    /// <para><b>Behavior:</b> each <see cref="TakeAction"/>, if the
    /// follower is farther than <see cref="CloseEnoughDistance"/>
    /// (Chebyshev) from the leader, take one step toward the
    /// leader's current cell via
    /// <see cref="AIHelpers.TryApproachWithPathfinding"/>. Harmless
    /// direct steps remain cheap; obstacles and terrain costs use
    /// the existing actor-aware route search with fresh positions.</para>
    ///
    /// <para><b>Combat assist (Docs/FOLLOWERS.md "Phase F.3.7"):</b>
    /// if the leader is actively mid-fight (has a live <see cref="KillGoal"/>
    /// targeting a hostile in the same zone), <see cref="TakeAction"/>
    /// pushes a <see cref="KillGoal"/> against that same target instead
    /// of idling or following. Takes priority over the close-enough
    /// idle check. When the assist fight ends, the pushed
    /// <see cref="KillGoal"/> pops naturally (its own
    /// <c>Finished()</c> logic) and this goal resumes on the next tick
    /// — no extra bookkeeping needed. No threat-model, friendly-fire, or
    /// formation logic — see the phase doc for what's deliberately out
    /// of scope.</para>
    ///
    /// <para><b>Termination cases (<see cref="Finished"/>):</b></para>
    /// <list type="bullet">
    ///   <item>Leader is null.</item>
    ///   <item>Leader has no <see cref="BrainPart"/> (no reachable zone).</item>
    ///   <item>Leader's <see cref="BrainPart.CurrentZone"/> is null
    ///         (leader is unregistered / mid-destruction / malformed).</item>
    ///   <item><see cref="GoalHandler.Age"/> exceeds
    ///         <see cref="MaxAgeBeforeGiveUp"/> (defensive timeout).
    ///         <see cref="TakeAction"/> resets Age to 0 while close-enough
    ///         AND while cross-zone (zone realignment), so the timeout
    ///         only fires when the follower has been continuously
    ///         failing to reach a reachable leader.</item>
    /// </list>
    ///
    /// <para><b>Persistent semantics (F.2.6 fix):</b> the goal does NOT
    /// finish when the follower is within
    /// <see cref="CloseEnoughDistance"/>. Following is ongoing, not
    /// one-shot — when the leader walks away the follower needs to
    /// re-pursue. Early F.1.5 design finished on close-enough; that
    /// broke recruit-from-adjacent because the goal popped on tick 1
    /// (recruiter is by definition adjacent at recruit time → distance
    /// 1 ≤ default 2 → Finished). When close, <see cref="TakeAction"/>
    /// idles (no-op) and resets Age; when far, it steps toward.</para>
    ///
    /// <para><b>Persistent across cross-zone (post-F.2.7 audit fix):</b>
    /// the goal does NOT finish when leader's zone differs from
    /// follower's. The earlier F.1.5 design popped the goal on cross-
    /// zone, which broke the "stranded follower" scenario: if F.2.7's
    /// transit couldn't place the follower (no passable adjacent cell),
    /// the goal popped on the next tick, and even when the player
    /// returned to the follower's zone, nothing re-pushed it. The
    /// follower stayed party-aligned but stopped following. The fix
    /// matches the close-enough pattern: <see cref="TakeAction"/> idles
    /// + resets Age when cross-zone; when zones realign, the goal
    /// naturally resumes pursuit. Truly unreachable leaders still time
    /// out via <see cref="MaxAgeBeforeGiveUp"/>.</para>
    ///
    /// <para><b>Qud parity:</b> Qud doesn't ship a dedicated
    /// FollowLeaderGoal — it composes the same observable behavior from
    /// PartyMember status feeding the Wander/Move goals. CoO factors
    /// it into a dedicated goal for clarity and to make the contract
    /// pinnable in tests. See <c>Docs/FOLLOWERS.md §F.1.5</c>.</para>
    ///
    /// <para><b>Persistence:</b> public fields only, so
    /// <see cref="XRL.SaveSystem.SaveGoal"/>'s reflective
    /// <c>WritePublicFields</c> serializes them automatically. Pinned by
    /// <c>FollowLeaderGoalTests.Goal_RoundTrips_With_LeaderReference</c>.</para>
    /// </summary>
    public class FollowLeaderGoal : GoalHandler
    {
        /// <summary>The leader entity this follower is tracking.</summary>
        public Entity Leader;

        /// <summary>
        /// Chebyshev distance at or under which the goal is satisfied.
        /// Default 2 — close enough to participate in the leader's
        /// adjacent-cell combat but not so close as to require occupying
        /// the leader's exact cell (which is impossible while leader is alive).
        /// </summary>
        public int CloseEnoughDistance = 2;

        /// <summary>
        /// Defensive timeout. If the follower can't reach the leader
        /// within this many ticks, give up. Prevents pathological
        /// "unreachable leader" states from spinning forever.
        /// </summary>
        public int MaxAgeBeforeGiveUp = 200;

        public FollowLeaderGoal() { }

        public FollowLeaderGoal(Entity leader)
        {
            Leader = leader;
        }

        public override string GetDetails()
        {
            if (Leader == null) return "leader=null";
            return $"leader={Leader.BlueprintName} age={Age}/{MaxAgeBeforeGiveUp}";
        }

        public override string Doing(Zone zone) => Leader == null ? null
            : CompanionOrders.IsStaying(ParentEntity) ? "Staying put, as asked." : "Following " + Seen(Leader, zone) + ".";

        public override bool Finished()
        {
            if (Leader == null) return true;
            if (Age > MaxAgeBeforeGiveUp && !CompanionOrders.IsStaying(ParentEntity)) return true;

            var leaderBrain = Leader.GetPart<BrainPart>();
            if (leaderBrain == null) return true;

            var leaderZone = leaderBrain.CurrentZone;
            if (leaderZone == null) return true;

            // Follow is persistent — do NOT finish on close-enough
            // (F.2.6 fix) OR on cross-zone (post-F.2.7 audit fix).
            // TakeAction handles both states by idling + resetting Age,
            // so the goal stays on the stack and re-pursues whenever
            // the leader becomes reachable again. See class docstring's
            // "Persistent semantics" + "Persistent across cross-zone"
            // sections for the rationale.
            return false;
        }

        public override void TakeAction()
        {
            // Defensive: Finished() is the canonical fail path, but
            // TakeAction must not NRE if it's called on a finished
            // goal (race conditions, manual invocation in tests).
            if (Leader == null) return;
            var leaderBrain = Leader.GetPart<BrainPart>();
            if (leaderBrain == null) return;
            var leaderZone = leaderBrain.CurrentZone;
            if (leaderZone == null) return;

            // Stay is an explicit saved travel order. It suppresses both
            // following and AI-leader assistance without expiring recruitment.
            if (CompanionOrders.IsStaying(ParentEntity))
            {
                Age = 0;
                var order = ParentEntity.GetEffect<RecruitedEffect>();
                if (order.Recruiter == Leader && order.PendingAttacker != null)
                {
                    var attacker = order.PendingAttacker;
                    order.PendingAttacker = null;
                    CompanionCombat.DefendInPlace(ParentEntity, attacker, CurrentZone, Rng);
                }
                return;
            }

            // Cross-zone: idle (stay on stack) and reset Age. Goal
            // resumes naturally if zones realign — e.g. F.2.7 transit
            // bringing follower along, or player returning to the
            // follower's zone. The Age reset preserves MaxAge for
            // genuinely-unreachable leaders (continuous failure) but
            // doesn't penalize a follower temporarily separated.
            if (leaderZone != CurrentZone)
            {
                Age = 0;
                return;
            }

            // Docs/FOLLOWERS.md "Phase F.3.7 -- Leader-target combat
            // assist". If the leader is actively mid-fight (has a live
            // KillGoal, not just a possibly-stale Target field -- see the
            // phase's verification-sweep note on why HasGoal<KillGoal>()
            // is checked rather than trusting Target alone), join the
            // fight against the same hostile instead of idling/following
            // passively. Takes priority over the close-enough idle check
            // below -- a follower standing right next to its fighting
            // leader must jump in, not just idle because it's "close
            // enough." No re-check of faction hostility here: trusts the
            // leader's own target legitimacy (documented, accepted
            // limitation -- see the phase doc).
            if (leaderBrain.HasGoal<KillGoal>() && leaderBrain.Target != null
                && CurrentZone.GetEntityCell(leaderBrain.Target) != null
                && !CompanionCombat.RespectsCalm(ParentEntity, leaderBrain.Target, CurrentZone)
                && AIHelpers.TryGetVisibleTargetCell(ParentEntity, leaderBrain.Target,
                    CurrentZone, ParentBrain.SightRadius, out _))
            {
                PushChildGoal(new KillGoal(leaderBrain.Target));
                return;
            }

            if (WithinCloseEnoughDistance())
            {
                // Idle when close enough. Reset Age so the
                // MaxAgeBeforeGiveUp timeout only fires when the
                // follower has been continuously failing to reach the
                // leader (e.g. pathologically unreachable), not after
                // 200 turns of happy following.
                Age = 0;
                return;
            }

            // Look up positions fresh each tick — the leader can move.
            var myPos = CurrentZone.GetEntityPosition(ParentEntity);
            var leaderPos = leaderZone.GetEntityPosition(Leader);
            if (myPos.x < 0 || leaderPos.x < 0) return;

            // Share combat's actor-aware approach: route around settlement
            // walls and costly terrain, retaining door permissions and the
            // ability to use a hazardous passage when no clear route exists.
            AIHelpers.TryApproachWithPathfinding(
                ParentEntity, CurrentZone,
                myPos.x, myPos.y,
                leaderPos.x, leaderPos.y);
        }

        /// <summary>
        /// Chebyshev distance check. Returns true if the follower is
        /// already within <see cref="CloseEnoughDistance"/> of the leader.
        /// Null-safe — returns false on missing positions.
        /// </summary>
        private bool WithinCloseEnoughDistance()
        {
            if (CurrentZone == null) return false;
            var leaderBrain = Leader?.GetPart<BrainPart>();
            var leaderZone = leaderBrain?.CurrentZone;
            if (leaderZone == null) return false;
            var myPos = CurrentZone.GetEntityPosition(ParentEntity);
            var leaderPos = leaderZone.GetEntityPosition(Leader);
            if (myPos.x < 0 || leaderPos.x < 0) return false;

            int dx = System.Math.Abs(myPos.x - leaderPos.x);
            int dy = System.Math.Abs(myPos.y - leaderPos.y);
            int chebyshev = dx > dy ? dx : dy;
            return chebyshev <= CloseEnoughDistance;
        }
    }
}
