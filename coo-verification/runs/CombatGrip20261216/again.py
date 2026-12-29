from outfit import *
from paid import ledger
from field import read
from variant import slots
import json
def check(who):
 a=read(r/who);p=a['pid'];f=a['field_ref'];b=ledger(who)
 b['worn']=sorted((i,bp) for i,bp,c in a['entries'].values() if f(c,'Equipped')==p)
 return b
def confirm(w,kind):
 z=(r/w/'out.txt').read_text()
 a=check(w+'-save')
 expected=dict(auto=[('2072','Hatchet'),('2708','Dagger')],manual=[('2708','Dagger')],mouse=[('2708','Dagger')],cancel=[('2072','Hatchet')],cards=[('2072','Hatchet')],pack=[],pad=[])
 assert a['worn']==expected[kind],a
 assert set(i for i,bp in a['worn'])|set(g[0] for g in a['pack'])==set(i for i,bp in base['worn'])|set(g[0] for g in base['pack'])
 if kind!='cards':assert snapshots(z)[0]==snapshots(orig)[0] and snapshots(z)[2]==snapshots(orig)[2]
 with session(w+'-again',w+'-save') as j:
  b=state(j);(r/j/'continued.txt').write_text(b)
  assert snapshots(b)==snapshots(z),[snapshots(b),snapshots(z)]
  e=act(j,'tap I;wait .42','worn')
  assert slots(e).count('Hand hatchet')+slots(e).count('Hand dagger')==len(expected[kind])
  if kind=='auto':assert 'Hand hatchet | Arm (empty) | Hand dagger' in slots(e)
  elif kind=='manual' or kind=='mouse':assert 'Hand dagger | Arm (empty) | Hand (empty)' in slots(e)
  elif kind=='cancel' or kind=='cards':assert 'Hand hatchet | Arm (empty) | Hand (empty)' in slots(e)
  if kind=='cards':
   e=act(j,tabkeys+';wait .33;tap Enter;wait .32;tap Down','after')
   capture(j,'cards');pair.game(w+'-again')
  else:pair.game(w+'-again')
  n.archive(j,w+'-resaved')
 aa=check(w+'-resaved');assert a==aa,(a,aa)
 print('verified',w,a['tick'],a['hp'],a['worn'],flush=True)
 (r/(w+'-verified.json')).write_text(json.dumps(a,indent=2)+'\n')
if __name__=='__main__':
 args=sys.argv[1:];base=check(src);orig=(r/'proof-manual'/'before.txt').read_text()
 tabkeys=';wait .21;'.join(['tap Tab']*5)
 for k in args:confirm(k,k.split('-')[-1])
