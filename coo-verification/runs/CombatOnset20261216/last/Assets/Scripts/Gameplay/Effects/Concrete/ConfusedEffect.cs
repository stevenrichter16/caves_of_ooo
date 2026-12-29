namespace CavesOfOoo.Core
{
    /// <summary>
    /// Confused: penalizes DV and Agility. NPCs may move randomly.
    /// Does not stack (rejects duplicate).
    /// </summary>
    public class ConfusedEffect : Effect
    {
        public override string DisplayName => "confused";

        // WSP6.16 — TYPE_NEGATIVE backfill (see AcidicEffect.cs).
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE;

        private const int DV_PENALTY = 2;
        private const int AGI_PENALTY = 2;

        public ConfusedEffect(int duration = 4)
        {
            Duration = duration;
        }

        public override bool CanApply(Entity target)
        {
            // Cannot stack confusion
            var sep = target.GetPart<StatusEffectsPart>();
            if (sep != null && sep.HasEffect<ConfusedEffect>())
                return false;
            return true;
        }

        public override void OnApply(Entity target)
        {
            var dv = target.GetStat("DV");
            if (dv != null)
                dv.Penalty += DV_PENALTY;
            var agi = target.GetStat("Agility");
            if (agi != null)
                agi.Penalty += AGI_PENALTY;
            ReportOnset(target, target.GetDisplayName() + " is confused!");
        }

        public override void OnRemove(Entity target)
        {
            var dv = target.GetStat("DV");
            if (dv != null)
                dv.Penalty -= DV_PENALTY;
            var agi = target.GetStat("Agility");
            if (agi != null)
                agi.Penalty -= AGI_PENALTY;
            ReportRemoval(target.GetDisplayName() + " is no longer confused.");
        }

        public override bool OnStack(Effect incoming)
        {
            // Non-stacking: re-applying Confused is a no-op. CanApply already
            // rejects a duplicate on the normal ApplyEffect path, but
            // StatusEffectsPart.ApplyEffectInternal only consults CanApply
            // when NOT forced -- ForceApplyEffect skips straight to the
            // stacking loop. Without this override the base Effect.OnStack
            // default (false = "don't absorb, add a second instance") would
            // let a forced re-apply double the DV/Agility penalty. Mirrors
            // HibernatingEffect's identical non-stacking guard.
            return true;
        }

        public override string GetRenderColorOverride() => "&W";
    }
}
