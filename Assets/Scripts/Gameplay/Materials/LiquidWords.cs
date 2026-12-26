using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// What a liquid does to whoever wears it, in words, read from the liquid's own definition
    /// (Docs/SYSTEMIC-DEPTH.md S54). Shared by the status line, the ground reader and the journal,
    /// so a liquid can never do something its words leave out.
    /// </summary>
    public static class LiquidWords
    {
        /// <summary>The unusual things: saving a life, throwing blows back, mending, giving light.
        /// Each reads after "a coat of this ...".</summary>
        public static void AppendStrange(LiquidDefinition def, List<string> facts)
        {
            if (def == null) return;
            if (def.DeathAnchorPercent > 0) facts.Add("undoes one killing blow, and is spent");
            if (def.PreventDeath) facts.Add("lets no single blow kill");
            if (def.BlockAction) facts.Add("holds its wearer still");
            if (def.ReflectPercent > 0) facts.Add("throws " + def.ReflectPercent + "% of each blow back");
            if (def.PerTurnDamage?.Amount < 0) facts.Add("mends " + -def.PerTurnDamage.Amount + " HP a turn");
            if (def.HpRewindOnTurnEnd) facts.Add("winds back the hurt of each turn as it ends");
            if (def.KnockbackOnHit) facts.Add("sends its wearer sliding at every blow");
            if (!string.IsNullOrEmpty(def.ImmuneElement)) facts.Add("stops " + def.ImmuneElement.ToLowerInvariant() + " damage entirely");
            if (def.LightRadius > 0) facts.Add("gives off light");
        }

        /// <summary>Everything a coat does, as short sentences for the wearer's status.</summary>
        public static string WhileWorn(LiquidDefinition def)
        {
            if (def == null) return "";
            var facts = new List<string>();
            AppendStrange(def, facts);
            if (def.PerTurnDamage?.Amount > 0)
                facts.Add("does " + def.PerTurnDamage.Amount + " " + (def.PerTurnDamage.Type ?? "").ToLowerInvariant() + " damage a turn");
            if (def.Conductivity >= LiquidCoveredEffect.CONDUCTIVITY_AMPLIFY_THRESHOLD) facts.Add("makes shocks bite deeper");
            if (def.FireDampen > 0) facts.Add("takes " + def.FireDampen + "% off fire damage");
            string mods = Mods(def);
            if (mods.Length > 0) facts.Add(mods);
            string text = "";
            foreach (string fact in facts) text += " " + CreatureLessons.Capital(fact) + ".";
            if (def.Combustibility >= LiquidCoveredEffect.COMBUSTIBLE_AMPLIFY_THRESHOLD) text += " Fire bites deeper while it lasts.";
            return text;
        }

        /// <summary>The journal's line for a liquid whose doing was witnessed. Null when there is nothing strange in it.</summary>
        public static string Lesson(LiquidDefinition def)
        {
            var facts = new List<string>();
            AppendStrange(def, facts);
            return facts.Count == 0 || string.IsNullOrWhiteSpace(def.DisplayName) ? null
                : "A coat of " + def.DisplayName + " " + string.Join("; it ", facts) + ".";
        }

        static string Mods(LiquidDefinition def)
        {
            var parts = new List<string>();
            Append(def.StatModifiers, parts); Append(def.ResistanceModifiers, parts);
            return string.Join(", ", parts);
        }

        static void Append(List<LiquidStatMod> mods, List<string> parts)
        {
            if (mods == null) return;
            foreach (var mod in mods)
                if (mod != null && mod.Delta != 0 && !string.IsNullOrEmpty(mod.Stat))
                    parts.Add(mod.Stat.Replace("Resistance", " resistance") + " " + (mod.Delta > 0 ? "+" : "") + mod.Delta);
        }
    }
}
