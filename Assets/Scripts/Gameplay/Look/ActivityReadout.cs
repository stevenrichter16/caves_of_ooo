namespace CavesOfOoo.Core
{
    /// <summary>S57: what somebody in plain sight is busy with, for Look and Examine. The words belong to the goal that is
    /// driving it (<see cref="GoalHandler.Doing"/>), so they cannot describe something it is not doing.</summary>
    public static class ActivityReadout
    {
        public static string Line(Entity who, Zone zone)
        {
            if (who == null || who.HasTag("Player") || !CombatIntentReadout.IsVisibleActor(who, zone)) return null;
            var brain = who.GetPart<BrainPart>();
            if (brain == null || Stopped(who)) return null;
            for (int i = brain.GoalCount - 1; i >= 0; i--)
                if (brain.PeekGoalAt(i)?.Doing(zone) is string words) return words.Length == 0 ? null : words;
            return null;
        }

        // Asleep, frozen or stunned: its effects already say so, and it is not going anywhere.
        static bool Stopped(Entity who)
        {
            var effects = who.GetPart<StatusEffectsPart>()?.GetAllEffects();
            if (effects == null) return false;
            for (int i = 0; i < effects.Count; i++)
                if (effects[i] != null && effects[i].Duration != 0 && !effects[i].AllowAction(who)) return true;
            return false;
        }
    }
}
