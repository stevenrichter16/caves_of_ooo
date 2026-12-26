using System;
using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Part that manages all status effects on an entity.
    /// Dispatches turn/combat events to each active effect.
    /// Auto-cleans expired effects at end of turn.
    /// </summary>
    public class StatusEffectsPart : Part, IInventoryActionReceiptOwner
    {
        public override string Name => "StatusEffects";

        private readonly List<Effect> _effects = new List<Effect>();

        public override void Initialize()
        {
            // Keep effect handling first, matching Qud's "effects before parts" behavior.
            // This ensures turn/action gating happens before AI or other gameplay parts.
            if (ParentEntity == null)
                return;

            int index = ParentEntity.Parts.IndexOf(this);
            if (index > 0)
            {
                ParentEntity.Parts.RemoveAt(index);
                ParentEntity.Parts.Insert(0, this);
            }
        }

        /// <summary>
        /// Apply an effect to this entity.
        /// Checks CanApply, handles stacking, calls OnApply.
        /// Returns true if the effect was applied (or stacked).
        /// </summary>
        public bool ApplyEffect(Effect effect, Entity source = null, Zone zone = null)
        {
            return ApplyEffectInternal(effect, source, zone, forced: false);
        }

        /// <summary>
        /// Apply an effect while bypassing CanApply checks.
        /// Still supports stacking and emits force-apply lifecycle events.
        /// </summary>
        public bool ForceApplyEffect(Effect effect, Entity source = null, Zone zone = null)
        {
            return ApplyEffectInternal(effect, source, zone, forced: true);
        }

        // Inventory receipts observe only intrinsic lifecycle changes, before
        // external lifecycle listeners. Finally captures partial work on throws.
        internal bool ApplyEffectWithReceipt(Effect effect, Entity source, Zone zone, Action beforeChange, Action afterChange,
            Action<Action> afterCommit = null)
            => ApplyEffectInternal(effect, source, zone, false, beforeChange, afterChange, afterCommit);

        private bool ApplyEffectInternal(Effect effect, Entity source, Zone zone, bool forced,
            Action beforeChange = null, Action afterChange = null, Action<Action> afterCommit = null)
        {
            if (effect == null || ParentEntity == null)
                return false;

            if (!forced && !effect.CanBeAppliedTo(ParentEntity))
            {
                // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D8.
                EmitApplyEffectRejectedDiag(effect, source, forced, "can_be_applied_to_false");
                return false;
            }

            if (!CheckBeforeApply(effect, source, forced))
            {
                // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D8.
                EmitApplyEffectRejectedDiag(effect, source, forced, "before_apply_vetoed");
                return false;
            }

            // A resistance blunts the status as well as the damage (ElementalStatusResistance): immune at 100, otherwise a smaller or shorter status, before it stacks or runs.
            if (!forced && !ElementalStatusResistance.Dampen(effect, ParentEntity))
            {
                EmitApplyEffectRejectedDiag(effect, source, forced, "elemental_immunity");
                if (CombatHistory.Active && CombatHistory.Seen(ParentEntity))
                    CombatHistory.Add(CombatChange.Resistance, "Resisted " + effect.DisplayName, CombatHistory.Name(ParentEntity));
                string word = ElementalStatusResistance.Word(effect);
                if (word != null) MessageLog.AddObserved(ParentEntity, ParentEntity.HasTag("Player") ? "You shrug off the " + word + "." : "The " + ParentEntity.GetDisplayName() + " shrugs off the " + word + ".");
                CreatureLessons.Learn(ParentEntity, ParentEntity.SpatialZone, new ElementBite(ElementalStatusResistance.StatFor(effect), 100))?.Tell();
                if (Diag.IsChannelEnabled("effect"))
                    Diag.Record(category: "effect", kind: "ElementalImmunity", target: ParentEntity, actor: source,
                        payload: new { effect = effect.GetType().Name, stat = ElementalStatusResistance.StatFor(effect) });
                return false;
            }

            // Shell sheds a liquid before it can coat anything (MaterialTraits).
            if (!forced && MaterialTraits.Sheds(effect, ParentEntity))
            {
                EmitApplyEffectRejectedDiag(effect, source, forced, "ran_off");
                return false;
            }

            // What clouds a mind clouds a strong one for less long, a renewed dose as well as the first (Willpower).
            if (!forced && effect.IsOfTypes(Effect.TYPE_MENTAL | Effect.TYPE_NEGATIVE))
                effect.Duration = Willpower.Resist(ParentEntity, effect.GetType().Name, effect.Duration, source);

            // Check for stacking with existing effects of the same type
            Type incomingType = effect.GetType();
            bool alreadyActive = HasActiveEffect(effect);
            int priorArmor = effect is ShatterArmorEffect && CombatHistory.Seen(ParentEntity)
                ? CombatSystem.HitArmorRange(ParentEntity).high : -1;
            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i].GetType() == incomingType)
                {
                    var existing = _effects[i];
                    int turns = existing.Duration;
                    var wound = existing as BleedingEffect;
                    var dice = wound?.DamageDice;
                    int save = wound?.SaveTarget ?? 0;
                    int stacks = (existing as ShatterArmorEffect)?.StackCount ?? 0;
                    int coating = (existing as LiquidCoveredEffect)?.Amount ?? 0;
                    float strength = CombatHistory.Strength(existing);
                    bool stacked;
                    beforeChange?.Invoke();
                    try { stacked = existing.OnStack(effect); }
                    finally { afterChange?.Invoke(); }
                    if (stacked)
                    {
                        // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D8.
                        // 23 concrete effects override OnStack with
                        // materially different behavior (extend/ignore/
                        // refresh) — none of it was queryable before this.
                        if (Diag.IsChannelEnabled("effect"))
                        {
                            Diag.Record(
                                category: "effect",
                                kind: "OnStackAbsorbed",
                                target: ParentEntity,
                                actor: source,
                                payload: new { effect = incomingType.Name, forced = forced });
                        }
                        bool stronger = CombatHistory.Strength(existing) > strength ||
                            wound != null && (dice != wound.DamageDice || save < wound.SaveTarget) ||
                            (existing as ShatterArmorEffect)?.StackCount > stacks || (existing as LiquidCoveredEffect)?.Amount > coating;
                        bool longer = turns != Effect.DURATION_INDEFINITE &&
                            (existing.Duration > turns || existing.Duration == Effect.DURATION_INDEFINITE);
                        // Replacing evaporation on a drenched bystander is upkeep.
                        // Record the first soaking, a changed threshold, combat and
                        // purposeful doses as before, including their origins.
                        bool upkeep = effect is WetEffect { QuietWaterRefresh: true }
                            && strength > WetEffect.IgnitionLimit && !CombatHistory.Active;
                        if (longer || stronger && !upkeep)
                            RecordStatus(existing, source, stronger ? CombatHistory.StatusChange.Stronger :
                                CombatHistory.StatusChange.Longer, priorArmor, afterCommit);
                        if (!alreadyActive) NotifyStatusOnset(existing, zone, afterCommit);
                        return true; // stacking handled, don't add duplicate
                    }
                }
            }

            if (effect is PoisonedEffect poison) poison.DamageSource = source;
            if (effect is BleedingEffect bleed) bleed.DamageSource = source;
            if (effect is AcidicEffect acid) acid.DamageSource = source;
            if (effect is ElectrifiedEffect shock) shock.DamageSource = source;
            effect.Owner = ParentEntity;

            // Mark the effect as "applied while this owner is the active
            // turn-taker" — true only when TurnManager's CurrentActor is
            // this entity. The first OnTurnEnd will skip this effect and
            // clear the flag, so an effect applied mid-action survives
            // the apply turn rather than evaporating in the very EndTurn
            // that follows.
            //
            // Why query TurnManager.CurrentActor instead of tracking a
            // local "_isOwnerActing" flag: StatusEffectsPart is lazily
            // created by EnsureStatusEffectsPart on the FIRST effect
            // application. If a player's first-ever effect comes from a
            // trap (no prior poison/buff/etc.), the part doesn't exist
            // when ProcessUntilPlayerTurn fires BeginTakeAction — so a
            // local flag would never get set. CurrentActor is the
            // canonical "who's acting" source on the TurnManager itself
            // and is always correct regardless of part-creation order.
            //
            // Coverage:
            //   - Trap step (player stepping during own turn):
            //       CurrentActor == player == ParentEntity → JustApplied=true ✓
            //   - On-hit melee (attacker A hits defender B):
            //       CurrentActor == A, ParentEntity == B → JustApplied=false ✓
            //   - AOE spell (caster C hits enemy E):
            //       CurrentActor == C, ParentEntity == E → JustApplied=false ✓
            //   - Self tonic on own turn:
            //       CurrentActor == player == ParentEntity → JustApplied=true ✓
            //   - Standalone test or no TurnManager:
            //       Active == null → JustApplied=false (legacy behavior) ✓
            var tm = TurnManager.Active;
            effect.JustApplied = tm != null && tm.CurrentActor == ParentEntity;

            beforeChange?.Invoke();
            try
            {
                if (!effect.Apply(ParentEntity)) return false;
                _effects.Add(effect);
                effect.Applied(ParentEntity);
            }
            finally { afterChange?.Invoke(); }

            // D2.1 diag hook (Docs/D2-HOOKS-PLAN.md §4 D2.1).
            // Position mirror of D1.2's OnRemove hook in RemoveEffectAt:
            // fires AFTER `effect.Applied(ParentEntity)` (which calls
            // effect.OnApply → MessageLog.Add) and BEFORE SendApplied
            // (which fires the EffectApplied event), so the buffer
            // ordering is [user-visible message] → [diag record] →
            // [downstream listeners]. Symmetric with OnRemove which is
            // [user-visible message] → [diag record] → [SendRemoved].
            //
            // Stack branch at line ~70 returns BEFORE reaching here, so
            // re-application of an already-active effect type does not
            // double-emit (counter-checked by
            // StackingReApplication_DoesNotEmitSecondOnApplyRecord).
            if (Diag.IsChannelEnabled("effect"))
            {
                Diag.Record(
                    category: "effect",
                    kind: "OnApply",
                    target: ParentEntity,
                    actor: source,
                    payload: new
                    {
                        effect = effect.GetType().Name,
                        duration = effect.Duration,
                        justApplied = effect.JustApplied,
                        forced = forced
                    });
            }

            RecordStatus(effect, source, CombatHistory.StatusChange.New, priorArmor, afterCommit);
            SendApplied(effect, source, zone, forced);
            if (!alreadyActive) NotifyStatusOnset(effect, zone, afterCommit);
            return true;
        }

        private void RecordStatus(Effect effect, Entity source, CombatHistory.StatusChange change, int armor, Action<Action> afterCommit)
        {
            if (afterCommit != null)
            {
                afterCommit(() => RecordStatus(effect, source, change, armor, null));
                return;
            }
            if (!CombatHistory.Active && CombatHistory.Seen(source) && CombatHistory.Seen(ParentEntity)
                && effect is BleedingEffect)
            {
                using var action = CombatHistory.Begin(CombatHistory.Name(source) + (change == CombatHistory.StatusChange.Stronger ? " worsened bleeding" : " caused bleeding"));
                CombatHistory.Status(ParentEntity, effect, change, armor);
            }
            else CombatHistory.Status(ParentEntity, effect, change, armor);
        }

        private bool HasActiveEffect(Effect incoming)
        {
            for (int i = 0; i < _effects.Count; i++)
                if (_effects[i].SharesStatusWith(incoming) && _effects[i].Duration != 0
                    && _effects[i].Owner == ParentEntity) return true;
            return false;
        }

        // A paid action can still roll back after the effect takes hold. Only
        // the floating word waits. Gameplay and lifecycle events stay immediate.
        private void NotifyStatusOnset(Effect effect, Zone zone, Action<Action> afterCommit)
        {
            if (afterCommit == null) TryNotifyStatusOnset(effect, zone);
            else afterCommit(DeferredStatusOnset(effect, zone));
        }

        private Action DeferredStatusOnset(Effect effect, Zone zone)
            => () => TryNotifyStatusOnset(effect, zone);

        private void TryNotifyStatusOnset(Effect effect, Zone zone)
        {
            // Application callbacks and lifecycle listeners may immediately cure,
            // expire or remove the status/owner. Describe only the surviving state.
            var owner = ParentEntity;
            if (owner == null || !owner.Parts.Contains(this) || effect.Owner != owner
                || effect.Duration == 0 || !_effects.Contains(effect)
                || !owner.HasTag("Creature") || owner.GetStatValue("Hitpoints") <= 0) return;
            string label = effect.DisplayName;
            if (string.IsNullOrWhiteSpace(label)) return;
            label = label.Trim();
            label = char.ToUpperInvariant(label[0]) + label.Substring(1);
            AsciiFxBus.EmitEventText(zone ?? owner.SpatialZone, owner, label,
                effect.IsOfType(Effect.TYPE_NEGATIVE) ? "&R" : "&C");
        }

        /// <summary>
        /// Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D8. Shared emission
        /// for ApplyEffectInternal's 2 pre-apply reject gates
        /// (CanBeAppliedTo / CheckBeforeApply), distinguished by `reason`.
        /// </summary>
        private void EmitApplyEffectRejectedDiag(Effect effect, Entity source, bool forced, string reason)
        {
            if (!Diag.IsChannelEnabled("effect")) return;
            Diag.Record(
                category: "effect",
                kind: "ApplyEffectRejected",
                target: ParentEntity,
                actor: source,
                payload: new { effect = effect.GetType().Name, reason = reason, forced = forced });
        }

        /// <summary>
        /// Remove the first effect of type T. Calls OnRemove.
        /// Returns true if an effect was found and removed.
        /// </summary>
        public bool RemoveEffect<T>() where T : Effect
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i] is T)
                {
                    // Public RemoveEffect → caller is doing external removal
                    // (cure spell, dispel mutation, etc.). Tag the cause so the
                    // EffectRemoved event distinguishes it from save-success
                    // and duration-tick exits.
                    _effects[i].LastRemovalCause = Effect.CAUSE_EXTERNAL;
                    RemoveEffectAt(i);
                    return true;
                }
            }
            return false;
        }

        public bool RemoveEffect(Type effectType)
        {
            if (effectType == null)
                return false;

            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i].GetType() == effectType)
                {
                    _effects[i].LastRemovalCause = Effect.CAUSE_EXTERNAL;
                    RemoveEffectAt(i);
                    return true;
                }
            }
            return false;
        }

        public bool RemoveEffect(Predicate<Effect> filter)
        {
            if (filter == null)
                return false;

            for (int i = 0; i < _effects.Count; i++)
            {
                if (filter(_effects[i]))
                {
                    _effects[i].LastRemovalCause = Effect.CAUSE_EXTERNAL;
                    RemoveEffectAt(i);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Remove a specific effect instance. Calls OnRemove.
        /// </summary>
        public bool RemoveEffect(Effect effect)
        {
            int index = _effects.IndexOf(effect);
            if (index < 0)
                return false;
            effect.LastRemovalCause = Effect.CAUSE_EXTERNAL;
            RemoveEffectAt(index);
            return true;
        }

        internal bool RemoveEffectWithReceipt(Effect effect, Action beforeChange, Action afterChange)
        {
            int index = _effects.IndexOf(effect);
            if (index < 0) return false;
            beforeChange?.Invoke();
            effect.LastRemovalCause = Effect.CAUSE_EXTERNAL;
            RemoveEffectAt(index, afterChange);
            return true;
        }

        public bool HasEffect<T>() where T : Effect
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i] is T)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// True when any active effect would block the owner from acting
        /// (AllowAction returns false). Used by InputHandler to detect
        /// the "frozen / stunned / paralyzed" state and route failed
        /// player-input moves through the turn advancer instead of
        /// ignoring them.
        /// </summary>
        public bool IsActionBlocked()
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                if (!_effects[i].AllowAction(ParentEntity))
                    return true;
            }
            return false;
        }

        internal bool CanActWhileHeld()
        {
            for (int i = 0; i < _effects.Count; i++)
                if (_effects[i].HoldsInPlace(ParentEntity)) return !IsActionBlocked();
            return false;
        }

        public T GetEffect<T>() where T : Effect
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                if (_effects[i] is T typed)
                    return typed;
            }
            return null;
        }

        public IReadOnlyList<Effect> GetAllEffects() => _effects;

        public BodyAffliction GetBodyAfflictions()
        {
            var result = BodyAffliction.None;
            foreach (Effect effect in _effects)
            {
                if (ReferenceEquals(effect.Owner, ParentEntity)
                    && (effect.Duration > 0 || effect.Duration == Effect.DURATION_INDEFINITE))
                    result |= effect.BodyMotion;
            }
            return result;
        }

        public int EffectCount => _effects.Count;

        public void RestoreEffectsForLoad(List<Effect> effects)
        {
            _effects.Clear();
            if (effects == null)
                return;

            for (int i = 0; i < effects.Count; i++)
            {
                Effect effect = effects[i];
                // Older water reactions could save a spent flame. Discard it
                // before rebuilding auras or accepting a new ignition, without
                // replaying removal events or changing any other saved effect.
                if (effect == null || (effect is BurningEffect fire && fire.Spent))
                    continue;

                effect.Owner = ParentEntity;
                _effects.Add(effect);
            }
        }

        // Inventory rollback restores only the removed object, preserving unrelated
        // effects added by callbacks. Its part-specific undo restores penalties.
        internal void RestoreRemovedEffectForInventoryUndo(Effect effect, int index)
        {
            if (effect == null || _effects.Contains(effect)) return;
            effect.Owner = ParentEntity;
            _effects.Insert(Math.Max(0, Math.Min(index, _effects.Count)), effect);
        }

        // Inverse of RestoreRemovedEffectForInventoryUndo. The enlisted receipt
        // restores the intrinsic stat shift; do not apply OnRemove a second time.
        internal void RemoveAddedEffectForInventoryUndo(Effect effect)
        {
            if (effect == null || !_effects.Remove(effect)) return;
            effect.Owner = null;
            TryStopAura(effect);
        }

        public override void OnAfterLoad(SaveReader reader)
        {
            // Resolve the entity's current zone so IAuraProvider effects can
            // re-emit their visual auras after a save/load. BrainPart owns
            // CurrentZone post-load (LoadBrainPart line ~1452 calls FindZone);
            // entities without a brain (rare for status-effect targets) fall
            // back to the active zone from the SaveReader. Without this, a
            // poisoned/smoldering NPC would load with the effect mechanically
            // intact but no visual cue — caught by
            // SaveSystemAdversarialTests.Adv_PoisonedNpc_VisualAuraResumes_AfterSaveLoad.
            Zone zone = ParentEntity?.GetPart<BrainPart>()?.CurrentZone
                ?? reader?.ZoneManager?.ActiveZone;

            for (int i = 0; i < _effects.Count; i++)
            {
                _effects[i].Owner = ParentEntity;
                TryStartAura(_effects[i], zone);
            }
        }

        /// <summary>
        /// Remove all effects, calling OnRemove on each. The removal cause
        /// defaults to CAUSE_EXTERNAL (a full strip is an outside act — the
        /// cure-all tonic path); death cleanup passes CAUSE_OWNER_DIED.
        /// Without an explicit cause these removals inherited the field's
        /// duration_expired default, making corpse-stripped effects
        /// masquerade as natural expiries in the diag stream (live
        /// forensics finding, 2026-07-19).
        /// </summary>
        public void RemoveAllEffects(string cause = Effect.CAUSE_EXTERNAL)
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                _effects[i].LastRemovalCause = cause;
                RemoveEffectAt(i);
            }
        }

        /// <summary>
        /// Get the highest-priority render color override from active effects.
        /// Returns null if no effect overrides color.
        /// First effect with a non-null override wins.
        /// </summary>
        public string GetRenderColorOverride()
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                string color = _effects[i].GetRenderColorOverride();
                if (color != null)
                    return color;
            }
            return null;
        }

        public bool OwnsInventoryReceipt(string command)
            => command?.StartsWith(FairWeatherDryingPart.PackPrefix, System.StringComparison.Ordinal) == true
                && ParentEntity?.GetPart<StatusEffectsPart>() == this;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions" && GetEffect<WetEffect>() != null)
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    FairWeatherDryingPart.FromPack(ParentEntity, actor, zone), true, packSource: this);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(ParentEntity, e, packSource: this))
            {
                e.Handled = true;
                return false;
            }
            if (e.ID == "BeginTakeAction")
                return HandleBeginTakeAction(e);

            // Back-compat: some systems still drive effect start-of-turn on TakeTurn.
            if (e.ID == "TakeTurn")
            {
                if (e.GetParameter<bool>("BeginTakeActionProcessed"))
                    return true;
                return HandleBeginTakeAction(e);
            }

            // Block movement when any active effect denies action. Defense in
            // depth against paths that call MovementSystem.TryMove directly
            // (e.g. InputHandler's player-move path) without first going
            // through the TurnManager's BeginTakeAction gate.
            //
            // Without this, a frozen player could still press a direction
            // key and move — the "X is frozen and cannot act!" log from
            // HandleBeginTakeAction would appear on their skipped turn,
            // but the next input frame would slip through because
            // BeforeMove has no AllowAction consultation upstream.
            if (e.ID == "BeforeMove")
                return HandleBeforeMove(e);

            if (e.ID == "AfterMove")
            {
                var hold = GetEffect<GrappledEffect>();
                hold?.CheckContact(ParentEntity, hold.FindGrappler(ParentEntity));
                PlayerSeatService.AfterMovement(ParentEntity);
                EquipmentBraceEffect.CancelOnMovement(ParentEntity);
                return true;
            }

            if (e.ID == "EndTurn")
            {
                HandleEndTurn(e);
                return true;
            }

            if (e.ID == "BeforeTakeDamage")
            {
                HandleBeforeTakeDamage(e);
                return true;
            }

            if (e.ID == "TakeDamage")
            {
                if (ParentEntity.HasTag("Player")) RemoveEffect<SittingEffect>();
                HandleTakeDamage(e);
                return true;
            }

            if (e.ID == "Died")
            {
                RemoveAllEffects(Effect.CAUSE_OWNER_DIED);
                return true;
            }

            if (e.ID == "Render")
                return HandleRender(e);

            return true;
        }

        private bool HandleBeforeMove(GameEvent e)
        {
            // Movement-only blocking is via AllowMovement; full action-
            // blocking via AllowAction (its default makes AllowMovement
            // return AllowAction's result, so existing effects like
            // Stunned/Frozen continue to block movement without changes).
            // RootedEffect overrides AllowMovement => false but leaves
            // AllowAction at its true default — actor can still attack
            // / cast / use abilities, just not change cells.
            //
            // Full action blocks already log at BeginTakeAction. Roots
            // pass that gate, so explain a refused step even after loading.
            for (int i = 0; i < _effects.Count; i++)
            {
                if (!_effects[i].AllowMovement(ParentEntity))
                {
                    if (_effects[i] is RootedEffect root && ParentEntity.HasTag("Player") && !IsActionBlocked())
                        root.ExplainHold(ParentEntity);
                    e.Handled = true;
                    return false;
                }
            }
            return true;
        }

        private bool HandleBeginTakeAction(GameEvent e)
        {
            // Fire OnTurnStart FIRST so damage-tick effects (poison, burn,
            // bleed, acidic, electrified) deal their per-turn damage BEFORE
            // the action-block check. Bodily processes don't pause for
            // mental effects — bleeding still bleeds while you're stunned.
            //
            // Pre-fix, BearTrap's Stun(1) + Bleeding pairing gave the
            // player NO visible feedback during the stunned turn (no
            // "takes X bleed damage" message), making bleeding appear
            // to never tick. Players reported "bleeding finishes the
            // same turn it gets applied" — actually it was still active
            // but ticked silently. This restores the expected roguelike
            // semantic: damage-tick effects always tick at start of turn,
            // and the action-block check only governs whether the entity
            // can take a willed action (move/attack).
            TickEffects(e, atEnd: false);

            // After damage ticks, check if any effect blocks the action
            // (stun, freeze, paralysis). If so, log the skipped-turn
            // message and return false so TurnManager skips the actor's
            // willed action. The damage ticks above have already fired.
            for (int i = 0; i < _effects.Count; i++)
            {
                if (!_effects[i].AllowAction(ParentEntity))
                {
                    string subject = ParentEntity.HasTag("Player") ? "You are " : ParentEntity.GetDisplayName() + " is ";
                    if (CombatHistory.Seen(ParentEntity))
                    {
                        var cause = _effects[i];
                        string actor = CombatHistory.Name(ParentEntity);
                        using var lost = CombatHistory.Begin(actor + (ParentEntity.HasTag("Player") ? " lose a turn" : " loses a turn"));
                        CombatHistory.Add(CombatChange.LostTurn, cause.DisplayName, actor);
                        CombatHistory.ExplainOrigins(cause, actor);
                    }
                    MessageLog.AddObserved(ParentEntity, subject + _effects[i].DisplayName + " and cannot act!");
                    // A one-turn disable may expire before the victim acts.
                    ParentEntity.GetPart<GrapplePart>()?.ReleaseHolds();
                    e.Handled = true;
                    return false;
                }
            }

            return true;
        }

        // Waking can remove sleep, the damaging effect itself and other
        // statuses through removal callbacks. Visit each starting effect at
        // most once, newest first. A new arrival waits until the next pass.
        private void TickEffects(GameEvent e, bool atEnd)
        {
            if (_effects.Count == 0) return;
            if (_effects.Count == 1)
            {
                Tick(_effects[0], e, atEnd);
                return;
            }

            var pending = UnityEngine.Pool.ListPool<Effect>.Get();
            try
            {
                pending.AddRange(_effects);
                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    var effect = pending[i];
                    // Usual case is the same slot. Recheck membership after
                    // a shift, including when an earlier callback cleared it.
                    if ((i < _effects.Count && _effects[i] == effect) || _effects.Contains(effect))
                        Tick(effect, e, atEnd);
                }
            }
            finally { UnityEngine.Pool.ListPool<Effect>.Release(pending); }
        }

        private void Tick(Effect effect, GameEvent e, bool atEnd)
        {
            if (!atEnd)
            {
                var previous = CombatHistory.Ticking;
                try { CombatHistory.Ticking = effect; effect.OnTurnStart(ParentEntity, e); }
                finally { CombatHistory.Ticking = previous; }
            }
            // Do not spend a turn of an effect applied during this same action.
            else if (effect.JustApplied) effect.JustApplied = false;
            else effect.OnTurnEnd(ParentEntity, e);
        }

        private void HandleEndTurn(GameEvent e)
        {
            TickEffects(e, atEnd: true);

            // Clean up expired effects
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                if (i < _effects.Count && _effects[i].Duration == 0)
                    RemoveEffectAt(i);
            }
        }

        private void HandleTakeDamage(GameEvent e)
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                if (i < _effects.Count)
                    _effects[i].OnTakeDamage(ParentEntity, e);
            }
        }

        /// <summary>
        /// Tier 2.4: route Phase F's <c>BeforeTakeDamage</c> event to per-effect
        /// dispatch. Each effect's <see cref="Effect.OnBeforeTakeDamage"/>
        /// observes (and may mutate) the incoming <see cref="Damage"/> before
        /// resistance and HP decrement. Iterates oldest-first since the
        /// mutation order is "all effects had a turn"; reverse-iteration would
        /// give newer effects a less direct view of the damage.
        /// </summary>
        private void HandleBeforeTakeDamage(GameEvent e)
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                _effects[i].OnBeforeTakeDamage(ParentEntity, e);
            }
        }

        private bool HandleRender(GameEvent e)
        {
            for (int i = 0; i < _effects.Count; i++)
            {
                if (!_effects[i].Render(e))
                    return false;
            }

            string effectColor = GetRenderColorOverride();
            if (!string.IsNullOrEmpty(effectColor))
                e.SetParameter("ColorString", effectColor);

            return true;
        }

        private void RemoveEffectAt(int index, Action afterChange = null)
        {
            Effect effect = _effects[index];
            _effects.RemoveAt(index);
            try { effect.Remove(ParentEntity); }
            finally { afterChange?.Invoke(); }

            // Diag hook (D1.2): record the OnRemove with effect type, final
            // duration, and the cause string set by the caller (one of
            // CAUSE_DURATION_EXPIRED / CAUSE_SAVE_SUCCEEDED / CAUSE_EXTERNAL).
            // Read BEFORE we null effect.Owner so the payload sees a coherent
            // effect-state snapshot. Hook is a no-op when the "effect"
            // channel is disabled (default-on per AI-OBSERVABILITY.md §3).
            if (Diag.IsChannelEnabled("effect"))
            {
                Diag.Record(
                    category: "effect",
                    kind: "OnRemove",
                    target: ParentEntity,
                    payload: new
                    {
                        effect = effect.GetType().Name,
                        duration = effect.Duration,
                        cause = effect.LastRemovalCause
                    });
            }

            if (effect.HistoryOrigins != null && effect.HistoryGeneration == CombatHistory.Generation
                && effect.LastRemovalCause != Effect.CAUSE_OWNER_DIED && !effect.SpentByRite
                && afterChange == null && CombatHistory.Seen(ParentEntity))
            {
                var who = CombatHistory.Name(ParentEntity);
                using var end = CombatHistory.Begin(who + "  /  Recovery");
                string ended = effect is BleedingEffect && effect.LastRemovalCause == Effect.CAUSE_SAVE_SUCCEEDED
                    ? "Bleeding stopped naturally" : CombatHistory.Capital(effect.DisplayName) + " ended";
                CombatHistory.Add(CombatChange.Ended, ended, who);
                CombatHistory.ExplainOrigins(effect, who);
            }
            effect.Owner = null;
            SendRemoved(effect);
        }

        private bool CheckBeforeApply(Effect effect, Entity source, bool forced)
        {
            var before = GameEvent.New(forced ? "BeforeForceApplyEffect" : "BeforeApplyEffect");
            before.SetParameter("Target", (object)ParentEntity);
            before.SetParameter("Effect", (object)effect);
            before.SetParameter("EffectType", effect.ClassName);
            before.SetParameter("Forced", forced);
            if (source != null)
                before.SetParameter("Source", (object)source);

            return ParentEntity.FireEventAndRelease(before);
        }

        private void SendApplied(Effect effect, Entity source, Zone zone, bool forced)
        {
            if (forced)
            {
                var forceApplied = GameEvent.New("EffectForceApplied");
                forceApplied.SetParameter("Target", (object)ParentEntity);
                forceApplied.SetParameter("Effect", (object)effect);
                forceApplied.SetParameter("EffectType", effect.ClassName);
                forceApplied.SetParameter("Forced", true);
                if (source != null)
                    forceApplied.SetParameter("Source", (object)source);
                ParentEntity.FireEventAndRelease(forceApplied);
            }

            var applied = GameEvent.New("EffectApplied");
            applied.SetParameter("Target", (object)ParentEntity);
            applied.SetParameter("Effect", (object)effect);
            applied.SetParameter("EffectType", effect.ClassName);
            applied.SetParameter("Forced", forced);
            if (source != null)
                applied.SetParameter("Source", (object)source);
            ParentEntity.FireEventAndRelease(applied);

            TryStartAura(effect, zone);
        }

        private void SendRemoved(Effect effect)
        {
            var removed = GameEvent.New("EffectRemoved");
            removed.SetParameter("Target", (object)ParentEntity);
            removed.SetParameter("Effect", (object)effect);
            removed.SetParameter("EffectType", effect.ClassName);
            // Cause: "duration_expired" by default; effects with save-based
            // recovery overwrite Effect.LastRemovalCause before setting
            // Duration=0; public RemoveEffect overloads set CAUSE_EXTERNAL.
            removed.SetParameter("Cause", effect.LastRemovalCause);
            ParentEntity.FireEventAndRelease(removed);

            TryStopAura(effect);
        }

        private void TryStartAura(Effect effect, Zone zone)
        {
            if (effect == null || zone == null || ParentEntity == null)
                return;

            if (effect is IAuraProvider aura)
                AsciiFxBus.StartAura(zone, ParentEntity, aura.GetAuraTheme());
        }

        private void TryStopAura(Effect effect)
        {
            if (effect == null || ParentEntity == null)
                return;

            if (effect is IAuraProvider aura)
                AsciiFxBus.StopAura(ParentEntity, aura.GetAuraTheme());
        }
    }
}
