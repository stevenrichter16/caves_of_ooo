namespace CavesOfOoo.Core
{
    /// <summary>
    /// Bleeding: indefinite duration, save-based recovery.
    /// Deals damage each turn. Each EndTurn, rolls Toughness save vs SaveTarget.
    /// SaveTarget decreases by 1 each turn, making recovery progressively easier.
    /// Stacking upgrades damage/save of existing bleed.
    /// </summary>
    public class BleedingEffect : Effect
    {
        public override string DisplayName => "bleeding";

        // WSP6.16 — TYPE_NEGATIVE backfill (see AcidicEffect.cs).
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE;

        /// <summary>Saved inflictor of the first active dose; Owner remains the patient.</summary>
        public Entity DamageSource;
        public string DamageDice;
        public int SaveTarget;
        public System.Random Rng;

        public BleedingEffect(int saveTarget = 15, string damageDice = "1d2", System.Random rng = null)
        {
            Duration = DURATION_INDEFINITE;
            SaveTarget = saveTarget;
            DamageDice = damageDice;
            Rng = rng ?? new System.Random();
        }

        public override void OnApply(Entity target)
        {
            MessageLog.Add(target.GetDisplayName() + " is bleeding!");
        }

        public override void OnRemove(Entity target)
        {
            MessageLog.Add(target.GetDisplayName() + (LastRemovalCause == CAUSE_SAVE_SUCCEEDED
                ? " stops bleeding naturally." : " stops bleeding."));
        }

        public override void OnTurnStart(Entity target, GameEvent context)
        {
            int damage = DiceRoller.Roll(DamageDice, Rng);
            if (damage > 0)
            {
                Zone zone = context?.GetParameter<Zone>("Zone");
                CombatSystem.ApplyDamage(target, damage, DamageSource, zone);
                MessageLog.Add(target.GetDisplayName() + " takes " + damage + " bleed damage.");
            }
        }

        public override void OnTurnEnd(Entity target)
        {
            // Save-based recovery: roll 1d20 + ToughnessMod vs SaveTarget
            int toughMod = StatUtils.GetModifier(target, "Toughness");
            int roll = DiceRoller.Roll(20, Rng) + toughMod;
            if (roll >= SaveTarget)
            {
                // Mark the cause so the EffectRemoved event downstream
                // can distinguish "saved out" from "duration expired" or
                // "external dispel". Listeners read the Cause parameter
                // from the event (StatusEffectsPart.SendRemoved). See
                // Effect.LastRemovalCause docstring.
                LastRemovalCause = CAUSE_SAVE_SUCCEEDED;
                Duration = 0; // will be cleaned up
                return;
            }

            // SaveTarget decreases each turn (gets easier to recover)
            if (SaveTarget > 1)
                SaveTarget--;
        }

        public override bool OnStack(Effect incoming)
        {
            if (incoming is BleedingEffect bleed)
            {
                // Upgrade to the worse of the two
                if (bleed.SaveTarget > SaveTarget)
                    SaveTarget = bleed.SaveTarget;
                if (ExpectedDamage(bleed.DamageDice) > ExpectedDamage(DamageDice))
                    DamageDice = bleed.DamageDice;
                return true;
            }
            return false;
        }

        private static double ExpectedDamage(string dice)
        {
            try
            {
                var parsed = DiceRoller.Parse(dice);
                if (parsed.count <= 0 || parsed.sides <= 0) return double.NegativeInfinity;
                return parsed.count * ((double)parsed.sides + 1d) / 2d + parsed.modifier;
            }
            catch (System.FormatException) { return double.NegativeInfinity; }
            catch (System.OverflowException) { return double.NegativeInfinity; }
        }

        public override string GetRenderColorOverride() => "&r";
    }
}
