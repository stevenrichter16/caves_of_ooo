from pathlib import Path
import json
from collections import defaultdict
p=Path.cwd().parent
by=defaultdict(list)
for file in p.glob('*/*/c6079358f8fc4e4d83fd8416612932e3/Quick.json'):
 try:m=json.loads(file.read_text())
 except:continue
 z=m.get('ActiveZoneID','')
 if z.startswith('Overworld.') and not z.endswith('.0'):
  by[z].append((m['Turn'],m.get('HPSummary'),str(file.parent.parent.relative_to(p))))
for z,j in sorted(by.items()):print(z,len(j),min(j),max(j))
