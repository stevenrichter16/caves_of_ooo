from pathlib import Path
root=Path('Assets/Scripts/Gameplay/Skills')
def once(t,old,new):
 assert t.count(old)==1,(old,t.count(old))
 return t.replace(old,new)
p=root/'SkillLine.cs'
t=p.read_text()
t=once(t,'    /// <summary>\n    /// Shared line-walk', '''    /// <summary>Only spells that act on the entire elemental contact list.
    /// A direction key alone does not tell us whether a spell stops, chains,
    /// paints the ground or hits every intervening body.</summary>
    public interface IWholeLineSpell
    {
        WholeLineAim LineAim { get; }
    }

    public readonly struct WholeLineAim
    {
        public readonly string Hint;
        public readonly bool NeedsOpenStart;
        public readonly bool Pulls;

        public WholeLineAim(string hint, bool needsOpenStart = false, bool pulls = false)
        {
            Hint = hint;
            NeedsOpenStart = needsOpenStart;
            Pulls = pulls;
        }
    }

    /// <summary>
    /// Shared line-walk''')
t=once(t,'        private static Entity Trace(','''        // Caller reuses one buffer across the compass. Duplicates are per ray,
        // not per frame. One large body may be in two different directions.
        public static void VisibleContacts(Cell origin, Entity actor, int dx, int dy, int range,
            List<(Entity Target, int Distance)> contacts, out int distance, out bool blocked)
        {
            contacts.Clear();
            Trace(origin.ParentZone, actor, origin.X, origin.Y, dx, dy, range,
                null, null, out blocked, out distance, contacts);
        }

        private static Entity Trace(''')
t=once(t,'List<Entity> found, List<Point> visitedCells, out bool blockedByWall, out int distance)','''List<Entity> found, List<Point> visitedCells, out bool blockedByWall, out int distance,
            List<(Entity Target, int Distance)> visible = null)''')
t=once(t,'''                        if (preview) return e;
                        if (seen.Add(e)) found.Add(e);''','''                        if (!preview)
                        {
                            if (seen.Add(e)) found.Add(e);
                            continue;
                        }
                        if (visible == null) return e;
                        // Short rays (3 to 6 squares). Avoid a new set for each
                        // empty line every frame while choosing a direction.
                        int index = 0;
                        while (index < visible.Count && visible[index].Target != e) index++;
                        if (index == visible.Count) visible.Add((e, step));''')
p.write_text(t)
for cls,props in [('Hydromancy_Undertow','"Soaks. Pulls 1 if clear.", pulls: true'),('Galvanism_RailSpike','"Last hit can take charge."'),('Galvanism_GroundSurge','"Open ground costs a turn."'),('Pyromancy_Oilmark','"Open ground costs a turn.", needsOpenStart: true')]:
 p=root/(cls+'.cs')
 p.write_text(once(p.read_text(),' : SpellSkillPart\n    {',' : SpellSkillPart, IWholeLineSpell\n    {\n        public WholeLineAim LineAim => new WholeLineAim('+props+');\n'))
p=Path('Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs')
t=once(p.read_text(),'''            if (!(skill is IFirstContactSpell spell) || skill.ActivatedAbilityID != pending.ID)
                return null;''','''            if (skill == null || skill.ActivatedAbilityID != pending.ID
                || (!(skill is IFirstContactSpell) && !(skill is IWholeLineSpell))) return null;''')
t=once(t,'''            var lines = new List<string>(10) { spell.FirstContactHint, "First visible in each line" };''','''            if (skill is IWholeLineSpell sweep)
                return WholeLineFocus(player, origin, spec, sweep.LineAim);

            var spell = (IFirstContactSpell)skill;
            var lines = new List<string>(10) { spell.FirstContactHint, "First visible in each line" };''')
t=once(t,'''        public static SidebarSnapshot Build(
''','''        private static LookSnapshot WholeLineFocus(Entity player, Cell origin,
            ActivatedAbilitySpec spec, WholeLineAim aim)
        {
            const int width = 26;
            var contacts = new List<(Entity Target, int Distance)>();
            var rows = new List<(string Side, string Text)>(8);
            foreach (var direction in Compass)
            {
                SkillLine.VisibleContacts(origin, player, direction.X, direction.Y, spec.Range,
                    contacts, out int distance, out bool blocked);
                string side = direction.Name;
                // Oilmark needs a square of open floor before applying oil to
                // anything. Other spells can hit even a solid first contact.
                if (blocked && distance == 1 && aim.NeedsOpenStart) contacts.Clear();
                if (contacts.Count == 0 && blocked)
                {
                    rows.Add((side, side + " " + distance + "  blocked"));
                    continue;
                }
                foreach (var contact in contacts)
                {
                    string row = side + " " + contact.Distance + "  " + contact.Target.GetDisplayName();
                    // The contact point of a large body need not be its anchor.
                    // Never infer a final position from its visible edge.
                    if (aim.Pulls && contact.Distance == 1 && contact.Target.HasTag("Creature")
                        && !contact.Target.HasPart<SpatialFootprintPart>())
                    {
                        const string note = " (no pull)";
                        row = HudHotbarPresentation.Fit(row, width - note.Length) + note;
                    }
                    rows.Add((side, row));
                }
            }

            // Eleven lines including the header. Reserve one row per direction,
            // then use the space left over to name additional visible contacts.
            var lines = new List<string>(10) { aim.Hint, "Visible targets by line" };
            int extra = Math.Max(0, rows.Count - 8);
            for (int i = 0; i < rows.Count; i++)
            {
                int skipped = 0;
                while (skipped < extra && i + skipped + 1 < rows.Count
                    && rows[i + skipped + 1].Side == rows[i].Side) skipped++;
                string suffix = skipped == 0 ? "" : " +" + skipped + " more";
                lines.Add(HudHotbarPresentation.Fit(rows[i].Text, width - suffix.Length) + suffix);
                i += skipped;
                extra -= skipped;
            }
            if (rows.Count == 0) lines[1] = "No visible targets in line.";
            return new LookSnapshot(origin.X, origin.Y, spec.DisplayName + " - range " + spec.Range,
                "", lines, null, origin);
        }

        public static SidebarSnapshot Build(
''')
p.write_text(t)
