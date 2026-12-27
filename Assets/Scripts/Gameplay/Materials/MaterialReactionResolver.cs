using System;
using System.Collections.Generic;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Static resolver that loads material reaction blueprints from JSON
    /// and evaluates them against entity state during simulation.
    /// Called from BurningEffect.OnTurnStart and other effect hooks.
    /// </summary>
    public static class MaterialReactionResolver
    {
        private static List<MaterialReactionBlueprint> _reactions = new List<MaterialReactionBlueprint>();
        private static bool _initialized;

        /// <summary>
        /// Optional entity factory used by SpawnEntity / SwapBlueprint reaction
        /// effect types. Set by GameBootstrap at initialization. Tests can leave
        /// it null — those effect types then no-op gracefully.
        /// </summary>
        public static Data.EntityFactory Factory;

        public static void Initialize(string json)
        {
            _reactions.Clear();
            AppendJson(json);
            _reactions.Sort((a, b) => b.Priority.CompareTo(a.Priority));
            _initialized = true;
        }

        /// <summary>
        /// Load reactions from multiple JSON documents, merging them into a single
        /// priority-sorted list. Used by GameBootstrap when it scans the
        /// MaterialReactions folder for all reaction files at startup.
        /// </summary>
        public static void InitializeFromJsonSources(System.Collections.Generic.IEnumerable<string> jsonSources)
        {
            _reactions.Clear();
            if (jsonSources != null)
            {
                foreach (var json in jsonSources)
                    AppendJson(json);
            }
            _reactions.Sort((a, b) => b.Priority.CompareTo(a.Priority));
            _initialized = true;
        }

        private static void AppendJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                return;

            var collection = JsonUtility.FromJson<MaterialReactionCollection>(json);
            if (collection?.Reactions != null)
                _reactions.AddRange(collection.Reactions);
        }

        public static bool IsInitialized => _initialized;
        public static int ReactionCount => _reactions.Count;
        /// <summary>Every loaded rule, highest priority first. Read-only.</summary>
        public static IReadOnlyList<MaterialReactionBlueprint> All => _reactions;

        /// <summary>
        /// Evaluate all matching reactions for an entity. When called from
        /// BurningEffect.OnTurnStart, the burning parameter carries the active
        /// effect so ModifyBurnIntensity / ModifyFuelConsumption can mutate it.
        /// When called from other contexts (ElectrifiedEffect, AcidicEffect,
        /// external systems), burning may be null and those effect types become
        /// no-ops while other types still fire.
        /// </summary>
        public static void EvaluateReactions(Entity entity, Zone zone, BurningEffect burning = null)
        {
            if (!_initialized || entity == null)
                return;
            burning?.ExtinguishIfSpent(entity);

            var material = entity.GetPart<MaterialPart>();
            var thermal = entity.GetPart<ThermalPart>();
            MaterialReactionBlueprint strongerFire = null;
            Cell fireCell = null;

            for (int i = 0; i < _reactions.Count; i++)
            {
                var reaction = _reactions[i];
                if (!MatchesConditions(reaction.Conditions, entity, material, thermal, burning))
                    continue;

                // If an effect destroys or replaces the source entity (e.g.
                // SwapBlueprint cooks raw meat into cooked meat), stop evaluating
                // further reactions: the entity we were reasoning about no longer
                // exists in the zone and subsequent reactions would operate on a
                // dangling reference.
                var activeFlame = burning?.Spent == true ? null : burning;
                // Read before the effects: a reaction can remove what it happens to.
                var at = zone?.GetEntityCell(entity);
                bool observed = (!string.IsNullOrEmpty(reaction.Told) || !string.IsNullOrEmpty(reaction.Lesson))
                    && MessageLog.CanObserve(entity);
                string told = observed && !string.IsNullOrEmpty(reaction.Told)
                    ? string.Format(reaction.Told, entity.GetDisplayName()) : null;
                float before = activeFlame?.Intensity ?? 0f;
                var result = ApplyEffects(reaction.Effects, entity, zone, activeFlame);
                // A brief flare may cook the whole object later in this pass.
                // Wait for a stronger flame the player can still see.
                if (result == Outcome.FedFlame)
                {
                    if (observed && activeFlame != null && activeFlame.Intensity > before)
                    {
                        strongerFire = reaction;
                        fireCell = at;
                    }
                    continue;
                }
                if (result == Outcome.Blocked) continue;
                if (result == Outcome.Replaced && told != null) MessageLog.Add(told);
                if (observed) WorldLessons.Witness(at, reaction);
                if (result == Outcome.Replaced) return;
            }
            if (strongerFire != null && !burning.Spent && entity.GetEffect<BurningEffect>() == burning &&
                zone?.GetEntityCell(entity) == fireCell && MessageLog.CanObserve(entity))
                WorldLessons.Witness(fireCell, strongerFire);
        }

        private static bool MatchesConditions(
            ReactionConditions cond,
            Entity entity,
            MaterialPart material,
            ThermalPart thermal,
            BurningEffect burning)
        {
            if (cond == null)
                return false;

            // Check source state — recognised values map to per-entity effect queries.
            if (!string.IsNullOrEmpty(cond.SourceState))
            {
                if (!EntityHasSourceState(entity, cond.SourceState, burning))
                    return false;
            }

            // Check target material tag
            if (!string.IsNullOrEmpty(cond.TargetMaterialTag))
            {
                if (material == null || !material.HasMaterialTag(cond.TargetMaterialTag))
                    return false;
            }

            // Check temperature thresholds. Both sides use explicit sentinel
            // defaults (float.MinValue / float.MaxValue) so an author who
            // writes "MinTemperature": 0 gets the check they expect instead
            // of having the resolver silently skip a zero floor.
            if (cond.MinTemperature > float.MinValue)
            {
                if (thermal == null || thermal.Temperature < cond.MinTemperature)
                    return false;
            }
            if (cond.MaxTemperature < float.MaxValue)
            {
                if (thermal == null || thermal.Temperature > cond.MaxTemperature)
                    return false;
            }

            // Check moisture cap
            if (cond.MaxMoisture < 1.0f)
            {
                var wet = entity.GetEffect<WetEffect>();
                if (wet != null && wet.Moisture > cond.MaxMoisture)
                    return false;
            }

            // Check moisture floor — used by water_plus_fire to require a wet burning entity.
            if (cond.MinMoisture > 0f)
            {
                var wet = entity.GetEffect<WetEffect>();
                if (wet == null || wet.Moisture < cond.MinMoisture)
                    return false;
            }

            // Check material property thresholds
            if (cond.MinBrittleness > 0f)
            {
                if (material == null || material.Brittleness < cond.MinBrittleness)
                    return false;
            }
            if (cond.MinConductivity > 0f)
            {
                if (material == null || material.Conductivity < cond.MinConductivity)
                    return false;
            }
            if (cond.MinVolatility > 0f)
            {
                if (material == null || material.Volatility < cond.MinVolatility)
                    return false;
            }

            return true;
        }

        private static bool EntityHasSourceState(Entity entity, string state, BurningEffect burning)
        {
            switch (state)
            {
                case "Burning":
                    // Prefer the passed-in effect (authoritative when called from
                    // BurningEffect.OnTurnStart); fall back to a lookup.
                    // A different flame started by a callback gets its own
                    // reaction pass. Other conditions (like heat) still apply.
                    return burning != null ? !burning.Spent : entity.HasEffect<BurningEffect>();
                case "Wet":
                    return entity.HasEffect<WetEffect>();
                case "Frozen":
                    return entity.HasEffect<FrozenEffect>();
                case "Electrified":
                    return entity.HasEffect<ElectrifiedEffect>();
                case "Acidic":
                    return entity.HasEffect<AcidicEffect>();
                default:
                    return false;
            }
        }

        // A failed replacement is not a witnessed transformation.
        private enum Outcome { Applied, FedFlame, Replaced, Blocked }

        private static Outcome ApplyEffects(
            List<ReactionEffect> effects,
            Entity entity,
            Zone zone,
            BurningEffect burning)
        {
            if (effects == null)
                return Outcome.Applied;

            var outcome = Outcome.Applied;
            for (int i = 0; i < effects.Count; i++)
            {
                var fx = effects[i];
                switch (fx.Type)
                {
                    case "ModifyBurnIntensity":
                        if (fx.FloatValue > 0f) outcome = Outcome.FedFlame;
                        if (burning != null)
                        {
                            burning.Intensity = System.Math.Clamp(
                                burning.Intensity + fx.FloatValue, 0f, 5f);
                            // Detach this flame before any steam callbacks.
                            // Finish the reaction even when the flame is gone.
                            if (burning.ExtinguishIfSpent(entity)) burning = null;
                        }
                        break;

                    case "ModifyFuelConsumption":
                        if (burning != null)
                        {
                            // Apply as bonus consumption this tick, not a permanent
                            // BurnRate change. Note that multiple matching reactions
                            // stack additively here: a burning acidic organic (for
                            // example) receives both fire_plus_organic (1.5x) and
                            // acid_plus_organic (1.5x) boosts in the same tick, so
                            // the effective bonus fuel is (0.5 + 0.5) * BurnRate *
                            // intensity. That compounding is intentional — acid
                            // accelerates combustion decay — but authors adding
                            // new reactions should be aware the math is additive
                            // across matches, not multiplicative.
                            var fuel = entity.GetPart<FuelPart>();
                            if (fuel != null)
                            {
                                float bonusBurn = fuel.BurnRate * (fx.FloatValue - 1.0f) * burning.Intensity;
                                fuel.FuelMass -= bonusBurn;
                                if (fuel.FuelMass < 0f) fuel.FuelMass = 0f;
                            }
                        }
                        break;

                    case "EmitBonusHeat":
                        if (zone != null)
                            MaterialSimSystem.EmitHeatToAdjacent(entity, zone, fx.FloatValue);
                        break;

                    case "ApplyStatusEffect":
                        ApplyStatusEffectByName(entity, zone, fx.StringValue, fx.FloatValue);
                        break;

                    case "PropagateAlongTag":
                        PropagateAlongTag(entity, zone, fx.StringValue, fx.FloatValue);
                        break;

                    case "DealDamage":
                        // WSP7.4 — repurpose ReactionEffect.StringValue for the
                        // damage element ("Heat" / "Cold" / "Electric" / "Acid"
                        // / "Light" / ""). Empty string = untyped damage (status
                        // quo, no resistance applies). All previously-shipped
                        // reactions had StringValue="" so this is backward-
                        // compatible; the per-reaction JSON migration in WSP7.4
                        // updates each to specify the right element.
                        if (entity.GetStatValue("Hitpoints", 0) > 0)
                            CombatSystem.ApplyDamage(entity, (int)fx.FloatValue,
                                fx.StringValue, source: null, zone);
                        break;

                    case "SpawnEntity":
                        SpawnEntityInZone(entity, zone, fx.StringValue);
                        break;

                    case "SwapBlueprint":
                        // SwapBlueprint removes the source entity from the zone and
                        // replaces it with a fresh blueprint. Any effects after this
                        // one in the list would be mutating a dangling reference, so
                        // we short-circuit out of the whole effect list once the
                        // swap actually lands in a zone.
                        return SwapBlueprint(entity, zone, fx.StringValue) ? Outcome.Replaced : Outcome.Blocked;

                    case "SpawnParticle":
                        // Future: spawn visual particle effect
                        break;
                }
            }
            return outcome;
        }

        // ── Effect helpers ─────────────────────────────────────────────────

        private static void ApplyStatusEffectByName(Entity entity, Zone zone, string effectName, float value)
        {
            if (string.IsNullOrEmpty(effectName))
                return;

            Type effectType = FindEffectType(effectName);
            if (effectType == null)
            {
                Debug.LogWarning($"MaterialReactionResolver: unknown effect '{effectName}'");
                return;
            }

            Effect instance = InstantiateEffect(effectType, value);
            if (instance != null)
                entity.ApplyEffect(instance, null, zone);
        }

        private static Type FindEffectType(string name)
        {
            // Try fully qualified first, then short name within this assembly's Effects namespace.
            Type t = Type.GetType(name);
            if (t != null) return t;
            t = Type.GetType("CavesOfOoo.Core." + name);
            if (t != null) return t;
            return null;
        }

        private static Effect InstantiateEffect(Type type, float value)
        {
            // Try a (float) constructor first — matches our Frozen/Electrified/Acidic/Wet pattern.
            var floatCtor = type.GetConstructor(new[] { typeof(float) });
            if (floatCtor != null)
                return (Effect)floatCtor.Invoke(new object[] { value });

            // Fall back to parameterless.
            var empty = type.GetConstructor(Type.EmptyTypes);
            if (empty != null)
                return (Effect)empty.Invoke(null);

            return null;
        }

        private static void PropagateAlongTag(Entity source, Zone zone, string tag, float joules)
        {
            // Negative joules are allowed so future cold reactions can chill neighbors
            // along a tag (e.g., frost propagating down an ice rod).
            if (zone == null || string.IsNullOrEmpty(tag) || joules == 0f)
                return;

            var sourceCell = zone.GetEntityCell(source);
            if (sourceCell == null)
                return;

            for (int dir = 0; dir < 8; dir++)
            {
                var cell = zone.GetCellInDirection(sourceCell.X, sourceCell.Y, dir, sourceCell.Level);
                if (cell == null)
                    continue;

                for (int i = 0; i < cell.Objects.Count; i++)
                {
                    var target = cell.Objects[i];
                    if (target == source)
                        continue;

                    var mat = target.GetPart<MaterialPart>();
                    if (mat == null || !mat.HasMaterialTag(tag))
                        continue;

                    var heat = GameEvent.New("ApplyHeat");
                    heat.SetParameter("Joules", (object)joules);
                    heat.SetParameter("Radiant", (object)true);
                    heat.SetParameter("Source", (object)source);
                    heat.SetParameter("Zone", (object)zone);
                    target.FireEvent(heat);
                    heat.Release();
                }
            }
        }

        private static void SpawnEntityInZone(Entity source, Zone zone, string blueprintName)
        {
            if (Factory == null || zone == null || string.IsNullOrEmpty(blueprintName))
                return;

            var sourceCell = zone.GetEntityCell(source);
            if (sourceCell == null)
                return;

            Entity spawned = Factory.CreateEntity(blueprintName);
            if (spawned == null)
                return;

            zone.AddEntity(spawned, sourceCell.X, sourceCell.Y);
        }

        /// <summary>
        /// Replace the source entity with a freshly-created blueprint in the
        /// same cell. Returns true if the swap actually happened so the
        /// caller can stop applying further effects to the dangling source.
        /// </summary>
        private static bool SwapBlueprint(Entity source, Zone zone, string blueprintName)
        {
            // No named product means "whatever a hearth would make of it".
            if (string.IsNullOrEmpty(blueprintName))
                blueprintName = source.GetPart<CookablePart>()?.Into;
            if (Factory == null || zone == null || string.IsNullOrEmpty(blueprintName))
                return false;

            var sourceCell = zone.GetEntityCell(source);
            if (sourceCell == null)
                return false;

            Entity replacement = Factory.CreateEntity(blueprintName);
            if (replacement == null)
                return false;

            // Fire works on the whole stack, not on one piece of it.
            if (source.GetPart<StackerPart>() is { StackCount: > 1 } stack && replacement.GetPart<StackerPart>() is { } result)
                result.StackCount = stack.StackCount;

            // A fresh object has no floor. Place it on the actual deck before
            // retiring the ingredient so a refused placement cannot eat a stack.
            if (!zone.AddEntity(replacement, sourceCell.X, sourceCell.Y, sourceCell.Level)) return false;
            if (zone.RemoveEntity(source)) return true;
            zone.RemoveEntity(replacement);
            return false;
        }
    }
}
