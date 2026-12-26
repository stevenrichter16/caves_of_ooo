using System;
using System.Collections.Generic;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// What the world has shown this traveler (Docs/SYSTEMIC-DEPTH.md §S5).
    /// The first time a ground reaction happens in the player's sight it is
    /// put into words once and kept in the journal. Nothing is written for a
    /// reaction that has not been seen, so the page is a memory and never a
    /// hint. Words live in the reaction's own data.
    ///
    /// Stored as ordinary saved player properties, like the other field notes.
    /// </summary>
    public static class WorldLessons
    {
        public const string Prefix = "WorldLesson.v1:";

        /// <summary>Called by the reaction itself, after its consequences.</summary>
        internal static void Witness(Zone zone, int x, int y, TileReactionSystem.TileReaction reaction, bool witnessedEffect)
        {
            if (string.IsNullOrEmpty(reaction?.Lesson) || string.IsNullOrEmpty(reaction.LessonText)) return;
            if (zone?.GetCell(x, y)?.IsVisible != true) return;
            bool expanded = witnessedEffect && !string.IsNullOrEmpty(reaction.AffectedLessonText);
            Learn(zone, reaction.Lesson, expanded ? reaction.AffectedLessonText : reaction.LessonText,
                reaction.ID, x, y, expanded);
        }

        /// <summary>A thing's own material answered what was done to it: raw food cooked, ice melted, frozen metal cracked (S55).</summary>
        internal static void Witness(Zone zone, int x, int y, MaterialReactionBlueprint reaction)
        {
            if (string.IsNullOrEmpty(reaction?.Lesson) || string.IsNullOrEmpty(reaction.LessonText)
                || zone?.GetCell(x, y)?.IsVisible != true) return;
            Learn(zone, reaction.Lesson, reaction.LessonText, reaction.ID, x, y);
        }

        /// <summary>A liquid did something to whoever wears it, in the player's sight (S54).</summary>
        internal static void WitnessLiquid(Entity wearer, LiquidDefinition liquid)
        {
            string text = LiquidWords.Lesson(liquid);
            var zone = wearer?.SpatialZone;
            if (text == null || zone == null) return;
            var at = zone.GetEntityPosition(wearer);
            Learn(zone, LiquidKey + liquid.Id, text, liquid.Id, at.x, at.y);
        }

        const string LiquidKey = "liquid:";

        static void Learn(Zone zone, string lesson, string text, string cause, int x, int y, bool expanded = false)
        {
            var player = StoryletPart.LocalPlayer;
            if (player == null || !player.HasTag("Player") || zone?.GetEntityCell(player) == null || !MessageLog.CanObserve(player)
                || player.GetStatValue("Hitpoints", 0) <= 0 || CombatSystem.IsDeathHandled(player)) return;
            string key = Prefix + lesson;
            // Existing saves have "1" for a witnessed reaction. Only a witnessed
            // effect earns the longer wording. Never pay twice or revert it.
            bool known = player.Properties.TryGetValue(key, out string prior);
            if (known && (!expanded || prior == "2")) return;
            player.Properties[key] = expanded ? "2" : "1";
            MessageLog.Add("You notice: " + text);
            Diag.Record("event", "WorldLessonLearned", player, null, new { lesson, reaction = cause, x, y });
            if (!known) LevelingSystem.AwardLessonXP(player, zone);
        }

        /// <summary>Everything seen or worked out: the ground, then materials, then strange liquids, then what each kind of
        /// creature is made of, then brewing, in the order the rules are listed.
        /// Read-only; a lesson whose rule was removed is left out.</summary>
        public static IReadOnlyList<string> Read(Entity player)
        {
            var result = new List<string>();
            if (player == null) return result;
            foreach (var reaction in TileReactionSystem.All)
                if (!string.IsNullOrEmpty(reaction.Lesson) && !string.IsNullOrEmpty(reaction.LessonText)
                    && player.Properties.TryGetValue(Prefix + reaction.Lesson, out string stage))
                {
                    string text = stage == "2" && !string.IsNullOrEmpty(reaction.AffectedLessonText)
                        ? reaction.AffectedLessonText : reaction.LessonText;
                    if (!result.Contains(text)) result.Add(text);
                }
            foreach (var reaction in MaterialReactionResolver.All)
                if (!string.IsNullOrEmpty(reaction.Lesson) && !string.IsNullOrEmpty(reaction.LessonText)
                    && player.Properties.ContainsKey(Prefix + reaction.Lesson) && !result.Contains(reaction.LessonText))
                    result.Add(reaction.LessonText);
            AppendLiquids(player, result);
            CreatureLessons.AppendTo(player, result);
            var brews = player.GetPart<BrewKnowledgePart>();
            if (brews == null || brews.GetDiscoveredRules().Count == 0) return result;
            foreach (var rule in BrewRuleRegistry.GetAllRules())
                if (brews.Knows(rule.ID) && !string.IsNullOrWhiteSpace(rule.Description))
                    result.Add("Brewing: " + rule.Description);
            return result;
        }

        static void AppendLiquids(Entity player, List<string> lines)
        {
            const string known = Prefix + LiquidKey;
            int first = lines.Count;
            foreach (var key in player.Properties.Keys)
                if (key.StartsWith(known, StringComparison.Ordinal) && LiquidWords.Lesson(LiquidRegistry.Get(key.Substring(known.Length))) is string text)
                    lines.Add(text);
            lines.Sort(first, lines.Count - first, StringComparer.Ordinal);
        }
    }
}
