namespace CavesOfOoo.Core
{
    /// <summary>Shared by sleep vapor and Still Heart. Hibernation has separate rules.</summary>
    public class AsleepByGasEffect : Effect
    {
        public override string DisplayName => "asleep";
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE;

        public AsleepByGasEffect(int duration = 5)
        {
            Duration = duration;
        }

        public override bool AllowAction(Entity target) => Duration == 0;

        public override void OnApply(Entity target)
        {
            if (target != null)
                MessageLog.AddObserved(target, target.HasTag("Player") ? "You fall asleep." : target.GetDisplayName() + " falls asleep.");
        }

        public override void OnRemove(Entity target)
        {
            if (target != null)
                ReportObservedRemoval(target, target.HasTag("Player") ? "You wake up." : target.GetDisplayName() + " wakes up.");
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
