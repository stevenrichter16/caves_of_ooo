using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Party combat signals never grant an immediate attack. Following recruits
    /// can join a fight. Waiting recruits can answer personal harm in place on
    /// their own turn, without a pursuit goal.
    /// </summary>
    public static class CompanionCombat
    {
        /// <summary>A real player melee attempt, after the attack veto, may
        /// rally visible recruits even when the committed swing misses.</summary>
        public static void AfterPlayerMelee(Entity player, Entity target, Zone zone)
        {
            if (player?.HasTag("Player") != true || !LiveActor(player, zone)
                || !LiveActor(target, zone) || BrainPart.ArePartyAligned(player, target)) return;
            Rally(player, target, player, zone);
        }

        /// <summary>A completed direct spell or weapon hit can request the
        /// same assistance. Call only at the direct action boundary: ordinary
        /// attributed poison, terrain and reflected damage are not orders.</summary>
        public static void AfterPlayerDirectDamage(Entity player, Entity target, Zone zone, int actualDamage)
        {
            if (actualDamage > 0) AfterPlayerMelee(player, target, zone);
        }

        /// <summary>Actual HP loss may prompt local defense of a living player
        /// or direct recruit against an existing hostile. This is not a general
        /// NPC retaliation/alert rule. Each responder must see both participants.</summary>
        public static void AfterHostileDamage(Entity victim, Entity source, Zone zone)
        {
            if (!LiveActor(victim, zone) || !LiveActor(source, zone)
                || BrainPart.ArePartyAligned(victim, source)
                || (!FactionManager.IsHostile(source, victim) && !FactionManager.IsHostile(victim, source))) return;
            var player = victim.HasTag("Player") ? victim : victim.GetEffect<RecruitedEffect>()?.Recruiter;
            if (player?.HasTag("Player") != true) return;
            if (victim != player && !CurrentRecruit(victim, player, zone)) return;
            if (BrainPart.ArePartyAligned(player, source)) return;
            // Defending oneself requires local contact. Calling the party
            // to help still requires the player in this zone.
            if (victim != player && CompanionOrders.IsStaying(victim) && CanDefendInPlace(victim, source, zone))
                victim.GetEffect<RecruitedEffect>().PendingAttacker = source;
            if (LiveActor(player, zone)) Rally(player, source, victim, zone);
        }

        // Only the fragile spell is a truce. Dialogue, work and other
        // non-fighting goals are not protection against an attack.
        internal static bool UnderCalm(Entity target) => ActiveCalm(target) != null;

        internal static NoFightGoal ActiveCalm(Entity target)
        {
            var brain = target?.GetPart<BrainPart>();
            if (brain == null) return null;
            for (int i = brain.GoalCount - 1; i >= 0; --i)
                if (brain.PeekGoalAt(i) is NoFightGoal peace && peace.BreakOnDamage && !peace.Finished())
                    return peace;
            return null;
        }

        // Decide at the recruit's opportunity, including after Continue.
        // An unseen quarry changing state must not end a last-seen search.
        internal static bool RespectsCalm(Entity member, Entity target, Zone zone)
        {
            var brain = member?.GetPart<BrainPart>();
            var player = brain?.PartyLeader;
            return player?.HasTag("Player") == true && UnderCalm(target)
                && CurrentRecruit(member, player, zone)
                && target.GetPart<RenderPart>()?.Visible != false
                && AIHelpers.TryGetTargetCell(member, target, zone, brain.SightRadius, out _, requireSight: true);
        }

        private static bool CanDefendInPlace(Entity member, Entity source, Zone zone)
        {
            var brain = member.GetPart<BrainPart>();
            return !brain.InConversation && !brain.HasGoal<NoFightGoal>()
                && !UnderTheClothEffect.Stands(member, source)
                && SpatialQuery.Distance(zone, member, source) == 1
                && !RespectsCalm(member, source, zone)
                && Seen(member, source, zone, brain.SightRadius);
        }

        // Called only by the waiting follow goal, once on the recruit's turn.
        // Resolve the same body again, never a replacement in the old cell.
        internal static void DefendInPlace(Entity member, Entity source, Zone zone, System.Random rng)
        {
            var player = member.GetPart<BrainPart>()?.PartyLeader;
            if (player == null || !CurrentRecruit(member, player, zone) || !LiveActor(source, zone)
                || BrainPart.ArePartyAligned(member, source) || BrainPart.ArePartyAligned(player, source)
                || (!FactionManager.IsHostile(source, member) && !FactionManager.IsHostile(member, source))
                || !CanDefendInPlace(member, source, zone)
                || member.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return;

            var commitment = member.GetPart<CommittedMeleePart>();
            if (commitment != null) commitment.TryBegin(source, zone);
            else CombatSystem.PerformMeleeAttack(member, source, zone, rng);
        }

        private static void Rally(Entity player, Entity target, Entity witness, Zone zone)
        {
            var roster = player.GetPart<BrainPart>()?.PartyMembers;
            // A miss or an old wound ticking is not a new fight. A real
            // direct hit signals again after HP loss has broken the spell.
            if (roster == null || roster.Count == 0) return;
            // Local party size only; snapshot protects goal dispatch from later
            // lifecycle changes without a zone scan or recursive party relay.
            foreach (var member in new List<Entity>(roster))
            {
                if (!CurrentRecruit(member, player, zone) || member == target || CompanionOrders.IsStaying(member)) continue;
                var brain = member.GetPart<BrainPart>();
                if (brain.InConversation || brain.HasGoal<NoFightGoal>()
                    || FactionManager.IsHostile(member, player)
                    || FactionManager.IsHostile(player, member)) continue;
                if (RespectsCalm(member, target, zone) || !Seen(member, target, zone, brain.SightRadius)
                    || !Seen(member, witness, zone, brain.SightRadius)) continue;
                // A second attacker can act before the recruit's next turn.
                // Retire only the visible, pacified hunt above this follow order.
                if (brain.PeekGoal() is KillGoal hunt
                    && brain.PeekGoalAt(brain.GoalCount - 2) is FollowLeaderGoal prior && prior.Leader == player
                    && RespectsCalm(member, hunt.Target, zone))
                    brain.RemoveGoal(hunt);
                if (!(brain.PeekGoal() is FollowLeaderGoal follow) || follow.ParentBrain != brain
                    || follow.Leader != player || follow.Finished()) continue;
                brain.PushGoal(new KillGoal(target));
            }
        }

        private static bool Seen(Entity observer, Entity target, Zone zone, int sight)
            => target.GetPart<RenderPart>()?.Visible != false
                && AIHelpers.TryGetVisibleTargetCell(observer, target, zone, sight, out _);

        private static bool CurrentRecruit(Entity member, Entity player, Zone zone)
        {
            if (!LiveActor(member, zone) || member.HasTag("Player")) return false;
            var brain = member.GetPart<BrainPart>(); var recruited = member.GetEffect<RecruitedEffect>();
            return brain?.ParentEntity == member && brain.CurrentZone == zone && brain.PartyLeader == player
                && recruited?.Owner == member && recruited.Recruiter == player && recruited.Duration != 0
                && player.GetPart<BrainPart>()?.PartyMembers?.Contains(member) == true;
        }

        private static bool LiveActor(Entity actor, Zone zone)
        {
            var body = actor?.GetPart<PhysicsPart>();
            return actor != null && zone != null && actor.HasTag("Creature")
                && actor.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(actor)
                && actor.SpatialZone == zone && zone.GetEntityCell(actor) != null
                && body?.ParentEntity == actor && body.InInventory == null && body.Equipped == null;
        }
    }
}
