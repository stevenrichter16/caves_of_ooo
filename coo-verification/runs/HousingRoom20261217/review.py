from pathlib import Path
import sys
pl,fx,pk=map(Path,sys.argv[1:])
def patch(p,a,b):
 s=p.read_text()
 assert s.count(a)==1,(a,s.count(a))
 p.write_text(s.replace(a,b))
patch(pl,'        internal Entity PumpIntakeSource;', '        internal Entity PumpIntakeSource;\n        internal bool UsesStoneBacking;')
patch(pl,'fixture, spec.GroundClass == ShoreGround, null))','fixture, spec.GroundClass == ShoreGround, null, out result.UsesStoneBacking))')
patch(pl,'source == null ? null : zone.GetEntityCell(source)))','source == null ? null : zone.GetEntityCell(source), out _))')
patch(pl,'bool shore, Cell intakeSource)\n        {\n            bool compact = Compact(self);\n            bool byPanel = false, byStone = false;', '''bool shore, Cell intakeSource, out bool byStone)
        {
            bool compact = Compact(self);
            bool byPanel = false;
            byStone = false;''')
patch(pl,'''                foreach (var d in Cardinal)
                    if (zone.GetCell(x + d.dx, y + d.dy).Occupants.Any(o => UsesLanding(o, d.dx, d.dy))) return false;
''','')
patch(fx,'''            if (def.Structure)
                tx.BeforeCommit''','''            if (check.UsesStoneBacking)
                tx.BeforeCommit(() => zone.GetEntityCell(kit) == target && zone.GetEntityCell(actor) == origin
                    && IsPlayerHeld(kit) && new PlacementCheck.PlacementBatch(WorldLocationContext.For(zone), zone, kit)
                        .Evaluate(x, y, def.Spec, kit).Ok);
            if (def.Structure)
                tx.BeforeCommit''')
patch(pk,'''                guide.Limits.Add("A closed door blocks movement and sight. Remove any brace before taking it up.");
                return;
            }
            if (def.Structure)
            {
                guide.How.Add(installed ? "Stand beside the wall and use Move or Take up. Pack up camp leaves it standing."
                    : "Use Set down on clear ground beside you. Dropping it leaves it loose.");
                guide.Limits.Add("Blocks movement and sight when standing. Leave a way around it.");
                return;''','''                guide.Limits.Add("A closed door blocks movement and sight. Remove any brace before taking it up.");
            }
            else if (def.Structure)
            {
                guide.How.Add(installed ? "Stand beside the wall and use Move or Take up. Pack up camp leaves it standing."
                    : "Use Set down on clear ground beside you. Dropping it leaves it loose.");
                guide.Limits.Add("Blocks movement and sight when standing. Leave a way around it.");
            }
            if (def.Structure)
            {
                if (installed) guide.Notes.Add("Use C beside it, then Manage fitting to move it or take it up.");
                else
                {
                    guide.Notes.Add("Placement needs visible, safe ground away from roads, wells, stairs and village doors.");
                    guide.Notes.Add($"Walls and doors share a limit of {PlacementCheck.PanelZoneCap} in one area and {PlacementCheck.PanelWorldCap} in the world.");
                }
                return;''')
