from proof import *
from outfit import mark
from variant import labels
import sys
def proof(w,k):
 if k.startswith('re-'):
  base=k[3:]
  with session(w,base+'-save'):
   z=confirm(w,base)
   print(w,line(w,'continued'),flush=True)
  return
 source={'right':'reverse-save','buckler':'proof-pack-save','shield':'reverse-save','empty':'proof-pack-save','torch':'proof-pack-save','two':'proof-pack-save','rightlight':'proof-pack-save','both':'proof-auto-save','left':'proof-manual-save','place':'proof-cancel-save','cancel':'proof-cancel-save','auto':'proof-cancel-save'}
 seed=source[k]
 if seed.startswith('proof'):seed='../CombatGear20261216/'+seed
 with session(w,seed):
  a=obs(w,'wait .16','loaded')
  assert 'tick=497 hp=40' in a and 'scrabbler at 63,16 HP 9/15' in a
  extra={'buckler':'Buckler 1','shield':'Buckler 0','torch':'Torch 0','two':'Greatsword 1','rightlight':'Torch 1'}
  if k in extra:
   v=obs(w,'supply-hand '+extra[k]+';wait .27','supplied')
   assert '/'+extra[k].split()[0]+'/' in line(w,'supplied')
  if k in ('place','auto','cancel'):
   q=mark(w,'body','tap I;wait .4;tap Down')
   assert 'inventory pane=0 equip=4' in q
   q=mark(w,'automatic','tap Space;wait .25;tap Enter')
   if k!='auto':
    q=mark(w,'manual','tap Down;wait .22;tap Enter')
    q=mark(w,'confirm','tap Enter')
    assert 'REPLACE EQUIPMENT?' in labels(w,'confirm')
    q=mark(w,'equipped','gear-click;wait .31' if k=='place' else 'pad East;wait .4')
   else:q=mark(w,'equipped','tap Enter')
  else:
   q=mark(w,'view','tap I;wait .33')
   print('attacks',[x for x in labels(w,'view').splitlines() if 'swing' in x.lower() or 'support only' in x.lower()],flush=True)
  pair.game(w)
  s=obs(w,'wait .15','ready')
  assert 'tick=497 hp=40' in s and mode(s)=='Normal' and snapshots(s)[2]==snapshots(a)[2]
  if k=='cancel':
   assert snapshots(s)==snapshots(a) and line(w,'ready')==line(w,'loaded')
   commit(w,'ready',s);return
  if k=='place':assert 'left hand:dagger/True' in line(w,'ready')
  if k=='auto':assert 'right hand:dagger/False' in line(w,'ready')
  if k=='empty':
   t=obs(w,'paddirected 0 1 LeftShoulder emptycue;wait .33','declined')
   assert snapshots(t)==snapshots(s) and line(w,'declined')==line(w,'ready')
  z=obs(w,('paddirected 1 0 LeftShoulder eastcue' if k in ('torch','empty') else 'tap Numpad6')+';wait .50','action')
  print('log',brief(z)[-7:],flush=True)
  assert 'tick=507' in z and mode(z)=='Normal'
  log(w)
  commit(w,'action',z)
if __name__=='__main__':proof(sys.argv[1],sys.argv[2] if len(sys.argv)>2 else sys.argv[1])
