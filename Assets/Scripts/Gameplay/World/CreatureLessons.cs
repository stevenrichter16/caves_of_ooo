using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    /// <summary>How one element took on one hit, once the body, its gear and whatever it is soaked in have had their say.
    /// <see cref="Percent"/> is the resistance that answered it: below zero it bit deeper. Empty when nothing about the hit changed.</summary>
    internal readonly struct ElementBite
    {
        public readonly string Stat; public readonly int Percent;
        public ElementBite(string stat, int percent) { Stat = stat; Percent = percent; }
        /// <summary>A hit with two elements in it speaks of the one that mattered more.</summary>
        public ElementBite Or(ElementBite other) => Math.Abs(other.Percent) > Math.Abs(Percent) ? other : this;
    }

    /// <summary>Something the player has just found out about a kind of creature. It is kept already; telling it says the line and pays for having worked it out.</summary>
    internal sealed class CreatureLesson
    {
        readonly Entity _player, _creature; readonly Zone _zone; readonly string _line;
        public CreatureLesson(Entity player, Entity creature, Zone zone, string line) { _player = player; _creature = creature; _zone = zone; _line = line; }
        public void Tell()
        {
            MessageLog.Add(_line);
            LevelingSystem.AwardLessonXP(_player, _zone, _creature);
        }
    }

    /// <summary>What a hit has to add about its element: a few words behind its own line, or something learned after it.</summary>
    internal readonly struct ElementAside
    {
        readonly string _behind; readonly CreatureLesson _after;
        public ElementAside(string behind, CreatureLesson after) { _behind = behind; _after = after; }
        /// <summary>Nothing new to notice, but something to say.</summary>
        public bool Known => _behind != null;
        /// <summary>Logs the hit's line (none when null) with whatever belongs to it.</summary>
        public void Tell(string line, bool alone = false)
        {
            if (line != null) MessageLog.Add(alone ? line : line + _behind);
            _after?.Tell();
        }
    }

    /// <summary>
    /// What hitting things has shown this traveler (Docs/SYSTEMIC-DEPTH.md §S50). A hit that bites deeper than it should, or hardly at all, says so. The first time the player sees it, it
    /// is put into words once and kept for that kind of creature: Look and Examine repeat it from then on, and the journal lists it with the other lessons.
    ///
    /// <para>Only what the kind itself is made of is kept. Worn metal, a coating or a ward changes the hit and is said there, and proves nothing about the next one.</para>
    ///
    /// <para>The same page holds what a kind can be seen to do (§S51), such as keeping clear of a flame. That is noticed by watching, not by hitting.</para>
    ///
    /// Stored as ordinary saved player properties under the kind's own name, like the other field notes.
    /// </summary>
    public static class CreatureLessons
    {
        public const string Prefix = "CreatureLesson.v1:";

        static string Word(string stat) => stat == ElementalStatusResistance.Heat ? "heat" : stat == ElementalStatusResistance.Cold ? "cold"
            : stat == ElementalStatusResistance.Electric ? "shock" : stat == ElementalStatusResistance.Acid ? "acid" : null;

        /// <summary>What a habit looks like, in words that follow the creature's name.</summary>
        internal static string HabitWords(string habit) => habit switch
        {
            FireShy.Habit => "keeps clear of an open flame",
            "meat" => "turns aside for meat",
            "carrion" => "turns aside for the dead",
            "food" => "turns aside for food",
            "loot" => "stops for anything worth picking up",
            "bides" => "waits for you to come close",
            "rooted" => "will not come after anyone",
            "trails" => "hangs back until you are weak",
            "mirrors" => "moves only when you move",
            "post" => "will not go far from its own ground",
            "flits" => "bites and is out of reach again",
            "bluffs" => "beats the ground first, and lets anyone go who backs away",
            "anyone" => "strikes whatever is beside it, friend or not",
            "driven" => "moves off from whoever comes near",
            "sound" => "hunts by sound",
            "windup" => "draws back before it strikes",
            Willpower.Habit => "soon shakes off whatever clouds its mind",
            _ => habit != null && habit.StartsWith(Breathes, StringComparison.Ordinal) && habit.Length > Breathes.Length ? habit + " and takes no harm" : null
        };

        /// <summary>Start of the habit of a kind some gas cannot touch; the gas's own name follows (S55).</summary>
        internal const string Breathes = "breathes ";

        /// <summary>Resistances that read the same to the player.</summary>
        static int Grade(int percent) => percent < 0 ? -1 : percent == 0 ? 0 : percent < 50 ? 1 : percent < 100 ? 2 : 3;

        /// <summary>"heat bites deep", and with someone named, "heat bites deep into the ice wight".</summary>
        static string Verdict(string stat, int percent, string whom = null)
        {
            string element = Word(stat), space = whom == null ? "" : " " + whom;
            switch (Grade(percent))
            {
                case -1: return element + " bites deep" + (whom == null ? "" : " into" + space);
                case 1: return element + " bites" + space + " less than it should";
                case 2: return element + " barely bites" + space;
                default: return element + " does nothing" + (whom == null ? "" : " to" + space);
            }
        }

        /// <summary>"The heat bites deep."</summary>
        internal static string Sentence(ElementBite bite, string whom = null) => "The " + Verdict(bite.Stat, bite.Percent, whom) + ".";

        /// <summary>Keeps what the player just saw. The lesson to tell when it is new about this kind of creature, otherwise null.</summary>
        internal static CreatureLesson Learn(Entity creature, Zone zone, ElementBite bite)
        {
            if (bite.Stat == null || creature == null || !creature.HasTag("Creature") || creature.HasTag("Player")) return null;
            int own = Own(creature, bite.Stat);
            if (own == 0 || Grade(own) != Grade(bite.Percent)) return null;
            if (!Watching(creature, zone, out var player)) return null;
            string kind = Kind(creature), key = Prefix + kind;
            player.Properties.TryGetValue(key, out var raw); var seen = Parse(raw);
            int at = seen.FindIndex(s => s.Stat == bite.Stat);
            if (at >= 0 && Grade(seen[at].Percent) == Grade(own)) return null;
            if (at >= 0) seen[at] = new ElementBite(bite.Stat, own); else seen.Add(new ElementBite(bite.Stat, own));
            var page = seen.ConvertAll(s => s.Stat + ":" + s.Percent); page.AddRange(Habits(raw)); player.Properties[key] = string.Join(",", page);
            Diag.Record("event", "CreatureLessonLearned", player, creature, new { kind, stat = bite.Stat, percent = own });
            return new CreatureLesson(player, creature, zone, "You notice: " + Verdict(bite.Stat, own, Named(kind)) + ".");
        }

        /// <summary>Keeps something the player just saw this kind of creature do. The lesson to tell when it is new, otherwise null.</summary>
        internal static CreatureLesson LearnHabit(Entity creature, Zone zone, string habit)
        {
            if (creature == null || creature.HasTag("Player") || HabitWords(habit) is not string words || !Watching(creature, zone, out var player)) return null;
            string kind = Kind(creature), key = Prefix + kind; player.Properties.TryGetValue(key, out var raw);
            if (Habits(raw).Contains(habit)) return null;
            player.Properties[key] = string.IsNullOrEmpty(raw) ? habit : raw + "," + habit;
            Diag.Record("event", "CreatureLessonLearned", player, creature, new { kind, habit });
            return new CreatureLesson(player, creature, zone, "You notice: " + Named(kind) + " " + words + ".");
        }

        /// <summary>Is the player here, alive, and looking at it?</summary>
        static bool Watching(Entity creature, Zone zone, out Entity player)
        {
            player = StoryletPart.LocalPlayer;
            return player != null && player.HasTag("Player") && zone?.GetEntityCell(player) != null && MessageLog.CanObserve(player) && MessageLog.CanObserve(creature)
                && player.GetStatValue("Hitpoints", 0) > 0 && !CombatSystem.IsDeathHandled(player);
        }

        static string Named(string kind) => char.IsUpper(kind[0]) || kind.StartsWith("the ", StringComparison.Ordinal) ? kind : "the " + kind;

        /// <summary>"heat bites deep; cold does nothing" for a creature of a kind the player has seen that about, else null. Read-only.</summary>
        public static string Seen(Entity player, Entity creature)
            => player != null && creature != null && creature.HasTag("Creature") && !creature.HasTag("Player")
                && player.Properties.TryGetValue(Prefix + Kind(creature), out var raw) ? Describe(raw) : null;

        /// <summary>One line per kind for the journal, by name.</summary>
        internal static void AppendTo(Entity player, List<string> lines)
        {
            int first = lines.Count;
            foreach (var pair in player.Properties)
                if (pair.Key.StartsWith(Prefix, StringComparison.Ordinal) && pair.Key.Length > Prefix.Length && Describe(pair.Value) is string words)
                    lines.Add(Capital(pair.Key.Substring(Prefix.Length)) + ": " + words + ".");
            lines.Sort(first, lines.Count - first, StringComparer.Ordinal);
        }

        internal static string Capital(string words) => char.ToUpperInvariant(words[0]) + words.Substring(1);

        static string Describe(string raw)
        {
            var words = Parse(raw).ConvertAll(s => Verdict(s.Stat, s.Percent)); words.AddRange(Habits(raw).ConvertAll(HabitWords));
            return words.Count == 0 ? null : string.Join("; ", words);
        }

        static List<string> Habits(string raw)
        {
            var seen = new List<string>();
            if (!string.IsNullOrEmpty(raw)) foreach (string entry in raw.Split(',')) if (HabitWords(entry) != null && !seen.Contains(entry)) seen.Add(entry);
            return seen;
        }

        static List<ElementBite> Parse(string raw)
        {
            var seen = new List<ElementBite>();
            if (string.IsNullOrEmpty(raw)) return seen;
            foreach (string entry in raw.Split(','))
            {
                int colon = entry.IndexOf(':');
                if (colon > 0 && Word(entry.Substring(0, colon)) != null && int.TryParse(entry.Substring(colon + 1), out int percent) && percent != 0)
                    seen.Add(new ElementBite(entry.Substring(0, colon), percent));
            }
            return seen;
        }

        static EntityFactory Factory(Entity creature) => creature.ContentFactory ?? HarvestablePart.Factory;

        /// <summary>What it is called when it is nobody in particular.</summary>
        static string Kind(Entity creature)
        {
            string kind = Factory(creature)?.GetBlueprintDisplayName(creature.BlueprintName);
            return !string.IsNullOrEmpty(kind) ? kind : string.IsNullOrEmpty(creature.GetDisplayName()) ? "creature" : creature.GetDisplayName();
        }

        /// <summary>What its kind is, whatever has been done to this one (plasma, for one, shifts the stat itself).</summary>
        static int Own(Entity creature, string stat)
        {
            var blueprints = string.IsNullOrEmpty(creature.BlueprintName) ? null : Factory(creature)?.Blueprints;
            if (blueprints != null && blueprints.TryGetValue(creature.BlueprintName, out var kind)) return kind.Stats.TryGetValue(stat, out var own) ? own.Value : 0;
            return creature.GetStat(stat)?.BaseValue ?? 0;
        }
    }
}
