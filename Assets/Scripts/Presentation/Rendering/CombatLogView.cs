using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    /// <summary>Shared cursor for the live sidebar and both history renderers.
    /// Indices are absolute. Only the unpinned live view follows arriving events.</summary>
    internal static partial class CombatLogView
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
                if (chosen.HasValue) return chosen.Value;
                if (reading) return frozen;
                if (selected < 0) return false;
                if (Newer > 0) return true;
                // A quiet road might generate no World messages for several zones.
                // Bound auto-display by elapsed game time too, never by wall time.
                var tick = MessageLog.TickProvider?.Invoke();
                return MessageLog.Count - CombatHistory.LastWorldLine < 3 &&
                    (!tick.HasValue || tick.Value - CombatHistory.At(selected).Tick < 40);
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
            public readonly bool IsSkill;
            public Row(CombatFact fact, string source, bool skill = false) { Fact = fact; Source = source; IsSkill = skill; }
        }

        // Older saves included the attacker's equipment slot. Only strip
        // that prefix from a weapon field, never from a target or hit location.
        static string Weapon(string name)
        {
            if (name.StartsWith("left hand: ", StringComparison.Ordinal)) return name.Substring("left hand: ".Length);
            if (name.StartsWith("right hand: ", StringComparison.Ordinal)) return name.Substring("right hand: ".Length);
            if (name.StartsWith("hand: ", StringComparison.Ordinal)) return name.Substring("hand: ".Length);
            return name;
        }

        static CombatFact DisplayFact(CombatFact fact)
        {
            if (fact.Kind is not (CombatChange.Strike or CombatChange.Parry or CombatChange.Miss or CombatChange.Block))
                return fact;
            string name = Weapon(fact.Subject);
            return name == fact.Subject ? fact : new CombatFact(fact.Kind, name, fact.Text, fact.Before, fact.After, fact.Origin);
        }

        // Only match legacy generated attack captions, leaving the saved
        // World text and its serials intact. A quoted item name is not a hit.
        internal static string WorldText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int start = text.IndexOf(" [", StringComparison.Ordinal);
            if (start < 0) return text;
            int end = text.IndexOf("] ", start + 2, StringComparison.Ordinal);
            if (end < 0) return text;
            string piece = text.Substring(start + 2, end - start - 2);
            string weapon = Weapon(piece);
            if (weapon == piece) return text;
            string rest = text.Substring(end + 2);
            if (!rest.StartsWith("hit ") && !rest.StartsWith("hits ") && !rest.StartsWith("miss ") &&
                !rest.StartsWith("misses ") && !rest.StartsWith("attacks something.") &&
                !rest.StartsWith(CombatSystem.CRITICAL_HIT_TAG + "LY ")) return text;
            return text.Remove(start + 2, piece.Length - weapon.Length);
        }

        internal static string BuildRows(CombatInteraction entry, List<Row> rows)
        {
            rows.Clear();
            if (entry == null) return "";
            string cost = "";
            var view = View(entry);
            var facts = view.Facts;
            // Propagation can visit the same link twice in one cast. Show
            // multiplicity without duplicating a page or coalescing injuries.
            Dictionary<(string to,string step),int> passes = null;
            foreach (var f in facts)
            {
                if (f.Kind != CombatChange.Ground || Spread.Layer(f.Text) == null) continue;
                passes ??= new Dictionary<(string,string),int>();
                var key = (f.Subject,f.Text);
                passes.TryGetValue(key,out int count);
                passes[key] = count + 1;
            }
            for (int i = 0; i < facts.Count; i++)
            {
                var fact = facts[i];
                bool skill = view.SkillAt(i);
                if (fact.Kind == CombatChange.Counter && i + 1 < facts.Count && view.SkillAt(i + 1))
                {
                    string reply = RecordedPair(facts[i + 1], CombatHistory.Capital(fact.Subject));
                    if (reply != null)
                        fact = new CombatFact(fact.Kind, "Counterattack", reply, 0, 0, 0);
                }
                if (fact.Kind == CombatChange.Cost && fact.Subject.Length == 0 &&
                    cost.Length + fact.Text.Length <= 48 && (facts.Count > 1 || view.Spell.Length > 0))
                {
                    cost += (cost.Length == 0 ? "" : "     /     ") + Cost(fact.Text);
                    continue;
                }
                if (i + 1 < facts.Count && fact.Kind == CombatChange.Contact &&
                    facts[i + 1].Kind == CombatChange.Healing && fact.Subject == facts[i + 1].Subject)
                {
                    rows.Add(new Row(facts[++i], fact.Text));
                    continue;
                }
                string source = "";
                if (fact.Kind == CombatChange.Ground && passes != null &&
                    passes.TryGetValue((fact.Subject,fact.Text),out int visits))
                {
                    if (visits == 0) continue;
                    if (visits > 1) source = visits + " passes";
                    passes[(fact.Subject,fact.Text)] = 0;
                }
                if (fact.Kind == CombatChange.Damage && i + 1 < facts.Count &&
                    ExcessDamage(fact, facts[i + 1], out source))
                    i++;
                else if (fact.Kind == CombatChange.Death && i + 1 < facts.Count &&
                    facts[i + 1].Kind == CombatChange.Detail && facts[i + 1].Subject == "Source")
                {
                    string actor = facts[++i].Text;
                    source = "Caused by " + (actor == "You" ? "you" : actor);
                }
                else if (fact.Kind == CombatChange.Spent && i + 1 < facts.Count && facts[i + 1].Origin > 0)
                {
                    source = Detail(facts[++i]);
                }
                else if (fact.Kind == CombatChange.Miss && i + 1 < facts.Count &&
                    facts[i + 1].Kind == CombatChange.Accuracy)
                    source = facts[++i].Text;
                rows.Add(new Row(fact, source, skill));
            }
            if (rows.Count != 0 || view.Spell.Length > 0) return cost;
            foreach (var fact in facts) rows.Add(new Row(fact, ""));
            return "";
        }

        static string Cost(string text) => text.StartsWith("Cooldown  ", StringComparison.Ordinal)
            ? "Cooldown set to " + text.Substring("Cooldown  ".Length) : text;

        // Adjacent v1 detail receipts include the raw blow as prose. Fold only
        // the exact recorded format with a matching victim and lethal HP loss.
        static bool ExcessDamage(CombatFact hit, CombatFact extra, out string label)
        {
            label = "";
            if (extra.Kind != CombatChange.Detail || extra.Subject != hit.Subject || hit.After != 0) return false;
            int space = extra.Text.IndexOf(' ');
            if (space < 1 || !int.TryParse(extra.Text.Substring(0, space), out int amount) ||
                amount <= hit.Before || extra.Text != $"{amount} damage, limited to {hit.Before} HP remaining") return false;
            label = $"{amount} damage on {hit.Before} HP";
            return true;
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

        // The first history format wrote record numbers into these two
        // captions. Keep the original save intact and show the witnessed action.
        static string Source(CombatFact fact)
        {
            string from = "From #" + fact.Origin + "    ";
            string changed = "Changed by #" + fact.Origin + "    ";
            if (fact.Text.StartsWith(from, StringComparison.Ordinal)) return "Source    " + AttackTitle(fact.Text.Substring(from.Length));
            if (fact.Text.StartsWith(changed, StringComparison.Ordinal)) return "Changed by    " + AttackTitle(fact.Text.Substring(changed.Length));
            if (fact.Text.StartsWith("Source    ") || fact.Text.StartsWith("Changed by    "))
            {
                int split = fact.Text.IndexOf("    ", StringComparison.Ordinal) + 4;
                return fact.Text.Substring(0, split) + AttackTitle(fact.Text.Substring(split));
            }
            return fact.Text;
        }

        static string StatusText(string value)
        {
            // Old poison receipts used the same label as potency increases,
            // even though re-exposure only ever extended the duration.
            const string old = "Poisoned strengthened (";
            return value.StartsWith(old, StringComparison.Ordinal) && value.EndsWith(")")
                ? "Poison extended to " + value.Substring(old.Length, value.Length - old.Length - 1)
                : value;
        }

        // Strike receipts store the location before the pair of participants.
        // Bring the target next to the body part even on a multi-actor reply.
        static string StrikeText(CombatFact fact)
        {
            string text = fact.Text;
            int split = text.IndexOf("    ", StringComparison.Ordinal);
            if (split < 0) return text;
            int arrow = text.IndexOf(" -> ", split + 4, StringComparison.Ordinal);
            if (arrow <= split + 4) return text;
            bool critical = text.StartsWith("Critical hit", StringComparison.Ordinal);
            int length = critical ? "Critical hit".Length : "Hit".Length;
            if (split < length || !critical && !text.StartsWith("Hit", StringComparison.Ordinal)) return text;
            string who = CombatHistory.Capital(text.Substring(split + 4, arrow - split - 4));
            string target = text.Substring(arrow + 4);
            string where = text.Substring(length, split - length);
            if (target == "you" && (where.StartsWith(" in the ") || where.StartsWith(" on the ")))
            {
                target = "your " + where.Substring(8);
                where = "";
            }
            string verb = who == "You" ? " hit " : " hits ";
            return who + (critical ? " critically" : "") + verb + target + where;
        }

        internal static string Detail(CombatFact fact)
        {
            string change = fact.Kind switch
            {
                CombatChange.Damage => "-" + (fact.Before - fact.After) + " HP",
                CombatChange.Healing => fact.Before == fact.After ? "No HP restored" : "+" + (fact.After - fact.Before) + " HP",
                CombatChange.Death => fact.Text switch
                {
                    "" => "Died",
                    "You" => "Killed by you",
                    _ when fact.Text.StartsWith("Loss of ") => "Died from loss of " + fact.Text.Substring(8),
                    _ => "Killed by " + fact.Text
                },
                CombatChange.Strike => StrikeText(fact),
                CombatChange.Detail when fact.Origin > 0 => Source(fact),
                CombatChange.Applied => StatusText(fact.Text),
                CombatChange.Counter => fact.Text.Contains(Arrow) ? fact.Text : "Counterattack   /   " + fact.Text,
                CombatChange.Cost => Cost(fact.Text),
                CombatChange.Spent => fact.Text + " consumed",
                CombatChange.LostTurn => "Unable to act while " + fact.Text,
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
            return width <= 3 ? value.Substring(0, width) : value.Substring(0, width - 3).TrimEnd() + "...";
        }

        // A spell can list one creature several times. Only drop its impact
        // point if doing so saves the full name and no other target shares it.
        static bool DistinctTarget(List<CombatFact> cast, string label, string name)
        {
            string prefix = name + " (";
            foreach (var fact in cast)
            {
                if (fact.Subject == label) continue;
                if (fact.Subject.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                    fact.Subject.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        // Reserve room for the outcome first. A profession can be left in
        // Inspect, but the last word in "Nerrel Reedfall, villager died" cannot.
        static string Outcome(string who, string result, int width, List<CombatFact> cast = null)
        {
            if (who.Length == 0) return Short(result, width);
            int space = width - result.Length - 1;
            if (who.Length > space)
            {
                // Keep a short impact location when shortening a long name.
                // It can be the only difference between two adjacent results.
                int tile = who.LastIndexOf(" (", StringComparison.Ordinal);
                string location = tile > 0 && who.EndsWith(")") && who.IndexOf(',', tile) > tile
                    ? who.Substring(tile) : "";
                if (location.Length > 0)
                {
                    string name = who.Substring(0, tile);
                    if (cast != null && name.Length <= space && DistinctTarget(cast, who, name)) location = "";
                    who = name;
                }
                int role = who.IndexOf(", ", StringComparison.Ordinal);
                if (role > 0 && !who.StartsWith("(")) who = who.Substring(0, role);
                if (location.Length > 0 && location.Length < space)
                    who = Short(who, space - location.Length) + location;
            }
            if (space < 4) space = Math.Min(who.Length, width / 3);
            string subject = Short(who, space);
            return Short(subject + (subject.Length < space ? "  " : " ") + result, width);
        }

        // The location belongs to the actor who opened the record. Only
        // reuse it for the exact standalone status heading of that actor.
        static string StandaloneDuration(CombatInteraction entry, CombatFact mark, int width)
        {
            if (string.IsNullOrEmpty(entry.Location) || entry.Title.Length > width ||
                !mark.Text.EndsWith(")", StringComparison.Ordinal)) return null;
            int suffix = mark.Text.LastIndexOf(" (", StringComparison.Ordinal);
            if (suffix <= 0 || !string.Equals(entry.Title, mark.Subject + "  /  " + mark.Text.Substring(0, suffix),
                StringComparison.OrdinalIgnoreCase)) return null;
            string duration = mark.Text.Substring(suffix + 2, mark.Text.Length - suffix - 3);
            if (!duration.EndsWith(" turns", StringComparison.Ordinal) && duration != "1 turn") return null;
            string line = "At " + entry.Location.Trim('(', ')').Replace(" ", "") + "   " + duration;
            return line.Length <= width ? line : null;
        }

        static string Condition(CombatFact fact, int width)
        {
            string label = StatusText(fact.Text);
            if (label.StartsWith("Poison extended to ")) label = label.Replace("extended to", "now");
            int duration = label.LastIndexOf(" (", StringComparison.Ordinal);
            if (duration > 0 && label.EndsWith(")") && fact.Subject.Length + 1 + label.Length > width)
                label = label.Substring(0, duration);
            return Outcome(fact.Subject, label, width);
        }

        // Use the witnessed links already in history. A reach count is about
        // destinations, not hops, distance, or adjacent offscreen conductors.
        sealed class Spread
        {
            const string Charge = "Charge spread from ", Fire = "Fire spread from ";
            readonly List<string> tiles = new();
            readonly string name, from;
            public bool Shown;

            public static string Layer(string text) =>
                text.StartsWith(Charge, StringComparison.Ordinal) ? "Charge" :
                text.StartsWith(Fire, StringComparison.Ordinal) ? "Fire" : null;

            static string XY(string place) => place.Trim('(', ')').Replace(" ", "");

            public Spread(string layer, CombatFact first)
            {
                name = layer;
                from = XY(first.Text.Substring((layer == "Charge" ? Charge : Fire).Length));
            }

            public void Add(string place)
            {
                string xy = XY(place);
                if (!tiles.Contains(xy)) tiles.Add(xy);
            }

            public string Label(int width)
            {
                if (tiles.Count == 1)
                {
                    string link = name + " " + from + " -> " + tiles[0];
                    return link.Length <= width ? link : name + " to " + tiles[0];
                }
                string count = name + " to " + tiles.Count + " more tiles";
                return count.Length <= width ? count : name + " +" + tiles.Count + " tiles";
            }

            public string Destinations(int width)
            {
                if (tiles.Count < 2 || tiles.Count * 4 - 1 > width) return null;
                string list = string.Join(" ", tiles);
                return list.Length <= width ? list : null;
            }
        }

        // Select for salience, then paint in encounter order. The complete,
        // ordered account is always available below the map.
        internal static List<Line> Summary(CombatInteraction entry, int budget, int width)
        {
            var lines = new List<Line>();
            var spent = new List<string>();
            int damage = 0, losses = 0, strikes = 0;
            string victim = null, firstWeapon = null;
            bool several = false, counter = false, mixed = false;
            var view = View(entry);
            var facts = view.Facts;
            Spread charge = null, fire = null;
            foreach (var f in facts)
            {
                if (f.Kind == CombatChange.Ground && Spread.Layer(f.Text) is string layer)
                {
                    var spread = layer == "Charge" ? (charge ??= new Spread(layer, f)) : (fire ??= new Spread(layer, f));
                    spread.Add(f.Subject);
                }
                if (f.Kind == CombatChange.Spent && !spent.Contains(f.Text)) spent.Add(f.Text);
                if (f.Kind == CombatChange.Counter) counter = true;
                if (f.Kind == CombatChange.Strike)
                {
                    if (strikes++ == 0) firstWeapon = f.Subject;
                    else if (f.Subject != firstWeapon) mixed = true;
                }
                if (f.Kind != CombatChange.Damage) continue;
                damage += f.Before - f.After;
                if (losses++ == 0) victim = f.Subject;
                else if (victim != f.Subject) several = true;
            }

            void Include(string text, Color ink, int rank)
            {
                lines.Add(new Line(Short(text, width), ink, rank));
                if (lines.Count <= budget) return;
                int least = 0;
                for (int j = 1; j < lines.Count; j++)
                    if (lines[j].Priority >= lines[least].Priority) least = j;
                lines.RemoveAt(least);
            }

            if (view.Spell.Length > 0) Include(SpellName(entry, true), SpellInk, -1);
            bool multiCast = view.Spell.Length > 0 && view.Title.EndsWith(Arrow + "multiple targets", StringComparison.Ordinal);
            bool spentShown = false, damageShown = false;
            HashSet<int> joinedDeaths = null;
            string lastMethod = null;
            bool lastWasSkill = false;
            for (int i = 0; i < facts.Count; i++)
            {
                var f = facts[i];
                // Reserve one line for the method, even on a miss or when
                // several rolls share one skill. Leave a lone line for impact.
                bool skill = view.SkillAt(i);
                bool reply = i > 0 && facts[i - 1].Kind == CombatChange.Counter;
                if ((IsSwing(f) || skill) && !reply && f.Subject.Length != 0 &&
                    (f.Subject != lastMethod || skill != lastWasSkill))
                {
                    // Extra swings still appear in full, but cannot displace
                    // the victim's HP loss or a death in a three-line summary.
                    int priority = skill ? (budget > 1 && lastMethod == null ? -1 : 2) : 5;
                    Include(f.Subject, skill ? SkillInk : LInk, priority);
                    lastMethod = f.Subject;
                    lastWasSkill = skill;
                }
                string text = f.Text;
                int rank;
                switch (f.Kind)
                {
                    case CombatChange.Damage:
                        // A counter or a splash can hurt both sides. Never put
                        // another creature's damage into the player's total.
                        bool combine = !several && !counter && view.Spell.Length == 0;
                        if (combine && damageShown) continue;
                        damageShown = true;
                        int loss = combine ? damage : f.Before - f.After;
                        // With one named victim the heading already says who.
                        // Make a second loss from the ground distinct from the
                        // bolt. Older records can still show each HP transition.
                        bool successive = losses > 1 && !several && view.Spell.Length > 0 &&
                            view.Title.EndsWith(Arrow + f.Subject, StringComparison.Ordinal);
                        // In a short panel, a separate death line can displace
                        // the lethal hit. Join only a death actually recorded.
                        bool shortCast = multiCast && budget <= losses + (spent.Count > 0 ? 2 : 1);
                        if (f.After == 0 && (shortCast || (successive && budget <= losses + 1)))
                        {
                            int death = -1;
                            for (int j = i + 1; j < facts.Count; j++)
                            {
                                if (facts[j].Subject != f.Subject) continue;
                                if (facts[j].Kind == CombatChange.Damage) break;
                                if (facts[j].Kind != CombatChange.Death) continue;
                                death = j;
                                break;
                            }
                            if (death >= 0 && (joinedDeaths ??= new HashSet<int>()).Add(death))
                            {
                                text = Outcome(successive ? f.Text : f.Subject, "-" + loss + " HP, died", width,
                                    multiCast && !successive ? facts : null);
                                rank = 0;
                                break;
                            }
                        }
                        text = Outcome(successive ? f.Text : f.Subject, "-" + loss + " HP", width,
                            multiCast && !successive ? facts : null);
                        if (combine && losses > 1 && strikes == losses)
                        {
                            string count = strikes + " hits";
                            if (text.Length + count.Length + 3 <= width) text += " (" + count + ")";
                            else if (!mixed && lines.Count > 0 && lines[0].Text == firstWeapon &&
                                firstWeapon.Length + count.Length + 3 <= width)
                            {
                                var method = lines[0];
                                lines[0] = new Line(method.Text + " (" + count + ")", method.Ink, method.Priority);
                            }
                            else Include(count, LInk, 2);
                        }
                        string delta = "  " + f.Before + "->" + f.After;
                        if ((losses == 1 || successive) && text.Length + delta.Length <= width) text += delta;
                        rank = f.Subject == "You" ? 0 : 1; break;
                    case CombatChange.Death:
                        if (joinedDeaths?.Contains(i) == true) continue;
                        text = Outcome(f.Subject, "died", width); rank = 0; break;
                    case CombatChange.Spent:
                        if (multiCast)
                        {
                            text = Outcome(f.Subject, f.Text + " spent", width);
                            rank = 2; break;
                        }
                        if (spentShown) continue;
                        spentShown = true; text = string.Join(" + ", spent) + " spent"; rank = 2; break;
                    case CombatChange.Miss:
                        if (text.StartsWith("Dissipated")) { rank = 2; break; }
                        if (text == "Missed") text = "Missed " + f.Subject;
                        else if (text.Length > width) text = "Miss";
                        // Each missed strike may have its own accuracy roll.
                        int misses = 1;
                        for (int n = i + 1; n < facts.Count; n++)
                        {
                            if (facts[n].Kind == CombatChange.Accuracy) continue;
                            if (facts[n].Kind != CombatChange.Miss || facts[n].Text != f.Text ||
                                facts[n].Subject != f.Subject || view.SkillAt(n) != skill) break;
                            i = n;
                            misses++;
                        }
                        if (misses > 1) text = Short(text, width - 4) + " x" + misses;
                        rank = 2; break;
                    case CombatChange.Parry: text = text.Length <= width ? text : "Attack parried"; rank = 2; break;
                    case CombatChange.Block:
                        if (text.StartsWith("Armor stopped")) text = "Stopped by armor";
                        rank = 2; break;
                    case CombatChange.Applied:
                        // Consecutive conditions have equal priority. The second
                        // can only survive ranking when the first is also visible.
                        bool same = i > 0 && facts[i - 1].Kind == CombatChange.Applied && facts[i - 1].Subject == f.Subject;
                        // A single named spell target is already in the heading.
                        // Use that room for the duration after a direct hit.
                        bool named = i > 0 && facts[i - 1].Kind == CombatChange.Contact &&
                            facts[i - 1].Text == "Hit" && facts[i - 1].Subject == f.Subject &&
                            view.Spell.Length > 0 && view.Title.EndsWith(Arrow + f.Subject, StringComparison.OrdinalIgnoreCase);
                        text = same || named ? StatusText(f.Text) :
                            (facts.Count == 1 ? StandaloneDuration(entry, f, width) : null) ?? Condition(f, width);
                        rank = 3; break;
                    case CombatChange.Resistance:
                        if (f.Before != f.After) text = text.Replace(" damage ", " ");
                        rank = 4; break;
                    case CombatChange.LostTurn: rank = 0; break;
                    case CombatChange.Counter:
                        text = f.Subject == "You" ? "You counter" : Outcome(f.Subject, "counters", width);
                        if (f.Text != "Counterattack")
                        {
                            Include(Short(text, width - f.Text.Length - 3) + " (" + f.Text + ")", SkillInk, 1);
                            continue;
                        }
                        rank = 1; break;
                    case CombatChange.Healing:
                        text = Outcome(f.Subject, f.After == f.Before ? "no HP gained" : "+" + (f.After - f.Before) + " HP", width);
                        rank = 2; break;
                    case CombatChange.Ground:
                        if (Spread.Layer(text) is string layer)
                        {
                            var spread = layer == "Charge" ? charge : fire;
                            if (spread.Shown) continue;
                            spread.Shown = true;
                            Include(spread.Label(width), Cyan, 4);
                            if (budget > 1 && spread.Destinations(width) is string places)
                                Include(places, Cyan, 6);
                            continue;
                        }
                        if ((charge != null && text == "Charge") || (fire != null && text == "Embers")) continue;
                        // A change to a plant matters as much as a condition
                        // on a body. Prefer it to a generic count of wet tiles.
                        rank = f.Subject == "Soil" ? 3 : 5;
                        break;
                    case CombatChange.Landing:
                        text = (f.Text?.StartsWith("Clattered on landing", System.StringComparison.Ordinal) == true ? "Clatter " : "Landed ") + f.Subject;
                        rank = 5; break;
                    case CombatChange.Move: rank = 6; break;
                    case CombatChange.Ended: rank = 3; break;
                    case CombatChange.Payoff:
                        int at = text.IndexOf("   ", StringComparison.Ordinal);
                        if (at > 0) text = text.Substring(0, at);
                        if (multiCast) text = Outcome(f.Subject, text, width);
                        rank = 3; break;
                    case CombatChange.Cost:
                        if (losses > 0 || view.Spell.Length > 0) continue;
                        text = Cost(f.Text); rank = 8; break;
                    case CombatChange.Strike:
                        if (counter) continue;
                        if (f.Text.StartsWith("Critical")) { text = "Critical hit"; rank = 2; break; }
                        if (losses > 0 || f.Subject.Length > 0) continue;
                        text = "Hit";
                        rank = 5; break;
                    case CombatChange.Contact:
                        if (skill)
                        {
                            int split = text.IndexOf("    ", StringComparison.Ordinal);
                            if (split <= 0 || losses > 0) continue;
                            text = text.Substring(0, split); rank = 5; break;
                        }
                        if (losses > 0) continue;
                        // A target-specific outcome already conveys contact.
                        // Keep the raw hit in Inspect and in older hit-only saves.
                        if (text == "Hit" && view.Spell.Length > 0 && i + 1 < facts.Count &&
                            facts[i + 1].Subject == f.Subject &&
                            facts[i + 1].Kind is CombatChange.Applied or CombatChange.Block) continue;
                        text += " " + f.Subject; rank = 6; break;
                    case CombatChange.Detail:
                        if (text.StartsWith("Lost ")) { text = Outcome(f.Subject, text, width); rank = 1; break; }
                        continue;
                    default: continue;
                }
                Include(text, ColorFor(f.Kind), rank);
            }
            return lines;
        }
    }
}
