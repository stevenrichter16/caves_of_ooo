from pathlib import Path
s=Path("Assets/Scripts/Gameplay/Skills")
p=s/'SkillLine.cs'
t=p.read_text().replace('    public readonly struct WholeLineAim','''    public enum LineRequirement { Contact, OpenGround, ContactOrGround }

    public readonly struct WholeLineAim''').replace('public readonly bool NeedsOpenStart;','public readonly LineRequirement Requirement;').replace('public WholeLineAim(string hint, bool needsOpenStart = false, bool pulls = false)','''public WholeLineAim(string hint, LineRequirement requirement = LineRequirement.Contact,
            bool pulls = false)''').replace('NeedsOpenStart = needsOpenStart;', 'Requirement = requirement;')
i=t.index('        /// <summary>\n        /// Every Creature')
j=t.index('        public static List<Point> CollectCells',i)
t=t[:i]+'''        /// <summary>Only open ground before the first solid cell. In
        /// contrast, Collect can hit a target on the solid boundary.</summary>
'''+t[j:]
p.write_text(t)
p=s/'Pyromancy_Oilmark.cs'
p.write_text(p.read_text().replace('needsOpenStart: true','LineRequirement.OpenGround'))
p=s/'Galvanism_GroundSurge.cs'
p.write_text(p.read_text().replace('new WholeLineAim("Open ground costs a turn.")','new WholeLineAim("Open ground costs a turn.", LineRequirement.ContactOrGround)'))
p=Path('Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs')
t=p.read_text().replace('new List<(string Side, string Text)>(8);','new List<(string Side, string Text, Entity Target)>(8);')
t=t.replace('distance == 1 && aim.NeedsOpenStart','distance == 1 && aim.Requirement == LineRequirement.OpenGround').replace('''                    rows.Add((side, side + " " + distance + "  blocked"));''','''                    string label = side + " " + distance + "  blocked";
                    if (aim.Requirement != LineRequirement.Contact && distance > 1)
                        label = side + "  " + (distance - 1) + " open tile" + (distance == 2 ? "" : "s") + " to wall";
                    rows.Add((side, label, null));''')
t=t.replace('rows.Add((side, row));','rows.Add((side, row, contact.Target));')
t=t.replace('''                string suffix = skipped == 0 ? "" : " +" + skipped + " more";
                lines.Add(HudHotbarPresentation.Fit(rows[i].Text, width - suffix.Length) + suffix);''','''                int show = i;
                // A second person behind an enemy should not disappear into
                // a count. Keep the distance of the person actually named.
                if (skipped > 0)
                    for (int j = i; j <= i + skipped; j++)
                    {
                        var target = rows[j].Target;
                        if (target != null && target.HasTag("Creature") && !FactionManager.IsHostile(player, target))
                        {
                            show = j;
                            break;
                        }
                    }
                string suffix = skipped == 0 ? "" : " +" + skipped + " more";
                lines.Add(HudHotbarPresentation.Fit(rows[show].Text, width - suffix.Length) + suffix);''')
p.write_text(t)
