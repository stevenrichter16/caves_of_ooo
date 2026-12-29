namespace CavesOfOoo.Core
{
    /// <summary>Fixed archive architecture. Walls are always closed; a door
    /// derives closure from its existing lock. No second mutable/saved latch.
    /// This opt-in rule preserves ordinary wall vaulting and furniture rules.</summary>
    public sealed class SealedLibraryBarrierPart : Part
    {
        public override string Name => "SealedLibraryBarrier";
        public bool IsClosed => ParentEntity != null && (ParentEntity.GetPart<LockPart>()?.IsLocked ?? true);

        internal string OpenDoorText => CanSettle(Storylets.StoryletPart.LocalPlayer)
            ? "The iron has swung clear. A line of wear circles the outer keyway. Leave the register on archive paving and stand outside the clear doorway. Turning the keeper's key back settles who keeps it. Neither house pays."
            : "The iron door stands open. A line of wear circles the outer keyway.";

        private static bool CanSettle(Entity actor) => actor == null || StillleafArchiveContent.CanSeekRegister(actor);

        /// <summary>Stillleaf Archive SA.4: an opened vault door offers to be
        /// resealed; the world action itself validates key, register and place.</summary>
        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions" && !IsClosed && ParentEntity?.GetPart<LockPart>() != null
                && CanSettle(e.GetParameter<Entity>("Actor")))
                e.GetParameter<InventoryActionList>("Actions")?.AddActionWithHint(
                    "StillleafReseal", "reseal the vault (keeper's key)", StillleafCustody.ResealCommand,
                    "Leave the register inside. Resealing from outside settles custody for good.", 'r', -1);
            return true;
        }
    }
}
