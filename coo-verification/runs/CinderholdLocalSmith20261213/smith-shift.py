from drive import *
import runpy,sys,json
f=runpy.run_path(str(r/'finish-play.py'))
tag=sys.argv[1]
def read(slot):return json.loads(cmd(r/'stock.py',r/slot))
w=tag+'-work';f['launch'](w,'pump-ore-sold')
print('input',read('pump-ore-sold'),flush=True)
st=step(w,'rep 119 Period;wait 0.45');archive(w,tag+'-before');before=read(tag+'-before');print('before',before['tick'],before['generation'],flush=True)
for count in [1,1,3,10,15,30,60]:
 step(w,f'rep {count} Period;wait 0.4')
 archive(w,tag+'-wait-'+str(count)+'-'+str(before['tick']))
 st=read(tag+'-wait-'+str(count)+'-'+str(before['tick']))
 print('wait',st['tick'],st['generation'],st['smith_at'],flush=True)
 if tag=='old' or st['generation']>before['generation']:break
assert st['tick']>=12880
snap(w,'last-shift'); archive(w,tag+'-at-end');step(w,'quit')
w=tag+'-return';f['launch'](w,tag+'-at-end');archive(w,tag+'-returned')
st=read(tag+'-at-end');new=read(tag+'-returned');print('continued',st==new,flush=True);step(w,'quit')
