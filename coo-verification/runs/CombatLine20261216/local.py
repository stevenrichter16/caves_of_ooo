from field import *
import struct
s=set()
for f in sorted(r.parent.glob('*2026121[456]/*/*/Quick.json')):
 if any(k in str(f).lower() for k in ['private-before','copy','traveler']):continue
 m=json.loads(f.read_text())
 if m.get('GameID')!='c6079358f8fc4e4d83fd8416612932e3': continue
 key=m['ActiveZoneID'],m['Turn']
 if key in s:continue
 s.add(key)
 try:a=read(f.parent.parent)
 except Exception: continue
 x,y=a['cells'].get(a['pid'],(0,0))
 candidates=[]
 for k,(i,bp,b) in a['entries'].items():
  if k not in a['cells'] or k==a['pid'] or b'BrainPart' not in b:continue
  u,v=a['cells'][k]
  d=max(abs(x-u),abs(y-v))
  if d<16 and 'Sari' not in bp:candidates.append((d,bp,i,u,v))
 if candidates: print(f.parent.parent.relative_to(r.parent),key,x,y,sorted(candidates)[:3],flush=True)
