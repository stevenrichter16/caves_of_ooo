from field import *
import hashlib
from itertools import chain
from collections import Counter
import gzip
seen=set()
for x in sorted(r.parent.glob('*2026121*/*/*/Quick.json'),reverse=True):
 if not x.with_name('Quick.sav.gz').exists():continue
 if 'traveler' in str(x) or 'copy' in str(x) or 'prod' in str(x):continue
 d=json.loads(x.read_text());key=(d['ActiveZoneID'],d['Turn'],d.get('HPSummary'),x.parents[0].name)
 if key in seen:continue
 seen.add(key)
 try:a=read(x.parents[1])
 except:continue
 p=a['pid'];f=a['field_ref'];pos=a['cells'].get(p)
 if not pos:continue
 foods=[(bp,f(b,'StackCount')or 1)for i,bp,b in a['entries'].values()if f(b,'InInventory')==p and b'Cookable' in b]
 if not foods:continue
 h=[(bp,a['cells'].get(i))for i,bp,b in a['entries'].values() if i in a['cells'] and abs(a['cells'][i][0]-pos[0])<=2 and abs(a['cells'][i][1]-pos[1])<=2 and ('Fire' in bp or 'Hearth' in bp or b'Campfire' in b or b'Burning' in b or 'Campfire' in bp)]
 if h or len(foods)>1:print(x.parents[1].relative_to(r.parent),key[:2],pos,foods,h,flush=True)
