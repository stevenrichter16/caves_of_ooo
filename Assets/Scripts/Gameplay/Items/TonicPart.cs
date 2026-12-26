using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // Preview the same change to BaseValue that a dose or a shared meal
    // actually makes. Penalties can leave HP missing even at the base cap.
    internal static class HealthRestoration
    {
        internal static int Apply(Stat hp, int amount)
        {
            if (amount <= 0) return 0;
            int before = hp.Value;
            hp.BaseValue = (int)Math.Min(hp.Max, (long)hp.BaseValue + amount);
            return hp.Value - before;
        }

        internal static bool TryRange(Stat hp, string roll, out int low, out int high)
        {
            low = high = 0;
            if (hp == null || string.IsNullOrEmpty(roll)
                || !DiceRoller.TryGetHealingRange(roll, out int min, out int max)) return false;
            low = Apply(new Stat(hp), min);
            high = Apply(new Stat(hp), max);
            return true;
        }
    }

    /// <summary>
    /// Consumable tonic/potion item. Mirrors Qud's Tonic part.
    /// Declares an "Apply" inventory action. When applied, fires ApplyTonic event
    /// on the item for sub-parts to handle, after spending one carried unit.
    /// Blueprint params: Effect (string tag), Duration (turns), Healing (dice),
    /// Message (flavor text), Drink (if true, uses "drink" instead of "apply").
    /// </summary>
    public class TonicPart : Part, IInventoryActionReceiptOwner, IFoodServing
    {
        internal const string ApplyCommand = "ApplyTonic";
        public override string Name => "Tonic";
        public bool OwnsInventoryReceipt(string command) => GroundFoodEating.IsCommand(command);

        /// <summary>Effect tag applied to the actor (e.g., "Regeneration", "SpeedBoost").</summary>
        public string Effect = "";

        /// <summary>Duration in turns for the effect. 0 = instant.</summary>
        public int Duration = 0;

        /// <summary>Instant healing dice (e.g., "4d4"). Applied immediately on use.</summary>
        public string Healing = "";

        /// <summary>Stat boost applied for Duration turns (e.g., "Strength:4").</summary>
        public string StatBoost = "";

        /// <summary>Flavor text shown when consumed.</summary>
        public string Message = "";

        /// <summary>If true, UI says "drink" instead of "apply".</summary>
        public bool Drink = false;
        public bool PreparedFood;
        // Existing and shop-bought tonics come in the standard four-unit flask.
        public string EmptyVesselBlueprint = "TonicFlask";

        public override void OnAfterLoad(SaveReader reader)
        {
            // Older burn salves inherited the parent tonic's drinking action.
            if (ParentEntity?.BlueprintName == "BurnSalve") Drink = false;
        }

        internal EntityFactory VesselFactory(Zone zone) =>
            ParentEntity?.ContentFactory ?? WorldLocationContext.For(zone)?.Factory ?? MaterialReactionResolver.Factory;

        // A returned bottle is created empty even when shops stock it full.
        // Both Examine and use read the same template. The stock template is shared and read-only.
        internal Blueprint EmptyShellTemplate(EntityFactory factory)
        {
            if (string.IsNullOrEmpty(EmptyVesselBlueprint)) return null;
            var stock = factory?.GetBlueprint(EmptyVesselBlueprint);
            if (stock == null || !stock.Parts.TryGetValue("LiquidVessel", out var vessel)) return null;
            if (stock.Parts.TryGetValue("Stacker", out var stack) && stack.TryGetValue("StackCount", out var count)
                && (!int.TryParse(count, out int units) || units != 1)) return null;

            int capacity = LiquidVesselPart.DefaultCapacity;
            int volume = 0;
            if (vessel.TryGetValue("Capacity", out var cap) && !int.TryParse(cap, out capacity)) return null;
            if (vessel.TryGetValue("Volume", out var fill) && !int.TryParse(fill, out volume)) return null;
            if (capacity <= 0 || volume < 0 || volume > capacity) return null;

            vessel.TryGetValue("LiquidId", out var liquid);
            if (volume == 0) return string.IsNullOrEmpty(liquid) ? stock : null;
            if (!stock.Tags.ContainsKey("ReturnEmptyAfterBrewing") || string.IsNullOrWhiteSpace(liquid)) return null;
            return stock.WithPartParameters("LiquidVessel", new Dictionary<string, string>(vessel)
            {
                ["Volume"] = "0",
                ["LiquidId"] = ""
            });
        }

        internal bool TryPrepareEmptyVessel(Zone zone, out Entity empty)
        {
            empty = null;
            if (!Drink || IsPreparedFood) return true;
            var factory = VesselFactory(zone);
            var shell = EmptyShellTemplate(factory);
            if (shell == null) return false;
            empty = factory.CreateEntity(shell);
            if (!BrewingService.EmptyVessel(empty) || (empty.GetPart<StackerPart>()?.StackCount ?? 1) != 1) return false;
            if (ParentEntity.HasTag("NoTrade")) empty.SetTag("NoTrade");
            return true;
        }

        internal static void ReturnEmptyVessel(InventoryPart pack, Entity empty)
        {
            // Its bottle was already being carried, including in an overweight pack.
            if (empty == null || !pack.AddCraftedUnit(empty, out _)) return;
            if (pack.ParentEntity?.HasTag("Player") == true)
                MessageLog.Add("Returned to pack: " + InventoryPart.GetUnitDisplayName(empty) + ".");
        }

        // Giving a dose uses the helper's stock. Only a committed treatment
        // makes the empty vessel available for the next brew.
        internal bool StageTreatmentVessel(Zone zone, InventoryPart pack, InventoryTransaction transaction)
        {
            var item = ParentEntity;
            var expected = (Drink, IsPreparedFood, EmptyVesselBlueprint, item.HasTag("NoTrade"));
            if (!TryPrepareEmptyVessel(zone, out var empty)) return false;
            transaction.BeforeCommit(() => item.GetPart<TonicPart>() == this
                && (Drink, IsPreparedFood, EmptyVesselBlueprint, item.HasTag("NoTrade")) == expected);
            if (empty != null) transaction.AfterCommit(() => ReturnEmptyVessel(pack, empty));
            return true;
        }
        internal bool IsPreparedFood => PreparedFood
            || string.Equals(ParentEntity?.GetPart<BrewItemPart>()?.Form, "Food", StringComparison.OrdinalIgnoreCase);

        string IFoodServing.ServingKey()
        {
            var item = ParentEntity;
            if (!IsPreparedFood || !FoodServing.ValidHealing(Healing) || item.HasPart<LiquidVesselPart>()
                || item.HasPart<WaterskinPart>() || item.GetPart<BrewItemPart>() is { } brew
                    && !string.Equals(brew.Form, "Food", StringComparison.OrdinalIgnoreCase)) return null;
            // The ordinary ApplyTonic event can compose prepared effects from several Parts.
            var effects = item.Parts.Select(part => part switch
            {
                BrewItemPart made => FoodServing.Key(made.Name, made.Form, made.EffectsRaw),
                StatusTonicPart status => FoodServing.Key(status.Name, status.EffectName,
                    status.EffectDuration, status.EffectDamageDice, status.EffectMagnitude),
                CureTonicPart cure => FoodServing.Key(cure.Name, cure.CureEffect),
                _ => null
            }).Where(key => key != null);
            return FoodServing.Key(Name, Effect, Duration, Healing, StatBoost, Message, Drink, PreparedFood,
                string.Join("|", effects));
        }

        void IFoodServing.ApplyPaidServing(Entity actor, Zone zone, Random rng, ConsumptionOrigin origin)
            => ApplyPayload(actor, actor, zone, rng ?? new Random(), true, true, null, origin);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                var actor = e.GetParameter<Entity>("Actor");
                if (actions != null && ParentEntity?.SpatialZone == null && (actor == null
                    || actor.GetPart<InventoryPart>()?.CanConsumeOne(ParentEntity) == true))
                {
                    if (IsPreparedFood)
                        actions.AddAction("Eat", "eat", ApplyCommand, 'e', 20);
                    else if (Drink)
                        actions.AddActionWithHint("Drink", "drink", ApplyCommand, SelfUseHint(actor), 'd', 20);
                    else
                        actions.AddActionWithHint("Apply", "apply", ApplyCommand, SelfUseHint(actor), 'a', 20);
                }
                else if (IsPreparedFood) GroundFoodEating.AddChoice(actor, this, actions);
                return true;
            }

            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (GroundFoodEating.IsCommand(command))
                {
                    e.Handled = GroundFoodEating.TryStage(this, e, command);
                    return !e.Handled;
                }
                if (command != ApplyCommand) return true;

                var actor = e.GetParameter<Entity>("Actor");
                if (actor == null) return true;

                return DoApply(actor, e);
            }

            return true;
        }

        private bool DoApply(Entity actor, GameEvent e)
        {
            if (ParentEntity?.SpatialZone != null) return true;
            var rng = e.GetParameter<Random>("Random") ?? new Random();
            Zone zone = e.GetParameter<Zone>("Zone");
            var transaction = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            if (transaction != null && !transaction.TryClaim(ParentEntity, actor, ApplyCommand)) return true;

            if (!ApplyTo(actor, actor, zone, rng, consumeItem: true, showUseMessage: true, transaction: transaction))
                return true; // Unhandled refusal; false would count as successful dispatch.
            e.Handled = true;
            return false;
        }

        public bool HasThrowablePayload()
        {
            if (IsPreparedFood) return false;
            // BrewItemPart included since M1.3+: a status-effect brew is a
            // shatterable payload exactly like a StatusTonic. Without this,
            // a volatile "Throwable"-form brew landed like an inert rock —
            // latent integration gap caught in the alchemy adversarial
            // sweep (see BrewingAdversarialTests).
            return !string.IsNullOrWhiteSpace(Healing)
                || !string.IsNullOrWhiteSpace(StatBoost)
                || ParentEntity?.GetPart<CureTonicPart>() != null
                || ParentEntity?.GetPart<StatusTonicPart>() != null
                || ParentEntity?.GetPart<BrewItemPart>() != null;
        }

        /// <summary>Apply a tonic payload. Consuming use requires and spends
        /// one unit carried by user before effects; nonconsuming use supports thrown payloads.</summary>
        public bool ApplyTo(
            Entity target,
            Entity user,
            Zone zone = null,
            Random rng = null,
            bool consumeItem = false,
            bool showUseMessage = true,
            InventoryTransaction transaction = null)
        {
            if (target == null)
            {
                InventoryPart.RecordConsumptionRefusal(user, ParentEntity, "missing_target");
                return false;
            }

            if (consumeItem)
            {
                var pack = user?.GetPart<InventoryPart>();
                if (!InventoryPart.CheckCanConsumeOne(user, ParentEntity)) return false;
                if (!TryPrepareEmptyVessel(zone, out var empty) || !InventoryPart.TryConsumeOne(user, ParentEntity))
                    return false;
                if (transaction == null) ReturnEmptyVessel(pack, empty);
                else transaction.AfterCommit(() => ReturnEmptyVessel(pack, empty));
            }

            ApplyPayload(target, user, zone, rng ?? new Random(), consumeItem, showUseMessage, transaction);
            return true;
        }

        internal void ApplyPaidStoredUse(Entity actor, Zone zone)
            => ApplyPayload(actor, actor, zone, new Random(), true, true, null, ConsumptionOrigin.CarriedStorage);

        private void ApplyPayload(Entity target, Entity user, Zone zone, Random rng, bool consumed,
            bool showUseMessage, InventoryTransaction transaction, ConsumptionOrigin origin = ConsumptionOrigin.Pack)
        {
            ApplyHealing(target, rng, consumed, transaction);

            if (!string.IsNullOrEmpty(StatBoost))
                ApplyStatBoost(target, user, zone, transaction);

            var applyEvent = GameEvent.New("ApplyTonic");
            applyEvent.SetParameter("Actor", (object)target);
            applyEvent.SetParameter("Tonic", (object)ParentEntity);
            applyEvent.SetParameter("Effect", Effect);
            applyEvent.SetParameter("Duration", Duration);
            applyEvent.SetParameter("Zone", (object)zone);
            applyEvent.SetParameter("Random", (object)rng);
            applyEvent.SetParameter("Source", (object)user);
            ParentEntity.FireEventAndRelease(applyEvent);

            // W2.3 — any drink pushes dehydration back one stack (the
            // wells cure it outright; a tonic is a mouthful).
            if (Drink && !IsPreparedFood)
                ParchedEffect.ReduceOneStack(target);

            if (showUseMessage)
            {
                string verb = IsPreparedFood ? "eats" : Drink ? "drinks" : "applies";
                // A saved cure message may promise success even after a fresh
                // exposure. The effect reports the result. Flavor text that
                // addresses "you" also cannot describe another actor's dose.
                bool player = target.HasTag("Player");
                bool neutral = !player || ParentEntity.HasPart<CureTonicPart>();
                string subject = player ? "You" : target.GetDisplayName();
                string displayMsg = !neutral && !string.IsNullOrEmpty(Message) ? Message
                    : $"{subject} {verb} {(!neutral && origin == ConsumptionOrigin.Pack ? ParentEntity.GetDisplayName() : InventoryPart.GetUnitDisplayName(ParentEntity))}.";
                MessageLog.AddObserved(target, displayMsg);
            }

            CavesOfOoo.Diagnostics.Diag.Record("event", "TonicApplied", actor: user, target: target,
                payload: new { item = ParentEntity.ID, consumed, healing = Healing, statBoost = StatBoost, fromGround = origin == ConsumptionOrigin.Ground, fromStorage = origin == ConsumptionOrigin.CarriedStorage });
        }

        // A use preview is the immediate gain on this actor, before anyone
        // else acts. Apply the same cap and stat modifiers to disposable copies.
        internal string SelfUseHint(Entity actor)
        {
            var cure = ParentEntity?.GetPart<CureTonicPart>();
            if (cure != null) return cure.UseHint;
            if (IsPreparedFood || actor?.GetStat("Hitpoints") is not Stat hp
                || !HealthRestoration.TryRange(hp, Healing, out int min, out int max)) return null;

            string amount = min == max ? max.ToString() : $"{min}-{max}";
            string hint = max > 0 ? $"Restores {amount} HP now."
                : hp.Value >= hp.Max ? "HP is full." : "No HP gain.";
            if (actor.GetEffect<BleedingEffect>() != null) hint += " Won't stop bleeding.";
            if (ParentEntity?.GetPart<BrewItemPart>()?.GetEffects().Count > 0
                || ParentEntity?.HasPart<StatusTonicPart>() == true || !string.IsNullOrEmpty(StatBoost))
                hint += " Examine for other effects.";
            return hint;
        }

        private void ApplyHealing(Entity target, Random rng, bool consumed, InventoryTransaction transaction)
        {
            if (string.IsNullOrEmpty(Healing))
                return;

            int healed = DiceRoller.Roll(Healing, rng);
            if (healed <= 0)
                return;

            var hp = target.GetStat("Hitpoints");
            if (hp == null)
                return;

            int actual = HealthRestoration.Apply(hp, healed);
            if (CombatHistory.Active && CombatHistory.Seen(target))
            {
                // Thrown doses belong to the throw. Use the same effective HP that
                // HealthRestoration measured, including any temporary modifiers.
                CombatHistory.Add(CombatChange.Healing, "Tonic", CombatHistory.Name(target), hp.Value - actual, hp.Value);
            }
            else if (consumed)
                CombatHistory.HealingItem(target, ParentEntity, IsPreparedFood ? "eat" : Drink ? "drink" : "apply",
                    hp.Value - actual, hp.Value, transaction);
            if (actual > 0)
                MessageLog.AddObserved(target, $"{target.GetDisplayName()} heals {actual} HP.");
        }

        private void ApplyStatBoost(Entity target, Entity source, Zone zone, InventoryTransaction transaction)
        {
            // Format: "StatName:Amount" (e.g., "Strength:4")
            int colon = StatBoost.IndexOf(':');
            if (colon < 0) return;

            string statName = StatBoost.Substring(0, colon);
            if (!int.TryParse(StatBoost.Substring(colon + 1), out int amount)) return;

            var stat = target.GetStat(statName);
            if (stat == null) return;

            if (Duration > 0)
            {
                int duration = Duration;
                Action apply = () =>
                {
                    if (!CombatSystem.IsDeathHandled(target) && target.GetStatValue("Hitpoints", 1) > 0)
                        target.ApplyEffect(new TonicStatSurgeEffect(statName, amount, duration), source, zone);
                };
                if (transaction != null) transaction.AfterCommit(apply);
                else apply();
                return;
            }
            stat.Boost += amount;
            MessageLog.AddObserved(target, $"{target.GetDisplayName()} feels a surge of {statName}!");
        }

    }
}
