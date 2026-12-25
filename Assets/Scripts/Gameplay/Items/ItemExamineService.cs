using System;
using System.Collections.Generic;
using System.Globalization;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Read-only item mechanics for both world Examine and inventory popups.
    /// These are this item's contributions, not the inspecting actor's final
    /// combat totals. Name, flavor, enhancements and afflictions belong to
    /// ExaminablePart and are intentionally absent from this detail block.
    /// </summary>
    public static class ItemExamineService
    {
        /// <summary>
        /// Describe the live fields of an Item-tagged weapon, armor, tonic or liquid vessel.
        /// False means no supported details; callers preserve ordinary Examine.
        /// Previews construct effects without applying them or using game RNG.
        /// </summary>
        public static bool TryDescribeDetails(Entity item, out string details)
        {
            details = null;
            if (item == null || !item.HasTag("Item")) return false;

            var lines = new List<string>();
            if (TryDescribeEquipmentDetails(item, out string equipmentDetails))
                lines.Add(equipmentDetails);

            if (item.HasTag("StudyCopy") && item.HasPart<GrimoirePart>())
                lines.Add("The scribe’s study mark is on the cover. You can teach from this copy, but no merchant will buy it.");
            if (GrimoirePart.IsBlankCopy(item))
                lines.Add("No rite is written here. Once the village oven or lantern is repaired, use these pages to teach the baker or lantern warden how to tend it.");

            var schematic = item.GetPart<SchematicPart>();
            if (schematic != null) lines.Add(schematic.DescribeAvailability());

            var food = item.GetPart<FoodPart>();
            if (food != null)
            {
                lines.Add("Eat one unit." + (string.IsNullOrWhiteSpace(food.Healing) ? "" : " Heals " + food.Healing + " HP."));
                string meal = FoodPart.DescribeMeal(food);
                if (!string.IsNullOrEmpty(meal)) lines.Add(meal);
            }

            var vessel = item.GetPart<LiquidVesselPart>();
            if (vessel != null)
            {
                bool valid = vessel.Capacity > 0 && vessel.Volume >= 0 && vessel.Volume <= vessel.Capacity
                    && (vessel.Volume == 0 ? string.IsNullOrEmpty(vessel.LiquidId)
                        : !string.IsNullOrEmpty(vessel.LiquidId) && LiquidRegistry.Get(vessel.LiquidId) != null);
                if (valid)
                {
                    string contents = vessel.Volume == 0 ? "empty"
                        : LiquidRegistry.Get(vessel.LiquidId).DisplayName ?? vessel.LiquidId;
                    lines.Add("Contents: " + contents + " (" + vessel.Volume.ToString(CultureInfo.InvariantCulture)
                        + "/" + vessel.Capacity.ToString(CultureInfo.InvariantCulture) + " volume).");
                    if (vessel.Volume > 0) { string traits = LiquidRegistry.Get(vessel.LiquidId).DescribeTraits(); if (traits.Length > 0) lines.Add(traits); }
                    var proofing = vessel.Volume > 0 ? ProofingRegistry.ByLiquid(vessel.LiquidId) : null;
                    if (proofing != null)
                        lines.Add("Coat a garment from it: one unit gives +" + ProofingRules.CoatAmount + " " + proofing.Label + " resistance for " + ProofingRules.CoatTurns + " worn turns, and blunts " + proofing.Status
                            + ". A trough proofs one for good with " + ProofingRules.PermanentUnits + " units and " + ProofingRules.PermanentClay + " fire clay.");
                }
                else lines.Add("Liquid contents are invalid; fill and pour are unavailable.");
            }

            if (TonicExamineService.TryDescribeDetails(item, out string tonic))
            {
                if (lines.Count > 0) lines.Add("");
                lines.Add(tonic);
            }
            string tactics = ItemTacticalUseDescription.Describe(item);
            if (!string.IsNullOrEmpty(tactics)) lines.Add(tactics);
            string impact = ThrownImpact.For(item).Description;
            if (impact != null) lines.Add(impact);
            if (lines.Count == 0) return false;
            details = string.Join("\n", lines);
            return true;
        }

        private static AnnouncementSection DescribeTorch(Entity item)
        {
            if (!CellStatusReadout.TryTorchLines(item, out string fuel, out string flame, out string state,
                out string litDuration)) return null;
            const string heading = "Flame and fuel";
            string reading = fuel + "\n" + flame;
            if (state == null)
                return new AnnouncementSection(heading, reading + "\nLight reading unavailable.", AnnouncementTone.Normal, reading);

            reading += "\n" + state + ".";
            // A destructive fire can still consume fuel. Only describe the regular
            // per-turn cost of a healthy tool flame, independent of paid ignition.
            if (item.GetEffect<BurningEffect>() is { Duration: not 0 } fire && fire.Owner == item)
                return new AnnouncementSection(heading, reading);

            string use = "", overview = fuel + "\n" + state + ".";
            if (item.GetPart<TorchLightPart>().ControlledFlameActive)
            {
                const string packed = "In your pack it gives no light and uses no fuel per turn.";
                use = "\nHeld or set down, it gives light and burns fuel.\n" + packed;
                overview = fuel + "\nLit · " + (litDuration ?? "duration unavailable")
                    + "\nPacked · no light or fuel use per turn.";
            }
            overview += "\nIgnite from hand or pack when lit and dry.";
            string refill = "\nTo refuel, extinguish it if lit and put it in your pack. Use lamp oil or an oil-filled flask"
                + $" to add up to {TorchRefuelPart.FuelPerMeasure} fuel per measure."
                + "\nHold it or set it down to relight it beside a fire.";
            return new AnnouncementSection(heading, reading + use + refill, AnnouncementTone.Normal, overview);
        }

        /// <summary>Live equipment contributions, including a body's untagged natural weapon.
        /// This formatter does not establish ownership or equip eligibility; callers must do so.</summary>
        public static bool TryDescribeEquipmentDetails(Entity item, out string details)
        {
            details = null;
            if (!TryDescribeEquipmentSections(item, out var sections)) return false;
            var text = new List<string>();
            foreach (var section in sections) text.Add(section.Text);
            details = string.Join("\n", text);
            return true;
        }

        /// <summary>The same live item contributions, with explicit section boundaries.
        /// This captures facts, not equip eligibility or the inspecting character's totals.</summary>
        public static bool TryDescribeEquipmentSections(Entity item, out IReadOnlyList<AnnouncementSection> sections)
        {
            sections = null;
            if (item == null) return false;
            var result = new List<AnnouncementSection>();
            var lines = new List<string>();
            if (item.HasTag("Item") && DescribeTorch(item) is AnnouncementSection flame)
                result.Add(flame);

            var weapon = item.GetPart<MeleeWeaponPart>();
            if (weapon != null)
            {
                lines.Clear(); DescribeWeapon(weapon, lines);
                var damage = new Damage(0);
                damage.AddAttributes(weapon.Attributes);
                var elements = new List<string>();
                if (damage.IsHeatDamage()) elements.Add("heat");
                if (damage.IsColdDamage()) elements.Add("cold");
                if (damage.IsElectricDamage()) elements.Add("shock");
                if (damage.IsAcidDamage()) elements.Add("acid");
                string overview = string.Join("\n", lines.GetRange(0, 3));
                if (elements.Count > 0) overview += "\nDamage type: " + string.Join(", ", elements) + ".";
                if (item.GetPart<WeaponTemperPart>() is { TemperCount: > 0 } temper)
                {
                    string history = $"Quenches {temper.TemperCount}/{WeaponTemperingService.MaxTempers}.";
                    if (temper.HpPenaltyTotal > 0 && item.GetStat("Hitpoints") != null)
                        history += $" Max durability down {temper.HpPenaltyTotal}.";
                    lines.Add(history);
                    overview += "\n" + history;
                }
                result.Add(new AnnouncementSection("Combat", string.Join("\n", lines),
                    AnnouncementTone.Normal, overview));
            }
            var armor = item.GetPart<ArmorPart>();
            if (armor != null)
            {
                lines.Clear();
                lines.Add("Armor value (AV): " + Signed(armor.AV) + ".");
                lines.Add("Dodge value (DV): " + Signed(armor.DV) + ".");
                if (armor.SpeedPenalty != 0)
                    lines.Add("Speed: " + Signed(-(long)armor.SpeedPenalty) + " while equipped.");
                string overview = "Armor value (AV): " + Signed(armor.AV) + ".\nDodge value (DV): " + Signed(armor.DV) + "."
                    + (armor.SpeedPenalty != 0 ? "\nSpeed: " + Signed(-(long)armor.SpeedPenalty) + " while equipped." : "");
                lines.Add("AV protects a struck body location, not the whole body.");
                result.Add(new AnnouncementSection("Protection", string.Join("\n", lines), AnnouncementTone.Normal, overview));
            }
            var equipment = item.GetPart<EquippablePart>();
            if (equipment != null)
            {
                result.Add(new AnnouncementSection("Equip slots", "Equip slots: " + string.Join(",", equipment.GetSlotArray()) + "."));
                lines.Clear();
                var bonuses = DescribeEquipBonuses(equipment.EquipBonuses, lines);
                string skills = DescribeSkillBonuses(equipment.EquipSkillBonuses);
                if (skills.Length > 0) bonuses.Add("Skills: " + skills);
                if (skills.Length > 0)
                    lines.Add("Skills while equipped: " + skills
                        + ". Grants unlearned skills; ranks stop at each skill's maximum."
                        + " Does not spend or grant skill points.");
                if (lines.Count > 0)
                    result.Add(new AnnouncementSection("Equipped bonuses", string.Join("\n", lines),
                        AnnouncementTone.Normal, string.Join("\n", bonuses)));
            }
            if (weapon != null)
            {
                lines.Clear(); DescribeWeaponEffects(weapon, lines, out string overview);
                if (lines.Count > 0)
                    result.Add(new AnnouncementSection("On-hit effects", string.Join("\n", lines),
                        AnnouncementTone.Normal, overview));
            }
            if (result.Count == 0) return false;
            sections = result.AsReadOnly();
            return true;
        }

        private static void DescribeWeapon(MeleeWeaponPart weapon, List<string> lines)
        {
            lines.Add("Damage: " + (weapon.BaseDamage ?? "1d2") + " per penetration.");
            lines.Add("Hit bonus: " + Signed(weapon.HitBonus) + ".");
            lines.Add("Penetration bonus: " + Signed(weapon.PenBonus) + ".");
            int cap = weapon.MaxStrengthBonus < 0
                ? CombatSystem.LEGACY_UNCAPPED_MAX_STR_BONUS : weapon.MaxStrengthBonus;
            lines.Add("Penetration uses " + (weapon.Stat ?? "Strength")
                + " modifier (cap " + cap.ToString(CultureInfo.InvariantCulture) + ").");
            if (!string.IsNullOrWhiteSpace(weapon.Attributes))
                lines.Add("Attributes: " + weapon.Attributes.Trim() + ".");

        }

        private static void DescribeWeaponEffects(MeleeWeaponPart weapon, List<string> lines, out string overview)
        {
            var attempts = new List<string>();
            var damage = new Damage(0);
            damage.AddAttribute("Melee");
            damage.AddAttribute(weapon.Stat ?? "Strength");
            damage.AddAttributes(weapon.Attributes);
            // Match the class dispatcher's predicates, including Cudgel as
            // an alias for Bludgeoning. No target or combat event is created.
            var previewRng = new Random(0);
            if (damage.IsBludgeoningDamage())
                AddAttempt(attempts, OnHitClassEffects.BLUDGEONING_STUN_CHANCE_PERCENT,
                    new StunnedEffect(OnHitClassEffects.BLUDGEONING_STUN_DURATION,
                        OnHitClassEffects.BLUDGEONING_STUN_SAVE_TARGET, previewRng));
            if (damage.HasAttribute("Cutting"))
                AddAttempt(attempts, OnHitClassEffects.CUTTING_BLEED_CHANCE_PERCENT,
                    new BleedingEffect(OnHitClassEffects.CUTTING_BLEED_SAVE_TARGET,
                        OnHitClassEffects.CUTTING_BLEED_DAMAGE_DICE, previewRng));
            if (damage.HasAttribute("Piercing"))
                AddAttempt(attempts, OnHitClassEffects.PIERCING_CONFUSE_CHANCE_PERCENT,
                    new ConfusedEffect(OnHitClassEffects.PIERCING_CONFUSE_DURATION));

            int classEffects = attempts.Count;
            // Parse on inspection rather than mutating the weapon's combat
            // cache. The shared parser preserves combat's invalid-row policy.
            foreach (var spec in OnHitEffectSpec.Parse(weapon.OnHitEffectsRaw))
            {
                Effect effect = OnHitEffectFactory.Create(spec, null, previewRng);
                if (effect == null)
                    attempts.Add("Unknown on-hit effect '" + spec.EffectName + "' has no effect.");
                else AddAttempt(attempts, spec.ChancePercent, effect);
            }
            if (attempts.Count > 0)
            {
                lines.Add("On damaging hits, independent attempts (targets may resist):");
                // A distinct marker avoids confusing these factual attempts
                // with ExaminablePart's existing enhancement bullet contract.
                foreach (string attempt in attempts) lines.Add("  " + attempt);
            }
            var displayed = attempts.GetRange(classEffects, attempts.Count - classEffects);
            displayed.AddRange(attempts.GetRange(0, classEffects));
            overview = string.Join("\n", displayed);
        }

        private static void AddAttempt(List<string> attempts, int chance, Effect effect)
        {
            // Combat rolls Next(100); authored values above 100 still mean
            // certainty at the roll gate, not an impossible percentage.
            int effectiveChance = Math.Max(0, Math.Min(100, chance));
            attempts.Add(effectiveChance.ToString(CultureInfo.InvariantCulture)
                + "%: " + EffectDescriber.Describe(effect));
        }

        private static List<string> DescribeEquipBonuses(string raw, List<string> lines)
        {
            var bonuses = new List<string>();
            var overview = new List<string>();
            foreach (var modifier in StatModifiers.Parse(raw))
            {
                bonuses.Add(modifier.StatName + " " + Signed(modifier.Amount));
                string label = modifier.StatName switch
                {
                    "HeatResistance" => "Heat resistance",
                    "ColdResistance" => "Cold resistance",
                    "ElectricResistance" => "Shock resistance",
                    "AcidResistance" => "Acid resistance",
                    _ => modifier.StatName
                };
                overview.Add(label + " " + Signed(modifier.Amount));
            }
            if (bonuses.Count > 0)
                lines.Add("Equip bonuses (if the stat exists): " + string.Join(", ", bonuses) + ".");
            return overview;
        }

        private static string Signed(long value)
            => (value >= 0 ? "+" : "") + value.ToString(CultureInfo.InvariantCulture);

        public static string DescribeSkillBonuses(string raw)
        {
            var bonuses = new List<string>();
            foreach (var modifier in SkillModifiers.Parse(raw))
                bonuses.Add(SkillModifiers.GetDisplayName(modifier.StatName) + " " + Signed(modifier.Amount));
            return string.Join(", ", bonuses);
        }
    }
}
