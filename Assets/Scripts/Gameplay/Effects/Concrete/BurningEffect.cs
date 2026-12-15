namespace CavesOfOoo.Core
{
    /// <summary>
    /// Burning: intensity-based fire effect with fuel consumption, heat emission,
    /// and spatial propagation. Replaces the simple duration+damageDice version.
    ///
    /// When the owner has a FuelPart, duration is indefinite (fuel-controlled).
    /// Without FuelPart, falls back to a calculated duration from intensity.
    /// Implements IAuraProvider for the generalized aura system.
    /// </summary>
    public class BurningEffect : Effect, IAuraProvider
    {
        public override string DisplayName => "burning";
        public override BodyAffliction BodyMotion => BodyAffliction.Burning;

        // WSP6.16 — TYPE_NEGATIVE backfill (see AcidicEffect.cs).
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE;

        public float Intensity;
        public bool CompletedNaturally;
        public Entity IgnitionSource;

        /// <summary>The fraction of a fuel-less burn that gets through the target's heat resistance (1 = all of it); set where the effect is applied (<see cref="ElementalStatusResistance"/>).</summary>
        public float DurationScale = 1f;
        public System.Random Rng;

        // Damage tiers by intensity (min damage, max damage)
        private static readonly int[,] DamageTiers =
        {
            { 1, 2 },  // 0.0 - 0.99
            { 1, 4 },  // 1.0 - 1.99
            { 2, 6 },  // 2.0 - 2.99
            { 3, 8 },  // 3.0 - 3.99
            { 4, 10 }, // 4.0 - 4.99
            { 5, 12 }, // 5.0+
        };

        public BurningEffect(float intensity = 1.0f, Entity source = null, System.Random rng = null)
        {
            Intensity = intensity;
            IgnitionSource = source;
            Rng = rng ?? new System.Random();
            // Duration set in OnApply based on FuelPart presence
            Duration = DURATION_INDEFINITE;
        }

        /// <summary>
        /// Fire thaws (Docs/FREEZE-THAW.md), the mirror of "cold defeats fire"
        /// in <see cref="FrozenEffect.OnApply"/>. A flame meeting ice melts
        /// <see cref="FrozenEffect.THAW_PER_BURN_INTENSITY"/> of Cold per point of
        /// intensity, then takes hold as normal. It is deliberately NOT absorbed by
        /// remaining ice: Wet + Frozen + Burning on one target is the three-mark
        /// priming state the consuming rites (Hollow Coin, Sundering Word) are
        /// built on, so a flame thins a freeze but never refuses to light.
        /// </summary>
        public override bool Apply(Entity target)
        {
            target?.GetEffect<FrozenEffect>()?.Thaw(Intensity * FrozenEffect.THAW_PER_BURN_INTENSITY, "ignition");
            return base.Apply(target);
        }

        public override void OnApply(Entity target)
        {
            // If no FuelPart, use fallback duration based on intensity
            var fuel = target.GetPart<FuelPart>();
            if (fuel == null)
                Duration = ElementalStatusResistance.Turns(System.Math.Max(1, (int)System.Math.Ceiling(Intensity * 3)), DurationScale);

            // Heat the entity just above FlameTemperature so it survives
            // a few decay ticks. Without this, ThermalPart.HandleEndTurn
            // immediately extinguishes the just-applied effect because
            // the entity's Temperature is at ambient (~25), well below
            // FlameTemp — the entity has the BurningEffect but isn't
            // actually hot, so ThermalPart's "if you're not at flame
            // temp, you're not burning" invariant kicks in and removes
            // it.
            //
            // The canonical ignition path goes through ThermalPart.TryIgnite
            // (heat → cross flame threshold → apply Burning), which leaves
            // Temperature ≥ FlameTemp by definition. Mid-action paths
            // (FireTrap, FlamingSword on-hit, ConflagrationMutation) skip
            // the heating step and apply BurningEffect directly. This
            // block backfills the missing heat.
            //
            // Buffer of +50 chosen to:
            //   - Survive ~1-2 decay ticks at typical AmbientDecayRate
            //     0.02-0.05 (decay drops Temp by ~10-25 per tick at
            //     FlameTemp=500).
            //   - Not exceed reasonable source temperatures, so it
            //     doesn't break asymptotic-convergence invariants in
            //     tests that fire radiant heat to a 500-joule source.
            //   - Combined with BurningEffect.OnTurnStart's self-heat
            //     (Intensity * 20 joules), keeps the entity hot enough
            //     to support combustion for the effect's natural Duration.
            var thermal = target.GetPart<ThermalPart>();
            if (thermal != null)
            {
                float minTemp = thermal.FlameTemperature + 50f;
                if (thermal.Temperature < minTemp)
                    thermal.Temperature = minTemp;
            }

            MessageLog.AddObserved(target, target.GetDisplayName() + " catches fire!");
        }

        public override void OnRemove(Entity target)
        {
            MessageLog.AddObserved(target, target.GetDisplayName() + " is no longer burning.");
            if (CompletedNaturally && Duration == 0 && LastRemovalCause == CAUSE_DURATION_EXPIRED
                && target.GetPart<FuelPart>() == null && target.GetStatValue("Hitpoints", 1) > 0
                && !CombatSystem.IsDeathHandled(target) && !target.HasEffect<CharredEffect>()
                && !(target.GetPart<DestructiblePart>() is DestructiblePart structure && (structure.Gone || structure.HP <= 0)))
                target.ApplyEffect(new CharredEffect(), IgnitionSource, target.SpatialZone);
        }

        public override void OnTurnStart(Entity target, GameEvent context)
        {
            Zone zone = context?.GetParameter<Zone>("Zone");

            // 1. Consume fuel if available
            var fuel = target.GetPart<FuelPart>();
            if (fuel != null)
            {
                var consumeFuel = GameEvent.New("ConsumeFuel");
                consumeFuel.SetParameter("Intensity", (object)Intensity);
                target.FireEvent(consumeFuel);

                bool exhausted = consumeFuel.GetParameter<bool>("Exhausted");
                string exhaustProduct = consumeFuel.GetStringParameter("ExhaustProduct");
                consumeFuel.Release();

                if (exhausted)
                {
                    // Fuel is gone — transition to smoldering
                    target.ApplyEffect(new SmolderingEffect(), null, zone);
                    target.ApplyEffect(new CharredEffect(), null, zone);

                    // Notify for exhaust product spawning (e.g., AshPile)
                    if (!string.IsNullOrEmpty(exhaustProduct))
                    {
                        var spawnEvent = GameEvent.New("FuelExhausted");
                        spawnEvent.SetParameter("ExhaustProduct", exhaustProduct);
                        spawnEvent.SetParameter("Zone", (object)zone);
                        target.FireEvent(spawnEvent);
                        spawnEvent.Release();
                    }

                    Duration = 0; // mark for removal
                    return;
                }
            }

            // 2. Deal damage based on intensity tier. Use the typed-Damage
            // overload with the "Fire" attribute so HeatResistance routes
            // correctly (the int overload strips attributes — pre-fix bug
            // where fire-immune creatures still burned). Mirrors the on-hit
            // weapon path which already routes through ApplyResistances.
            //
            // Log the POST-resistance amount: ApplyDamage mutates
            // fireDmg.Amount in place via ApplyResistances (CombatSystem.cs
            // ~line 701), so reading fireDmg.Amount after the call gives
            // the actually-applied damage. Logging the pre-resistance roll
            // (the prior bug) misled players into thinking resistance
            // wasn't firing — e.g., "takes 2 fire damage" appeared on a
            // HR=50 target where the actual HP delta was 1.
            int rolledAmount = RollDamage();
            if (rolledAmount > 0)
            {
                var fireDmg = new Damage(rolledAmount);
                fireDmg.AddAttribute("Fire");
                // RouteDamage rather than ApplyDamage: a burning hedgerow
                // has structural HP, not a Hitpoints stat, and ApplyDamage
                // early-outs on those. Before this, scenery could be set
                // alight and then burn indefinitely without ever being
                // consumed.
                int landed = DestructionSystem.RouteDamage(target, fireDmg, IgnitionSource, zone, narrateStrike: false);
                // Report the returned figure, not fireDmg.Amount. The
                // creature path mutates Amount in place via ApplyResistances
                // so reading it back was correct there — but the object path
                // subtracts Hardness inside DestructionSystem and never
                // touches the Damage object, so a stone wall would have been
                // reported as taking the full pre-hardness roll. Same class
                // of lying-message bug this block already exists to fix.
                MessageLog.Add(target.GetDisplayName() + " takes " + landed + " fire damage.");
            }

            // 3. Emit heat to self, enough to actually stay alight.
            //
            // Ambient decay pulls a burning thing back toward room
            // temperature every turn. The old flat Intensity * 20 did not
            // cover that on anything heavy — a burning tree (capacity 2.5)
            // lost about 7 degrees a turn and would drop below its own
            // flame point, so ThermalPart.TryExtinguish put the fire out
            // from underneath the effect. FireDose.SelfSustain offsets the
            // decay it is actually losing, plus a little for intensity.
            var thermal = target.GetPart<ThermalPart>();
            if (thermal != null)
            {
                var selfHeat = GameEvent.New("ApplyHeat");
                selfHeat.SetParameter("Joules", (object)FireDose.SelfSustain(
                    Intensity, thermal.HeatCapacity, thermal.Temperature,
                    thermal.AmbientTemperature, thermal.AmbientDecayRate));
                selfHeat.SetParameter("Radiant", (object)false);
                selfHeat.SetParameter("Source", (object)target);
                target.FireEvent(selfHeat);
                selfHeat.Release();
            }

            // 4. Evaluate material reactions (data-driven bonuses)
            MaterialReactionResolver.EvaluateReactions(target, zone, this);

            // 5. Emit heat to adjacent cells for spatial propagation.
            //
            // Intensity * 30 was 3.75 joules per neighbour once
            // EmitHeatToAdjacent split it eight ways, which put an adjacent
            // bush's EQUILIBRIUM temperature at 100 degrees against a flame
            // point of 320 — fire could not spread at all, at any
            // intensity, for any duration. (An earlier commit claimed the
            // thermal model provided an inherent rate limit against a fire
            // eating a whole zone; it did, but only because nothing ever
            // caught.) At FireDose.SpreadTotal an adjacent bush catches in
            // about three turns: visible, and slow enough to walk away
            // from.
            if (zone != null)
                MaterialSimSystem.EmitHeatToAdjacent(
                    target, zone, Intensity * FireDose.SpreadTotal);
        }

        public override void OnTurnEnd(Entity target, GameEvent context)
        {
            int before = Duration;
            base.OnTurnEnd(target, context);
            CompletedNaturally = before > 0 && Duration == 0 && target.GetPart<FuelPart>() == null;
        }

        public override bool OnStack(Effect incoming)
        {
            if (incoming is BurningEffect burn)
            {
                Intensity = System.Math.Min(Intensity + burn.Intensity * 0.5f, 5.0f);

                // Docs/COMBAT-SYSTEM-AUDIT-2026-07.md — "most recent igniter
                // wins". Per-turn fire damage (OnTurnStart) attributes to
                // IgnitionSource; without this reassignment, re-igniting an
                // already-burning target with a different attacker left tick
                // damage (and any burn-tick kill) credited to the stale
                // original igniter instead of whoever is currently burning
                // the target.
                IgnitionSource = burn.IgnitionSource;
                return true;
            }
            return false;
        }

        public override string GetRenderColorOverride() => "&*R"; // HDR — see GRAPHICS.md §3.B.3

        public AsciiFxTheme GetAuraTheme() => AsciiFxTheme.Fire;

        private int RollDamage()
        {
            int tier = (int)Intensity;
            if (tier < 0) tier = 0;
            if (tier >= DamageTiers.GetLength(0)) tier = DamageTiers.GetLength(0) - 1;

            int min = DamageTiers[tier, 0];
            int max = DamageTiers[tier, 1];
            return Rng.Next(min, max + 1);
        }
    }
}
