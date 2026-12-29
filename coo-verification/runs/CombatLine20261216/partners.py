from field import *
s=set()
for f in sorted(r.parent.glob('*2026121[456]/*/*/Quick.json')):
 if any(k in str(f).lower() for k in ['private-before','copy','traveler']): continue
 m=json.loads(f.read_text())
 if m.get('GameID')!='c6079358f8fc4e4d83fd8416612932e3':continue
 key=m['ActiveZoneID'],m['Turn']
 if key in s:continue
 s.add(key)
 try:a=read(f.parent.parent)
 except Exception: continue
 x,y=a['cells'].get(a['pid'],(0,0))
 for k,(i,bp,b) in a['entries'].items():
  if k not in a['cells'] or k==a['pid'] or b'BrainPart' not in b:continue
  if a['field_ref'](b,'PartyLeader')==a['pid']:print(f.parent.parent.relative_to(r.parent),key,x,y,i,bp,a['cells'][k],flush=True)
print('locations',len(s))
