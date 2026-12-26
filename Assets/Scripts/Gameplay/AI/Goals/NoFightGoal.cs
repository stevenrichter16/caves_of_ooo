namespace CavesOfOoo.Core
{
    /// <summary>
    /// Pacifist override goal. While this goal is on the stack, the NPC will not
    /// initiate combat — even if hostiles are in sight and even if HP is low.
    /// Mirrors Qud's NoFight goal handler.
    ///
    /// Contrast with BrainPart.Passive (a creature-level flag): NoFightGoal is a
    /// temporary, stack-based override. Use it for:
    /// - Truce / ceasefire quest states
    /// - "Charmed" or "Peaceful" status effects
    /// - NPCs acting as non-combatants during dialogue scenes
    /// - Conversation participants that shouldn't suddenly attack mid-sentence
    ///
    /// The goal sits at the top of the stack for Duration ticks (or indefinitely
    /// if Duration &lt;= 0). While active:
    /// - BoredGoal never runs (this goal is on top), so no KillGoal is pushed
    /// - CanFight() returns false, so combat-interrupt logic skips this NPC
    /// - The NPC optionally wanders randomly if Wander=true, otherwise idles in place
    ///
    /// Pop via Duration expiration or external RemoveGoal().
    ///
    /// ⚠️ Side-effect: while NoFightGoal is on top of the stack, <see cref="AIBoredEvent"/>
    /// does not fire, which means <b>all</b> <see cref="AIBehaviorPart"/> subclasses stop
    /// responding — including <see cref="AISelfPreservationPart"/>. A pacified creature
    /// at critical HP will <b>not</b> be retreated by self-preservation until the
    /// NoFightGoal expires or is removed. If you need "pacified EXCEPT for emergency
    /// retreat," call <see cref="BrainPart.RemoveGoal"/> on the NoFightGoal from a
    /// higher-priority listener (e.g., a TakeDamage handler) rather than relying on
    /// AIBored-driven behavior parts.
    /// </summary>
    public class NoFightGoal : GoalHandler
    {
        /// <summary>Turns to remain pacifist. &lt;= 0 means infinite (requires external removal).</summary>
        public int Duration;

        /// <summary>When true, wanders randomly while pacified. When false, idles in place.</summary>
        public bool Wander;

        /// <summary>Only fragile magical peace ends on actual HP damage.
        /// Quest/dialogue truces default to false. Public for goal save persistence.</summary>
        public bool BreakOnDamage;

        public NoFightGoal(int duration = 0, bool wander = false)
        {
            Duration = duration;
            Wander = wander;
        }

        public override bool CanFight() => false;
        public override bool IsBusy() => false;

        public override bool Finished()
        {
            return Duration > 0 && Age >= Duration;
        }

        /// <summary>A spell's calm is seen to end when it has run its course. A truce was agreed to, and pain has had its own say
        /// (<see cref="BrainPart.BreakDamageSensitivePeace"/>).</summary>
        public override void OnPop()
        {
            if (!BreakOnDamage || !Finished() || ParentEntity == null || ParentEntity.GetStatValue("Hitpoints", 0) <= 0) return;
            bool shookOff = Willpower.Percent(ParentEntity) > 0;
            MessageLog.AddObserved(ParentEntity, ParentEntity.GetDisplayName() + (shookOff ? " shakes off the calm." : "'s calm wears off."));
            if (CombatHistory.Seen(ParentEntity))
            {
                string who = CombatHistory.Name(ParentEntity);
                using var end = CombatHistory.Begin(who + "  /  Recovery", ParentEntity);
                CombatHistory.Add(CombatChange.Ended, shookOff ? "Shook off calm" : "Calm wore off", who);
            }
            if (shookOff) Willpower.Show(ParentEntity);
        }

        public override string Doing(Zone zone) => "Not looking for a fight.";

        public override void TakeAction()
        {
            if (ParentBrain != null)
                ParentBrain.CurrentState = AIState.Idle;

            if (Wander)
                PushChildGoal(new WanderRandomlyGoal());
            // else: do nothing — the goal sits on top and blocks combat acquisition.
        }
    }
}
