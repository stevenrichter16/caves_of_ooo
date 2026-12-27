using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A lock on a door, chest, or other openable furniture.
    ///
    /// LK.2 (data shape) — fields only. The bump-to-unlock event handler
    /// lands in LK.3 (Docs/LOCK-AND-KEY.md). Tests in LK.2 pin the
    /// default-constructed shape so future commits don't silently
    /// regress field defaults.
    ///
    /// <para>Contract:
    ///   • <see cref="KeyId"/> identifies which key opens this lock.
    ///     Empty string = no requirement (locked-as-decoration; bump
    ///     unlocks it without consulting inventory).
    ///   • <see cref="IsLocked"/> tracks runtime state. Starts true on
    ///     freshly-built furniture; flips to false once unlocked. The
    ///     PhysicsPart bump hook (LK.3) reads this to decide whether
    ///     to fire AttemptUnlock or pass-through.
    /// </para>
    ///
    /// <para>v1 keys are reusable (master-key model — using a key
    /// doesn't consume it). If single-use is wanted later, add a
    /// <c>Consumable</c> flag on <see cref="KeyPart"/> and have the
    /// LK.3 hook strip it from inventory after a successful unlock.
    /// Documented in Docs/LOCK-AND-KEY.md self-review.</para>
    /// </summary>
    public sealed class LockPart : Part
    {
        public override string Name => "Lock";

        /// <summary>
        /// Identifier of the matching <see cref="KeyPart.KeyId"/>.
        /// Empty string = no requirement (any unlock attempt succeeds).
        /// </summary>
        public string KeyId = "";

        /// <summary>
        /// Runtime state. True = locked, refuses move-through unless
        /// AttemptUnlock event finds a matching key in the actor's
        /// inventory. False = unlocked, no further interaction needed.
        /// </summary>
        public bool IsLocked = true;

        /// <summary>
        /// LK.3: handle AttemptUnlock fired by <c>PhysicsPart</c>'s
        /// bump check when the actor walks into a locked entity.
        ///
        /// Reads from event:
        ///   • <c>"Actor"</c> (Entity) — who's bumping. May be null
        ///     defensively; we pass through without unlocking.
        ///
        /// Writes to event:
        ///   • <c>"Unlocked"</c> (bool) — whether this attempt succeeded.
        ///   • <c>"KeyUsed"</c> (Entity) — which inventory item matched
        ///     (only set on success). Caller can read this to support
        ///     consume-on-use keys later.
        ///
        /// Always returns <c>true</c> from HandleEvent — vetoing the
        /// bump itself is the caller's job (PhysicsPart). LockPart
        /// only mutates its <see cref="IsLocked"/> state and reports
        /// the outcome.
        /// </summary>
        public override bool HandleEvent(GameEvent e)
        {
            // LK follow-on: surface an "[u]nlock" entry in the look-popup
            // menu when this entity is currently locked. Mirrors the
            // ContainerPart.GetInventoryActions pattern (Items/ContainerPart.cs:98-109).
            // The actual key-check happens at execution time in the
            // InventoryAction handler — entry is visible whenever locked
            // so the player gets feedback ("the X is locked.") even if
            // they don't have the key yet.
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                bool addedUnlock = false;
                if (IsLocked && actions != null)
                {
                    actions.AddAction("Unlock", "unlock", "Unlock", 'u', 10);
                    addedUnlock = true;
                }
                // Diag observability hook: tells us whether GetInventoryActions
                // is reaching this entity's LockPart at runtime, and whether the
                // Unlock entry was actually added to the action list. If you're
                // looking at a "locked thing" in-game and don't see Unlock in
                // the popup, query diag for furniture/GetInventoryActions to
                // narrow whether the handler fired (issue is downstream UI) or
                // didn't fire (issue is part wiring / target resolution).
                if (Diag.IsChannelEnabled("furniture"))
                {
                    Diag.Record(
                        category: "furniture", kind: "GetInventoryActions",
                        target: ParentEntity,
                        payload: new
                        {
                            isLocked = IsLocked,
                            keyId = KeyId,
                            addedUnlock,
                            blueprint = ParentEntity != null ? ParentEntity.BlueprintName : null
                        });
                }
                return true;
            }

            // LK follow-on: handle the Unlock command fired when the
            // player picks the entry from the look popup. Re-uses the
            // existing AttemptUnlock event so bump-unlock and menu-unlock
            // share one code path. Single source of truth.
            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (command != "Unlock") return true;

                var menuActor = e.GetParameter<Entity>("Actor");
                var ordinaryDoor=ParentEntity?.GetPart<DoorPart>();
                if(ordinaryDoor!=null&&(!IsLocked||!ordinaryDoor.CanUnlock(menuActor,e.GetParameter<Zone>("Zone"))))
                {ordinaryDoor.RejectUnlock(menuActor);return true;}
                var attempt = GameEvent.New("AttemptUnlock");
                attempt.SetParameter("Actor", (object)menuActor);
                ParentEntity.FireEventAndRelease(attempt);

                // On successful unlock the parent's Solid flag (if any)
                // drops so the actor can walk through next turn —
                // matches the bump-unlock path in PhysicsPart.HandleBeforeMove.
                if (!IsLocked && ParentEntity != null)
                {
                    var physics = ParentEntity.GetPart<PhysicsPart>();
                    if (physics != null) physics.Solid = false;
                }

                e.Handled = true;
                return false;
            }

            if (e.ID != "AttemptUnlock") return true;

            var actor = e.GetParameter<Entity>("Actor");
            var door=ParentEntity?.GetPart<DoorPart>();
            if(door!=null&&!door.CanUnlock(actor,e.GetParameter<Zone>("Zone")??ParentEntity.SpatialZone))
            {e.SetParameter("Unlocked",false);door.RejectUnlock(actor);return true;}
            // A latch can change its owner's displayed name as soon as it opens.
            string thing = ParentEntity?.GetDisplayName() ?? "lock";
            bool wasLocked=IsLocked;
            bool succeeded;
            Entity keyUsed = null;

            if (!IsLocked)
            {
                // Already unlocked — pass-through, no state change.
                succeeded = true;
            }
            else if (string.IsNullOrEmpty(KeyId))
            {
                // Decoration lock — bump auto-opens.
                IsLocked = false;
                succeeded = true;
            }
            else if (actor == null)
            {
                // Can't introspect inventory — refuse without panic.
                succeeded = false;
            }
            else
            {
                var zone = e.GetParameter<Zone>("Zone") ?? ParentEntity?.SpatialZone ?? actor.SpatialZone;
                keyUsed = KeyPart.FindAccessible(actor, KeyId, zone);
                succeeded = keyUsed != null;
                if (succeeded) IsLocked = false;
            }

            if (wasLocked && !IsLocked) RefreshAfterUnlock();
            // Surface results on the event + log line + diag record.
            e.SetParameter("Unlocked", succeeded);
            if (keyUsed != null) e.SetParameter("KeyUsed", (object)keyUsed);

            // Wandering residents also bump locked furniture. A private attempt
            // must not look like a refusal of the player's simultaneous action.
            bool player = actor?.HasTag("Player") == true;
            bool witnessed = player || actor?.SpatialZone != null && actor.SpatialZone == ParentEntity?.SpatialZone
                && MessageLog.CanObserve(actor) && MessageLog.CanObserve(ParentEntity);
            if (witnessed && succeeded && keyUsed != null)
                MessageLog.Add(player ? $"You unlock the {thing}." : $"{actor.GetDisplayName()} unlocks the {thing}.");
            else if (witnessed && !succeeded)
                MessageLog.Add(player ? $"The {thing} is locked." : $"{actor.GetDisplayName()} tries the locked {thing}.");

            // LK.4 diag hook: every unlock attempt is recorded so AI
            // debugging can answer "did the player try to unlock X?"
            // and "did the matching key actually fire?". Channel default-
            // on per Diag.DefaultOnCategories.
            if (Diag.IsChannelEnabled("furniture"))
            {
                Diag.Record(
                    category: "furniture",
                    kind: "UnlockAttempted",
                    actor: actor,
                    target: ParentEntity,
                    payload: new
                    {
                        keyId = KeyId,
                        succeeded,
                        keyEntityId = keyUsed?.ID
                    });
            }

            return true;
        }

        // Doors can change sight lines. A newly opened container changes
        // only its own visible latch, regardless of who opened it.
        internal void RefreshAfterUnlock()
        {
            var owner = ParentEntity;
            if (owner?.GetPart<DoorPart>() is DoorPart door) door.RefreshAfterLockChange();
            else if (owner?.HasPart<ContainerPart>() == true)
                ZoneRenderHooks.MarkCellDirty(owner.SpatialZone?.GetEntityCell(owner), "Container unlocked");
        }
    }
}
