using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Container for carried and equipped items.
    /// Now integrates with the Body part system: when the parent entity has a Body,
    /// equipment is stored on BodyPart nodes. EquippedItems dictionary is maintained
    /// as a legacy/quick-access cache.
    ///
    /// Equipment flow:
    /// 1. With Body: item → BodyPart._Equipped (source of truth) + EquippedItems cache
    /// 2. Without Body: item → EquippedItems dictionary (legacy mode)
    /// </summary>
    public class InventoryPart : Part
    {
        public override string Name => "Inventory";

        /// <summary>
        /// Pounds of carry capacity per point of Strength.
        /// Matches Qud's MAXIMUM_CARRIED_WEIGHT_PER_STRENGTH = 15.
        /// </summary>
        public const int WEIGHT_PER_STRENGTH = 15;

        /// <summary>
        /// Hard weight limit for AddObject. -1 means no hard limit.
        /// Note: overburden is a separate soft limit based on Strength.
        /// </summary>
        public int MaxWeight = -1;

        /// <summary>
        /// Items currently carried (not equipped).
        /// </summary>
        public List<Entity> Objects = new List<Entity>();

        /// <summary>
        /// Items currently equipped, keyed by slot name (legacy) or body part ID string.
        /// When Body part exists, keys are body part IDs as strings.
        /// When no Body part, keys are slot type strings ("Hand", "Body", etc).
        /// </summary>
        public Dictionary<string, Entity> EquippedItems = new Dictionary<string, Entity>();

        private int _appliedHandlingCarryPenalty;

        /// <summary>
        /// Add an item to the carried list. Sets InInventory back-reference.
        /// Returns false if weight would be exceeded.
        /// Compatible items normally merge. A loose woodcutter remains usable as a single tool.
        /// </summary>
        public bool AddObject(Entity item) => AddObjectCore(item, false, out _);

        // A crafting receipt covers these interim writes. The caller must validate
        // actual final carried weight before publishing success; only one unit is accepted.
        internal bool AddCraftedUnit(Entity item, out Entity recipient)
        {
            recipient = null;
            if (item == null || (item.GetPart<StackerPart>()?.StackCount ?? 1) != 1) return false;
            return AddObjectCore(item, true, out recipient);
        }

        // Ordinary output creation retains the hard capacity limit. A caller-owned
        // receipt MUST restore a false result: a compatible resident can weigh more
        // per unit than the incoming item, so capacity also needs a post-merge check.
        internal bool AddCraftedUnitWithinCapacity(Entity item, out Entity recipient)
        {
            recipient = null;
            if (item == null || (MaxWeight >= 0 && (long)GetCarriedWeight() + GetItemWeight(item) > MaxWeight))
                return false;
            if (!AddCraftedUnit(item, out recipient)) return false;
            if (MaxWeight < 0 || GetCarriedWeight() <= MaxWeight) return true;
            recipient = null;
            return false;
        }

        // Retrieval retains the exact thrown object instead of merging it into a
        // resident stack. The command owns transfer validation and rollback.
        internal bool AddRetrievedObject(Entity item)
        {
            if (item == null || Objects.Contains(item)) return false;
            if (MaxWeight >= 0 && (long)GetCarriedWeight() + GetItemWeight(item) > MaxWeight) return false;
            return AddObjectCore(item, false, out _, merge: false);
        }

        // A new, weightless grant can enter a loaded pack without increasing its load.
        internal bool AddWeightlessGrant(Entity item) => item != null && GetItemWeight(item) == 0
            && !CarriedStorage.UsesCarriedContents(item) && !Objects.Contains(item)
            && AddObjectCore(item, true, out _, merge: false);

        // The carried-storage transaction already owns this weight. It checks
        // the exact final load after the normal pack merge.
        internal bool AddStorageWithdrawal(Entity item, bool keepTogether, out Entity recipient)
            => AddObjectCore(item, true, out recipient, wholeStackOnly: keepTogether);

        private bool AddObjectCore(Entity item, bool deferCapacity, out Entity recipient, bool merge = true, bool wholeStackOnly = false)
        {
            recipient = null;
            if (item == null) return false;
            if (!deferCapacity && CarriedStorage.UsesCarriedContents(item)
                && !CarriedStorage.CanAcceptNewLoad(this, item)) return false;
            if (!deferCapacity && MaxWeight >= 0)
            {
                int itemWeight = GetItemWeight(item);
                if ((long)GetCarriedWeight() + itemWeight > MaxWeight)
                    return false;
            }

            // Try to merge into existing stack
            var itemStacker = item.GetPart<StackerPart>();
            if (merge && itemStacker != null)
            {
                // Wood work needs one exact tool. Picking up a spare or a bundle
                // must not take a loose tool out of service. Leave shop stock alone.
                bool cuttingTool = ParentEntity?.HasTag("Player") == true && item.GetPart<CuttingToolPart>()?.WoodStock == true;
                for (int i = 0; i < Objects.Count; i++)
                {
                    if (cuttingTool && itemStacker.StackCount == 1) break;
                    var existingStacker = Objects[i].GetPart<StackerPart>();
                    if (cuttingTool && existingStacker?.StackCount == 1) continue;
                    if (existingStacker != null && !MerchantStockService.ProtectsMerge(ParentEntity, Objects[i], item)
                        && (!deferCapacity || existingStacker.StackCount > 0)
                        // Do not split an explicitly chosen crafting input into
                        // a full stack and an unusable remainder.
                        && (!wholeStackOnly || (long)existingStacker.StackCount + itemStacker.StackCount <= existingStacker.MaxStack)
                        && existingStacker.CanStackWith(item))
                    {
                        existingStacker.MergeFrom(item);
                        if (itemStacker.StackCount <= 0)
                        {
                            recipient = Objects[i];
                            RefreshHandlingCarryPenalty();
                            return true; // Fully merged — item consumed
                        }
                    }
                }
            }

            // Add as new entry (or remaining count if partial merge)
            Objects.Add(item);
            // A dropped loan can enter a different pack, e.g. after a death.
            CompanionLoans.EndIfTransferred(item, ParentEntity);
            recipient = item;
            var physics = item.GetPart<PhysicsPart>();
            if (physics != null)
            {
                physics.InInventory = ParentEntity;
                physics.Equipped = null;
            }
            ThrowingRules.OnItemCustodyChanged(item);
            RefreshHandlingCarryPenalty();
            return true;
        }

        /// <summary>
        /// Remove an item from the carried list. Clears InInventory.
        /// </summary>
        public bool RemoveObject(Entity item)
        {
            if (!Objects.Remove(item))
                return false;
            var physics = item.GetPart<PhysicsPart>();
            if (physics != null)
                physics.InInventory = null;
            ThrowingRules.OnItemCustodyChanged(item);
            RefreshHandlingCarryPenalty();
            return true;
        }

        /// <summary>True for a positive unit actually in this carried list.
        /// Equipped items and Physics backreferences alone do not establish carriage.</summary>
        public bool CanConsumeOne(Entity item) => ConsumptionRefusalReason(item) == null;

        // Pure automatic selection. Explicitly selected lists must instead validate
        // every supplied item; silently dropping an empty selection changes a recipe.
        internal Entity FindConsumableByBlueprint(string blueprintName)
        {
            if (string.IsNullOrEmpty(blueprintName) || Objects == null) return null;
            foreach (var item in Objects)
                if (item != null && string.Equals(item.BlueprintName, blueprintName, System.StringComparison.OrdinalIgnoreCase)
                    && CanConsumeOne(item)) return item;
            return null;
        }

        /// <summary>Display one unit without temporarily changing the stack quantity.</summary>
        internal static string GetUnitDisplayName(Entity item)
        {
            string name = item?.GetPart<RenderPart>()?.DisplayName;
            return !string.IsNullOrEmpty(name) ? name : item?.BlueprintName ?? item?.ID ?? "unknown";
        }

        private string ConsumptionRefusalReason(Entity item,bool ownsProcess=false)
        {
            if (item == null) return "missing_item";
            if (Objects == null || !Objects.Contains(item)) return "not_carried";
            if (item.HasPart<LiveCatchPart>()) return "living_animal";
            if (CommercialLotPart.Held(item)) return "reserved_delivery";
            if (!ownsProcess && MaterialProcessService.IsProtected(item)) return "process_in_progress";
            return (item.GetPart<StackerPart>()?.StackCount ?? 1) > 0 ? null : "empty_stack";
        }

        // Execution-only preflight: unlike the pure menu query, refusals are observable.
        internal static bool CheckCanConsumeOne(Entity actor, Entity item)
        {
            var inventory = actor?.GetPart<InventoryPart>();
            string reason = actor == null ? "missing_actor" : inventory == null ? "missing_inventory"
                : inventory.ConsumptionRefusalReason(item);
            if (reason == null) return true;
            RecordConsumptionRefusal(actor, item, reason);
            return false;
        }

        internal static void RecordConsumptionRefusal(Entity actor, Entity item, string reason)
        {
            CavesOfOoo.Diagnostics.Diag.Record("event", "ItemConsumptionRejected", actor: actor, target: item,
                payload: new { reason, blueprint = item?.BlueprintName, quantity = item?.GetPart<StackerPart>()?.StackCount ?? 1 });
        }

        // Handles absent actor/inventory for consuming item entry points.
        internal static bool TryConsumeOne(Entity actor, Entity item)
        {
            if (actor?.GetPart<InventoryPart>() is InventoryPart inventory)
                return inventory.TryConsumeOne(item);
            CheckCanConsumeOne(actor, item);
            return false;
        }

        /// <summary>Spend one carried unit before granting its benefit. Refusal
        /// changes nothing; quantity changes refresh the carrier's handling penalty.
        /// Records payment or its rejection; payload success remains the caller's responsibility.</summary>
        public bool TryConsumeOne(Entity item)=>ConsumeOne(item,false);

        // The caller owns the quantity undo until the enclosing command commits.
        internal bool TryStageConsumeOne(Entity item, InventoryTransaction transaction)
            => transaction != null && ConsumeOne(item, false, transaction);

        // Only the transaction that reserved this process ingredient may pay
        // its declared units. Ordinary callback consumption keeps the veto.
        internal bool TryConsumeMaterialProcessUnit(Entity item,CavesOfOoo.Core.Inventory.InventoryTransaction transaction)
            => MaterialProcessService.OwnsConsumption(item,transaction) && ConsumeOne(item,true);

        private bool ConsumeOne(Entity item,bool ownsProcess,InventoryTransaction transaction = null)
        {
            string reason = ConsumptionRefusalReason(item,ownsProcess);
            if (reason != null)
            {
                RecordConsumptionRefusal(ParentEntity, item, reason);
                return false;
            }
            var stacker = item.GetPart<StackerPart>();
            int before = stacker?.StackCount ?? 1;
            ConnectedClayProvenance.ConsumeOne(item);
            if (before > 1)
            {
                stacker.StackCount--;
                RefreshHandlingCarryPenalty();
            }
            else RemoveObject(item);
            if (transaction == null) RecordUnitConsumed(ParentEntity, item, before);
            else
            {
                var owner = ParentEntity;
                transaction.AfterCommit(() => RecordUnitConsumed(owner, item, before));
            }
            return true;
        }

        static void RecordUnitConsumed(Entity owner, Entity item, int before)
            => CavesOfOoo.Diagnostics.Diag.Record("event", "ItemUnitConsumed", actor: owner, target: item,
                payload: new { blueprint = item.BlueprintName, quantityBefore = before, quantityAfter = before - 1 });

        /// <summary>
        /// Equip an item to a body part (body-part-aware mode).
        /// Sets the item on the BodyPart node and updates caches.
        /// For multi-slot items, the same entity ref is set on all occupied parts.
        /// </summary>
        public bool EquipToBodyPart(Entity item, BodyPart bodyPart)
        {
            Objects.Remove(item);
            RefreshHandlingCarryPenalty();
            bodyPart.SetEquipped(item);

            // Cache in EquippedItems by body part ID
            EquippedItems[bodyPart.ID.ToString()] = item;

            var physics = item.GetPart<PhysicsPart>();
            if (physics != null)
            {
                physics.InInventory = null;
                physics.Equipped = ParentEntity;
            }
            // Notify subscribers (LightMap, future systems) that the
            // wielder's equipment dictionary mutated. Closes the T2.2
            // cache-staleness 🟡 finding — see EquipmentChangeBus.cs docstring.
            ThrowingRules.OnItemCustodyChanged(item);
            EquipmentChangeBus.NotifyChanged(ParentEntity);
            return true;
        }

        /// <summary>
        /// Equip an item to multiple body parts (e.g. two-handed weapon).
        /// </summary>
        public bool EquipToBodyParts(Entity item, List<BodyPart> bodyParts)
        {
            Objects.Remove(item);
            RefreshHandlingCarryPenalty();

            for (int i = 0; i < bodyParts.Count; i++)
            {
                bodyParts[i]._Equipped = item;
                // Only mark first as FirstSlotForEquipped
                bodyParts[i].FirstSlotForEquipped = (i == 0);
                EquippedItems[bodyParts[i].ID.ToString()] = item;
            }

            var physics = item.GetPart<PhysicsPart>();
            if (physics != null)
            {
                physics.InInventory = null;
                physics.Equipped = ParentEntity;
            }
            // Multi-slot equip — same bus notification as the single-slot
            // path. Bumps once for the whole equip op, not per-slot
            // (subscribers don't care about the slot, only that equipment
            // changed).
            ThrowingRules.OnItemCustodyChanged(item);
            EquipmentChangeBus.NotifyChanged(ParentEntity);
            return true;
        }

        /// <summary>
        /// Unequip an item from a body part. Moves to carried list.
        /// Clears from all body parts sharing this item (multi-slot).
        /// </summary>
        public bool UnequipFromBodyPart(BodyPart bodyPart)
        {
            if (bodyPart._Equipped == null) return false;

            var item = bodyPart._Equipped;

            // Clear from all body parts that have this item
            var body = ParentEntity?.GetPart<Body>();
            if (body != null)
            {
                var allParts = body.GetParts();
                for (int i = 0; i < allParts.Count; i++)
                {
                    if (allParts[i]._Equipped == item)
                    {
                        EquippedItems.Remove(allParts[i].ID.ToString());
                        allParts[i].ClearEquipped();
                    }
                }
            }
            else
            {
                bodyPart.ClearEquipped();
            }

            var physics = item.GetPart<PhysicsPart>();
            if (physics != null)
            {
                physics.Equipped = null;
                physics.InInventory = ParentEntity;
            }
            Objects.Add(item);
            RefreshHandlingCarryPenalty();
            ThrowingRules.OnItemCustodyChanged(item);
            EquipmentChangeBus.NotifyChanged(ParentEntity);
            return true;
        }

        /// <summary>
        /// Legacy equip: item to a string-keyed slot.
        /// Used when entity has no Body part.
        /// </summary>
        public bool Equip(Entity item, string slot)
        {
            Objects.Remove(item);
            RefreshHandlingCarryPenalty();
            EquippedItems[slot] = item;

            var physics = item.GetPart<PhysicsPart>();
            if (physics != null)
            {
                physics.InInventory = null;
                physics.Equipped = ParentEntity;
            }
            ThrowingRules.OnItemCustodyChanged(item);
            EquipmentChangeBus.NotifyChanged(ParentEntity);
            return true;
        }

        /// <summary>
        /// Legacy unequip: from a string-keyed slot.
        /// </summary>
        public bool Unequip(string slot)
        {
            if (!EquippedItems.TryGetValue(slot, out Entity item))
                return false;
            EquippedItems.Remove(slot);

            var physics = item.GetPart<PhysicsPart>();
            if (physics != null)
            {
                physics.Equipped = null;
                physics.InInventory = ParentEntity;
            }
            Objects.Add(item);
            RefreshHandlingCarryPenalty();
            ThrowingRules.OnItemCustodyChanged(item);
            EquipmentChangeBus.NotifyChanged(ParentEntity);
            return true;
        }

        /// <summary>
        /// Get the item equipped in a legacy slot, or null.
        /// </summary>
        public Entity GetEquipped(string slot)
        {
            EquippedItems.TryGetValue(slot, out Entity item);
            return item;
        }

        /// <summary>
        /// Get the first equipped item that has a specific Part type.
        /// Searches both body-part-equipped and legacy-equipped items.
        /// </summary>
        public Entity GetEquippedWithPart<T>() where T : Part
        {
            foreach (var kvp in EquippedItems)
            {
                if (kvp.Value.HasPart<T>())
                    return kvp.Value;
            }
            return null;
        }

        /// <summary>
        /// Get all equipped items (no duplicates for multi-slot).
        /// </summary>
        public List<Entity> GetAllEquipped()
        {
            var result = new List<Entity>();
            var seen = new HashSet<Entity>();
            foreach (var kvp in EquippedItems)
            {
                if (seen.Add(kvp.Value))
                    result.Add(kvp.Value);
            }
            return result;
        }

        public override void OnAfterLoad(SaveReader reader)
        {
            RefreshLoadedBackReferences();
        }

        public override void FinalizeLoad(SaveReader reader)
        {
            RefreshLoadedBackReferences();
            RebaseHandlingCarryPenalty();
        }

        private void RefreshLoadedBackReferences()
        {
            for (int i = 0; i < Objects.Count; i++)
            {
                var physics = Objects[i]?.GetPart<PhysicsPart>();
                if (physics != null)
                {
                    physics.InInventory = ParentEntity;
                    physics.Equipped = null;
                }
            }

            foreach (var kvp in EquippedItems)
            {
                var physics = kvp.Value?.GetPart<PhysicsPart>();
                if (physics != null)
                {
                    physics.InInventory = null;
                    physics.Equipped = ParentEntity;
                }
            }
        }

        /// <summary>
        /// Total weight of all carried + equipped items.
        /// Includes the contents of physical cargo owners as well as stack counts.
        /// </summary>
        public int GetCarriedWeight()
        {
            long total = 0;
            for (int i = 0; i < Objects.Count; i++)
                total += GetItemWeight(Objects[i]);

            // Deduplicate equipped items for weight counting
            var seen = new HashSet<Entity>();
            foreach (var kvp in EquippedItems)
            {
                if (seen.Add(kvp.Value))
                    total += GetItemWeight(kvp.Value);
            }
            return (int)Math.Min(int.MaxValue, total);
        }

        /// <summary>
        /// Get the total weight of an item, accounting for stack count.
        /// </summary>
        public static int GetItemWeight(Entity item)
        {
            if (item == null)
                return 0;

            int units = Math.Max(0, item.GetPart<StackerPart>()?.StackCount ?? 1);
            long total = (long)Math.Max(0, HandlingService.GetWeight(item)) * units;
            return (int)Math.Min(int.MaxValue, total);
        }

        /// <summary>Synchronize the derived tracker after inventory and saved stats
        /// have both been restored. Does not apply a second penalty to restored stats.</summary>
        internal void RebaseHandlingCarryPenalty()
        {
            _appliedHandlingCarryPenalty = ComputeCarriedHandlingPenalty();
        }

        public void RefreshHandlingCarryPenalty()
        {
            int newPenalty = ComputeCarriedHandlingPenalty();
            int previousPenalty = _appliedHandlingCarryPenalty;
            int delta = newPenalty - previousPenalty;
            _appliedHandlingCarryPenalty = newPenalty;

            if (delta == 0 || ParentEntity == null)
                return;

            var speed = ParentEntity.GetStat("Speed");
            if (speed != null)
            {
                speed.Penalty += delta;
                if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("event"))
                    CavesOfOoo.Diagnostics.Diag.Record("event", "CarryPenaltyRefreshed", actor: ParentEntity,
                        payload: new { previousPenalty, currentPenalty = newPenalty, delta });
            }
        }

        // Estimate the Speed that AddObject would leave after applying the
        // same carry penalty, without loading or changing the actor's stats.
        internal int SpeedWithAddedObject(Entity item)
        {
            var speed = ParentEntity?.GetStat("Speed");
            if (speed == null) return TurnManager.DefaultSpeed;
            int delta = ComputeCarriedHandlingPenalty(item) - _appliedHandlingCarryPenalty;
            return delta == 0 ? speed.Value : new Stat(speed) { Penalty = speed.Penalty + delta }.Value;
        }

        /// <summary>
        /// Check if an entity is in inventory (carried or equipped).
        /// </summary>
        public bool Contains(Entity item)
        {
            if (Objects.Contains(item)) return true;
            foreach (var kvp in EquippedItems)
            {
                if (kvp.Value == item) return true;
            }
            return false;
        }

        /// <summary>
        /// Find the body part an item is equipped on (first slot), or null.
        /// Only works when entity has a Body part.
        /// </summary>
        public BodyPart FindEquippedBodyPart(Entity item)
        {
            var body = ParentEntity?.GetPart<Body>();
            if (body == null) return null;

            var parts = body.GetParts();
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i]._Equipped == item && parts[i].FirstSlotForEquipped)
                    return parts[i];
            }
            return null;
        }

        /// <summary>
        /// Find the legacy slot name for an equipped item, or null.
        /// </summary>
        public string FindEquippedSlot(Entity item)
        {
            foreach (var kvp in EquippedItems)
            {
                if (kvp.Value == item)
                    return kvp.Key;
            }
            return null;
        }

        // --- Encumbrance / Overburden ---

        /// <summary>
        /// Maximum carry weight based on Strength stat.
        /// Returns -1 if no Strength stat (unlimited).
        /// </summary>
        public int GetMaxCarryWeight()
        {
            if (ParentEntity == null) return -1;
            var str = ParentEntity.GetStat("Strength");
            if (str == null) return -1;
            return (int)Math.Min(int.MaxValue, Math.Max(int.MinValue, (long)str.Value * WEIGHT_PER_STRENGTH));
        }

        /// <summary>
        /// Check if the entity is carrying more than Strength allows.
        /// Only applies to player-tagged entities (NPCs are exempt per Qud).
        /// </summary>
        public bool IsOverburdened()
        {
            if (ParentEntity == null) return false;
            if (!ParentEntity.HasTag("Player")) return false;

            int maxCarry = GetMaxCarryWeight();
            if (maxCarry < 0) return false;
            return GetCarriedWeight() > maxCarry;
        }

        private int ComputeCarriedHandlingPenalty(Entity additionalItem = null)
        {
            long total = ObjectHandlingPenalty(additionalItem);
            foreach (var item in Objects) total += ObjectHandlingPenalty(item);
            return (int)Math.Min(int.MaxValue, Math.Max(int.MinValue, total));
        }

        private static long ObjectHandlingPenalty(Entity item)
        {
            long total = HandlingPenalty(item);
            if (CarriedStorage.UsesCarriedContents(item) && item.GetPart<ContainerPart>()?.Contents is { } contents)
                foreach (var child in contents)
                    if (child?.GetPart<PhysicsPart>()?.InInventory == item) total += HandlingPenalty(child);
            return total;
        }

        static long HandlingPenalty(Entity item)
            => (long)(item?.GetPart<HandlingPart>()?.CarryMovePenalty ?? 0)
                * (item?.GetPart<StackerPart>()?.StackCount ?? 1);

        /// <summary>
        /// Block movement when overburdened.
        /// </summary>
        // Gas-mask gear forwards only its own two native events from canonical body slots.
        // Recursive traversal avoids allocating equipment lists during damage/gas ticks.
        private void ForwardEquippedGasMask(CavesOfOoo.Core.Anatomy.BodyPart slot, GameEvent e)
        {
            if (slot == null) return;
            var item = slot._Equipped;
            if (item != null && slot.FirstSlotForEquipped && !Objects.Contains(item) && EquippedItems.ContainsValue(item)
                && item.SpatialZone == null && item.GetPart<PhysicsPart>() is PhysicsPart physics
                && physics.ParentEntity == item && physics.Equipped == ParentEntity && physics.InInventory == null
                && item.GetPart<GasMaskPart>() is GasMaskPart mask && mask.ParentEntity == item)
                mask.HandleEvent(e);
            if (slot.Parts != null) for (int i = 0; i < slot.Parts.Count; i++) ForwardEquippedGasMask(slot.Parts[i], e);
        }
        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetRespiratoryPerformance" || e.ID == "BeforeTakeDamage")
            {
                var body = ParentEntity?.GetPart<Body>();
                if (body?.ParentEntity == ParentEntity) ForwardEquippedGasMask(body.GetBody(), e);
            }
            if (e.ID == "EndTurn")
            {
                // Only actual equipped torches tick; the snapshot also deduplicates
                // a physical item occupying more than one equipment slot.
                HashSet<Entity> torches = null;
                foreach (var item in EquippedItems.Values)
                    if (item?.GetPart<TorchLightPart>() != null && item.GetPart<PhysicsPart>()?.Equipped == ParentEntity)
                        (torches ??= new HashSet<Entity>()).Add(item);
                if (torches != null) foreach (var item in torches)
                    if (EquippedItems.ContainsValue(item) && item.GetPart<PhysicsPart>()?.Equipped == ParentEntity)
                        item.GetPart<TorchLightPart>().Tick(e.GetParameter<Zone>("Zone"));
            }
            if (e.ID == "BeforeMove")
            {
                if (IsOverburdened())
                {
                    e.SetParameter("Blocked", true);
                    MessageLog.Add("You are overburdened and cannot move!");
                    return false;
                }
            }
            return true;
        }
    }
}
