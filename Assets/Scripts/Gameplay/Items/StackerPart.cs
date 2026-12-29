using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Manages stack quantity for items that can stack (torches, arrows, etc.).
    /// Mirrors Qud's Stacker part. Items stack if they share the same BlueprintName
    /// and compatible mutable payloads, and both have a StackerPart.
    ///
    /// Weight is per-unit on PhysicsPart. Total weight = Physics.Weight * StackCount.
    /// </summary>
    public class StackerPart : Part
    {
        public override string Name => "Stacker";

        /// <summary>
        /// Number of items in this stack.
        /// </summary>
        public int StackCount = 1;

        /// <summary>
        /// Maximum items per stack.
        /// </summary>
        public int MaxStack = 99;

        /// <summary>
        /// Can this item stack with another entity?
        /// Items stack if both have StackerPart, share the same
        /// BlueprintName, look identical, AND preserve the same crafted payload.
        ///
        /// The display-name check exists because identity items share a
        /// blueprint: every brew is "BrewedTonic" and every forged weapon
        /// is "ForgedWeapon", with the actual identity (effects, assembly)
        /// living in per-instance parts and the display name. Blueprint-only
        /// stacking merged a fresh "burning and wet flask" into an older
        /// "burning coating" stack — the new item vanished and its payload
        /// was silently replaced by the old one (live-play bug, 2026-07-19;
        /// pinned by BrewStackingRegressionTests).
        ///
        /// <para><b>Charged items never stack at all.</b> Same bug class,
        /// found again by a hypothesis-driven audit: a grimoire's ink is
        /// per-book, and display name does not encode it. A dry book and
        /// a fresh one look identical, so picking up the fresh one merged
        /// it into the dry stack and its ten charges vanished — leaving
        /// the player holding "two" books and unable to cast. Even when
        /// the counts happen to match, one shared counter across a stack
        /// of N would sell N books' worth of ink for one book's worth of
        /// casts. Individually-consumed state and stacking are simply
        /// incompatible.</para>
        /// </summary>
        public bool CanStackWith(Entity other)
        {
            if (other == null || other == ParentEntity) return false;
            var otherStacker = other.GetPart<StackerPart>();
            if (otherStacker == null) return false;
            if (string.IsNullOrEmpty(ParentEntity.BlueprintName)) return false;
            if (ParentEntity.BlueprintName != other.BlueprintName) return false;
            if (!StorageLabels.SameStackLabel(ParentEntity, other)) return false;
            if (!CuttingToolPart.CompatibleStackState(ParentEntity,other)) return false;
            if (!MaterialProcessPayloadPolicies.CanMergeProcessingInputs(ParentEntity, other)) return false;
            if (!ConnectedClayProvenance.CanMerge(ParentEntity, other)) return false;
            // What cannot be traded never merges with what can, in either direction: a free, unsellable item must not launder itself into a tradable stack (or poison one).
            if (ParentEntity.HasTag("NoTrade") != other.HasTag("NoTrade")) return false;

            // Per-item consumable state cannot survive a merge.
            if (ParentEntity.GetPart<GrimoireChargePart>() != null
                || other.GetPart<GrimoireChargePart>() != null)
                return false;

            string mine = ParentEntity.GetPart<RenderPart>()?.DisplayName;
            string theirs = other.GetPart<RenderPart>()?.DisplayName;
            if (mine != theirs) return false;
            if (StackPayloadIdentity.Same(ParentEntity, other)) return true;
            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("event"))
                CavesOfOoo.Diagnostics.Diag.Record("event", "StackPayloadMismatch", actor: ParentEntity, target: other,
                    payload: new { blueprint = ParentEntity.BlueprintName, reason = "different_crafted_payload" });
            return false;
        }

        /// <summary>
        /// Merge another stackable entity into this one.
        /// Returns the number actually merged (may be less if max reached).
        /// </summary>
        public int MergeFrom(Entity other)
        {
            if (other == null || !StackPayloadIdentity.SameCapabilities(ParentEntity,other) || !StorageLabels.SameStackLabel(ParentEntity, other)
                || !MaterialProcessPayloadPolicies.CanMergeProcessingInputs(ParentEntity, other)) return 0;
            if (!CuttingToolPart.CompatibleStackState(ParentEntity,other)) return 0;
            if (MaterialProcessService.IsProtected(other) || MaterialProcessService.IsProtected(ParentEntity)
                || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(other)
                || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(ParentEntity)) return 0;
            var otherStacker = other.GetPart<StackerPart>();
            if (otherStacker == null) return 0;

            int canAccept = MaxStack - StackCount;
            int toMerge = Math.Min(canAccept, otherStacker.StackCount);
            if (toMerge <= 0) return 0;
            if (!ConnectedClayProvenance.Merge(ParentEntity, other, toMerge)) return 0;

            StackCount += toMerge;
            otherStacker.StackCount -= toMerge;
            ThrowingRules.OnStackChanged(ParentEntity);
            ThrowingRules.OnStackChanged(other);
            RefreshCarriedOwners(ParentEntity, other);
            return toMerge;
        }

        /// <summary>
        /// Split off count items into a new entity.
        /// Returns the split-off entity, or null if can't split.
        /// </summary>
        /// <summary>Whether this stack could be divided now at all (any count): the state guards <see cref="SplitStack"/> applies, without changing anything or announcing a refusal. Menus use it so they
        /// never offer a partial amount of a stack that would refuse to split.</summary>
        public bool CanSplit()
        {
            if (!MaterialProcessPayloadPolicies.CanSplitProcessingInput(ParentEntity) || !CuttingToolPart.CanSplitInstance(ParentEntity)) return false;
            if (MaterialProcessService.IsProtected(ParentEntity) || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(ParentEntity)) return false;
            var torch = ParentEntity.GetPart<TorchLightPart>();
            return torch == null || torch.CanSplitSafely();
        }

        public Entity SplitStack(int count)
        {
            var prepared = PrepareSplit(count);
            return prepared.Apply() ? prepared.Unit : null;
        }

        // Clone initialization may run independent commands. Transactional
        // callers prepare first, then capture only the subsequent debit.
        internal PreparedSplit PrepareSplit(int count)
        {
            if (!MaterialProcessPayloadPolicies.CanSplitProcessingInput(ParentEntity) || !CuttingToolPart.CanSplitInstance(ParentEntity)) return default;
            if (MaterialProcessService.IsProtected(ParentEntity) || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(ParentEntity)) return default;
            if (count <= 0 || count >= StackCount) return default;
            var torch = ParentEntity.GetPart<TorchLightPart>();
            if (torch != null && !torch.CanSplitSafely()) { torch.ReportSplitRefusal(); return default; }

            var source = ParentEntity;
            var clone = source.CloneForStack();
            var cloneStack = clone.GetPart<StackerPart>();
            if (ParentEntity != source || source.GetPart<StackerPart>() != this || StackCount <= count
                || cloneStack?.ParentEntity != clone) return default;
            cloneStack.StackCount = count;
            return new PreparedSplit(source, this, clone, cloneStack, count);
        }

        internal readonly struct PreparedSplit
        {
            internal readonly Entity Unit;
            readonly Entity source;
            readonly StackerPart sourceStack, unitStack;
            readonly int count;

            internal PreparedSplit(Entity source, StackerPart sourceStack, Entity unit, StackerPart unitStack, int count)
            { this.source = source; this.sourceStack = sourceStack; Unit = unit; this.unitStack = unitStack; this.count = count; }

            internal bool Apply()
            {
                if (source == null || Unit == null || count <= 0 || source.GetPart<StackerPart>() != sourceStack
                    || sourceStack.ParentEntity != source || sourceStack.StackCount <= count
                    || Unit.GetPart<StackerPart>() != unitStack || unitStack.ParentEntity != Unit || unitStack.StackCount != count)
                    return false;
                sourceStack.StackCount -= count;
                ThrowingRules.OnStackChanged(source);
                RefreshCarriedOwners(source);
                ConnectedClayProvenance.Split(source, Unit, count);
                return true;
            }
        }

        /// <summary>
        /// Split off one item. If this is the last item, returns ParentEntity itself.
        /// Otherwise creates a clone with count 1 and decrements this stack.
        /// Returns null without changing quantity if state cannot be split safely.
        /// </summary>
        public Entity RemoveOne() => RemoveOne(out _);

        // The caller can undo only the unit actually removed, even if a later
        // split step throws. Clone initialization happens before this receipt.
        internal struct OneUnitSplit
        {
            internal Entity Unit;
            internal StackerPart UnitStack;
            internal bool Debited;
            internal ConnectedClayProvenance.Snapshot Clay;
        }

        internal Entity RemoveOne(out OneUnitSplit split)
        {
            split = default;
            if (StackCount > 1 && (!MaterialProcessPayloadPolicies.CanSplitProcessingInput(ParentEntity) || !CuttingToolPart.CanSplitInstance(ParentEntity))) return null;
            if (MaterialProcessService.IsProtected(ParentEntity) || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(ParentEntity)) return null;
            if (StackCount <= 1) return ParentEntity;
            var torch = ParentEntity.GetPart<TorchLightPart>();
            if (torch != null && !torch.CanSplitSafely()) { torch.ReportSplitRefusal(); return null; }

            var source = ParentEntity;
            var clone = source.CloneForStack();
            var cloneStack = clone.GetPart<StackerPart>();
            // Initializers may change either participant. Never debit a
            // rehomed counter or an owner whose new quantity cannot split.
            if (ParentEntity != source || source.GetPart<StackerPart>() != this || StackCount <= 1
                || cloneStack?.ParentEntity != clone) return null;
            split = new OneUnitSplit { Unit = clone, UnitStack = cloneStack,
                Clay = new ConnectedClayProvenance.Snapshot(source) };
            cloneStack.StackCount = 1;
            StackCount--;
            split.Debited = true;
            ThrowingRules.OnStackChanged(ParentEntity);
            RefreshCarriedOwners(ParentEntity);
            ConnectedClayProvenance.Split(ParentEntity, clone, 1);
            return clone;
        }

        // Counts remain public fields for blueprint/save compatibility. Primitive quantity
        // operations refresh only inventories that actually carry their participants.
        private static void RefreshCarriedOwners(Entity first, Entity second = null)
        {
            var firstOwner = CarriedOwner(first); var secondOwner = CarriedOwner(second);
            firstOwner?.RefreshHandlingCarryPenalty();
            if (secondOwner != firstOwner) secondOwner?.RefreshHandlingCarryPenalty();
        }

        private static InventoryPart CarriedOwner(Entity item)
        {
            var inventory = item?.GetPart<PhysicsPart>()?.InInventory?.GetPart<InventoryPart>();
            return inventory != null && inventory.Objects.Contains(item) ? inventory : null;
        }

        /// <summary>
        /// Total weight of this stack (per-unit weight * count).
        /// </summary>
        public int GetTotalWeight()
        {
            return HandlingService.GetWeight(ParentEntity) * StackCount;
        }
    }
}
