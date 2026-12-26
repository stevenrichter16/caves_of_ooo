namespace CavesOfOoo.Core
{
    /// <summary>
    /// An unhurt hunter that has given up goes somewhere else for a while (Docs/SYSTEMIC-DEPTH.md §S51). It pays no attention to anyone until it is far enough off or somebody hurts it.
    /// Retreats and flight are for the wounded and end when the wound does; this ends when the wound begins.
    /// </summary>
    public class SlinkOffGoal : GoalHandler
    {
        public const int Turns = 14;
        public int FromX, FromY;
        public SlinkOffGoal(int fromX, int fromY) { FromX = fromX; FromY = fromY; }

        public override bool CanFight() => false;
        public override bool Finished() => Age > Turns || FireShy.Hurt(ParentEntity);
        public override string GetDetails() => $"from=({FromX},{FromY}) | age={Age}/{Turns}";

        public override string Doing(Zone zone) => "Drawing off.";

        public override void TakeAction()
        {
            ParentBrain.CurrentState = AIState.Wander; Think("losing interest");
            var at = CurrentZone.GetEntityPosition(ParentEntity);
            if (at.x >= 0) AIHelpers.TryStepAway(ParentEntity, CurrentZone, at.x, at.y, FromX, FromY);
        }
    }
}
