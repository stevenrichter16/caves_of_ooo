using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    /// <summary>Shared cursor for the live sidebar and both history renderers.
    /// Indices are absolute. Only the unpinned live view follows arriving events.</summary>
    internal static class CombatLogView
    {
        static int session = -1, selected = -1, start, revision;
        static bool? chosen;
        static bool reading, frozen;
        public static bool Reading => reading;
        public static int First { get { Sync(); return start; } }
        public static int Index { get { Sync(); return selected; } }
        public static int Newer => Math.Max(0, CombatHistory.Count - 1 - Index);
        public static CombatInteraction Current => CombatHistory.At(Index);
        public static int Revision { get { Sync(); return revision; } }
        public static bool Combat
        {
            get
            {
                Sync();
                return chosen ?? (reading ? frozen : selected >= 0 && (Newer > 0 || MessageLog.Count - CombatHistory.LastWorldLine < 3));
            }
        }

        static int count;
        static void Sync()
        {
            if (session != CombatHistory.Generation)
            {
                session = CombatHistory.Generation;
                count = start = 0;
                selected = -1;
                chosen = null;
                reading = false;
                revision++;
            }
            if (count == CombatHistory.Count) return;
            bool follow = selected < 0 || !reading && selected == count - 1;
            count = CombatHistory.Count;
            if (follow) { selected = count - 1; start = Math.Max(0, count - 3); }
            revision++;
        }

        internal static void Focus(bool value)
        {
            Sync();
            if (value) frozen = Combat;
            reading = value;
            revision++;
        }

        internal static void Show(bool combat)
        {
            Sync();
            chosen = combat;
            revision++;
        }

        internal static void Select(int index)
        {
            Sync();
            if (count == 0) return;
            selected = Mathf.Clamp(index, 0, count - 1);
            start = Math.Max(0, Math.Min(start, selected));
            if (selected >= start + 3) start = selected - 2;
            revision++;
        }

        internal static void Scroll(int direction)
        {
            Select(Index + direction);
            if (!reading && direction < 0) start = Math.Max(0, selected - 2);
        }

        internal readonly struct Line
        {
            public readonly string Text;
            public readonly Color Ink;
            public readonly int Priority;
            public Line(string text, Color ink, int priority) { Text = text; Ink = ink; Priority = priority; }
        }

        internal static readonly Color Cyan = new(.40f, .85f, .88f);
        internal static Color ColorFor(CombatChange kind) => kind switch
        {
            CombatChange.Damage or CombatChange.Death => LRed,
            CombatChange.Healing => LGreen,
            CombatChange.Spent or CombatChange.Applied or CombatChange.LostTurn or CombatChange.Ground => Cyan,
            CombatChange.Detail or CombatChange.Accuracy or CombatChange.Cost => LMuted,
            CombatChange.Contact or CombatChange.Strike => LInk,
            _ => LGold
        };

        // Costs live alongside the title. Fold a single source into its mark,
        // retaining every subsequent change as a row in its original position.
        internal readonly struct Row
        {
            public readonly CombatFact Fact;
            public readonly string Source;
            public Row(CombatFact fact, string source) { Fact = fact; Source = source; }
        }

        internal static string BuildRows(CombatInteraction entry, List<Row> rows)
        {
            rows.Clear();
            if (entry == null) return "";
            string cost = "";
            var facts = entry.Facts;
            for (int i = 0; i < facts.Count; i++)
            {
                var fact = facts[i];
                if (fact.Kind == CombatChange.Cost && fact.Subject.Length == 0 &&
                    cost.Length + fact.Text.Length <= 48 && facts.Count > 1)
                {
                    cost += (cost.Length == 0 ? "" : "     /     ") + fact.Text;
                    continue;
                }
                if (i + 1 < facts.Count && fact.Kind == CombatChange.Contact &&
                    facts[i + 1].Kind == CombatChange.Healing && fact.Subject == facts[i + 1].Subject)
                {
                    rows.Add(new Row(facts[++i], fact.Text));
                    continue;
                }
                string source = "";
                if (fact.Kind == CombatChange.Spent && i + 1 < facts.Count && facts[i + 1].Origin > 0)
                {
                    source = facts[++i].Text;
                }
                else if (fact.Kind == CombatChange.Miss && i + 1 < facts.Count &&
                    facts[i + 1].Kind == CombatChange.Accuracy)
                    source = facts[++i].Text;
                rows.Add(new Row(fact, source));
            }
            if (rows.Count != 0) return cost;
            foreach (var fact in facts) rows.Add(new Row(fact, ""));
            return "";
        }

        // Reuse the same small, legible elemental pictograms the hotbar uses.
        // The text always identifies the precise skill.
        internal static SkillHudIcon Icon(CombatInteraction entry) => entry.Power switch
        {
            "Cryomancy_RimeNova" or "Rites_ShatteredRime" or "Cryomancy_IceLance" => SkillHudIcon.RimeGrip,
            "Hydromancy_Undertow" or "Hydromancy_DrenchLob" => SkillHudIcon.JetBlast,
            "Rites_StormAnvil" or "Rites_HangingBolt" => SkillHudIcon.GroundSurge,
            "Pyromancy_Kindle" => SkillHudIcon.EmberSpit,
            _ => HudHotbarPresentation.IconFor(entry.Power)
        };

        internal static string Heading(CombatInteraction entry) => entry.Title.Replace("Your Rite of the ", "Your ");

        internal static string Detail(CombatFact fact)
        {
            string change = fact.Kind switch
            {
                CombatChange.Damage => "-" + (fact.Before - fact.After) + " HP",
                CombatChange.Healing => fact.Before == fact.After ? "No HP restored" : "+" + (fact.After - fact.Before) + " HP",
                CombatChange.Death => "Died" + (fact.Text.Length > 0 ? "   /   " + fact.Text : ""),
                CombatChange.Spent => fact.Text + " consumed",
                CombatChange.LostTurn => "Turn lost to " + fact.Text,
                _ => fact.Text
            };
            if (fact.Kind == CombatChange.Damage || fact.Kind == CombatChange.Healing)
                change += "     " + fact.Before + " -> " + fact.After + " HP" + (fact.Text.Length == 0 ? "" : "     " + fact.Text);
            return change;
        }

        public static string Short(string value, int width)
        {
            if (width <= 0) return "";
            if (value.Length <= width) return value;
            return value.Substring(0, width - 1).TrimEnd() + "~";
        }

        // Select for salience, then paint in encounter order. The complete,
        // ordered account is always available below the map.
        internal static List<Line> Summary(CombatInteraction entry, int budget)
        {
            var lines = new List<Line>();
            var spent = new List<string>();
            int damage = 0, hits = 0;
            string victim = null, singleWeapon = null;
            bool several = false, counter = false;
            foreach (var f in entry.Facts)
            {
                if (f.Kind == CombatChange.Spent && !spent.Contains(f.Text)) spent.Add(f.Text);
                if (f.Kind == CombatChange.Counter) counter = true;
                if (f.Kind == CombatChange.Strike && f.Subject.Length > 0 && !f.Text.StartsWith("Critical"))
                    singleWeapon = f.Subject;
                if (f.Kind != CombatChange.Damage) continue;
                damage += f.Before - f.After;
                if (hits++ == 0) victim = f.Subject;
                else if (victim != f.Subject) several = true;
            }
            bool spentShown = false, damageShown = false;
            foreach (var f in entry.Facts)
            {
                string text = f.Text;
                int rank;
                switch (f.Kind)
                {
                    case CombatChange.Damage:
                        if (damageShown && !counter) continue;
                        damageShown = true;
                        text = counter ? f.Subject + "  -" + (f.Before - f.After) + " HP"
                            : (several ? "Total" : victim) + "  -" + damage + " HP" + (hits > 1 ? " (" + hits + " hits)" : "");
                        if (!counter && hits == 1 && singleWeapon != null && entry.Title.Contains(f.Subject))
                        {
                            string weaponLine = singleWeapon + "  -" + damage + " HP";
                            if (weaponLine.Length <= 26) text = weaponLine;
                        }
                        string delta = "  " + f.Before + "->" + f.After;
                        if (hits == 1 && text.Length + delta.Length <= 26) text += delta;
                        rank = 1; break;
                    case CombatChange.Death: text = f.Subject + " died"; rank = 0; break;
                    case CombatChange.Spent:
                        if (spentShown) continue;
                        spentShown = true; text = string.Join(" + ", spent) + " spent"; rank = 2; break;
                    case CombatChange.Miss:
                        text = f.Text.StartsWith("Dissipated") ? f.Text : "Miss" + (f.Subject.Length == 0 ? "" : "   " + f.Subject);
                        rank = 2; break;
                    case CombatChange.Parry: text = "Parried"; rank = 2; break;
                    case CombatChange.Block:
                        if (text.StartsWith("Armor stopped")) text = "Stopped by armor";
                        rank = 2; break;
                    case CombatChange.Applied: rank = 3; break;
                    case CombatChange.Resistance:
                        if (f.Before != f.After) text = text.Replace(" damage ", " ");
                        rank = 4; break;
                    case CombatChange.LostTurn: rank = 0; break;
                    case CombatChange.Counter: rank = 1; break;
                    case CombatChange.Healing: text = f.Subject + "  " + (f.After == f.Before ? "no healing" : "+" + (f.After - f.Before) + " HP"); rank = 2; break;
                    case CombatChange.Ground: rank = 5; break;
                    case CombatChange.Landing: text = "Landed " + f.Subject; rank = 5; break;
                    case CombatChange.Move: rank = 6; break;
                    case CombatChange.Ended: rank = 3; break;
                    case CombatChange.Payoff:
                        int at = text.IndexOf("   ", StringComparison.Ordinal);
                        if (at > 0) text = text.Substring(0, at);
                        rank = 3; break;
                    case CombatChange.Cost: if (hits > 0) continue; rank = 8; break;
                    case CombatChange.Strike:
                        if (counter) continue;
                        if (f.Text.StartsWith("Critical")) { text = "Critical hit"; rank = 2; break; }
                        if (hits > 0 && (hits > 1 || f.Subject.Length == 0 ||
                            (entry.Title.Contains(victim) && (f.Subject + "  -" + damage + " HP").Length <= 26))) continue;
                        text = f.Subject.Length == 0 ? "Hit" : f.Subject;
                        rank = 5; break;
                    case CombatChange.Contact:
                        if (hits > 0) continue;
                        text += " " + f.Subject; rank = 6; break;
                    default: continue;
                }
                if (lines.Exists(line => line.Text == text)) continue;
                lines.Add(new Line(text, ColorFor(f.Kind), rank));
                if (lines.Count <= budget) continue;
                int least = 0;
                for (int j = 1; j < lines.Count; j++)
                    if (lines[j].Priority >= lines[least].Priority) least = j;
                lines.RemoveAt(least);
            }
            return lines;
        }
    }
}
