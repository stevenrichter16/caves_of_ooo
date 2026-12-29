from pathlib import Path
r=Path(__file__).parent
t,h=map(Path,(r/'owned').read_text().splitlines()[:2])
s=t.read_text().replace('using System.Linq;', 'using System.Collections.Generic;\nusing System.Linq;')
a=s.index('        public bool OwnsInventoryReceipt(');b=s.index('        /// <summary>Describe existing',a)
s=s[:a]+(r/'timber.cs.txt').read_text()+s[b:]
s=s.replace('ready ? NearbyTimber(context.Viewer, context.Zone)', 'ready ? TimberGuide(context.Viewer, context.Zone)')
s=s.replace('ForTool(Entity actor, Entity source, Entity tool, Zone zone)\n            => Available(actor, source, tool, zone, false)\n                ? new MaterialCuttingWorkReceipt(actor, source, tool, zone, false) : null;', 'ForTool(Entity actor, Entity source, Entity tool, Zone zone, bool woodStock = false)\n            => Available(actor, source, tool, zone, woodStock)\n                ? new MaterialCuttingWorkReceipt(actor, source, tool, zone, woodStock) : null;')
assert 'Zone zone, bool woodStock = false)' in s
t.write_text(s)
s=h.read_text()
a='(string Product, int Season)? seasonalYield = null, string fixedChoice = null)'
assert s.count(a)==1
s=s.replace(a,a[:-1]+', Entity selectedTool = null)')
s=s.replace('            var hatchet = needsHatchet ? MaterialCuttingWorkReceipt.Resolve(actor, source, zone, woodStock: true) : null;', '''            // A choice made on the tool must not silently borrow a spare.
            if (selectedTool != null && !needsHatchet) return Reject(actor, "source-changed");
            var hatchet = !needsHatchet ? null : selectedTool != null
                ? MaterialCuttingWorkReceipt.ForTool(actor, source, selectedTool, zone, woodStock: true)
                : MaterialCuttingWorkReceipt.Resolve(actor, source, zone, woodStock: true);''')
h.write_text(s)
