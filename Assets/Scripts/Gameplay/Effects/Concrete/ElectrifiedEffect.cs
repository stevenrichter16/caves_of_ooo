namespace CavesOfOoo.Core
{
    /// <summary>
    /// Electrified: short-duration charge that stuns creatures on apply,
    /// chains along conductive materials on each turn end, and is
    /// amplified by moisture. Drives lightning_plus_conductor reactions.
    /// </summary>
    public class ElectrifiedEffect : Effect
    {
        public override BodyAffliction BodyMotion => BodyAffliction.Shock;

        public override string DisplayName => "electrified";

        // WSP6.16 — TYPE_NEGATIVE backfill (see AcidicEffect.cs).
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE;

        /// <summary>Joules-equivalent charge. Higher = longer chain and stronger zap.</summary>
        public float Charge;

        // Saved with the status. A wet junction can amplify a pulse once.
        // Reaching a fresh piece of metal does not create a new power source.
        public int ConductedHops;
        public bool MoistureAmplified;
        public string PreviousConductorId;

        /// <summary>First applied source, retained across refreshes and conductive hops.
        /// Ambient charge and older saves have no source.</summary>
        public Entity DamageSource;

        /// <summary>The fraction of the contact stun that gets through the target's electric resistance (1 = all of it); set where the effect is applied (<see cref="ElementalStatusResistance"/>).</summary>
        public float StunScale = 1f;

        /// <summary>Contact-stun ceiling (turns); Toughness saves shorten it.</summary>
        public const int CONTACT_STUN_DURATION = 2;

        /// <summary>Contact-stun save DC: 1d20 + Toughness mod vs this, per turn.</summary>
        public const int CONTACT_STUN_SAVE_TARGET = 16;

        public ElectrifiedEffect(float charge = 1.0f)
        {
            Charge = charge < 0f ? 0f : charge;
            Duration = 2;
        }

        public override void OnApply(Entity target)
        {
            ReportObservedOnset(target, target.GetDisplayName() + " is electrified!");
            MaterialTraits.ReportShock(target);

            // Wet targets receive amplified charge (and the effect lingers
            // longer). LQ.5 generalization (additive OR): a conductive
            // liquid coat amplifies charge the same way moisture does.
            // Water coats already satisfy `moist` via divergence #3's
            // WetEffect, so every pinned ElectrifiedEffectDamageTests
            // stays green (none add a coat); this clause only newly fires
            // for conductive NON-water coats (brine, …).
            var wet = target.GetEffect<WetEffect>();
            bool moist = wet?.AmplifiesShock == true;

            bool conductiveCoat = false;
            var coat = target.GetEffect<LiquidCoveredEffect>();
            if (coat != null && LiquidRegistry.IsInitialized)
            {
                var ldef = LiquidRegistry.Get(coat.LiquidId);
                if (ldef != null &&
                    ldef.Conductivity >= LiquidCoveredEffect.CONDUCTIVITY_AMPLIFY_THRESHOLD)
                    conductiveCoat = true;
            }

            if (moist || conductiveCoat)
            {
                if (!MoistureAmplified) Charge *= 2f;
                MoistureAmplified = true;
                Duration += 1;
            }

            // Stun creatures on contact. Non-creatures (props) ignore the stun
            // but still carry the Electrified state for propagation.
            // User-directed retune (2026-07-19): 2-turn ceiling with a
            // Toughness save each turn to shake it off early — tough
            // creatures recover fast, frail ones convulse the full ride.
            // Fires on APPLY only (not per tick), so no stun-lock.
            if (target.HasTag("Creature"))
            {
                target.ApplyEffect(new StunnedEffect(
                    duration: ElementalStatusResistance.Turns(CONTACT_STUN_DURATION, StunScale),
                    saveTarget: CONTACT_STUN_SAVE_TARGET), null, null);
            }
        }

        /// <summary>
        /// Per-turn lightning damage tick. Damage =
        /// <c>1 + floor(Charge × 1.5)</c>, attributed as <c>Lightning</c>
        /// so it routes through <c>ElectricResistance</c> in
        /// <see cref="CombatSystem.ApplyResistances"/>. Mirrors
        /// <see cref="BurningEffect.OnTurnStart"/>'s damage tick to give
        /// <see cref="ElectrifiedEffect"/> parity with Fire/Acid as a
        /// damage-over-time effect — pre-fix it was a stun-only control
        /// effect, asymmetric with the rest of the elemental row.
        ///
        /// <para>Skipped if charge is 0 (degenerate input — e.g. a
        /// fully-decayed effect that hasn't been removed yet).</para>
        /// </summary>
        public override void OnTurnStart(Entity target, GameEvent context)
        {
            if (Charge <= 0f) return;
            if (target == null) return;
            if (target.GetStatValue("Hitpoints", 0) <= 0) return;

            int amount = 1 + (int)System.Math.Floor(Charge * 1.5f);
            if (amount <= 0) return;

            var damage = new Damage(amount);
            damage.AddAttribute("Lightning");

            Zone zone = context?.GetParameter<Zone>("Zone");
            ApplyPeriodicDamage(target, damage, DamageSource, zone, "electric shock", reportZero: false);
        }

        public override void OnRemove(Entity target)
        {
            ReportObservedRemoval(target, target.GetDisplayName() + " is no longer electrified.");
        }

        public override void OnTurnEnd(Entity target, GameEvent context)
        {
            // Propagate along conductors during the sim tick so chains resolve
            // during the turn, not at application time. Fire this from OnTurnEnd
            // rather than OnTurnStart so passive electrified props (which only
            // receive EndTurn via MaterialSimSystem's passive loop, never
            // BeginTakeAction) still chain. Burning electrified entities also
            // receive EndTurn via the burning-list pass, so this single hook
            // covers both cases without double-firing.
            var chain = GameEvent.New("TryChainElectricity");
            chain.SetParameter("Charge", (object)Charge);
            chain.SetParameter("Pulse", this);
            chain.SetParameter("Zone", context?.GetParameter<Zone>("Zone"));
            chain.SetParameter("Source", (object)target);
            chain.SetParameter("DamageSource", (object)DamageSource);
            target.FireEvent(chain);
            chain.Release();

            // Default duration decrement — preserved from base Effect.OnTurnEnd.
            if (Duration > 0)
                Duration--;
        }

        public override bool OnStack(Effect incoming)
        {
            if (incoming is ElectrifiedEffect zap)
            {
                // A fresh applied shock can power the line again. A weaker
                // refresh can't multiply an existing moisture bonus.
                if (zap.Charge > 0f && zap.ConductedHops < ConductedHops)
                {
                    ConductedHops = zap.ConductedHops;
                    PreviousConductorId = zap.PreviousConductorId;
                }
                if (zap.Charge > Charge) MoistureAmplified = zap.MoistureAmplified;
                Charge = System.Math.Max(Charge, zap.Charge);
                Duration = System.Math.Max(Duration, zap.Duration);
                return true;
            }
            return false;
        }

        public override string GetRenderColorOverride() => "&*Y"; // HDR — see GRAPHICS.md §3.B.3
    }
}
