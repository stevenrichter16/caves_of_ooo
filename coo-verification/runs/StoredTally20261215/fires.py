from firetry import *
def menu(w,t):
 a=n.snap(w,t);print(t,' '.join(a)[:1010],flush=True);return a
def summary(src):
 a=read(r/src);f=a['field_ref'];z=[]
 for t,(i,bp,b) in a['entries'].items():
  if bp in ('FieldCampfire','SteamVent','CampSettlingTray','SalvagedTimber','FlintStriker') and (t in a['cells'] or f(b,'InInventory')==a['pid']) or i=='2734':
   z.append((i,bp,a['cells'].get(t),{k:f(b,k) for k in ['FuelMass','Temperature','Charges','Volume','StackCount','Available'] if f(b,k)!=None}))
 print(src,a['metadata']['Turn'],a['cells'][a['pid']],z,flush=True)
def inspect(w,src,d):
 start(w,src)
 try:
  if src==source:
   rows=look(w,d,'base');use(w,rows,'build unlit');game(w);n.archive(w,w+'-built')
  rows=look(w,d,'fire');n.pick(w,rows,'fuel fire');a=menu(w,'fuel')
  if any('stoke' in x.lower() for x in a):
   use(w,a,'stoke');game(w);n.archive(w,w+'-hot');summary(w+'-hot');rows=look(w,d,'hot')
  game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 summary('trial-built')
 inspect('south','trial-built','S')
 inspect('east',source,'D')
