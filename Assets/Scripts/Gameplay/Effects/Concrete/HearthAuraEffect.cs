namespace CavesOfOoo.Core
{
    /// <summary>
    /// Persistent warmth aura used by Hearthwarm.
    /// Lives on the caster and emits direct (non-radiant) heat into a chosen cell
    /// at turn start for a short duration, triggering material reactions each pulse.
    /// </summary>
    public class HearthAuraEffect : Effect
    {
        public override string DisplayName => "hearthwarm";

        public int TargetX;
        public int TargetY;
        public float JoulesPerPulse = 60f;

        public HearthAuraEffect()
        {
            Duration = 3;
        }

        public HearthAuraEffect(int targetX, int targetY, int duration = 3, float joulesPerPulse = 60f)
        {
            TargetX = targetX;
            TargetY = targetY;
            JoulesPerPulse = joulesPerPulse;
            Duration = duration;
        }

        public override void OnApply(Entity target)
        {
            ReportObservedOnset(target, target.GetDisplayName() + " kindles a gentle hearth aura.");
        }

        public override void OnTurnStart(Entity target, GameEvent context)
        {
            Zone zone = context?.GetParameter<Zone>("Zone");
            if (zone == null)
                return;

            Cell cell = zone.GetCell(TargetX, TargetY);
            if (cell == null)
                return;

            var targets = new System.Collections.Generic.List<Entity>(cell.Occupants);
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                Entity entity = targets[i];
                if (zone.GetEntityCell(entity) == null) continue;
                if (!entity.HasPart<ThermalPart>())
                    continue;

                var heatEvent = GameEvent.New("ApplyHeat");
                heatEvent.SetParameter("Joules", (object)JoulesPerPulse);
                heatEvent.SetParameter("Radiant", (object)false);
                heatEvent.SetParameter("Source", (object)target);
                heatEvent.SetParameter("Zone", (object)zone);
                entity.FireEvent(heatEvent);
                heatEvent.Release();
                MaterialReactionResolver.EvaluateReactions(entity, zone, null);
            }
        }

        public override bool OnStack(Effect incoming)
        {
            if (incoming is HearthAuraEffect aura)
            {
                TargetX = aura.TargetX;
                TargetY = aura.TargetY;
                JoulesPerPulse = aura.JoulesPerPulse;
                Duration = aura.Duration > Duration ? aura.Duration : Duration;
                return true;
            }

            return false;
        }

        public override string GetRenderColorOverride() => "&y";
    }
}
