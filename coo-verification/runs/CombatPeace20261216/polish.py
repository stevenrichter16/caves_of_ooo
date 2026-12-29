from pathlib import Path
import sys
em,layout,ed=map(Path,sys.argv[1:])
def edit(p,old,new):
 s=p.read_text();assert s.count(old)==1,(p,old)
 p.write_text(s.replace(old,new))
edit(em,'1 water · leaves wet','1 water · wet')
edit(em,'Spend one fire clay and one action to put out the flames without adding water.','One action. Fire clay smothers the flames without adding water.')
edit(em,'Spend one water and one action to put out the flames. Wetness conducts electricity.','One action. Water puts out the flames but leaves the recipient wet and more vulnerable to electricity.')
s=layout.read_text()
a=s.index('        // A creature and a burning object')
b=s.index('        private static void NameItemChoices',a)
s=s[:a]+s[b:]
s=s.replace('                if (heading == ToolGroups.Extinguish)\n                    DescribeFireChoices(choices);\n','')
s=s.replace('            // Similar vessels, loaded traps', '''            // Names have room for the recipient and fill. Keep the narrow
            // aside for the cost and whether the choice will leave them wet.
            var fires = items.Where(choice => choice.row.Group == ToolGroups.Extinguish).ToList();
            if (fires.Count > 1)
            {
                bool several = fires.Select(choice => choice.row.VisibleWorldTarget).Distinct().Skip(1).Any();
                foreach (var group in fires.GroupBy(choice => choice.row.Display))
                {
                    bool compare = group.Select(choice => choice.item).Distinct().Skip(1).Any();
                    foreach (var (row, item) in group)
                    {
                        if (compare && item.Parts.OfType<IToolMenuState>().FirstOrDefault()?.ToolMenuState() is string fill)
                            row.Display += " (" + fill + ")";
                        if (several && row.VisibleWorldTarget != null)
                            row.Display += " - " + row.VisibleWorldTarget.GetDisplayName();
                    }
                }
            }

            // Similar vessels, loaded traps''')
layout.write_text(s)
edit(ed,'''                    return "Set ablaze - burning at intensity "
                        + b.Intensity.ToString("0.#") + " until doused.";''','''                    // Duration is assigned on the recipient. A preview has no
                    // fuel or resistance to consult, and intensity can change.
                    if (b.Owner == null) return "Set ablaze - fire intensity " + b.Intensity.ToString("0.#") + ".";
                    if (b.Duration == 0) return "Set ablaze - fire ending.";
                    if (b.Duration > 0)
                        return "Set ablaze - burning. " + b.Duration + (b.Duration == 1 ? " turn" : " turns")
                            + " left. Letting it burn out can leave charring.";
                    return b.Owner.HasPart<FuelPart>() ? "Set ablaze - burning through fuel."
                        : "Set ablaze - burning.";''')
