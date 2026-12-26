namespace CavesOfOoo.Core
{
    /// <summary>Shared by sleep vapor and Still Heart. Hibernation has separate rules.</summary>
    public class AsleepByGasEffect : Effect
    {
        public override string DisplayName => "asleep";
        // S53: of the mind, so a strong will cuts it short.
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE | TYPE_MENTAL;

        public AsleepByGasEffect(int duration = 5)
        {
            Duration = duration;
        }

        public override bool AllowAction(Entity target) => Duration == 0;

        public override void OnApply(Entity target)
        {
            if (target != null)
                ReportObservedOnset(target, target.HasTag("Player") ? "You fall asleep." : target.GetDisplayName() + " falls asleep.");
        }

        public override void OnRemove(Entity target)
        {
            if (target == null) return;
            bool you = target.HasTag("Player"), shookOff = Willpower.ShookOff(target, this);
            ReportObservedRemoval(target, shookOff ? you ? "You shake off the sleep and wake up." : target.GetDisplayName() + " shakes off the sleep and wakes up."
                : you ? "You wake up." : target.GetDisplayName() + " wakes up.");
            if (shookOff) Willpower.Show(target);
        }

        // TakeDamage listeners can still absorb the hit. Only break the sleep
        // that was present before the hit, after the survivor actually lost HP.
        internal void WakeAfterDamage(Entity target)
        {
            if (Duration == 0 || Owner != target || target.GetEffect<AsleepByGasEffect>() != this) return;
            Duration = 0;
            target.GetPart<StatusEffectsPart>().RemoveEffect(this);
        }

        public override bool OnStack(Effect incoming)
        {
            if (!(incoming is AsleepByGasEffect other)) return false;
            if (Duration != DURATION_INDEFINITE && (other.Duration == DURATION_INDEFINITE || other.Duration >= Duration))
            {
                Duration = other.Duration;
                // A renewed dose on the sleeper's turn gets its full time,
                // just like a fresh one. A weaker breath buys no extra turn.
                JustApplied = Owner != null && TurnManager.Active?.CurrentActor == Owner;
            }
            return true;
        }
    }
}
