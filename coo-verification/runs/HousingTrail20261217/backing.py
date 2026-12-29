from pathlib import Path
import sys
p,q=map(Path,sys.argv[1:])
s=p.read_text().replace('UsesStoneBacking','RequiresApproach').replace('out bool byStone)','out bool requiresApproach)')
s=s.replace('''            bool byPanel = false, byStorage = false;
            byStone = false;''','''            bool byPanel = false, byStone = false;
            requiresApproach = false;''')
s=s.replace('if (!solid && BesideStorage(zone, n, self)) byStorage = true;','if (!solid && BesideStorage(zone, n, self)) requiresApproach = true;')
s=s.replace('if (byStone || byStorage)','// Recheck both kinds of backing after action observers run.\n            requiresApproach |= byStone;\n            if (requiresApproach)')
assert 'byStorage' not in s and 'out bool requiresApproach' in s
p.write_text(s)
q.write_text(q.read_text().replace('check.UsesStoneBacking','check.RequiresApproach'))
