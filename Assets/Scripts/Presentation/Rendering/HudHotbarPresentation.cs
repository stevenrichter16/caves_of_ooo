using System;
using System.Text;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    public enum SkillHudIcon { Fallback, EmberSpit, FlamingHands, JetBlast, GroundSurge, RimeGrip, Calm, EnGarde, Lunge, FollowThrough, SharedWound, SaintsLace }

    /// <summary>Bounded display rules only. Never executes or predicts an ability.</summary>
    public static class HudHotbarPresentation
    {
        public static SkillHudIcon IconFor(string sourcePowerClass)
        {
            switch (sourcePowerClass)
            {
                case "Pyromancy_EmberSpit": return SkillHudIcon.EmberSpit;
                case "Pyromancy_FlamingHands": return SkillHudIcon.FlamingHands;
                case "Hydromancy_JetBlast": return SkillHudIcon.JetBlast;
                case "Galvanism_GroundSurge": return SkillHudIcon.GroundSurge;
                case "Cryomancy_RimeGrip": return SkillHudIcon.RimeGrip;
                case "Spellcraft_SharedWound": return SkillHudIcon.SharedWound;
                case "Spellcraft_SaintsLace": return SkillHudIcon.SaintsLace;
                case "Spellcraft_Calm": return SkillHudIcon.Calm;
                case "LongBlades_EnGarde": return SkillHudIcon.EnGarde;
                case "LongBlades_Lunge": return SkillHudIcon.Lunge;
                case "LongBlades_FollowThrough": return SkillHudIcon.FollowThrough;
                default: return SkillHudIcon.Fallback;
            }
        }

        /// <summary>Two bounded rows; > explicitly discloses a remaining suffix.</summary>
        public static void NameLines(string name, out string first, out string second)
        {
            first = second = string.Empty;
            if (string.IsNullOrWhiteSpace(name)) return;
            var normalized = new StringBuilder(name.Length);
            bool space = false;
            foreach (char c in name)
            {
                if (char.IsWhiteSpace(c)) { space = normalized.Length > 0; continue; }
                if (space) normalized.Append(' ');
                normalized.Append(c); space = false;
            }
            string text = normalized.ToString();
            // Reserve name capacity so eight-letter labels such as En Garde
            // wrap into readable words instead of spanning the card's edges.
            const int width = GameplayHotbarLayout.SlotWidth - 1;
            if (text.Length <= width) { first = text; return; }
            int split = text.LastIndexOf(' ', width - 1, width);
            if (split < 1) split = width;
            first = text.Substring(0, split);
            text = text.Substring(split).TrimStart();
            second = Fit(text, width);
        }

        public static string Fit(string text, int width)
        {
            if (width < 1 || string.IsNullOrEmpty(text)) return string.Empty;
            return text.Length <= width ? text : text.Substring(0, width - 1) + ">";
        }

        public static string StateLabel(HotbarSlotSnapshot slot)
        {
            if (!slot.Occupied) return "EMPTY";
            if (slot.Pending) return "AIM";
            if (slot.CooldownRemaining <= 0) return "READY";
            return slot.CooldownRemaining > 999 ? "CD999+" : "CD" + slot.CooldownRemaining;
        }

        public static string TargetLabel(HotbarSlotSnapshot slot)
        {
            switch (slot.TargetingMode)
            {
                case AbilityTargetingMode.SelfCentered: return "self";
                case AbilityTargetingMode.AdjacentCell: return "adjacent";
                case AbilityTargetingMode.CursorCell: return "tile " + slot.Range;
                case AbilityTargetingMode.DirectionLine: return (slot.TargetsCone ? "cone " : "line ") + slot.Range;
                default: return "target " + slot.Range;
            }
        }
    }
}
