namespace CavesOfOoo.Core
{
    /// <summary>
    /// Confusion penalizes dodge and Agility without redirecting movement.
    /// Fresh vapor can renew the duration of the existing penalty.
    /// </summary>
    public class ConfusedEffect : Effect
    {
        public override string DisplayName => "confused";

        // WSP6.16 — TYPE_NEGATIVE backfill (see AcidicEffect.cs). S53: of the mind, so a strong will cuts it short.
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE | TYPE_MENTAL;

        private const int DV_PENALTY = 2;
        private const int AGI_PENALTY = 2;

        public ConfusedEffect(int duration = 4)
        {
            Duration = duration;
        }

        // Only an incoming breath may renew the timer. Ordinary hits retain
        // their existing duplicate rejection, including after loading a save.
        private bool _renewFromVapor;
        internal static ConfusedEffect FromVapor(int duration) =>
            new ConfusedEffect(duration) { _renewFromVapor = true };

        public override bool CanApply(Entity target) =>
            _renewFromVapor || !target.HasEffect<ConfusedEffect>();

        public override void OnApply(Entity target)
        {
            _renewFromVapor = false;
            var dv = target.GetStat("DV");
            if (dv != null)
                dv.Penalty += DV_PENALTY;
            var agi = target.GetStat("Agility");
            if (agi != null)
                agi.Penalty += AGI_PENALTY;
            ReportObservedOnset(target, target.HasTag("Player") ? "You are confused!" : target.GetDisplayName() + " is confused!");
        }

        public override void OnRemove(Entity target)
        {
            var dv = target.GetStat("DV");
            if (dv != null)
                dv.Penalty -= DV_PENALTY;
            var agi = target.GetStat("Agility");
            if (agi != null)
                agi.Penalty -= AGI_PENALTY;
            bool you = target.HasTag("Player"), shookOff = Willpower.ShookOff(target, this);
            ReportObservedRemoval(target, shookOff ? (you ? "You shake" : target.GetDisplayName() + " shakes") + " off the confusion."
                : you ? "You are no longer confused." : target.GetDisplayName() + " is no longer confused.");
            if (shookOff) Willpower.Show(target);
        }

        public override bool OnStack(Effect incoming)
        {
            // Never apply the penalties twice, even for a forced duplicate.
            if (incoming is ConfusedEffect dose && dose._renewFromVapor
                && Duration != DURATION_INDEFINITE && dose.Duration >= Duration)
            {
                Duration = dose.Duration;
                JustApplied = Owner != null && TurnManager.Active?.CurrentActor == Owner;
            }
            return true;
        }

        public override string GetRenderColorOverride() => "&W";
    }
}
