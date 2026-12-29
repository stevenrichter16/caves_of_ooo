from field import *
import struct
s=set(); count=0
for f in sorted(r.parent.glob('*20261*/*/b343f331bf5d40a189c86e4aaba9aa47/Quick.json')):
 if any(k in str(f).lower() for k in ['private-before','copy','traveler']):continue
 m=json.loads(f.read_text())
 key=m['ActiveZoneID'],m['Turn']
 if key in s:continue
 s.add(key)
 try:a=read(f.parent.parent)
 except Exception: continue
 if b'CommandLunge' not in a['player']:continue
 count+=1;x,y=a['cells'].get(a['pid'],(0,0));others=[]
 for k,(i,bp,b) in a['entries'].items():
  if k not in a['cells'] or k==a['pid'] or b'BrainPart' not in b:continue
  u,v=a['cells'][k]
  dd=max(abs(u-x),abs(v-y))
  if dd<=20:others.append((dd,bp,i,u,v))
 if others: print(f.parent.parent.relative_to(r.parent),key,x,y,sorted(others)[:5],flush=True)
print(len(s),count)
