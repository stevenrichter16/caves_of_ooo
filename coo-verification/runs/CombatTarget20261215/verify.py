from checkaim import *
import os
def main(w,q,other=False,repeat=False):
 before=proof(q)
 start(w,q)
 try:
  if not repeat:
   for keys,tag,wet in [('tap L;wait 0.2;tap S','look-south',other),('tap D','look-southeast',not other)]:
    data=shot(w,keys,tag)
    line=next(t for t in data.splitlines() if t.startswith('focus='))
    assert 'sari-snake' in line and ('Soaked' in line)==wet,line
   stop(w)
  aim(w)
  for keys,tag,wet in [('tap S','south',other),('tap D','southeast',not other)]:
   data=shot(w,keys,tag)
   line=next(t for t in data.splitlines() if t.startswith('focus='))
   assert 'sari-snake' in line and tag in line and ('Soaked' in line)==wet and 'HP ' in line and 'healing tonic' in line and '1 item' in line,line
   assert 'tick=3610 ' in data and 'BleedingEffect' in data
  same=shot(w,'tap Tab','ground')
  line=next(t for t in same.splitlines() if t.startswith('focus='))
  assert 'Ground' in line and 'Soaked' not in line and 'HP ' not in line,line
  if not other and not repeat:
   fog=shot(w,'tap Tab;rep 3 Numpad3;rep 2 D','fog')
   if 'visible=False' not in fog:
    fog=shot(w,'rep 9 D','far-fog')
   assert 'visible=False' in fog and not any('Soaked' in l or 'HP ' in l for l in fog.splitlines() if l.startswith('focus=')),fog[:320]
  n.step(w,'tap Escape;wait 0.3')
  st=state(w)
  assert st.startswith('input=InventoryOpen') and 'Throw' in ' '.join(itemopts(w)) and 'healing tonic (x2)' in st and 'tick=3610 ' in st, st[:520]
  cursor=int(re.search(r'inventory pane=1 equip=\d+ cursor=(\d+)',st)[1])
  assert 'healing tonic (x2)' in inventory_rows(w)[cursor]
  print('returned to tonic',cursor,inventory_rows(w)[cursor],flush=True);capture(w,'returned')
  game(w);assert 'input=Normal\n' in state(w)
  n.archive(w,w+'-saved');assert before==proof(w+'-saved')
  print(w,'PASS',flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 name=os.environ.get('SERIES','field')
 main(name,src)
 main(name+'-continue',name+'-saved',False,True)
 main(name+'-reverse','../DrenchDirection20261215/south-b-kept',True)
