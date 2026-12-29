from field import *
import subprocess
paths=subprocess.check_output(['rg','--files',str(r.parent),'-g','Quick.json'],text=True).splitlines()
known={}
for x in paths:
 path=Path(x)
 if 'private-' in x or path.parent.name not in ('c6079358f8fc4e4d83fd8416612932e3','d7b0103b7d1e435eb34962bece31b0bb'):continue
 try:
  m=json.loads(path.read_bytes());key=m['ActiveZoneID'];score=(0 if '20261214/' in x else 1,0 if 'continued' in x else 1,int(m['Turn']))
  if key not in known or score<known[key][0]:known[key]=score,path.parent.parent
 except (OSError,KeyError): pass
hits=[]
for k,(_,path) in known.items():
 try:a=read(path);cell=a['cells'];pos=cell[a['pid']];f=a['field_ref']
 except Exception:continue
 for idx,(i,b,v) in a['entries'].items():
  if idx not in cell or b not in ('Chair','Bed'):continue
  pospart=v.find((b+'Part').encode()); ss=v[pospart:];o=ss.find(a['string']('Occupied'));own=ss.find(a['string']('Owner'))
  if o<0 or own<0:continue
  lit=ss[o+len(a['string']('Occupied'))];own+=len(a['string']('Owner'))
  if not lit and ss[own:own+2] in (b'\x01\x00',b'\x00\x01'):
   hits.append((max(abs(pos[0]-cell[idx][0]),abs(pos[1]-cell[idx][1])),b,i,cell[idx],str(path),k))
for ent in sorted(hits)[:35]:print(ent)
