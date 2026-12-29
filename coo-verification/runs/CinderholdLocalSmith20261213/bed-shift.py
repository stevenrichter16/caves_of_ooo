from drive import *
import json,runpy
f=runpy.run_path(str(r/'finish-play.py'))
def read(n):return json.loads(cmd(r/'stock.py',r/n))
w='release-bed';f['launch'](w,'old-before')
step(w,'tap Period;wait 0.4');archive(w,'release-bed-due');v=read('release-bed-due')
assert v['generation']==1 and any(i['id']=='115785' and i['bp']=='ChoirIron' for i in v['stock']),v
ui=step(w,'tap C;tap Numpad1;tap C;wait 2.2;tap C;wait 0.35;labels bed-trade')
assert 'input=TradeOpen' in ui and 'choir-iron-edged long sword' in ui,ui[:2400]
step(w,'tap Escape;wait 0.35');archive(w,'release-bed-traded');step(w,'quit')
w='release-bed-return';f['launch'](w,'release-bed-traded');archive(w,'release-bed-returned');step(w,'quit')
v2=read('release-bed-traded');v3=read('release-bed-returned')
assert v2['generation']==2 and all(i['id']!='115785' for i in v2['stock']) and any(i['edge'] for i in v2['stock']) and v2==v3
(r/'bed-proof.json').write_text(json.dumps({'before':v,'after':v2,'continued':v3},indent=2)+'\n')
print('bed matched',v3)
