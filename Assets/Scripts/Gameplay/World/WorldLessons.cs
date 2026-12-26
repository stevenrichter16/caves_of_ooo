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
        internal static void Witness(Zone zone, int x, int y, TileReactionSystem.TileReaction reaction)
        {
            if (string.IsNullOrEmpty(reaction?.Lesson) || string.IsNullOrEmpty(reaction.LessonText)) return;
            var player = StoryletPart.LocalPlayer;
            if (player == null || !player.HasTag("Player") || zone?.GetEntityCell(player) == null
                || zone.GetCell(x, y)?.IsVisible != true || !MessageLog.CanObserve(player)
                || player.GetStatValue("Hitpoints", 0) <= 0 || CombatSystem.IsDeathHandled(player)) return;
            string key = Prefix + reaction.Lesson;
            if (player.Properties.ContainsKey(key)) return;
            player.Properties[key] = "1";
            MessageLog.Add("You notice: " + reaction.LessonText);
            Diag.Record("event", "WorldLessonLearned", player, null, new { lesson = reaction.Lesson, reaction = reaction.ID, x, y });
            LevelingSystem.AwardLessonXP(player, zone);
        }

        /// <summary>Everything seen or worked out: the ground, then what each kind of
        /// creature is made of, then brewing, in the order the rules are listed.
        /// Read-only; a lesson whose rule was removed is left out.</summary>
        public static IReadOnlyList<string> Read(Entity player)
        {
            var result = new List<string>();
            if (player == null) return result;
            foreach (var reaction in TileReactionSystem.All)
                if (!string.IsNullOrEmpty(reaction.Lesson) && !string.IsNullOrEmpty(reaction.LessonText)
                    && player.Properties.ContainsKey(Prefix + reaction.Lesson) && !result.Contains(reaction.LessonText))
                    result.Add(reaction.LessonText);
            CreatureLessons.AppendTo(player, result);
            var brews = player.GetPart<BrewKnowledgePart>();
            if (brews == null || brews.GetDiscoveredRules().Count == 0) return result;
            foreach (var rule in BrewRuleRegistry.GetAllRules())
                if (brews.Knows(rule.ID) && !string.IsNullOrWhiteSpace(rule.Description))
                    result.Add("Brewing: " + rule.Description);
            return result;
        }
    }
}
