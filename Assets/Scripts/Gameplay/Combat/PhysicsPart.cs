namespace CavesOfOoo.Core
{
    /// <summary>
    /// Handles physical properties: solidity, weight, and movement validation.
    /// Mirrors Qud's Physics part. When an entity with Physics tries to move,
    /// the target cell is checked for solid objects.
    /// </summary>
    public class PhysicsPart : Part
    {
        public override string Name => "Physics";

        /// <summary>
        /// If true, this entity blocks movement into its cell.
        /// </summary>
        public bool Solid = false;

        /// <summary>
        /// Weight in pounds.
        /// </summary>
        public int Weight = 0;

        /// <summary>
        /// If true, this entity can be picked up.
        /// </summary>
        public bool Takeable = false;

        // Numeric throwing silhouette, independent of movement, mass and art.
        // -1 selects the conservative category fallback, including old saves.
        public float ThrowBase = 0f;
        public float ThrowHeight = -1f;
        public int ThrowIntercept = -1;

        /// <summary>
        /// Inventory display category (e.g. "Melee Weapons", "Armor", "Food").
        /// Matches Qud's Physics.Category field. Used for grouping in inventory UI.
        /// </summary>
        public string Category = "";

        /// <summary>
        /// Back-reference: which entity's inventory this item is in.
        /// Null if on the ground or equipped. Mirrors Qud's Physics.InInventory.
        /// </summary>
        public Entity InInventory = null;

        /// <summary>
        /// Back-reference: which entity this item is equipped on.
        /// Null if in inventory or on the ground. Mirrors Qud's Physics.Equipped.
        /// </summary>
        public Entity Equipped = null;

        public override void Initialize()
        {
            if (ParentEntity != null && ParentEntity.HasTag("Solid"))
                Solid = true;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "BeforeMove")
                return HandleBeforeMove(e);
            if (e.ID == "GetInventoryActions")
                return HandleGetInventoryActions(e);
            return true;
        }

        /// <summary>
        /// The universal "Take" row. <c>PhysicsPart</c> is on every physical
        /// object (the <c>PhysicalObject</c> base blueprint), so this is
        /// where a takeable item declares itself pick-uppable regardless of
        /// whether it also carries a <c>HandlingPart</c> — most loose items
        /// (Bone, GoldCoin, a dropped sword) do not.
        ///
        /// <para>Before this existed, the world-action menu offered NOTHING
        /// but Examine (+ Throw, if <c>HandlingPart.Throwable</c>) for a
        /// plain item — picking one up was reachable only by standing on it
        /// and pressing the dedicated pickup key (G / ,). The interact key
        /// ('c') can target an ADJACENT cell, which the dedicated key
        /// cannot, so without this row 'c' could show you a sword one tile
        /// away and offer no way to take it.</para>
        ///
        /// <para>Gated on <see cref="Takeable"/> and not already held —
        /// deliberately NOT on Strength. A row that vanishes when you are
        /// overburdened is confusing; <c>PickupCommand</c>'s own strength
        /// check already produces a clear failure message on attempt, which
        /// is how every other pickup path in this game already fails.</para>
        /// </summary>
        private bool HandleGetInventoryActions(GameEvent e)
        {
            if (Takeable && InInventory == null && Equipped == null)
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                // Priority 25 — below Open (30: a container you can open
                // outranks taking it), above Throw (15) and Examine (0):
                // taking is usually the point of interacting with a loose
                // item. Hotkey 'g' matches the standalone pickup key.
                if (ParentEntity?.BlueprintName == "WovenBasket" && e.GetParameter<Entity>("Actor")?.GetPart<InventoryPart>() is InventoryPart pack)
                {
                    var reason = CarriedStorage.BasketRefusal(pack, ParentEntity);
                    int pounds = InventoryPart.GetItemWeight(ParentEntity);
                    if (reason == null && !CarriedStorage.FitsCombinedLoad(pack, pounds))
                        reason = $"The loaded basket weighs {pounds} lb. Take some items out or make room in your pack.";
                    if (reason != null) actions?.AddDisabled("Take", "take basket", "basket-unavailable", reason, 'g', 25);
                    else actions?.AddActionWithHint("Take", $"take basket ({pounds} lb)", "Take",
                        "Carry the basket and everything inside it.", 'g', 25);
                }
                else actions?.AddAction("Take", "take", "Take", 'g', 25);
            }
            return true;
        }

        private bool HandleBeforeMove(GameEvent e)
        {
            var targetCell = e.GetParameter<Cell>("TargetCell");
            if (targetCell == null) return true;
            var zone = targetCell.ParentZone;
            if (zone == null) return CheckCellBeforeMove(e, targetCell);
            var cells = zone.GetOccupiedCells(ParentEntity, targetCell.X, targetCell.Y, targetCell.Level);
            if (cells.Count == 0) { e.SetParameter("Blocked", true); return false; }
            foreach (var cell in cells)
            {
                if (cell == null) { e.SetParameter("Blocked", true); return false; }
                if (!CheckCellBeforeMove(e, cell)) return false;
            }
            return true;
        }

        // Pointing and attacking must agree on the body in reach. Choosing a
        // visible contact never decides whether the player may attack it.
        internal Entity VisibleMeleeContact(Zone zone, Cell cell)
        {
            if (zone == null || cell?.IsVisible != true || !cell.Explored || cell.ParentZone != zone
                || ParentEntity == null || ParentEntity.SpatialZone != zone) return null;
            var blocker = FirstBlocker(cell, out bool authored);
            if (blocker != null)
                return !authored && IsVisibleMeleeContact(blocker, zone, cell) ? blocker : null;

            // A creature can be in reach even if it doesn't block movement.
            foreach (var other in cell.Occupants)
                if (IsVisibleMeleeContact(other, zone, cell)) return other;
            return null;
        }

        internal bool IsVisibleMeleeContact(Entity other, Zone zone, Cell cell)
        {
            return other != null && other != ParentEntity && other.HasTag("Creature")
                && other.GetPart<LockPart>()?.IsLocked != true
                && WorldResourceActions.DisclosedGroundOccupant(other, zone, cell)
                && other.GetStatValue("Hitpoints", 0) > 0 && !CombatSystem.IsDeathHandled(other)
                && SpatialQuery.Distance(zone, ParentEntity, other) == 1;
        }

        // Same physical contact for walking and a stationary response.
        // Inspection alone must never open or unlock the obstruction.
        internal Entity FirstBlocker(Cell targetCell, out bool authored)
        {
            var owner = MorrowfastSceneRuntime.BlockingOwner(targetCell, ParentEntity);
            authored = owner != null;
            if (authored) return owner;

            for (int i = 0; i < targetCell.Occupants.Count; i++)
            {
                var other = targetCell.Occupants[i];
                if (other == ParentEntity) continue;

                var otherPhysics = other.GetPart<PhysicsPart>();
                bool isSolid = (otherPhysics != null && otherPhysics.Solid)
                               || other.HasTag("Solid")
                               || other.GetPart<DoorPart>()?.IsClosed == true
                               || other.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true;
                if (isSolid) return other;
            }
            return null;
        }

        private bool CheckCellBeforeMove(GameEvent e, Cell targetCell)
        {
            var other = FirstBlocker(targetCell, out bool authored);
            if (!authored && e.GetParameter<Zone.CargoStep>("CargoStep")?.Vacates(ParentEntity, targetCell, other) == true)
                return !targetCell.BlocksMovement(other);
            if (other == null) return true;

            // An unlock uses the turn and leaves movement for the next step.
            if (!authored && other.GetPart<LockPart>() is LockPart lockPart && lockPart.IsLocked)
            {
                var otherPhysics = other.GetPart<PhysicsPart>();
                var attempt = GameEvent.New("AttemptUnlock");
                attempt.SetParameter("Actor", (object)e.GetParameter<Entity>("Actor"));
                other.FireEventAndRelease(attempt);
                if (!lockPart.IsLocked)
                {
                    if (otherPhysics != null) otherPhysics.Solid = false;
                    e.SetParameter("ActionPerformed", true);
                    ZoneRenderHooks.MarkFullDirty("Door.Unlocked");
                }
            }
            e.SetParameter("Blocked", true);
            e.SetParameter("BlockedBy", (object)other);
            return false;
        }
    }
}
