using System;
using System.Collections.Generic;
using System.Globalization;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Read the authored product's effects without creating an item or running its events.</summary>
    internal static class PackRecipeEffects
    {
        // Keep the compact comparison and the long description on the same numbers.
        internal static (string Damage, int Pen, int Hit, string OnHit) WeaponStats(Dictionary<string, string> weapon, GearPlan plan)
        {
            string attributes = Read(weapon, "Attributes"), damage = Read(weapon, "BaseDamage"), onHit = Read(weapon, "OnHitEffectsRaw");
            int pen = Number(weapon, "PenBonus"), hit = Number(weapon, "HitBonus");
            if (string.IsNullOrWhiteSpace(damage)) damage = "1d2";
            return plan == null ? (damage, pen, hit, onHit)
                : (plan.Damage(damage, attributes), plan.Pen(pen, attributes), plan.Hit(hit), plan.OnHit(onHit));
        }

        internal static (int Armor, int Dodge) ArmorStats(Dictionary<string, string> armor, GearPlan plan)
        {
            int av = Number(armor, "AV"), dv = Number(armor, "DV");
            return (plan?.AV(av) ?? av, plan?.DV(dv) ?? dv);
        }

        internal static (string Details, IReadOnlyList<string> Highlights, string Purpose) FromBlueprint(EntityFactory factory, string product,
            GearPlan plan = null, bool besideTable = false)
        {
            if (string.IsNullOrEmpty(product) || factory?.Blueprints.TryGetValue(product, out var blueprint) != true)
                return default;

            var lines = new List<string>();
            var highlights = new List<string>();
            if (blueprint.Parts.TryGetValue("WeaponComponent", out var component))
            {
                if (WeaponForgingService.IsBladeSlot(Read(component, "Slot")))
                {
                    string damage = Read(component, "BaseDamage");
                    if (string.IsNullOrWhiteSpace(damage)) damage = "1d2";
                    lines.Add("Weapon damage: " + damage + " per penetration.");
                    highlights.Add(damage + " weapon damage");
                }
                AddBonus(lines, highlights, "Hit bonus", "hit", Number(component, "HitBonus"));
                AddBonus(lines, highlights, "Penetration bonus", "penetration", Number(component, "PenBonus"));
                int cap = Number(component, "MaxStrengthBonus", -1);
                if (cap >= 0)
                {
                    lines.Add("Weapon Strength cap: " + cap + " from this component.");
                    highlights.Add("Strength cap " + cap);
                }
                AddOnHit(lines, highlights, Read(component, "OnHitEffectSpec"));
            }
            if (blueprint.Parts.TryGetValue("MeleeWeapon", out var weapon))
            {
                var (damage, pen, hit, onHit) = WeaponStats(weapon, plan);
                if (!besideTable)
                {
                    lines.Add("Weapon damage: " + damage + " per penetration.");
                    highlights.Add(damage + " weapon damage");
                }
                AddBonus(lines, highlights, "Hit bonus", "hit", hit);
                if (!besideTable) AddBonus(lines, highlights, "Penetration bonus", "penetration", pen);
                AddOnHit(lines, highlights, onHit);
                if (plan?.EnhancementText() is string edge) lines.Add(edge + ".");
            }
            if (blueprint.Parts.TryGetValue("Armor", out var armor))
            {
                var (av, dv) = ArmorStats(armor, plan);
                if (!besideTable)
                {
                    AddBonus(lines, highlights, "Armor value", "AV", av);
                    AddBonus(lines, highlights, "Dodge value", "DV", dv);
                }
            }
            string worn = blueprint.Parts.TryGetValue("Equippable", out var equippable) ? Read(equippable, "EquipBonuses") : "";
            foreach (var bonus in StatModifiers.Parse(plan?.Bonuses(worn) ?? worn))
            {
                string label = ItemExamineService.BonusLabel(bonus.StatName);
                AddBonus(lines, highlights, label, label.ToLowerInvariant(), bonus.Amount);
            }
            bool gear = armor != null || weapon != null && blueprint.Parts.ContainsKey("Physics");
            bool metal = plan?.Swap != null ? MaterialTraits.HasTag(plan.Swap.MaterialTags, "Metal") : gear && MaterialTraits.IsMetal(blueprint);
            if (armor != null && metal) AddBonus(lines, highlights, "Shock resistance", "shock resistance", -MaterialTraits.ShockPerPiece);
            if (!string.IsNullOrEmpty(plan?.Note)) lines.Add(plan.Note);
            else if (gear && metal) lines.Add("Iron can be improved twice, other materials once.");
            else if (weapon != null && blueprint.Parts.TryGetValue("Material", out var stuff) && MaterialTraits.HasTag(Read(stuff, "MaterialTagsRaw"), "Bone")) lines.Add(BoneDipping.About);
            if (blueprint.Parts.TryGetValue("CureTonic", out var cure) && Read(cure, "CureEffect") == nameof(BleedingEffect))
            {
                lines.Add("Stops bleeding when applied. Restores no health.");
                highlights.Add("Stops bleeding");
            }
            if (blueprint.Parts.TryGetValue("Reagent", out var reagent) && Read(reagent, "FlavorText") is { Length: > 0 } properties)
                lines.Add(properties);
            if (blueprint.Parts.TryGetValue("Food", out var food))
            {
                if (Read(food, "Healing") is { Length: > 0 } healing && healing != "0")
                {
                    highlights.Add("Heals " + healing + " HP");
                    lines.Add("Heals " + healing + " HP when eaten.");
                }
                string stat = Read(food, "MealStat");
                int bonus = Number(food, "MealBonus");
                int duration = Number(food, "MealDuration", 100);
                string meal = FoodPart.DescribeMeal(stat, bonus, duration);
                if (!string.IsNullOrEmpty(meal))
                {
                    lines.Add(meal);
                    string label = PreparedMealEffect.Label(stat).Replace(" resistance", " resist", StringComparison.Ordinal);
                    highlights.Add("+" + bonus + " " + label + " (" + duration + " turns)");
                }
            }
            return (lines.Count == 0 ? null : string.Join("\n", lines), highlights.Count == 0 ? null : highlights,
                Purpose(blueprint, product));
        }

        private static string Purpose(Blueprint blueprint, string product)
        {
            if (SlingGearPart.ProductUse(product) is string sling) return sling;
            if (blueprint.Parts.ContainsKey("CastNet")) return "Catch one fish immediately from a shoal near the bank. After a cast the fish stay deep for a day.";
            if (blueprint.Parts.ContainsKey("Hoe")) return "Till soil near you so you can plant seeds.";
            if (product == "SerratedEdgeComponent") return "Fit it to a weapon for a chance to cause bleeding on damaging hits.";
            if (blueprint.Parts.TryGetValue("WeaponComponent", out var component))
            {
                string slot = Read(component, "Slot");
                if (WeaponForgingService.IsHaftSlot(slot)) return "Use it as the handle when making a weapon.";
                if (WeaponForgingService.IsBindingSlot(slot)) return "Use it to fasten a weapon's head to its handle.";
                if (WeaponForgingService.IsBladeSlot(slot)) return "Use it as the striking part when making a weapon.";
            }
            if (product == SaltCuring.Product) return "Carry two fish as one light meal. Eat it or feed a wounded companion or a porter working for you.";
            if (blueprint.Parts.ContainsKey("Food")) return "Eat it as a prepared meal.";
            return product switch
            {
                "CampBox" => "Carry up to 12 stacks of supplies or set it down at camp.",
                "FieldSatchel" => "Carry up to six stacks of supplies in your pack.",
                "BaseChest" => "Set it down to store up to 24 stacks of supplies at your base.",
                "TonicFlask" => "Carry up to four units of liquid or use it to bottle one dose of a brew.",
                "ClayFlask" => "Carry up to twelve units of liquid or use it to bottle one dose of a brew.",
                "HingedTimberDoor" => "Set it in a gap. Walk through when open. Close it to block movement and sight.",
                "CampBedroll" => "Set it down and stand on it to sleep. Take it up to carry it again.",
                "TimberWallPanel" => "Set it down to block movement and sight. Take it up to carry it again.",
                "CampGuard" => "Set it near camp equipment to protect the site.",
                "CampPumpIntake" => "Brace a hand pump beside mire to move liquid to a nearby outlet.",
                "KnotflaxBandage" => "Apply it to a bleeding wound.",
                "ConcentratedMendleaf" or "CleansedGrovePulp" => "Use it as an ingredient in healing tonics.",
                "HandPump" => "Move liquid from a pool to a nearby outlet.",
                "HandSieve" => "Separate loose material by grain size.",
                "CargoSled" => "Haul heavy supplies in one load.",
                "HandBellows" => "Move a thin gas cloud aside or blow chaff out of a sieve.",
                "HearthNozzle" => "Direct heat from a hearth onto a nearby tile.",
                "DischargeRod" => "Store a spark and release it onto a nearby tile.",
                "SteamCondenser" => "Collect water from steam venting nearby.",
                "PaleSalt" => "Salt fresh perch for the road or use it at a forge to enhance equipment.",
                "SilverSand" => "Use it to repair a well's filtration ring.",
                "CuredLeatherOffcut" => "Cut it into a weapon binding.",
                "RecoveredIronBlank" => "Shape it into an iron spike.",
                "SalvagedTimber" => "Use it to make camp equipment or repair woodwork.",
                "FireClay" => "Use it to line or repair equipment that handles heat.",
                "KnotflaxSeed" => "Plant it in a prepared bed to grow knotflax.",
                _ => null
            };
        }

        private static void AddOnHit(List<string> lines, List<string> highlights, string specs)
        {
            var previewRandom = new Random(0);
            foreach (var spec in OnHitEffectSpec.Parse(specs))
            {
                var effect = OnHitEffectFactory.Create(spec, null, previewRandom);
                if (effect == null) continue;
                int chance = Math.Clamp(spec.ChancePercent, 0, 100);
                lines.Add("On damaging hits, " + chance + "% chance. " + EffectDescriber.Describe(effect));
                string label = effect is BleedingEffect ? "bleed" : effect.DisplayName;
                highlights.Add(chance + "% " + label + " on damaging hit");
            }
        }

        private static void AddBonus(List<string> lines, List<string> highlights, string name, string shortName, int bonus)
        {
            if (bonus == 0) return;
            string amount = bonus.ToString("+0;-0", CultureInfo.InvariantCulture);
            lines.Add(name + ": " + amount + ".");
            highlights.Add(amount + " " + shortName);
        }

        private static string Read(Dictionary<string, string> fields, string key)
            => fields.TryGetValue(key, out var value) ? value : "";

        private static int Number(Dictionary<string, string> fields, string key, int fallback = 0)
            => int.TryParse(Read(fields, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    }
}
