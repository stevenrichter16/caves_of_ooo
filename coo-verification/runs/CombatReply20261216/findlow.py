from actionsquick import *
import struct,hashlib
seen=set()
for f in sorted(r.parent.glob('*2026121[56]/*/*/Quick.json')):
 if 'private-before' in str(f) or 'copy' in str(f) or 'traveler' in str(f): continue
 m=json.loads(f.read_text())
 if m.get('GameID')!='c6079358f8fc4e4d83fd8416612932e3' or m.get('ActiveZoneID')!='Overworld.2.6.0': continue
 if m['Turn']<3000 or m['Turn']==3720:continue
 src=f.parent.parent
 try:a=read(src)
 except Exception: continue
 player=a['pid'];x,y=a['cells'].get(player,(0,0))
 candidates=[];has=False
 for k,(i,bp,b) in a['entries'].items():
  if bp=='LiquidFlask' and a['field_ref'](b,'InInventory')==player:has=True
  if k not in a['cells'] or k==player: continue
  u,v=a['cells'][k]
  if max(abs(u-x),abs(y-v))>6:continue
  pos=b.find(a['string']('Hitpoints')*2)
  if pos<0:continue
  h=struct.unpack_from('<i',b,pos+24)[0]
  if 0<h<=3:candidates.append((bp,h,u,v))
 if has and candidates and (x,y,str(candidates)) not in seen:
  print(src.relative_to(r.parent),m['Turn'],x,y,m['HPSummary'],candidates,flush=True);seen.add((x,y,str(candidates)))
