from port import *
from nextcare import base as scribe
def ledger(ref):
 a=read(r/ref);p=a['pid'];f=a['field_ref'];m=a['metadata']
 return dict(tick=m['Turn'],zone=m['ActiveZoneID'],hp=m['HPSummary'],drams=f(a['player'],'Drams'),position=a['cells'][p],pack=sorted((i,bp,f(body,'StackCount') or 1,f(body,'Volume'),f(body,'Capacity')) for i,bp,body in a['entries'].values() if f(body,'InInventory')==p))
def proof(w,person):
 z=(r/w/'after.txt').read_text()
 with session(w+'-again',w+'-save') as u:
  b=state(u);(r/u/'continued.txt').write_text(b)
  print('RELOAD',place(b),[x for x in b.splitlines() if x.startswith('actor: '+person)],flush=True)
  assert snapshots(b)==snapshots(z),((snapshots(z)[0:2]),snapshots(b)[0:2])
  n.archive(u,w+'-resaved')
  if person.startswith('Kesset'):
   match=re.search(r'actor: Kesset Lowbank, scribe at (\d+),(\d+) HP 20/20',b);assert match
   dx,dy=int(match[1])-37,int(match[2])-9
   assert max(abs(dx),abs(dy))==1,(dx,dy)
   c=act(u,'tap C;tap Numpad'+str(5+dx-3*dy)+';wait .42','healthy')
   capture(u,'no-dose')
   assert 'TreatPatient|' not in c and 'chat' in c.lower()
   n.step(u,'tap Escape;wait .32')
  else:
   c=act(u,'rep 36 Period;wait .55','follow')
   print('following',brief(c)[-7:],flush=True)
   n.archive(u,w+'-follow')
 a=ledger(w+'-save');a2=ledger(w+'-resaved')
 assert a==a2, (a,a2)
 (r/(w+'-ledger.json')).write_text(json.dumps(a,indent=2))
 print('kept',[(i,bp,q,v,cap) for i,bp,q,v,cap in a['pack'] if bp in ('HealingTonic','TonicFlask','LiquidFlask','SaltCuredPerch','DriedMeat')],flush=True)
def sill(w):
 with session(w,scribe) as j:
  a=state(w);assert 'tick=2260 hp=40' in a and 'Kesset Lowbank, scribe at 37,8 HP 13/20' in a
  pair.pack(w);pair.select(w,'healing tonic');pair.choose(w,'drink');capture(w,'self');print('self',pair.itemopts(w)[:5],flush=True)
  pair.game(w)
  assert snapshots(state(w))==snapshots(a)
  b=act(w,'tap C;tap Numpad8;wait .37','offered')
  capture(w,'offered')
  print((r/w/'offered.labels.txt').read_text()[:525],flush=True)
  assert 'heal 7 HP now' in b and snapshots(a)==snapshots(b)
  c=act(w,'tap F1;wait .37','details')
  capture(w,'details')
  print((r/w/'details.labels.txt').read_text()[:525],flush=True)
  assert snapshots(c)==snapshots(a)
  e=act(w,'tap Escape;wait .41;tap Escape;wait .29','back')
  assert mode(e)=='Normal' and snapshots(e)==snapshots(a)
  c=act(w,'tap C;tap Numpad8;wait .36;aid-click;wait 1.13','after',True)
  print('treatment',brief(c)[-7:],flush=True)
  assert mode(c)=='Normal' and 'tick=2270 hp=40' in c and re.search(r'actor: Kesset Lowbank, scribe at \d+,\d+ HP 20/20',c)
  n.archive(w,w+'-save')
 proof(w,'Kesset Lowbank')
def workerpack(w):
 with session(w,'booked-met') as j:
  a=state(w);assert 'workshop porter at 64,17 HP 9/28' in a
  pair.pack(w);pair.select(w,'healing tonic');print('pack offers',pair.itemopts(w),flush=True);pair.choose(w,'treat')
  capture(w,'pack-choice')
  f=act(w,'tap F1;wait .41','details');capture(w,'inspect')
  print('details',(r/w/'inspect.labels.txt').read_text()[:446],flush=True)
  assert snapshots(a)==snapshots(f)
  pair.game(w)
  assert snapshots(a)==snapshots(state(w))
if __name__=='__main__':
 key=sys.argv[2];w=sys.argv[1]+'-'+key
 if key=='sill':sill(w)
 elif key=='pack':workerpack(w)
 elif key in ['tonic','fish']:
  check(w, 'healing tonic' if key=='tonic' else 'salt-cured perch',True)
  proof(w,'workshop porter')
