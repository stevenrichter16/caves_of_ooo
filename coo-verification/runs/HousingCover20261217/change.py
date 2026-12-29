from pathlib import Path
import sys
s,p,l=map(Path,sys.argv[1:])
s1=s.read_text()
i=s1.index('        private static bool Covers(Zone zone')
j=s1.index('        private bool IntactCanopy()',i)
old=s1[i:j]
a=old.replace('private static bool Covers(Zone zone, Cell cell, bool overhead)','private static bool Covers(Zone zone, Cell cell, bool overhead, bool disclosedOnly = false)').replace('                        if (!overhead || shade.IntactCanopy()) return true;','''                        if (disclosedOnly && !WorldResourceActions.DisclosedGroundOccupant(shade.ParentEntity, zone, at)) continue;
                        if (!overhead || shade.IntactCanopy()) return true;''')
s1=s1[:i]+a+'''        // Look describes the square under the cursor. An unseen canopy can
        // still deflect a dive, but cannot be discovered by scanning the map.
        internal static string CanopyLine(Zone zone, Cell cell)
        {
            if (!RouteWorkMenu.Visible(cell) || cell.ParentZone != zone
                || !Covers(zone, cell, overhead: false, disclosedOnly: true)) return null;
            if (cell.IsInterior || Covers(zone, cell, overhead: true, disclosedOnly: true))
                return "Cover blocks dives here.";
            // Do not call a visible torn cloth the only cover if something
            // else, currently undisclosed, also covers the same ground.
            return CoversFromAbove(zone, cell) ? null : "Shade only. No cover from dives.";
        }

        // At a fitting, report what the traveler experiences where they are,
        // not what protects the bench. Never name the source or an attacker.
        internal static string WhereStanding(Zone zone, Cell here, Cell fitting, bool hasBoundary)
        {
            if (CoversFromAbove(zone, here)) return "Overhead cover blocks dives where you stand.";
            if (Covers(zone, here)) return "Shade only. Dives can still reach you.";
            return hasBoundary || CanopyLine(zone, fitting) != null ? "Open sky above you." : null;
        }

'''+s1[j:]
assert old!=a
s.write_text(s1)
p1=p.read_text()
i=p1.index('            var edges = new Dictionary<Cell, Edge>();')
p1=p1[:i]+'''            string walls = Walls(zone, here);
            string sky = ShadePart.WhereStanding(zone, here, there, walls != null);
            return walls == null ? sky : walls + " " + sky;
        }

        static string Walls(Zone zone, Cell here)
        {
'''+p1[i:]
p.write_text(p1)
l1=l.read_text()
i=l1.index('            var fireAnchor =')
l1=l1[:i]+'''            if (ShadePart.CanopyLine(zone, cell) is string canopy) details.Add(canopy);
'''+l1[i:]
l.write_text(l1)
