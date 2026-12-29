import sys
from pathlib import Path
draw,pt,details,shp=map(Path,sys.argv[1:])
p=draw.read_text()
p=p.replace("item?.BlueprintName != def.Blueprint", "item == null || item.BlueprintName != def.Blueprint")
p=p.replace('int have = pack.Objects.Count(item => Packed(viewer, item, def));','''var packed = pack.Objects.Where(item => Packed(viewer, item, def)).ToList();
                int have = packed.Count;
                bool shadeOnly = kind == CampKinds.Awning && have > 0
                    && !packed.Any(a => a.GetPart<ShadePart>()?.IntactCanopy() == true);''')
p=p.replace('lines.Add($"{label}   {have} of {needed}");','''lines.Add($"{label}   {have} of {needed}" + (shadeOnly ? "   (shade only)" : ""));''')
p=p.replace('In your pack   /   Whole hut {load} lb empty','{load} lb empty. Excludes parts already placed.').replace('long free = pack.MaxWeight < 0 ? long.MaxValue : (long)pack.MaxWeight - pack.GetCarriedWeight();','''int capacity = CarriedStorage.CombinedWeightLimit(pack);
                long free = capacity < 0 ? long.MaxValue : (long)capacity - pack.GetCarriedWeight();''').replace('Still needed  ', 'Missing from pack  ')
p=p.replace('Start inside a clear 4 by 4 square. Finish the back row before the sides. Leave a clear step inside and outside the door.', 'Stand inside a clear 4 by 4 square. Use C to set the back row, sides, front and door.')
p=p.replace('Use C beside each square. Set the door last, then add the box and awning.', 'Keep the doorway clear.').replace('guide.How.Add("\\nDoor north       Door east");','''guide.How.Add("\\n# wall   D door   B box   A awning   o floor");
            guide.How.Add("\\nDoor north        Door east");''')
p=p.replace('            guide.How.Add("\\n# wall    D door    A awning    B box    . floor");\n','').replace('#.A#','#oA#').replace('#.B#','#oB#')
draw.write_text(p)
pt.write_text(pt.read_text().replace('Still needed  ', 'Missing from pack  '))
shp.write_text(shp.read_text().replace('        private bool IntactCanopy()', '        internal bool IntactCanopy()'))
p=details.read_text()
p=p.replace('''            string description = BaseItem(item);
            if (item.GetPart<ShelterPlanPart>() is { } plan) description += "\\n\\n" + plan.PackingList(actor);''','''            string description = item.GetPart<ShelterPlanPart>() is { } plan
                ? item.GetDisplayName() + "\\nPlan only. Read it in your pack for the 4 by 4 layouts.\\n\\n" + plan.PackingList(actor)
                : BaseItem(item);''')
details.write_text(p)
