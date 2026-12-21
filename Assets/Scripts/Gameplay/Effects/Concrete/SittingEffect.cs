namespace CavesOfOoo.Core
{
    /// <summary>
    /// Activity effect: the entity is sitting in a chair or resting in a bed.
    /// Normally indefinite. A short nap uses the saved effect duration.
    /// Mirrors Qud's Sitting effect.
    /// </summary>
    public class SittingEffect : Effect
    {
        public override string DisplayName => "sitting";

        /// <summary>The furniture entity being used (chair/bed).</summary>
        public Entity Furniture;

        public SittingEffect(Entity furniture = null)
        {
            Duration = DURATION_INDEFINITE;
            Furniture = furniture;
        }

        public override int GetEffectType() => TYPE_ACTIVITY | TYPE_VOLUNTARY;

        public override void OnRemove(Entity target)
        {
            // Mark furniture as unoccupied
            if (Furniture != null)
            {
                var chair = Furniture.GetPart<ChairPart>();
                if (chair != null && (chair.Occupant == target
                    || (chair.Occupant == null && !target.HasTag("Player"))))
                { chair.Occupied = false; chair.Occupant = null; }

                Furniture.GetPart<BedPart>()?.Release(this);
            }
        }

        public override void OnTurnEnd(Entity target)
        {
            // Start on the first full turn, including a sleeper in an older save.
            if (Furniture?.GetPart<BedPart>()?.Napping(this) != true) return;
            if (Duration == DURATION_INDEFINITE) Duration = 8;
            base.OnTurnEnd(target);
        }
    }
}
