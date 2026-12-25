using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Container for world objects (chests, boxes, corpses).
    /// Mirrors Qud's Container part: stores items that can be looted or stored into.
    /// Containers are interactable world objects — the player opens them from adjacent cells.
    /// Declares "Open"/"Loot" inventory action when interacted with.
    /// </summary>
    public class ContainerPart : Part, IInventoryActionReceiptOwner, IDescribeQuickWorldState, IMenuStatus
    {
        public override string Name => "Container";

        // Set by the village builder. Never infer a public fixture from
        // someone's stored belongings, a translated name or an old save.
        public const string VillageBookChestTag = "VillageBookChest";

        /// <summary>Items stored in this container.</summary>
        public List<Entity> Contents = new List<Entity>();

        /// <summary>Display preposition ("in", "on"). "Items in the chest."</summary>
        public string Preposition = "in";

        /// <summary>If true, container is locked and must be unlocked to open.</summary>
        public bool Locked = false;

        /// <summary>Live access authority. A legacy lock, key lock or structural
        /// fault can each deny access; clearing one never clears the others.
        /// Computed from current state so stale menus cannot bypass a relock.
        /// Generation may still stock a locked container through AddItem.</summary>
        public bool IsLocked => Locked || ParentEntity?.GetPart<LockPart>()?.IsLocked == true || NeedsRepair;

        public bool NeedsRepair => RepairablePart.BlocksFunction(ParentEntity);
        internal RepairablePart AccessRepair => ParentEntity?.GetPart<RepairablePart>() is { PortableEquipment: false } repair ? repair : null;
        internal const string RepairAccessMessage = "It needs repair before you can get at the contents.";

        internal string RepairAccessFailure(Entity actor, Zone zone)
        {
            if (AccessRepair == null) return null;
            if (!PreparationActions.CurrentActor(actor, zone) || !WorldResourceActions.Nearby(actor, ParentEntity, zone)
                || WorldLocationContext.For(zone) is OverworldZoneManager manager && manager.ActiveZone != zone
                || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true)
                return "Stand beside the container to reach its contents.";
            return NeedsRepair ? RepairAccessMessage : null;
        }

        internal bool RepairTransferCurrent(Entity actor, Zone zone, RepairablePart repair, List<Entity> contents)
            => ParentEntity?.GetPart<ContainerPart>() == this && AccessRepair == repair && Contents == contents
                && !IsLocked && RepairAccessFailure(actor, zone) == null;

        public bool AllowsCleanAccess => !NeedsRepair && !LocalPorterReservationPart.Blocks(ParentEntity)
            && (ParentEntity?.GetPart<ContainedLiquidSourcePart>()?.AllowsCleanAccess ?? true);

        internal bool OffersStorageView => ParentEntity != null && !ParentEntity.HasTag("Corpse")
            && !ParentEntity.HasPart<ContainedLiquidSourcePart>();

        // Personal history belongs to the traveler, not to the basket's stack identity.
        // Never consult live contents in a reader. Someone else may have come by since.
        private string EmptyVisitKey => "Storage.LastEmpty." + ParentEntity.ID;

        internal void ObserveStorage(Entity actor, Zone zone, Cell cell)
        {
            if (actor?.HasTag("Player") != true || !OffersStorageView || Contents == null
                || !CargoPermitPart.Allows(ParentEntity, actor, CargoUse.Open)
                || IsLocked || !AllowsCleanAccess || !InStorageReach(actor, zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)) return;
            RememberVisit(actor);
        }

        internal void ObserveCarriedStorage(Entity actor)
        {
            if (actor?.HasTag("Player") == true && CarriedStorage.TryBrowse(actor, ParentEntity, out var current)
                && current == this) RememberVisit(actor);
        }

        private void RememberVisit(Entity actor)
        {
            if (Contents.Count == 0) actor.Properties[EmptyVisitKey] = "";
            else actor.Properties.Remove(EmptyVisitKey);
        }

        internal void ForgetEmptyVisit(Entity actor)
        {
            if (actor?.HasTag("Player") == true && !string.IsNullOrEmpty(ParentEntity?.ID))
                actor.Properties.Remove(EmptyVisitKey);
        }

        ReaderScope IDescribeState.Scope => ReaderScope.Both;
        int IDescribeState.Order => 10;
        public string DescribeState(DescribeContext context)
        {
            if (context?.Viewer == null || context.Owner != ParentEntity || !OffersStorageView
                || !CargoPermitPart.Allows(ParentEntity, context.Viewer, CargoUse.Open)
                || ParentEntity.GetPart<ContainerPart>() != this
                || !WorldResourceActions.Ground(context.Viewer, context.Zone)
                || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, context.Zone, context.Cell))
                return null;
            if (!context.Viewer.Properties.ContainsKey(EmptyVisitKey)) return null;
            // Older files retained the prior visit after the player witnessed filing.
            // Use that viewer's decision, never the hidden contents of the drawer.
            if (ParentEntity.ID == StillleafSaltVault.CabinetId && StillleafFilePart.IsSealedFile(ParentEntity)
                && context.Viewer.GetIntProperty(StillleafCustody.Outcome) == StillleafCustody.OutcomeFiled)
                return null;
            return "Empty when you last checked.";
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (DescribeState(context) is string report) lines.Add(report);
        }

        internal bool InStorageReach(Entity actor, Zone zone, Cell openedAt) => openedAt != null
            && ParentEntity?.GetPart<ContainerPart>() == this && zone?.GetEntityCell(ParentEntity) == openedAt
            && CarriedStorage.ActorCurrent(actor, zone) && WorldResourceActions.Ground(ParentEntity, zone)
            && DestructionSystem.IsWithinStrikeReach(actor, ParentEntity, zone);

        // Only the pack shortcut needs to discover the destination. Opening a
        // container has its own discovery path. Both require the same physical reach.
        internal bool OffersAdjacentDeposit(Entity actor, Zone zone, Cell cell)
            => OffersStorageView && !IsLocked && AllowsCleanAccess && Contents != null
                && !ParentEntity.HasTag("Creature") && !ParentEntity.HasPart<BrainPart>()
                && !ParentEntity.HasPart<DeliveryStoragePart>() && !ParentEntity.HasPart<PublicCargoStoragePart>()
                && !PackableFixturePart.IsInertKit(ParentEntity) && !HeldFixtureActions.IsPlayerHeld(ParentEntity)
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)
                && InStorageReach(actor, zone, cell) && RepairAccessFailure(actor, zone) == null;

        /// <summary>Max items allowed. -1 = unlimited.</summary>
        public int MaxItems = -1;
        public bool OwnsInventoryReceipt(string command)=>ParentEntity?.GetPart<ContainerPart>()==this
            && (CampBoxWork.IsCommand(command) || VesselTorchRefueling.IsStoredCommand(command) && ParentEntity.BlueprintName=="CampBox");

        /// <summary>
        /// Add an item to this container. Returns false if full.
        /// </summary>
        public bool AddItem(Entity item) => AddItem(item, null);

        internal bool AddItem(Entity item, Entity actor)
        {
            if (item == null) return false;

            if (!CargoCapacityRules.Admits(this, item, actor, true)) return false;
            var itemStacker = item.GetPart<StackerPart>();
            if (itemStacker != null)
            {
                // When full, only allow adding a stack if it can fully merge into
                // existing stacks without creating a new entry.
                if (MaxItems >= 0 && Contents.Count >= MaxItems)
                {
                    int remaining = itemStacker.StackCount;
                    for (int i = 0; i < Contents.Count && remaining > 0; i++)
                    {
                        var existingStacker = Contents[i].GetPart<StackerPart>();
                        if (existingStacker == null || !existingStacker.CanStackWith(item))
                            continue;

                        int canAccept = existingStacker.MaxStack - existingStacker.StackCount;
                        if (canAccept > 0)
                            remaining -= canAccept;
                    }

                    if (remaining > 0)
                        return false;
                }

                // Merge into existing stacks first.
                for (int i = 0; i < Contents.Count; i++)
                {
                    var existingStacker = Contents[i].GetPart<StackerPart>();
                    if (existingStacker == null || !existingStacker.CanStackWith(item))
                        continue;

                    existingStacker.MergeAdmitted(item, this);
                    if (itemStacker.StackCount <= 0)
                        return true;
                }
            }

            return InsertAdmitted(item);
        }

        internal bool AddExactItem(Entity item) => item != null && CargoCapacityRules.Admits(this, item, null, false)
            && InsertAdmitted(item);

        internal bool AddReservedLot(CommercialOrderPart order)
        {
            var item = order.Cargo;
            return order.ExternalBox == ParentEntity && ParentEntity.GetPart<ContainerPart>() == this
                && order.Phase == CommercialPhase.Reserved && item.GetPart<CommercialLotPart>()?.OrderID == order.OrderID
                && item.GetPart<PhysicsPart>() is { InInventory: null, Equipped: null } && item.SpatialZone == null
                && CargoAssignmentPart.Ready(order, true)
                && CargoCapacityRules.Measure(ParentEntity, order.Worker, item, false).Fits && InsertAdmitted(item);
        }

        bool InsertAdmitted(Entity item)
        {
            if (item == null || (MaxItems >= 0 && Contents.Count >= MaxItems)) return false;

            Contents.Add(item);
            if (Contents.Count==1 || ParentEntity?.BlueprintName=="AlchemyShelf" ||
                item.BlueprintName=="SalvagedTimber" && ParentEntity?.GetIntProperty(Zone.WheelBin)==1) RefreshContainerArt();
            var physics = item.GetPart<PhysicsPart>();
            if (physics != null)
            {
                physics.InInventory = ParentEntity;
                physics.Equipped = null;
            }
            return true;
        }

        /// <summary>
        /// Remove an item from this container.
        /// </summary>
        public bool RemoveItem(Entity item)
        {
            if (item == null || item.HasPart<CommercialLotPart>()) return false;
            if (!Contents.Remove(item)) return false;
            if (Contents.Count==0 || ParentEntity?.BlueprintName=="AlchemyShelf" ||
                item.BlueprintName=="SalvagedTimber" && ParentEntity?.GetIntProperty(Zone.WheelBin)==1) RefreshContainerArt();

            var physics = item.GetPart<PhysicsPart>();
            if (physics != null)
                physics.InInventory = null;
            return true;
        }

        private void RefreshContainerArt()
        {
            var owner=ParentEntity;
            if(owner?.SpatialZone is not Zone zone || zone.LevelOf(owner)!=WalkLevel.Upper) return;
            if((zone.HasLarkspur || zone.HasStoneYard) && owner.BlueprintName is "AlchemyShelf" or "WoodenBarrel")
                ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner),"Larkspur stock");
            else if(zone.HasBellflower && owner.BlueprintName=="TokenDish")
                ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner),"Token dish fill");
            else if((zone.HasHeadgate || zone.HasMeadowBank || zone.HasFallowBank || zone.HasWillowbank) && owner.BlueprintName=="Sack")
                ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner),"Sack fill");
            else if(zone.HasWillowbank && owner.BlueprintName=="StrongBox")
                ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner),"Strongbox fill");
            else if((zone.HasBridleway || zone.HasRillway || zone.HasPeatRim) && owner.BlueprintName=="WovenBasket")
                ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(owner),"Basket fill");
        }

        // A delivery parcel must be on the ground for either transfer. Hand
        // storage (satchels, baskets) has its own carried inventory view.
        private const string SetDownParcel = "Drop the box, then interact underfoot to pack or unpack it.";
        private bool CarriedParcel => ParentEntity?.HasPart<DeliveryStoragePart>() == true
            && ParentEntity.GetPart<PhysicsPart>()?.InInventory != null;

        public override bool HandleEvent(GameEvent e)
        {
            if(!CampBoxWork.Handle(ParentEntity,e))return false;
            if(!VesselTorchRefueling.HandleStored(ParentEntity,e))return false;
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (actions != null && CargoPermitPart.Allows(ParentEntity, e.GetParameter<Entity>("Actor"), CargoUse.Open))
                {
                    if (NeedsRepair)
                        actions.AddDisabled("Open", "open", "container-needs-repair", RepairAccessMessage, 'o', 30);
                    else if (IsLocked)
                    {
                        // The key-based lock contributes its own Unlock action.
                        if (ParentEntity?.GetPart<LockPart>()?.IsLocked != true && ParentEntity?.HasPart<GuestLockerPart>() != true)
                        {
                            if (StillleafFilePart.IsSealedFile(ParentEntity))
                                actions.AddDisabled("Unlock", "unlock", "stillleaf-sealed", "The Indexer's salt seal holds the drawer shut.", 'u', 10);
                            else
                                actions.AddAction("Unlock", "unlock", "Unlock", 'u', 10);
                        }
                    }
                    else if (OffersStorageView && LocalPorterReservationPart.Blocks(ParentEntity))
                    {
                        var zone = ParentEntity.SpatialZone;
                        if (WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, zone?.GetEntityCell(ParentEntity)))
                            actions.AddDisabled("Open", "open", "pickup-reserved",
                                "This container is reserved for a delivery. Its contents stay here until pickup or cancellation.", 'o', 30);
                    }
                    else if (CarriedParcel && WorldResourceActions.Carried(e.GetParameter<Entity>("Actor"), ParentEntity))
                        actions.AddDisabled("Open", "open", "parcel-needs-ground", SetDownParcel, 'o', 30);
                    else if (AllowsCleanAccess && !CarriedParcel)
                    {
                        if (OffersStorageView)
                            actions.AddActionWithHint("Open", "open", "OpenContainer", "View the contents or store items from your pack.", 'o', 30);
                        else
                            actions.AddAction("Open", "open", "OpenContainer", 'o', 30);
                    }
                }
                return true;
            }

            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (command == "OpenContainer")
                {
                    var actor = e.GetParameter<Entity>("Actor");
                    if (actor == null || !CargoPermitPart.Allows(ParentEntity, actor, CargoUse.Open)) return true;

                    if (RepairAccessFailure(actor, e.GetParameter<Zone>("Zone") ?? actor.SpatialZone) is string failure)
                    {
                        MessageLog.Add(failure);
                        return true;
                    }
                    if (!AllowsCleanAccess) return true;
                    if (IsLocked)
                    {
                        MessageLog.Add($"{WorldInteractionSystem.DefiniteName(ParentEntity.GetDisplayName(), sentenceStart: true)} is locked.");
                        e.Handled = true;
                        return false;
                    }

                    if (CarriedParcel)
                    {
                        if (WorldResourceActions.Carried(actor, ParentEntity)) MessageLog.Add(SetDownParcel);
                        return true;
                    }

                    // Fire OpenContainer event for extensibility
                    var openEvent = GameEvent.New("OpenContainer");
                    openEvent.SetParameter("Actor", (object)actor);
                    openEvent.SetParameter("Container", (object)ParentEntity);
                    actor.FireEventAndRelease(openEvent);

                    if (Contents.Count == 0)
                    {
                        MessageLog.Add($"{WorldInteractionSystem.DefiniteName(ParentEntity.GetDisplayName(), sentenceStart: true)} is empty.");
                    }
                    else
                    {
                        string containerName = WorldInteractionSystem.DefiniteName(ParentEntity.GetDisplayName());
                        // Entries consume slots. A stack in one slot can hold
                        // many items. Do not look inside any nested container.
                        long count = 0;
                        foreach (var item in Contents) count += item?.GetPart<StackerPart>()?.StackCount ?? 1;
                        MessageLog.Add($"You open {containerName}. It contains {count} {(count == 1 ? "item" : "items")}.");
                    }

                    e.Handled = true;
                    return false;
                }
            }

            return true;
        }
    }
}
