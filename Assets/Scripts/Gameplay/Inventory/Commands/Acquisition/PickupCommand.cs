namespace CavesOfOoo.Core.Inventory.Commands
{
    public sealed class PickupCommand : IInventoryCommand, IInventoryAudioItem
    {
        private readonly Entity _item;
        public Entity AudioItem => _item;
        private readonly bool _autoEquip = true;
        private readonly bool _retainIdentity;
        private readonly int _expectedQuantity;
        private readonly Entity _retrievalRecipient;
        private readonly bool _requireAlliedRecipient;
        private readonly bool _selfRecovery;
        private readonly Cell _offeredPileCell;
        private System.Func<bool> _claimCurrent;
        private bool Reserved(InventoryContext context) => LocalPorterReservationPart.Blocks(_item)
            && !(CommercialLotPart.Movable(_item) && WorldResourceActions.Nearby(context.Actor, _item, context.Zone));

        internal static PickupCommand ForMarkedLot(Entity item, System.Func<bool> current) =>
            new PickupCommand(item, false) { _claimCurrent = current };

        // Menu pickups belong to one disclosed pile, even across world callbacks.
        // Programmatic transfers and retrieval have their own source rules.
        internal PickupCommand(Entity item, Cell offeredPileCell) : this(item)
        {
            _offeredPileCell = offeredPileCell;
        }

        internal static PickupCommand ForSelfRecovery(Entity item) =>
            new PickupCommand(item, 1, null, false, true);

        internal static PickupCommand ForRetrieval(Entity item, int expectedQuantity, Entity recipient, bool requireAlliedRecipient) =>
            new PickupCommand(item, expectedQuantity, recipient, requireAlliedRecipient);

        private PickupCommand(Entity item, int expectedQuantity, Entity recipient, bool requireAlliedRecipient, bool selfRecovery = false)
        {
            _item = item;
            _retainIdentity = true;
            _expectedQuantity = expectedQuantity;
            _retrievalRecipient = recipient;
            _requireAlliedRecipient = requireAlliedRecipient;
            _selfRecovery = selfRecovery;
        }

        public string Name => "Pickup";

        public PickupCommand(Entity item) : this(item, autoEquip: true) { }

        /// <summary>Ordinary pickup defaults to auto-equip. Recovery AI can reserve
        /// equipping for its next action without bypassing the transfer transaction.</summary>
        public PickupCommand(Entity item, bool autoEquip)
        {
            _item = item;
            _autoEquip = autoEquip;
        }

        public InventoryValidationResult Validate(InventoryContext context)
        {
            if (context == null || context.Actor == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidActor,
                    "Pickup requires a valid actor.");
            }

            if (context.Zone == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidZone,
                    "Pickup requires a valid zone.");
            }

            if (context.Inventory == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.MissingInventoryPart,
                    "Actor is missing InventoryPart.");
            }

            if (_item == null)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.InvalidItem,
                    "Pickup requires a valid item.");
            }

            if (context.Zone.UpperLayout!=null && context.Zone.GetEntityCell(_item) is Cell anchor
                && context.Zone.LevelOf(context.Actor)!=anchor.Level)
                return InventoryValidationResult.Invalid(InventoryValidationErrorCode.BlockedByRule, "That item is on another floor.");
            if (Reserved(context))
                return InventoryValidationResult.Invalid(InventoryValidationErrorCode.BlockedByRule, "That box is reserved for a delivery.");
            var physics = _item.GetPart<PhysicsPart>();
            if (physics == null || !physics.Takeable)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.NotTakeable,
                    "Item is not takeable.");
            }

            var handling = _item.GetPart<HandlingPart>();
            if (handling != null && !handling.Carryable)
            {
                return InventoryValidationResult.Invalid(
                    InventoryValidationErrorCode.NotCarryable,
                    $"{_item.GetDisplayName()} cannot be carried.");
            }

            if (_item.BlueprintName == "WovenBasket" && CarriedStorage.BasketRefusal(context.Inventory, _item) is string reason)
                return InventoryValidationResult.Invalid(InventoryValidationErrorCode.BlockedByRule, reason);
            if (CarriedStorage.UsesCarriedContents(_item))
            {
                if (!CarriedStorage.CanAcceptNewLoad(context.Inventory, _item))
                    return InventoryValidationResult.Invalid(InventoryValidationErrorCode.BlockedByRule,
                        "The storage and its contents would put you over your carry limit.");
            }
            else
            {
                int requiredStrength = HandlingService.GetLiftStrengthRequirement(_item);
                int strength = context.Actor.GetStatValue("Strength", 0);
                if (strength < requiredStrength)
                    return InventoryValidationResult.Invalid(InventoryValidationErrorCode.InsufficientStrength,
                        $"You can't carry {_item.GetDisplayName()}: it requires Strength {requiredStrength}.");
            }

            return InventoryValidationResult.Valid();
        }

        public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
        {
            var actor = context.Actor;
            var zone = context.Zone;
            var inventory = context.Inventory;

            if (!transaction.TryClaim(_item, actor, Name))
                return Refuse(context, "transfer_in_progress", "Item transfer is already in progress.");
            if (!IsGroundSource(context) || (_retainIdentity && !RetrievalSourceCurrent(context)))
                return Refuse(context, "invalid_ground_source", "That item is no longer on this ground.");
            if ((_item.GetPart<StackerPart>()?.StackCount ?? 1) <= 0)
                return Refuse(context, "empty_stack", "There is no positive unit to pick up.");

            bool storageVessel = CarriedStorage.UsesCarriedContents(_item);
            var actorCell = storageVessel ? zone.GetEntityCell(actor) : null;
            var basketCell = _item.BlueprintName == "WovenBasket" ? zone.GetEntityCell(_item) : null;
            bool disclosed = basketCell != null && WorldResourceActions.DisclosedGroundOccupant(_item, zone, basketCell);
            if (basketCell != null && !CarriedStorage.GuardBasketPickup(transaction, actor, _item, zone))
                return Refuse(context, "basket_changed", "That basket or its contents are no longer available here.");
            if (storageVessel && (!HandlingService.IsCarryable(_item) || !CarriedStorage.CanAcceptNewLoad(inventory, _item)))
                return Refuse(context, "weight_limit", "The storage and its contents no longer fit in your pack.");
            if (!storageVessel && !HandlingService.CanLift(actor, _item, out string liftFailure))
            {
                if (actor.HasTag("Player")) MessageLog.Add(liftFailure);
                return InventoryCommandResult.Fail(
                    InventoryCommandErrorCode.ExecutionFailed,
                    liftFailure);
            }

            // Fire BeforePickup on actor.
            if (!Notify("BeforePickup", actor, actor, _item))
            {
                return Refuse(context, "actor_veto", "Pickup was cancelled.");
            }

            // Fire BeforeBeingPickedUp on item.
            if (!Notify("BeforeBeingPickedUp", _item, actor, _item))
            {
                return Refuse(context, "item_veto", "Item pickup was cancelled.");
            }

            // Veto hooks can move/remove the source or change its quantity.
            if (Reserved(context) || !IsGroundSource(context) || (_retainIdentity && !RetrievalSourceCurrent(context)))
                return Refuse(context, "source_changed", "That item is no longer on this ground.");
            if (basketCell != null && (zone.GetEntityCell(_item) != basketCell || !WorldResourceActions.Nearby(actor, _item, zone)
                || disclosed && !WorldResourceActions.DisclosedGroundOccupant(_item, zone, basketCell)))
                return Refuse(context, "basket_moved", "The basket is no longer within reach here.");
            if ((storageVessel || CarriedStorage.UsesCarriedContents(_item))
                && (!WorldResourceActions.ActorCurrent(actor, zone) || actor.GetPart<InventoryPart>() != inventory
                    || storageVessel && zone.GetEntityCell(actor) != actorCell
                    || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                    || !WorldResourceActions.Ground(_item, zone)
                    || _item.GetPart<PhysicsPart>()?.Takeable != true || !HandlingService.IsCarryable(_item)
                    || !CarriedStorage.CanAcceptNewLoad(inventory, _item)))
                return Refuse(context, "weight_limit", "The storage and its contents no longer fit in your pack.");
            var stacker = _item.GetPart<StackerPart>();
            int quantity = stacker?.StackCount ?? 1;
            if (quantity <= 0) return Refuse(context, "empty_stack", "There is no positive unit to pick up.");
            bool marked = CommercialLotPart.Movable(_item);
            // A hoarder brings shiny objects home. Keep the actual coin available
            // for recovery just like the rest of the cache.
            bool gold = !_retainIdentity && !marked && _item.BlueprintName == "GoldCoin"
                && (actor.HasTag("Player") || actor.GetPart<AIHoarderPart>() is not { } hoarder
                    || string.IsNullOrEmpty(hoarder.TargetTag) || !_item.HasTag(hoarder.TargetTag));
            long credit = gold ? (long)quantity * TakeFromContainerCommand.DramsPerCoin : 0;
            int purse = TradeSystem.GetDrams(actor);
            if (gold && (long)purse + credit > int.MaxValue)
                return Refuse(context, "currency_overflow", "You cannot carry that much currency.");
            string itemName = _item.GetDisplayName();
            var originalCell = zone.GetEntityCell(_item);
            var gathering = LocalGatheringClaims.CaptureTake(actor, _item, zone);
            var progress = ConnectedSpreadProgress.CaptureTransfer(actor, _item, zone);
            if (!zone.RemoveEntity(_item))
                return Refuse(context, "removal_refused", "The item could not be removed from the ground.");
            // A callback can perform an independent move. Never reclaim that basket
            // from another holder or cell while rolling back our own transfer.
            bool MovedElsewhere() => (basketCell != null || marked) && (_item.SpatialZone != null
                || _item.GetPart<PhysicsPart>()?.InInventory is Entity owner && owner != actor
                || _item.GetPart<PhysicsPart>()?.Equipped != null);
            // A detached item has no floor. Use its actual source even when
            // the same coordinates also have a road or a solid foundation.
            transaction.Do(apply: null, undo: () =>
            {
                if (!MovedElsewhere())
                    zone.AddEntity(_item, originalCell.X, originalCell.Y, originalCell.Level);
            });

            if (gold)
            {
                // Spend the source before success hooks. Currency is only available
                // when the transaction commits, so independent work cannot spend
                // provisional gold or lose its own payment during outer rollback.
                transaction.Do(
                    apply: () => { if (stacker != null) stacker.StackCount = 0; },
                    undo: () => { if (stacker != null) stacker.StackCount = quantity; });
                transaction.DeferCurrencyCredit(actor, (int)credit);
            }
            else
            {
                var destination = InventoryTransferSnapshot.Capture(inventory, _item);
                transaction.Do(apply: null, undo: () =>
                {
                    if (MovedElsewhere()) destination.RestoreExcept(new System.Collections.Generic.HashSet<Entity> { _item });
                    else destination.Restore();
                });
                if (!destination.Apply(() => _retainIdentity || marked
                    ? inventory.AddRetrievedObject(_item) : inventory.AddObject(_item)))
                {
                    if (actor.HasTag("Player")) MessageLog.Add($"You can't carry {itemName}: too heavy!");
                    return Refuse(context, "weight_limit", "Weight limit exceeded.");
                }
                if (!destination.ClaimChanges(transaction, actor, Name))
                    return Refuse(context, "destination_in_progress", "A destination stack is already being transferred.");
            }

            // Fire item-side Taken AFTER successful acquisition (CoO analog of Qud's
            // TakenEvent). World-object quest Parts (CompleteObjectiveOnTaken /
            // QuestStarter) live on the item and hook this. Fires before
            // AutoEquip; ground gold has a spent source and a pending commit credit.
            if (_item.HasPart<CargoGroundLotPart>()) transaction.AfterCommit(() => CargoCustody.ClearLanding(_item));
            Notify("Taken", _item, actor, _item, transaction);

            string report = PickupReport(actor, itemName, quantity, credit);
            if (report != null) transaction.AfterCommit(() => MessageLog.Add(report));

            // Preserve auto-equip-on-pickup behavior through command-native flow.
            // Failures are non-fatal for pickup and simply mean "left carried".
            if (!gold && !marked && !_retainIdentity && _autoEquip) new AutoEquipCommand(_item).Execute(context, transaction);

            // Fire AfterPickup on actor.
            Notify("AfterPickup", actor, actor, _item);

            AcquisitionDiagnostics.Record(context, _item, Name, zone.ZoneID, quantity);
            LocalGatheringClaims.RecordTake(gathering, transaction);
            ConnectedSpreadProgress.RecordTransfer(progress, transaction);
            return InventoryCommandResult.Ok();
        }

        // Capture the witness and names before later callbacks can move either
        // party. A provisional pickup or credit isn't a receipt.
        internal static string PickupReport(Entity actor,
            string itemName, int quantity, long credit, Entity source = null)
        {
            bool player = actor.HasTag("Player");
            if (!MessageLog.CanObserve(actor) || (!player && source != null &&
                (source.SpatialZone != actor.SpatialZone || !MessageLog.CanObserve(source)))) return null;
            string from = source == null ? "" : $" from the {source.GetDisplayName()}";
            if (player && credit > 0)
                return $"You pocket {quantity} gold ({credit} drams){from}.";
            if (source == null) return $"{actor.GetDisplayName()} picks up {itemName}.";
            string who = player ? "You take" : actor.GetDisplayName() + " takes";
            return $"{who} {itemName}{from}.";
        }

        private bool RetrievalSourceCurrent(InventoryContext context)
        {
            var actor = context.Actor;
            return GoFetchGoal.LiveMember(actor, context.Zone)
                && (_selfRecovery
                    ? context.Zone.GetEntityCell(actor) == context.Zone.GetEntityCell(_item)
                    : _retrievalRecipient != actor && _retrievalRecipient != _item
                      && GoFetchGoal.LiveMember(_retrievalRecipient, context.Zone)
                      && (!_requireAlliedRecipient || FactionManager.IsAllied(actor, _retrievalRecipient)))
                && actor.GetPart<InventoryPart>() == context.Inventory && context.Inventory.ParentEntity == actor
                && GoFetchGoal.GroundItem(_item, context.Zone, null, _expectedQuantity)
                && SpatialQuery.Distance(context.Zone, actor, _item) <= 1
                && HandlingService.CanLift(actor, _item, out _);
        }

        private bool IsGroundSource(InventoryContext context)
        {
            // Pickup hooks can move either participant after validation.
            if (_claimCurrent != null && !_claimCurrent()) return false;
            var source = context.Zone.GetEntityCell(_item);
            if (source == null || (context.Zone.UpperLayout != null
                && context.Zone.LevelOf(context.Actor) != source.Level)) return false;
            var physics = _item.GetPart<PhysicsPart>();
            if (_offeredPileCell != null && (physics?.Takeable != true
                || source != _offeredPileCell
                || !WorldResourceActions.DisclosedGroundOccupant(_item, context.Zone, _offeredPileCell)
                || !WorldResourceActions.Nearby(context.Actor, _item, context.Zone))) return false;
            return physics != null
                && physics.InInventory == null && physics.Equipped == null;
        }

        internal static bool Notify(string eventId, Entity recipient, Entity actor, Entity item, InventoryTransaction transaction = null)
        {
            var notice = GameEvent.New(eventId);
            notice.SetParameter("Actor", (object)actor);
            notice.SetParameter("Item", (object)item);
            if (transaction != null) notice.SetParameter("InventoryTransaction", (object)transaction);
            bool delivered = recipient.FireEventAndRelease(notice);
            if (eventId == "Taken" && recipient == item && item.HasTag("Corpse") && actor?.HasTag("Player") == true)
            {
                void Remember()
                {
                    if (item.GetPart<PhysicsPart>()?.InInventory == actor &&
                        actor.GetPart<InventoryPart>()?.Objects.Contains(item) == true) HouseLoss.Remember(actor, item);
                }
                if (transaction != null) transaction.AfterCommit(Remember);
                else Remember();
            }
            return delivered;
        }

        private InventoryCommandResult Refuse(InventoryContext context, string reason, string message) =>
            AcquisitionDiagnostics.Refuse(context, _item, Name, context.Zone.ZoneID, reason, message);
    }
}
