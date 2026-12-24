using System;
using System.Collections.Generic;
using System.Globalization;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// THE read-only answer to "what is the status of this cell's
    /// ground?" — one service consumed by look mode, the sidebar FOCUS
    /// panel, and the interact-menu text, so tile-layer state can never
    /// again be visible on the map but unnameable in text
    /// (Docs/STATUS-EFFECTS-STUDY-2026-08.md §6 Option 1; the Jet Blast
    /// bug was the symptom, fixed in step 1 and promoted here).
    ///
    /// <para>Both queries mirror the renderer's fog rule
    /// (ZoneRenderer.PaintTileStateMark): never reveal state the glyph
    /// layer hides. Permanent pool projections
    /// (Turns == ZoneTileState.Permanent) print no turns count. Ids
    /// resolve through <see cref="TileStateCatalog"/>.</para>
    /// </summary>
    public static class CellStatusReadout
    {
        private const string PoisonGasAdvice = "poison gas (wear a filter)";
        private const string ShadeAdvice = "Shade here blocks midday glare.";

        /// <summary>
        /// Full detail line for look mode / FOCUS panel:
        /// "On the ground: water (5 turns), embers (3 turns), charged".
        /// Null when there is nothing to say or the cell is fogged.
        /// Prepared soil is an entity condition, independent of the sparse
        /// tile-state store used by coatings and hazards.
        /// </summary>
        public static string GroundLine(Zone zone, Cell cell)
            => GroundLine(zone, cell, includeFishActivity: true);

        internal static string GroundLine(Zone zone, Cell cell, bool includeFishActivity, bool includePoisonGas = true)
        {
            var parts = Collect(zone, cell, out bool workshopVerge, out bool shaded, withCounts: true, includeFishActivity, includePoisonGas);
            if (parts == null || parts.Count == 0)
                return shaded ? ShadeAdvice : null;
            string line = "On the ground: " + string.Join(", ", parts);
            if (workshopVerge)
                line += "\nLeave " + WorkshopQuenchStock.AcceptedNames + " in a camp box for pickup.\n" + WorkshopQuenchStock.OreCounterAdvice;
            // The starting pond is authored as permanent wet ground. Its basin owns the finite fillable supply.
            if (ReferenceGladePlan.IsActive(zone) && ReferenceGladePlan.IsPond(cell.X, cell.Y)
                && zone.TileState.Get(cell.X, cell.Y)?.Coatings.Exists(layer => layer.Id == "water"
                    && layer.Turns == ZoneTileState.Permanent && string.IsNullOrEmpty(layer.ProjectionOwnerId)) == true)
                line += "\nThe shallow reed pond cannot fill a flask. Draw from the reed-bank water basin while it lasts.";
            return shaded ? line + "\n" + ShadeAdvice : line;
        }

        internal static string PoisonGasLine(Zone zone, Cell cell)
            => IsDisclosedCell(zone, cell) && HasDisclosedPoisonGas(zone, cell) ? "Air: " + PoisonGasAdvice : null;

        /// <summary>
        /// Compact fuel and flame lines for fires. Other fueled objects keep their
        /// usual fuel readout. Null for anything without fuel.
        /// </summary>
        public static string FuelLine(Entity entity)
        {
            if (TryFireLines(entity, out string fuelLine, out string flameLine))
                return fuelLine + "\n" + flameLine;
            if (TryTorchLines(entity, out fuelLine, out flameLine, out _))
                return fuelLine + "\n" + flameLine;

            var fuel = entity?.GetPart<FuelPart>();
            if (fuel == null || fuel.ParentEntity != entity || float.IsNaN(fuel.FuelMass) || float.IsInfinity(fuel.FuelMass) || fuel.FuelMass < 0f) return null;
            if (fuel.FuelMass < 0.5f) return "Fuel: none left.";
            int left = (int)System.Math.Floor(fuel.FuelMass);
            if (float.IsNaN(fuel.BurnRate) || float.IsInfinity(fuel.BurnRate) || fuel.BurnRate <= 0f) return "Fuel: " + left + " left.";
            int turns = (int)System.Math.Min(int.MaxValue / 2, System.Math.Floor(fuel.FuelMass / (double)fuel.BurnRate + 1e-6));
            bool burning = entity.GetPart<ThermalPart>()?.IsAflame == true;
            return "Fuel: " + left + " left, about " + turns + " turns" + (burning ? " of burning." : " once you light it.");
        }

        internal static bool TryFireLines(Entity entity, out string fuelLine, out string flameLine)
        {
            fuelLine = flameLine = null;
            var fire = entity?.GetPart<CampfirePart>();
            var fuel = entity?.GetPart<FuelPart>();
            var heat = entity?.GetPart<ThermalPart>();
            if (fire == null || fire.ParentEntity != entity || fuel == null || fuel.ParentEntity != entity
                || heat == null || heat.ParentEntity != entity) return false;

            bool validFuel = WorldResourceActions.Finite(fuel.FuelMass) && WorldResourceActions.Finite(fuel.MaxFuel)
                && fuel.FuelMass >= 0f && fuel.MaxFuel > 0f && fuel.FuelMass <= fuel.MaxFuel;
            fuelLine = validFuel
                ? "Fuel: " + fuel.FuelMass.ToString("G5", CultureInfo.InvariantCulture)
                    + " / " + fuel.MaxFuel.ToString("G5", CultureInfo.InvariantCulture)
                : "Fuel: unavailable";
            flameLine = "Flame remaining: " + (validFuel ? EstimateFlameTurns(entity, fire, fuel, heat) : "unavailable");
            return true;
        }

        internal static bool TryTorchLines(Entity owner, out string fuelLine, out string flameLine, out string state)
            => TryTorchLines(owner, out fuelLine, out flameLine, out state, out _);

        // Gear has room for only a short duration, without the full placement hint.
        internal static bool TryTorchLines(Entity owner, out string fuelLine, out string flameLine, out string state,
            out string litDuration)
        {
            fuelLine = flameLine = state = litDuration = null;
            var torch = owner?.GetPart<TorchLightPart>();
            if (torch == null) return false;

            var fuel = owner.GetPart<FuelPart>();
            var heat = owner.GetPart<ThermalPart>();
            var light = owner.GetPart<LightSourcePart>();
            bool validFuel = fuel?.ParentEntity == owner && WorldResourceActions.Finite(fuel.FuelMass)
                && WorldResourceActions.Finite(fuel.MaxFuel) && fuel.FuelMass >= 0f && fuel.MaxFuel > 0f
                && fuel.FuelMass <= fuel.MaxFuel;
            fuelLine = validFuel
                ? "Fuel: " + fuel.FuelMass.ToString("G5", CultureInfo.InvariantCulture)
                    + "/" + fuel.MaxFuel.ToString("G5", CultureInfo.InvariantCulture)
                    + " per " + InventoryPart.GetUnitDisplayName(owner)
                : "Fuel: unavailable";
            flameLine = "Flame remaining: unavailable";
            if (!validFuel || torch.ParentEntity != owner || heat?.ParentEntity != owner || light?.ParentEntity != owner
                || !WorldResourceActions.Finite(fuel.BurnRate) || fuel.BurnRate <= 0f
                || !WorldResourceActions.Finite(heat.Temperature) || !WorldResourceActions.Finite(heat.FlameTemperature))
                return true;

            bool lit = torch.ControlledFlameActive;
            string reason = !lit && light.Enabled
                ? (fuel.FuelMass == 0f ? " (no fuel)" : owner.HasEffect<FrozenEffect>() ? " (frozen)"
                    : owner.GetEffect<WetEffect>()?.Moisture > 0.35f ? " (wet)" : "")
                : "";
            state = lit ? "Controlled flame: Lit" : "Controlled flame: Out" + reason;
            if (owner.GetEffect<BurningEffect>() is { Duration: not 0 } burning && burning.Owner == owner)
                return true;

            if (!lit)
            {
                flameLine = "Flame remaining: 0 turns" + reason;
                return true;
            }

            // The last positive amount is spent on one final fuel tick.
            double turns = Math.Ceiling(fuel.FuelMass / (double)fuel.BurnRate);
            if (turns <= int.MaxValue)
            {
                litDuration = FormatFlameTurns((int)turns);
                flameLine = "Flame remaining: " + litDuration
                    + (owner.GetPart<PhysicsPart>()?.InInventory != null ? " when held or set down" : "");
            }
            return true;
        }

        private static string EstimateFlameTurns(Entity owner, CampfirePart fire, FuelPart fuel, ThermalPart heat)
        {
            var estimate = PredictFlame(owner, fire, fuel, heat, fuel.FuelMass);
            if (!estimate.turns.HasValue) return estimate.fallback;
            string turns = FormatFlameTurns(estimate.turns.Value);
            // At permanent cooking spots the flame timer is independent of
            // cooking. Keep the timer honest without implying a relight cost.
            if (estimate.turns == 0 && !fire.FiniteCooking && CookingService.HasCookingHeat(owner)
                && owner.SpatialZone is { } zone && zone.GetEntityCell(owner) is { } cell
                && IsDisclosedCell(zone, cell) && WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell))
                return turns + " · Cooking needs no flame here.";
            return turns;
        }

        // Compare feeding with leaving the same burning fire alone. Both choices
        // advance the same clock. A capped or unknown horizon is not a count.
        internal static int? ExtraFlameTurns(CampfirePart fire, FuelPart fuel, float filled)
        {
            var owner = fire.ParentEntity;
            var heat = owner.GetPart<ThermalPart>();
            if (heat == null || !CampfireWorkActions.Hot(fire)
                || !WorldResourceActions.Finite(filled) || filled <= fuel.FuelMass || filled > fuel.MaxFuel)
                return null;
            int? now = PredictFlame(owner, fire, fuel, heat, fuel.FuelMass).turns;
            return now.HasValue ? PredictFlame(owner, fire, fuel, heat, filled).turns - now : null;
        }

        private static (int? turns, string fallback) PredictFlame(Entity owner, CampfirePart fire, FuelPart fuel, ThermalPart heat, float amount)
        {
            // Destructive combustion has intensity and self-heating beyond an
            // ordinary hearth's passive countdown. Do not invent a lifetime.
            var burning = owner.GetEffect<BurningEffect>();
            if (burning?.Owner == owner && burning.Duration != 0) return (null, "unavailable");
            float threshold = fire.FiniteCooking ? CookingService.MinimumFiniteCookingTemperature : heat.FlameTemperature;
            float temperature = heat.Temperature;
            float ambient = heat.AmbientTemperature;
            float decay = heat.AmbientDecayRate;
            if (!WorldResourceActions.Finite(temperature) || !WorldResourceActions.Finite(threshold)
                || !WorldResourceActions.Finite(ambient) || !WorldResourceActions.Finite(decay)
                || decay < 0f || decay > 1f) return (null, "unavailable");
            if (temperature < threshold || amount == 0f
                || owner.GetPart<PackableFixturePart>() != null && (PackableFixturePart.IsInertKit(owner)
                    || owner.GetPart<PhysicsPart>()?.InInventory != null || owner.GetPart<PhysicsPart>()?.Equipped != null))
                return (0, null);

            // Only the finite hearth spends fuel on its own. Coals and legacy
            // campfires cool without that debit, so their fuel does not set a timer.
            double fuelTurns = double.PositiveInfinity;
            var glow = owner.GetPart<HearthGlowPart>();
            if (fire.FiniteCooking && glow?.ParentEntity == owner
                && owner.GetPart<LightSourcePart>()?.ParentEntity == owner)
            {
                if (!WorldResourceActions.Finite(fuel.BurnRate) || fuel.BurnRate <= 0f) return (null, "unavailable");
                fuelTurns = Math.Ceiling(amount / (double)fuel.BurnRate);
            }

            // Mirror ThermalPart's ordinary per-turn cooling and HearthGlow's
            // surviving-turn convention on local values. The reader never advances time.
            const int predictionLimit = 2000;
            for (int turn = 1; turn <= predictionLimit; turn++)
            {
                float next = temperature;
                if (next != ambient)
                {
                    next -= (next - ambient) * decay;
                    if (Math.Abs(next - ambient) < 0.5f) next = ambient;
                }
                if (!WorldResourceActions.Finite(next)) return (null, "unavailable");
                if (next < threshold) return (turn - 1, null);
                if (turn >= fuelTurns) return (turn, null);
                if (next == temperature)
                {
                    if (double.IsPositiveInfinity(fuelTurns)) return (null, "indefinite");
                    if (fuelTurns <= int.MaxValue) return ((int)fuelTurns, null);
                    break;
                }
                temperature = next;
            }
            return (null, "at least " + predictionLimit.ToString(CultureInfo.InvariantCulture) + " turns");
        }

        private static string FormatFlameTurns(int turns) => turns == 0 ? "0 turns"
            : "about " + turns.ToString(CultureInfo.InvariantCulture) + (turns == 1 ? " turn" : " turns");

        /// <summary>
        /// Compact name list for titles and messages: "water, embers".
        /// Same visibility rules as <see cref="GroundLine"/>, no counts.
        /// </summary>
        public static string GroundSummary(Zone zone, Cell cell)
        {
            var parts = Collect(zone, cell, out _, out bool shaded, withCounts: false, includeFishActivity: true);
            if (parts == null || parts.Count == 0)
                return shaded ? "midday shade" : null;
            if (shaded) parts.Add("midday shade");
            return string.Join(", ", parts);
        }

        // ── Entity afflictions ───────────────────────────────────────
        //
        // Moved here from LookQueryService so the 'c' menu can ask the
        // same question look mode asks — a frozen viper showed its
        // status in look mode and NOT in the interact menu, because the
        // affliction block was private to one surface (the entity-side
        // twin of the Jet Blast tile gap).

        // Calm lives on the target's AI clock. A truce from a conversation
        // can have the same goal but has no fragile spell to count down.
        internal static string CalmLine(Entity entity, Zone zone, Cell cell)
        {
            var peace = entity?.GetPart<BrainPart>()?.FindGoal<NoFightGoal>();
            if (peace == null || !peace.BreakOnDamage || peace.Duration <= 0
                || !WorldResourceActions.DisclosedGroundOccupant(entity, zone, cell)) return null;
            int left = peace.Duration - peace.Age;
            if (left <= 0) return "Calm is ending.";
            return left == 1 ? "Calm has 1 turn left." : $"Calm for up to {left} of its turns.";
        }

        /// <summary>
        /// Append an activity or status heading plus one line per live effect on
        /// <paramref name="entity"/> — the look-mode / FOCUS-panel long
        /// form. No-op for null entities and clean targets, so the
        /// common hover contributes zero lines.
        /// </summary>
        public static void AppendAfflictionLines(Entity entity, List<string> details,
            Zone zone = null, Cell cell = null)
        {
            if (CalmLine(entity, zone, cell) is string calm) details.Add(calm);
            var effectsPart = entity?.GetPart<StatusEffectsPart>();
            if (effectsPart == null)
                return;

            IReadOnlyList<Effect> effects = effectsPart.GetAllEffects();
            string heading = EffectHeading(effects);
            if (heading == null)
                return;

            details.Add(heading);
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] != null)
                    details.Add("- " + EffectDescriber.Describe(effects[i]));
            }
        }

        internal static string EffectHeading(IReadOnlyList<Effect> effects)
        {
            if (effects == null || effects.Count == 0) return null;
            bool activity = false, other = false, harmful = false;
            foreach (var effect in effects)
            {
                if (effect == null) continue;
                if (effect.IsOfTypes(Effect.TYPE_ACTIVITY | Effect.TYPE_VOLUNTARY) && !effect.IsOfType(Effect.TYPE_NEGATIVE))
                    activity = true;
                else
                    other = true;
                harmful |= effect.IsOfType(Effect.TYPE_NEGATIVE);
            }
            if (!other) return activity ? "Activity:" : null;
            return harmful && !activity ? "Afflicted:" : "Status:";
        }


        internal static bool IsDisclosedCell(Zone zone, Cell cell)
        {
            if (zone == null || cell == null || !cell.Explored || !cell.IsVisible
                || cell.ParentZone != zone || zone.GetCell(cell.X, cell.Y) != cell)
                return false;

            var manager = WorldLocationContext.For(zone);
            return manager == null || (manager.ActiveZone == zone
                && manager.CachedZones.TryGetValue(zone.ZoneID, out var current) && current == zone);
        }

        // An ice-sheet object alone does not cause a slide. Read the same
        // contact as movement, including a pool's projected slippery liquid.
        internal static string GritHint(Zone zone, Cell cell)
        {
            const int duration = CombatUtilityActions.GritTurns;
            const string caution = " Other hazards remain.";
            string effect = $"Stops slips for {duration} turns." + caution;
            if (!IsDisclosedCell(zone, cell)) return effect;

            // Applied grit suppresses the slip query even if oil is still underneath.
            var state = zone.TileState.Get(cell.X, cell.Y);
            if (state != null)
                foreach (var layer in state.Residues)
                    if (layer.Id == CombatUtilityActions.GritResidue && layer.Turns > 0)
                    {
                        string left = layer.Turns == 1 ? "1 turn" : $"{layer.Turns} turns";
                        return $"Grit has {left} left. Refresh to {duration} turns." + caution;
                    }

            var slick = LiquidSlipSystem.FindSlipperyLiquid(zone, cell);
            if (slick == null) return "No slip risk now. " + effect;
            int turns = zone.TileState.CoatingTurns(cell.X, cell.Y, slick.Id);
            return $"Slippery {TileStateCatalog.DisplayName(slick.Id)}{FormatTurns(turns, true)}. " + effect;
        }

        private static List<string> Collect(Zone zone, Cell cell, out bool workshopVerge, out bool shaded, bool withCounts, bool includeFishActivity,
            bool includePoisonGas = true)
        {
            workshopVerge = false;
            shaded = false;
            if (!IsDisclosedCell(zone, cell)) return null;

            // Permanent shelter is useful to plan around even before Height.
            // A neighboring wall or a site name alone does not protect this square.
            shaded = cell.IsInterior && BeatingGlareSystem.IsBeatingSurface(zone);

            // Coordinates come from the cell itself, read only after the
            // null guard: the free x,y that used to ride alongside could
            // never legitimately differ from them (adversarial review S1),
            // so the signature no longer offers a way to desync.
            var state = zone.TileState.Get(cell.X, cell.Y);
            string plantingBed = DisclosedPlantingBed(zone, cell);
            bool deck = MorrowfastSceneRuntime.BridgeAnchorDisclosed(cell)
                && MorrowfastSceneRuntime.BridgeDeckAt(cell)?.GetPart<RenderPart>()?.Visible == true;
            workshopVerge = CinderholdLoadingVerge.IsMarked(cell);
            string loadingVerge = workshopVerge ? "workshop loading verge"
                : MorrowfastContent.IsWestBridgeVerge(cell) ? "west-bank loading verge" : null;
            string poisonGas = includePoisonGas && HasDisclosedPoisonGas(zone, cell)
                ? (withCounts ? PoisonGasAdvice : "poison gas") : null;
            string fishActivity = includeFishActivity ? FishPond.DescribeVisibleActivity(zone, cell, WorldClock.CurrentTick) : null;
            string tracks = SandPrintPart.Read(zone, cell);
            string road = RoadWearPart.Disclosed(zone, cell);
            if (state == null)
            {
                if (!deck && plantingBed == null && loadingVerge == null && fishActivity == null && poisonGas == null && tracks == null && road == null) return null;
                var visible = new List<string>();
                if (deck) visible.Add("bridge deck");
                if (loadingVerge != null) visible.Add(loadingVerge);
                if (poisonGas != null) visible.Add(poisonGas);
                if (plantingBed != null) visible.Add(plantingBed);
                if (fishActivity != null) visible.Add(fishActivity);
                if (tracks != null) visible.Add(tracks);
                if (road != null) visible.Add(road);
                return visible;
            }

            var parts = new List<string>();
            if (deck) parts.Add("bridge deck");
            if (loadingVerge != null) parts.Add(loadingVerge);
            if (poisonGas != null) parts.Add(poisonGas);
            bool gritted = LiquidSlipSystem.HasGrit(zone, cell.X, cell.Y);
            for (int i = 0; i < state.Coatings.Count; i++)
            {
                var layer = state.Coatings[i]; bool duplicate = false;
                if (deck && MorrowfastSceneRuntime.RiverCoatingBelowDeck(cell, layer)) continue;
                for (int j = 0; j < i; j++)
                    if (state.Coatings[j].Id == layer.Id && (!deck || !MorrowfastSceneRuntime.RiverCoatingBelowDeck(cell, state.Coatings[j])))
                    { duplicate = true; break; }
                if (duplicate) continue;
                // Multiple finite owners share one named ground condition. Show the longest
                // current lease, not repeated copies of the same liquid in the focus panel.
                var longest = layer;
                for (int j = i + 1; j < state.Coatings.Count; j++)
                    if (state.Coatings[j].Id == layer.Id && state.Coatings[j].Turns > longest.Turns
                        && (!deck || !MorrowfastSceneRuntime.RiverCoatingBelowDeck(cell, state.Coatings[j]))) longest = state.Coatings[j];
                if (longest.Id == "bog-mire" && longest.Turns == ZoneTileState.Permanent
                    && string.IsNullOrEmpty(longest.ProjectionOwnerId) && state.Coatings.Count == 1
                    && FirmMirePart.At(cell) != null)
                    parts.Add("roots over mire");
                else
                    parts.Add(DescribeLayer(longest, withCounts, gritted));
            }
            for (int i = 0; i < state.Residues.Count; i++)
                parts.Add(DescribeLayer(state.Residues[i], withCounts));
            if (state.Heat > 0) parts.Add("hot");
            if (state.Cold > 0) parts.Add("cold");
            if (state.Charge > 0) parts.Add("charged");
            if (!string.IsNullOrEmpty(state.Cloud))
                parts.Add(TileStateCatalog.DisplayName(state.Cloud) + " cloud"
                    + FormatTurns(state.CloudTurns, withCounts)
                    + (state.Cloud == "veil-mist" && state.CloudTurns > 0 ? " (blocks sight)" : ""));
            if (plantingBed != null) parts.Add(plantingBed);
            if (fishActivity != null) parts.Add(fishActivity);
            if (tracks != null) parts.Add(tracks);
            if (road != null) parts.Add(road);
            return parts;
        }

        private static bool HasDisclosedPoisonGas(Zone zone, Cell cell)
        {
            foreach (var owner in cell.Objects)
            {
                var pool = owner?.GetPart<GasPoolPart>();
                if (pool == null || pool.ParentEntity != owner || pool.Density <= 0) continue;
                var poison = owner.GetPart<GasPoisonPart>();
                var render = owner.GetPart<RenderPart>();
                if (poison?.ParentEntity == owner && render?.ParentEntity == owner && render.Visible
                    && owner.SpatialZone == zone && zone.GetEntityCell(owner) == cell) return true;
            }
            return false;
        }

        private static string DisclosedPlantingBed(Zone zone, Cell cell)
        {
            if (!CultivatedSoilPart.IsCultivated(zone, cell)) return null;

            bool disclosedSoil = false;
            foreach (var owner in cell.Objects)
            {
                var render = owner?.GetPart<RenderPart>();
                if (render == null || render.ParentEntity != owner || !render.Visible) continue;

                var crop = owner.GetPart<CropPart>();
                // A visible live crop already supplies its own growth readout.
                // Hidden or foreign parts must not disclose an unseen occupant.
                if (crop != null && crop.ParentEntity == owner && CropTime.IsCurrentOwner(crop, zone)
                    && zone.GetEntityCell(owner) == cell) return null;

                var soil = owner.GetPart<CultivatedSoilPart>();
                var physics = owner.GetPart<PhysicsPart>();
                // Cultivation and visibility must belong to the SAME eligible
                // terrain owner; a visible decorative row cannot vouch for it.
                if (soil != null && soil.ParentEntity == owner && owner.SpatialZone == zone
                    && zone.GetEntityCell(owner) == cell && owner.HasTag("Terrain") && owner.HasTag("Plantable")
                    && !owner.HasTag("Solid") && !owner.HasTag("Creature") && !owner.HasTag("Item")
                    && physics != null && physics.ParentEntity == owner && !physics.Solid && !physics.Takeable
                    && physics.InInventory == null && physics.Equipped == null) disclosedSoil = true;
            }
            if (!disclosedSoil) return null;
            foreach (var owner in cell.Occupants)
                if (FieldworkActions.CoversSoil(owner) && WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell))
                    return "planting bed covered by " + owner.GetDisplayName();
            return "prepared planting bed";
        }

        /// <summary>"ice (4 turns, slippery)" / "ice (slippery)" / "oil".
        /// The slippery flag rides inside the same parenthetical as the
        /// turn count so a coating never grows two brackets. Residues
        /// share this path; their ids are not liquids, so the registry
        /// answers null and they are never flagged.</summary>
        private static string DescribeLayer(ZoneTileState.Layer layer, bool withCounts, bool gritted = false)
        {
            string name = TileStateCatalog.DisplayName(layer.Id);
            string turns = FormatTurns(layer.Turns, withCounts);   // "" or " (N turns)"
            if (layer.Id == "grit" && layer.Turns > 0) return name + turns + " (firm footing)";
            var def = LiquidRegistry.IsInitialized ? LiquidRegistry.Get(layer.Id) : null;
            bool slippery = def != null && def.Slippery && !gritted;
            if (!slippery) return name + turns;
            if (turns.Length == 0) return name + " (slippery)";
            return name + turns.Substring(0, turns.Length - 1) + ", slippery)";
        }

        /// <summary>" (N turns)" / " (1 turn)" — or nothing, when counts
        /// are off or the layer is a permanent projection
        /// (<see cref="ZoneTileState.Permanent"/>: rivers, pools). One
        /// formatter for coatings, residues AND clouds — the cloud branch
        /// used to lack the Permanent guard (adversarial review H9).</summary>
        private static string FormatTurns(int turns, bool withCounts)
        {
            if (!withCounts || turns == ZoneTileState.Permanent)
                return "";
            return " (" + turns + (turns == 1 ? " turn)" : " turns)");
        }
    }
}
