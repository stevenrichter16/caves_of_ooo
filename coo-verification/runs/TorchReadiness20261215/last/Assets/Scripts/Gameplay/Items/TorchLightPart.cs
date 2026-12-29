using System;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>A controlled tool flame, separate from destructive BurningEffect.
    /// Stowed torches keep state; equipped/loose torches consume existing fuel.</summary>
    public sealed class TorchLightPart : Part, IInventoryActionReceiptOwner
    {
        public override string Name => "TorchLight";
        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<TorchLightPart>() == this
            && (PortableKindling.OwnsReceipt(ParentEntity, command) || PublicLampWicks.Owns(command));
        public const string LightCommand = "LightTorch", ExtinguishCommand = "ExtinguishTorch";
        internal static bool IsLightCommand(string command) => command == LightCommand
            || command?.StartsWith(LightCommand + "|", StringComparison.Ordinal) == true;
        // Preserve the direct command for ordinary callers. A player who saw a
        // free fire or a particular tool must never silently pay with another.
        private string Quote(Entity source) => LightCommand + "|" + Uri.EscapeDataString(ParentEntity.ID)
            + "|" + Uri.EscapeDataString(source.ID) + "|" + source.GetPart<FlintStrikerPart>()?.Strikes;
        public float LightTemperature = 450f;

        /// <summary>Read-only controlled tool flame, distinct from destructive
        /// BurningEffect. Shares the persistence rule used by the normal tick.</summary>
        public bool ControlledFlameActive
        {
            get
            {
                var owner = ParentEntity; var light = owner?.GetPart<LightSourcePart>();
                var fuel = owner?.GetPart<FuelPart>(); var thermal = owner?.GetPart<ThermalPart>();
                return owner?.GetPart<TorchLightPart>() == this && light?.ParentEntity == owner && light.Enabled
                    && fuel?.ParentEntity == owner && thermal?.ParentEntity == owner
                    && Finite(thermal.Temperature) && Finite(thermal.FlameTemperature)
                    && CanSustainFlame(fuel, thermal);
            }
        }

        private bool CanSustainFlame(FuelPart fuel, ThermalPart thermal) => UsableFuel(fuel)
            && !ParentEntity.HasEffect<FrozenEffect>() && ParentEntity.GetEffect<WetEffect>()?.SuppressesIgnition != true
            && !(thermal.Temperature < thermal.FlameTemperature);

        public override bool HandleEvent(GameEvent e)
        {
            if ((e.ID == "EffectApplied" || e.ID == "EffectRemoved") && e.GetParameter<Entity>("Target") == ParentEntity)
            {
                // Wet/frozen suppression changes controlled-flame appearance
                // immediately, before the next material tick can extinguish it.
                var effect = e.GetParameter<Effect>("Effect");
                if (effect is BurningEffect || effect is WetEffect || effect is FrozenEffect) InvalidateLooseCell();
            }
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                PortableKindling.AddActions(actor, ParentEntity, actor?.SpatialZone, e.GetParameter<InventoryActionList>("Actions"));
                PublicLampWicks.AddActions(actor, ParentEntity, e.GetParameter<InventoryActionList>("Actions"));
                AddFlameAction(actor, e.GetParameter<InventoryActionList>("Actions"));
            }
            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (PublicLampWicks.Owns(command))
                {
                    if (PublicLampWicks.LightTorch(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"),
                        command, e.GetParameter<InventoryTransaction>("InventoryTransaction")))
                    { e.Handled = true; return false; }
                    return true;
                }
                if (command != null && command.StartsWith(FireStarting.TorchCellPrefix, StringComparison.Ordinal))
                {
                    if (TryLightCell(e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone"), command, e.GetParameter<InventoryTransaction>("InventoryTransaction")))
                    { e.Handled = true; return false; }
                    return true;
                }
                if (IsLightCommand(command) || command == ExtinguishCommand)
                {
                    if (TryAct(e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone"), command,
                        e.GetParameter<InventoryTransaction>("InventoryTransaction")))
                    { e.Handled = true; return false; }
                }
            }
            if (e.ID == "EndTurn" && ParentEntity.SpatialZone != null)
                Tick(ParentEntity.SpatialZone);
            return true;
        }

        /// <summary>Exactly one turn tick for an actual equipped or loose torch.
        /// Fuel drives the controlled flame, with no damage to the tool or bearer.</summary>
        internal void Tick(Zone zone)
        {
            var light = ParentEntity.GetPart<LightSourcePart>();
            var fuel = ParentEntity.GetPart<FuelPart>();
            var thermal = ParentEntity.GetPart<ThermalPart>();
            if (light?.Enabled != true || fuel == null || thermal == null) return;
            if (!CanSustainFlame(fuel, thermal))
            { Extinguish(null); return; }
            // Destructive fire already draws fuel in BeginTakeAction. Preserve
            // its normal damage/heat rules rather than burning the same fuel twice.
            if (ParentEntity.HasEffect<BurningEffect>()) return;
            var consume = GameEvent.New("ConsumeFuel");
            consume.SetParameter("Intensity", (object)1f);
            ParentEntity.FireEventAndRelease(consume);
            if (!UsableFuel(fuel)) Extinguish(null);
            else thermal.Temperature = Math.Max(LightTemperature, thermal.FlameTemperature);
        }

        private void AddFlameAction(Entity actor, InventoryActionList actions)
        {
            var zone = actor?.SpatialZone;
            if (actions == null || zone == null) return;
            bool lit = ParentEntity.GetPart<LightSourcePart>()?.Enabled == true;
            if (!CanTend(actor, zone, true)) return;
            string name = InventoryPart.GetUnitDisplayName(ParentEntity);
            if (lit)
            {
                actions.AddAction("Extinguish", "extinguish " + name, ExtinguishCommand, 'l', 15);
                return;
            }

            string label = "light " + name;
            if (!CanReach(actor, zone))
            {
                actions.AddDisabled("Light", label, "hold_light", "Hold it or place it on the ground beside you to light it.", 'l', 15);
                return;
            }
            var (code, reason) = LightingRefusal(actor, zone, out var source);
            if (code == "no_fire" && actions.Actions.Exists(a => !a.IsDisabled
                && (a.Name == "KindleFuel" || a.Name == "LightTorchAtWick"))) return;
            if (source?.SpatialZone == zone) label += " at nearby fire";
            else if (source != null) label += " with " + IgnitionSources.Label(source);
            var row = reason == null ? actions.AddAction("Light", label, Quote(source), 'l', 15, time: ActionTime.OneAction)
                : actions.AddDisabled("Light", label, code, reason, 'l', 15);
            // Fire-side entry points belong only to a held target and a visible flame.
            if (ParentEntity.SpatialZone == null)
                foreach (var fire in IgnitionSources.GroundFiresBeside(actor, zone, ParentEntity))
                    row.AtEntity(zone, fire);
        }

        private (string code, string reason) LightingRefusal(Entity actor, Zone zone, out Entity source)
        {
            source = null;
            var fuel = ParentEntity.GetPart<FuelPart>();
            var thermal = ParentEntity.GetPart<ThermalPart>();
            if (thermal == null || fuel == null || ParentEntity.GetPart<LightSourcePart>() == null)
                return ("invalid_torch", "This light cannot be used.");
            if (!UsableFuel(fuel) || !Finite(LightTemperature) || LightTemperature < thermal.FlameTemperature)
                return ("no_fuel", "No usable fuel. Refuel it before lighting.");
            if (ParentEntity.HasEffect<FrozenEffect>()) return ("frozen", "Let it thaw before lighting.");
            var wet = ParentEntity.GetEffect<WetEffect>();
            if (wet != null && (!Finite(wet.Moisture) || wet.SuppressesIgnition))
                return ("wet", "Too wet. Dry it to 35% moisture or less.");
            source = FindFire(actor, zone);
            if (source == null)
                return ("no_fire", "Stand beside a burning fire or bring a lit torch or flint striker." + FlintStrikerPart.WornHint(actor));
            return (null, null);
        }

        private bool TryAct(Entity actor, Zone zone, string command, InventoryTransaction transaction)
        {
            if (actor == null || CombatSystem.IsDeathHandled(actor)
                || (actor.GetStat("Hitpoints") is Stat hp && hp.Value <= 0))
                return Reject(actor, "actor_dead", "You cannot use a torch right now.");
            bool extinguishing = command == ExtinguishCommand;
            if (!CanTend(actor, zone, extinguishing)) return Reject(actor, "not_accessible", extinguishing
                ? "Choose one lit torch in your pack, in your hand, or on the ground beside you."
                : "Hold one torch or stand beside it to light it.");
            var light = ParentEntity.GetPart<LightSourcePart>();
            var fuel = ParentEntity.GetPart<FuelPart>();
            var thermal = ParentEntity.GetPart<ThermalPart>();
            if (light == null || thermal == null || fuel == null)
                return Reject(actor, "invalid_torch", "That torch cannot be used.");
            bool lighting = IsLightCommand(command);
            if (light.Enabled == lighting) return Reject(actor, "already_set", lighting ? "The torch is already lit." : "The torch is already out.");
            Entity source = null;
            if (lighting)
            {
                var (code, reason) = LightingRefusal(actor, zone, out source);
                if (reason != null) return Reject(actor, code, reason);
                if (command != LightCommand && command != Quote(source))
                    return Reject(actor, "source_changed", "The fire source changed. Choose how to light it again.");
            }
            bool own = transaction == null;
            transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(actor, actor, command) || !transaction.TryClaim(ParentEntity, actor, command)
                    || (source != null && !transaction.TryClaim(source, actor, command)))
                    return Reject(actor, "in_progress", "That torch is already being used.");
                if (source != null && !IgnitionSources.Consume(actor, source, transaction, "torch")) return Reject(actor, "no_fire", "Stand beside a burning fire to light the torch.");
                bool wasEnabled = light.Enabled;
                float oldTemperature = thermal.Temperature;
                var effects = ParentEntity.GetPart<StatusEffectsPart>();
                var burning = effects?.GetEffect<BurningEffect>();
                int burningIndex = -1;
                if (burning != null)
                { var all = effects.GetAllEffects(); for (int i=0;i<all.Count;i++) if (ReferenceEquals(all[i],burning)) burningIndex=i; }
                transaction.Do(null, () =>
                {
                    light.Enabled = wasEnabled; thermal.Temperature = oldTemperature;
                    if (burning != null && effects.GetEffect<BurningEffect>() == null)
                        effects.RestoreRemovedEffectForInventoryUndo(burning, burningIndex);
                    EquipmentChangeBus.NotifyChanged(actor);
                    InvalidateLooseCell();
                });
                if (lighting) { light.Enabled = true; thermal.Temperature = LightTemperature; }
                else Extinguish(actor);
                if (extinguishing) transaction.BeforeCommit(() => CanTend(actor, zone, true));
                else
                {
                    var target = ParentEntity;
                    var cell = zone.GetEntityCell(target);
                    var origin = zone.GetEntityCell(actor);
                    transaction.BeforeCommit(() => ParentEntity == target && CanReach(actor, zone)
                        && zone.GetEntityCell(target) == cell && zone.GetEntityCell(actor) == origin
                        && target.GetPart<FuelPart>() == fuel && target.GetPart<ThermalPart>() == thermal
                        && target.GetPart<LightSourcePart>() == light && ControlledFlameActive);
                }
                transaction.AfterCommit(() => { EquipmentChangeBus.NotifyChanged(actor); InvalidateLooseCell(); });
                transaction.AfterCommit(() => Diag.Record("event", lighting ? "TorchLit" : "TorchExtinguished", actor, ParentEntity,
                    new { fuel = fuel.FuelMass }));
                transaction.AfterCommit(() => MessageLog.Add(lighting ? "You light the torch." : "You extinguish the torch."));
                if (own) transaction.Commit();
                return true;
            }
            finally { if (own) transaction.Rollback(); }
        }

        /// <summary>Touches this accessible burning torch to an adjacent cell that would catch. No flint strike is spent.</summary>
        private bool TryLightCell(Entity actor, Zone zone, string command, InventoryTransaction transaction)
        {
            if (zone == null || actor == null || !WorldResourceActions.ActorCurrent(actor, zone) || CombatSystem.IsDeathHandled(actor) || (actor.GetStat("Hitpoints") is Stat hp && hp.Value <= 0)
                || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true) return Reject(actor, "actor_dead", "You cannot light anything right now.");
            if (!FireStarting.ParseCell(command, out string zoneId, out int ox, out int oy, out int x, out int y, out string toolId)) return Reject(actor, "malformed_selection", "That is not something you can light.");
            var origin = zone.GetEntityCell(actor);
            if (zoneId != zone.ZoneID || toolId != ParentEntity.ID || origin == null || origin.X != ox || origin.Y != oy) return Reject(actor, "stale_selection", "You have moved since you chose that.");
            if (!FireStarting.UsableTorch(actor, ParentEntity)) return Reject(actor, "not_lit", "You need a lit torch in your hand or pack.");
            if (!FireStarting.Ignitable(actor, zone, x, y)) return Reject(actor, "nothing_to_catch", "That would catch on nothing.");
            bool own = transaction == null; transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(actor, actor, command) || !transaction.TryClaim(ParentEntity, actor, command) || !transaction.TryClaimAction(actor)) return Reject(actor, "in_progress", "That torch is already being used.");
                var owner = ParentEntity;
                transaction.BeforeCommit(() => ParentEntity == owner && owner.ID == toolId && EquipmentUtilityActions.ActorReady(actor, zone)
                    && zone.GetEntityCell(actor) == origin && FireStarting.UsableTorch(actor, owner) && FireStarting.Ignitable(actor, zone, x, y));
                FireStarting.QueueIgnite(actor, zone, x, y, transaction, owner, "You touch the torch to it.", "Torch", "TorchLitCell", () => new { x, y });
                if (own) transaction.Commit();
                return true;
            }
            finally { if (own) transaction.Rollback(); }
        }

        private void Extinguish(Entity actor)
        {
            var light = ParentEntity.GetPart<LightSourcePart>();
            var thermal = ParentEntity.GetPart<ThermalPart>();
            if (light != null) light.Enabled = false;
            if (thermal != null) thermal.Temperature = thermal.AmbientTemperature;
            ParentEntity.RemoveEffect<BurningEffect>();
            EquipmentChangeBus.NotifyChanged(actor);
            InvalidateLooseCell();
        }

        private void InvalidateLooseCell()
        {
            var owner = ParentEntity; var zone = owner?.SpatialZone;
            if (owner?.GetPart<TorchLightPart>() != this || !WorldResourceActions.Ground(owner, zone)) return;
            var cell = zone.GetEntityCell(owner);
            if (ReferenceEquals(zone.GetCell(cell.X, cell.Y), cell)) ZoneRenderHooks.MarkCellDirty(cell, "Torch.State");
        }
        /// <summary>Splits preserve the known torch environmental states. Unknown
        /// effects refuse splitting before quantity changes instead of being lost.</summary>
        internal bool CanSplitSafely()
        {
            var effects = ParentEntity.GetPart<StatusEffectsPart>()?.GetAllEffects();
            if (effects == null) return true;
            foreach (var effect in effects)
            {
                var type = effect.GetType();
                if (type != typeof(WetEffect) && type != typeof(FrozenEffect) && type != typeof(BurningEffect))
                    return false;
            }
            return true;
        }

        internal void ReportSplitRefusal()
        {
            MessageLog.Add("That torch stack cannot be separated until its current effect ends.");
            Diag.Record("event", "TorchRejected", target: ParentEntity, payload: new { reason = "unsafe_effect_split" });
        }

        /// <summary>Called after the ordinary part/stat clone. Restore effect
        /// fields directly: reapplying would double wet porosity, heat or stats.</summary>
        internal void CopySplitEffectsTo(Entity copy)
        {
            var effects = ParentEntity.GetPart<StatusEffectsPart>()?.GetAllEffects();
            if (effects == null || effects.Count == 0) return;
            var cloned = new System.Collections.Generic.List<Effect>(effects.Count);
            foreach (var effect in effects)
            {
                Effect value;
                if (effect.GetType() == typeof(WetEffect)) value = new WetEffect(((WetEffect)effect).Moisture);
                else if (effect.GetType() == typeof(FrozenEffect)) value = new FrozenEffect(((FrozenEffect)effect).Cold);
                else if (effect.GetType() == typeof(BurningEffect))
                {
                    var burning = (BurningEffect)effect;
                    value = new BurningEffect(burning.Intensity, burning.IgnitionSource, burning.Rng);
                }
                else throw new InvalidOperationException("Unsupported torch effect split.");
                value.Duration = effect.Duration; value.JustApplied = effect.JustApplied;
                value.LastRemovalCause = effect.LastRemovalCause;
                cloned.Add(value);
            }
            copy.GetPart<StatusEffectsPart>().RestoreEffectsForLoad(cloned);
        }

        internal void NotifyKindling(Entity actor) { EquipmentChangeBus.NotifyChanged(actor); InvalidateLooseCell(); }

        bool CanTend(Entity actor, Zone zone, bool extinguishing) => CanReach(actor, zone)
            || extinguishing && (ParentEntity.GetPart<StackerPart>()?.StackCount ?? 1) == 1
                && WorldResourceActions.ActorCurrent(actor, zone)
                && WorldResourceActions.Carried(actor, ParentEntity) && !LocalPorterReservationPart.Blocks(ParentEntity);

        internal bool CanReach(Entity actor, Zone zone)
        {
            if (actor == null || (ParentEntity.GetPart<StackerPart>()?.StackCount ?? 1) != 1) return false;
            var physics = ParentEntity.GetPart<PhysicsPart>();
            var inventory = actor.GetPart<InventoryPart>();
            if (physics?.Equipped == actor && inventory?.EquippedItems.ContainsValue(ParentEntity) == true) return true;
            return physics != null && physics.InInventory == null && physics.Equipped == null
                && zone?.GetEntityCell(actor) != null && zone.GetEntityCell(ParentEntity) != null
                && SpatialQuery.Distance(zone, actor, ParentEntity) <= 1;
        }
        private Entity FindFire(Entity actor, Zone zone) => IgnitionSources.Find(actor, zone, ParentEntity);
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool UsableFuel(FuelPart fuel) => Finite(fuel.FuelMass) && fuel.FuelMass > 0
            && Finite(fuel.BurnRate) && fuel.BurnRate > 0;
        private bool Reject(Entity actor, string reason, string message)
        { MessageLog.Add(message); Diag.Record("event", "TorchRejected", actor, ParentEntity, new { reason }); return false; }
    }
}
