from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Events/PlayerMessageGrammar.cs')
t=p.read_text();assert '"lays"' not in t
p.write_text(t.replace('{ "plants", "plant" },','{ "plants", "plant" }, { "lays", "lay" },'))
p=Path('Assets/Scripts/Gameplay/Skills/Galvanism_RailSpike.cs')
p.write_text(p.read_text().replace('Last hit can take charge.', 'May shock the last target.'))
p=Path('Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs')
t=p.read_text().replace('                const int rowWidth = 26;\n','')
a=t.index('                    const string suffix = " (too far)";')
b=t.index('            if (distant != null)',a)
t=t[:a]+'''                    (distant ??= new List<string>()).Add(SpellContactRow(direction.Name, distance, target, " (too far)"));
                    continue;
                }
                lines.Add(SpellContactRow(direction.Name, distance, target));
            }
'''+t[b:]
a=t.index('        private static LookSnapshot WholeLineFocus(')
t=t[:a]+'''        // Keep the distance and the reason intact. A resident's profession
        // is less useful here than their name when space is tight.
        private static string SpellContactRow(string side, int distance, Entity target, string suffix = "")
        {
            const int width = 26;
            string prefix = side + " " + distance + "  ";
            string name = target == null ? "blocked" : target.GetDisplayName();
            int room = width - prefix.Length - suffix.Length;
            if (name.Length > room && target?.HasTag("Creature") == true)
            {
                int title = name.IndexOf(", ", StringComparison.Ordinal);
                if (title > 0)
                {
                    name = name.Substring(0, title);
                    int space = name.LastIndexOf(' ');
                    if (name.Length > room && space > 0 && space + 1 < name.Length)
                        name = name.Substring(0, space + 2) + ".";
                }
            }
            return prefix + HudHotbarPresentation.Fit(name, room) + suffix;
        }

'''+t[a:]
t=t.replace('            const int width = 26;\n            var contacts', '            var contacts')
t=t.replace('new List<(string Side, string Text, Entity Target)>(8);', 'new List<(string Side, int Distance, Entity Target, string Barrier)>(8);')
t=t.replace('rows.Add((side, label, null));','rows.Add((side, distance, null, label));')
a=t.index('                foreach (var contact in contacts)')
b=t.index('            // Eleven lines',a)
t=t[:a]+'''                foreach (var contact in contacts)
                    rows.Add((side, contact.Distance, contact.Target, null));
            }

'''+t[b:]
a=t.index('                string suffix = skipped == 0')
b=t.index('                i += skipped;',a)
t=t[:a]+'''                var row = rows[show];
                string suffix = skipped == 0 ? "" : " +" + skipped + " more";
                // A large body's contacting edge need not be its anchor.
                if (aim.Pulls && row.Distance == 1 && row.Target?.HasTag("Creature") == true
                    && !row.Target.HasPart<SpatialFootprintPart>())
                    suffix = skipped == 0 ? " (no pull)" : " (no pull) +" + skipped;
                lines.Add(row.Barrier ?? SpellContactRow(row.Side, row.Distance, row.Target, suffix));
'''+t[b:]
p.write_text(t)
