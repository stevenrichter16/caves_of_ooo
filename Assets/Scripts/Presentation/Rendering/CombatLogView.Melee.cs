using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal static partial class CombatLogView
    {
        // The weapon position is shared with skills. Keep this distinct from
        // cyan conditions, amber misses and the red/green HP changes.
        internal static readonly Color SkillInk = new(.79f, .68f, 1f);
        internal static readonly Color SpellInk = new(.43f, .73f, 1f);

        internal static string SpellName(CombatInteraction entry, bool compact = false)
        {
            string name = entry == null ? "" : View(entry).Spell;
            if (!compact) return name;
            if (name.StartsWith("Rite of the ", StringComparison.Ordinal)) return name.Substring("Rite of the ".Length);
            return name.StartsWith("Rite of ", StringComparison.Ordinal) ? name.Substring("Rite of ".Length) : name;
        }

        // Snapshot-only projection shared by the sidebar and both readers.
        // Repaint and paging should not reparse a fight or pin a previous life.
        static readonly ConditionalWeakTable<CombatInteraction, Encounter> encounters = new();
        static Encounter View(CombatInteraction entry) => encounters.GetValue(entry, e => new Encounter(e));

        internal static string Heading(CombatInteraction entry, bool compact = false)
        {
            string title = View(entry).Title;
            return compact ? title.Replace("Your Rite of the ", "Your ") : title;
        }

        const string Arrow = " -> ";

        static string AttackTitle(string title)
        {
            const string player = "You attack ";
            const string attacks = " attacks ";
            if (title.StartsWith("You strike ", StringComparison.Ordinal)) return "You" + Arrow + title.Substring("You strike ".Length);
            if (title.StartsWith(player, StringComparison.Ordinal)) return "You" + Arrow + title.Substring(player.Length);
            int split = title.IndexOf(attacks, StringComparison.Ordinal);
            return split > 0 ? title.Substring(0, split) + Arrow + title.Substring(split + attacks.Length) : title;
        }

        static bool IsSwing(CombatFact fact) =>
            fact.Kind is CombatChange.Strike or CombatChange.Parry ||
            fact.Kind == CombatChange.Miss && fact.Text != "Missed" && !fact.Text.StartsWith("Dissipated") ||
            fact.Kind == CombatChange.Block && fact.Text.Contains(Arrow);

        // Before skill contacts were recorded, the original strike, miss
        // or parry contained the visible target. Never infer it from HP loss.
        static string RecordedPair(CombatFact fact, string actor)
        {
            string text = fact.Text;
            int split = text.IndexOf("    ", StringComparison.Ordinal);
            if (split > 0 && text.IndexOf(Arrow, split, StringComparison.Ordinal) >= 0)
                return CombatHistory.Capital(text.Substring(split + 4));
            string miss = actor + (actor == "You" ? " miss " : " misses ");
            if (fact.Kind == CombatChange.Miss && text.StartsWith(miss, StringComparison.Ordinal))
                return actor + Arrow + text.Substring(miss.Length);
            if (fact.Kind != CombatChange.Parry) return null;
            if (text.StartsWith("You parry ", StringComparison.Ordinal)) return actor + Arrow + "you";
            int parry = text.IndexOf(" parries ", StringComparison.Ordinal);
            return parry > 0 ? actor + Arrow + text.Substring(0, parry) : null;
        }

        sealed class Encounter
        {
            public readonly string Title;
            public readonly string Spell = "";
            public readonly List<CombatFact> Facts;
            readonly bool[] skills;
            public bool SkillAt(int index) => skills != null && skills[index];

            public Encounter(CombatInteraction entry)
            {
                Title = AttackTitle(entry.Title);
                var raw = entry.Facts;
                Facts = new List<CombatFact>(raw.Count);
                string actor = null, move = null;
                if (!string.IsNullOrEmpty(entry.Power))
                {
                    int possessive = entry.Title.LastIndexOf("'s ", StringComparison.Ordinal);
                    if (entry.Title.StartsWith("Your ", StringComparison.Ordinal))
                    {
                        actor = "You";
                        move = entry.Title.Substring(5);
                    }
                    else if (possessive > 0)
                    {
                        actor = entry.Title.Substring(0, possessive);
                        move = entry.Title.Substring(possessive + 3);
                    }
                }

                int start = 0;
                if (raw.Count > 0 && raw[0].Kind == CombatChange.Contact &&
                    raw[0].Text.StartsWith(CombatHistory.CastPrefix, StringComparison.Ordinal))
                {
                    Spell = raw[0].Subject;
                    Title = raw[0].Text.Substring(CombatHistory.CastPrefix.Length);
                    start = 1;
                }
                else if (actor != null && raw.Count > 0 && raw[0].Kind == CombatChange.Contact &&
                         raw[0].Text == "Hit" && !string.IsNullOrEmpty(raw[0].Subject))
                {
                    // Earlier bolts already saved an explicit first contact.
                    // Other old spells retain their caption without guessing a target.
                    Spell = move;
                    Title = actor + Arrow + (raw[0].Subject == "You" ? "you" : raw[0].Subject);
                }
                if (Spell.Length > 0) actor = move = null;

                string first = null;
                for (int i = start; i < raw.Count; i++)
                {
                    var f = DisplayFact(raw[i]);
                    string skill = null, pair = null;
                    if (f.Kind == CombatChange.Contact && f.Text.Contains(Arrow))
                    {
                        skill = f.Subject;
                        int split = f.Text.IndexOf("    ", StringComparison.Ordinal);
                        pair = split < 0 ? f.Text : f.Text.Substring(split + 4);
                        if (split < 0 && i + 1 < raw.Count && IsSwing(raw[i + 1]))
                            f = raw[++i];
                        else if (split >= 0)
                        {
                            int arrow = pair.IndexOf(Arrow, StringComparison.Ordinal);
                            if (arrow > 0)
                                f = new CombatFact(f.Kind, skill, f.Text.Substring(0, split) + "    " +
                                    pair.Substring(arrow + Arrow.Length), 0, 0, 0);
                        }
                    }
                    else if (f.Kind == CombatChange.Contact && f.Text == "Attacked an unseen target" &&
                             actor != null && f.Subject == actor && (i == 0 || raw[i - 1].Kind != CombatChange.Counter))
                    {
                        skill = move;
                        pair = actor + Arrow + "unseen target";
                    }
                    else if (IsSwing(f))
                    {
                        // A parry or miss may be answered in the same record.
                        // A counter's target must never replace the initiator's.
                        if (i > 0 && raw[i - 1].Kind == CombatChange.Counter)
                        {
                            if (raw[i - 1].Text != "Counterattack") skill = raw[i - 1].Text;
                        }
                        else if (actor != null)
                        {
                            pair = RecordedPair(f, actor);
                            if (pair != null) skill = move;
                        }
                    }

                    if (!string.IsNullOrEmpty(skill))
                    {
                        skills ??= new bool[raw.Count];
                        skills[Facts.Count] = true;
                        f = new CombatFact(f.Kind, skill, f.Text, f.Before, f.After, f.Origin);
                        if (pair != null && skill == move)
                        {
                            if (first == null) Title = first = pair;
                            else if (pair != first) Title = actor + Arrow + "multiple targets";
                        }
                    }
                    Facts.Add(f);
                }
            }
        }
    }
}
